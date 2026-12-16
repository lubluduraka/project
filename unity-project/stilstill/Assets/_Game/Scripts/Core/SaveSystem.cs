using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Xml;
using MistAndEcho.UI;
using UnityEngine;

namespace MistAndEcho.Core
{
    public static class SaveSystem
    {
        public static GameStateManager Read(string scene, string customPath = null)
        {
            var state = ReadSnapshot(customPath);
            return state != null && state.currentScene == scene && !state.epilogueCompleted ? state : null;
        }

        // One parser for Continue, pause, and actual loading. A finished run is retained for
        // the overwrite prompt, but is never a resume point inside the last cabin.
        internal static GameStateManager ReadSnapshot(string customPath)
        {
            string path = ResolvePath(customPath);
            if (!File.Exists(path)) return null;
            try
            {
                string json = File.ReadAllText(path).Trim();
                if (json.Length < 2 || json[0] != '{' || json[^1] != '}')
                    return Invalid("empty or malformed JSON");

                // Explicit zero distinguishes files written before versioning from new runs.
                var state = new GameStateManager { schemaVersion = 0 };
                JsonUtility.FromJsonOverwrite(json, state);
                if (state.currentScene is not (SceneLoader.Shore or SceneLoader.House or SceneLoader.Tower) ||
                    state.schemaVersion < 0 || state.schemaVersion > GameStateManager.CurrentSchemaVersion)
                    return Invalid("unsupported scene or version");

                if (!ValidPayload(json, state.schemaVersion))
                    return Invalid("malformed checkpoint fields");

                GameStateManager.MigrateLegacyState(state);
                if (!NormalizeIds(state.itemIds) || !NormalizeIds(state.collectedIds) || !NormalizeIds(state.solvedIds) ||
                    !SwingPhotoStates.IsValid(state.swingPhotoState) ||
                    state.endingChoice is not ("" or GameStateManager.EndingA or GameStateManager.EndingB))
                    return Invalid("invalid checkpoint data");

                if (state.swingJarMemory) state.Solve(StoryFactIds.SwingJar);
                state.swingJarMemory = state.Solved(StoryFactIds.SwingJar);
                if (state.ShoreKeyReturned) state.itemIds.Remove(GameStateManager.ShoreKey);
                if (!state.Solved(StoryFactIds.Truth)) state.solvedIds.Remove(StoryFactIds.TicketInspected);
                return state;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or XmlException)
            {
                return Invalid(e.Message);
            }
        }

        // JsonUtility silently coerces null and missing arrays into []. Check the original
        // JSON tokens with the framework reader before accepting a checkpoint.
        private static bool ValidPayload(string json, int version)
        {
            var fields = new HashSet<string>();
            using var reader = JsonReaderWriterFactory.CreateJsonReader(Encoding.UTF8.GetBytes(json), new XmlDictionaryReaderQuotas());
            bool readingIds = false;
            while (reader.Read())
            {
                if (reader.NodeType != XmlNodeType.Element) continue;
                if (readingIds && reader.Depth == 2 && reader.GetAttribute("type") != "string") return false;
                if (reader.Depth != 1) continue;
                readingIds = false;
                string name = reader.LocalName;
                if (!fields.Add(name)) return false;
                string type = reader.GetAttribute("type");
                switch (name)
                {
                    case "itemIds": case "collectedIds": case "solvedIds":
                        if (type != "array") return false;
                        readingIds = true;
                        break;
                    case "currentScene": case "questStepId": case "prologueStage":
                    case "swingPhotoState": case "endingChoice":
                        if (type != "string") return false;
                        break;
                    case "schemaVersion":
                        if (type != "number") return false;
                        break;
                    case "swingJarMemory": case "swingPhotoRecorded": case "epilogueCompleted":
                        if (type != "boolean") return false;
                        break;
                }
            }
            return version < GameStateManager.CurrentSchemaVersion ||
                   (fields.Contains("itemIds") && fields.Contains("collectedIds") && fields.Contains("solvedIds"));
        }

        private static GameStateManager Invalid(string reason)
        {
            Debug.LogWarning($"[CheckpointSaveProbe] Cannot read checkpoint: {reason}");
            return null;
        }

        private static bool NormalizeIds(List<string> ids)
        {
            if (ids == null || ids.Exists(string.IsNullOrWhiteSpace)) return false;
            var seen = new HashSet<string>();
            ids.RemoveAll(id => !seen.Add(id));
            return true;
        }

        private static string ResolvePath(string customPath) =>
            string.IsNullOrWhiteSpace(customPath) ? CheckpointSaveProbe.GetDefaultSavePath() : customPath;

        public static void Write(GameStateManager state, string customPath = null)
        {
            string path = ResolvePath(customPath);
            string pending = path + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
                File.WriteAllText(pending, JsonUtility.ToJson(state, true));
                if (File.Exists(path)) File.Replace(pending, path, null);
                else File.Move(pending, path);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
            {
                Debug.LogWarning($"Checkpoint could not be written: {e.Message}");
            }
        }
    }
}
