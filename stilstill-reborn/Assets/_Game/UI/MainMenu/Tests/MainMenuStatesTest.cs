using System.Collections;
using System.IO;
using MistAndEcho.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using UnityEngine.UIElements.TestFramework;

namespace MistAndEcho.UI.Tests
{
    public class MainMenuStatesTest : RuntimeUITestFixture
    {
        private Camera m_Camera;
        private GameObject m_MenuGo;
        private MainMenuController m_Controller;
        private GameSettingsData m_OriginalSettings;

        [SetUp]
        public void SaveSettings()
        {
            m_OriginalSettings = SettingsManager.Current;
        }

        [TearDown]
        public void RestoreSettings()
        {
            SettingsManager.ApplySettings(m_OriginalSettings, saveToPrefs: true, applyGraphics: false);
            Time.timeScale = 1f;
            if (m_MenuGo != null) Object.Destroy(m_MenuGo);
            if (m_Camera != null) Object.Destroy(m_Camera.gameObject);
        }

        [UnityTest]
        public IEnumerator MainMenuStatesAndInteractions()
        {
            m_Camera = new GameObject("MenuTestBg").AddComponent<Camera>();
            m_Camera.gameObject.AddComponent<AudioListener>();
            m_Camera.clearFlags = CameraClearFlags.SolidColor;
            m_Camera.backgroundColor = new Color(0.08f, 0.10f, 0.09f);

            m_MenuGo = new GameObject("MainMenuTest");
            m_MenuGo.SetActive(false);
            var panel = m_MenuGo.AddComponent<PanelRenderer>();
#if UNITY_EDITOR
            panel.panelSettings = UnityEditor.AssetDatabase.LoadAssetAtPath<PanelSettings>(
                "Assets/_Game/UI/MainMenu/PanelSettings.asset");
            panel.visualTreeAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(
                "Assets/_Game/UI/MainMenu/MainMenu.uxml");
#endif
            m_Controller = m_MenuGo.AddComponent<MainMenuController>();
            m_MenuGo.SetActive(true);
            yield return null;

            SetPanelRenderer(panel);
            simulate.FrameUpdate();

            // Interaction checks via simulated clicks
            m_Controller.ShowMainMenu(overrideHasSave: true);
            simulate.FrameUpdate();

            simulate.Click(rootVisualElement.Q<Button>("btn-new-game"));
            simulate.FrameUpdate();
            Assert.That(m_Controller.IsConfirmOpen, Is.True, "New Game with save must open confirm modal");

            simulate.Click(rootVisualElement.Q<Button>("btn-confirm-cancel"));
            simulate.FrameUpdate();
            Assert.That(m_Controller.IsConfirmOpen, Is.False, "Cancel must close confirm modal");

            simulate.Click(rootVisualElement.Q<Button>("btn-settings"));
            simulate.FrameUpdate();
            Assert.That(m_Controller.IsSettingsOpen, Is.True, "Settings button must open settings");

            simulate.Click(rootVisualElement.Q<Button>("tab-graphics"));
            simulate.FrameUpdate();
            Assert.That(m_Controller.ActiveSettingsTab, Is.EqualTo(1));

            simulate.Click(rootVisualElement.Q<Button>("tab-controls"));
            simulate.FrameUpdate();
            Assert.That(m_Controller.ActiveSettingsTab, Is.EqualTo(2));
            var captions = rootVisualElement.Q<Toggle>("toggle-large-subtitles");
            Assert.That(captions, Is.Not.Null, "Subtitle size control missing");
            captions.value = true;
            Assert.That(SettingsManager.Current.largeSubtitles, Is.True);

            // Change a setting and verify Reset Defaults restores defaults
            var modified = SettingsManager.Current;
            modified.masterVolume = 0.25f;
            modified.cameraFov = 70f;
            SettingsManager.ApplySettings(modified, saveToPrefs: false, applyGraphics: false);

            simulate.Click(rootVisualElement.Q<Button>("btn-reset-defaults"));
            simulate.FrameUpdate();
            Assert.That(SettingsManager.Current.masterVolume, Is.EqualTo(GameSettingsData.DefaultMasterVolume).Within(0.01f));
            Assert.That(SettingsManager.Current.cameraFov, Is.EqualTo(GameSettingsData.DefaultCameraFov).Within(0.1f));

            simulate.Click(rootVisualElement.Q<Button>("btn-settings-done"));
            simulate.FrameUpdate();
            Assert.That(m_Controller.IsSettingsOpen, Is.False);

            // Visual state captures (dark atmospheric backdrop)
            yield return CaptureState("main-with-save", () => m_Controller.ShowMainMenu(overrideHasSave: true),
                "game-title", "btn-continue", "btn-new-game", "btn-settings", "btn-exit");

            yield return CaptureState("main-no-save", () => m_Controller.ShowMainMenu(overrideHasSave: false),
                "game-title", "btn-new-game", "btn-settings", "btn-exit");

            yield return CaptureState("pause-menu", () => m_Controller.ShowPauseMenu(),
                "game-title", "btn-continue", "btn-new-game", "btn-settings", "btn-main-menu", "btn-exit");

            yield return CaptureState("settings-audio", () => m_Controller.OpenSettings(0),
                "settings-title", "tab-audio", "slider-master", "slider-music", "slider-sfx", "btn-reset-defaults", "btn-settings-done");

            yield return CaptureState("settings-graphics", () => m_Controller.OpenSettings(1),
                "dropdown-fullscreen", "dropdown-resolution", "dropdown-quality", "toggle-vsync", "toggle-pixelation");

            yield return CaptureState("settings-controls", () => m_Controller.OpenSettings(2),
                "slider-sensitivity", "slider-fov", "toggle-invert-y", "toggle-camera-bob", "dropdown-language");

            yield return CaptureState("confirm-new-game", () =>
                {
                    m_Controller.ShowMainMenu(overrideHasSave: true);
                    m_Controller.ShowNewGameConfirm();
                },
                "confirm-title", "confirm-body", "btn-confirm-cancel", "btn-confirm-ok");
        }

        private IEnumerator CaptureState(string state, System.Action setState, params string[] sized)
        {
            m_Controller.ResetState();
            setState();
            for (int frame = 0; frame < 5; frame++)
                simulate.FrameUpdate();
            yield return new WaitForEndOfFrame();

            var log = $"[UI check] {state}:";
            foreach (string name in sized)
            {
                var element = rootVisualElement.Q(name);
                Assert.That(element, Is.Not.Null, name);
                Assert.That(element.layout.width > 0 && element.layout.height > 0, $"{name} has no size in {state}");
                log += $" {name} {element.layout.width:0}x{element.layout.height:0}";
            }
            Debug.Log(log);

            var shot = ScreenCapture.CaptureScreenshotAsTexture();
            int width = Mathf.Min(1024, shot.width);
            int height = Mathf.Max(1, shot.height * width / shot.width);
            var target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            Graphics.Blit(shot, target);
            RenderTexture.active = target;
            var small = new Texture2D(width, height, TextureFormat.RGB24, false);
            small.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(target);
            Directory.CreateDirectory("Temp/UIStates");
            File.WriteAllBytes($"Temp/UIStates/{state}.png", small.EncodeToPNG());
            Object.Destroy(shot);
            Object.Destroy(small);
        }
    }
}
