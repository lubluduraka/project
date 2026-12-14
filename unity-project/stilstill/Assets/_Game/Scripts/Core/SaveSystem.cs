using System;
using System.IO;
using MistAndEcho.UI;
using UnityEngine;

namespace MistAndEcho.Core
{
    public static class SaveSystem
    {
        public static GameStateManager Read(string scene)
        {
            string path = CheckpointSaveProbe.GetDefaultSavePath();
            if (!File.Exists(path)) return null;
            try
            {
                var state = JsonUtility.FromJson<GameStateManager>(File.ReadAllText(path));
                if (state?.currentScene == scene && state.itemIds != null &&
                    state.itemIds.Contains("ColdLighter") && state.collectedIds != null &&
                    state.solvedIds != null)
                    return state;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
            {
                Debug.LogWarning($"Checkpoint could not be read: {e.Message}");
            }
            return null;
        }

        public static void Write(GameStateManager state)
        {
            string path = CheckpointSaveProbe.GetDefaultSavePath();
            string pending = path + ".tmp";
            try
            {
                Directory.CreateDirectory(Application.persistentDataPath);
                File.WriteAllText(pending, JsonUtility.ToJson(state, true));
                if (File.Exists(path)) File.Replace(pending, path, null);
                else File.Move(pending, path);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning($"Checkpoint could not be written: {e.Message}");
            }
        }
    }
}
