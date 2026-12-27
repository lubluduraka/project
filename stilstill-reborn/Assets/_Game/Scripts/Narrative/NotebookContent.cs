using System.Collections.Generic;
using MistAndEcho.Core;
using MistAndEcho.Evidence;
using static MistAndEcho.Narrative.NotebookSpread;

namespace MistAndEcho.Narrative
{
    public enum NotebookSpread { Arrival, Marks, Home, Kitchen, Garden, Radio, School, SchoolNotes, Camp, CampCase, Boathouse, CampNotes, Post, Station, Cape }

    public sealed class NotebookContent
    {
        public const string ShoppingList = "Хлеб. Молоко. Два детских сока. Карандаш для Э…";
        public const string Envelope = "Если меня забудут, найди дом.\nЯ оставила тебе кое-что.";
        readonly GameStateManager state;
        readonly EvidenceInventory inventory;

        public NotebookContent(GameStateManager state, EvidenceInventory inventory)
        {
            this.state = state;
            this.inventory = inventory;
        }

        public bool Story(string id) => state.HasStoryFlag(id);
        public bool Found(string id) => state.HasLoreFlag("Lore_" + id);
        bool Collected(string id) => state.collectedIds.Contains(id) ||
            (inventory ? inventory.HasItem(id) : state.itemIds.Contains(id));
        public bool Drawing => Collected("alice_drawing");
        public bool Battery => Collected("battery");
        public bool Echo => Found("L05") && Story("QUnlocked");
        public bool Calling => Story("NoraStarted") && !Story("NoraFinished");
        public bool RadioComplete => Story("RadioPowered") && !Calling;
        internal GameStateManager Facts => state;
        internal string Place { get => state.notebookPlace; set => state.notebookPlace = value; }
        internal List<string> Updates => state.notebookUpdates ??= new List<string>();

        public List<NotebookSpread> Pages()
        {
            var pages = new List<NotebookSpread> { Arrival };
            if (Found("L01") || Found("L02")) pages.Add(Marks);
            if (Story("EnteredHouse") || Story("QUnlocked") || Story("EchoCabinetOpened") || Drawing) pages.Add(Home);
            if (Found("L03") || Found("L06")) pages.Add(Kitchen);
            if (Found("L04") || Found("L05")) pages.Add(Garden);
            if (Battery || RadioComplete) pages.Add(Radio);
            if (Story("SchoolYard")) pages.Add(School);
            if (Found("L13") || Found("L14") || Found("L15") || Found("L16") || Found("L17") || Found("L18"))
                pages.Add(SchoolNotes);
            if (Story("CampEntered")) pages.Add(Camp);
            if (Story("CampDiningSeen") || Story("CampPierSeen") || Story("CampFireSeen")) pages.Add(CampCase);
            if (Story("DockUnlocked")) pages.Add(Boathouse);
            for (int i=19;i<=24;i++) if (Found("L"+i)) { pages.Add(CampNotes); break; }
            if (Story("QMailRecovered") || Story("PostEntered")) pages.Insert(pages.Contains(School) ? pages.IndexOf(School) : pages.Count, Post);
            if (Story("StationEntered")) pages.Add(Station);
            if (Story("CapeSeen")) pages.Add(Cape);
            return pages;
        }

        public bool Linked(NotebookSpread spread) => spread switch
        {
            Arrival or Home => Story("LetterRead") && Drawing,
            Marks => Found("L01") && Found("L02"),
            Kitchen => Found("L03") && Found("L06"),
            Garden => Found("L04") && Found("L05"),
            _ => false
        };
    }
}
