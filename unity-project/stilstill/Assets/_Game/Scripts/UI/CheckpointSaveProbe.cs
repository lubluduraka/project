using System;
using System.IO;
using MistAndEcho.Core;
using UnityEngine;

namespace MistAndEcho.UI
{
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class CheckpointSaveProbe
    {
        public const string DefaultSaveFileName = "save_slot_0.json";
        public const string DefaultStartSceneName = "Zone_01_Shore";

        public readonly struct CheckpointInfo
        {
            public readonly string SceneName;
            public readonly string QuestStepId;
            public readonly bool EpilogueCompleted;
            public readonly string EndingChoice;

            public CheckpointInfo(string sceneName, string questStepId, bool epilogueCompleted = false, string endingChoice = "")
            {
                SceneName = sceneName ?? string.Empty;
                QuestStepId = questStepId ?? string.Empty;
                EpilogueCompleted = epilogueCompleted;
                EndingChoice = endingChoice;
            }

            public bool IsValid => !EpilogueCompleted && !string.IsNullOrWhiteSpace(SceneName);
        }

#if UNITY_EDITOR
        // Route the whole PlayMode flow (menu, scene loader and autosaves) to a disposable slot.
        public static string TestSavePath { get; set; }
#endif

        public static string GetDefaultSavePath()
        {
#if UNITY_EDITOR
            if (!string.IsNullOrEmpty(TestSavePath)) return TestSavePath;
#endif
            return Path.Combine(Application.persistentDataPath, DefaultSaveFileName);
        }

        public static bool HasValidCheckpoint(string customPath = null)
        {
            return TryReadValidCheckpoint(out _, customPath);
        }

        public static bool TryReadValidCheckpoint(out CheckpointInfo info, string customPath = null)
        {
            var state = SaveSystem.ReadSnapshot(customPath);
            info = state == null ? default : new CheckpointInfo(state.currentScene, state.questStepId,
                state.epilogueCompleted, state.endingChoice);
            return info.IsValid;
        }

        public static bool TryDeleteCheckpoint(string customPath = null)
        {
            string path = string.IsNullOrWhiteSpace(customPath) ? GetDefaultSavePath() : customPath;
            try
            {
                if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
                {
                    File.Delete(path);
                    return true;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[CheckpointSaveProbe] Failed to delete checkpoint '{path}': {ex.Message}");
            }

            return false;
        }
    }
}
