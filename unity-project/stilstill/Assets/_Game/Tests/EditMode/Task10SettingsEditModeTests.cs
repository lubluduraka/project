using System;
using System.IO;
using System.Linq;
using MistAndEcho.Localization;
using MistAndEcho.Rendering;
using MistAndEcho.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace MistAndEcho.Tests.EditMode
{
    public sealed class Task10SettingsEditModeTests
    {
        private string _tempDir;
        private PixelationPreset _savedPixelPreset;

        [SetUp]
        public void SetUp()
        {
            _savedPixelPreset = PixelationRuntimeSettings.Preset;
            SettingsManager.ResetStaticState();
            SettingsManager.DeleteSavedPrefs();
            LocalizationService.Reset();

            _tempDir = Path.Combine(Path.GetTempPath(), "MistAndEcho_Task10_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
        }

        [TearDown]
        public void TearDown()
        {
            SettingsManager.ResetStaticState();
            SettingsManager.DeleteSavedPrefs();
            LocalizationService.Reset();
            PixelationRuntimeSettings.SetPreset(_savedPixelPreset, saveToPrefs: false);

            if (!string.IsNullOrEmpty(_tempDir) && Directory.Exists(_tempDir))
            {
                try { Directory.Delete(_tempDir, true); }
                catch { /* ignore temp cleanup failure */ }
            }
        }

        [Test]
        public void GameSettingsData_DefaultsAndClamping_EnforceSafeBounds()
        {
            GameSettingsData defaults = GameSettingsData.CreateDefault();
            Assert.AreEqual(0.85f, defaults.masterVolume, 0.001f);
            Assert.AreEqual(0.75f, defaults.musicVolume, 0.001f);
            Assert.AreEqual(0.85f, defaults.sfxVolume, 0.001f);
            Assert.AreEqual(1.0f, defaults.mouseSensitivity, 0.001f);
            Assert.IsFalse(defaults.invertY);
            Assert.AreEqual(55f, defaults.cameraFov, 0.001f);
            Assert.AreEqual("ru", defaults.languageCode);
            Assert.IsTrue(defaults.vSyncEnabled);

            GameSettingsData dirty = new GameSettingsData
            {
                masterVolume = -5f,
                musicVolume = 99f,
                sfxVolume = float.NaN,
                mouseSensitivity = 0.001f,
                invertY = true,
                cameraFov = float.PositiveInfinity,
                languageCode = "DE",
                fullscreenMode = (DisplayWindowMode)999,
                resolutionIndex = -50,
                vSyncEnabled = false,
                qualityLevel = 42,
                pixelationEnabled = false
            };

            GameSettingsData clamped = dirty.Clamped();
            Assert.AreEqual(0f, clamped.masterVolume, 0.001f);
            Assert.AreEqual(1f, clamped.musicVolume, 0.001f);
            Assert.AreEqual(GameSettingsData.DefaultSfxVolume, clamped.sfxVolume, 0.001f);
            Assert.AreEqual(GameSettingsData.MinMouseSensitivity, clamped.mouseSensitivity, 0.001f);
            Assert.AreEqual(GameSettingsData.DefaultCameraFov, clamped.cameraFov, 0.001f);
            Assert.AreEqual("ru", clamped.languageCode);
            Assert.AreEqual(DisplayWindowMode.Borderless, clamped.fullscreenMode);
            Assert.AreEqual(-1, clamped.resolutionIndex);
            Assert.AreEqual(GameSettingsData.MaxQualityLevel, clamped.qualityLevel);
        }

        [Test]
        public void SettingsManager_LinearToDecibels_NeverReturnsNegativeInfinityOrNaN()
        {
            float zeroDb = SettingsManager.LinearToDecibels(0f);
            float negDb = SettingsManager.LinearToDecibels(-2f);
            float nanDb = SettingsManager.LinearToDecibels(float.NaN);
            float fullDb = SettingsManager.LinearToDecibels(1f);
            float halfDb = SettingsManager.LinearToDecibels(0.5f);

            Assert.IsFalse(float.IsInfinity(zeroDb), "0 volume must not return -Infinity dB.");
            Assert.IsFalse(float.IsNaN(zeroDb), "0 volume must not return NaN dB.");
            Assert.AreEqual(-80f, zeroDb, 0.01f);
            Assert.AreEqual(-80f, negDb, 0.01f);
            Assert.AreEqual(-80f, nanDb, 0.01f);
            Assert.AreEqual(0f, fullDb, 0.01f);
            Assert.AreEqual(-6.02f, halfDb, 0.05f);
        }

        [Test]
        public void SettingsManager_SaveLoadAndReset_PersistAcrossPrefsCleanly()
        {
            GameSettingsData custom = new GameSettingsData
            {
                masterVolume = 0.42f,
                musicVolume = 0.31f,
                sfxVolume = 0.64f,
                mouseSensitivity = 2.15f,
                invertY = true,
                cameraFov = 68f,
                languageCode = "en",
                fullscreenMode = DisplayWindowMode.Windowed,
                resolutionIndex = 1,
                vSyncEnabled = false,
                qualityLevel = 2,
                pixelationEnabled = false
            };

            SettingsManager.ApplySettings(custom, saveToPrefs: true, applyGraphics: false);
            Assert.AreEqual(0.42f, AudioListener.volume, 0.001f);

            // Simulate domain reload / restart
            SettingsManager.ResetStaticState();
            SettingsManager.LoadAndApplyAll(applyGraphics: false);
            GameSettingsData reloaded = SettingsManager.Current;

            Assert.AreEqual(custom.masterVolume, reloaded.masterVolume, 0.001f);
            Assert.AreEqual(custom.musicVolume, reloaded.musicVolume, 0.001f);
            Assert.AreEqual(custom.sfxVolume, reloaded.sfxVolume, 0.001f);
            Assert.AreEqual(custom.mouseSensitivity, reloaded.mouseSensitivity, 0.001f);
            Assert.AreEqual(custom.invertY, reloaded.invertY);
            Assert.AreEqual(custom.cameraFov, reloaded.cameraFov, 0.001f);
            Assert.AreEqual("en", reloaded.languageCode);
            Assert.AreEqual("en", LocalizationService.CurrentLanguage);
            Assert.AreEqual(DisplayWindowMode.Windowed, reloaded.fullscreenMode);
            Assert.AreEqual(1, reloaded.resolutionIndex);
            Assert.IsFalse(reloaded.vSyncEnabled);
            Assert.AreEqual(2, reloaded.qualityLevel);
            Assert.IsFalse(reloaded.pixelationEnabled);

            // Reset to defaults
            GameSettingsData reset = SettingsManager.ResetToDefaults(saveToPrefs: true, applyGraphics: false);
            GameSettingsData defaults = GameSettingsData.CreateDefault();
            Assert.AreEqual(defaults, reset);
            Assert.AreEqual("ru", LocalizationService.CurrentLanguage);
        }

        [Test]
        public void SettingsManager_SetLanguage_SyncsLocalizationServiceAndFiresEvents()
        {
            int settingsEvents = 0;
            int languageEvents = 0;
            SettingsManager.SettingsChanged += _ => settingsEvents++;
            LocalizationService.LanguageChanged += _ => languageEvents++;

            SettingsManager.SetLanguage("en", saveToPrefs: true);
            Assert.AreEqual("en", SettingsManager.Current.languageCode);
            Assert.AreEqual("en", LocalizationService.CurrentLanguage);
            Assert.AreEqual(1, settingsEvents);
            Assert.AreEqual(1, languageEvents);

            SettingsManager.SetLanguage("ru", saveToPrefs: true);
            Assert.AreEqual("ru", SettingsManager.Current.languageCode);
            Assert.AreEqual("ru", LocalizationService.CurrentLanguage);
            Assert.AreEqual(2, settingsEvents);
            Assert.AreEqual(2, languageEvents);
        }

        [Test]
        public void CheckpointSaveProbe_HandlesMissingValidAndCorruptedFiles()
        {
            string missingPath = Path.Combine(_tempDir, "missing.json");
            Assert.IsFalse(CheckpointSaveProbe.TryReadValidCheckpoint(out _, missingPath));

            string validPath = Path.Combine(_tempDir, "valid.json");
            File.WriteAllText(validPath, "{\"currentScene\":\"Zone_01_Shore\",\"questStepId\":\"shore_intro\"}");
            Assert.IsTrue(CheckpointSaveProbe.TryReadValidCheckpoint(out CheckpointSaveProbe.CheckpointInfo info, validPath));
            Assert.AreEqual("Zone_01_Shore", info.SceneName);
            Assert.AreEqual("shore_intro", info.QuestStepId);

            string corruptedPath = Path.Combine(_tempDir, "corrupted.json");
            File.WriteAllText(corruptedPath, "{not valid json!!!");
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("CheckpointSaveProbe"));
            Assert.IsFalse(CheckpointSaveProbe.TryReadValidCheckpoint(out _, corruptedPath));

            string emptyScenePath = Path.Combine(_tempDir, "empty_scene.json");
            File.WriteAllText(emptyScenePath, "{\"currentScene\":\"\"}");
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("CheckpointSaveProbe"));
            Assert.IsFalse(CheckpointSaveProbe.TryReadValidCheckpoint(out _, emptyScenePath));
        }

        [Test]
        public void Task10Assets_PrefabsLocalizationAndMainMenuScene_AreValid()
        {
            LocalizedStringTableSO stringTable = AssetDatabase.LoadAssetAtPath<LocalizedStringTableSO>(
                "Assets/_Game/ScriptableObjects/Localization/LocalizationStrings.asset");
            Assert.IsNotNull(stringTable, "LocalizationStrings.asset must exist.");

            string[] requiredKeys =
            {
                "menu.title", "menu.subtitle", "menu.continue", "menu.new_game", "menu.settings", "menu.quit",
                "menu.confirm_new_game.title", "menu.confirm_new_game.body", "menu.confirm_yes", "menu.confirm_no",
                "pause.title", "pause.resume", "pause.settings", "pause.restart", "pause.main_menu", "pause.quit",
                "pause.hint", "pause.confirm_restart.title", "pause.confirm_restart.body",
                "pause.confirm_menu.title", "pause.confirm_menu.body",
                "settings.title", "settings.audio.master", "settings.audio.music", "settings.audio.sfx",
                "settings.controls.sensitivity", "settings.controls.fov", "settings.controls.invert_y",
                "settings.controls.camera_bob", "settings.graphics.details",
                "settings.quality.low", "settings.quality.medium", "settings.quality.high",
                "settings.language.label", "settings.graphics.window_mode", "settings.graphics.resolution",
                "settings.graphics.vsync", "settings.graphics.quality", "settings.graphics.pixelation",
                "settings.reset", "settings.apply_back"
            };

            foreach (string key in requiredKeys)
            {
                // TryGet may return a fallback translation even if one locale is missing.
                var entry = stringTable.Entries.Single(item => item.key == key);
                Assert.IsTrue(entry.translations.Exists(t => t.languageCode == "ru" && !string.IsNullOrWhiteSpace(t.value)), key);
                Assert.IsTrue(entry.translations.Exists(t => t.languageCode == "en" && !string.IsNullOrWhiteSpace(t.value)), key);
            }

            GameObject settingsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/UI/PF_SettingsPanel.prefab");
            GameObject pausePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/UI/PF_PauseMenuUI.prefab");
            GameObject mainMenuPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/UI/PF_MainMenuUI.prefab");
            GameObject hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/UI/PF_NarrativeHUD.prefab");

            Assert.IsNotNull(settingsPrefab, "PF_SettingsPanel.prefab must exist.");
            Assert.IsNotNull(pausePrefab, "PF_PauseMenuUI.prefab must exist.");
            Assert.IsNotNull(mainMenuPrefab, "PF_MainMenuUI.prefab must exist.");
            Assert.IsNotNull(hudPrefab, "PF_NarrativeHUD.prefab must exist.");

            SettingsMenuUI settingsUi = settingsPrefab.GetComponent<SettingsMenuUI>();
            Assert.IsNotNull(settingsUi);
            Assert.IsNotNull(settingsUi.MasterVolumeSlider);
            Assert.IsNotNull(settingsUi.MouseSensitivitySlider);
            Assert.IsNotNull(settingsUi.InvertYToggle);
            Assert.IsNotNull(settingsUi.CameraFovSlider);
            Assert.IsNotNull(settingsUi.QualityPrevButton);
            Assert.IsNotNull(settingsUi.QualityNextButton);
            Assert.IsNotNull(settingsUi.PixelationToggle);
            Assert.IsNotNull(settingsUi.VSyncToggle);
            Assert.IsNotNull(settingsUi.ResetDefaultsButton);
            Assert.IsNotNull(settingsUi.ApplyBackButton);

            PauseMenuController pauseUi = pausePrefab.GetComponent<PauseMenuController>();
            Assert.IsNotNull(pauseUi);
            Assert.IsNotNull(pauseUi.ResumeButton);
            Assert.IsNotNull(pauseUi.SettingsPanel);

            MainMenuUI mainMenuUi = mainMenuPrefab.GetComponent<MainMenuUI>();
            Assert.IsNotNull(mainMenuUi);
            Assert.IsNotNull(mainMenuUi.ContinueButton);
            Assert.IsNotNull(mainMenuUi.NewGameButton);
            Assert.IsNotNull(mainMenuUi.SettingsPanel);
            Assert.IsNotNull(mainMenuUi.QuickLanguageButton);

            Assert.IsNotNull(hudPrefab.GetComponentInChildren<PauseMenuController>(true),
                "PF_NarrativeHUD.prefab must include nested PF_PauseMenuUI.");

            Assert.IsTrue(File.Exists(Path.GetFullPath("Assets/_Game/Scenes/MainMenu.unity")),
                "MainMenu.unity must exist.");
            Assert.Greater(EditorBuildSettings.scenes.Length, 0, "Build Settings must have at least one scene.");
            Assert.AreEqual("Assets/_Game/Scenes/MainMenu.unity", EditorBuildSettings.scenes[0].path,
                "MainMenu.unity must be the first scene in Build Settings.");
            Assert.IsTrue(EditorBuildSettings.scenes[0].enabled, "MainMenu.unity must be enabled in Build Settings.");
        }

        [Test]
        public void Task10Prefabs_ColorTintSelectablesUseWhiteTargetGraphic_AndTogglesHaveHitArea()
        {
            string[] prefabPaths =
            {
                "Assets/_Game/Prefabs/UI/PF_SettingsPanel.prefab",
                "Assets/_Game/Prefabs/UI/PF_PauseMenuUI.prefab",
                "Assets/_Game/Prefabs/UI/PF_MainMenuUI.prefab"
            };

            foreach (string path in prefabPaths)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(prefab, $"Missing prefab at '{path}'.");

                UnityEngine.UI.Selectable[] selectables = prefab.GetComponentsInChildren<UnityEngine.UI.Selectable>(true);
                Assert.Greater(selectables.Length, 0, $"Prefab '{path}' must contain selectable controls.");

                foreach (UnityEngine.UI.Selectable sel in selectables)
                {
                    if (sel.transition == UnityEngine.UI.Selectable.Transition.ColorTint && sel.targetGraphic != null)
                    {
                        Color c = sel.targetGraphic.color;
                        Assert.AreEqual(1f, c.r, 0.01f, $"ColorTint targetGraphic on '{path}/{sel.name}' must be white to avoid squaring dark palette colors.");
                        Assert.AreEqual(1f, c.g, 0.01f, $"ColorTint targetGraphic on '{path}/{sel.name}' must be white to avoid squaring dark palette colors.");
                        Assert.AreEqual(1f, c.b, 0.01f, $"ColorTint targetGraphic on '{path}/{sel.name}' must be white to avoid squaring dark palette colors.");
                    }
                }
            }

            GameObject settingsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/UI/PF_SettingsPanel.prefab");
            UnityEngine.UI.Toggle[] toggles = settingsPrefab.GetComponentsInChildren<UnityEngine.UI.Toggle>(true);
            Assert.GreaterOrEqual(toggles.Length, 3, "PF_SettingsPanel must have at least 3 Toggle controls.");
            foreach (UnityEngine.UI.Toggle toggle in toggles)
            {
                UnityEngine.UI.Graphic hitGraphic = toggle.GetComponent<UnityEngine.UI.Graphic>();
                Assert.IsNotNull(hitGraphic, $"Toggle '{toggle.name}' should have a raycastable root Graphic covering its label and box.");
                Assert.IsTrue(hitGraphic.raycastTarget, $"Toggle '{toggle.name}' root Graphic must be a raycast target.");
            }
        }

        [Test]
        public void SettingsManager_PixelationToggle_SyncsPixelationRuntimeSettings()
        {
            PixelationRuntimeSettings.SetPreset(PixelationPreset.Retro270p, saveToPrefs: false);
            Assert.IsTrue(PixelationRuntimeSettings.IsEnabled);

            GameSettingsData data = GameSettingsData.CreateDefault();
            data.pixelationEnabled = false;
            SettingsManager.ApplySettings(data, saveToPrefs: false, applyGraphics: false);

            Assert.IsFalse(PixelationRuntimeSettings.IsEnabled);
            Assert.AreEqual(PixelationPreset.Off, PixelationRuntimeSettings.Preset);

            data.pixelationEnabled = true;
            SettingsManager.ApplySettings(data, saveToPrefs: false, applyGraphics: true);

            Assert.IsTrue(PixelationRuntimeSettings.IsEnabled);
            Assert.AreNotEqual(PixelationPreset.Off, PixelationRuntimeSettings.Preset);
        }
    }
}
