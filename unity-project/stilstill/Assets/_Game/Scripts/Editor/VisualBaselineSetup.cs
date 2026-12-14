using System;
using System.IO;
using System.Text;
using MistAndEcho.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace MistAndEcho.EditorTools
{
    /// <summary>
    /// Creates and validates the TASK-02 Visual Baseline:
    /// PaletteSettingsSO asset, overcast gradient Skybox, URP base materials,
    /// Global Volume profile (ACES, Bloom, Vignette, subtle ColorAdjustments),
    /// and Sandbox_Test.unity with ExponentialSquared fog and zero Default-Material objects.
    /// </summary>
    public static class VisualBaselineSetup
    {
        const string PaletteAssetPath = "Assets/_Game/ScriptableObjects/Palette/MistAndEchoPalette.asset";
        const string MaterialsFolder = "Assets/_Game/Art/Materials";
        const string VolumeProfilePath = "Assets/_Game/Art/Materials/OvercastVolumeProfile.asset";
        const string SandboxScenePath = "Assets/_Game/Scenes/Sandbox_Test.unity";

        const string SkyboxShaderName = "MistAndEcho/OvercastGradientSkybox";
        const string UrpLitShaderName = "Universal Render Pipeline/Lit";

        [MenuItem("Tools/Mist & Echo/Setup Visual Baseline (TASK-02)")]
        public static void SetupFromMenu()
        {
            RunSetup();
            RunVerification();
            Debug.Log("[VisualBaselineSetup] Setup and verification succeeded.");
        }

        [MenuItem("Tools/Mist & Echo/Verify Visual Baseline (TASK-02)")]
        public static void VerifyFromMenu()
        {
            RunVerification();
            Debug.Log("[VisualBaselineSetup] Verification succeeded.");
        }

        /// <summary>
        /// Batch-mode entry point:
        /// -executeMethod MistAndEcho.EditorTools.VisualBaselineSetup.BuildAndVerifyBatch
        /// </summary>
        public static void BuildAndVerifyBatch()
        {
            try
            {
                RunSetup();
                RunVerification();
                Debug.Log("[VisualBaselineSetup] Batch build and verification PASSED.");
                if (Application.isBatchMode)
                    EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[VisualBaselineSetup] Batch build/verification FAILED:\n{ex}");
                if (Application.isBatchMode)
                    EditorApplication.Exit(1);
            }
        }

        static void RunSetup()
        {
            EnsureFolder("Assets/_Game/ScriptableObjects/Palette");
            EnsureFolder(MaterialsFolder);
            EnsureFolder("Assets/_Game/Scenes");

            // 0. Ensure active URP Asset uses HDR + HighDynamicRange color grading so ACES Tonemapping runs
            var urpAsset = UniversalRenderPipeline.asset;
            if (urpAsset != null)
            {
                bool changedUrp = false;
                if (!urpAsset.supportsHDR)
                {
                    urpAsset.supportsHDR = true;
                    changedUrp = true;
                }
                if (urpAsset.colorGradingMode != ColorGradingMode.HighDynamicRange)
                {
                    urpAsset.colorGradingMode = ColorGradingMode.HighDynamicRange;
                    changedUrp = true;
                }
                if (changedUrp)
                    EditorUtility.SetDirty(urpAsset);
            }

            // 1. PaletteSettingsSO
            PaletteSettingsSO palette = LoadOrCreateAsset<PaletteSettingsSO>(PaletteAssetPath);
            palette.ResetToArtBibleDefaults();
            EditorUtility.SetDirty(palette);

            // 2. Overcast gradient Skybox material (#5A636C -> #7E878E)
            Shader skyboxShader = Shader.Find(SkyboxShaderName);
            if (skyboxShader == null)
                throw new InvalidOperationException($"Skybox shader '{SkyboxShaderName}' not found.");

            Material skyboxMat = LoadOrCreateMaterial($"{MaterialsFolder}/M_OvercastSkybox.mat", skyboxShader);
            skyboxMat.SetColor("_TopColor", palette.overcastSky);
            skyboxMat.SetColor("_HorizonColor", palette.fogMist);
            skyboxMat.SetColor("_BottomColor", Color.Lerp(palette.fogMist, palette.groundMuted, 0.35f));
            skyboxMat.SetFloat("_SkyExponent", 1.15f);
            skyboxMat.SetFloat("_HorizonHeight", 0.0f);
            EditorUtility.SetDirty(skyboxMat);

            // 3. Base URP/Lit Materials (Smoothness 0.05-0.2 per 02_Art_Bible)
            Shader urpLit = Shader.Find(UrpLitShaderName);
            if (urpLit == null)
                throw new InvalidOperationException($"URP Lit shader '{UrpLitShaderName}' not found.");

            Material matGround = CreateOrUpdateLitMaterial($"{MaterialsFolder}/M_GroundMuted.mat", urpLit, palette.groundMuted, 0.10f);
            Material matFoliage = CreateOrUpdateLitMaterial($"{MaterialsFolder}/M_FoliageDry.mat", urpLit, palette.foliageDry, 0.12f);
            Material matTimber = CreateOrUpdateLitMaterial($"{MaterialsFolder}/M_TimberDark.mat", urpLit, palette.timberDark, 0.15f);
            Material matHeroPrimary = CreateOrUpdateLitMaterial($"{MaterialsFolder}/M_HeroPrimary.mat", urpLit, palette.heroPrimary, 0.18f);
            Material matHeroSecondary = CreateOrUpdateLitMaterial($"{MaterialsFolder}/M_HeroSecondary.mat", urpLit, palette.heroSecondary, 0.18f);
            CreateOrUpdateLitMaterial($"{MaterialsFolder}/M_ShadowCool.mat", urpLit, palette.shadowCool, 0.10f);
            Material matAccentWarm = CreateOrUpdateEmissiveMaterial($"{MaterialsFolder}/M_AccentWarm_Emissive.mat", urpLit, palette.accentWarm, 4.8f, 0.20f);
            Material matAccentMemory = CreateOrUpdateEmissiveMaterial($"{MaterialsFolder}/M_AccentMemory_Emissive.mat", urpLit, palette.accentMemory, 5.0f, 0.20f);

            // 4. URP Volume Profile (ACES Tonemapping, subtle Bloom for lanterns/memory, soft Vignette)
            VolumeProfile volumeProfile = LoadOrCreateAsset<VolumeProfile>(VolumeProfilePath);
            ConfigureVolumeProfile(volumeProfile, palette);
            EditorUtility.SetDirty(volumeProfile);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // 5. Build or non-destructively update Sandbox_Test.unity
            if (TryUpdateExistingGameplaySandbox(skyboxMat, volumeProfile, palette))
            {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                return;
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // RenderSettings: Skybox, ExponentialSquared Fog (#7E878E, 25-60m visibility), Trilight Ambient
            RenderSettings.skybox = skyboxMat;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = palette.fogMist;
            RenderSettings.fogDensity = palette.fogDensity;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = palette.overcastSky;
            RenderSettings.ambientEquatorColor = palette.fogMist;
            RenderSettings.ambientGroundColor = palette.shadowCool;
            RenderSettings.reflectionIntensity = 0.45f;

            // Main Camera
            var cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            cameraGo.transform.position = new Vector3(0f, 2.1f, -9f);
            cameraGo.transform.rotation = Quaternion.Euler(4.5f, 0f, 0f);

            var camera = cameraGo.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.backgroundColor = palette.fogMist;
            camera.fieldOfView = 55f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 200f;

            cameraGo.AddComponent<AudioListener>();
            var cameraData = cameraGo.AddComponent<UniversalAdditionalCameraData>();
            cameraData.renderType = CameraRenderType.Base;
            cameraData.renderPostProcessing = true;
            cameraData.volumeLayerMask = ~0;
            cameraData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            // Soft Overcast Directional Light
            var lightGo = new GameObject("Directional Light");
            lightGo.transform.rotation = Quaternion.Euler(38f, -32f, 0f);
            var dirLight = lightGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.color = Color.Lerp(Color.white, palette.fogMist, 0.25f);
            dirLight.intensity = 1.15f;
            dirLight.shadows = LightShadows.Soft;
            dirLight.shadowStrength = 0.45f;
            lightGo.AddComponent<UniversalAdditionalLightData>();
            RenderSettings.sun = dirLight;

            // Global Post-Processing Volume
            var volumeGo = new GameObject("Global Volume");
            volumeGo.layer = 0; // Default
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 0f;
            volume.weight = 1f;
            volume.sharedProfile = volumeProfile;

            // Visual Baseline Environment Composition (tests 25-60m fog falloff & accents)
            var envRoot = new GameObject("Environment_VisualBaseline");

            // Ground plane
            CreatePrimitive("Ground_Field", PrimitiveType.Plane, envRoot.transform,
                new Vector3(0f, 0f, 25f), Vector3.zero, new Vector3(14f, 1f, 14f), matGround);

            // Distant muted hills (45-62m) to test fog dissolution
            CreatePrimitive("DistantHill_Left", PrimitiveType.Sphere, envRoot.transform,
                new Vector3(-24f, -3.5f, 48f), Vector3.zero, new Vector3(34f, 12f, 24f), matGround);
            CreatePrimitive("DistantHill_Right", PrimitiveType.Sphere, envRoot.transform,
                new Vector3(26f, -4.0f, 56f), Vector3.zero, new Vector3(38f, 14f, 26f), matGround);
            CreatePrimitive("DistantHill_Center", PrimitiveType.Sphere, envRoot.transform,
                new Vector3(2f, -5.0f, 64f), Vector3.zero, new Vector3(44f, 14f, 24f), matGround);

            // Silhouette wooden poles at 16m, 30m, 46m (25-60m visibility test)
            CreateUtilityPole("Pole_Near_16m", envRoot.transform, new Vector3(-5.5f, 0f, 7f), 5.2f, matTimber);
            CreateUtilityPole("Pole_Mid_30m", envRoot.transform, new Vector3(-2.5f, 0f, 21f), 5.6f, matTimber);
            CreateUtilityPole("Pole_Far_46m", envRoot.transform, new Vector3(1.5f, 0f, 37f), 6.0f, matTimber);

            // Ruined cabin silhouette at ~36m
            var ruinRoot = new GameObject("RuinedHouse_Silhouette_36m");
            ruinRoot.transform.SetParent(envRoot.transform, false);
            ruinRoot.transform.position = new Vector3(8.5f, 0f, 27f);
            ruinRoot.transform.rotation = Quaternion.Euler(0f, -18f, 0f);
            CreatePrimitive("Walls", PrimitiveType.Cube, ruinRoot.transform,
                new Vector3(0f, 2.0f, 0f), Vector3.zero, new Vector3(6.0f, 4.0f, 4.5f), matTimber);
            CreatePrimitive("RoofSlope_L", PrimitiveType.Cube, ruinRoot.transform,
                new Vector3(-1.6f, 4.7f, 0f), new Vector3(0f, 0f, 28f), new Vector3(4.0f, 0.25f, 5.0f), matTimber);
            CreatePrimitive("RoofSlope_R", PrimitiveType.Cube, ruinRoot.transform,
                new Vector3(1.6f, 4.7f, 0f), new Vector3(0f, 0f, -28f), new Vector3(4.0f, 0.25f, 5.0f), matTimber);

            // Dry foliage clusters
            CreatePrimitive("FoliageCluster_1", PrimitiveType.Sphere, envRoot.transform,
                new Vector3(-3.2f, 0.35f, 3.5f), Vector3.zero, new Vector3(1.6f, 0.8f, 1.4f), matFoliage);
            CreatePrimitive("FoliageCluster_2", PrimitiveType.Sphere, envRoot.transform,
                new Vector3(4.4f, 0.4f, 10.5f), Vector3.zero, new Vector3(2.2f, 0.9f, 1.8f), matFoliage);
            CreatePrimitive("FoliageCluster_3", PrimitiveType.Sphere, envRoot.transform,
                new Vector3(-7.0f, 0.45f, 16.0f), Vector3.zero, new Vector3(2.6f, 1.0f, 2.1f), matFoliage);

            // Hero silhouette scale reference (1.8m tall)
            var heroRef = new GameObject("HeroSilhouette_Ref");
            heroRef.transform.SetParent(envRoot.transform, false);
            heroRef.transform.position = new Vector3(0f, 0f, -1.5f);
            CreatePrimitive("Hero_Body", PrimitiveType.Capsule, heroRef.transform,
                new Vector3(0f, 0.9f, 0f), Vector3.zero, new Vector3(0.55f, 0.9f, 0.55f), matHeroPrimary);
            CreatePrimitive("Hero_AccentCollar", PrimitiveType.Cylinder, heroRef.transform,
                new Vector3(0f, 1.32f, 0f), Vector3.zero, new Vector3(0.58f, 0.08f, 0.58f), matHeroSecondary);

            // Warm lantern beacon (tests AccentWarm + Bloom)
            var lanternRoot = new GameObject("Lantern_Beacon");
            lanternRoot.transform.SetParent(envRoot.transform, false);
            lanternRoot.transform.position = new Vector3(-3.8f, 0f, 6.5f);
            CreatePrimitive("Lantern_Post", PrimitiveType.Cylinder, lanternRoot.transform,
                new Vector3(0f, 1.1f, 0f), Vector3.zero, new Vector3(0.14f, 1.1f, 0.14f), matTimber);
            CreatePrimitive("Lantern_Flame", PrimitiveType.Sphere, lanternRoot.transform,
                new Vector3(0f, 2.3f, 0f), Vector3.zero, new Vector3(0.28f, 0.34f, 0.28f), matAccentWarm);
            var lanternLightGo = new GameObject("Lantern_Light");
            lanternLightGo.transform.SetParent(lanternRoot.transform, false);
            lanternLightGo.transform.localPosition = new Vector3(0f, 2.3f, 0f);
            var lanternLight = lanternLightGo.AddComponent<Light>();
            lanternLight.type = LightType.Point;
            lanternLight.color = palette.accentWarm;
            lanternLight.intensity = 6.5f;
            lanternLight.range = 10f;
            lanternLightGo.AddComponent<UniversalAdditionalLightData>();

            // Memory echo marker (tests AccentMemory + Bloom)
            var memoryRoot = new GameObject("MemoryEcho_Marker");
            memoryRoot.transform.SetParent(envRoot.transform, false);
            memoryRoot.transform.position = new Vector3(3.4f, 1.35f, 14f);
            CreatePrimitive("Memory_Orb", PrimitiveType.Sphere, memoryRoot.transform,
                Vector3.zero, Vector3.zero, new Vector3(0.32f, 0.32f, 0.32f), matAccentMemory);
            var memoryLightGo = new GameObject("Memory_Light");
            memoryLightGo.transform.SetParent(memoryRoot.transform, false);
            var memoryLight = memoryLightGo.AddComponent<Light>();
            memoryLight.type = LightType.Point;
            memoryLight.color = palette.accentMemory;
            memoryLight.intensity = 4.5f;
            memoryLight.range = 8f;
            memoryLightGo.AddComponent<UniversalAdditionalLightData>();

            bool saved = EditorSceneManager.SaveScene(scene, SandboxScenePath);
            if (!saved)
                throw new InvalidOperationException($"Failed to save scene at '{SandboxScenePath}'.");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        static void ConfigureVolumeProfile(VolumeProfile profile, PaletteSettingsSO palette)
        {
            // Clean up any null component slots before configuring
            profile.components.RemoveAll(c => c == null);

            var tonemapping = GetOrAddVolumeComponent<Tonemapping>(profile);
            tonemapping.active = true;
            tonemapping.mode.overrideState = true;
            tonemapping.mode.value = TonemappingMode.ACES;
            EditorUtility.SetDirty(tonemapping);

            var bloom = GetOrAddVolumeComponent<Bloom>(profile);
            bloom.active = true;
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 0.90f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.45f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.72f;
            bloom.highQualityFiltering.overrideState = true;
            bloom.highQualityFiltering.value = true;
            bloom.tint.overrideState = true;
            bloom.tint.value = Color.white;
            EditorUtility.SetDirty(bloom);

            var vignette = GetOrAddVolumeComponent<Vignette>(profile);
            vignette.active = true;
            vignette.color.overrideState = true;
            vignette.color.value = palette.shadowCool;
            vignette.intensity.overrideState = true;
            vignette.intensity.value = 0.28f;
            vignette.smoothness.overrideState = true;
            vignette.smoothness.value = 0.45f;
            EditorUtility.SetDirty(vignette);

            var colorAdj = GetOrAddVolumeComponent<ColorAdjustments>(profile);
            colorAdj.active = true;
            colorAdj.postExposure.overrideState = true;
            colorAdj.postExposure.value = 0.0f;
            colorAdj.contrast.overrideState = true;
            colorAdj.contrast.value = 8.0f;
            colorAdj.saturation.overrideState = true;
            colorAdj.saturation.value = -8.0f;
            EditorUtility.SetDirty(colorAdj);

            EditorUtility.SetDirty(profile);
        }

        static T GetOrAddVolumeComponent<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (!profile.TryGet<T>(out var comp) || comp == null)
                comp = profile.Add<T>(false);

            comp.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            if (!EditorUtility.IsPersistent(comp) && EditorUtility.IsPersistent(profile))
                AssetDatabase.AddObjectToAsset(comp, profile);

            return comp;
        }

        static void RunVerification()
        {
            var issues = new StringBuilder();

            // 1. Check URP active, HDR & HDR Color Grading (required for ACES Tonemapping)
            var urpAsset = UniversalRenderPipeline.asset;
            if (urpAsset == null)
            {
                issues.AppendLine("URP is not the active render pipeline.");
            }
            else
            {
                if (!urpAsset.supportsHDR)
                    issues.AppendLine("URP Asset has HDR disabled (required for ACES Tonemapping & HDR Bloom).");
                if (urpAsset.colorGradingMode != ColorGradingMode.HighDynamicRange)
                    issues.AppendLine($"URP Asset colorGradingMode is {urpAsset.colorGradingMode}; HighDynamicRange is required for ACES Tonemapping.");
            }

            // 2. Re-open Sandbox_Test.unity from disk to verify persisted state
            Scene scene = EditorSceneManager.OpenScene(SandboxScenePath, OpenSceneMode.Single);
            if (!scene.IsValid() || !scene.isLoaded)
                issues.AppendLine($"Failed to open '{SandboxScenePath}'.");

            // 3. Verify Skybox
            if (RenderSettings.skybox == null)
                issues.AppendLine("RenderSettings.skybox is null.");
            else if (RenderSettings.skybox.shader == null || RenderSettings.skybox.shader.name != SkyboxShaderName)
                issues.AppendLine($"Expected skybox shader '{SkyboxShaderName}', got '{RenderSettings.skybox.shader?.name}'.");

            // 4. Verify Fog
            if (!RenderSettings.fog)
                issues.AppendLine("RenderSettings.fog is disabled.");
            if (RenderSettings.fogMode != FogMode.ExponentialSquared)
                issues.AppendLine($"Expected FogMode.ExponentialSquared, got {RenderSettings.fogMode}.");
            if (!ColorsApproxEqual(RenderSettings.fogColor, Palette.FogMist))
                issues.AppendLine($"FogColor mismatch. Expected {Palette.FogMist}, got {RenderSettings.fogColor}.");
            if (RenderSettings.fogDensity < 0.02f || RenderSettings.fogDensity > 0.05f)
                issues.AppendLine($"FogDensity {RenderSettings.fogDensity} is outside expected 25-60m range [0.02, 0.05].");

            var sun = RenderSettings.sun;
            if (sun == null || sun.type != LightType.Directional ||
                sun.shadows != LightShadows.Soft || !Mathf.Approximately(sun.shadowStrength, 0.45f))
                issues.AppendLine("Expected a directional sun with soft shadows at strength 0.45.");

            // 5. Verify Camera & Post-Processing
            Camera cam = Camera.main;
            if (cam == null)
            {
                issues.AppendLine("No Main Camera found in Sandbox_Test.");
            }
            else if (!cam.TryGetComponent<UniversalAdditionalCameraData>(out var camData))
            {
                issues.AppendLine("Main Camera is missing UniversalAdditionalCameraData.");
            }
            else
            {
                if (!camData.renderPostProcessing)
                    issues.AppendLine("Main Camera renderPostProcessing is false.");

                var volumes = UnityEngine.Object.FindObjectsByType<Volume>();
                if (volumes.Length == 0)
                {
                    issues.AppendLine("No Volume component found in Sandbox_Test.");
                }
                else
                {
                    foreach (var vol in volumes)
                    {
                        if (!vol.enabled)
                            issues.AppendLine($"Volume '{vol.name}' is disabled.");
                        if ((camData.volumeLayerMask & (1 << vol.gameObject.layer)) == 0)
                            issues.AppendLine($"Volume '{vol.name}' layer {vol.gameObject.layer} is not in camera volumeLayerMask.");
                        if (vol.sharedProfile == null)
                        {
                            issues.AppendLine($"Volume '{vol.name}' has null sharedProfile.");
                            continue;
                        }

                        if (vol.sharedProfile.components.Exists(c => c == null))
                            issues.AppendLine($"Volume '{vol.name}' profile contains null component entries.");
                        if (!vol.sharedProfile.TryGet<Tonemapping>(out var tm) || !tm.mode.overrideState || tm.mode.value != TonemappingMode.ACES)
                            issues.AppendLine("Tonemapping ACES override missing or disabled.");
                        if (!vol.sharedProfile.TryGet<Bloom>(out var bl) || !bl.intensity.overrideState || bl.intensity.value <= 0f)
                            issues.AppendLine("Bloom override missing or intensity <= 0.");
                        if (!vol.sharedProfile.TryGet<Vignette>(out var vig) || !vig.intensity.overrideState || vig.intensity.value <= 0f)
                            issues.AppendLine("Vignette override missing or intensity <= 0.");
                        if (!vol.sharedProfile.TryGet<ColorAdjustments>(out var ca) || !ca.contrast.overrideState || !ca.saturation.overrideState)
                            issues.AppendLine("ColorAdjustments override missing or disabled.");
                    }
                }
            }

            // 6. Verify zero Default-Material and zero broken shaders in scene
            var renderers = UnityEngine.Object.FindObjectsByType<Renderer>();
            if (renderers.Length == 0)
                issues.AppendLine("Sandbox_Test has no Renderers.");

            foreach (var r in renderers)
            {
                foreach (var mat in r.sharedMaterials)
                {
                    if (mat == null)
                    {
                        issues.AppendLine($"Renderer '{r.name}' has a null material.");
                        continue;
                    }
                    if (mat.name.StartsWith("Default-Material", StringComparison.OrdinalIgnoreCase) ||
                        mat.name.Equals("Lit", StringComparison.OrdinalIgnoreCase))
                    {
                        issues.AppendLine($"Renderer '{r.name}' uses default material '{mat.name}'.");
                    }
                    if (mat.shader == null || mat.shader.name == "Hidden/InternalErrorShader")
                    {
                        issues.AppendLine($"Renderer '{r.name}' material '{mat.name}' has a broken/error shader.");
                    }
                    if (mat.IsKeywordEnabled("_EMISSION") && mat.HasProperty("_EmissionColor"))
                    {
                        Color em = mat.GetColor("_EmissionColor");
                        if (Mathf.Max(em.r, Mathf.Max(em.g, em.b)) <= 1.0f)
                            issues.AppendLine($"Emissive material '{mat.name}' peak emission {em} is <= 1.0 (will not trigger HDR Bloom above threshold 1.0).");
                        if (Mathf.Abs(em.a - 1f) > 0.01f)
                            issues.AppendLine($"Emissive material '{mat.name}' has invalid alpha {em.a} (expected 1.0).");
                    }
                }
            }

            if (issues.Length > 0)
                throw new InvalidOperationException("Visual Baseline verification failed:\n" + issues);

            VerifyEmissiveAsset($"{MaterialsFolder}/M_AccentWarm_Emissive.mat", issues);
            VerifyEmissiveAsset($"{MaterialsFolder}/M_AccentMemory_Emissive.mat", issues);

            if (issues.Length > 0)
                throw new InvalidOperationException("Visual Baseline emissive verification failed:\n" + issues);
        }

        static void VerifyEmissiveAsset(string assetPath, StringBuilder issues)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                issues.AppendLine($"Missing emissive material '{assetPath}'.");
                return;
            }

            if (!mat.IsKeywordEnabled("_EMISSION"))
                issues.AppendLine($"Emissive material '{assetPath}' does not have '_EMISSION' keyword enabled.");

            if (!mat.HasProperty("_EmissionColor"))
            {
                issues.AppendLine($"Emissive material '{assetPath}' has no '_EmissionColor' property.");
                return;
            }

            Color em = mat.GetColor("_EmissionColor");
            if (Mathf.Max(em.r, Mathf.Max(em.g, em.b)) <= 1.0f)
                issues.AppendLine($"Emissive material '{assetPath}' peak emission {em} is <= 1.0.");
            if (Mathf.Abs(em.a - 1f) > 0.01f)
                issues.AppendLine($"Emissive material '{assetPath}' has invalid alpha {em.a} (expected 1.0).");
        }

        static bool TryUpdateExistingGameplaySandbox(Material skyboxMat, VolumeProfile volumeProfile, PaletteSettingsSO palette)
        {
            if (!File.Exists(Path.GetFullPath(SandboxScenePath)))
                return false;

            Scene scene = EditorSceneManager.OpenScene(SandboxScenePath, OpenSceneMode.Single);
            bool hasGameplayScene = GameObject.Find("Environment_Sandbox") != null
                || GameObject.Find("Task04_InteractionTestProps") != null
                || GameObject.FindGameObjectWithTag("Player") != null;

            if (!hasGameplayScene)
                return false;

            RenderSettings.skybox = skyboxMat;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = palette.fogMist;
            RenderSettings.fogDensity = palette.fogDensity;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = palette.overcastSky;
            RenderSettings.ambientEquatorColor = palette.fogMist;
            RenderSettings.ambientGroundColor = palette.shadowCool;
            RenderSettings.reflectionIntensity = 0.45f;

            var sun = RenderSettings.sun;
            if (sun == null || sun.type != LightType.Directional)
                throw new InvalidOperationException("Sandbox_Test requires a directional sun.");
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.45f;

            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.Skybox;
                cam.backgroundColor = palette.fogMist;
                if (cam.TryGetComponent<UniversalAdditionalCameraData>(out var camData))
                {
                    camData.renderPostProcessing = true;
                    camData.volumeLayerMask = ~0;
                }
            }

            var volumes = UnityEngine.Object.FindObjectsByType<Volume>(FindObjectsInactive.Include);
            if (volumes.Length > 0)
            {
                volumes[0].enabled = true;
                volumes[0].isGlobal = true;
                volumes[0].sharedProfile = volumeProfile;
            }
            else
            {
                var volumeGo = new GameObject("Global Volume");
                volumeGo.layer = 0;
                var volume = volumeGo.AddComponent<Volume>();
                volume.isGlobal = true;
                volume.priority = 0f;
                volume.weight = 1f;
                volume.sharedProfile = volumeProfile;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, SandboxScenePath))
                throw new InvalidOperationException($"Failed to save scene at '{SandboxScenePath}'.");

            Debug.Log("[VisualBaselineSetup] Existing gameplay Sandbox_Test.unity detected; synced TASK-02 lighting, fog, skybox, and Volume profile non-destructively.");
            return true;
        }

        static void CreateUtilityPole(string name, Transform parent, Vector3 position, float height, Material mat)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = position;

            CreatePrimitive("Post", PrimitiveType.Cylinder, root.transform,
                new Vector3(0f, height * 0.5f, 0f), Vector3.zero, new Vector3(0.22f, height * 0.5f, 0.22f), mat);
            CreatePrimitive("Crossbar", PrimitiveType.Cube, root.transform,
                new Vector3(0f, height - 0.55f, 0f), Vector3.zero, new Vector3(1.8f, 0.14f, 0.14f), mat);
        }

        static GameObject CreatePrimitive(
            string name,
            PrimitiveType type,
            Transform parent,
            Vector3 localPosition,
            Vector3 localEulerAngles,
            Vector3 localScale,
            Material material)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.Euler(localEulerAngles);
            go.transform.localScale = localScale;

            if (go.TryGetComponent<Renderer>(out var renderer))
                renderer.sharedMaterial = material;

            return go;
        }

        static Material CreateOrUpdateLitMaterial(string assetPath, Shader shader, Color baseColor, float smoothness)
        {
            Material mat = LoadOrCreateMaterial(assetPath, shader);
            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", 0f);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            SetEmissionKeyword(mat, false);
            mat.SetColor("_EmissionColor", Color.black);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material CreateOrUpdateEmissiveMaterial(
            string assetPath,
            Shader shader,
            Color baseColor,
            float emissionIntensity,
            float smoothness)
        {
            Material mat = LoadOrCreateMaterial(assetPath, shader);
            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", 0f);
            Color linearBase = QualitySettings.activeColorSpace == ColorSpace.Linear ? baseColor.linear : baseColor;
            Color hdrEmission = new Color(
                linearBase.r * emissionIntensity,
                linearBase.g * emissionIntensity,
                linearBase.b * emissionIntensity,
                1f);
            mat.SetColor("_EmissionColor", hdrEmission);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission | MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
            SetEmissionKeyword(mat, true);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void SetEmissionKeyword(Material mat, bool enabled)
        {
            if (mat == null || mat.shader == null)
                return;

            var kw = new LocalKeyword(mat.shader, "_EMISSION");
            if (kw.isValid)
                mat.SetKeyword(kw, enabled);

            if (enabled)
                mat.EnableKeyword("_EMISSION");
            else
                mat.DisableKeyword("_EMISSION");
        }

        static Material LoadOrCreateMaterial(string assetPath, Shader shader)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }
            return mat;
        }

        static T LoadOrCreateAsset<T>(string assetPath) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(assetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, assetPath);
            }
            return asset;
        }

        static void EnsureFolder(string assetFolderPath)
        {
            string fullPath = Path.GetFullPath(assetFolderPath);
            if (!Directory.Exists(fullPath))
                Directory.CreateDirectory(fullPath);
        }

        static bool ColorsApproxEqual(Color a, Color b, float tolerance = 0.01f)
        {
            return Mathf.Abs(a.r - b.r) <= tolerance
                && Mathf.Abs(a.g - b.g) <= tolerance
                && Mathf.Abs(a.b - b.b) <= tolerance;
        }
    }
}
