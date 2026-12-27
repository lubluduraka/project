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
        public string schoolCheckpoint, stageCheckpoint;
        public string stageWork;
        public int reportRow, reportMarks, valveStep;
        public float valveSeconds;
        public int nameLine, nameLetters;
        public string campCheckpoint, campRadioScene, campBoardSlots, campBoardLinks, campTrayPair, campSeenOrder, campRoadNote;
        public int campRadioStep, campTapeStep, campAttempts;
        public bool noraGlitchPending, noraRustlePlayed;
        public float campTrailSeconds;
        public int schoolRadioStep;
        public string notebookPlace;
        public List<string> notebookUpdates = new();
        public List<string> itemIds = new();
        public List<string> collectedIds = new();
        public List<string> solvedIds = new();
        public List<string> storyFlags = new();
        public List<string> loreFlags = new();
        [field: NonSerialized] public event Action ProgressChanged;

        public bool Solved(string id) => solvedIds.Contains(id);
        public bool Solve(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || Solved(id)) return false;
            solvedIds.Add(id);
            ProgressChanged?.Invoke();
            return true;
        }

        public bool HasStoryFlag(string flag) =>
            !string.IsNullOrWhiteSpace(flag) && storyFlags != null && storyFlags.Contains(flag);

        public bool SetStoryFlag(string flag)
        {
            if (string.IsNullOrWhiteSpace(flag)) return false;
            storyFlags ??= new List<string>();
            if (storyFlags.Contains(flag)) return false;
            storyFlags.Add(flag);
            ProgressChanged?.Invoke();
            return true;
        }

        public bool HasLoreFlag(string flag) =>
            !string.IsNullOrWhiteSpace(flag) && loreFlags != null && loreFlags.Contains(flag);

        public bool SetLoreFlag(string flag)
        {
            if (string.IsNullOrWhiteSpace(flag)) return false;
            loreFlags ??= new List<string>();
            if (loreFlags.Contains(flag)) return false;
            loreFlags.Add(flag);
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
