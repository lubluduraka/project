using System;
using System.IO;
using MistAndEcho.Core;
using UnityEngine;

namespace MistAndEcho.UI
{
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class CheckpointSaveProbe
    {
        public const string DefaultSaveFileName = "mechanics.json";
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

    }
}
