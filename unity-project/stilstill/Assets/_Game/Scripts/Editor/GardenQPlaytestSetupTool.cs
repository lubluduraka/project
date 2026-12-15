using System;
using System.IO;
using System.Linq;
using MistAndEcho.Core;
using MistAndEcho.Evidence;
using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using MistAndEcho.Puzzles;
using MistAndEcho.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MistAndEcho.Editor
{
    /// <summary>
    /// TASK-20 setup &amp; visual capture tool:
    /// - Adds garden localization keys to LocalizationStrings.asset
    /// - Wires MemoryAnchor + MemoryPastLayer onto MemorySockets/garden.turn.cart and garden.turn.swing
    ///   in PF_GardenTrial.prefab (each bound ONLY to its nearest PastBoards segment)
    /// - Adds distant Story exit anchor MemorySockets/garden.exit
    /// - Ensures EventSystem and PF_NarrativeHUD exist in Dev_GardenTrial.unity
    /// - Captures paired before/during-Q screenshots at the same camera angle into vault/Devs/07_Art/TASK-20/
    /// </summary>
    public static class GardenQPlaytestSetupTool
    {
        public const string GardenPrefabPath = "Assets/_Game/Prefabs/Expansion/Gardens/PF_GardenTrial.prefab";
        public const string GardenScenePath = "Assets/_Game/Scenes/Dev_GardenTrial.unity";
        public const string NarrativeHudPrefabPath = "Assets/_Game/Prefabs/UI/PF_NarrativeHUD.prefab";
        public const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";
        public const string WoodClipPath = "Assets/_Game/Art/Audio/SFX/Wood0.ogg";
        public const string AccentMemoryMatPath = "Assets/_Game/Art/Materials/M_AccentMemory_Emissive.mat";

        [MenuItem("Tools/Mist & Echo/Expansion/Wire TASK-20 Garden Q Playtest")]
        public static void WireFromMenu() => RunInternal(captureScreenshots: false, exitOnComplete: false);

        [MenuItem("Tools/Mist & Echo/Expansion/Wire TASK-20 Garden Q Playtest + Capture")]
        public static void WireAndCaptureFromMenu() => RunInternal(captureScreenshots: true, exitOnComplete: false);

        public static void WireBatchMode() => RunInternal(captureScreenshots: false, exitOnComplete: true);

        public static void WireAndCaptureBatchMode() => RunInternal(captureScreenshots: true, exitOnComplete: true);

        private static void RunInternal(bool captureScreenshots, bool exitOnComplete)
        {
            try
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                UpdateLocalizationEntries();
                WireGardenPrefab();
                WireGardenScene();

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                if (captureScreenshots)
                    CaptureGardenComparisonFrames();

                Debug.Log("[GardenQPlaytestSetupTool] TASK-20 wiring complete.");
                if (exitOnComplete)
                    EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[GardenQPlaytestSetupTool] Failed:\n{ex}");
                if (exitOnComplete)
                    EditorApplication.Exit(1);
            }
        }

        private static void UpdateLocalizationEntries()
        {
            var table = AssetDatabase.LoadAssetAtPath<LocalizedStringTableSO>(LocalizationTools.StringTablePath);
            if (table == null)
                throw new FileNotFoundException(LocalizationTools.StringTablePath);

            table.SetEntry(
                "echo.past.boards.sound",
                LocalizationService.DefaultLanguage,
                "[Скрип старых досок над водой]");
            table.SetEntry(
                "echo.past.boards.sound",
                LocalizationService.EnglishLanguage,
                "[Creak of old boards over the water]");

            table.SetEntry(
                "echo.garden.cart",
                LocalizationService.DefaultLanguage,
                "У телеги когда-то лежали сухие доски налево...");
            table.SetEntry(
                "echo.garden.cart",
                LocalizationService.EnglishLanguage,
                "Old boards used to lead left by the cart...");

            table.SetEntry(
                "echo.garden.swing",
                LocalizationService.DefaultLanguage,
                "От качелей тропа сворачивала направо, к калитке.");
            table.SetEntry(
                "echo.garden.swing",
                LocalizationService.EnglishLanguage,
                "From the swings, the path turned right toward the gate.");

            table.SetEntry(
                "echo.garden.exit",
                LocalizationService.DefaultLanguage,
                "Калитка впереди — за ней светится дом.");
            table.SetEntry(
                "echo.garden.exit",
                LocalizationService.EnglishLanguage,
                "The gate ahead — the house light shines beyond it.");

            EditorUtility.SetDirty(table);
        }

        private static void WireGardenPrefab()
        {
            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(GardenPrefabPath);
            if (prefabRoot == null)
                throw new FileNotFoundException(GardenPrefabPath);

            try
            {
                Transform socketsRoot = prefabRoot.transform.Find("MemorySockets");
                Transform pastBoardsRoot = prefabRoot.transform.Find("PastBoards");
                if (socketsRoot == null || pastBoardsRoot == null)
                    throw new InvalidOperationException("PF_GardenTrial must contain MemorySockets and PastBoards.");

                Transform cartLeft = pastBoardsRoot.Find("Cart_Left");
                Transform swingRight = pastBoardsRoot.Find("Swing_Right");
                if (cartLeft == null || swingRight == null)
                    throw new InvalidOperationException("PastBoards/Cart_Left and PastBoards/Swing_Right are required.");

                cartLeft.gameObject.SetActive(false);
                swingRight.gameObject.SetActive(false);

                Material accentMat = AssetDatabase.LoadAssetAtPath<Material>(AccentMemoryMatPath);
                AudioClip woodClip = AssetDatabase.LoadAssetAtPath<AudioClip>(WoodClipPath);

                Transform cartSocket = socketsRoot.Find("garden.turn.cart");
                Transform swingSocket = socketsRoot.Find("garden.turn.swing");
                if (cartSocket == null || swingSocket == null)
                    throw new InvalidOperationException("MemorySockets/garden.turn.cart and garden.turn.swing are required.");

                ConfigureLocalPastJunction(
                    cartSocket,
                    anchorId: "garden.turn.cart",
                    localRadius: 3.5f,
                    priority: 10,
                    whisperKey: "echo.garden.cart",
                    whisperFallbackRu: "У телеги когда-то лежали сухие доски налево...",
                    pastSegment: cartLeft.gameObject,
                    soundSourceLocalPos: new Vector3(-2.4f, -0.75f, 0f),
                    accentMat: accentMat,
                    woodClip: woodClip);

                ConfigureLocalPastJunction(
                    swingSocket,
                    anchorId: "garden.turn.swing",
                    localRadius: 3.5f,
                    priority: 10,
                    whisperKey: "echo.garden.swing",
                    whisperFallbackRu: "От качелей тропа сворачивала направо, к калитке.",
                    pastSegment: swingRight.gameObject,
                    soundSourceLocalPos: new Vector3(0f, -0.75f, 2.4f),
                    accentMat: accentMat,
                    woodClip: woodClip);

                Transform exitSocket = socketsRoot.Find("garden.exit");
                if (exitSocket == null)
                {
                    var exitGo = new GameObject("garden.exit");
                    exitSocket = exitGo.transform;
                    exitSocket.SetParent(socketsRoot, false);
                }
                exitSocket.localPosition = new Vector3(-9.5f, 1.10f, 23.0f);
                exitSocket.localRotation = Quaternion.identity;
                ConfigureStoryAnchor(
                    exitSocket,
                    anchorId: "garden.exit",
                    whisperKey: "echo.garden.exit",
                    whisperFallbackRu: "Калитка впереди — за ней светится дом.",
                    accentMat: accentMat);

                PrefabUtility.SaveAsPrefabAsset(prefabRoot, GardenPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }

        private static void ConfigureLocalPastJunction(
            Transform socket,
            string anchorId,
            float localRadius,
            int priority,
            string whisperKey,
            string whisperFallbackRu,
            GameObject pastSegment,
            Vector3 soundSourceLocalPos,
            Material accentMat,
            AudioClip woodClip)
        {
            if (!socket.TryGetComponent(out MemoryAnchor anchor))
                anchor = socket.gameObject.AddComponent<MemoryAnchor>();
            anchor.anchorId = anchorId;
            anchor.mode = MemoryAnchorMode.Local;
            anchor.isActiveAnchor = true;
            anchor.priority = priority;
            anchor.localRadius = localRadius;
            anchor.viewAngle = 360f;
            anchor.pulseDuration = 3f;
            anchor.triggerOnceOnEntry = false;
            anchor.whisperKey = whisperKey;
            anchor.whisperText = whisperFallbackRu;

            EnsureAnchorVisuals(socket, anchor, accentMat);

            Transform soundSource = socket.Find("SoundSource");
            if (soundSource == null)
            {
                var ssGo = new GameObject("SoundSource");
                soundSource = ssGo.transform;
                soundSource.SetParent(socket, false);
            }
            soundSource.localPosition = soundSourceLocalPos;
            soundSource.localRotation = Quaternion.identity;

            Transform beaconTr = soundSource.Find("SoundBeacon");
            if (beaconTr == null)
            {
                GameObject beaconGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                beaconGo.name = "SoundBeacon";
                beaconTr = beaconGo.transform;
                beaconTr.SetParent(soundSource, false);
            }
            beaconTr.localPosition = Vector3.zero;
            beaconTr.localScale = Vector3.one * 0.22f;
            Collider beaconCol = beaconTr.GetComponent<Collider>();
            if (beaconCol != null)
                Object.DestroyImmediate(beaconCol);
            if (accentMat != null && beaconTr.TryGetComponent(out Renderer beaconRenderer))
                beaconRenderer.sharedMaterial = accentMat;
            beaconTr.gameObject.SetActive(false);

            Transform lightTr = soundSource.Find("SoundBeaconLight");
            if (lightTr == null)
            {
                var lGo = new GameObject("SoundBeaconLight");
                lightTr = lGo.transform;
                lightTr.SetParent(soundSource, false);
            }
            lightTr.localPosition = Vector3.zero;
            if (!lightTr.TryGetComponent(out Light beaconLight))
                beaconLight = lightTr.gameObject.AddComponent<Light>();
            beaconLight.type = LightType.Point;
            beaconLight.range = 4.5f;
            beaconLight.color = Palette.AccentMemory;
            beaconLight.intensity = 2.6f;
            beaconLight.shadows = LightShadows.None;
            beaconLight.enabled = false;

            if (!socket.TryGetComponent(out MemoryPastLayer layer))
                layer = socket.gameObject.AddComponent<MemoryPastLayer>();
            layer.anchor = anchor;
            layer.pastObjects = new[] { pastSegment };
            layer.presentObjectsToHide = Array.Empty<GameObject>();
            layer.applyGhostHighlight = true;
            layer.playLocalSound = true;
            layer.localSoundClip = woodClip;
            layer.localSoundVolume = 0.78f;
            layer.soundMinDistance = 1.5f;
            layer.soundMaxDistance = 14f;
            layer.soundSourcePoint = soundSource;
            layer.soundBeaconVisual = beaconTr.gameObject;
            layer.soundBeaconLight = beaconLight;
            layer.autoCreateBeaconIfMissing = true;
            layer.soundCaptionKey = "echo.past.boards.sound";
            layer.soundCaptionFallbackRu = "[Скрип старых досок над водой]";
            layer.soundCaptionFallbackEn = "[Creak of old boards over the water]";
        }

        private static void ConfigureStoryAnchor(
            Transform socket,
            string anchorId,
            string whisperKey,
            string whisperFallbackRu,
            Material accentMat)
        {
            if (!socket.TryGetComponent(out MemoryAnchor anchor))
                anchor = socket.gameObject.AddComponent<MemoryAnchor>();
            anchor.anchorId = anchorId;
            anchor.mode = MemoryAnchorMode.Story;
            anchor.isActiveAnchor = true;
            anchor.priority = 0;
            anchor.pulseDuration = 3f;
            anchor.triggerOnceOnEntry = false;
            anchor.whisperKey = whisperKey;
            anchor.whisperText = whisperFallbackRu;
            EnsureAnchorVisuals(socket, anchor, accentMat);
        }

        private static void EnsureAnchorVisuals(Transform socket, MemoryAnchor anchor, Material accentMat)
        {
            Transform echoTr = socket.Find("Echo");
            if (echoTr == null)
            {
                GameObject echoGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                echoGo.name = "Echo";
                echoTr = echoGo.transform;
                echoTr.SetParent(socket, false);
            }
            echoTr.localPosition = new Vector3(0f, 0.6f, 0f);
            Collider echoCol = echoTr.GetComponent<Collider>();
            if (echoCol != null)
                Object.DestroyImmediate(echoCol);
            if (accentMat != null && echoTr.TryGetComponent(out Renderer echoRenderer))
                echoRenderer.sharedMaterial = accentMat;
            echoTr.gameObject.SetActive(false);
            anchor.glow = echoTr;

            Transform pulseTr = socket.Find("Pulse");
            if (pulseTr == null)
            {
                var pulseGo = new GameObject("Pulse");
                pulseTr = pulseGo.transform;
                pulseTr.SetParent(socket, false);
            }
            pulseTr.localPosition = new Vector3(0f, 0.6f, 0f);
            if (!pulseTr.TryGetComponent(out Light pulseLight))
                pulseLight = pulseTr.gameObject.AddComponent<Light>();
            pulseLight.type = LightType.Point;
            pulseLight.range = 5f;
            pulseLight.color = Palette.AccentMemory;
            pulseLight.intensity = 1f;
            pulseLight.shadows = LightShadows.None;
            pulseLight.enabled = false;
            anchor.pulseLight = pulseLight;
        }

        private static void WireGardenScene()
        {
            Scene scene = EditorSceneManager.OpenScene(GardenScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
                throw new InvalidOperationException($"Failed to open '{GardenScenePath}'.");

            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                var esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                var uiModule = esGo.GetComponent<InputSystemUIInputModule>();
                var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
                if (actions != null)
                    uiModule.actionsAsset = actions;
                else
                    uiModule.AssignDefaultActions();
            }

            if (Object.FindAnyObjectByType<DialogueManager>(FindObjectsInactive.Include) == null)
            {
                GameObject hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(NarrativeHudPrefabPath);
                if (hudPrefab == null)
                    throw new FileNotFoundException(NarrativeHudPrefabPath);

                PrefabUtility.InstantiatePrefab(hudPrefab, scene);
            }

            if (!EditorSceneManager.SaveScene(scene, GardenScenePath))
                throw new IOException($"Failed to save '{GardenScenePath}'.");
        }

        private static void CaptureGardenComparisonFrames()
        {
            string vaultOutDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../vault/Devs/07_Art/TASK-20"));
            Directory.CreateDirectory(vaultOutDir);

            Scene scene = EditorSceneManager.OpenScene(GardenScenePath, OpenSceneMode.Single);
            MemoryAnchor[] anchors = Object.FindObjectsByType<MemoryAnchor>(FindObjectsInactive.Include);
            MemoryAnchor cartAnchor = anchors.FirstOrDefault(a => a.anchorId == "garden.turn.cart");
            MemoryAnchor swingAnchor = anchors.FirstOrDefault(a => a.anchorId == "garden.turn.swing");
            if (cartAnchor == null || swingAnchor == null)
                throw new InvalidOperationException("Garden anchors not found in Dev_GardenTrial.unity.");

            MemoryPastLayer cartLayer = cartAnchor.GetComponent<MemoryPastLayer>();
            MemoryPastLayer swingLayer = swingAnchor.GetComponent<MemoryPastLayer>();
            Camera mainCam = Camera.main;
            if (mainCam == null)
                throw new InvalidOperationException("Main Camera not found in Dev_GardenTrial.unity.");

            Vector3 origPos = mainCam.transform.position;
            Quaternion origRot = mainCam.transform.rotation;
            float origFov = mainCam.fieldOfView;
            PixelationPreset origPreset = PixelationRuntimeSettings.Preset;
            var brain = mainCam.GetComponent<Unity.Cinemachine.CinemachineBrain>();
            bool origBrainEnabled = brain != null && brain.enabled;
            if (brain != null)
                brain.enabled = false;

            try
            {
                mainCam.fieldOfView = 55f;

                // 1. Cart junction (looking left down Cart_Left from approach)
                mainCam.transform.position = new Vector3(1.1f, 2.15f, 8.6f);
                mainCam.transform.LookAt(new Vector3(-4.2f, 0.35f, 10.45f));

                PixelationRuntimeSettings.SetPreset(PixelationPreset.Retro360p, saveToPrefs: false);
                RenderCameraToPng(mainCam, 640, 360, Path.Combine(vaultOutDir, "CartJunction_BeforeQ_360p.png"));

                cartLayer.PreviewPast();
                RenderCameraToPng(mainCam, 640, 360, Path.Combine(vaultOutDir, "CartJunction_DuringQ_360p.png"));

                PixelationRuntimeSettings.SetPreset(PixelationPreset.Retro270p, saveToPrefs: false);
                RenderCameraToPng(mainCam, 480, 270, Path.Combine(vaultOutDir, "CartJunction_DuringQ_270p.png"));
                cartLayer.RestoreAll();

                // 2. Swing junction (looking right down Swing_Right toward gate)
                mainCam.transform.position = new Vector3(-7.6f, 2.25f, 9.2f);
                mainCam.transform.LookAt(new Vector3(-9.5f, 0.35f, 14.5f));

                PixelationRuntimeSettings.SetPreset(PixelationPreset.Retro360p, saveToPrefs: false);
                RenderCameraToPng(mainCam, 640, 360, Path.Combine(vaultOutDir, "SwingJunction_BeforeQ_360p.png"));

                swingLayer.PreviewPast();
                RenderCameraToPng(mainCam, 640, 360, Path.Combine(vaultOutDir, "SwingJunction_DuringQ_360p.png"));
                swingLayer.RestoreAll();
            }
            finally
            {
                cartLayer?.RestoreAll();
                swingLayer?.RestoreAll();
                PixelationRuntimeSettings.SetPreset(origPreset, saveToPrefs: false);
                mainCam.transform.SetPositionAndRotation(origPos, origRot);
                mainCam.fieldOfView = origFov;
                if (brain != null)
                    brain.enabled = origBrainEnabled;
            }
        }

        private static void RenderCameraToPng(Camera cam, int width, int height, string outputPath)
        {
            RenderTexture rt = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            RenderTexture prevTarget = cam.targetTexture;
            RenderTexture prevActive = RenderTexture.active;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                cam.targetTexture = rt;
                cam.Render();
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                File.WriteAllBytes(outputPath, tex.EncodeToPNG());
                Debug.Log($"[GardenQPlaytestSetupTool] Captured {outputPath}");
            }
            finally
            {
                cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
                RenderTexture.ReleaseTemporary(rt);
                Object.DestroyImmediate(tex);
            }
        }
    }
}
