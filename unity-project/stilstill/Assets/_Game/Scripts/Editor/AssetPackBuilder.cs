using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using MistAndEcho.Core;
using UnityEditor;
using UnityEditor.Animations;
using MistAndEcho.Localization;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MistAndEcho.Editor
{
    /// <summary>
    /// TASK-06 asset pack pipeline:
    /// - Ensures canonical Art Bible URP materials (including translucent M_GlassMist).
    /// - Reimports all curated models in Assets/_Game/Art/Models/ through PaletteModelImporter.
    /// - Generates clean ready-to-place Prefabs in Assets/_Game/Prefabs/Props/ and PF_Rye_Visual.
    /// - Validates zero Default-Material / broken shaders, compact Git size, and Humanoid character animations.
    /// </summary>
    public static class AssetPackBuilder
    {
        private const string ModelsFolder = "Assets/_Game/Art/Models";
        private const string MaterialsFolder = "Assets/_Game/Art/Materials";
        private const string PropsPrefabsFolder = "Assets/_Game/Prefabs/Props";
        private const string PlayerPrefabsFolder = "Assets/_Game/Prefabs/Player";
        private const string UrpLitShaderName = "Universal Render Pipeline/Lit";

        private const long MaxModelsDirectoryBytes = 15L * 1024L * 1024L; // 15 MB hard budget
        private const int MaxAllowedTextureSize = 1024; // No 4K/2K bloat in Art/Models

        private static readonly string[] ExpectedAnimationClips =
        {
            "Idle", "Walk", "Run",
            "Interact", "PickupLow", "PickupMid", "ReadNote", "TalkListen", "UnlockDoor", "OperatePuzzle",
            "Inspect", "MemoryFlash", "TurnLeft", "TurnRight", "WakeUpShore"
        };

        private enum ColliderKind
        {
            None,
            Box,
            Capsule,
            MeshConvex,
            MeshConcave
        }

        private readonly struct PropPrefabSpec
        {
            public readonly string ModelPath;
            public readonly string PrefabPath;
            public readonly ColliderKind Collider;
            public readonly bool AddWarmLanternLight;

            public PropPrefabSpec(
                string modelPath,
                string prefabPath,
                ColliderKind collider,
                bool addWarmLanternLight = false)
            {
                ModelPath = modelPath;
                PrefabPath = prefabPath;
                Collider = collider;
                AddWarmLanternLight = addWarmLanternLight;
            }
        }

        private static readonly PropPrefabSpec[] PropSpecs =
        {
            new PropPrefabSpec(ModelsFolder + "/Environment/SM_Scarecrow.fbx",
                PropsPrefabsFolder + "/PF_Scarecrow.prefab", ColliderKind.Capsule),
            new PropPrefabSpec(ModelsFolder + "/Environment/SM_LighthouseTower.fbx",
                PropsPrefabsFolder + "/PF_LighthouseTower.prefab", ColliderKind.MeshConcave),
            new PropPrefabSpec(ModelsFolder + "/Environment/SM_Pier.fbx",
                PropsPrefabsFolder + "/PF_Pier.prefab", ColliderKind.MeshConcave),
            new PropPrefabSpec(ModelsFolder + "/Props/SM_ColdLighter.fbx",
                PropsPrefabsFolder + "/PF_ColdLighter.prefab", ColliderKind.Box),
            new PropPrefabSpec(ModelsFolder + "/Props/SM_RustyKey.fbx",
                PropsPrefabsFolder + "/PF_RustyKey.prefab", ColliderKind.Box),
            new PropPrefabSpec(ModelsFolder + "/Props/SM_RustyKey_Attic.fbx",
                PropsPrefabsFolder + "/PF_RustyKey_Attic.prefab", ColliderKind.Box),
            new PropPrefabSpec(ModelsFolder + "/Props/SM_Fisherman.fbx",
                PropsPrefabsFolder + "/PF_Fisherman.prefab", ColliderKind.Capsule),
            new PropPrefabSpec(ModelsFolder + "/Props/SM_Neighbour.fbx",
                PropsPrefabsFolder + "/PF_Neighbour.prefab", ColliderKind.Capsule),
            new PropPrefabSpec(ModelsFolder + "/Props/SM_Keeper.fbx",
                PropsPrefabsFolder + "/PF_Keeper.prefab", ColliderKind.Capsule),
            new PropPrefabSpec(
                ModelsFolder + "/Props/SM_KeroseneLantern.fbx",
                PropsPrefabsFolder + "/PF_KeroseneLantern.prefab",
                ColliderKind.Box,
                addWarmLanternLight: true),
            new PropPrefabSpec(
                ModelsFolder + "/Props/SM_LanternPost.fbx",
                PropsPrefabsFolder + "/PF_LanternPost.prefab",
                ColliderKind.Box),
            new PropPrefabSpec(
                ModelsFolder + "/Props/SM_CipherBox.fbx",
                PropsPrefabsFolder + "/PF_CipherBox.prefab",
                ColliderKind.Box),
            new PropPrefabSpec(
                ModelsFolder + "/Environment/SM_BoatWreck.fbx",
                PropsPrefabsFolder + "/PF_BoatWreck.prefab",
                ColliderKind.MeshConvex),
            new PropPrefabSpec(
                ModelsFolder + "/Environment/SM_BurnedHouseRuin.fbx",
                PropsPrefabsFolder + "/PF_BurnedHouseRuin.prefab",
                ColliderKind.MeshConcave),
            new PropPrefabSpec(
                ModelsFolder + "/Environment/SM_UtilityPole.fbx",
                PropsPrefabsFolder + "/PF_UtilityPole.prefab",
                ColliderKind.Capsule),
            new PropPrefabSpec(
                ModelsFolder + "/Environment/SM_FenceSection.fbx",
                PropsPrefabsFolder + "/PF_FenceSection.prefab",
                ColliderKind.Box),
            new PropPrefabSpec(
                ModelsFolder + "/Environment/SM_WoodPlanks.fbx",
                PropsPrefabsFolder + "/PF_WoodPlanks.prefab",
                ColliderKind.Box),
            new PropPrefabSpec(
                ModelsFolder + "/Environment/SM_Rock_A.fbx",
                PropsPrefabsFolder + "/PF_Rock_A.prefab",
                ColliderKind.MeshConvex),
            new PropPrefabSpec(
                ModelsFolder + "/Environment/SM_Rock_B.fbx",
                PropsPrefabsFolder + "/PF_Rock_B.prefab",
                ColliderKind.MeshConvex),
            new PropPrefabSpec(
                ModelsFolder + "/Environment/SM_GrassTuft_A.fbx",
                PropsPrefabsFolder + "/PF_GrassTuft_A.prefab",
                ColliderKind.None),
            new PropPrefabSpec(
                ModelsFolder + "/Environment/SM_GrassTuft_B.fbx",
                PropsPrefabsFolder + "/PF_GrassTuft_B.prefab",
                ColliderKind.None),
            new PropPrefabSpec(
                ModelsFolder + "/Wildlife/SM_Crow.fbx",
                PropsPrefabsFolder + "/PF_Crow.prefab",
                ColliderKind.None),
        };

        [MenuItem("Tools/Mist & Echo/TASK-06/Reimport Models & Build Prop Prefabs")]
        public static void BuildAllFromMenu()
        {
            RunBuildAndValidate(exitOnComplete: false);
        }

        [MenuItem("Tools/Mist & Echo/TASK-06/Validate Asset Pack")]
        public static void ValidateFromMenu()
        {
            string report = ValidateAssetPack(out List<string> errors);
            if (errors.Count > 0)
            {
                Debug.LogError("[AssetPackBuilder] Validation FAILED:\n" + string.Join("\n", errors) + "\n\n" + report);
            }
            else
            {
                Debug.Log("[AssetPackBuilder] Validation PASSED!\n" + report);
            }
        }

        /// <summary>
        /// Batch-mode entry point:
        /// -executeMethod MistAndEcho.Editor.AssetPackBuilder.BuildAndValidateBatch
        /// </summary>
        public static void BuildAndValidateBatch()
        {
            RunBuildAndValidate(exitOnComplete: true);
        }

        private static void RunBuildAndValidate(bool exitOnComplete)
        {
            try
            {
                EnsureArtBibleMaterials();
                ReimportAllCuratedModels();
                BuildPropPrefabs();
                BuildCharacterVisualPrefab();

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                string report = ValidateAssetPack(out List<string> errors);
                if (errors.Count > 0)
                    throw new InvalidOperationException("TASK-06 Asset Pack validation failed:\n" + string.Join("\n", errors) + "\n\n" + report);

                Debug.Log("[AssetPackBuilder] Build and validation PASSED.\n" + report);
                if (exitOnComplete)
                    EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[AssetPackBuilder] Failed:\n{ex}");
                if (exitOnComplete)
                    EditorApplication.Exit(1);
            }
        }

        public static void EnsureArtBibleMaterials()
        {
            EnsureFolder(MaterialsFolder);
            Shader urpLit = Shader.Find(UrpLitShaderName);
            if (urpLit == null)
                throw new InvalidOperationException($"Shader '{UrpLitShaderName}' not found.");

            EnsureOpaqueLit(PaletteModelImporter.MatTimberDark, urpLit, Palette.TimberDark, 0.15f);
            EnsureOpaqueLit(PaletteModelImporter.MatGroundMuted, urpLit, Palette.GroundMuted, 0.10f);
            EnsureOpaqueLit(PaletteModelImporter.MatFoliageDry, urpLit, Palette.FoliageDry, 0.12f);
            EnsureOpaqueLit(PaletteModelImporter.MatShadowCool, urpLit, Palette.ShadowCool, 0.10f);
            EnsureOpaqueLit(PaletteModelImporter.MatHeroPrimary, urpLit, Palette.HeroPrimary, 0.18f);
            EnsureOpaqueLit(PaletteModelImporter.MatHeroSecondary, urpLit, Palette.HeroSecondary, 0.18f);
            EnsureEmissiveLit(PaletteModelImporter.MatAccentWarm, urpLit, Palette.AccentWarm, 2.8f, 0.20f);
            EnsureEmissiveLit(PaletteModelImporter.MatAccentMemory, urpLit, Palette.AccentMemory, 2.6f, 0.20f);
            EnsureGlassMistMaterial(PaletteModelImporter.MatGlassMist, urpLit);

            AssetDatabase.SaveAssets();
        }

        private static void ReimportAllCuratedModels()
        {
            string[] modelGuids = AssetDatabase.FindAssets("t:Model", new[] { ModelsFolder });
            foreach (string guid in modelGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(path))
                    continue;

                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer != null)
                {
                    // Remapped materials disappear from the embedded sub-assets on the next import.
                    // Keep existing bindings, including the localized paper and charred edges.
                    if (path == ModelsFolder + "/Characters/SK_Rye_Base.fbx")
                    {
                        ConfigureRyeModelImporter(importer);
                    }

                    // Bind explicit external remaps for every embedded material sub-asset so the Model Inspector reflects Art Bible materials.
                    foreach (UnityEngine.Object subAsset in AssetDatabase.LoadAllAssetsAtPath(path))
                    {
                        if (subAsset is Material embeddedMat)
                        {
                            string targetPath = PaletteModelImporter.ResolvePaletteMaterialPath(embeddedMat.name, path);
                            Material targetMat = AssetDatabase.LoadAssetAtPath<Material>(targetPath);
                            if (targetMat != null)
                                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), embeddedMat.name), targetMat);
                        }
                    }

                    importer.SaveAndReimport();
                }
                else
                {
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                }
            }
        }

        private static void BuildPropPrefabs()
        {
            EnsureFolder(PropsPrefabsFolder);

            foreach (PropPrefabSpec spec in PropSpecs)
            {
                GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(spec.ModelPath);
                if (modelAsset == null)
                    throw new FileNotFoundException($"Expected curated model not found at '{spec.ModelPath}'.");

                string rootName = Path.GetFileNameWithoutExtension(spec.PrefabPath);
                GameObject root = new GameObject(rootName);
                try
                {
                    GameObject modelInstance = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
                    modelInstance.name = "Model";
                    modelInstance.transform.SetParent(root.transform, false);
                    modelInstance.transform.localPosition = Vector3.zero;
                    // Retain the FBX axis and unit conversion on the child transform.

                    EnforcePaletteMaterialsOnHierarchy(modelInstance, spec.ModelPath);
                    AddConfiguredCollider(root, modelInstance, spec.Collider);

                    if (spec.AddWarmLanternLight)
                    {
                        GameObject lightGo = new GameObject("Lantern_PointLight");
                        lightGo.transform.SetParent(root.transform, false);
                        lightGo.transform.localPosition = new Vector3(0f, 0.16f, 0f);
                        Light pointLight = lightGo.AddComponent<Light>();
                        pointLight.type = LightType.Point;
                        pointLight.color = Palette.AccentWarm;
                        pointLight.intensity = 5.5f;
                        pointLight.range = 9.0f;
                        pointLight.shadows = LightShadows.None;
                        lightGo.AddComponent<UniversalAdditionalLightData>();
                    }

                    if (rootName == "PF_Scarecrow")
                    {
                        var wind = root.AddComponent<MistAndEcho.Shore.ScarecrowWind>();
                        wind.clip = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Game/Art/Animations/WestWind06.bytes");
                        if (!wind.clip) throw new InvalidOperationException("Missing West Wind animation.");
                        var perch = new GameObject("CrowPerch").transform;
                        perch.SetParent(root.transform, false);
                        perch.localPosition = new Vector3(.82f, 1.96f, 0);
                        root.GetComponent<CapsuleCollider>().radius = .23f;
                    }
                    if (rootName == "PF_LanternPost")
                    {
                        var lamp = new GameObject("Wick").AddComponent<Light>();
                        lamp.transform.SetParent(root.transform, false);
                        lamp.transform.localPosition = new Vector3(0, 1.94f, .43f);
                        lamp.type = LightType.Point;
                        lamp.color = Palette.AccentWarm;
                        lamp.range = 7f;
                        lamp.intensity = 5f;
                        lamp.gameObject.AddComponent<UniversalAdditionalLightData>();
                    }

                    GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, spec.PrefabPath);
                    if (saved == null)
                        throw new InvalidOperationException($"Failed to save prefab '{spec.PrefabPath}'.");
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(root);
                }
            }
        }

        private static void BuildCharacterVisualPrefab()
        {
            const string ryeModelPath = ModelsFolder + "/Characters/SK_Rye_Base.fbx";
            const string ryePrefabPath = PlayerPrefabsFolder + "/PF_Rye_Visual.prefab";

            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ryeModelPath);
            if (modelAsset == null)
                return;

            EnsureFolder(PlayerPrefabsFolder);
            GameObject root = new GameObject("PF_Rye_Visual");
            try
            {
                GameObject modelInstance = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
                modelInstance.name = "Rye_Rig";
                modelInstance.transform.SetParent(root.transform, false);
                modelInstance.transform.localPosition = Vector3.zero;

                EnforcePaletteMaterialsOnHierarchy(modelInstance, ryeModelPath);

                // Ensure no colliders exist on the visual rig (Player root holds the CharacterController)
                foreach (Collider c in root.GetComponentsInChildren<Collider>(true))
                    UnityEngine.Object.DestroyImmediate(c);

                var animator = modelInstance.GetComponent<Animator>();
                if (!animator || !animator.isHuman || !animator.avatar.isValid)
                    throw new InvalidOperationException("Rye needs a valid Humanoid avatar.");
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.runtimeAnimatorController = EnsureRyeController(ryeModelPath, forceRebuild: true);
                PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
                PrefabUtility.SaveAsPrefabAsset(root, ryePrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void ConfigureRyeModelImporter(ModelImporter importer)
        {
            var clips = importer.defaultClipAnimations;
            foreach (var clip in clips)
            {
                string action = clip.name.Split('|').Last();
                clip.loopTime =
                    action == "Idle" ||
                    action == "Walk" ||
                    action == "Run" ||
                    action == "Inspect" ||
                    action == "TurnLeft" ||
                    action == "TurnRight";
                clip.lockRootRotation = clip.lockRootHeightY = clip.lockRootPositionXZ = true;
                clip.keepOriginalOrientation = clip.keepOriginalPositionXZ = clip.keepOriginalPositionY = true;
            }
            importer.clipAnimations = clips;
        }

        private static AnimatorController EnsureRyeController(string path, bool forceRebuild = false)
        {
            const string asset = "Assets/_Game/Art/Animations/AC_Rye.controller";
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(asset);
            if (existing)
            {
                if (!forceRebuild)
                    return existing;
                AssetDatabase.DeleteAsset(asset);
            }

            var clips = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__")).ToDictionary(c => c.name.Split('|').Last());

            var ac = AnimatorController.CreateAnimatorControllerAtPath(asset);
            ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ac.AddParameter("Turn", AnimatorControllerParameterType.Float);
            ac.AddParameter("IsInspecting", AnimatorControllerParameterType.Bool);
            ac.AddParameter("Interact", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("PickupLow", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("PickupMid", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("ReadNote", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("TalkListen", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("UnlockDoor", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("OperatePuzzle", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("MemoryFlash", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("WakeUpShore", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("CancelWakeUp", AnimatorControllerParameterType.Trigger);

            var layers = ac.layers;
            layers[0].iKPass = true;
            ac.layers = layers;

            var sm = ac.layers[0].stateMachine;
            var move = sm.AddState("Locomotion", new Vector3(280, 120));
            var wakeUp = sm.AddState("WakeUpShore", new Vector3(280, -40));
            var turnLeft = sm.AddState("TurnLeft", new Vector3(40, 20));
            var turnRight = sm.AddState("TurnRight", new Vector3(40, 220));
            var interact = sm.AddState("Interact", new Vector3(540, 0));
            var pickupLow = sm.AddState("PickupLow", new Vector3(540, 70));
            var pickupMid = sm.AddState("PickupMid", new Vector3(540, 140));
            var readNote = sm.AddState("ReadNote", new Vector3(540, 210));
            var talkListen = sm.AddState("TalkListen", new Vector3(540, 280));
            var unlockDoor = sm.AddState("UnlockDoor", new Vector3(540, 350));
            var operatePuzzle = sm.AddState("OperatePuzzle", new Vector3(540, 420));
            var inspect = sm.AddState("Inspect", new Vector3(790, 210));
            var memoryFlash = sm.AddState("MemoryFlash", new Vector3(280, 320));
            sm.defaultState = move;

            var blend = new BlendTree
            {
                name = "Stride",
                blendType = BlendTreeType.Simple1D,
                blendParameter = "Speed",
                useAutomaticThresholds = false
            };
            AssetDatabase.AddObjectToAsset(blend, ac);
            blend.AddChild(clips["Idle"], 0f);
            blend.AddChild(clips["Walk"], 1.65f);
            blend.AddChild(clips["Run"], 3.6f);
            move.motion = blend;

            wakeUp.motion = clips["WakeUpShore"];
            turnLeft.motion = clips["TurnLeft"];
            turnRight.motion = clips["TurnRight"];
            interact.motion = clips["Interact"];
            pickupLow.motion = clips["PickupLow"];
            pickupMid.motion = clips["PickupMid"];
            readNote.motion = clips["ReadNote"];
            talkListen.motion = clips["TalkListen"];
            unlockDoor.motion = clips["UnlockDoor"];
            operatePuzzle.motion = clips["OperatePuzzle"];
            inspect.motion = clips["Inspect"];
            memoryFlash.motion = clips["MemoryFlash"];

            AnimatorStateTransition AddTrans(AnimatorState from, AnimatorState to, float duration = 0.18f, float exit = 0f)
            {
                var tr = from.AddTransition(to);
                tr.hasFixedDuration = true;
                tr.duration = duration;
                tr.hasExitTime = exit > 0f;
                tr.exitTime = exit;
                return tr;
            }

            // WakeUpShore (triggered on Zone_01_Shore entry or skipped immediately)
            var anyToWake = sm.AddAnyStateTransition(wakeUp);
            anyToWake.hasFixedDuration = true;
            anyToWake.duration = 0.02f;
            anyToWake.canTransitionToSelf = false;
            anyToWake.AddCondition(AnimatorConditionMode.If, 0f, "WakeUpShore");
            AddTrans(wakeUp, move, 0.28f, 0.94f);
            AddTrans(wakeUp, move, 0.14f).AddCondition(AnimatorConditionMode.If, 0f, "CancelWakeUp");

            // Turn in place
            var toTurnL = AddTrans(move, turnLeft, 0.18f);
            toTurnL.AddCondition(AnimatorConditionMode.Less, 0.12f, "Speed");
            toTurnL.AddCondition(AnimatorConditionMode.Less, -0.25f, "Turn");
            AddTrans(turnLeft, move, 0.18f).AddCondition(AnimatorConditionMode.Greater, -0.15f, "Turn");
            AddTrans(turnLeft, move, 0.16f).AddCondition(AnimatorConditionMode.Greater, 0.15f, "Speed");

            var toTurnR = AddTrans(move, turnRight, 0.18f);
            toTurnR.AddCondition(AnimatorConditionMode.Less, 0.12f, "Speed");
            toTurnR.AddCondition(AnimatorConditionMode.Greater, 0.25f, "Turn");
            AddTrans(turnRight, move, 0.18f).AddCondition(AnimatorConditionMode.Less, 0.15f, "Turn");
            AddTrans(turnRight, move, 0.16f).AddCondition(AnimatorConditionMode.Greater, 0.15f, "Speed");

            void AddOneShot(AnimatorState state, string triggerName, float exitTime = 0.88f, float moveCancelSpeed = 2.0f)
            {
                AddTrans(move, state, 0.14f).AddCondition(AnimatorConditionMode.If, 0f, triggerName);
                AddTrans(state, move, 0.22f, exitTime);
                AddTrans(state, move, 0.18f).AddCondition(AnimatorConditionMode.Greater, moveCancelSpeed, "Speed");
                AddTrans(state, inspect, 0.18f).AddCondition(AnimatorConditionMode.If, 0f, "IsInspecting");
            }

            AddOneShot(interact, "Interact", 0.85f, 1.8f);
            AddOneShot(pickupLow, "PickupLow", 0.88f, 2.2f);
            AddOneShot(pickupMid, "PickupMid", 0.86f, 2.0f);
            AddOneShot(readNote, "ReadNote", 0.86f, 1.8f);
            AddOneShot(talkListen, "TalkListen", 0.90f, 1.4f);
            AddOneShot(unlockDoor, "UnlockDoor", 0.88f, 2.0f);
            AddOneShot(operatePuzzle, "OperatePuzzle", 0.88f, 1.8f);

            // Inspect loop
            AddTrans(move, inspect, 0.22f).AddCondition(AnimatorConditionMode.If, 0f, "IsInspecting");
            AddTrans(inspect, move, 0.22f).AddCondition(AnimatorConditionMode.IfNot, 0f, "IsInspecting");

            // MemoryFlash
            AddTrans(move, memoryFlash, 0.15f).AddCondition(AnimatorConditionMode.If, 0f, "MemoryFlash");
            AddTrans(memoryFlash, move, 0.22f, 0.86f);

            EditorUtility.SetDirty(ac);
            return ac;
        }

        public static void RebuildRyeControllerAndPrefab()
        {
            const string ryePath = ModelsFolder + "/Characters/SK_Rye_Base.fbx";
            var importer = AssetImporter.GetAtPath(ryePath) as ModelImporter;
            if (importer != null)
            {
                ConfigureRyeModelImporter(importer);
                foreach (UnityEngine.Object subAsset in AssetDatabase.LoadAllAssetsAtPath(ryePath))
                {
                    if (subAsset is Material embeddedMat)
                    {
                        string targetPath = PaletteModelImporter.ResolvePaletteMaterialPath(embeddedMat.name, ryePath);
                        Material targetMat = AssetDatabase.LoadAssetAtPath<Material>(targetPath);
                        if (targetMat != null)
                            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), embeddedMat.name), targetMat);
                    }
                }
                importer.SaveAndReimport();
            }

            BuildCharacterVisualPrefab();
            ConnectRye();
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Tools/Mist & Echo/TASK-06/Connect Rye to Player")]
        public static void ConnectRye()
        {
            const string path = PlayerPrefabsFolder + "/Player.prefab";
            var visual = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabsFolder + "/PF_Rye_Visual.prefab");
            using var edit = new PrefabUtility.EditPrefabContentsScope(path);
            var player = edit.prefabContentsRoot;
            var instance = player.transform.Find("PF_Rye_Visual");
            if (!instance)
                instance = ((GameObject)PrefabUtility.InstantiatePrefab(visual, player.transform)).transform;
            var placeholder = player.transform.Find("VisualRoot");
            if (placeholder) placeholder.gameObject.SetActive(false);
            var bridge = player.GetComponent<MistAndEcho.PlayerVisuals.PlayerAnimationBridge>();
            if (!bridge) bridge = player.AddComponent<MistAndEcho.PlayerVisuals.PlayerAnimationBridge>();
            var data = new SerializedObject(bridge);
            data.FindProperty("animator").objectReferenceValue = instance.GetComponentInChildren<Animator>();
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnforcePaletteMaterialsOnHierarchy(GameObject hierarchyRoot, string modelPath)
        {
            foreach (Renderer renderer in hierarchyRoot.GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = renderer.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    Material m = mats[i];
                    string matPath = m != null ? AssetDatabase.GetAssetPath(m) : string.Empty;
                    if (m == null || !matPath.StartsWith(PaletteModelImporter.MaterialsRoot, StringComparison.OrdinalIgnoreCase))
                    {
                        string resolvedPath = PaletteModelImporter.ResolvePaletteMaterialPath(m != null ? m.name : string.Empty, modelPath);
                        Material replacement = AssetDatabase.LoadAssetAtPath<Material>(resolvedPath);
                        if (replacement != null)
                        {
                            mats[i] = replacement;
                            changed = true;
                        }
                    }
                }
                if (changed)
                    renderer.sharedMaterials = mats;
            }
        }

        private static void AddConfiguredCollider(GameObject root, GameObject modelInstance, ColliderKind kind)
        {
            if (kind == ColliderKind.None)
                return;

            if (kind == ColliderKind.MeshConvex || kind == ColliderKind.MeshConcave)
            {
                bool convex = kind == ColliderKind.MeshConvex;
                foreach (MeshFilter mf in modelInstance.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.sharedMesh == null)
                        continue;
                    MeshCollider mc = mf.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                    mc.convex = convex;
                }
                return;
            }

            if (!TryComputeLocalBounds(root.transform, modelInstance, out Bounds localBounds))
                return;

            if (kind == ColliderKind.Box)
            {
                BoxCollider bc = root.AddComponent<BoxCollider>();
                bc.center = localBounds.center;
                bc.size = localBounds.size;
            }
            else if (kind == ColliderKind.Capsule)
            {
                CapsuleCollider cc = root.AddComponent<CapsuleCollider>();
                cc.direction = 1; // Y axis
                cc.center = new Vector3(0f, localBounds.center.y, 0f);
                cc.height = Mathf.Max(localBounds.size.y, 0.5f);
                cc.radius = Mathf.Clamp(Mathf.Min(localBounds.size.x, localBounds.size.z) * 0.45f, 0.14f, 0.35f);
            }
        }

        private static bool TryComputeLocalBounds(Transform rootTransform, GameObject modelInstance, out Bounds localBounds)
        {
            MeshFilter[] filters = modelInstance.GetComponentsInChildren<MeshFilter>(true);
            bool hasBounds = false;
            Bounds combined = default;

            foreach (MeshFilter mf in filters)
            {
                if (mf.sharedMesh == null)
                    continue;

                Bounds meshBounds = mf.sharedMesh.bounds;
                Vector3 min = meshBounds.min;
                Vector3 max = meshBounds.max;

                for (int ix = 0; ix < 2; ix++)
                for (int iy = 0; iy < 2; iy++)
                for (int iz = 0; iz < 2; iz++)
                {
                    Vector3 corner = new Vector3(
                        ix == 0 ? min.x : max.x,
                        iy == 0 ? min.y : max.y,
                        iz == 0 ? min.z : max.z);
                    Vector3 worldCorner = mf.transform.TransformPoint(corner);
                    Vector3 localCorner = rootTransform.InverseTransformPoint(worldCorner);
                    if (!hasBounds)
                    {
                        combined = new Bounds(localCorner, Vector3.zero);
                        hasBounds = true;
                    }
                    else
                    {
                        combined.Encapsulate(localCorner);
                    }
                }
            }

            if (!hasBounds)
            {
                localBounds = default;
                return false;
            }

            localBounds = combined;
            return true;
        }

        public static string ValidateAssetPack(out List<string> errors)
        {
            errors = new List<string>();
            var summary = new StringBuilder();

            // 1. Verify disk size budget & forbid large textures / stray scenes in Art/Models
            string modelsFullDir = Path.GetFullPath(ModelsFolder);
            if (!Directory.Exists(modelsFullDir))
            {
                errors.Add($"Models directory missing: '{ModelsFolder}'.");
                return summary.ToString();
            }

            long totalBytes = 0;
            foreach (string file in Directory.GetFiles(modelsFullDir, "*", SearchOption.AllDirectories))
            {
                if (file.EndsWith(".meta", StringComparison.OrdinalIgnoreCase) ||
                    file.EndsWith(".gitkeep", StringComparison.OrdinalIgnoreCase))
                    continue;

                var fi = new FileInfo(file);
                totalBytes += fi.Length;

                if (file.EndsWith(".unity", StringComparison.OrdinalIgnoreCase))
                    errors.Add($"Forbidden demo scene inside '{ModelsFolder}': '{file}'.");
            }

            if (totalBytes > MaxModelsDirectoryBytes)
                errors.Add($"'{ModelsFolder}' exceeds compact Git budget ({totalBytes / (1024f * 1024f):F2} MB > {MaxModelsDirectoryBytes / (1024f * 1024f):F1} MB).");

            // Check textures inside Art/Models (must be <= 1024px)
            string[] texGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { ModelsFolder });
            foreach (string guid in texGuids)
            {
                string texPath = AssetDatabase.GUIDToAssetPath(guid);
                Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
                if (tex != null && (tex.width > MaxAllowedTextureSize || tex.height > MaxAllowedTextureSize))
                    errors.Add($"Texture '{texPath}' is {tex.width}x{tex.height} (> {MaxAllowedTextureSize}px max).");
            }

            // 2. Validate every FBX model
            string[] modelGuids = AssetDatabase.FindAssets("t:Model", new[] { ModelsFolder });
            if (modelGuids.Length == 0)
                errors.Add($"No 3D models found in '{ModelsFolder}'.");

            summary.AppendLine($"=== TASK-06 Asset Pack Summary ({modelGuids.Length} models, {totalBytes / 1024f:F1} KB total) ===");

            foreach (string guid in modelGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (model == null)
                {
                    errors.Add($"Failed to load model '{path}'.");
                    continue;
                }

                int tris = CountTriangles(model);
                var mats = ValidateRenderers(model, path, errors);
                summary.AppendLine($"  - {path}: {tris} tris | mats=[{string.Join(", ", mats)}]");
            }

            // 3. Validate Character rig & 5 animation clips
            string ryePath = ModelsFolder + "/Characters/SK_Rye_Base.fbx";
            var ryeImporter = AssetImporter.GetAtPath(ryePath) as ModelImporter;
            if (ryeImporter == null)
            {
                errors.Add($"Character model missing at '{ryePath}'.");
            }
            else
            {
                if (ryeImporter.animationType != ModelImporterAnimationType.Human)
                    errors.Add($"'{ryePath}' animationType is {ryeImporter.animationType}; expected Humanoid.");

                var clipNames = AssetDatabase.LoadAllAssetsAtPath(ryePath)
                    .OfType<AnimationClip>()
                    .Where(c => !c.name.StartsWith("__preview__", StringComparison.Ordinal))
                    .Select(c => c.name)
                    .ToList();

                foreach (string expected in ExpectedAnimationClips)
                {
                    bool found = clipNames.Any(c =>
                        c.Equals(expected, StringComparison.OrdinalIgnoreCase) ||
                        c.EndsWith("|" + expected, StringComparison.OrdinalIgnoreCase));
                    if (!found)
                        errors.Add($"Character '{ryePath}' missing expected animation clip '{expected}'. Found: [{string.Join(", ", clipNames)}]");
                }
                summary.AppendLine($"  - Character clips ({clipNames.Count}): [{string.Join(", ", clipNames)}]");
            }

            // 4. Validate all generated Prop Prefabs
            foreach (PropPrefabSpec spec in PropSpecs)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(spec.PrefabPath);
                if (prefab == null)
                {
                    errors.Add($"Expected prop prefab missing: '{spec.PrefabPath}'.");
                    continue;
                }
                ValidateRenderers(prefab, spec.PrefabPath, errors);
            }

            // The letter prefabs have hand-authored UVs and localization. Never regenerate them.
            for (int part = 1; part <= 2; part++)
            {
                string path = $"{PropsPrefabsFolder}/PF_BurnedLetter_Part{part}.prefab";
                var letter = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var binding = letter ? letter.GetComponentInChildren<LocalizedRendererTexture>(true) : null;
                if (!binding)
                {
                    errors.Add($"Missing localized letter: {path}");
                    continue;
                }
                var data = new SerializedObject(binding);
                var renderer = data.FindProperty("targetRenderer").objectReferenceValue as Renderer;
                if (!renderer || string.IsNullOrEmpty(data.FindProperty("textureKey").stringValue)
                    || !renderer.sharedMaterials.Any(m => AssetDatabase.GetAssetPath(m) == PaletteModelImporter.MatBurnedLetterPaper))
                    errors.Add($"Invalid paper material or texture binding: {path}");
                ValidateRenderers(letter, path, errors);
            }

            return summary.ToString();
        }

        private static List<string> ValidateRenderers(GameObject assetRoot, string assetPath, List<string> errors)
        {
            var matNames = new HashSet<string>();
            Renderer[] renderers = assetRoot.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                errors.Add($"Asset '{assetPath}' has zero Renderers.");
                return new List<string>();
            }

            foreach (Renderer r in renderers)
            {
                foreach (Material mat in r.sharedMaterials)
                {
                    if (mat == null)
                    {
                        errors.Add($"Asset '{assetPath}' renderer '{r.name}' has a null material.");
                        continue;
                    }

                    matNames.Add(mat.name);
                    string matPath = AssetDatabase.GetAssetPath(mat);
                    if (mat.name.StartsWith("Default-Material", StringComparison.OrdinalIgnoreCase) ||
                        mat.name.Equals("Lit", StringComparison.OrdinalIgnoreCase))
                    {
                        errors.Add($"Asset '{assetPath}' renderer '{r.name}' uses forbidden default material '{mat.name}'.");
                    }
                    if (mat.shader == null || mat.shader.name == "Hidden/InternalErrorShader")
                    {
                        errors.Add($"Asset '{assetPath}' material '{mat.name}' has a broken/error shader.");
                    }
                    if (mat.shader && mat.shader.name != UrpLitShaderName)
                        errors.Add($"Non-Lit material {mat.name} on {assetPath}");
                    if (mat.HasProperty("_Smoothness") && (mat.GetFloat("_Smoothness") < .0499f || mat.GetFloat("_Smoothness") > .2001f))
                        errors.Add($"Smoothness outside palette: {mat.name} on {assetPath}");
                    if (!matPath.StartsWith(PaletteModelImporter.MaterialsRoot, StringComparison.OrdinalIgnoreCase))
                    {
                        errors.Add($"Asset '{assetPath}' renderer '{r.name}' uses non-palette material '{mat.name}' at '{matPath}'.");
                    }
                }
            }

            return matNames.OrderBy(n => n).ToList();
        }

        private static int CountTriangles(GameObject go)
        {
            int tris = 0;
            foreach (MeshFilter mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh != null)
                    tris += mf.sharedMesh.triangles.Length / 3;
            }
            foreach (SkinnedMeshRenderer smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.sharedMesh != null)
                    tris += smr.sharedMesh.triangles.Length / 3;
            }
            return tris;
        }

        private static void EnsureOpaqueLit(string assetPath, Shader urpLit, Color baseColor, float smoothness)
        {
            if (AssetDatabase.LoadAssetAtPath<Material>(assetPath) != null)
                return;

            var mat = new Material(urpLit);
            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", 0f);
            mat.DisableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", Color.black);
            AssetDatabase.CreateAsset(mat, assetPath);
        }

        private static void EnsureEmissiveLit(string assetPath, Shader urpLit, Color baseColor, float intensity, float smoothness)
        {
            if (AssetDatabase.LoadAssetAtPath<Material>(assetPath) != null)
                return;

            var mat = new Material(urpLit);
            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", 0f);
            Color linearBase = QualitySettings.activeColorSpace == ColorSpace.Linear ? baseColor.linear : baseColor;
            mat.SetColor("_EmissionColor", new Color(linearBase.r * intensity, linearBase.g * intensity, linearBase.b * intensity, 1f));
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission | MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
            var kw = new LocalKeyword(urpLit, "_EMISSION");
            if (kw.isValid)
                mat.SetKeyword(kw, true);
            mat.EnableKeyword("_EMISSION");
            AssetDatabase.CreateAsset(mat, assetPath);
        }

        private static void EnsureGlassMistMaterial(string assetPath, Shader urpLit)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else if (mat.shader != urpLit)
            {
                mat.shader = urpLit;
            }

            Color tinted = new Color(Palette.FogMist.r, Palette.FogMist.g, Palette.FogMist.b, 0.28f);
            mat.SetColor("_BaseColor", tinted);
            mat.SetFloat("_Surface", 1f); // Transparent
            mat.SetFloat("_Blend", 0f);   // Alpha
            mat.SetFloat("_AlphaClip", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            mat.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_Smoothness", 0.18f);
            mat.SetFloat("_Metallic", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
        }

        private static void EnsureFolder(string assetFolderPath)
        {
            string normalized = assetFolderPath.Replace('\\', '/').TrimEnd('/');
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
