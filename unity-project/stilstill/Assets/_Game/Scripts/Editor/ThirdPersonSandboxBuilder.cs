using System;
using System.IO;
using MistAndEcho.Core;
using MistAndEcho.Player;
using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace MistAndEcho.Editor
{
    /// <summary>
    /// Builds and wires TASK-03 assets: Player prefab, Cinemachine camera rig prefab,
    /// Art Bible placeholder materials, UI overlay event channel, and Sandbox_Test scene.
    /// </summary>
    public static class ThirdPersonSandboxBuilder
    {
        private const string InputActionsPath = "Assets/_Game/Scripts/Player/PlayerInputActions.inputactions";
        private const string EventsFolder = "Assets/_Game/ScriptableObjects/Events";
        private const string OverlayEventPath = EventsFolder + "/OnUIOverlayToggled.asset";
        private const string MaterialsFolder = "Assets/_Game/Art/Materials";
        private const string PlayerPrefabsFolder = "Assets/_Game/Prefabs/Player";
        private const string PlayerPrefabPath = PlayerPrefabsFolder + "/Player.prefab";
        private const string CameraRigPrefabPath = PlayerPrefabsFolder + "/PlayerCameraRig.prefab";
        private const string SandboxScenePath = "Assets/_Game/Scenes/Sandbox_Test.unity";
        private const string OvercastSkyboxMatPath = MaterialsFolder + "/M_OvercastSkybox.mat";
        private const string VolumeProfilePath = MaterialsFolder + "/OvercastVolumeProfile.asset";

        private static readonly LayerMask SolidWorldMask = ~((1 << 2) | (1 << 5));

        [MenuItem("Tools/Mist & Echo/Build TASK-03 Player & Sandbox Scene")]
        public static void BuildAllFromMenu()
        {
            BuildAllInternal(exitOnComplete: false);
        }

        /// <summary>
        /// Batch-mode entry point: -executeMethod MistAndEcho.Editor.ThirdPersonSandboxBuilder.BuildAllBatchMode
        /// </summary>
        public static void BuildAllBatchMode()
        {
            BuildAllInternal(exitOnComplete: true);
        }

        private static void BuildAllInternal(bool exitOnComplete)
        {
            try
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                InputActionReference moveRef = FindInputActionRef(InputActionsPath, "Player/Move");
                InputActionReference lookRef = FindInputActionRef(InputActionsPath, "Player/Look");
                InputActionReference sprintRef = FindInputActionRef(InputActionsPath, "Player/Sprint");
                InputActionReference interactRef = FindInputActionRef(InputActionsPath, "Player/Interact");

                BoolEventChannelSO overlayChannel = EnsureOverlayEventChannel();

                Material matHeroPrimary = EnsureLitMaterial("Mat_HeroPrimary", Palette.HeroPrimary, smoothness: 0.15f);
                Material matHeroSecondary = EnsureLitMaterial("Mat_HeroSecondary", Palette.HeroSecondary, smoothness: 0.12f);
                Material matGroundMuted = EnsureLitMaterial("Mat_GroundMuted", Palette.GroundMuted, smoothness: 0.08f);
                Material matFoliageDry = EnsureLitMaterial("Mat_FoliageDry", Palette.FoliageDry, smoothness: 0.10f);
                Material matTimberDark = EnsureLitMaterial("Mat_TimberDark", Palette.TimberDark, smoothness: 0.10f);
                Color warmLinear = QualitySettings.activeColorSpace == ColorSpace.Linear ? Palette.AccentWarm.linear : Palette.AccentWarm;
                Color warmHdrEmission = new Color(warmLinear.r * 2.8f, warmLinear.g * 2.8f, warmLinear.b * 2.8f, 1f);
                Material matAccentWarm = EnsureLitMaterial("Mat_AccentWarm", Palette.AccentWarm, smoothness: 0.20f, emissionColor: warmHdrEmission);

                GameObject playerPrefab = BuildPlayerPrefab(
                    moveRef, sprintRef, null, interactRef, overlayChannel,
                    matHeroPrimary, matHeroSecondary, matAccentWarm);

                GameObject cameraRigPrefab = BuildCameraRigPrefab(lookRef, overlayChannel);

                BuildSandboxScene(
                    playerPrefab, cameraRigPrefab,
                    matGroundMuted, matFoliageDry, matTimberDark, matAccentWarm);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                Debug.Log("[ThirdPersonSandboxBuilder] Successfully built TASK-03 prefabs, materials, and Sandbox_Test.unity.");

                if (exitOnComplete)
                    EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ThirdPersonSandboxBuilder] Build failed: {ex}");
                if (exitOnComplete)
                    EditorApplication.Exit(1);
            }
        }

        private static BoolEventChannelSO EnsureOverlayEventChannel()
        {
            EnsureFolderExists(EventsFolder);
            BoolEventChannelSO asset = AssetDatabase.LoadAssetAtPath<BoolEventChannelSO>(OverlayEventPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<BoolEventChannelSO>();
                AssetDatabase.CreateAsset(asset, OverlayEventPath);
            }
            return asset;
        }

        private static Material EnsureLitMaterial(string matName, Color baseColor, float smoothness, Color? emissionColor = null)
        {
            EnsureFolderExists(MaterialsFolder);
            string path = $"{MaterialsFolder}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
                throw new InvalidOperationException("Shader 'Universal Render Pipeline/Lit' not found.");

            if (mat == null)
            {
                mat = new Material(urpLit) { name = matName };
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != urpLit)
            {
                mat.shader = urpLit;
            }

            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", 0f);

            if (emissionColor.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emissionColor.Value);
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject BuildPlayerPrefab(
            InputActionReference moveRef,
            InputActionReference sprintRef,
            InputActionReference jumpRef,
            InputActionReference interactRef,
            BoolEventChannelSO overlayChannel,
            Material matHeroPrimary,
            Material matHeroSecondary,
            Material matAccentWarm)
        {
            EnsureFolderExists(PlayerPrefabsFolder);

            GameObject root = new GameObject("Player");
            try
            {
                root.tag = "Player";

                CharacterController cc = root.AddComponent<CharacterController>();
                cc.height = 1.8f;
                cc.radius = 0.32f;
                cc.center = new Vector3(0f, 0.9f, 0f);
                cc.slopeLimit = 48f;
                cc.stepOffset = 0.35f;
                cc.skinWidth = 0.04f;
                cc.minMoveDistance = 0f;

                ThirdPersonMover mover = root.AddComponent<ThirdPersonMover>();
                mover.ConfigureInputActions(moveRef, sprintRef, jumpRef, interactRef);
                mover.SetUIOverlayChannel(overlayChannel);

                GameObject cameraTarget = new GameObject("CameraTarget");
                cameraTarget.transform.SetParent(root.transform, false);
                cameraTarget.transform.localPosition = new Vector3(0f, 1.38f, 0f);

                GameObject visualRoot = new GameObject("VisualRoot");
                visualRoot.transform.SetParent(root.transform, false);

                // Stylized silhouette placeholder in Art Bible colors (easily replaced in TASK-06).
                CreateVisualPrimitive("LowerCoat", PrimitiveType.Cylinder, visualRoot.transform,
                    new Vector3(0f, 0.42f, 0f), Vector3.zero, new Vector3(0.50f, 0.42f, 0.46f), matHeroPrimary);

                CreateVisualPrimitive("TorsoCloak", PrimitiveType.Capsule, visualRoot.transform,
                    new Vector3(0f, 1.02f, 0f), Vector3.zero, new Vector3(0.46f, 0.48f, 0.36f), matHeroPrimary);

                CreateVisualPrimitive("LegAccentLeft", PrimitiveType.Capsule, visualRoot.transform,
                    new Vector3(-0.11f, 0.22f, 0f), Vector3.zero, new Vector3(0.14f, 0.22f, 0.14f), matHeroSecondary);

                CreateVisualPrimitive("LegAccentRight", PrimitiveType.Capsule, visualRoot.transform,
                    new Vector3(0.11f, 0.22f, 0f), Vector3.zero, new Vector3(0.14f, 0.22f, 0.14f), matHeroSecondary);

                CreateVisualPrimitive("ScarfCollar", PrimitiveType.Cylinder, visualRoot.transform,
                    new Vector3(0f, 1.40f, 0.02f), Vector3.zero, new Vector3(0.36f, 0.07f, 0.34f), matHeroSecondary);

                CreateVisualPrimitive("ScarfTail", PrimitiveType.Cube, visualRoot.transform,
                    new Vector3(0.06f, 1.20f, -0.22f), new Vector3(14f, 0f, -6f), new Vector3(0.12f, 0.38f, 0.05f), matHeroSecondary);

                CreateVisualPrimitive("Head", PrimitiveType.Sphere, visualRoot.transform,
                    new Vector3(0f, 1.62f, 0.02f), Vector3.zero, new Vector3(0.30f, 0.32f, 0.30f), matHeroSecondary);

                CreateVisualPrimitive("HairHood", PrimitiveType.Sphere, visualRoot.transform,
                    new Vector3(0f, 1.66f, -0.02f), Vector3.zero, new Vector3(0.32f, 0.28f, 0.31f), matHeroPrimary);

                CreateVisualPrimitive("HipLanternCharm", PrimitiveType.Sphere, visualRoot.transform,
                    new Vector3(0.24f, 0.86f, 0.12f), Vector3.zero, new Vector3(0.10f, 0.12f, 0.10f), matAccentWarm);

                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
                if (prefab == null)
                    throw new InvalidOperationException($"Failed to save prefab at {PlayerPrefabPath}");

                return prefab;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static GameObject BuildCameraRigPrefab(
            InputActionReference lookRef,
            BoolEventChannelSO overlayChannel)
        {
            EnsureFolderExists(PlayerPrefabsFolder);

            GameObject root = new GameObject("PlayerCameraRig");
            try
            {
                CinemachineCamera cmCam = root.AddComponent<CinemachineCamera>();
                LensSettings lens = LensSettings.Default;
                lens.FieldOfView = 55f;
                lens.NearClipPlane = 0.10f;
                lens.FarClipPlane = 300f;
                cmCam.Lens = lens;

                CinemachineOrbitalFollow orbital = root.AddComponent<CinemachineOrbitalFollow>();
                orbital.OrbitStyle = CinemachineOrbitalFollow.OrbitStyles.Sphere;
                orbital.Radius = 1.85f;
                orbital.TargetOffset = Vector3.zero;
                orbital.TrackerSettings = new TrackerSettings
                {
                    BindingMode = BindingMode.WorldSpace,
                    PositionDamping = new Vector3(0.32f, 0.36f, 0.32f),
                    AngularDampingMode = AngularDampingMode.Euler,
                    RotationDamping = Vector3.zero,
                    QuaternionDamping = 0f
                };
                orbital.HorizontalAxis = new InputAxis
                {
                    Value = 0f,
                    Center = 0f,
                    Range = new Vector2(-180f, 180f),
                    Wrap = true,
                    Recentering = new InputAxis.RecenteringSettings { Enabled = false, Wait = 1f, Time = 2f }
                };
                orbital.VerticalAxis = new InputAxis
                {
                    Value = 7f,
                    Center = 7f,
                    Range = new Vector2(-18f, 50f),
                    Wrap = false,
                    Recentering = new InputAxis.RecenteringSettings { Enabled = false, Wait = 1f, Time = 2f }
                };
                orbital.RadialAxis = new InputAxis
                {
                    Value = 1f,
                    Center = 1f,
                    Range = new Vector2(1f, 1f),
                    Wrap = false,
                    Recentering = new InputAxis.RecenteringSettings { Enabled = false, Wait = 1f, Time = 2f }
                };

                CinemachineRotationComposer composer = root.AddComponent<CinemachineRotationComposer>();
                composer.TargetOffset = new Vector3(0f, 0.04f, 0f);
                composer.Damping = new Vector2(0.22f, 0.26f);
                ScreenComposerSettings composition = ScreenComposerSettings.Default;
                composition.ScreenPosition = new Vector2(-0.18f, 0.06f);
                composition.DeadZone.Enabled = false;
                composer.Composition = composition;

                CinemachineInputAxisController inputAxis = root.AddComponent<CinemachineInputAxisController>();
                inputAxis.PlayerIndex = -1;
                inputAxis.AutoEnableInputs = true;
                inputAxis.SynchronizeControllers();

                foreach (var controller in inputAxis.Controllers)
                {
                    if (controller.Name == "Look Orbit X")
                    {
                        controller.Enabled = true;
                        controller.Input.InputAction = lookRef;
                        controller.Input.Gain = 1f;
                        controller.Input.CancelDeltaTime = false;
                        controller.Driver = new DefaultInputAxisDriver { AccelTime = 0.08f, DecelTime = 0.14f };
                    }
                    else if (controller.Name == "Look Orbit Y")
                    {
                        controller.Enabled = true;
                        controller.Input.InputAction = lookRef;
                        controller.Input.Gain = -1f;
                        controller.Input.CancelDeltaTime = false;
                        controller.Driver = new DefaultInputAxisDriver { AccelTime = 0.08f, DecelTime = 0.14f };
                    }
                    else
                    {
                        controller.Enabled = false;
                        controller.Input.InputAction = null;
                    }
                }

                CinemachineDeoccluder deoccluder = root.AddComponent<CinemachineDeoccluder>();
                deoccluder.CollideAgainst = SolidWorldMask;
                deoccluder.IgnoreTag = "Player";
                deoccluder.TransparentLayers = 0;
                deoccluder.MinimumDistanceFromTarget = 0.02f;
                deoccluder.AvoidObstacles = new CinemachineDeoccluder.ObstacleAvoidance
                {
                    Enabled = true,
                    DistanceLimit = 0f,
                    MinimumOcclusionTime = 0f,
                    CameraRadius = 0.18f,
                    UseFollowTarget = new CinemachineDeoccluder.ObstacleAvoidance.FollowTargetSettings
                    {
                        Enabled = true,
                        YOffset = 0f
                    },
                    Strategy = CinemachineDeoccluder.ObstacleAvoidance.ResolutionStrategy.PullCameraForward,
                    MaximumEffort = 4,
                    SmoothingTime = 0f,
                    Damping = 0.38f,
                    DampingWhenOccluded = 0.05f
                };

                ThirdPersonCameraController camController = root.AddComponent<ThirdPersonCameraController>();
                camController.CacheComponentReferences();
                camController.SetUIOverlayChannel(overlayChannel);

                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, CameraRigPrefabPath);
                if (prefab == null)
                    throw new InvalidOperationException($"Failed to save prefab at {CameraRigPrefabPath}");

                return prefab;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void BuildSandboxScene(
            GameObject playerPrefab,
            GameObject cameraRigPrefab,
            Material matGroundMuted,
            Material matFoliageDry,
            Material matTimberDark,
            Material matAccentWarm)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Art Bible atmospheric baseline (no default blue skybox or default gray materials).
            Material overcastSkybox = AssetDatabase.LoadAssetAtPath<Material>(OvercastSkyboxMatPath);
            RenderSettings.skybox = overcastSkybox;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Palette.OvercastSky;
            RenderSettings.ambientEquatorColor = Palette.FogMist;
            RenderSettings.ambientGroundColor = Palette.ShadowCool;
            RenderSettings.reflectionIntensity = 0.45f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Palette.FogMist;
            RenderSettings.fogDensity = 0.032f;

            // Soft overcast Directional Light.
            GameObject lightGo = new GameObject("Directional Light");
            Light dirLight = lightGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.color = Color.Lerp(Color.white, Palette.FogMist, 0.35f);
            dirLight.intensity = 1.15f;
            dirLight.shadows = LightShadows.Soft;
            dirLight.shadowStrength = 0.55f;
            lightGo.transform.rotation = Quaternion.Euler(42f, -35f, 0f);
            lightGo.AddComponent<UniversalAdditionalLightData>();
            RenderSettings.sun = dirLight;

            // Global Post-Processing Volume (TASK-02 OvercastVolumeProfile).
            VolumeProfile volumeProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (volumeProfile != null)
            {
                GameObject volumeGo = new GameObject("Global Volume");
                Volume volume = volumeGo.AddComponent<Volume>();
                volume.isGlobal = true;
                volume.priority = 0f;
                volume.weight = 1f;
                volume.sharedProfile = volumeProfile;
            }

            // Main Camera driven by CinemachineBrain.
            GameObject mainCamGo = new GameObject("Main Camera");
            mainCamGo.tag = "MainCamera";
            Camera mainCam = mainCamGo.AddComponent<Camera>();
            mainCam.clearFlags = overcastSkybox != null ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            mainCam.backgroundColor = Palette.FogMist;
            mainCam.nearClipPlane = 0.10f;
            mainCam.farClipPlane = 300f;
            mainCam.fieldOfView = 55f;
            mainCamGo.AddComponent<AudioListener>();
            UniversalAdditionalCameraData camData = mainCamGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderType = CameraRenderType.Base;
            camData.renderPostProcessing = true;
            camData.volumeLayerMask = ~0;
            camData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            CinemachineBrain brain = mainCamGo.AddComponent<CinemachineBrain>();
            brain.UpdateMethod = CinemachineBrain.UpdateMethods.SmartUpdate;
            mainCamGo.transform.position = new Vector3(0f, 2.8f, -4.6f);

            // Instantiate Player and Camera Rig prefabs and bind them together.
            GameObject playerInstance = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
            playerInstance.transform.position = new Vector3(0f, 0.05f, 0f);
            playerInstance.transform.rotation = Quaternion.identity;

            Transform cameraTarget = playerInstance.transform.Find("CameraTarget");
            ThirdPersonMover mover = playerInstance.GetComponent<ThirdPersonMover>();
            mover.SetCameraTransform(mainCamGo.transform);

            GameObject cameraRigInstance = (GameObject)PrefabUtility.InstantiatePrefab(cameraRigPrefab, scene);
            ThirdPersonCameraController camController = cameraRigInstance.GetComponent<ThirdPersonCameraController>();
            camController.BindPlayer(mover, cameraTarget);

            // Greybox test arena (ground, walls for deoccluder test, slope/hill, jump platforms, landmark).
            GameObject envRoot = new GameObject("Environment_Sandbox");

            CreateSolidBlock("Ground", envRoot.transform,
                new Vector3(0f, -0.5f, 0f), Vector3.zero, new Vector3(80f, 1f, 80f), matGroundMuted);

            // L-shaped walls right next to spawn for immediate camera collision verification.
            CreateSolidBlock("Wall_CameraTest_West", envRoot.transform,
                new Vector3(-5.5f, 2.25f, 2f), Vector3.zero, new Vector3(0.8f, 4.5f, 10f), matTimberDark);
            CreateSolidBlock("Wall_CameraTest_North", envRoot.transform,
                new Vector3(-1f, 2.25f, 7f), Vector3.zero, new Vector3(9.8f, 4.5f, 0.8f), matTimberDark);

            // Slope and hill plateau aligned flush at both ground (y=0) and plateau top (y=2.6m).
            CreateSolidBlock("Hill_Ramp", envRoot.transform,
                new Vector3(8f, 0.95f, 4.10f), new Vector3(-20f, 0f, 0f), new Vector3(5f, 0.6f, 8f), matGroundMuted);
            CreateSolidBlock("Hill_Plateau", envRoot.transform,
                new Vector3(8f, 1.3f, 11.2f), Vector3.zero, new Vector3(7f, 2.6f, 7f), matFoliageDry);

            // Jump step platforms and ceiling overhang.
            CreateSolidBlock("JumpPlatform_Low", envRoot.transform,
                new Vector3(3.5f, 0.35f, -3f), Vector3.zero, new Vector3(2.4f, 0.7f, 2.4f), matTimberDark);
            CreateSolidBlock("JumpPlatform_Mid", envRoot.transform,
                new Vector3(6.5f, 0.70f, -3f), Vector3.zero, new Vector3(2.4f, 1.4f, 2.4f), matTimberDark);
            CreateSolidBlock("CeilingOverhang", envRoot.transform,
                new Vector3(-3.2f, 2.35f, 4.5f), Vector3.zero, new Vector3(4.2f, 0.4f, 4.2f), matTimberDark);

            // Mist landmark pillar with warm beacon in distance (~24m).
            CreateSolidBlock("Landmark_Pillar", envRoot.transform,
                new Vector3(0f, 3.2f, 24f), Vector3.zero, new Vector3(0.7f, 6.4f, 0.7f), matTimberDark);
            GameObject lantern = CreateSolidBlock("Landmark_Lantern", envRoot.transform,
                new Vector3(0f, 6.6f, 24f), Vector3.zero, new Vector3(0.45f, 0.45f, 0.45f), matAccentWarm);
            Light beaconLight = lantern.AddComponent<Light>();
            beaconLight.type = LightType.Point;
            beaconLight.color = Palette.AccentWarm;
            beaconLight.intensity = 6f;
            beaconLight.range = 12f;

            EditorSceneManager.MarkSceneDirty(scene);
            EnsureFolderExists(Path.GetDirectoryName(SandboxScenePath));
            if (!EditorSceneManager.SaveScene(scene, SandboxScenePath))
                throw new InvalidOperationException($"Failed to save scene at {SandboxScenePath}");
        }

        [MenuItem("Tools/Mist & Echo/Apply TASK-03 Silent Hill f Overhaul")]
        public static void ApplyTask03OverhaulFromMenu()
        {
            ApplyTask03OverhaulInternal(exitOnComplete: false);
        }

        public static void ApplyTask03OverhaulBatch()
        {
            ApplyTask03OverhaulInternal(exitOnComplete: true);
        }

        private static void ApplyTask03OverhaulInternal(bool exitOnComplete)
        {
            try
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                // 1. Reimport SK_Rye_Base.fbx, rebuild AC_Rye.controller & PF_Rye_Visual, reconnect Player.prefab.
                AssetPackBuilder.RebuildRyeControllerAndPrefab();

                // 2. Update Player.prefab movement speeds, smoothing, no jump, and chest-level CameraTarget.
                using (var playerEdit = new PrefabUtility.EditPrefabContentsScope(PlayerPrefabPath))
                {
                    GameObject player = playerEdit.prefabContentsRoot;
                    ThirdPersonMover mover = player.GetComponent<ThirdPersonMover>();
                    if (mover != null)
                    {
                        var so = new SerializedObject(mover);
                        so.FindProperty("walkSpeed").floatValue = 1.65f;
                        so.FindProperty("sprintSpeed").floatValue = 3.6f;
                        so.FindProperty("moveSmoothTime").floatValue = 0.16f;
                        so.FindProperty("stopSmoothTime").floatValue = 0.14f;
                        so.FindProperty("rotationSmoothTime").floatValue = 0.18f;
                        so.FindProperty("jumpAction").objectReferenceValue = null;
                        so.ApplyModifiedPropertiesWithoutUndo();
                    }

                    Transform camTarget = player.transform.Find("CameraTarget");
                    if (camTarget != null)
                        camTarget.localPosition = new Vector3(0f, 1.38f, 0f);
                }

                // 3. Update PlayerCameraRig.prefab with Silent Hill f over-the-shoulder framing & gentle smoothing.
                using (var rigEdit = new PrefabUtility.EditPrefabContentsScope(CameraRigPrefabPath))
                {
                    GameObject rig = rigEdit.prefabContentsRoot;
                    ApplySilentHillCameraPreset(rig);
                }

                AssetDatabase.SaveAssets();

                // 4. Sync both playable scenes so stale instance overrides don't shadow the OTS prefab & slower speeds.
                SyncScenePlayerAndCamera(SandboxScenePath, "Logs/Task03_OTS_Sandbox.png", new Vector3(-22.4f, 0.05f, 9.8f), 10f);
                SyncScenePlayerAndCamera("Assets/_Game/Scenes/Zone_01_Shore.unity", "Logs/Task03_OTS_Shore.png", null, null);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                Debug.Log("[ThirdPersonSandboxBuilder] Applied TASK-03 Silent Hill f OTS overhaul cleanly.");

                if (exitOnComplete)
                    EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ThirdPersonSandboxBuilder] TASK-03 overhaul failed:\n{ex}");
                if (exitOnComplete)
                    EditorApplication.Exit(1);
            }
        }

        private static void ApplySilentHillCameraPreset(GameObject rig)
        {
            var cmCam = rig.GetComponent<CinemachineCamera>();
            if (cmCam != null)
            {
                var lens = cmCam.Lens;
                lens.FieldOfView = 55f;
                cmCam.Lens = lens;
            }

            var orbital = rig.GetComponent<CinemachineOrbitalFollow>();
            if (orbital != null)
            {
                orbital.Radius = 1.85f;
                orbital.TargetOffset = Vector3.zero;
                var tracker = orbital.TrackerSettings;
                tracker.BindingMode = BindingMode.WorldSpace;
                tracker.PositionDamping = new Vector3(0.32f, 0.36f, 0.32f);
                orbital.TrackerSettings = tracker;

                var vAxis = orbital.VerticalAxis;
                vAxis.Value = 7f;
                vAxis.Center = 7f;
                vAxis.Range = new Vector2(-18f, 50f);
                orbital.VerticalAxis = vAxis;
            }

            var composer = rig.GetComponent<CinemachineRotationComposer>();
            if (composer != null)
            {
                composer.TargetOffset = new Vector3(0f, 0.04f, 0f);
                composer.Damping = new Vector2(0.22f, 0.26f);
                var comp = composer.Composition;
                comp.ScreenPosition = new Vector2(-0.18f, 0.06f);
                comp.DeadZone.Enabled = false;
                composer.Composition = comp;
            }

            var inputAxis = rig.GetComponent<CinemachineInputAxisController>();
            if (inputAxis != null && inputAxis.Controllers != null)
            {
                foreach (var c in inputAxis.Controllers)
                {
                    if (c == null) continue;
                    if (c.Name == "Look Orbit X" || c.Name == "Look Orbit Y")
                    {
                        c.Input.Gain = c.Name == "Look Orbit X" ? 1f : -1f;
                        c.Driver = new DefaultInputAxisDriver { AccelTime = 0.08f, DecelTime = 0.14f };
                    }
                }
            }

            var deoccluder = rig.GetComponent<CinemachineDeoccluder>();
            if (deoccluder != null)
            {
                var avoid = deoccluder.AvoidObstacles;
                avoid.CameraRadius = 0.18f;
                avoid.Damping = 0.38f;
                avoid.DampingWhenOccluded = 0.05f;
                deoccluder.AvoidObstacles = avoid;
            }

            var camCtrl = rig.GetComponent<ThirdPersonCameraController>();
            if (camCtrl != null)
            {
                camCtrl.CacheComponentReferences();
                var so = new SerializedObject(camCtrl);
                so.FindProperty("baseFov").floatValue = 55f;
                so.FindProperty("sprintFov").floatValue = 59f;
                so.FindProperty("fovSmoothSpeed").floatValue = 3.8f;
                so.FindProperty("sprintRadiusPullback").floatValue = 0.22f;
                so.FindProperty("radiusSmoothSpeed").floatValue = 3.5f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SyncScenePlayerAndCamera(string scenePath, string screenshotPath, Vector3? previewPos, float? previewYaw)
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            var mover = UnityEngine.Object.FindAnyObjectByType<ThirdPersonMover>();
            if (mover != null)
            {
                var so = new SerializedObject(mover);
                RevertIfOverride(so, "walkSpeed");
                RevertIfOverride(so, "sprintSpeed");
                RevertIfOverride(so, "moveSmoothTime");
                RevertIfOverride(so, "stopSmoothTime");
                RevertIfOverride(so, "rotationSmoothTime");
                RevertIfOverride(so, "jumpAction");
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            var camCtrl = UnityEngine.Object.FindAnyObjectByType<ThirdPersonCameraController>();
            if (camCtrl != null)
            {
                foreach (Component comp in camCtrl.GetComponents<Component>())
                {
                    if (comp == null || comp is Transform)
                        continue;

                    var so = new SerializedObject(comp);
                    if (comp is CinemachineCamera)
                    {
                        RevertIfOverride(so, "Lens.FieldOfView");
                    }
                    else if (comp is CinemachineOrbitalFollow)
                    {
                        RevertIfOverride(so, "Radius");
                        RevertIfOverride(so, "TargetOffset");
                        RevertIfOverride(so, "TrackerSettings.PositionDamping");
                        RevertIfOverride(so, "VerticalAxis.Value");
                        RevertIfOverride(so, "VerticalAxis.Center");
                        RevertIfOverride(so, "VerticalAxis.Range");
                    }
                    else if (comp is CinemachineRotationComposer)
                    {
                        RevertIfOverride(so, "TargetOffset");
                        RevertIfOverride(so, "Damping");
                        RevertIfOverride(so, "Composition.ScreenPosition");
                    }
                    else if (comp is CinemachineDeoccluder)
                    {
                        RevertIfOverride(so, "AvoidObstacles.CameraRadius");
                        RevertIfOverride(so, "AvoidObstacles.Damping");
                        RevertIfOverride(so, "AvoidObstacles.DampingWhenOccluded");
                    }
                    else if (comp is ThirdPersonCameraController)
                    {
                        RevertIfOverride(so, "baseFov");
                        RevertIfOverride(so, "sprintFov");
                        RevertIfOverride(so, "fovSmoothSpeed");
                        RevertIfOverride(so, "sprintRadiusPullback");
                        RevertIfOverride(so, "radiusSmoothSpeed");
                        camCtrl.CacheComponentReferences();
                    }
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            if (scenePath.EndsWith("Zone_01_Shore.unity", StringComparison.OrdinalIgnoreCase) && mover != null)
            {
                var wakeSeq = UnityEngine.Object.FindAnyObjectByType<ShoreWakeUpSequence>();
                if (wakeSeq == null)
                {
                    var wakeGo = new GameObject("ShoreWakeUpSequence");
                    wakeSeq = wakeGo.AddComponent<ShoreWakeUpSequence>();
                }

                var overlayChannel = AssetDatabase.LoadAssetAtPath<BoolEventChannelSO>("Assets/_Game/ScriptableObjects/Events/OnUIOverlayToggled.asset");
                var wakeSo = new SerializedObject(wakeSeq);
                wakeSo.FindProperty("playerMover").objectReferenceValue = mover;
                wakeSo.FindProperty("animationBridge").objectReferenceValue = mover.GetComponent<MistAndEcho.PlayerVisuals.PlayerAnimationBridge>();
                wakeSo.FindProperty("cameraController").objectReferenceValue = camCtrl;
                wakeSo.FindProperty("overlayChannel").objectReferenceValue = overlayChannel;
                wakeSo.FindProperty("playOnStart").boolValue = true;
                wakeSo.FindProperty("duration").floatValue = 5.0f;
                wakeSo.FindProperty("startPitch").floatValue = 2.0f;
                wakeSo.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, scenePath);

            CaptureOtsPreviewScreenshot(mover, screenshotPath, previewPos, previewYaw);
        }

        private static void RevertIfOverride(SerializedObject so, string propPath)
        {
            SerializedProperty prop = so.FindProperty(propPath);
            if (prop != null && prop.prefabOverride)
                PrefabUtility.RevertPropertyOverride(prop, InteractionMode.AutomatedAction);
        }

        private static void CaptureOtsPreviewScreenshot(ThirdPersonMover mover, string outputPath, Vector3? tempPos, float? tempYaw)
        {
            Camera cam = Camera.main;
            if (cam == null || mover == null)
                return;

            Vector3 origPos = mover.transform.position;
            Quaternion origRot = mover.transform.rotation;
            Vector3 origCamPos = cam.transform.position;
            Quaternion origCamRot = cam.transform.rotation;
            float origFov = cam.fieldOfView;

            try
            {
                if (tempPos.HasValue)
                    mover.transform.position = tempPos.Value;
                if (tempYaw.HasValue)
                    mover.transform.rotation = Quaternion.Euler(0f, tempYaw.Value, 0f);

                Animator anim = mover.GetComponentInChildren<Animator>();
                if (anim != null && anim.runtimeAnimatorController != null)
                {
                    AnimationClip idle = Array.Find(anim.runtimeAnimatorController.animationClips, c => c.name.EndsWith("Idle"));
                    if (idle != null)
                        idle.SampleAnimation(anim.gameObject, 0.25f);
                }

                // Frame camera using the exact Silent Hill f OTS rig geometry (Radius=2.15, Pitch=7 deg, ScreenPos=-0.18,0.16)
                Vector3 fwd = mover.transform.forward;
                Vector3 right = mover.transform.right;
                Vector3 targetPos = mover.transform.position + new Vector3(0f, 1.48f, 0f);
                Vector3 camOffset = (-fwd * Mathf.Cos(7f * Mathf.Deg2Rad) + Vector3.up * Mathf.Sin(7f * Mathf.Deg2Rad)) * 2.15f;
                Vector3 eye = targetPos + camOffset + right * 0.44f;
                Vector3 lookAt = targetPos + fwd * 3.8f + right * 0.56f - Vector3.up * 0.10f;

                cam.transform.position = eye;
                cam.transform.LookAt(lookAt);
                cam.fieldOfView = 55f;

                RenderTexture rt = RenderTexture.GetTemporary(960, 540, 24);
                RenderTexture prevTarget = cam.targetTexture;
                RenderTexture prevActive = RenderTexture.active;
                Texture2D tex = null;
                try
                {
                    cam.targetTexture = rt;
                    cam.Render();
                    cam.Render();
                    RenderTexture.active = rt;
                    tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
                    tex.Apply();
                    Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
                    File.WriteAllBytes(outputPath, tex.EncodeToPNG());
                }
                finally
                {
                    cam.targetTexture = prevTarget;
                    RenderTexture.active = prevActive;
                    RenderTexture.ReleaseTemporary(rt);
                    if (tex != null)
                        UnityEngine.Object.DestroyImmediate(tex);
                }
            }
            finally
            {
                mover.transform.SetPositionAndRotation(origPos, origRot);
                cam.transform.SetPositionAndRotation(origCamPos, origCamRot);
                cam.fieldOfView = origFov;
            }
        }

        private static GameObject CreateVisualPrimitive(
            string objName,
            PrimitiveType primitiveType,
            Transform parent,
            Vector3 localPos,
            Vector3 localEuler,
            Vector3 localScale,
            Material material)
        {
            GameObject go = GameObject.CreatePrimitive(primitiveType);
            go.name = objName;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localEulerAngles = localEuler;
            go.transform.localScale = localScale;

            Collider col = go.GetComponent<Collider>();
            if (col != null)
                UnityEngine.Object.DestroyImmediate(col);

            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null)
                renderer.sharedMaterial = material;

            return go;
        }

        private static GameObject CreateSolidBlock(
            string objName,
            Transform parent,
            Vector3 position,
            Vector3 eulerAngles,
            Vector3 scale,
            Material material)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = objName;
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.eulerAngles = eulerAngles;
            go.transform.localScale = scale;

            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null)
                renderer.sharedMaterial = material;

            return go;
        }

        private static InputActionReference FindInputActionRef(string assetPath, string actionName)
        {
            UnityEngine.Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            foreach (UnityEngine.Object obj in subAssets)
            {
                if (obj is InputActionReference actionRef && actionRef.name == actionName)
                    return actionRef;
            }

            throw new InvalidOperationException(
                $"InputActionReference '{actionName}' not found inside '{assetPath}'. Found {subAssets.Length} sub-assets.");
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
