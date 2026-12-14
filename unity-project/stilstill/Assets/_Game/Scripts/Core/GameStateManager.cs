using System;
using System.Collections.Generic;
using MistAndEcho.Evidence;

namespace MistAndEcho.Core
{
    // One snapshot per run. A collected fragment stays collected when it leaves the pocket.
    [Serializable]
    public sealed class GameStateManager
    {
        public string currentScene;
        public string questStepId;
        public List<string> itemIds = new();
        public List<string> collectedIds = new();
        public List<string> solvedIds = new();

        public bool Solved(string id) => solvedIds.Contains(id);

        public bool Solve(string id)
        {
            if (Solved(id)) return false;
            solvedIds.Add(id);
            return true;
        }

        public void Capture(EvidenceInventory inventory)
        {
            itemIds = inventory.ExportIds();
            foreach (var item in inventory.catalog)
            {
                if (item && (inventory.HasItem(item) || inventory.HasItem(item.combinedResult)) &&
                    !collectedIds.Contains(item.itemId))
                    collectedIds.Add(item.itemId);
            }
        }
    }
}
