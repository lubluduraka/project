using System;
using System.Collections.Generic;
using MistAndEcho.Evidence;

namespace MistAndEcho.Core
{
    [Serializable]
    public sealed class GameStateManager
    {
        public const int CurrentSchemaVersion = 1;
        public int schemaVersion = CurrentSchemaVersion;
        public string currentScene;
        public List<string> itemIds = new();
        public List<string> collectedIds = new();
        public List<string> solvedIds = new();
        [field: NonSerialized] public event Action ProgressChanged;

        public bool Solved(string id) => solvedIds.Contains(id);
        public bool Solve(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || Solved(id)) return false;
            solvedIds.Add(id);
            ProgressChanged?.Invoke();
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
