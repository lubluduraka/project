using System.Linq;
using MistAndEcho.Core;
using MistAndEcho.Editor;
using MistAndEcho.Rendering;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace MistAndEcho.Tests.EditMode
{
    public sealed class Task09VisualPassEditModeTests
    {
        private const string PcRpAssetPath = "Assets/Settings/PC_RPAsset.asset";
        private const string PcRendererPath = "Assets/Settings/PC_Renderer.asset";
        private const string VolumeProfilePath = "Assets/_Game/Art/Materials/OvercastVolumeProfile.asset";
        private const string SkyboxMatPath = "Assets/_Game/Art/Materials/M_OvercastSkybox.mat";
        private const string WindGrassMatPath = "Assets/_Game/Art/Materials/M_WindGrass.mat";
        private const string SmokeTexturePath = "Assets/_Game/Art/Textures/VFX/T_SmokePuff.png";
        private const string SandboxScenePath = "Assets/_Game/Scenes/Sandbox_Test.unity";

        private PixelationPreset _savedPreset;
        private bool _savedDither;
        private float _savedIntensity;
        private int _savedSteps;

        [SetUp]
        public void SetUp()
        {
            _savedPreset = PixelationRuntimeSettings.Preset;
            _savedDither = PixelationRuntimeSettings.DitheringEnabled;
            _savedIntensity = PixelationRuntimeSettings.DitherIntensity;
            _savedSteps = PixelationRuntimeSettings.ColorSteps;
        }

        [TearDown]
        public void TearDown()
        {
            PixelationRuntimeSettings.SetPreset(_savedPreset, saveToPrefs: false);
            PixelationRuntimeSettings.SetDithering(_savedDither, _savedIntensity, _savedSteps, saveToPrefs: false);
        }

        [Test]
        public void ComputeTargetResolution_PreservesAspectAcrossResolutionsAndEdgeCases()
        {
            // Standard 16:9 1080p -> 480x270 (270p) and 640x360 (360p)
            Assert.AreEqual(new Vector2Int(480, 270),
                PixelationRuntimeSettings.ComputeTargetResolution(1920, 1080, PixelationPreset.Retro270p));
            Assert.AreEqual(new Vector2Int(640, 360),
                PixelationRuntimeSettings.ComputeTargetResolution(1920, 1080, PixelationPreset.Retro360p));

            // 16:9 720p -> exact same virtual retro resolutions
            Assert.AreEqual(new Vector2Int(480, 270),
                PixelationRuntimeSettings.ComputeTargetResolution(1280, 720, PixelationPreset.Retro270p));

            // Ultrawide 21:9 (2560x1080) -> maintains aspect dynamically
            Assert.AreEqual(new Vector2Int(640, 270),
                PixelationRuntimeSettings.ComputeTargetResolution(2560, 1080, PixelationPreset.Retro270p));

            // 4:3 (1600x1200)
            Assert.AreEqual(new Vector2Int(360, 270),
                PixelationRuntimeSettings.ComputeTargetResolution(1600, 1200, PixelationPreset.Retro270p));

            // Off returns source unchanged
            Assert.AreEqual(new Vector2Int(1920, 1080),
                PixelationRuntimeSettings.ComputeTargetResolution(1920, 1080, PixelationPreset.Off));

            // Never upscales when source is already <= target height
            Assert.AreEqual(new Vector2Int(320, 180),
                PixelationRuntimeSettings.ComputeTargetResolution(320, 180, PixelationPreset.Retro270p));

            // Zero / negative edge cases return zero safely
            Assert.AreEqual(Vector2Int.zero,
                PixelationRuntimeSettings.ComputeTargetResolution(0, 1080, PixelationPreset.Retro270p));
            Assert.AreEqual(Vector2Int.zero,
                PixelationRuntimeSettings.ComputeTargetResolution(1920, -10, PixelationPreset.Retro270p));
        }

        [Test]
        public void RuntimeSettings_ToggleCycleClampAndEventsWorkCleanly()
        {
            int changedCount = 0;
            void OnChanged() => changedCount++;
            PixelationRuntimeSettings.Changed += OnChanged;
            try
            {
                PixelationRuntimeSettings.SetPreset(PixelationPreset.Retro360p, saveToPrefs: false);
                Assert.IsTrue(PixelationRuntimeSettings.IsEnabled);
                Assert.AreEqual(PixelationPreset.Retro360p, PixelationRuntimeSettings.Preset);

                // Toggling off then back on restores the previously selected retro preset (360p)
                PixelationRuntimeSettings.SetEnabled(false, saveToPrefs: false);
                Assert.IsFalse(PixelationRuntimeSettings.IsEnabled);
                Assert.AreEqual(PixelationPreset.Off, PixelationRuntimeSettings.Preset);

                PixelationRuntimeSettings.SetEnabled(true, saveToPrefs: false);
                Assert.IsTrue(PixelationRuntimeSettings.IsEnabled);
                Assert.AreEqual(PixelationPreset.Retro360p, PixelationRuntimeSettings.Preset);

                // Cycle wraps Off -> 270p -> 360p -> Off
                Assert.AreEqual(PixelationPreset.Off, PixelationRuntimeSettings.CyclePreset(saveToPrefs: false));
                Assert.AreEqual(PixelationPreset.Retro270p, PixelationRuntimeSettings.CyclePreset(saveToPrefs: false));
                Assert.AreEqual(PixelationPreset.Retro360p, PixelationRuntimeSettings.CyclePreset(saveToPrefs: false));

                // Out-of-bounds dithering parameters clamp safely
                PixelationRuntimeSettings.SetDithering(true, 99f, 999, saveToPrefs: false);
                Assert.AreEqual(0.05f, PixelationRuntimeSettings.DitherIntensity, 0.0001f);
                Assert.AreEqual(64, PixelationRuntimeSettings.ColorSteps);

                PixelationRuntimeSettings.SetDithering(true, -5f, -10, saveToPrefs: false);
                Assert.AreEqual(0f, PixelationRuntimeSettings.DitherIntensity, 0.0001f);
                Assert.AreEqual(0, PixelationRuntimeSettings.ColorSteps);

                Assert.GreaterOrEqual(changedCount, 5);
            }
            finally
            {
                PixelationRuntimeSettings.Changed -= OnChanged;
            }
        }

        [Test]
        public void UrpAssets_HavePixelationFeatureNoMsaaAndHdrColorGrading()
        {
            var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PcRpAssetPath);
            Assert.IsNotNull(rp, "PC_RPAsset.asset missing.");
            Assert.IsTrue(rp.supportsHDR, "HDR must be enabled for ACES Tonemapping & >1.0 Bloom.");
            Assert.AreEqual(ColorGradingMode.HighDynamicRange, rp.colorGradingMode);
            Assert.AreEqual(1, rp.msaaSampleCount, "MSAA must be Disabled (1) so pixel grid stays crisp.");

            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(PcRendererPath);
            Assert.IsNotNull(rendererData, "PC_Renderer.asset missing.");

            PixelationRendererFeature feature = rendererData.rendererFeatures
                .OfType<PixelationRendererFeature>()
                .FirstOrDefault();

            Assert.IsNotNull(feature, "PixelationRendererFeature must be attached to PC_Renderer.");
            Assert.IsTrue(feature.isActive, "PixelationRendererFeature must be active.");
            Assert.IsNotNull(feature.FeatureSettings.blitShader, "Blit shader reference must be serialized on PixelationRendererFeature.");
            Assert.AreEqual(PixelationRendererFeature.DefaultShaderName, feature.FeatureSettings.blitShader.name);
        }

        [Test]
        public void OvercastVolumeProfileAndMaterials_MatchTask09ArtBibleSpec()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            Assert.IsNotNull(profile);

            Assert.IsTrue(profile.TryGet<Tonemapping>(out var tm) && tm.mode.overrideState && tm.mode.value == TonemappingMode.ACES);
            Assert.IsTrue(profile.TryGet<ColorAdjustments>(out var ca) && ca.saturation.overrideState && ca.contrast.overrideState);
            Assert.That(ca.saturation.value, Is.InRange(-50f, -35f));
            Assert.That(ca.contrast.value, Is.InRange(10f, 15f));

            Assert.IsTrue(profile.TryGet<Bloom>(out var bl) && bl.threshold.overrideState && bl.intensity.overrideState);
            Assert.Greater(bl.threshold.value, 1.0f);
            Assert.That(bl.intensity.value, Is.InRange(0.25f, 0.35f));

            Assert.IsTrue(profile.TryGet<Vignette>(out var vig) && vig.intensity.overrideState && vig.color.overrideState);
            Assert.That(vig.intensity.value, Is.InRange(0.22f, 0.30f));

            var skyMat = AssetDatabase.LoadAssetAtPath<Material>(SkyboxMatPath);
            Assert.IsNotNull(skyMat);
            Assert.AreEqual("MistAndEcho/OvercastGradientSkybox", skyMat.shader.name);
            Assert.IsTrue(skyMat.HasProperty("_CloudCoverage"));
            Assert.Greater(skyMat.GetFloat("_CloudCoverage"), 0.2f);

            var grassMat = AssetDatabase.LoadAssetAtPath<Material>(WindGrassMatPath);
            Assert.IsNotNull(grassMat);
            Assert.AreEqual("MistAndEcho/WindGrass", grassMat.shader.name);

            var smokeTex = AssetDatabase.LoadAssetAtPath<Texture2D>(SmokeTexturePath);
            Assert.IsNotNull(smokeTex);
            Assert.LessOrEqual(smokeTex.width, 128);
            Assert.LessOrEqual(smokeTex.height, 128);
            Assert.AreEqual(FilterMode.Point, smokeTex.filterMode);
        }

        [Test]
        public void SandboxScene_PassesTask09CompositionLightingAndOverlayUiSeparation()
        {
            string report = PixelRetroVisualSetup.ValidateAll(out bool ok);
            Assert.IsTrue(ok, report);

            Scene scene = EditorSceneManager.OpenScene(SandboxScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());

            // Verify low side Directional Light angle (24..34 deg)
            Assert.IsNotNull(RenderSettings.sun);
            float pitchX = RenderSettings.sun.transform.eulerAngles.x;
            Assert.That(pitchX, Is.InRange(24f, 34f));

            // Verify Screen Space Overlay UI separation so HUD text stays crisp above pixelation
            Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include);
            Assert.IsNotEmpty(canvases, "Sandbox_Test must contain UI Canvas.");
            foreach (Canvas c in canvases)
            {
                Assert.AreEqual(RenderMode.ScreenSpaceOverlay, c.renderMode,
                    $"Canvas '{c.name}' must be ScreenSpaceOverlay so UI stays crisp above pixelation.");
            }

            // Verify wind grass tufts have zero colliders
            GameObject grassRoot = GameObject.Find("Field_WindGrass");
            Assert.IsNotNull(grassRoot);
            Assert.AreEqual(0, grassRoot.GetComponentsInChildren<Collider>(true).Length);
            Assert.GreaterOrEqual(grassRoot.transform.childCount, 80);

            // Verify Blender horizon ridge and pebbles exist, and distant hills don't catch shadow-distance seams
            GameObject hillsRoot = GameObject.Find("Field_FogHorizonHills");
            Assert.IsNotNull(hillsRoot);
            foreach (Renderer r in hillsRoot.GetComponentsInChildren<Renderer>(true))
            {
                Assert.AreEqual(ShadowCastingMode.Off, r.shadowCastingMode, $"Horizon hill '{r.name}' should not cast shadows.");
                Assert.IsFalse(r.receiveShadows, $"Horizon hill '{r.name}' should not receive shadows.");
            }
            Assert.IsNotNull(GameObject.Find("PathPebbles"));

            // Verify feathered dirt path shader
            var pathMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Materials/M_PathDirt.mat");
            Assert.IsNotNull(pathMat);
            Assert.AreEqual("MistAndEcho/FeatheredDirtPath", pathMat.shader.name);

            // Verify chimney smoke is accurately anchored directly atop the actual chimney stack vertices
            GameObject ruin = GameObject.Find("Field_BurnedHouseRuin");
            Assert.IsNotNull(ruin);
            Transform smokeTf = ruin.transform.Find("ChimneySmoke");
            Assert.IsNotNull(smokeTf, "ChimneySmoke missing under Field_BurnedHouseRuin.");
            Vector3 expectedChimneyLocal = PixelRetroVisualSetup.FindTopVertexBandCenterLocal(ruin.transform, 0.35f);
            float chimneyHorizontalErr = Vector2.Distance(
                new Vector2(smokeTf.localPosition.x, smokeTf.localPosition.z),
                new Vector2(expectedChimneyLocal.x, expectedChimneyLocal.z));
            Assert.Less(chimneyHorizontalErr, 0.25f,
                $"ChimneySmoke offset {chimneyHorizontalErr:F3}m from actual chimney top (actual={smokeTf.localPosition}, expected={expectedChimneyLocal}).");

            // Verify twin power lines anchor cleanly onto actual ceramic insulators of UtilityPole_01
            GameObject pole1 = GameObject.Find("UtilityPole_01");
            Assert.IsNotNull(pole1);
            PowerLineSpan span = Object.FindAnyObjectByType<PowerLineSpan>();
            Assert.IsNotNull(span);
            PixelRetroVisualSetup.FindPoleInsulatorAnchorsLocal(pole1.transform, out Vector3 leftInsLocal, out Vector3 rightInsLocal);
            Vector3 leftInsWorld = pole1.transform.TransformPoint(leftInsLocal);
            Vector3 rightInsWorld = pole1.transform.TransformPoint(rightInsLocal);
            Assert.Less(Vector3.Distance(span.LeftWire.GetPosition(0), leftInsWorld), 0.15f,
                "Left power line should anchor directly onto left ceramic insulator.");
            Assert.Less(Vector3.Distance(span.RightWire.GetPosition(0), rightInsWorld), 0.15f,
                "Right power line should anchor directly onto right ceramic insulator.");
        }

        [Test]
        public void EndingAtmosphereController_AppliesDistinctBaselineEndingAAndEndingBPresets()
        {
            var prevFogColor = RenderSettings.fogColor;
            var prevFogDensity = RenderSettings.fogDensity;
            var prevAmbientSky = RenderSettings.ambientSkyColor;
            var prevAmbientEq = RenderSettings.ambientEquatorColor;
            var prevAmbientGnd = RenderSettings.ambientGroundColor;

            var go = new GameObject("TestEndingAtmosphere");
            var lightGo = new GameObject("TestSun");
            try
            {
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Directional;
                RenderSettings.sun = light;

                var ctrl = go.AddComponent<EndingAtmosphereController>();
                ctrl.SetAtmosphereMood(AtmosphereMood.OvercastBaseline, 0f);
                float baseDensity = RenderSettings.fogDensity;
                Color baseLight = light.color;

                ctrl.SetAtmosphereMood(AtmosphereMood.EndingARedemption, 0f);
                Assert.AreEqual(AtmosphereMood.EndingARedemption, ctrl.CurrentMood);
                Assert.Less(RenderSettings.fogDensity, baseDensity, "Ending A must soften fog density.");
                Assert.Greater(light.color.r, light.color.b, "Ending A light must warm toward dawn.");

                ctrl.SetAtmosphereMood(AtmosphereMood.EndingBEscape, 0f);
                Assert.AreEqual(AtmosphereMood.EndingBEscape, ctrl.CurrentMood);
                Assert.Greater(RenderSettings.fogDensity, baseDensity, "Ending B must thicken fog density.");
                Assert.Less(light.intensity, 1.0f, "Ending B must darken directional light.");

                ctrl.SetAtmosphereMood(AtmosphereMood.OvercastBaseline, 0f);
                Assert.AreEqual(baseDensity, RenderSettings.fogDensity, 0.0001f);
                Assert.AreEqual(baseLight, light.color);
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(lightGo);
                RenderSettings.fogColor = prevFogColor;
                RenderSettings.fogDensity = prevFogDensity;
                RenderSettings.ambientSkyColor = prevAmbientSky;
                RenderSettings.ambientEquatorColor = prevAmbientEq;
                RenderSettings.ambientGroundColor = prevAmbientGnd;
            }
        }
    }
}
