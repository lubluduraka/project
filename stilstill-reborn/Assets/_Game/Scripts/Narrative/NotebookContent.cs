using System.Collections.Generic;
using MistAndEcho.Core;
using MistAndEcho.Evidence;
using static MistAndEcho.Narrative.NotebookSpread;

namespace MistAndEcho.Narrative
{
    public enum NotebookSpread { Arrival, Home, Radio, Letter, Marks, Kitchen, Garden, Pocket }

    // Read through the live inventory as well as the checkpoint: the drawer and its contents
    // are separate interactions, and opening a book must never capture or mutate a save.
    public sealed class NotebookContent
    {
        public const string ShoppingList = "Хлеб. Молоко. Два детских сока. Карандаш для Э…";
        public const string Envelope = "Если меня забудут, найди дом. Я оставила тебе кое-что.";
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
        public IReadOnlyList<EvidenceItemSO> Items => inventory ? inventory.Items : System.Array.Empty<EvidenceItemSO>();

        public List<NotebookSpread> Diary()
        {
            var pages = new List<NotebookSpread> { Arrival };
            if (Story("EnteredHouse") || Story("QUnlocked") || Story("EchoCabinetOpened") || Drawing) pages.Add(Home);
            if (Battery || RadioComplete) pages.Add(Radio);
            return pages;
        }

        public List<NotebookSpread> Finds()
        {
            var pages = new List<NotebookSpread>();
            if (Story("LetterRead") || Drawing) pages.Add(Letter);
            if (Found("L01") || Found("L02")) pages.Add(Marks);
            if (Found("L03") || Found("L06")) pages.Add(Kitchen);
            if (Found("L04") || Found("L05")) pages.Add(Garden);
            pages.Add(Pocket);
            return pages;
        }

        public bool Linked(NotebookSpread spread) => spread switch
        {
            Letter => Story("LetterRead") && Drawing,
            Marks => Found("L01") && Found("L02"),
            Kitchen => Found("L03") && Found("L06"),
            Garden => Found("L04") && Found("L05"),
            _ => false
        };
    }
}
