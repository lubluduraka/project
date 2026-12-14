using System;
using System.IO;
using System.Linq;
using System.Text;
using MistAndEcho.Core;
using MistAndEcho.Player;
using MistAndEcho.Rendering;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MistAndEcho.Editor
{
    /// <summary>
    /// TASK-09 setup, validation, and comparison capture pipeline:
    /// - Configures URP PC_RPAsset (MSAA=Off, HDR, 2 shadow cascades) and attaches PixelationRendererFeature to PC_Renderer.
    /// - Updates OvercastGradientSkybox material (layered drifting rain clouds melting seamlessly into FogMist).
    /// - Configures OvercastVolumeProfile (ACES, desaturated moody grading, >1.0 Bloom threshold, ShadowCool Vignette).
    /// - Builds WindGrass material/prefabs, PathPebbles prefab, and World-Space ChimneySmoke VFX prefab.
    /// - Tunes PlayerCameraRig framing (~55% overcast sky & wires above hero, FOV 56..61).
    /// - Non-destructively adds the Ashwick Field reference composition to Sandbox_Test.unity without disturbing existing test stands.
    /// </summary>
    public static class PixelRetroVisualSetup
    {
        private const string Root = "Assets/_Game/";
        private const string MaterialsFolder = Root + "Art/Materials";
        private const string TexturesVfxFolder = Root + "Art/Textures/VFX";
        private const string EnvModelsFolder = Root + "Art/Models/Environment";
        private const string PropsPrefabsFolder = Root + "Prefabs/Props";
        private const string PlayerPrefabsFolder = Root + "Prefabs/Player";

        private const string PcRpAssetPath = "Assets/Settings/PC_RPAsset.asset";
        private const string PcRendererPath = "Assets/Settings/PC_Renderer.asset";
        private const string VolumeProfilePath = MaterialsFolder + "/OvercastVolumeProfile.asset";
        private const string SkyboxMatPath = MaterialsFolder + "/M_OvercastSkybox.mat";
        private const string WindGrassMatPath = MaterialsFolder + "/M_WindGrass.mat";
        private const string PathDirtMatPath = MaterialsFolder + "/M_PathDirt.mat";
        private const string SmokeTexturePath = TexturesVfxFolder + "/T_SmokePuff.png";
        private const string SmokeMatPath = MaterialsFolder + "/M_ChimneySmoke.mat";
        private const string CameraRigPrefabPath = PlayerPrefabsFolder + "/PlayerCameraRig.prefab";
        private const string SandboxScenePath = Root + "Scenes/Sandbox_Test.unity";
        private const string ShoreScenePath = Root + "Scenes/Zone_01_Shore.unity";

        private const string GrassPrefabAPath = PropsPrefabsFolder + "/PF_WindGrassTuft_A.prefab";
        private const string GrassPrefabBPath = PropsPrefabsFolder + "/PF_WindGrassTuft_B.prefab";
        private const string PathPebblesPrefabPath = PropsPrefabsFolder + "/PF_PathPebbles.prefab";
        private const string HorizonRidgePrefabPath = PropsPrefabsFolder + "/PF_FogHorizonRidge.prefab";
        private const string BeatenDirtPathPrefabPath = PropsPrefabsFolder + "/PF_BeatenDirtPath.prefab";
        private const string ChimneySmokePrefabPath = PropsPrefabsFolder + "/PF_ChimneySmoke.prefab";

        private const string VistaRootName = "Environment_Task09_FieldVista";
        private const string AtmosphereControllerName = "Task09_AtmosphereController";

        [MenuItem("Tools/Mist & Echo/TASK-09/Apply Pixel Retro Visual Pass")]
        public static void ApplyFromMenu()
        {
            RunApply(exitOnComplete: false);
        }

        [MenuItem("Tools/Mist & Echo/TASK-09/Capture Comparison Shots (Off vs 270p vs 360p)")]
        public static void CaptureComparisonShotsFromMenu()
        {
            RunCaptureComparisonShots(exitOnComplete: false);
        }

        [MenuItem("Tools/Mist & Echo/TASK-09/Validate Visual Pass")]
        public static void ValidateFromMenu()
        {
            string report = ValidateAll(out bool ok);
            if (ok)
                Debug.Log("[TASK-09] Visual Pass validation PASSED.\n" + report);
            else
                Debug.LogError("[TASK-09] Visual Pass validation FAILED.\n" + report);
        }

        public static void ApplyBatch()
        {
            RunApply(exitOnComplete: true);
        }

        public static void CaptureComparisonShotsBatch()
        {
            RunCaptureComparisonShots(exitOnComplete: true);
        }

        private static void RunApply(bool exitOnComplete)
        {
            try
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                ConfigureUrpPipelineAndRenderer();
                ConfigureMaterialsAndTextures();
                ConfigureVolumeProfile();
                BuildTask09Prefabs();
                TuneCameraRigPrefab();
                UpdateSandboxSceneNonDestructively();

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                string report = ValidateAll(out bool ok);
                if (!ok)
                    throw new InvalidOperationException("TASK-09 validation failed:\n" + report);

                Debug.Log("[TASK-09] Pixel Retro Visual Pass applied and validated successfully.\n" + report);
                if (exitOnComplete)
                    EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[TASK-09] Apply failed:\n{ex}");
                if (exitOnComplete)
                    EditorApplication.Exit(1);
            }
        }

        private static void ConfigureUrpPipelineAndRenderer()
        {
            var rpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PcRpAssetPath);
            if (rpAsset == null)
                throw new InvalidOperationException($"Missing URP asset at '{PcRpAssetPath}'.");

            rpAsset.supportsHDR = true;
            rpAsset.colorGradingMode = ColorGradingMode.HighDynamicRange;
            rpAsset.msaaSampleCount = 1; // Disabled per TASK-09 (MSAA blurs pixel grid)
            rpAsset.shadowDistance = 55f;
            rpAsset.shadowCascadeCount = 2;

            var rpSo = new SerializedObject(rpAsset);
            var shadowResProp = rpSo.FindProperty("m_MainLightShadowmapResolution");
            if (shadowResProp != null)
                shadowResProp.intValue = 2048;
            var cascade2Prop = rpSo.FindProperty("m_Cascade2Split");
            if (cascade2Prop != null)
                cascade2Prop.floatValue = 0.32f;
            rpSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(rpAsset);

            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(PcRendererPath);
            if (rendererData == null)
                throw new InvalidOperationException($"Missing URP renderer data at '{PcRendererPath}'.");

            Shader blitShader = Shader.Find(PixelationRendererFeature.DefaultShaderName);
            if (blitShader == null)
                throw new InvalidOperationException($"Missing shader '{PixelationRendererFeature.DefaultShaderName}'.");

            PixelationRendererFeature feature = rendererData.rendererFeatures
                .OfType<PixelationRendererFeature>()
                .FirstOrDefault();

            if (feature == null)
            {
                feature = ScriptableObject.CreateInstance<PixelationRendererFeature>();
                feature.name = nameof(PixelationRendererFeature);
                feature.hideFlags |= HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(feature, rendererData);
                AssetDatabase.SaveAssets();

                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out _, out long localId);

                var rendererSo = new SerializedObject(rendererData);
                var featuresProp = rendererSo.FindProperty("m_RendererFeatures");
                var mapProp = rendererSo.FindProperty("m_RendererFeatureMap");

                int idx = featuresProp.arraySize;
                featuresProp.InsertArrayElementAtIndex(idx);
                featuresProp.GetArrayElementAtIndex(idx).objectReferenceValue = feature;

                int mapIdx = mapProp.arraySize;
                mapProp.InsertArrayElementAtIndex(mapIdx);
                mapProp.GetArrayElementAtIndex(mapIdx).longValue = localId;

                rendererSo.ApplyModifiedPropertiesWithoutUndo();
            }

            feature.SetActive(true);
            var featureSo = new SerializedObject(feature);
            var settingsProp = featureSo.FindProperty("settings");
            settingsProp.FindPropertyRelative("blitShader").objectReferenceValue = blitShader;
            settingsProp.FindPropertyRelative("renderPassEvent").intValue = (int)RenderPassEvent.AfterRenderingPostProcessing;
            settingsProp.FindPropertyRelative("respectRuntimeSettings").boolValue = true;
            settingsProp.FindPropertyRelative("fallbackPreset").intValue = (int)PixelationPreset.Retro270p;
            settingsProp.FindPropertyRelative("fallbackDitheringEnabled").boolValue = true;
            settingsProp.FindPropertyRelative("fallbackDitherIntensity").floatValue = PixelationRuntimeSettings.DefaultDitherIntensity;
            settingsProp.FindPropertyRelative("fallbackColorSteps").intValue = PixelationRuntimeSettings.DefaultColorSteps;
            settingsProp.FindPropertyRelative("applyInSceneView").boolValue = false;
            featureSo.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(feature);
            rendererData.SetDirty();
            EditorUtility.SetDirty(rendererData);
            AssetDatabase.SaveAssets();
        }

        private static void ConfigureMaterialsAndTextures()
        {
            EnsureFolder(MaterialsFolder);
            EnsureFolder(TexturesVfxFolder);

            // 1. Overcast Cloudy Skybox Material
            Shader skyShader = Shader.Find("MistAndEcho/OvercastGradientSkybox");
            if (skyShader == null)
                throw new InvalidOperationException("Shader 'MistAndEcho/OvercastGradientSkybox' not found.");

            Material skyMat = LoadOrCreateMaterial(SkyboxMatPath, skyShader);
            skyMat.SetColor("_TopColor", Palette.OvercastSky);
            skyMat.SetColor("_HorizonColor", Palette.FogMist);
            skyMat.SetColor("_BottomColor", Color.Lerp(Palette.FogMist, Palette.GroundMuted, 0.35f));
            skyMat.SetFloat("_SkyExponent", 1.15f);
            skyMat.SetFloat("_HorizonHeight", 0.0f);
            skyMat.SetColor("_CloudDarkColor", Color.Lerp(Palette.OvercastSky, Palette.ShadowCool, 0.22f));
            skyMat.SetColor("_CloudLightColor", Color.Lerp(Palette.FogMist, Palette.HeroSecondary, 0.32f));
            skyMat.SetFloat("_CloudScale", 1.95f);
            skyMat.SetFloat("_CloudAltitude", 0.26f);
            skyMat.SetFloat("_CloudSpeed", 0.008f);
            skyMat.SetVector("_CloudWindDir", new Vector4(0.85f, 0.35f, 0f, 0f));
            skyMat.SetFloat("_CloudCoverage", 0.68f);
            skyMat.SetFloat("_CloudContrast", 0.85f);
            skyMat.SetFloat("_CloudHorizonFadeStart", 0.02f);
            skyMat.SetFloat("_CloudHorizonFadeEnd", 0.22f);
            EditorUtility.SetDirty(skyMat);

            // 2. Wind Grass Material
            Shader grassShader = Shader.Find("MistAndEcho/WindGrass");
            if (grassShader == null)
                throw new InvalidOperationException("Shader 'MistAndEcho/WindGrass' not found.");

            Material grassMat = LoadOrCreateMaterial(WindGrassMatPath, grassShader);
            grassMat.SetColor("_BaseColor", Palette.FoliageDry);
            grassMat.SetColor("_RootColor", Color.Lerp(Palette.ShadowCool, Palette.FoliageDry, 0.42f));
            grassMat.SetVector("_WindDirection", new Vector4(0.85f, 0f, 0.52f, 0f));
            grassMat.SetFloat("_WindSpeed", 1.65f);
            grassMat.SetFloat("_WindStrength", 0.095f);
            grassMat.SetFloat("_WindGustStrength", 0.05f);
            grassMat.SetFloat("_WindFrequency", 0.45f);
            grassMat.enableInstancing = true;
            EditorUtility.SetDirty(grassMat);

            // 3. Beaten Dirt Path Material (feathered organic edges blending into GroundMuted, shadow-receiving)
            Shader pathShader = Shader.Find("MistAndEcho/FeatheredDirtPath");
            if (pathShader == null)
                throw new InvalidOperationException("Shader 'MistAndEcho/FeatheredDirtPath' not found.");

            Material pathMat = LoadOrCreateMaterial(PathDirtMatPath, pathShader);
            pathMat.SetColor("_BaseColor", Color.Lerp(Palette.GroundMuted, Palette.FogMist, 0.38f));
            pathMat.SetColor("_EdgeColor", Color.Lerp(Palette.GroundMuted, Palette.FogMist, 0.10f));
            pathMat.SetFloat("_EdgeSoftness", 0.32f);
            pathMat.SetFloat("_NoiseScale", 1.35f);
            pathMat.SetFloat("_NoiseStrength", 0.18f);
            pathMat.SetFloat("_GrainStrength", 0.15f);
            pathMat.SetFloat("_MaxAlpha", 0.92f);
            EditorUtility.SetDirty(pathMat);

            // 4. Compact 128x128 Point-filtered Smoke Puff Texture & Material
            Texture2D smokeTex = EnsureSmokePuffTexture();
            Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (particleShader == null)
                throw new InvalidOperationException("Shader 'Universal Render Pipeline/Particles/Unlit' not found.");

            Material smokeMat = LoadOrCreateMaterial(SmokeMatPath, particleShader);
            smokeMat.SetTexture("_BaseMap", smokeTex);
            smokeMat.SetColor("_BaseColor", new Color(Palette.HeroSecondary.r, Palette.HeroSecondary.g, Palette.HeroSecondary.b, 0.85f));
            smokeMat.SetFloat("_Surface", 1f); // Transparent
            smokeMat.SetFloat("_Blend", 0f);   // Alpha
            smokeMat.SetFloat("_ColorMode", 0f); // Multiply
            smokeMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            smokeMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            smokeMat.SetFloat("_ZWrite", 0f);
            smokeMat.SetFloat("_Cull", (float)CullMode.Off);
            smokeMat.SetOverrideTag("RenderType", "Transparent");
            smokeMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            smokeMat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(smokeMat);
        }

        private static Texture2D EnsureSmokePuffTexture()
        {
            string fullPath = Path.GetFullPath(SmokeTexturePath);
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float ny = (y + 0.5f) / size * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float wobble = 0.07f * Mathf.Sin(nx * 4.5f + ny * 2.8f) + 0.05f * Mathf.Cos(ny * 5.2f - nx * 3.6f);
                    float radial = Mathf.Clamp01(1f - (r + wobble));
                    float alpha = Mathf.Pow(radial, 1.35f);
                    byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                    byte shade = (byte)Mathf.RoundToInt(Mathf.Lerp(218f, 255f, radial));
                    pixels[y * size + x] = new Color32(shade, shade, shade, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(SmokeTexturePath, ImportAssetOptions.ForceSynchronousImport);

            if (AssetImporter.GetAtPath(SmokeTexturePath) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Default;
                importer.alphaIsTransparency = true;
                importer.maxTextureSize = 128;
                importer.filterMode = FilterMode.Point;
                importer.anisoLevel = 0;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(SmokeTexturePath);
        }

        private static void ConfigureVolumeProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }

            profile.components.RemoveAll(c => c == null);

            var tonemapping = GetOrAddVolumeComponent<Tonemapping>(profile);
            tonemapping.active = true;
            tonemapping.mode.overrideState = true;
            tonemapping.mode.value = TonemappingMode.ACES;
            EditorUtility.SetDirty(tonemapping);

            var colorAdj = GetOrAddVolumeComponent<ColorAdjustments>(profile);
            colorAdj.active = true;
            colorAdj.postExposure.overrideState = true;
            colorAdj.postExposure.value = 0.0f;
            colorAdj.contrast.overrideState = true;
            colorAdj.contrast.value = 11f;
            colorAdj.saturation.overrideState = true;
            colorAdj.saturation.value = -38f;
            EditorUtility.SetDirty(colorAdj);

            var bloom = GetOrAddVolumeComponent<Bloom>(profile);
            bloom.active = true;
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 1.05f; // Strictly > 1.0 so only AccentWarm lanterns & AccentMemory flashes bloom
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.30f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.65f;
            bloom.highQualityFiltering.overrideState = true;
            bloom.highQualityFiltering.value = true;
            bloom.tint.overrideState = true;
            bloom.tint.value = Color.white;
            EditorUtility.SetDirty(bloom);

            var vignette = GetOrAddVolumeComponent<Vignette>(profile);
            vignette.active = true;
            vignette.color.overrideState = true;
            vignette.color.value = Palette.ShadowCool;
            vignette.intensity.overrideState = true;
            vignette.intensity.value = 0.26f;
            vignette.smoothness.overrideState = true;
            vignette.smoothness.value = 0.45f;
            EditorUtility.SetDirty(vignette);

            EditorUtility.SetDirty(profile);
        }

        private static T GetOrAddVolumeComponent<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (!profile.TryGet<T>(out var comp) || comp == null)
                comp = profile.Add<T>(false);

            comp.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            if (!EditorUtility.IsPersistent(comp) && EditorUtility.IsPersistent(profile))
                AssetDatabase.AddObjectToAsset(comp, profile);
            return comp;
        }

        private static void BuildTask09Prefabs()
        {
            EnsureFolder(PropsPrefabsFolder);

            Material windGrassMat = AssetDatabase.LoadAssetAtPath<Material>(WindGrassMatPath);
            Material groundMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialsFolder + "/M_GroundMuted.mat");
            Material pathMat = AssetDatabase.LoadAssetAtPath<Material>(PathDirtMatPath);
            Material smokeMat = AssetDatabase.LoadAssetAtPath<Material>(SmokeMatPath);

            SaveModelPrefab(EnvModelsFolder + "/SM_WindGrassTuft_A.fbx", GrassPrefabAPath, windGrassMat);
            SaveModelPrefab(EnvModelsFolder + "/SM_WindGrassTuft_B.fbx", GrassPrefabBPath, windGrassMat);
            SaveModelPrefab(EnvModelsFolder + "/SM_PathPebbles_A.fbx", PathPebblesPrefabPath, groundMat);
            SaveModelPrefab(EnvModelsFolder + "/SM_FogHorizonRidge.fbx", HorizonRidgePrefabPath, groundMat,
                castShadows: ShadowCastingMode.Off, receiveShadows: false);
            SaveModelPrefab(EnvModelsFolder + "/SM_BeatenDirtPath.fbx", BeatenDirtPathPrefabPath, pathMat,
                castShadows: ShadowCastingMode.Off, receiveShadows: true);
            BuildChimneySmokePrefab(ChimneySmokePrefabPath, smokeMat);
        }

        private static void SaveModelPrefab(
            string fbxPath,
            string prefabPath,
            Material overrideMaterial,
            ShadowCastingMode castShadows = ShadowCastingMode.On,
            bool receiveShadows = true)
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (model == null)
                throw new InvalidOperationException($"Missing Blender FBX asset at '{fbxPath}'. Run tools/blender/build_task09_field_assets.py first.");

            GameObject root = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
            try
            {
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
                instance.transform.SetParent(root.transform, false);
                foreach (Collider col in instance.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(col);

                foreach (Renderer r in instance.GetComponentsInChildren<Renderer>(true))
                {
                    if (overrideMaterial != null)
                        r.sharedMaterials = Enumerable.Repeat(overrideMaterial, Mathf.Max(1, r.sharedMaterials.Length)).ToArray();
                    r.shadowCastingMode = castShadows;
                    r.receiveShadows = receiveShadows;
                }

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void BuildChimneySmokePrefab(string prefabPath, Material smokeMaterial)
        {
            GameObject root = new GameObject("PF_ChimneySmoke");
            try
            {
                var ps = root.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.duration = 9f;
                main.loop = true;
                main.prewarm = true;
                main.startLifetime = new ParticleSystem.MinMaxCurve(7.5f, 10.5f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.72f, 1.05f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.42f, 0.68f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startColor = new Color(Palette.HeroSecondary.r, Palette.HeroSecondary.g, Palette.HeroSecondary.b, 0.85f);
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = 256;
                main.gravityModifier = -0.015f;

                var emission = ps.emission;
                emission.enabled = true;
                emission.rateOverTime = 24f;

                var shape = ps.shape;
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 3.0f;
                shape.radius = 0.14f;
                shape.rotation = new Vector3(-90f, 0f, 0f); // Emit straight up (+Y)

                var vel = ps.velocityOverLifetime;
                vel.enabled = true;
                vel.space = ParticleSystemSimulationSpace.World;
                vel.x = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
                vel.y = new ParticleSystem.MinMaxCurve(0.16f, 0.28f);
                vel.z = new ParticleSystem.MinMaxCurve(0.02f, 0.08f);

                var sizeOverLife = ps.sizeOverLifetime;
                sizeOverLife.enabled = true;
                sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                    new Keyframe(0f, 0.55f),
                    new Keyframe(0.45f, 1.35f),
                    new Keyframe(1f, 2.35f)));

                var colOverLife = ps.colorOverLifetime;
                colOverLife.enabled = true;
                var grad = new Gradient();
                grad.SetKeys(
                    new[]
                    {
                        new GradientColorKey(Palette.HeroSecondary, 0f),
                        new GradientColorKey(Palette.HeroSecondary, 0.55f),
                        new GradientColorKey(Palette.FogMist, 1f),
                    },
                    new[]
                    {
                        new GradientAlphaKey(0.42f, 0.0f),
                        new GradientAlphaKey(0.66f, 0.06f),
                        new GradientAlphaKey(0.44f, 0.55f),
                        new GradientAlphaKey(0.0f, 1.0f),
                    });
                colOverLife.color = new ParticleSystem.MinMaxGradient(grad);

                var noise = ps.noise;
                noise.enabled = true;
                noise.strength = 0.18f;
                noise.frequency = 0.30f;
                noise.scrollSpeed = 0.16f;

                var psRenderer = root.GetComponent<ParticleSystemRenderer>();
                psRenderer.renderMode = ParticleSystemRenderMode.Billboard;
                psRenderer.sharedMaterial = smokeMaterial;
                psRenderer.shadowCastingMode = ShadowCastingMode.Off;
                psRenderer.receiveShadows = false;

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void TuneCameraRigPrefab()
        {
            using (var scope = new PrefabUtility.EditPrefabContentsScope(CameraRigPrefabPath))
            {
                GameObject rig = scope.prefabContentsRoot;

                if (rig.TryGetComponent<CinemachineCamera>(out var cmCam))
                {
                    LensSettings lens = cmCam.Lens;
                    lens.FieldOfView = 56f;
                    cmCam.Lens = lens;
                }

                if (rig.TryGetComponent<CinemachineOrbitalFollow>(out var orbital))
                {
                    var vAxis = orbital.VerticalAxis;
                    vAxis.Value = 10f;
                    vAxis.Center = 10f;
                    orbital.VerticalAxis = vAxis;
                }

                if (rig.TryGetComponent<CinemachineRotationComposer>(out var composer))
                {
                    composer.TargetOffset = new Vector3(0f, 0.12f, 0f);
                    var comp = composer.Composition;
                    comp.ScreenPosition = new Vector2(-0.04f, 0.14f); // Hero lower-center -> ~55% overcast sky & wires above
                    composer.Composition = comp;
                }

                if (rig.TryGetComponent<ThirdPersonCameraController>(out var camCtrl))
                {
                    var so = new SerializedObject(camCtrl);
                    so.FindProperty("baseFov").floatValue = 56f;
                    so.FindProperty("sprintFov").floatValue = 61f;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        private static void UpdateSandboxSceneNonDestructively()
        {
            Scene scene = EditorSceneManager.OpenScene(SandboxScenePath, OpenSceneMode.Single);

            Material skyMat = AssetDatabase.LoadAssetAtPath<Material>(SkyboxMatPath);
            Material groundMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialsFolder + "/M_GroundMuted.mat");
            Material pathMat = AssetDatabase.LoadAssetAtPath<Material>(PathDirtMatPath);
            Material timberMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialsFolder + "/M_TimberDark.mat");
            VolumeProfile volumeProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);

            // 1. RenderSettings (FogMist, Overcast Skybox, Trilight Ambient lifted to match luminous misty field)
            RenderSettings.skybox = skyMat;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Palette.FogMist;
            RenderSettings.fogDensity = 0.032f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(Palette.OvercastSky, Palette.HeroSecondary, 0.35f);
            RenderSettings.ambientEquatorColor = Color.Lerp(Palette.FogMist, Palette.HeroSecondary, 0.28f);
            RenderSettings.ambientGroundColor = Color.Lerp(Palette.ShadowCool, Palette.GroundMuted, 0.58f);
            RenderSettings.reflectionIntensity = 0.45f;

            // 2. Directional Light: low side-back angle (26 deg pitch, 134 deg yaw) so scarecrow's long cross shadow
            // stretches diagonally forward across the foreground field just like the video reference.
            Light sun = RenderSettings.sun;
            if (sun == null)
                sun = Object.FindObjectsByType<Light>().FirstOrDefault(l => l.type == LightType.Directional);
            if (sun == null)
                throw new InvalidOperationException("Sandbox_Test is missing Directional Light.");

            sun.transform.rotation = Quaternion.Euler(26f, 134f, 0f);
            sun.color = Color.Lerp(Color.white, Palette.FogMist, 0.45f);
            sun.intensity = 1.15f;
            sun.shadows = LightShadows.Hard;
            sun.shadowStrength = 0.72f;
            RenderSettings.sun = sun;
            EditorUtility.SetDirty(sun);

            // 3. Main Camera: disable Post-Processing AA so pixel grid stays razor sharp
            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.Skybox;
                cam.backgroundColor = Palette.FogMist;
                cam.fieldOfView = 56f;
                if (cam.TryGetComponent<UniversalAdditionalCameraData>(out var camData))
                {
                    camData.renderPostProcessing = true;
                    camData.volumeLayerMask = ~0;
                    camData.antialiasing = AntialiasingMode.None;
                    EditorUtility.SetDirty(camData);
                }
                EditorUtility.SetDirty(cam);
            }

            // 4. Global Volume -> OvercastVolumeProfile
            var vol = Object.FindObjectsByType<Volume>(FindObjectsInactive.Include).FirstOrDefault();
            if (vol == null)
            {
                var volGo = new GameObject("Global Volume");
                volGo.layer = 0;
                vol = volGo.AddComponent<Volume>();
            }
            vol.enabled = true;
            vol.isGlobal = true;
            vol.sharedProfile = volumeProfile;
            EditorUtility.SetDirty(vol);

            // 5. Atmosphere & Ending Controller + F9/F10 Debug Toggle
            GameObject atmoGo = GameObject.Find(AtmosphereControllerName);
            if (atmoGo == null)
                atmoGo = new GameObject(AtmosphereControllerName);
            if (!atmoGo.TryGetComponent<EndingAtmosphereController>(out var endingCtrl))
                endingCtrl = atmoGo.AddComponent<EndingAtmosphereController>();
            var endingSo = new SerializedObject(endingCtrl);
            endingSo.FindProperty("directionalLight").objectReferenceValue = sun;
            endingSo.ApplyModifiedPropertiesWithoutUndo();

            if (!atmoGo.TryGetComponent<RetroVisualDebugToggle>(out _))
                atmoGo.AddComponent<RetroVisualDebugToggle>();

            // 6. Rebuild Ashwick Reference Field Vista cleanly (outside existing test stands!)
            GameObject existingVista = GameObject.Find(VistaRootName);
            if (existingVista != null)
                Object.DestroyImmediate(existingVista);

            BuildFieldVista(groundMat, pathMat, timberMat);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, SandboxScenePath))
                throw new IOException($"Failed to save '{SandboxScenePath}'.");
        }

        private static void BuildFieldVista(Material groundMat, Material pathMat, Material timberMat)
        {
            var vistaRoot = new GameObject(VistaRootName);

            // Seamless ground extensions beyond the 80x80 sandbox ground (no overlap with existing test zone!)
            CreateSolidBox("Field_GroundNorth", vistaRoot.transform,
                new Vector3(-20f, -0.5f, 82f), Vector3.zero, new Vector3(160f, 1f, 84f), groundMat);
            CreateSolidBox("Field_GroundWest", vistaRoot.transform,
                new Vector3(-70f, -0.5f, 0f), Vector3.zero, new Vector3(60f, 1f, 80f), groundMat);

            // Gently curving dirt road angled slightly northwest so zero greybox stands appear in vista.
            // Uses a single continuous Blender-authored ribbon mesh with feathered organic edges (zero hard quad seams).
            float PathX(float z) => -21f - (z + 4f) * 0.075f + Mathf.Sin(z * 0.055f) * 0.85f;

            GameObject dirtPathPrefab = LoadPrefab(BeatenDirtPathPrefabPath);
            var pathObj = InstantiateChild(dirtPathPrefab, vistaRoot.transform, "BeatenDirtPath",
                new Vector3(-21f, 0.012f, -4f), Quaternion.identity, Vector3.one);
            StripColliders(pathObj);

            // Blender flat stepping pebbles scattered along the dirt track
            GameObject pebblesPrefab = LoadPrefab(PathPebblesPrefabPath);
            var pebblesRoot = new GameObject("PathPebbles");
            pebblesRoot.transform.SetParent(vistaRoot.transform, false);
            var rng = new System.Random(909);
            for (int i = 0; i < 16; i++)
            {
                float z = 1f + i * 3.6f;
                float x = PathX(z) + (float)(rng.NextDouble() * 1.1 - 0.55);
                var p = InstantiateChild(pebblesPrefab, pebblesRoot.transform, $"Pebbles_{i:00}",
                    new Vector3(x, 0.004f, z), Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f),
                    Vector3.one * (0.85f + (float)rng.NextDouble() * 0.45f));
                StripColliders(p);
            }

            // Utility Poles (5 poles at 13m spacing along the right side of the road) + Twin PowerLineSpan wires
            GameObject polePrefab = LoadPrefab(PropsPrefabsFolder + "/PF_UtilityPole.prefab");
            var polesRoot = new GameObject("UtilityPoles_And_Wires");
            polesRoot.transform.SetParent(vistaRoot.transform, false);

            float[] poleZs = { 6f, 19f, 32f, 45f, 58f };
            Transform[] poleTransforms = new Transform[poleZs.Length];
            for (int i = 0; i < poleZs.Length; i++)
            {
                float z = poleZs[i];
                float x = PathX(z) + 2.35f;
                float nextZ = i < poleZs.Length - 1 ? poleZs[i + 1] : z + 13f;
                float yaw = Mathf.Atan2(PathX(nextZ) - PathX(z), nextZ - z) * Mathf.Rad2Deg;
                var pole = InstantiateChild(polePrefab, polesRoot.transform, $"UtilityPole_{i + 1:00}",
                    new Vector3(x, 0f, z), Quaternion.Euler(0f, yaw, 0f), Vector3.one);
                poleTransforms[i] = pole.transform;
            }

            // Inspect first pole's actual M_HeroSecondary ceramic insulators so wires anchor dead-center on insulators
            FindPoleInsulatorAnchorsLocal(poleTransforms[0], out Vector3 leftInsulatorLocal, out Vector3 rightInsulatorLocal);

            var powerSpan = polesRoot.AddComponent<PowerLineSpan>();
            powerSpan.Configure(
                poleTransforms,
                timberMat,
                leftInsulatorLocal,
                rightInsulatorLocal,
                width: 0.040f,
                sag: 0.72f,
                segments: 14);

            // Scarecrow + Perched Crow on CrowPerch (left foreground of the field, ~13m from vantage)
            GameObject scarecrowPrefab = LoadPrefab(PropsPrefabsFolder + "/PF_Scarecrow.prefab");
            GameObject crowPrefab = LoadPrefab(PropsPrefabsFolder + "/PF_Crow.prefab");
            var scarecrow = InstantiateChild(scarecrowPrefab, vistaRoot.transform, "Field_Scarecrow",
                new Vector3(PathX(15.5f) - 2.9f, 0f, 15.5f), Quaternion.Euler(0f, 162f, 0f), Vector3.one);

            Transform perch = scarecrow.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(t => t.name == "CrowPerch");
            if (perch != null)
            {
                InstantiateChild(crowPrefab, perch, "Field_Crow",
                    Vector3.zero, Quaternion.Euler(0f, -25f, 0f), Vector3.one);
            }
            else
            {
                InstantiateChild(crowPrefab, scarecrow.transform, "Field_Crow",
                    new Vector3(0.75f, 1.78f, 0f), Quaternion.Euler(0f, -25f, 0f), Vector3.one);
            }

            // Split-rail wooden fence flanking behind the scarecrow with road opening
            GameObject fencePrefab = LoadPrefab(PropsPrefabsFolder + "/PF_FenceSection.prefab");
            var fenceRoot = new GameObject("Field_Fence");
            fenceRoot.transform.SetParent(vistaRoot.transform, false);
            float fenceRoadX = PathX(19.5f);
            InstantiateChild(fencePrefab, fenceRoot.transform, "Fence_L1", new Vector3(fenceRoadX - 8.2f, 0f, 19.2f), Quaternion.Euler(0f, 5f, 0f), Vector3.one);
            InstantiateChild(fencePrefab, fenceRoot.transform, "Fence_L2", new Vector3(fenceRoadX - 5.1f, 0f, 19.5f), Quaternion.Euler(0f, -3f, 0f), Vector3.one);
            InstantiateChild(fencePrefab, fenceRoot.transform, "Fence_L3", new Vector3(fenceRoadX - 2.0f, 0f, 19.3f), Quaternion.Euler(0f, 4f, 0f), Vector3.one);
            InstantiateChild(fencePrefab, fenceRoot.transform, "Fence_R1", new Vector3(fenceRoadX + 4.4f, 0f, 19.6f), Quaternion.Euler(0f, -6f, 0f), Vector3.one);
            InstantiateChild(fencePrefab, fenceRoot.transform, "Fence_R2", new Vector3(fenceRoadX + 7.5f, 0f, 19.2f), Quaternion.Euler(0f, 3f, 0f), Vector3.one);

            // Burned House Ruin at ~35m + Chimney Smoke + Warm Kerosene Lantern beacon
            GameObject ruinPrefab = LoadPrefab(PropsPrefabsFolder + "/PF_BurnedHouseRuin.prefab");
            GameObject smokePrefab = LoadPrefab(ChimneySmokePrefabPath);
            GameObject lanternPrefab = LoadPrefab(PropsPrefabsFolder + "/PF_KeroseneLantern.prefab");
            GameObject lanternPostPrefab = LoadPrefab(PropsPrefabsFolder + "/PF_LanternPost.prefab");

            var ruin = InstantiateChild(ruinPrefab, vistaRoot.transform, "Field_BurnedHouseRuin",
                new Vector3(PathX(35.5f) - 1.4f, 0f, 35.5f), Quaternion.Euler(0f, 196f, 0f), Vector3.one * 1.15f);

            // Compute exact chimney top centroid directly from SM_BurnedHouseRuin's highest vertex band
            Vector3 chimneyLocalTop = FindTopVertexBandCenterLocal(ruin.transform, 0.35f) + new Vector3(0f, 0.06f, 0f);
            InstantiateChild(smokePrefab, ruin.transform, "ChimneySmoke",
                chimneyLocalTop, Quaternion.identity, Vector3.one);

            // Place warm kerosene lantern on a lantern post by the road/house threshold so AccentWarm blooms cleanly
            Vector3 lanternPostPos = new Vector3(PathX(31.2f) - 0.55f, 0f, 31.2f);
            var lanternPost = InstantiateChild(lanternPostPrefab, vistaRoot.transform, "Field_RuinLanternPost",
                lanternPostPos, Quaternion.Euler(0f, 18f, 0f), Vector3.one);
            Bounds postBounds = ComputeWorldBounds(lanternPost.transform);
            float lanternY = postBounds.size.y > 0.4f ? postBounds.max.y - 0.12f : 1.65f;
            InstantiateChild(lanternPrefab, vistaRoot.transform, "Field_RuinLantern",
                new Vector3(lanternPostPos.x, lanternY, lanternPostPos.z), Quaternion.Euler(0f, 25f, 0f), Vector3.one * 1.25f);

            // Scattered Blender-authored Wind Grass tufts across the field (NO colliders, outside test area)
            GameObject grassA = LoadPrefab(GrassPrefabAPath);
            GameObject grassB = LoadPrefab(GrassPrefabBPath);
            var grassRoot = new GameObject("Field_WindGrass");
            grassRoot.transform.SetParent(vistaRoot.transform, false);

            for (int i = 0; i < 245; i++)
            {
                float z = -2f + (float)rng.NextDouble() * 54f;
                float roadX = PathX(z);
                float side = rng.NextDouble() < 0.5 ? -1f : 1f;
                float distFromRoad = 1.05f + (float)rng.NextDouble() * 14.5f;
                float x = roadX + side * distFromRoad;

                // Keep well clear of existing Sandbox test area (x > -9.5, z < 17.5)
                if (x > -9.5f && z < 17.5f)
                    continue;

                GameObject prefab = rng.NextDouble() < 0.58 ? grassA : grassB;
                float scale = 0.90f + (float)rng.NextDouble() * 0.72f;
                float yaw = (float)(rng.NextDouble() * 360.0);
                var tuft = InstantiateChild(prefab, grassRoot.transform, $"WindGrass_{i:000}",
                    new Vector3(x, 0f, z), Quaternion.Euler(0f, yaw, 0f), Vector3.one * scale);
                StripColliders(tuft);
            }

            // Distant Blender Fog Horizon Hills at 60-76m dissolving seamlessly into FogMist (#7E878E)
            GameObject ridgePrefab = LoadPrefab(HorizonRidgePrefabPath);
            var hillsRoot = new GameObject("Field_FogHorizonHills");
            hillsRoot.transform.SetParent(vistaRoot.transform, false);

            (Vector3 pos, float yaw, Vector3 scale)[] hillSpecs =
            {
                (new Vector3(-24f, -0.4f, 70f), 4f, new Vector3(1.25f, 0.95f, 1.0f)),
                (new Vector3(-68f, -0.4f, 52f), 34f, new Vector3(1.15f, 0.85f, 1.0f)),
                (new Vector3(22f, -0.4f, 68f), -22f, new Vector3(1.20f, 0.90f, 1.0f)),
                (new Vector3(-76f, -0.4f, 10f), 82f, new Vector3(1.10f, 0.80f, 1.0f)),
            };

            for (int i = 0; i < hillSpecs.Length; i++)
            {
                var h = InstantiateChild(ridgePrefab, hillsRoot.transform, $"FogHorizonHill_{i + 1:00}",
                    hillSpecs[i].pos, Quaternion.Euler(0f, hillSpecs[i].yaw, 0f), hillSpecs[i].scale);
                StripColliders(h);
            }
        }

        private static void RunCaptureComparisonShots(bool exitOnComplete)
        {
            PixelationPreset savedPreset = PixelationRuntimeSettings.Preset;
            bool savedDither = PixelationRuntimeSettings.DitheringEnabled;
            float savedIntensity = PixelationRuntimeSettings.DitherIntensity;
            int savedSteps = PixelationRuntimeSettings.ColorSteps;

            try
            {
                string logsDir = Path.GetFullPath("Logs");
                Directory.CreateDirectory(logsDir);

                // 1. Sandbox_Test Ashwick Field Vista shots (Off, 270p, 360p)
                EditorSceneManager.OpenScene(SandboxScenePath, OpenSceneMode.Single);
                Camera cam = Camera.main;
                if (cam == null)
                    throw new InvalidOperationException("No Main Camera in Sandbox_Test.");

                // Pre-simulate chimney smoke so wisp is visible in EditMode capture
                foreach (var ps in Object.FindObjectsByType<ParticleSystem>())
                {
                    ps.Simulate(5.5f, true, true, true);
                }

                // Pose Rye visibly on the Ashwick road for the hero/poles comparison shot
                var player = GameObject.FindGameObjectWithTag("Player");
                Vector3 oldPlayerPos = player != null ? player.transform.position : Vector3.zero;
                Quaternion oldPlayerRot = player != null ? player.transform.rotation : Quaternion.identity;
                if (player != null)
                {
                    var anim = player.GetComponentInChildren<Animator>();
                    if (anim != null && anim.runtimeAnimatorController != null)
                    {
                        var idle = anim.runtimeAnimatorController.animationClips.FirstOrDefault(c => c.name.EndsWith("Idle"));
                        if (idle != null)
                            idle.SampleAnimation(anim.gameObject, 0.25f);
                    }
                }

                Vector3 oldCamPos = cam.transform.position;
                Quaternion oldCamRot = cam.transform.rotation;
                float oldFov = cam.fieldOfView;

                PixelationPreset[] presets = { PixelationPreset.Off, PixelationPreset.Retro270p, PixelationPreset.Retro360p };
                foreach (var preset in presets)
                {
                    PixelationRuntimeSettings.SetPreset(preset, saveToPrefs: false);
                    PixelationRuntimeSettings.SetDithering(true, PixelationRuntimeSettings.DefaultDitherIntensity, PixelationRuntimeSettings.DefaultColorSteps, saveToPrefs: false);
                    string tag = preset == PixelationPreset.Off ? "Off" : $"{(int)preset}p";

                    // Shot A: Scarecrow + Crow + Fence + Burned House + Smoke + Poles/Wires + Grass + Clouds
                    CaptureCameraPng(cam, Path.Combine(logsDir, $"Task09_Field_{tag}.png"),
                        new Vector3(-21.8f, 1.72f, 7.0f), new Vector3(-23.2f, 2.55f, 26.0f), 56f);

                    // Shot B: Rye standing on the beaten dirt road with twin power lines & poles leading into fog
                    if (player != null)
                    {
                        player.transform.SetPositionAndRotation(new Vector3(-21.4f, 0f, 4.2f), Quaternion.Euler(0f, -6f, 0f));
                    }
                    CaptureCameraPng(cam, Path.Combine(logsDir, $"Task09_RoadPoles_{tag}.png"),
                        new Vector3(-21.2f, 1.82f, 0.2f), new Vector3(-22.8f, 2.35f, 16.0f), 56f);
                }

                // Restore Sandbox player/camera before switching scene
                if (player != null)
                    player.transform.SetPositionAndRotation(oldPlayerPos, oldPlayerRot);
                cam.transform.SetPositionAndRotation(oldCamPos, oldCamRot);
                cam.fieldOfView = oldFov;

                // 2. Zone_01_Shore verification shots (270p & 360p)
                EditorSceneManager.OpenScene(ShoreScenePath, OpenSceneMode.Single);
                Camera shoreCam = Camera.main;
                if (shoreCam != null)
                {
                    var shorePlayer = GameObject.Find("Player");
                    if (shorePlayer != null)
                    {
                        var anim = shorePlayer.GetComponentInChildren<Animator>();
                        var idle = anim?.runtimeAnimatorController?.animationClips.FirstOrDefault(c => c.name.EndsWith("Idle"));
                        if (idle != null)
                            idle.SampleAnimation(anim.gameObject, 0.2f);
                    }

                    foreach (var preset in new[] { PixelationPreset.Retro270p, PixelationPreset.Retro360p })
                    {
                        PixelationRuntimeSettings.SetPreset(preset, saveToPrefs: false);
                        PixelationRuntimeSettings.SetDithering(true, PixelationRuntimeSettings.DefaultDitherIntensity, PixelationRuntimeSettings.DefaultColorSteps, saveToPrefs: false);
                        string tag = $"{(int)preset}p";
                        CaptureCameraPng(shoreCam, Path.Combine(logsDir, $"Task09_Shore_{tag}.png"),
                            new Vector3(1.0f, 2.38f, 13.0f), new Vector3(2.0f, 3.3f, 21.0f), 55f);
                    }
                }

                Debug.Log($"[TASK-09] Comparison screenshots saved to '{logsDir}'.");
                if (exitOnComplete)
                    EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[TASK-09] CaptureComparisonShots failed:\n{ex}");
                if (exitOnComplete)
                    EditorApplication.Exit(1);
            }
            finally
            {
                PixelationRuntimeSettings.SetPreset(savedPreset, saveToPrefs: false);
                PixelationRuntimeSettings.SetDithering(savedDither, savedIntensity, savedSteps, saveToPrefs: false);
            }
        }

        private static void CaptureCameraPng(Camera cam, string filePath, Vector3 eye, Vector3 lookAt, float fov, int width = 1280, int height = 720)
        {
            cam.transform.position = eye;
            cam.transform.LookAt(lookAt);
            cam.fieldOfView = fov;

            var rt = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            var prevTarget = cam.targetTexture;
            var prevActive = RenderTexture.active;
            Texture2D tex = null;
            try
            {
                cam.targetTexture = rt;
                cam.Render();
                cam.Render();
                RenderTexture.active = rt;
                tex = new Texture2D(width, height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                File.WriteAllBytes(filePath, tex.EncodeToPNG());
            }
            finally
            {
                cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
                RenderTexture.ReleaseTemporary(rt);
                if (tex != null)
                    Object.DestroyImmediate(tex);
            }
        }

        public static string ValidateAll(out bool ok)
        {
            var sb = new StringBuilder();
            bool passed = true;

            void Fail(string msg)
            {
                passed = false;
                sb.AppendLine("FAIL: " + msg);
            }

            var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PcRpAssetPath);
            if (rp == null) Fail("Missing PC_RPAsset.");
            else
            {
                if (!rp.supportsHDR) Fail("PC_RPAsset supportsHDR must be true.");
                if (rp.msaaSampleCount != 1) Fail($"PC_RPAsset msaaSampleCount={rp.msaaSampleCount}, expected 1 (Disabled).");
            }

            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(PcRendererPath);
            var feature = rendererData != null
                ? rendererData.rendererFeatures.OfType<PixelationRendererFeature>().FirstOrDefault()
                : null;
            if (feature == null || !feature.isActive)
                Fail("PixelationRendererFeature missing or inactive on PC_Renderer.");
            else if (feature.FeatureSettings.blitShader == null)
                Fail("PixelationRendererFeature blitShader is null.");

            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null) Fail("Missing OvercastVolumeProfile.");
            else
            {
                if (!profile.TryGet<Tonemapping>(out var tm) || !tm.mode.overrideState || tm.mode.value != TonemappingMode.ACES)
                    Fail("Tonemapping ACES missing on OvercastVolumeProfile.");
                if (!profile.TryGet<ColorAdjustments>(out var ca) || !ca.saturation.overrideState || ca.saturation.value > -35f || ca.saturation.value < -50f)
                    Fail("ColorAdjustments saturation outside TASK-09 range [-50, -35].");
                if (!profile.TryGet<Bloom>(out var bl) || !bl.threshold.overrideState || bl.threshold.value <= 1.0f)
                    Fail("Bloom threshold must be > 1.0.");
                if (!profile.TryGet<Vignette>(out var vig) || !vig.intensity.overrideState || vig.intensity.value < 0.22f || vig.intensity.value > 0.30f)
                    Fail("Vignette intensity outside TASK-09 range [0.22, 0.30].");
            }

            var skyMat = AssetDatabase.LoadAssetAtPath<Material>(SkyboxMatPath);
            if (skyMat == null || skyMat.shader == null || skyMat.shader.name != "MistAndEcho/OvercastGradientSkybox" || !skyMat.HasProperty("_CloudCoverage"))
                Fail("M_OvercastSkybox missing updated layered cloud shader properties.");

            var grassMat = AssetDatabase.LoadAssetAtPath<Material>(WindGrassMatPath);
            if (grassMat == null || grassMat.shader == null || grassMat.shader.name != "MistAndEcho/WindGrass")
                Fail("M_WindGrass missing MistAndEcho/WindGrass shader.");

            Scene scene = EditorSceneManager.OpenScene(SandboxScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
                Fail("Failed to open Sandbox_Test.unity.");

            if (!RenderSettings.fog || RenderSettings.fogMode != FogMode.ExponentialSquared)
                Fail("Sandbox_Test fog must be ExponentialSquared.");
            if (RenderSettings.fogDensity < 0.028f || RenderSettings.fogDensity > 0.042f)
                Fail($"Sandbox_Test fogDensity {RenderSettings.fogDensity} outside [0.028, 0.042].");

            if (RenderSettings.sun == null || RenderSettings.sun.shadows != LightShadows.Hard)
                Fail("Sandbox_Test Directional Light must use crisp Hard shadows.");

            var cam = Camera.main;
            if (cam == null || !cam.TryGetComponent<UniversalAdditionalCameraData>(out var camData) || camData.antialiasing != AntialiasingMode.None)
                Fail("Sandbox_Test Main Camera must have AntialiasingMode.None.");

            var vista = GameObject.Find(VistaRootName);
            if (vista == null)
                Fail($"Sandbox_Test missing '{VistaRootName}'.");
            else
            {
                var span = vista.GetComponentInChildren<PowerLineSpan>();
                if (span == null || span.LeftWire == null || span.LeftWire.positionCount < 10 || span.RightWire == null || span.RightWire.positionCount < 10)
                    Fail("PowerLineSpan twin wires missing or empty.");
                if (vista.GetComponentInChildren<ParticleSystem>() == null)
                    Fail("Chimney smoke ParticleSystem missing in FieldVista.");
            }

            foreach (var r in Object.FindObjectsByType<Renderer>())
            {
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null || m.shader == null || m.shader.name == "Hidden/InternalErrorShader" || m.name.StartsWith("Default-Material"))
                        Fail($"Invalid/default material on '{r.name}'.");
                }
            }

            if (passed)
                sb.AppendLine("All TASK-09 checks passed.");

            ok = passed;
            return sb.ToString();
        }

        private static GameObject CreateSolidBox(string name, Transform parent, Vector3 pos, Vector3 euler, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject InstantiateChild(GameObject prefab, Transform parent, string name, Vector3 pos, Quaternion rot, Vector3 scale)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = name;
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = scale;
            return go;
        }

        private static void StripColliders(GameObject go)
        {
            foreach (var col in go.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(col);
        }

        public static Vector3 FindTopVertexBandCenterLocal(Transform root, float bandHeight)
        {
            float maxY = float.NegativeInfinity;
            var localPoints = new System.Collections.Generic.List<Vector3>();

            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh mesh = mf.sharedMesh;
                if (mesh == null)
                    continue;

                Vector3[] verts = mesh.vertices;
                if (verts == null || verts.Length == 0)
                    continue;

                Matrix4x4 toRoot = root.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                for (int i = 0; i < verts.Length; i++)
                {
                    Vector3 p = toRoot.MultiplyPoint3x4(verts[i]);
                    localPoints.Add(p);
                    if (p.y > maxY)
                        maxY = p.y;
                }
            }

            if (localPoints.Count == 0 || float.IsNegativeInfinity(maxY))
            {
                Bounds b = ComputeLocalBounds(root);
                return new Vector3(b.center.x, b.max.y, b.center.z);
            }

            Vector3 sum = Vector3.zero;
            int count = 0;
            float threshold = maxY - Mathf.Max(0.05f, bandHeight);
            for (int i = 0; i < localPoints.Count; i++)
            {
                if (localPoints[i].y >= threshold)
                {
                    sum += localPoints[i];
                    count++;
                }
            }

            if (count == 0)
                return new Vector3(0f, maxY, 0f);

            Vector3 centroid = sum / count;
            centroid.y = maxY;
            return centroid;
        }

        public static void FindPoleInsulatorAnchorsLocal(Transform poleRoot, out Vector3 leftAnchor, out Vector3 rightAnchor)
        {
            var insulatorPoints = new System.Collections.Generic.List<Vector3>();
            float maxInsulatorY = float.NegativeInfinity;

            foreach (var mf in poleRoot.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh mesh = mf.sharedMesh;
                var mr = mf.GetComponent<MeshRenderer>();
                if (mesh == null || mr == null)
                    continue;

                Vector3[] verts = mesh.vertices;
                Material[] mats = mr.sharedMaterials;
                if (verts == null || verts.Length == 0 || mats == null)
                    continue;

                Matrix4x4 toRoot = poleRoot.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                int subMeshCount = Mathf.Min(mesh.subMeshCount, mats.Length);
                for (int s = 0; s < subMeshCount; s++)
                {
                    Material mat = mats[s];
                    if (mat == null || !mat.name.Contains("HeroSecondary", StringComparison.OrdinalIgnoreCase))
                        continue;

                    int[] tris = mesh.GetTriangles(s);
                    var seen = new System.Collections.Generic.HashSet<int>();
                    for (int t = 0; t < tris.Length; t++)
                    {
                        int vi = tris[t];
                        if (!seen.Add(vi) || vi < 0 || vi >= verts.Length)
                            continue;
                        Vector3 p = toRoot.MultiplyPoint3x4(verts[vi]);
                        insulatorPoints.Add(p);
                        if (p.y > maxInsulatorY)
                            maxInsulatorY = p.y;
                    }
                }
            }

            if (insulatorPoints.Count >= 2 && !float.IsNegativeInfinity(maxInsulatorY))
            {
                // Isolate the upper crossarm insulators (within 0.35m of highest insulator tip)
                var upper = insulatorPoints.Where(p => p.y >= maxInsulatorY - 0.35f).ToList();
                if (upper.Count >= 2)
                {
                    float minX = upper.Min(p => p.x);
                    float maxX = upper.Max(p => p.x);
                    float midX = 0.5f * (minX + maxX);
                    float span = maxX - minX;

                    // Average outer-most left and right ceramic insulator clusters
                    var leftCluster = upper.Where(p => p.x <= minX + span * 0.22f).ToList();
                    var rightCluster = upper.Where(p => p.x >= maxX - span * 0.22f).ToList();
                    if (leftCluster.Count == 0) leftCluster = upper.Where(p => p.x < midX).ToList();
                    if (rightCluster.Count == 0) rightCluster = upper.Where(p => p.x >= midX).ToList();

                    if (leftCluster.Count > 0 && rightCluster.Count > 0)
                    {
                        leftAnchor = leftCluster.Aggregate(Vector3.zero, (a, b) => a + b) / leftCluster.Count;
                        rightAnchor = rightCluster.Aggregate(Vector3.zero, (a, b) => a + b) / rightCluster.Count;
                        // Anchor slightly below insulator tip (in the ceramic wire groove)
                        float grooveY = maxInsulatorY - 0.05f;
                        leftAnchor.y = grooveY;
                        rightAnchor.y = grooveY;
                        return;
                    }
                }
            }

            Bounds poleBounds = ComputeLocalBounds(poleRoot);
            float wireY = poleBounds.size.y > 1f ? poleBounds.max.y - 0.45f : 5.2f;
            float wireHalfSpan = poleBounds.size.x > 0.5f ? poleBounds.extents.x * 0.78f : 0.65f;
            leftAnchor = new Vector3(poleBounds.center.x - wireHalfSpan, wireY, poleBounds.center.z);
            rightAnchor = new Vector3(poleBounds.center.x + wireHalfSpan, wireY, poleBounds.center.z);
        }

        private static Bounds ComputeLocalBounds(Transform root)
        {
            var renderers = root.GetComponentsInChildren<MeshFilter>(true);
            Bounds b = default;
            bool hasBounds = false;
            foreach (var mf in renderers)
            {
                if (mf.sharedMesh == null)
                    continue;
                Bounds mb = mf.sharedMesh.bounds;
                Matrix4x4 toRoot = root.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                Vector3 c = toRoot.MultiplyPoint3x4(mb.center);
                Vector3 e = mb.extents;
                Vector3 worldExt = new Vector3(
                    Mathf.Abs(toRoot.m00) * e.x + Mathf.Abs(toRoot.m01) * e.y + Mathf.Abs(toRoot.m02) * e.z,
                    Mathf.Abs(toRoot.m10) * e.x + Mathf.Abs(toRoot.m11) * e.y + Mathf.Abs(toRoot.m12) * e.z,
                    Mathf.Abs(toRoot.m20) * e.x + Mathf.Abs(toRoot.m21) * e.y + Mathf.Abs(toRoot.m22) * e.z);
                Bounds localB = new Bounds(c, worldExt * 2f);
                if (!hasBounds) { b = localB; hasBounds = true; }
                else b.Encapsulate(localB);
            }
            return b;
        }

        private static Bounds ComputeWorldBounds(Transform root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            Bounds b = default;
            bool has = false;
            foreach (var r in renderers)
            {
                if (!has) { b = r.bounds; has = true; }
                else b.Encapsulate(r.bounds);
            }
            return b;
        }

        private static GameObject LoadPrefab(string path)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (go == null)
                throw new InvalidOperationException($"Missing required prefab at '{path}'.");
            return go;
        }

        private static Material LoadOrCreateMaterial(string assetPath, Shader shader)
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
