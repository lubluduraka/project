#if UNITY_EDITOR
using System.Collections;
using MistAndEcho.Core;
using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using MistAndEcho.Rendering;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MistAndEcho.Tests.PlayMode
{
    public sealed class PixelRetroVisualPlayModeTests
    {
        private const string SandboxScenePath = "Assets/_Game/Scenes/Sandbox_Test.unity";

        private InputTestFixture _inputFixture;
        private Scene _sandboxScene;
        private PixelationPreset _savedPreset;
        private bool _savedDither;
        private float _savedIntensity;
        private int _savedSteps;
        private string _savedLang;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _inputFixture = new InputTestFixture();
            _inputFixture.Setup();

            _savedPreset = PixelationRuntimeSettings.Preset;
            _savedDither = PixelationRuntimeSettings.DitheringEnabled;
            _savedIntensity = PixelationRuntimeSettings.DitherIntensity;
            _savedSteps = PixelationRuntimeSettings.ColorSteps;
            _savedLang = LocalizationService.CurrentLanguage;

            AsyncOperation load = EditorSceneManager.LoadSceneAsyncInPlayMode(
                SandboxScenePath,
                new LoadSceneParameters(LoadSceneMode.Additive));
            while (!load.isDone)
                yield return null;

            _sandboxScene = SceneManager.GetSceneByName("Sandbox_Test");
            if (_sandboxScene.IsValid() && _sandboxScene.isLoaded)
                SceneManager.SetActiveScene(_sandboxScene);

            yield return null;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            PixelationRuntimeSettings.SetPreset(_savedPreset, saveToPrefs: false);
            PixelationRuntimeSettings.SetDithering(_savedDither, _savedIntensity, _savedSteps, saveToPrefs: false);
            if (!string.IsNullOrEmpty(_savedLang))
                LocalizationService.SetLanguage(_savedLang, false);

            if (_sandboxScene.IsValid() && _sandboxScene.isLoaded)
            {
                AsyncOperation unload = SceneManager.UnloadSceneAsync(_sandboxScene);
                while (unload != null && !unload.isDone)
                    yield return null;
            }
            _inputFixture?.TearDown();
            yield return null;
        }

        [UnityTest]
        public IEnumerator F2AndF3StackWithoutOverlapEvenWhilePaused()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var overlay = Object.FindAnyObjectByType<FrameRateOverlay>();
            Assert.IsNotNull(overlay);
            Assert.IsFalse(overlay.IsVisible);
            var fps = (RectTransform)overlay.transform.Find("Frame time");
            var coords = (RectTransform)overlay.transform.Find("Coordinates");
            bool coordsInitiallyOn = coords.gameObject.activeSelf;
            float previousScale = Time.timeScale;

            IEnumerator Tap(Key key)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                Canvas.ForceUpdateCanvases();
            }

            void AssertStacked()
            {
                Assert.IsTrue(fps.gameObject.activeInHierarchy);
                Assert.IsTrue(coords.gameObject.activeInHierarchy);
                var upper = new Vector3[4];
                var lower = new Vector3[4];
                fps.GetWorldCorners(upper);
                coords.GetWorldCorners(lower);
                Assert.AreEqual(upper[2].x, lower[2].x, 0.1f);
                Assert.AreEqual(4f, upper[0].y - lower[1].y, 0.1f);
            }

            try
            {
                Time.timeScale = 0f;
                if (!coordsInitiallyOn)
                    yield return Tap(Key.F3);
                float top = coords.position.y;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F2));
                yield return new WaitForSecondsRealtime(0.35f);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                Canvas.ForceUpdateCanvases();
                AssertStacked();
                var label = fps.GetComponentInChildren<TMPro.TextMeshProUGUI>();
                Assert.AreEqual(RenderMode.ScreenSpaceOverlay, label.canvas.renderMode);
                Assert.IsFalse(label.raycastTarget);
                StringAssert.Contains("[F3]", coords.GetComponentInChildren<TMPro.TextMeshProUGUI>().text);
                StringAssert.IsMatch(@"^\d+ FPS\s+\d+\.\d ms$", label.text);

                yield return Tap(Key.F2);
                Assert.IsFalse(overlay.IsVisible);
                Assert.AreEqual(top, coords.position.y, 0.1f);
                yield return Tap(Key.F3);
                Assert.IsFalse(coords.gameObject.activeSelf);
                yield return Tap(Key.F2);
                Assert.IsTrue(overlay.IsVisible);
                yield return Tap(Key.F3);
                AssertStacked();
                yield return Tap(Key.F2);
                if (!coordsInitiallyOn)
                    yield return Tap(Key.F3);
            }
            finally
            {
                Time.timeScale = previousScale;
                fps.gameObject.SetActive(false);
                coords.gameObject.SetActive(coordsInitiallyOn);
            }
        }

        [UnityTest]
        public IEnumerator PixelationPass_RendersOff270pAnd360pWithoutErrorsAndQuantizesOutput()
        {
            Camera cam = Camera.main;
            Assert.IsNotNull(cam, "Main Camera missing in Sandbox_Test.");
            Assert.IsTrue(cam.TryGetComponent<UniversalAdditionalCameraData>(out var camData));
            Assert.AreEqual(AntialiasingMode.None, camData.antialiasing, "Post-processing AA must be disabled for crisp pixelation.");

            // Aim camera at the Ashwick field vista (scarecrow, wires, fence, house, sky)
            cam.transform.position = new Vector3(-21.8f, 1.72f, 7.0f);
            cam.transform.LookAt(new Vector3(-23.2f, 2.55f, 26.0f));
            yield return null;

            PixelationRuntimeSettings.SetDithering(false, 0f, 0, saveToPrefs: false);

            PixelationRuntimeSettings.SetPreset(PixelationPreset.Off, saveToPrefs: false);
            Color32[] offPixels = RenderToPixels(cam, 960, 540);

            PixelationRuntimeSettings.SetPreset(PixelationPreset.Retro270p, saveToPrefs: false);
            Color32[] p270Pixels = RenderToPixels(cam, 960, 540);

            PixelationRuntimeSettings.SetPreset(PixelationPreset.Retro360p, saveToPrefs: false);
            PixelationRuntimeSettings.SetDithering(true, PixelationRuntimeSettings.DefaultDitherIntensity, PixelationRuntimeSettings.DefaultColorSteps, saveToPrefs: false);
            Color32[] p360DitherPixels = RenderToPixels(cam, 960, 540);

            // At 960x540 rendered with 270p (480x270 = exact 2x2 pixel blocks) and dithering off,
            // adjacent pixels inside each 2x2 block should match far more closely than in native Off mode.
            float offIntraBlockDiff = Measure2x2IntraBlockDiff(offPixels, 960, 540);
            float p270IntraBlockDiff = Measure2x2IntraBlockDiff(p270Pixels, 960, 540);

            Assert.Greater(offIntraBlockDiff, 0.25f, "Native render should have non-zero sub-block detail.");
            Assert.Less(p270IntraBlockDiff, offIntraBlockDiff * 0.35f,
                $"270p Point upscale should form crisp 2x2 pixel blocks (offDiff={offIntraBlockDiff:F3}, p270Diff={p270IntraBlockDiff:F3}).");

            // Confirm 360p+dither render produced a distinct, non-blank frame
            Assert.Greater(MeasureFrameDiff(offPixels, p360DitherPixels), 0.1f,
                "360p + Bayer dither frame should visibly differ from native Off frame.");

            yield return null;
        }

        [UnityTest]
        public IEnumerator ScreenSpaceOverlayHud_RemainsCrispAndSupportsRuEnDuringPixelation()
        {
            foreach (var preset in new[] { PixelationPreset.Retro270p, PixelationPreset.Retro360p })
            {
                PixelationRuntimeSettings.SetPreset(preset, saveToPrefs: false);
                yield return null;

                SubtitleUI subtitleUi = Object.FindAnyObjectByType<SubtitleUI>();
                Assert.IsNotNull(subtitleUi, "SubtitleUI missing in Sandbox_Test.");

                Canvas rootCanvas = subtitleUi.GetComponentInParent<Canvas>();
                Assert.IsNotNull(rootCanvas);
                Assert.AreEqual(RenderMode.ScreenSpaceOverlay, rootCanvas.rootCanvas.renderMode,
                    "HUD must use ScreenSpaceOverlay so RU/EN text renders at native crispness above 270p/360p.");

                LocalizationService.SetLanguage("ru", false);
                subtitleUi.ShowLine("Рыбак", "Туман тянется от берега к сгоревшему дому.", true, false);
                yield return null;
                Assert.IsTrue(subtitleUi.IsVisible);
                StringAssert.Contains("Туман тянется", subtitleUi.BodyText.text);

                LocalizationService.SetLanguage("en", false);
                subtitleUi.ShowLine("Fisherman", "Fog creeps from the shore toward the burned house.", true, false);
                yield return null;
                Assert.IsTrue(subtitleUi.IsVisible);
                StringAssert.Contains("Fog creeps", subtitleUi.BodyText.text);
                subtitleUi.Hide();
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator PixelationPass_HandlesNoPostProcessingAndNonStandardViewportsWithoutErrors()
        {
            Camera cam = Camera.main;
            Assert.IsNotNull(cam, "Main Camera missing in Sandbox_Test.");
            Assert.IsTrue(cam.TryGetComponent<UniversalAdditionalCameraData>(out var camData));

            cam.transform.position = new Vector3(-21.8f, 1.72f, 7.0f);
            cam.transform.LookAt(new Vector3(-23.2f, 2.55f, 26.0f));
            yield return null;

            bool prevPostProcessing = camData.renderPostProcessing;
            try
            {
                // 1. Camera with Post-Processing disabled (tests requiresIntermediateTexture = true backbuffer safety)
                camData.renderPostProcessing = false;
                PixelationRuntimeSettings.SetPreset(PixelationPreset.Retro270p, saveToPrefs: false);
                PixelationRuntimeSettings.SetDithering(false, 0f, 0, saveToPrefs: false);
                Color32[] noPp270 = RenderToPixels(cam, 960, 540);
                PixelationRuntimeSettings.SetPreset(PixelationPreset.Off, saveToPrefs: false);
                Color32[] noPpOff = RenderToPixels(cam, 960, 540);

                float offDiff = Measure2x2IntraBlockDiff(noPpOff, 960, 540);
                float p270Diff = Measure2x2IntraBlockDiff(noPp270, 960, 540);
                Assert.Greater(offDiff, 0.20f, "Native no-PP render should have sub-block detail.");
                Assert.Less(p270Diff, offDiff * 0.35f,
                    $"Pixelation must still quantize cleanly when renderPostProcessing=false (off={offDiff:F3}, 270p={p270Diff:F3}).");

                // 2. Non-16:9 viewports (21:9 ultrawide, 4:3, and <270p tiny window) render cleanly with zero RG errors
                camData.renderPostProcessing = true;
                PixelationRuntimeSettings.SetPreset(PixelationPreset.Retro270p, saveToPrefs: false);
                PixelationRuntimeSettings.SetDithering(true, PixelationRuntimeSettings.DefaultDitherIntensity, PixelationRuntimeSettings.DefaultColorSteps, saveToPrefs: false);

                Color32[] ultrawide = RenderToPixels(cam, 1050, 450);
                Assert.AreEqual(1050 * 450, ultrawide.Length);

                Color32[] fourByThree = RenderToPixels(cam, 800, 600);
                Assert.AreEqual(800 * 600, fourByThree.Length);

                Color32[] tiny = RenderToPixels(cam, 240, 135);
                Assert.AreEqual(240 * 135, tiny.Length);
            }
            finally
            {
                camData.renderPostProcessing = prevPostProcessing;
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator EndingAtmosphereController_TransitionsSmoothlyAndRestoresSkyboxOnDestroy()
        {
            EndingAtmosphereController ctrl = Object.FindAnyObjectByType<EndingAtmosphereController>();
            Assert.IsNotNull(ctrl, "EndingAtmosphereController missing in Sandbox_Test.");

            Material originalSkybox = RenderSettings.skybox;
            Assert.IsNotNull(originalSkybox, "Sandbox_Test must have an assigned overcast skybox.");

            float startDensity = RenderSettings.fogDensity;
            ctrl.SetAtmosphereMood(AtmosphereMood.EndingARedemption, 0.25f);
            Assert.IsTrue(ctrl.IsTransitioning);

            yield return new WaitForSeconds(0.35f);
            Assert.IsFalse(ctrl.IsTransitioning);
            Assert.Less(RenderSettings.fogDensity, startDensity);
            Assert.AreNotSame(originalSkybox, RenderSettings.skybox, "Runtime skybox instance should protect the shared asset.");

            ctrl.SetAtmosphereMood(AtmosphereMood.EndingBEscape, 0.25f);
            yield return new WaitForSeconds(0.35f);
            Assert.IsFalse(ctrl.IsTransitioning);
            Assert.Greater(RenderSettings.fogDensity, startDensity);

            // Verify OnDestroy restores the original skybox asset instead of leaving a destroyed Material reference
            Object.Destroy(ctrl);
            yield return null;
            Assert.IsTrue(RenderSettings.skybox != null, "RenderSettings.skybox must not become a destroyed/null reference after OnDestroy.");
            Assert.AreSame(originalSkybox, RenderSettings.skybox, "Original skybox asset should be restored on controller destroy.");
        }

        private static Color32[] RenderToPixels(Camera cam, int width, int height)
        {
            RenderTexture rt = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            RenderTexture prevTarget = cam.targetTexture;
            RenderTexture prevActive = RenderTexture.active;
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
                return tex.GetPixels32();
            }
            finally
            {
                cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
                RenderTexture.ReleaseTemporary(rt);
                if (tex != null)
                    Object.Destroy(tex);
            }
        }

        private static float Measure2x2IntraBlockDiff(Color32[] pixels, int width, int height)
        {
            double sum = 0.0;
            long count = 0;
            for (int y = 0; y < height - 1; y += 2)
            {
                int row0 = y * width;
                int row1 = (y + 1) * width;
                for (int x = 0; x < width - 1; x += 2)
                {
                    Color32 a = pixels[row0 + x];
                    Color32 b = pixels[row0 + x + 1];
                    Color32 c = pixels[row1 + x];
                    sum += Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b);
                    sum += Mathf.Abs(a.r - c.r) + Mathf.Abs(a.g - c.g) + Mathf.Abs(a.b - c.b);
                    count += 6;
                }
            }
            return count > 0 ? (float)(sum / count) : 0f;
        }

        private static float MeasureFrameDiff(Color32[] a, Color32[] b)
        {
            int len = Mathf.Min(a.Length, b.Length);
            double sum = 0.0;
            for (int i = 0; i < len; i += 4)
            {
                sum += Mathf.Abs(a[i].r - b[i].r) + Mathf.Abs(a[i].g - b[i].g) + Mathf.Abs(a[i].b - b[i].b);
            }
            return len > 0 ? (float)(sum / (len / 4.0 * 3.0)) : 0f;
        }
    }
}
#endif
