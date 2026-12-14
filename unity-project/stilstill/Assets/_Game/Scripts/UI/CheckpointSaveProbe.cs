using System;
using System.IO;
using UnityEngine;

namespace MistAndEcho.UI
{
    /// <summary>
    /// Fault-tolerant checkpoint save reader/deleter aligned with TASK-11's save_slot_0.json format.
    /// Allows TASK-10 MainMenuUI and PauseMenuController to safely handle missing, valid, and
    /// corrupted checkpoint files before TASK-11's full SaveSystem is implemented.
    /// </summary>
    public static class CheckpointSaveProbe
    {
        public const string DefaultSaveFileName = "save_slot_0.json";
        public const string DefaultStartSceneName = "Zone_01_Shore";

        [Serializable]
        private struct SavePayloadEnvelope
        {
            public string currentScene;
            public string sceneName;
            public string questStepId;
        }

        public readonly struct CheckpointInfo
        {
            public readonly string SceneName;
            public readonly string QuestStepId;

            public CheckpointInfo(string sceneName, string questStepId)
            {
                SceneName = sceneName ?? string.Empty;
                QuestStepId = questStepId ?? string.Empty;
            }

            public bool IsValid => !string.IsNullOrWhiteSpace(SceneName);
        }

        public static string GetDefaultSavePath()
        {
            return Path.Combine(Application.persistentDataPath, DefaultSaveFileName);
        }

        public static bool HasValidCheckpoint(string customPath = null)
        {
            return TryReadValidCheckpoint(out _, customPath);
        }

        public static bool TryReadValidCheckpoint(out CheckpointInfo info, string customPath = null)
        {
            info = default;
            string path = string.IsNullOrWhiteSpace(customPath) ? GetDefaultSavePath() : customPath;

            try
            {
                if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                    return false;

                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json))
                {
                    Debug.LogWarning($"[CheckpointSaveProbe] Save file '{path}' is empty and will be ignored.");
                    return false;
                }

                string trimmed = json.Trim();
                if (!trimmed.StartsWith("{", StringComparison.Ordinal) || !trimmed.EndsWith("}", StringComparison.Ordinal))
                {
                    Debug.LogWarning($"[CheckpointSaveProbe] Save file '{path}' is malformed and will be ignored.");
                    return false;
                }

                SavePayloadEnvelope payload = JsonUtility.FromJson<SavePayloadEnvelope>(trimmed);
                string resolvedScene = !string.IsNullOrWhiteSpace(payload.currentScene)
                    ? payload.currentScene.Trim()
                    : (payload.sceneName != null ? payload.sceneName.Trim() : string.Empty);

                if (string.IsNullOrWhiteSpace(resolvedScene))
                {
                    Debug.LogWarning($"[CheckpointSaveProbe] Save file '{path}' has no valid scene name and will be ignored.");
                    return false;
                }

                info = new CheckpointInfo(resolvedScene, payload.questStepId);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[CheckpointSaveProbe] Failed to read checkpoint '{path}': {ex.Message}");
                info = default;
                return false;
            }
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
