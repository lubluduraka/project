using System;
using System.IO;
using System.Linq;
using MistAndEcho.Audio;
using MistAndEcho.Core;
using MistAndEcho.Puzzles;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MistAndEcho.Editor
{
    /// <summary>
    /// TASK-19 setup & visual review tool:
    /// - Builds M_PastBoardsGhost.mat and Assets/_Game/Prefabs/Expansion/Memory/PF_MemoryPastBoardsExample.prefab
    /// - Wires MemoryPastLayer onto Task16_GardenSwing in Sandbox_Test.unity with PastBoards, PresentReeds, and SoundSource
    /// - Captures 3 before/during/after 1920x1080 frames into Temp/UIReview/Task19/
    /// </summary>
    public static class MemoryPastLayerSetupTool
    {
        public const string MemoryFolder = "Assets/_Game/Prefabs/Expansion/Memory";
        public const string GhostMatPath = MemoryFolder + "/M_PastBoardsGhost.mat";
        public const string ExamplePrefabPath = MemoryFolder + "/PF_MemoryPastBoardsExample.prefab";
        public const string BaseAnchorPrefabPath = "Assets/_Game/Prefabs/Puzzles/PF_MemoryAnchor.prefab";
        public const string SandboxScenePath = "Assets/_Game/Scenes/Sandbox_Test.unity";
        public const string WoodClipPath = "Assets/_Game/Art/Audio/SFX/Wood0.ogg";
        public const string FoliageMatPath = "Assets/_Game/Art/Materials/M_FoliageDry.mat";
        public const string AccentMemoryMatPath = "Assets/_Game/Art/Materials/M_AccentMemory_Emissive.mat";

        [MenuItem("Tools/Mist & Echo/Expansion/Build TASK-19 Past Layer Example")]
        public static void BuildFromMenu() => BuildInternal(captureReview: false, exitOnComplete: false);

        [MenuItem("Tools/Mist & Echo/Expansion/Build TASK-19 Past Layer Example + Capture")]
        public static void BuildAndCaptureFromMenu() => BuildInternal(captureReview: true, exitOnComplete: false);

        public static void BuildBatchMode() => BuildInternal(captureReview: false, exitOnComplete: true);

        public static void BuildAndCaptureBatchMode() => BuildInternal(captureReview: true, exitOnComplete: true);

        private static void BuildInternal(bool captureReview, bool exitOnComplete)
        {
            try
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                EnsureFolderExists(MemoryFolder);

                Material ghostMat = CreateOrUpdateGhostBoardMaterial();
                Material foliageMat = AssetDatabase.LoadAssetAtPath<Material>(FoliageMatPath);
                Material beaconMat = AssetDatabase.LoadAssetAtPath<Material>(AccentMemoryMatPath);
                AudioClip woodClip = AssetDatabase.LoadAssetAtPath<AudioClip>(WoodClipPath);

                BuildExamplePrefab(ghostMat, foliageMat, beaconMat, woodClip);
                WireSandboxExample(ghostMat, foliageMat, beaconMat, woodClip);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                Debug.Log("[MemoryPastLayerSetupTool] Built TASK-19 example prefab and Sandbox_Test stand.");

                if (captureReview)
                    CaptureReviewFrames();

                if (exitOnComplete)
                    EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[MemoryPastLayerSetupTool] Failed:\n{ex}");
                if (exitOnComplete)
                    EditorApplication.Exit(1);
            }
        }

        private static Material CreateOrUpdateGhostBoardMaterial()
        {
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(GhostMatPath);
            if (mat == null)
            {
                mat = new Material(litShader);
                AssetDatabase.CreateAsset(mat, GhostMatPath);
            }
            else if (mat.shader != litShader)
            {
                mat.shader = litShader;
            }

            Color baseTint = Color.Lerp(Palette.TimberDark, Palette.AccentMemory, 0.35f);
            mat.SetColor("_BaseColor", baseTint);
            mat.SetColor("_Color", baseTint);
            mat.SetFloat("_Smoothness", 0.12f);
            mat.SetFloat("_Metallic", 0f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", Palette.AccentMemory * 0.25f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void BuildExamplePrefab(Material ghostMat, Material foliageMat, Material beaconMat, AudioClip woodClip)
        {
            GameObject baseAnchor = AssetDatabase.LoadAssetAtPath<GameObject>(BaseAnchorPrefabPath);
            if (baseAnchor == null)
                throw new FileNotFoundException(BaseAnchorPrefabPath);

            GameObject root = (GameObject)PrefabUtility.InstantiatePrefab(baseAnchor);
            PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            root.name = "PF_MemoryPastBoardsExample";
            try
            {
                MemoryAnchor anchor = root.GetComponent<MemoryAnchor>();
                anchor.mode = MemoryAnchorMode.Local;
                anchor.anchorId = "garden.turn.boards_example";
                anchor.isActiveAnchor = true;
                anchor.priority = 10;
                anchor.localRadius = 3f;
                anchor.viewAngle = 360f;
                anchor.pulseDuration = 3f;
                anchor.whisperKey = "echo.pier";

                var stand = BuildBoardsHierarchy(root.transform, ghostMat, foliageMat, beaconMat);
                MemoryPastLayer layer = root.AddComponent<MemoryPastLayer>();
                ConfigurePastLayer(layer, anchor, stand.pastBoards, stand.presentReeds, stand.soundSource, stand.beaconVisual, stand.beaconLight, woodClip);

                PrefabUtility.SaveAsPrefabAsset(root, ExamplePrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void WireSandboxExample(Material ghostMat, Material foliageMat, Material beaconMat, AudioClip woodClip)
        {
            Scene scene = EditorSceneManager.OpenScene(SandboxScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
                throw new InvalidOperationException($"Failed to open '{SandboxScenePath}'.");

            MemoryAnchor swingAnchor = UnityEngine.Object.FindObjectsByType<MemoryAnchor>()
                .FirstOrDefault(a => a.anchorId == "garden.turn.swing");
            if (swingAnchor == null)
                throw new InvalidOperationException("Task16_GardenSwing (garden.turn.swing) not found in Sandbox_Test.unity.");

            GameObject oldStand = GameObject.Find("Task19_PastBoardsStand");
            if (oldStand != null)
                UnityEngine.Object.DestroyImmediate(oldStand);

            GameObject standRoot = new GameObject("Task19_PastBoardsStand");
            standRoot.transform.position = swingAnchor.transform.position;
            standRoot.transform.rotation = Quaternion.Euler(0f, 90f, 0f);

            var stand = BuildBoardsHierarchy(standRoot.transform, ghostMat, foliageMat, beaconMat);

            MemoryPastLayer layer = swingAnchor.GetComponent<MemoryPastLayer>();
            if (layer == null)
                layer = swingAnchor.gameObject.AddComponent<MemoryPastLayer>();

            ConfigurePastLayer(layer, swingAnchor, stand.pastBoards, stand.presentReeds, stand.soundSource, stand.beaconVisual, stand.beaconLight, woodClip);
            EditorUtility.SetDirty(swingAnchor);
            EditorUtility.SetDirty(layer);

            if (!EditorSceneManager.SaveScene(scene, SandboxScenePath))
                throw new IOException($"Failed to save '{SandboxScenePath}'.");
        }

        private static (GameObject pastBoards, GameObject presentReeds, Transform soundSource, GameObject beaconVisual, Light beaconLight)
            BuildBoardsHierarchy(Transform parent, Material ghostMat, Material foliageMat, Material beaconMat)
        {
            GameObject pastBoards = new GameObject("PastBoards");
            pastBoards.transform.SetParent(parent, false);
            pastBoards.transform.localPosition = Vector3.zero;

            for (int i = 0; i < 6; i++)
            {
                GameObject plank = GameObject.CreatePrimitive(PrimitiveType.Cube);
                plank.name = $"PastBoard_{i + 1:00}";
                plank.transform.SetParent(pastBoards.transform, false);
                float yaw = (i % 2 == 0 ? 1.8f : -1.5f);
                plank.transform.localPosition = new Vector3((i % 2 == 0 ? -0.04f : 0.04f), 0.05f, 1.0f + i * 0.54f);
                plank.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                plank.transform.localScale = new Vector3(1.18f, 0.06f, 0.42f);

                Collider col = plank.GetComponent<Collider>();
                if (col != null)
                    UnityEngine.Object.DestroyImmediate(col);
                if (ghostMat != null && plank.TryGetComponent(out Renderer r))
                    r.sharedMaterial = ghostMat;
            }
            pastBoards.SetActive(false);

            GameObject presentReeds = new GameObject("PresentReeds");
            presentReeds.transform.SetParent(parent, false);
            presentReeds.transform.localPosition = Vector3.zero;

            for (int i = 0; i < 4; i++)
            {
                GameObject reed = GameObject.CreatePrimitive(PrimitiveType.Cube);
                reed.name = $"PresentReed_{i + 1:00}";
                reed.transform.SetParent(presentReeds.transform, false);
                reed.transform.localPosition = new Vector3(i % 2 == 0 ? -0.45f : 0.45f, 0.28f, 1.25f + i * 0.65f);
                reed.transform.localRotation = Quaternion.Euler(i % 2 == 0 ? 7f : -6f, i * 25f, 5f);
                reed.transform.localScale = new Vector3(0.08f, 0.56f, 0.08f);

                Collider col = reed.GetComponent<Collider>();
                if (col != null)
                    UnityEngine.Object.DestroyImmediate(col);
                if (foliageMat != null && reed.TryGetComponent(out Renderer r))
                    r.sharedMaterial = foliageMat;
            }
            presentReeds.SetActive(true);

            GameObject soundSourceGo = new GameObject("SoundSource");
            soundSourceGo.transform.SetParent(parent, false);
            soundSourceGo.transform.localPosition = new Vector3(0f, 0.78f, 2.35f);

            GameObject beaconGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            beaconGo.name = "SoundBeacon";
            beaconGo.transform.SetParent(soundSourceGo.transform, false);
            beaconGo.transform.localPosition = Vector3.zero;
            beaconGo.transform.localScale = Vector3.one * 0.22f;
            Collider beaconCol = beaconGo.GetComponent<Collider>();
            if (beaconCol != null)
                UnityEngine.Object.DestroyImmediate(beaconCol);
            if (beaconMat != null && beaconGo.TryGetComponent(out Renderer br))
                br.sharedMaterial = beaconMat;
            beaconGo.SetActive(false);

            GameObject lightGo = new GameObject("SoundBeaconLight");
            lightGo.transform.SetParent(soundSourceGo.transform, false);
            lightGo.transform.localPosition = Vector3.zero;
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 4.5f;
            light.color = Palette.AccentMemory;
            light.intensity = 2.6f;
            light.shadows = LightShadows.None;
            light.enabled = false;

            return (pastBoards, presentReeds, soundSourceGo.transform, beaconGo, light);
        }

        private static void ConfigurePastLayer(
            MemoryPastLayer layer,
            MemoryAnchor anchor,
            GameObject pastBoards,
            GameObject presentReeds,
            Transform soundSource,
            GameObject beaconVisual,
            Light beaconLight,
            AudioClip woodClip)
        {
            layer.anchor = anchor;
            layer.pastObjects = new[] { pastBoards };
            layer.presentObjectsToHide = new[] { presentReeds };
            layer.applyGhostHighlight = true;
            layer.playLocalSound = true;
            layer.localSoundClip = woodClip;
            layer.localSoundVolume = 0.78f;
            layer.soundMinDistance = 1.5f;
            layer.soundMaxDistance = 14f;
            layer.soundSourcePoint = soundSource;
            layer.soundBeaconVisual = beaconVisual;
            layer.soundBeaconLight = beaconLight;
            layer.autoCreateBeaconIfMissing = true;
            layer.soundCaptionKey = "echo.past.boards.sound";
            layer.soundCaptionFallbackRu = "[Скрип старых досок над водой]";
            layer.soundCaptionFallbackEn = "[Creak of old boards over the water]";
        }

        private static void CaptureReviewFrames()
        {
            string reviewDir = Path.GetFullPath("Temp/UIReview/Task19");
            Directory.CreateDirectory(reviewDir);

            Scene scene = EditorSceneManager.OpenScene(SandboxScenePath, OpenSceneMode.Single);
            MemoryAnchor swingAnchor = UnityEngine.Object.FindObjectsByType<MemoryAnchor>()
                .FirstOrDefault(a => a.anchorId == "garden.turn.swing");
            MemoryPastLayer layer = swingAnchor != null ? swingAnchor.GetComponent<MemoryPastLayer>() : null;
            if (layer == null)
                throw new InvalidOperationException("Task16_GardenSwing MemoryPastLayer missing.");

            GameObject camGo = new GameObject("Task19ReviewCam");
            try
            {
                Transform camBasis = GameObject.Find("Task19_PastBoardsStand")?.transform ?? swingAnchor.transform;
                Camera cam = camGo.AddComponent<Camera>();
                cam.transform.position = camBasis.TransformPoint(new Vector3(-2.35f, 1.95f, -1.25f));
                cam.transform.LookAt(camBasis.TransformPoint(new Vector3(0f, 0.35f, 2.35f)));
                cam.fieldOfView = 55f;

                RenderToPng(cam, Path.Combine(reviewDir, "01_before_flash.png"));

                layer.PreviewPast();
                RenderToPng(cam, Path.Combine(reviewDir, "02_during_flash.png"));

                layer.RestoreAll();
                RenderToPng(cam, Path.Combine(reviewDir, "03_after_flash.png"));
            }
            finally
            {
                layer.RestoreAll();
                UnityEngine.Object.DestroyImmediate(camGo);
            }
        }

        private static void RenderToPng(Camera cam, string outPath)
        {
            const int w = 1920;
            const int h = 1080;
            RenderTexture rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
            RenderTexture prevTarget = cam.targetTexture;
            RenderTexture prevActive = RenderTexture.active;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            try
            {
                cam.targetTexture = rt;
                cam.Render();
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                File.WriteAllBytes(outPath, tex.EncodeToPNG());
                Debug.Log($"[MemoryPastLayerSetupTool] Saved capture -> {outPath}");
            }
            finally
            {
                cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
                RenderTexture.ReleaseTemporary(rt);
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }

        private static void EnsureFolderExists(string assetFolderPath)
        {
            string normalized = assetFolderPath.Replace("\\", "/").TrimEnd('/');
            if (AssetDatabase.IsValidFolder(normalized))
                return;

            string[] parts = normalized.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
