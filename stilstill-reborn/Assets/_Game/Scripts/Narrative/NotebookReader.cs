using System;
using System.Collections.Generic;
using MistAndEcho.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using static MistAndEcho.Narrative.NotebookSpread;

namespace MistAndEcho.Narrative
{
    public sealed class NotebookReader
    {
        public NotebookContent Book { get; }
        public NotebookSpread Current { get; private set; }
        public NotebookSpread Previous { get; private set; }
        public int ZoomSide { get; private set; }
        public bool EchoActive { get; private set; }
        public float EchoBlend { get; private set; }
        public bool CanEcho => Current == Garden && ZoomSide != 1 && Book.Echo;
        public event Action Turned;
        public float Turn { get; private set; }
        public float Opening { get; private set; }
        public IReadOnlyList<NotebookSpread> Pages => pages;
        List<NotebookSpread> pages;
        int index;

        public NotebookReader(NotebookContent book)
        {
            Book = book;
            pages = book.Pages();
            Current = Enum.TryParse(book.Place, out NotebookSpread saved) && pages.Contains(saved) ? saved : Arrival;
        }

        public bool Updated(NotebookSpread spread) => Book.Updates.Contains(spread.ToString());
        public void Mark(NotebookSpread spread)
        {
            if (!Updated(spread)) Book.Updates.Add(spread.ToString());
        }

        public void Open()
        {
            pages = Book.Pages();
            Select(pages.Contains(Current) ? Current : Arrival);
            Turn = 0;
            Opening = 1;
        }

        public void Select(NotebookSpread spread)
        {
            int next = pages.IndexOf(spread);
            if (next < 0) return;
            Previous = Current;
            Current = spread;
            index = next;
            Book.Place = spread.ToString();
            Book.Updates.Remove(Book.Place);
            Zoom(0);
            ResetEcho();
            if (Previous == Current) return;
            Opening = 0;
            Turn = Previous < Current ? 1 : -1;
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

        public void SetEcho(bool held, bool pressed, bool toggle) =>
            EchoActive = CanEcho && (toggle ? pressed != EchoActive : held);

        public bool HandleKeys(Keyboard kb, EchoInputMode mode)
        {
            if (kb.tabKey.wasPressedThisFrame || kb.iKey.wasPressedThisFrame ||
                (kb.escapeKey.wasPressedThisFrame && !Back())) return false;
            Turn = Mathf.MoveTowards(Turn, 0, Time.unscaledDeltaTime / .57f);
            Opening = Mathf.MoveTowards(Opening, 0, Time.unscaledDeltaTime / .71f);
            if (kb.aKey.wasPressedThisFrame) Move(-1);
            else if (kb.dKey.wasPressedThisFrame) Move(1);
            SetEcho(kb.qKey.isPressed, kb.qKey.wasPressedThisFrame, mode == EchoInputMode.Toggle);
            EchoBlend = Mathf.MoveTowards(EchoBlend, EchoActive ? 1 : 0, Time.unscaledDeltaTime * 3);
            return true;
        }
    }
}
