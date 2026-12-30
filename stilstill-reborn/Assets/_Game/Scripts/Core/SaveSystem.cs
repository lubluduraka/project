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
            return state != null && state.currentScene == scene ? state : null;
        }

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
                if (string.IsNullOrWhiteSpace(state.currentScene) ||
                    state.schemaVersion != GameStateManager.CurrentSchemaVersion)
                    return Invalid("unsupported scene or version");

                if (!ValidPayload(json))
                    return Invalid("malformed checkpoint fields");

                if (!NormalizeIds(state.itemIds) || !NormalizeIds(state.collectedIds) || !NormalizeIds(state.solvedIds))
                    return Invalid("invalid checkpoint data");

                state.storyFlags ??= new List<string>();
                state.loreFlags ??= new List<string>();
                if (!NormalizeIds(state.storyFlags) || !NormalizeIds(state.loreFlags))
                    return Invalid("invalid story/lore flags");

                return state;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or XmlException)
            {
                return Invalid(e.Message);
            }
        }

        // JsonUtility silently coerces null and missing arrays into []. Check the original
        // JSON tokens with the framework reader before accepting a checkpoint.
        private static bool ValidPayload(string json)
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
                    case "storyFlags": case "loreFlags":
                        if (type != "array") return false;
                        readingIds = true;
                        break;
                    case "currentScene":
                        if (type != "string") return false;
                        break;
                    case "schemaVersion":
                        if (type != "number") return false;
                        break;
                }
            }
            return fields.Contains("itemIds") && fields.Contains("collectedIds") && fields.Contains("solvedIds");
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

        public static bool HasSave(string scene, string customPath = null) => Read(scene, customPath) != null;

        public static bool Delete(string customPath = null)
        {
            string path = ResolvePath(customPath);
            try
            {
                string pending = path + ".tmp";
                if (File.Exists(pending)) File.Delete(pending);
                if (File.Exists(path)) File.Delete(path);
                return true;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
            {
                Debug.LogWarning($"Checkpoint could not be deleted: {e.Message}");
                return false;
            }
        }

        private static string ResolvePath(string customPath) =>
            string.IsNullOrWhiteSpace(customPath) ? CheckpointSaveProbe.GetDefaultSavePath() : customPath;

        public static bool Write(GameStateManager state, string customPath = null)
        {
            string path = ResolvePath(customPath);
            string pending = path + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
                File.WriteAllText(pending, JsonUtility.ToJson(state, true));
                if (File.Exists(path)) File.Replace(pending, path, null);
                else File.Move(pending, path);
                return true;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
            {
                Debug.LogWarning($"Checkpoint could not be written: {e.Message}");
                return false;
            }
        }
    }
}
