using System;
using System.Collections.Generic;
using MistAndEcho.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using static MistAndEcho.Narrative.NotebookSpread;

namespace MistAndEcho.Narrative
{
    // Bookmarks belong to the reading session, not the save. Store the spread, never an
    // index: finding an earlier entry may insert a leaf in front of the current one.
    public sealed class NotebookReader
    {
        public NotebookContent Book { get; }
        public NotebookSpread Current { get; private set; }
        public bool IsDiary => Current <= Radio;
        public int ZoomSide { get; private set; }
        public bool EchoActive { get; private set; }
        public float EchoBlend { get; private set; }
        public bool CanEcho => Current == Garden && ZoomSide != 1 && Book.Echo;
        public event Action Turned;
        public float Turn { get; private set; }
        List<NotebookSpread> pages;
        int index;
        NotebookSpread diaryPlace, findsPlace;
        NotebookSpread? mark;

        public NotebookReader(NotebookContent book)
        {
            Book = book;
            Current = diaryPlace = book.Diary()[^1];
            findsPlace = book.Finds()[0];
        }

        public void Mark(NotebookSpread spread)
        {
            mark = spread;
            if (spread <= Radio) diaryPlace = spread;
            else findsPlace = spread;
        }

        public void Open()
        {
            Select(mark ?? Current);
            mark = null;
            Turn = 0;
        }

        public void Section(bool diary) => Select(diary ? diaryPlace : findsPlace);

        public void Select(NotebookSpread spread)
        {
            pages = spread <= Radio ? Book.Diary() : Book.Finds();
            index = Math.Max(0, pages.IndexOf(spread));
            var previous = Current;
            Current = pages[index];
            if (IsDiary) diaryPlace = Current;
            else findsPlace = Current;
            Zoom(0);
            ResetEcho();
            if (Current == previous) return;
            Turn = previous < Current ? 1 : -1;
            Turned?.Invoke();
        }

        public void Move(int direction)
        {
            int side = ZoomSide;
            if (side != 0 && side + direction is 1 or 2) { Zoom(side + direction); return; }
            int next = index + direction;
            if (next < 0 || next >= pages.Count) return;
            Select(pages[next]);
            if (side != 0) Zoom(direction > 0 ? 1 : 2);
        }

        public void Zoom(int side)
        {
            ZoomSide = side;
            if (!CanEcho) ResetEcho();
        }

        public bool Back()
        {
            if (ZoomSide == 0) return false;
            Zoom(0);
            return true;
        }

        public void ResetEcho()
        {
            EchoActive = false;
            EchoBlend = 0;
        }

        public void SetEcho(bool held, bool pressed, bool toggle)
        {
            EchoActive = CanEcho && (toggle ? pressed != EchoActive : held);
        }

        public bool HandleKeys(Keyboard kb, EchoInputMode mode)
        {
            if (kb.tabKey.wasPressedThisFrame || kb.iKey.wasPressedThisFrame ||
                (kb.escapeKey.wasPressedThisFrame && !Back())) return false;
            Turn = Mathf.MoveTowards(Turn, 0, Time.unscaledDeltaTime * 4.8f);
            if (kb.digit1Key.wasPressedThisFrame) Section(true);
            if (kb.digit2Key.wasPressedThisFrame) Section(false);
            if (kb.aKey.wasPressedThisFrame) Move(-1);
            else if (kb.dKey.wasPressedThisFrame) Move(1);
            SetEcho(kb.qKey.isPressed, kb.qKey.wasPressedThisFrame, mode == EchoInputMode.Toggle);
            EchoBlend = Mathf.MoveTowards(EchoBlend, EchoActive ? 1 : 0, Time.unscaledDeltaTime * 3);
            return true;
        }
    }
}
