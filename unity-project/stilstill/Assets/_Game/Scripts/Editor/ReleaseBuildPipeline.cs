using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MistAndEcho.Editor
{
    public static class ReleaseBuildPipeline
    {
        const string Output = "Build/Beta_0.2.0_Windows_x64/MistAndEcho.exe";
        const string IconPath = "Assets/_Game/ScriptableObjects/Evidence/Lighter.png";
        static readonly string[] Story = { "MainMenu", "Zone_01_Shore", "Zone_02_House", "Zone_03_Tower", "Prologue_Cabin" };

        // Also callable with -batchmode -quit -executeMethod MistAndEcho.Editor.ReleaseBuildPipeline.BuildWindows64
        [MenuItem("Tools/Mist & Echo/Build/Build Windows x64")]
        public static void BuildWindows64()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new BuildFailedException("Leave Play Mode before building.");
            var scenes = Story.Select(n => $"Assets/_Game/Scenes/{n}.unity").ToArray();
            var enabled = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            // The editor can retain extra test scenes. Ship story scenes and the additive cabin.
            if (enabled.FirstOrDefault() != scenes[0] ||
                !enabled.Where(s => scenes.Contains(s)).SequenceEqual(scenes) ||
                scenes.Any(path => !AssetDatabase.LoadAssetAtPath<SceneAsset>(path)))
                throw new BuildFailedException("Enable the story scenes in order, starting with " + string.Join(" > ", Story));

            scenes = scenes.Concat(new[] { "Assets/_Game/Dev/SwingBench/TASK24_SwingBench.unity", "Assets/_Game/Dev/StationLedgerBench/TASK30_StationLedgerBench.unity" }).ToArray();
            var version = PlayerSettings.bundleVersion;
            var target = NamedBuildTarget.Standalone;
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (!icon) throw new BuildFailedException("Missing build icon " + IconPath);
            var backend = PlayerSettings.GetScriptingBackend(target);
            var name = PlayerSettings.productName;
            var width = PlayerSettings.defaultScreenWidth;
            var height = PlayerSettings.defaultScreenHeight;
            var icons = PlayerSettings.GetIcons(target, IconKind.Any);
            var sizes = PlayerSettings.GetIconSizes(target, IconKind.Any);
            try
            {
                PlayerSettings.SetScriptingBackend(target, ScriptingImplementation.Mono2x);
                PlayerSettings.productName = "Mist & Echo";
                PlayerSettings.bundleVersion = "0.2.0";
                PlayerSettings.defaultScreenWidth = 1920;
                PlayerSettings.defaultScreenHeight = 1080;
                PlayerSettings.SetIcons(target, sizes.Select(_ => icon).ToArray(), IconKind.Any);
                Directory.CreateDirectory(Path.GetDirectoryName(Output));
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes, locationPathName = Output,
                    target = BuildTarget.StandaloneWindows64, options = BuildOptions.StrictMode
                });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new BuildFailedException($"Windows x64 build failed ({report.summary.totalErrors} errors).");
                Debug.Log($"[TASK-100] Built {Output} ({report.summary.totalSize} bytes, {report.summary.totalWarnings} warnings).");
            }
            finally
            {
                PlayerSettings.productName = name;
                PlayerSettings.bundleVersion = version;
                PlayerSettings.defaultScreenWidth = width;
                PlayerSettings.defaultScreenHeight = height;
                PlayerSettings.SetScriptingBackend(target, backend);
                PlayerSettings.SetIcons(target, icons, IconKind.Any);
            }
        }
    }
}
