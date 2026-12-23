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
        public bool CanEcho => Contains(Current, Garden) && Book.Echo;
        public event Action Turned;
        public float Turn { get; private set; }
        public float Opening { get; private set; }
        public IReadOnlyList<NotebookSpread> Pages => pages;
        List<NotebookSpread> pages;
        int index;
        readonly Dictionary<NotebookSpread,NotebookSpread> companions = new();
        public bool HasUpdates => Book.Updates.Count != 0;
        internal NotebookSpread? Companion(NotebookSpread page) =>
            companions.TryGetValue(page, out var other) ? other : null;
        bool Contains(NotebookSpread page, NotebookSpread topic) => page == topic || Companion(page) == topic;
        internal bool Single(NotebookSpread page) => page switch
        {
            Arrival => false,
            Home => !Book.Story("EnteredHouse") || !(Book.Story("QUnlocked") || Book.Story("EchoCabinetOpened") || Book.Drawing),
            Radio => true,
            School => !(Book.Story("AliceConfirmed") || Book.Story("CampDestinationKnown") || Book.Story("SchoolSwallow") || Book.Story("SchoolClarity")),
            SchoolNotes => !(Book.Found("L13") || Book.Found("L14") || Book.Found("L15")) || !(Book.Found("L16") || Book.Found("L17") || Book.Found("L18")),
            _ => !Book.Linked(page)
        };

        // Keep complete evidence pairs together. Pack adjacent single entries without changing save IDs.
        void Rebuild()
        {
            pages = new List<NotebookSpread>();
            companions.Clear();
            var topics = Book.Pages();
            for (int i=0; i<topics.Count; i++)
            {
                var page = topics[i];
                pages.Add(page);
                if (Single(page) && i+1<topics.Count && Single(topics[i+1]))
                    companions.Add(page, topics[++i]);
            }
        }

        NotebookSpread Resolve(NotebookSpread topic) => pages.Find(p => Contains(p,topic));
        internal bool Unread(int direction)
        {
            if (direction == 0) return false;
            for (int i=index+direction; i>=0 && i<pages.Count; i+=direction)
                if (Updated(pages[i]) || (Companion(pages[i]) is NotebookSpread right && Updated(right))) return true;
            return false;
        }


        public NotebookReader(NotebookContent book)
        {
            Book = book;
            Rebuild();
            Current = Enum.TryParse(book.Place, out NotebookSpread saved) ? Resolve(saved) : Arrival;
        }

        public bool Updated(NotebookSpread spread) => Book.Updates.Contains(spread.ToString());
        public void Mark(NotebookSpread spread)
        {
            if (!Updated(spread)) Book.Updates.Add(spread.ToString());
        }

        public void Open()
        {
            Rebuild();
            var topic = Enum.TryParse(Book.Place, out NotebookSpread saved) ? saved : Current;
            Select(pages.Exists(page => Contains(page,topic)) ? topic : Arrival);
            Turn = 0;
            Opening = 1;
        }

        public void Select(NotebookSpread spread)
        {
            int next = pages.FindIndex(p => Contains(p,spread));
            if (next < 0) return;
            Previous = Current;
            Current = pages[next];
            index = next;
            Book.Place = spread.ToString();
            Book.Updates.Remove(Current.ToString());
            if (Companion(Current) is NotebookSpread right) Book.Updates.Remove(right.ToString());
            Zoom(0);
            ResetEcho();
            if (Previous == Current) return;
            Opening = 0;
            Turn = Previous < Current ? 1 : -1;
            Turned?.Invoke();
        }

        public void Move(int direction)
        {
            int next = index + direction;
            if (next < 0 || next >= pages.Count) return;
            Select(pages[next]);
        }

        public void Zoom(int side)
        {
            ZoomSide = 0;
            if (!CanEcho) ResetEcho();
        }

        public bool Back() => false;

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
