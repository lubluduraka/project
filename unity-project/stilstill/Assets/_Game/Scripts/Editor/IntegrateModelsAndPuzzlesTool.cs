using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MistAndEcho.Core;
using MistAndEcho.Evidence;
using MistAndEcho.Interaction;
using MistAndEcho.Narrative;
using MistAndEcho.Player;
using MistAndEcho.PlayerVisuals;
using MistAndEcho.Puzzles;
using MistAndEcho.Shore;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace MistAndEcho.Editor
{
    public static class IntegrateModelsAndPuzzlesTool
    {
        private const string Root = "Assets/_Game/";
        private const string PropsFolder = Root + "Prefabs/Props/";
        private const string PuzzlesFolder = Root + "Prefabs/Puzzles/";
        private const string EventsFolder = Root + "ScriptableObjects/Events/";
        private const string EvidenceFolder = Root + "ScriptableObjects/Evidence/";
        private const string PlayerPrefabPath = Root + "Prefabs/Player/Player.prefab";
        private const string SandboxScenePath = Root + "Scenes/Sandbox_Test.unity";
        private const string ShoreScenePath = Root + "Scenes/Zone_01_Shore.unity";

        private static readonly string[] PrimitiveScarecrowPartNames =
        {
            "Scarecrow", "Coat", "Sleeves", "Sack", "Brim", "Hat"
        };

        private static readonly string[] PrimitiveFishermanPartNames =
        {
            "Oilskin", "Face", "Beard", "Hat", "Scarf", "Brim", "Boot", "Arm", "Staff"
        };

        private static readonly string[] PrimitiveKeyPartNames =
        {
            "Key shaft", "Bit", "Bow"
        };

        [MenuItem("Tools/Mist & Echo/Integrate Models & Puzzles (TASK-05/06/08)")]
        public static void RunFromMenu()
        {
            RunInternal(exitOnComplete: false);
        }

        public static void RunBatch()
        {
            RunInternal(exitOnComplete: true);
        }

        private static void RunInternal(bool exitOnComplete)
        {
            try
            {
                if (!Application.isBatchMode &&
                    (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()))
                    return;

                AssetPackBuilder.EnsureArtBibleMaterials();

                ConfigurePlayerPrefab();
                RebuildEvidencePickups();
                IntegrateSandboxScene();
                IntegrateShoreScene();

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                string report = AssetPackBuilder.ValidateAssetPack(out List<string> errors);
                if (errors.Count > 0)
                    throw new InvalidOperationException("AssetPack validation failed:\n" + string.Join("\n", errors) + "\n\n" + report);

                Debug.Log("[IntegrateModelsAndPuzzlesTool] Integration and validation PASSED.\n" + report);
                if (exitOnComplete)
                    EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[IntegrateModelsAndPuzzlesTool] Failed:\n{ex}");
                if (exitOnComplete)
                    EditorApplication.Exit(1);
            }
        }

        private static void ConfigurePlayerPrefab()
        {
            var controls = Load<InputActionAsset>(Root + "Scripts/Player/PlayerInputActions.inputactions");
            var overlay = Load<BoolEventChannelSO>(EventsFolder + "OnUIOverlayToggled.asset");
            var flashChannel = Load<VoidEventChannelSO>(EventsFolder + "OnMemoryFlashTriggered.asset");

            using (var scope = new PrefabUtility.EditPrefabContentsScope(PlayerPrefabPath))
            {
                GameObject player = scope.prefabContentsRoot;

                if (!player.TryGetComponent<MemoryFlashController>(out var flash))
                    flash = player.AddComponent<MemoryFlashController>();
                flash.controls = controls;
                flash.overlay = overlay;
                flash.onMemoryFlashTriggered = flashChannel;
                flash.cooldown = 5f;

                Transform ryeVisual = player.transform.Find("PF_Rye_Visual");
                if (ryeVisual == null)
                    throw new InvalidOperationException("Player.prefab is missing PF_Rye_Visual child.");

                if (player.GetComponent<PlayerAnimationBridge>() == null)
                    throw new InvalidOperationException("Player.prefab is missing PlayerAnimationBridge.");

                Transform placeholder = player.transform.Find("VisualRoot");
                if (placeholder != null && placeholder.gameObject.activeSelf)
                    placeholder.gameObject.SetActive(false);
            }
        }

        private static void RebuildEvidencePickups()
        {
            var shoreKey = Load<EvidenceItemSO>(EvidenceFolder + "EV_Key_ShoreGate.asset");
            var letterPart2 = Load<EvidenceItemSO>(EvidenceFolder + "EV_BurnedLetter_Part2.asset");
            EvidenceBuilder.RebuildPickupPrefab(shoreKey);
            EvidenceBuilder.RebuildPickupPrefab(letterPart2);
        }

        private static void IntegrateSandboxScene()
        {
            var scene = EditorSceneManager.OpenScene(SandboxScenePath);

            // 1. Deduplicate MemoryFlashController on Player instance (if added override exists on top of Player.prefab)
            var mover = Object.FindAnyObjectByType<ThirdPersonMover>();
            if (mover != null)
            {
                var controllers = mover.GetComponents<MemoryFlashController>();
                if (controllers.Length > 1)
                {
                    foreach (var c in controllers)
                    {
                        if (PrefabUtility.IsAddedComponentOverride(c))
                            Object.DestroyImmediate(c);
                    }
                }

                var remaining = mover.GetComponents<MemoryFlashController>();
                if (remaining.Length != 1)
                    throw new InvalidOperationException($"Sandbox Player expected 1 MemoryFlashController, found {remaining.Length}.");

                var flash = remaining[0];
                if (flash.controls == null)
                    flash.controls = Load<InputActionAsset>(Root + "Scripts/Player/PlayerInputActions.inputactions");
                if (flash.overlay == null)
                    flash.overlay = Load<BoolEventChannelSO>(EventsFolder + "OnUIOverlayToggled.asset");
                if (flash.onMemoryFlashTriggered == null)
                    flash.onMemoryFlashTriggered = Load<VoidEventChannelSO>(EventsFolder + "OnMemoryFlashTriggered.asset");
                EditorUtility.SetDirty(flash);
            }

            // 2. Replace NPC_ShoreFisherman_Test primitive visuals with PF_Fisherman + PF_KeroseneLantern
            GameObject fisherman = GameObject.Find("NPC_ShoreFisherman_Test");
            if (fisherman != null)
            {
                DestroyNamedChildren(fisherman.transform, new[] { "Coat", "Head", "LanternGlow" });

                if (fisherman.transform.Find("ModelVisual") == null)
                {
                    AttachVisualChild(
                        fisherman.transform,
                        Load<GameObject>(PropsFolder + "PF_Fisherman.prefab"),
                        "ModelVisual",
                        Vector3.zero,
                        Quaternion.identity,
                        Vector3.one,
                        stripLights: false);
                }

                if (fisherman.transform.Find("LanternVisual") == null)
                {
                    AttachVisualChild(
                        fisherman.transform,
                        Load<GameObject>(PropsFolder + "PF_KeroseneLantern.prefab"),
                        "LanternVisual",
                        new Vector3(0.45f, 0f, 0.25f),
                        Quaternion.identity,
                        Vector3.one * 1.4f,
                        stripLights: false);
                }
            }

            // 3. Replace Landmark_Lantern primitive cube with PF_KeroseneLantern
            GameObject landmarkLantern = GameObject.Find("Landmark_Lantern");
            if (landmarkLantern != null)
            {
                StripPrimitiveMeshAndCollider(landmarkLantern);
                if (landmarkLantern.transform.Find("ModelVisual") == null)
                {
                    bool hasExistingLight = landmarkLantern.GetComponent<Light>() != null;
                    AttachVisualChild(
                        landmarkLantern.transform,
                        Load<GameObject>(PropsFolder + "PF_KeroseneLantern.prefab"),
                        "ModelVisual",
                        new Vector3(0f, -0.35f, 0f),
                        Quaternion.identity,
                        Vector3.one * 2.0f,
                        stripLights: hasExistingLight);
                }
            }

            VerifyNoBrokenOrDefaultMaterials(SandboxScenePath);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, SandboxScenePath))
                throw new IOException($"Failed to save '{SandboxScenePath}'.");
        }

        private static void IntegrateShoreScene()
        {
            var scene = EditorSceneManager.OpenScene(ShoreScenePath);

            GameObject beachRoot = GameObject.Find("A  /  Wreck beach");
            GameObject roadRoot = GameObject.Find("B  /  Telegraph road");
            if (beachRoot == null || roadRoot == null)
                throw new InvalidOperationException("Zone_01_Shore is missing expected section roots.");

            // 1. Replace primitive Scarecrow with PF_Scarecrow and perch SM_Crow on CrowPerch
            IntegrateShoreScarecrowAndCrow(roadRoot.transform);

            // 2. Replace primitive Fisherman children with PF_Fisherman
            GameObject fisherman = GameObject.Find("Fisherman");
            if (fisherman != null)
            {
                DestroyNamedChildren(fisherman.transform, PrimitiveFishermanPartNames);
                if (fisherman.transform.Find("ModelVisual") == null)
                {
                    AttachVisualChild(
                        fisherman.transform,
                        Load<GameObject>(PropsFolder + "PF_Fisherman.prefab"),
                        "ModelVisual",
                        Vector3.zero,
                        Quaternion.Euler(0f, 180f, 0f),
                        Vector3.one,
                        stripLights: false);
                }
            }

            // 3. Replace primitive Key_ShoreGate meshes with PF_RustyKey
            GameObject keyGo = GameObject.Find("Key_ShoreGate");
            if (keyGo != null)
            {
                DestroyNamedChildren(keyGo.transform, PrimitiveKeyPartNames);
                if (keyGo.transform.Find("ModelVisual") == null)
                {
                    AttachVisualChild(
                        keyGo.transform,
                        Load<GameObject>(PropsFolder + "PF_RustyKey.prefab"),
                        "ModelVisual",
                        Vector3.zero,
                        Quaternion.Euler(0f, 35f, 90f),
                        Vector3.one * 2.8f,
                        stripLights: false);
                }
            }

            // 4. Add PF_Pier along the shore waterline and PF_LighthouseTower on the misty horizon
            if (beachRoot.transform.Find("ShorePier") == null)
            {
                var pier = (GameObject)PrefabUtility.InstantiatePrefab(
                    Load<GameObject>(PropsFolder + "PF_Pier.prefab"), beachRoot.transform);
                pier.name = "ShorePier";
                pier.transform.position = new Vector3(-11f, -0.35f, -10.5f);
                pier.transform.rotation = Quaternion.Euler(0f, 175f, 0f);
                PrefabUtility.RecordPrefabInstancePropertyModifications(pier.transform);
            }

            if (beachRoot.transform.Find("HorizonLighthouse") == null)
            {
                var lighthouse = (GameObject)PrefabUtility.InstantiatePrefab(
                    Load<GameObject>(PropsFolder + "PF_LighthouseTower.prefab"), beachRoot.transform);
                lighthouse.name = "HorizonLighthouse";
                lighthouse.transform.position = new Vector3(28f, 9.6f, 275f);
                lighthouse.transform.rotation = Quaternion.Euler(0f, -25f, 0f);
                PrefabUtility.RecordPrefabInstancePropertyModifications(lighthouse.transform);
            }

            // 5. Integrate TASK-08 MemoryAnchors & remove old ShoreMarker(Kind.Scarecrow) to avoid double flashes
            IntegrateShoreMemoryAnchors(fisherman != null ? fisherman.transform.position : new Vector3(-1.25f, 10.56f, 197f));

            // 6. Verify single MemoryFlashController on Player in Zone_01_Shore
            var mover = Object.FindAnyObjectByType<ThirdPersonMover>();
            if (mover != null)
            {
                var controllers = mover.GetComponents<MemoryFlashController>();
                if (controllers.Length > 1)
                {
                    foreach (var c in controllers)
                    {
                        if (PrefabUtility.IsAddedComponentOverride(c))
                            Object.DestroyImmediate(c);
                    }
                }
                if (mover.GetComponents<MemoryFlashController>().Length != 1)
                    throw new InvalidOperationException("Zone_01_Shore Player must have exactly 1 MemoryFlashController.");
            }

            VerifyNoBrokenOrDefaultMaterials(ShoreScenePath);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ShoreScenePath))
                throw new IOException($"Failed to save '{ShoreScenePath}'.");
        }

        private static void IntegrateShoreScarecrowAndCrow(Transform roadRoot)
        {
            Transform existingScarecrow = null;
            for (int i = 0; i < roadRoot.childCount; i++)
            {
                Transform child = roadRoot.GetChild(i);
                if (child.name == "Scarecrow")
                {
                    existingScarecrow = child;
                    break;
                }
            }

            Vector3 targetBasePos = new Vector3(0.62671137f, 1.44f, 21f);
            bool alreadyCurated = existingScarecrow != null &&
                PrefabUtility.GetCorrespondingObjectFromSource(existingScarecrow.gameObject) ==
                AssetDatabase.LoadAssetAtPath<GameObject>(PropsFolder + "PF_Scarecrow.prefab");

            if (!alreadyCurated)
            {
                if (existingScarecrow != null)
                {
                    targetBasePos = new Vector3(
                        existingScarecrow.position.x,
                        existingScarecrow.position.y - existingScarecrow.localScale.y * 0.5f,
                        existingScarecrow.position.z);

                    if (Physics.Raycast(existingScarecrow.position + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 8f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        // Avoid hitting the scarecrow's own collider
                        if (!PrimitiveScarecrowPartNames.Contains(hit.collider.name))
                            targetBasePos.y = hit.point.y;
                    }
                }

                // Destroy all primitive Scarecrow pieces near targetBasePos
                var toRemove = new List<GameObject>();
                for (int i = 0; i < roadRoot.childCount; i++)
                {
                    Transform child = roadRoot.GetChild(i);
                    if (!PrimitiveScarecrowPartNames.Contains(child.name))
                        continue;
                    float dx = child.position.x - targetBasePos.x;
                    float dz = child.position.z - targetBasePos.z;
                    if (dx * dx + dz * dz <= 4.0f)
                        toRemove.Add(child.gameObject);
                }

                foreach (var go in toRemove)
                    Object.DestroyImmediate(go);

                var scarecrowPrefab = Load<GameObject>(PropsFolder + "PF_Scarecrow.prefab");
                var scarecrow = (GameObject)PrefabUtility.InstantiatePrefab(scarecrowPrefab, roadRoot);
                scarecrow.name = "Scarecrow";
                scarecrow.transform.position = targetBasePos;
                scarecrow.transform.rotation = Quaternion.Euler(0f, 165f, 0f);
                PrefabUtility.RecordPrefabInstancePropertyModifications(scarecrow.transform);
                existingScarecrow = scarecrow.transform;
            }

            // Perch SM_Crow onto CrowPerch if found
            Transform perch = existingScarecrow != null ? existingScarecrow.Find("CrowPerch") : null;
            if (perch != null)
            {
                for (int i = 0; i < roadRoot.childCount; i++)
                {
                    Transform child = roadRoot.GetChild(i);
                    if (child.GetComponent<ShoreMarker>() == null &&
                        child.GetComponentInChildren<Renderer>(true) != null &&
                        child.name.Contains("Crow", StringComparison.OrdinalIgnoreCase))
                    {
                        child.position = perch.position;
                        child.rotation = existingScarecrow.rotation;
                        PrefabUtility.RecordPrefabInstancePropertyModifications(child);
                        break;
                    }
                }
            }
        }

        private static void IntegrateShoreMemoryAnchors(Vector3 fishermanPos)
        {
            foreach (var marker in Object.FindObjectsByType<ShoreMarker>(FindObjectsInactive.Include))
            {
                if (marker.kind == ShoreMarker.Kind.Scarecrow)
                    Object.DestroyImmediate(marker.gameObject);
            }

            GameObject previous = GameObject.Find("Task08_ShoreMemoryAnchors");
            if (previous != null)
                Object.DestroyImmediate(previous);

            var container = new GameObject("Task08_ShoreMemoryAnchors").transform;
            var anchorPrefab = Load<GameObject>(PuzzlesFolder + "PF_MemoryAnchor.prefab");

            MemoryAnchor PlaceAnchor(string name, Vector3 pos, string id, string whisperKey, bool entryOnce, float triggerRadius)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(anchorPrefab, container);
                instance.name = name;
                instance.transform.position = pos;
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);

                var anchor = instance.GetComponent<MemoryAnchor>();
                anchor.anchorId = id;
                anchor.isActiveAnchor = true;
                anchor.priority = 0;
                anchor.whisperKey = whisperKey;
                anchor.triggerOnceOnEntry = entryOnce;
                PrefabUtility.RecordPrefabInstancePropertyModifications(anchor);

                var sphere = instance.GetComponent<SphereCollider>();
                if (sphere != null)
                {
                    sphere.radius = triggerRadius;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(sphere);
                }

                return anchor;
            }

            PlaceAnchor("MemoryAnchor_Scarecrow", new Vector3(0f, 2.2f, 18.5f), "shore.scarecrow", "shore.echo", true, 5.5f);
            PlaceAnchor("MemoryAnchor_Fisherman", fishermanPos, "shore.fisherman", "memory.shore", false, 2.5f);

            var gateDemo = Object.FindAnyObjectByType<ShoreGateDemo>();
            Vector3 gatePos = gateDemo != null ? gateDemo.transform.position : new Vector3(0f, 10.56f, 236f);
            PlaceAnchor("MemoryAnchor_Gate", gatePos, "shore.gate", "memory.fog", false, 2.5f);
        }

        private static void AttachVisualChild(
            Transform parent,
            GameObject prefab,
            string childName,
            Vector3 localPosition,
            Quaternion localRotation,
            Vector3 localScale,
            bool stripLights)
        {
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            visual.name = childName;
            visual.transform.localPosition = localPosition;
            visual.transform.localRotation = localRotation;
            visual.transform.localScale = localScale;

            if (PrefabUtility.IsPartOfPrefabInstance(visual))
                PrefabUtility.UnpackPrefabInstance(visual, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

            foreach (var col in visual.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(col);

            if (stripLights)
            {
                foreach (var light in visual.GetComponentsInChildren<Light>(true))
                    Object.DestroyImmediate(light);
            }
        }

        private static void DestroyNamedChildren(Transform parent, string[] names)
        {
            var toDestroy = new List<GameObject>();
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (names.Contains(child.name))
                    toDestroy.Add(child.gameObject);
            }
            foreach (var go in toDestroy)
                Object.DestroyImmediate(go);
        }

        private static void StripPrimitiveMeshAndCollider(GameObject go)
        {
            if (go.TryGetComponent<BoxCollider>(out var box))
                Object.DestroyImmediate(box);
            if (go.TryGetComponent<MeshRenderer>(out var mr))
                Object.DestroyImmediate(mr);
            if (go.TryGetComponent<MeshFilter>(out var mf))
                Object.DestroyImmediate(mf);
        }

        private static void VerifyNoBrokenOrDefaultMaterials(string scenePath)
        {
            foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
            {
                foreach (var mat in mr.sharedMaterials)
                {
                    if (mat == null)
                        throw new InvalidOperationException($"Scene '{scenePath}' renderer '{mr.name}' has null material.");
                    if (mat.name.StartsWith("Default-Material", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException($"Scene '{scenePath}' renderer '{mr.name}' uses Default-Material.");
                }
            }
        }

        private static T Load<T>(string path) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new FileNotFoundException(path);
    }
}
