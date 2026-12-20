using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using MistAndEcho.Core;
using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using MistAndEcho.Player;
using MistAndEcho.Rendering;
using MistAndEcho.UI;
using NUnit.Framework;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.Rendering.Universal;
using Selectable = UnityEngine.UI.Selectable;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace MistAndEcho.Tests.PlayMode
{
    public sealed class MenuAndPausePlayModeTests
    {
        private const string SandboxScenePath = "Assets/_Game/Scenes/Sandbox_Test.unity";
        private const string MainMenuScenePath = "Assets/_Game/Scenes/MainMenu.unity";
        private const string MainMenuPrefabPath = "Assets/_Game/Prefabs/UI/PF_MainMenuUI.prefab";
        private const string PauseMenuPrefabPath = "Assets/_Game/Prefabs/UI/PF_PauseMenuUI.prefab";
        private const string OverlayEventPath = "Assets/_Game/ScriptableObjects/Events/OnUIOverlayToggled.asset";
        private const string StringTablePath = "Assets/_Game/ScriptableObjects/Localization/LocalizationStrings.asset";

        private readonly List<UnityEngine.Object> _spawned = new List<UnityEngine.Object>();
        private InputTestFixture _inputFixture;
        private string _tempDir;
        private Scene _loadedScene;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.timeScale = 1f;
            UIOverlayGate.ResetAll();
            SettingsManager.ResetStaticState();
            SettingsManager.DeleteSavedPrefs();
            LocalizationService.Reset();

            _inputFixture = new InputTestFixture();
            _inputFixture.Setup();

            _tempDir = Path.Combine(Path.GetTempPath(), "MistAndEcho_PlayMode_Task10_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            UIOverlayGate.ResetAll();
            SettingsManager.ResetStaticState();
            SettingsManager.DeleteSavedPrefs();
            LocalizationService.Reset();

            for (int i = _spawned.Count - 1; i >= 0; i--)
            {
                if (_spawned[i] != null)
                    UnityEngine.Object.Destroy(_spawned[i]);
            }
            _spawned.Clear();

            if (_loadedScene.IsValid() && _loadedScene.isLoaded)
            {
                AsyncOperation unloadOp = SceneManager.UnloadSceneAsync(_loadedScene);
                while (unloadOp != null && !unloadOp.isDone)
                    yield return null;
            }
            _loadedScene = default;

            _inputFixture?.TearDown();

            if (!string.IsNullOrEmpty(_tempDir) && Directory.Exists(_tempDir))
            {
                try { Directory.Delete(_tempDir, true); }
                catch { /* ignore cleanup failure */ }
            }

            yield return null;
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            _spawned.Add(obj);
            return obj;
        }

        [UnityTest]
        public IEnumerator BetaArchive_OpenAndClose_RestoresMenuAndHasBothPlayableScenes()
        {
            yield return LoadScene(MainMenuScenePath);
            var menu = UnityEngine.Object.FindAnyObjectByType<MainMenuUI>();
            var keys = InputSystem.AddDevice<Keyboard>();
            _inputFixture.Press(keys.f4Key);
            yield return null;
            _inputFixture.Release(keys.f4Key);
            yield return null;
            Assert.IsFalse(menu.NewGameButton.IsInteractable());
            Assert.IsTrue(Application.CanStreamedLevelBeLoaded("TASK24_SwingBench"));
            Assert.IsTrue(Application.CanStreamedLevelBeLoaded("TASK30_StationLedgerBench"));
            yield return TapEscape(keys);
            Assert.IsTrue(menu.NewGameButton.IsInteractable());
        }

        private IEnumerator TapEscape(Keyboard keyboard)
        {
            _inputFixture.Press(keyboard.escapeKey);
            yield return null;
            _inputFixture.Release(keyboard.escapeKey);
            yield return null;
        }

        private IEnumerator LoadScene(string scenePath)
        {
            string sceneName = Path.GetFileNameWithoutExtension(scenePath);
#if UNITY_EDITOR
            AsyncOperation op = EditorSceneManager.LoadSceneAsyncInPlayMode(
                scenePath,
                new LoadSceneParameters(LoadSceneMode.Additive));
            while (!op.isDone)
                yield return null;
#else
            yield return SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
#endif
            _loadedScene = SceneManager.GetSceneByName(sceneName);
            if (_loadedScene.IsValid() && _loadedScene.isLoaded)
                SceneManager.SetActiveScene(_loadedScene);

            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator PauseMenu_EscapeTogglesPauseTimeScaleAndCameraInputCleanly()
        {
            yield return LoadScene(SandboxScenePath);

            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            PauseMenuController pause = UnityEngine.Object.FindAnyObjectByType<PauseMenuController>(FindObjectsInactive.Include);
            ThirdPersonCameraController cam = UnityEngine.Object.FindAnyObjectByType<ThirdPersonCameraController>();
            ThirdPersonMover mover = UnityEngine.Object.FindAnyObjectByType<ThirdPersonMover>();

            Assert.IsNotNull(pause, "PauseMenuController must exist in Sandbox_Test via PF_NarrativeHUD.");
            Assert.IsNotNull(cam, "ThirdPersonCameraController must exist in Sandbox_Test.");
            Assert.IsNotNull(mover, "ThirdPersonMover must exist in Sandbox_Test.");

            Assert.IsFalse(pause.IsPaused);
            Assert.AreEqual(1f, Time.timeScale, 0.001f);
            Assert.IsTrue(cam.IsCameraInputEnabled);
            Assert.IsFalse(mover.IsInputPaused);

            // First Escape opens Pause
            yield return TapEscape(keyboard);

            Assert.IsTrue(pause.IsPaused, "Pressing Escape with empty UIOverlayGate must open PauseMenu.");
            Assert.AreEqual(0f, Time.timeScale, 0.001f, "PauseMenu must set Time.timeScale to 0.");
            Assert.IsFalse(cam.IsCameraInputEnabled, "PauseMenu must disable camera input.");
            Assert.IsTrue(mover.IsInputPaused, "PauseMenu must pause player movement.");

            // Unselected buttons in PauseMenu must still render active bright text (not disabled dim grey)
            TMP_Text quitLabel = pause.QuitButton.GetComponentInChildren<TMP_Text>(true);
            Assert.IsNotNull(quitLabel);
            Assert.Greater(quitLabel.color.a, 0.85f, "Active PauseMenu button label must not be dimmed as disabled.");
            Assert.Greater(quitLabel.color.r, 0.70f, "Active PauseMenu button label must use bright HeroSecondary color.");

            // Second Escape closes Pause and restores gameplay cleanly
            yield return TapEscape(keyboard);

            Assert.IsFalse(pause.IsPaused, "Second Escape must close PauseMenu.");
            Assert.AreEqual(1f, Time.timeScale, 0.001f, "Closing PauseMenu must restore Time.timeScale to 1.");
            Assert.IsTrue(cam.IsCameraInputEnabled, "Closing PauseMenu must re-enable camera input.");
            Assert.IsFalse(mover.IsInputPaused, "Closing PauseMenu must resume player movement.");

            // Re-opening Pause a second time must cleanly re-highlight ResumeButton
            yield return TapEscape(keyboard);
            Assert.IsTrue(pause.IsPaused, "Third Escape must re-open PauseMenu.");
            MenuButtonHighlight resumeHighlight = pause.ResumeButton.GetComponent<MenuButtonHighlight>();
            Assert.IsNotNull(resumeHighlight);
            Assert.IsTrue(resumeHighlight.IsVisuallyHighlighted,
                "Re-opening PauseMenu must re-select and visually highlight ResumeButton.");

            yield return TapEscape(keyboard);
            Assert.IsFalse(pause.IsPaused);
            Assert.AreEqual(1f, Time.timeScale, 0.001f);
        }

        [UnityTest]
        public IEnumerator PauseMenu_WhenNoteReaderOpen_EscapeClosesNoteNotPause()
        {
            yield return LoadScene(SandboxScenePath);

            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            PauseMenuController pause = UnityEngine.Object.FindAnyObjectByType<PauseMenuController>(FindObjectsInactive.Include);
            NoteReaderUI noteReader = UnityEngine.Object.FindAnyObjectByType<NoteReaderUI>(FindObjectsInactive.Include);

            Assert.IsNotNull(pause, "PauseMenuController must exist.");
            Assert.IsNotNull(noteReader, "NoteReaderUI must exist.");

            noteReader.SetFadeSpeed(0f);
            noteReader.OpenNote(new NoteData("test_note", "Тестовая записка", "Содержимое записки", "Подпись"));
            yield return null;

            Assert.IsTrue(noteReader.IsOpen, "NoteReaderUI should be open.");
            Assert.IsFalse(pause.IsPaused, "PauseMenu must remain closed while NoteReaderUI is open.");

            // Pressing Escape must close ONLY the Note, NOT open Pause on the same frame
            yield return TapEscape(keyboard);

            Assert.IsFalse(noteReader.IsOpen, "Escape must close NoteReaderUI.");
            Assert.IsFalse(pause.IsPaused, "Escape that closed NoteReaderUI must NOT open PauseMenu in the same frame.");
            Assert.AreEqual(1f, Time.timeScale, 0.001f, "Time.timeScale must stay 1 after closing a note.");

            // Next Escape (with no overlay open) now opens Pause
            yield return TapEscape(keyboard);

            Assert.IsTrue(pause.IsPaused, "Subsequent Escape after note closed must open PauseMenu.");
            Assert.AreEqual(0f, Time.timeScale, 0.001f);

            pause.Resume();
            yield return null;
        }

        [UnityTest]
        public IEnumerator PauseMenu_NestedSettingsPanel_EscapeClosesSettingsOnlyAndKeepsGamePaused()
        {
            yield return LoadScene(SandboxScenePath);

            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            PauseMenuController pause = UnityEngine.Object.FindAnyObjectByType<PauseMenuController>(FindObjectsInactive.Include);
            Assert.IsNotNull(pause);
            Assert.IsNotNull(pause.SettingsPanel);

            pause.TryOpenPause();
            yield return null;
            Assert.IsTrue(pause.IsPaused);
            Assert.AreEqual(0f, Time.timeScale, 0.001f);

            pause.OpenSettings();
            yield return null;
            Assert.IsTrue(pause.IsSettingsOpen, "Settings panel must be open on top of Pause.");

            // Escape closes ONLY Settings, keeping Pause open
            yield return TapEscape(keyboard);

            Assert.IsFalse(pause.IsSettingsOpen, "Escape must close SettingsPanel.");
            Assert.IsTrue(pause.IsPaused, "PauseMenu must remain open when closing SettingsPanel.");
            Assert.AreEqual(0f, Time.timeScale, 0.001f, "Time.timeScale must remain 0 while still paused.");

            // Next Escape closes Pause
            yield return TapEscape(keyboard);

            Assert.IsFalse(pause.IsPaused, "Second Escape must close PauseMenu.");
            Assert.AreEqual(1f, Time.timeScale, 0.001f);
        }

        [UnityTest]
        public IEnumerator SettingsMenu_CameraSensitivityInvertYAndFov_ApplyWithoutCumulativeMultiplication()
        {
            yield return LoadScene(SandboxScenePath);

            PauseMenuController pause = UnityEngine.Object.FindAnyObjectByType<PauseMenuController>(FindObjectsInactive.Include);
            ThirdPersonCameraController cam = UnityEngine.Object.FindAnyObjectByType<ThirdPersonCameraController>();
            Assert.IsNotNull(pause);
            Assert.IsNotNull(cam);

            CinemachineInputAxisController axisController = cam.InputAxisController;
            Assert.IsNotNull(axisController);

            var lookX = axisController.GetController("Look Orbit X");
            var lookY = axisController.GetController("Look Orbit Y");
            Assert.IsNotNull(lookX);
            Assert.IsNotNull(lookY);

            float baseGainX = lookX.Input.Gain;
            float baseGainY = lookY.Input.Gain;
            Assert.Greater(baseGainX, 0f, "Default Look Orbit X gain should be positive.");
            Assert.Less(baseGainY, 0f, "Default Look Orbit Y gain should be negative.");

            pause.TryOpenPause();
            pause.OpenSettings();
            yield return null;

            SettingsMenuUI settingsUi = pause.SettingsPanel;
            Assert.IsNotNull(settingsUi);

            // Set sensitivity to 2.0x via SettingsMenuUI slider
            settingsUi.MouseSensitivitySlider.value = 2.0f;
            yield return null;

            Assert.AreEqual(baseGainX * 2.0f, lookX.Input.Gain, 0.001f, "Look X gain should scale to 2.0x base.");
            Assert.AreEqual(baseGainY * 2.0f, lookY.Input.Gain, 0.001f, "Look Y gain should scale to 2.0x base.");

            // Re-applying 2.0x again must NOT multiply cumulatively to 4.0x
            cam.SetSensitivityMultiplier(2.0f);
            cam.SetSensitivityMultiplier(2.0f);
            Assert.AreEqual(baseGainX * 2.0f, lookX.Input.Gain, 0.001f, "Repeated 2.0x apply must not compound.");
            Assert.AreEqual(baseGainY * 2.0f, lookY.Input.Gain, 0.001f, "Repeated 2.0x apply must not compound.");

            // Toggle Invert Y ON via SettingsMenuUI toggle -> flips Y sign only
            settingsUi.InvertYToggle.isOn = true;
            yield return null;

            Assert.AreEqual(baseGainX * 2.0f, lookX.Input.Gain, 0.001f, "InvertY must not change Look X.");
            Assert.AreEqual(-baseGainY * 2.0f, lookY.Input.Gain, 0.001f, "InvertY=true must invert Look Y sign.");
            Assert.Greater(lookY.Input.Gain, 0f, "Inverted Look Y should now be positive.");

            // Calling SetInvertY(true) again must NOT double-invert
            cam.SetInvertY(true);
            Assert.AreEqual(-baseGainY * 2.0f, lookY.Input.Gain, 0.001f, "Repeated InvertY=true must not double-flip.");

            // Toggle Invert Y OFF -> restores negative Y sign
            settingsUi.InvertYToggle.isOn = false;
            yield return null;
            Assert.AreEqual(baseGainY * 2.0f, lookY.Input.Gain, 0.001f, "InvertY=false must restore original Look Y sign.");

            // Change FOV via SettingsMenuUI slider
            settingsUi.CameraFovSlider.value = 68f;
            yield return null;
            Assert.AreEqual(68f, cam.BaseFov, 0.01f);
            Assert.AreEqual(68f, cam.CinemachineCam.Lens.FieldOfView, 0.01f);

            // Reset defaults restores 1.0x, InvertY=false, FOV=55
            settingsUi.ResetToDefaults();
            yield return null;
            Assert.AreEqual(baseGainX, lookX.Input.Gain, 0.001f);
            Assert.AreEqual(baseGainY, lookY.Input.Gain, 0.001f);
            Assert.AreEqual(55f, cam.CinemachineCam.Lens.FieldOfView, 0.01f);

            pause.Resume();
            yield return null;
        }

        [UnityTest]
        public IEnumerator MainMenu_BeaconAndPerchedCrowMoveOnUnscaledTime()
        {
            yield return LoadScene(MainMenuScenePath);
            var beam = GameObject.Find("Rotating beacon").transform;
            var crow = GameObject.Find("Crow_Silhouette").transform;
            var feet = crow.Find("Feet");
            var head = crow.Find("Head");
            var rotation = beam.rotation;
            var gaze = head.localRotation;
            var anchor = feet.position;
            Assert.AreEqual(LightType.Spot, beam.GetComponent<Light>().type);
            Assert.IsTrue(beam.GetComponent<MeshRenderer>().sharedMaterial.shader.isSupported);
            float previous = Time.timeScale;
            try
            {
                Time.timeScale = 0;
                yield return new WaitForSecondsRealtime(1.2f);
                Assert.Greater(Quaternion.Angle(rotation, beam.rotation), 25);
                Assert.Greater(Quaternion.Angle(gaze, head.localRotation), 1);
                Assert.AreEqual(anchor, feet.position);
            }
            finally
            {
                Time.timeScale = previous;
            }
        }

        [UnityTest]
        public IEnumerator MainMenu_HandlesMissingValidAndCorruptedCheckpointsAndLanguageSwitch()
        {
            yield return LoadScene(MainMenuScenePath);

            MainMenuUI menu = UnityEngine.Object.FindAnyObjectByType<MainMenuUI>();
            Assert.IsNotNull(menu, "MainMenuUI must exist in MainMenu.unity.");

            string loadedScene = null;
            menu.SceneLoadOverride = sceneName => loadedScene = sceneName;

            // 1. Missing checkpoint -> Continue is hidden
            string missingSave = Path.Combine(_tempDir, "no_save.json");
            menu.SetSaveFilePathOverride(missingSave);
            Assert.IsFalse(menu.HasValidCheckpoint);
            Assert.IsFalse(menu.ContinueButton.gameObject.activeSelf, "Continue button must be hidden when no save exists.");

            // New Game starts immediately without confirmation when no save exists
            menu.OnNewGameClicked();
            Assert.AreEqual("Zone_01_Shore", loadedScene);
            loadedScene = null;

            // 2. Corrupted checkpoint -> Continue is hidden, no crash
            string corruptSave = Path.Combine(_tempDir, "corrupt_save.json");
            File.WriteAllText(corruptSave, "{{CORRUPTED_DATA");
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("CheckpointSaveProbe"));
            menu.SetSaveFilePathOverride(corruptSave);
            Assert.IsFalse(menu.HasValidCheckpoint);
            Assert.IsFalse(menu.ContinueButton.gameObject.activeSelf, "Continue must be hidden for corrupted checkpoint.");

            // A syntactically valid file with an unknown destination must not enable a dead Continue.
            File.WriteAllText(corruptSave, "{\"currentScene\":\"Nowhere\"}");
            menu.RefreshSaveState();
            Assert.IsFalse(menu.HasValidCheckpoint);
            menu.OnContinueClicked();
            Assert.IsNull(loadedScene);
            menu.OnNewGameClicked();
            Assert.IsTrue(menu.IsConfirmDialogOpen);
            menu.CancelNewGameConfirmation();
            Assert.AreEqual("{\"currentScene\":\"Nowhere\"}", File.ReadAllText(corruptSave));

            // 3. Valid checkpoint -> Continue is visible and loads checkpoint scene
            string validSave = Path.Combine(_tempDir, "valid_save.json");
            File.WriteAllText(validSave, "{\"currentScene\":\"Zone_02_House\",\"questStepId\":\"house_arrival\"}");
            menu.SetSaveFilePathOverride(validSave);
            Assert.IsTrue(menu.HasValidCheckpoint);
            Assert.IsTrue(menu.ContinueButton.gameObject.activeSelf, "Continue must be visible when valid checkpoint exists.");

            menu.OnContinueClicked();
            Assert.AreEqual("Zone_02_House", loadedScene);
            loadedScene = null;

            // 4. New Game with valid checkpoint -> opens confirmation; Cancel preserves save file
            menu.OnNewGameClicked();
            Assert.IsTrue(menu.IsConfirmDialogOpen, "New Game must ask for confirmation when checkpoint exists.");
            Assert.IsNull(loadedScene, "Scene must not load before confirming overwrite.");

            menu.CancelNewGameConfirmation();
            Assert.IsFalse(menu.IsConfirmDialogOpen);
            Assert.IsTrue(File.Exists(validSave), "Canceling New Game must preserve existing checkpoint file.");
            Assert.IsNull(loadedScene);

            // Confirming New Game deletes the checkpoint and starts the cutscene.
            menu.OnNewGameClicked();
            menu.ConfirmNewGameOverwrite();
            Assert.IsFalse(File.Exists(validSave), "Confirming New Game must clear previous checkpoint.");
            Assert.AreEqual("Zone_01_Shore", loadedScene);

            // 5. Corner quick language toggle switches RU <-> EN and translates menu labels live
            SettingsManager.SetLanguage("ru", saveToPrefs: false);
            yield return null;
            TMP_Text newGameLabel = menu.NewGameButton.GetComponentInChildren<TMP_Text>(true);
            Assert.AreEqual("Новая игра", newGameLabel.text);
            Assert.AreEqual("RU", menu.QuickLanguageLabel.text);

            menu.ToggleLanguageQuick();
            yield return null;
            Assert.AreEqual("en", LocalizationService.CurrentLanguage);
            Assert.AreEqual("New Game", newGameLabel.text);
            Assert.AreEqual("EN", menu.QuickLanguageLabel.text);
        }

        [UnityTest]
        public IEnumerator MainMenuScene_LoadsWithArtBibleFogValidLayoutAndSingleInputSystemEventSystem()
        {
            yield return LoadScene(MainMenuScenePath);

            // Art Bible atmosphere checks
            Assert.IsTrue(RenderSettings.fog, "MainMenu.unity must have fog enabled.");
            Assert.AreEqual(FogMode.ExponentialSquared, RenderSettings.fogMode);
            Assert.AreEqual(Palette.FogMist, RenderSettings.fogColor);
            Assert.IsNotNull(RenderSettings.skybox, "MainMenu.unity must have M_OvercastSkybox assigned.");
            Assert.AreEqual("MistAndEcho/OvercastGradientSkybox", RenderSettings.skybox.shader.name);

            foreach (MeshRenderer mr in UnityEngine.Object.FindObjectsByType<MeshRenderer>())
            {
                Assert.IsNotNull(mr.sharedMaterial, $"Renderer '{mr.name}' has null material.");
                Assert.IsFalse(mr.sharedMaterial.name.Contains("Default-Material"),
                    $"Renderer '{mr.name}' in MainMenu.unity uses forbidden Default-Material.");
            }

            // Single EventSystem with New Input System module
            EventSystem[] eventSystems = UnityEngine.Object.FindObjectsByType<EventSystem>();
            Assert.AreEqual(1, eventSystems.Length, "MainMenu.unity must have exactly one EventSystem.");
            Assert.IsNotNull(eventSystems[0].GetComponent<InputSystemUIInputModule>(),
                "EventSystem must use InputSystemUIInputModule.");

            // Exactly one active PointLight (the swaying lantern's light; no stacked duplicates)
            int activePointLights = 0;
            foreach (Light light in UnityEngine.Object.FindObjectsByType<Light>())
            {
                if (light.type == LightType.Point && light.isActiveAndEnabled)
                    activePointLights++;
            }
            Assert.AreEqual(1, activePointLights, "MainMenu.unity must have exactly 1 active lantern PointLight.");

            // Layout check after Canvas.ForceUpdateCanvases()
            Canvas.ForceUpdateCanvases();
            MainMenuUI menu = UnityEngine.Object.FindAnyObjectByType<MainMenuUI>();
            Assert.IsNotNull(menu);

            // TitleText must stay on 1 line and not overlap SubtitleText
            TMP_Text titleText = menu.transform.Find("MainMenuContent/LeftMenuColumn/TitleText")?.GetComponent<TMP_Text>();
            TMP_Text subtitleText = menu.transform.Find("MainMenuContent/LeftMenuColumn/SubtitleText")?.GetComponent<TMP_Text>();
            Assert.IsNotNull(titleText, "TitleText must exist in PF_MainMenuUI.");
            Assert.IsNotNull(subtitleText, "SubtitleText must exist in PF_MainMenuUI.");
            titleText.ForceMeshUpdate(true, true);
            Assert.AreEqual(1, titleText.textInfo.lineCount, "MIST & ECHO title must render on a single line without wrapping.");
            Assert.Greater(titleText.rectTransform.rect.width, titleText.preferredWidth,
                "TitleText container must be wider than MIST & ECHO preferredWidth.");

            // Dynamic AccentVerticalDivider must resize cleanly between 3 and 4 visible buttons
            RectTransform dividerRect = menu.transform.Find("MainMenuContent/LeftMenuColumn/MenuButtonsGroup/AccentVerticalDivider")?.GetComponent<RectTransform>();
            Assert.IsNotNull(dividerRect, "AccentVerticalDivider must exist inside MenuButtonsGroup.");
            menu.ContinueButton.gameObject.SetActive(false);
            Canvas.ForceUpdateCanvases();
            float heightWithoutContinue = dividerRect.rect.height;
            menu.ContinueButton.gameObject.SetActive(true);
            Canvas.ForceUpdateCanvases();
            float heightWithContinue = dividerRect.rect.height;
            Assert.Greater(heightWithContinue, heightWithoutContinue + 40f,
                "AccentVerticalDivider must automatically expand when Continue button is shown.");

            RectTransform newGameRect = menu.NewGameButton.GetComponent<RectTransform>();
            Assert.Greater(newGameRect.rect.width, 100f, "NewGameButton width must be positive.");
            Assert.Greater(newGameRect.rect.height, 40f, "NewGameButton height must be positive.");

            RectTransform langBtnRect = menu.QuickLanguageButton.GetComponent<RectTransform>();
            Assert.Greater(langBtnRect.rect.width, 60f, "QuickLanguageButton width must not collapse.");
            Assert.Greater(langBtnRect.rect.height, 30f, "QuickLanguageButton height must not collapse to 0.");

            menu.OpenSettings();
            yield return null;
            Canvas.ForceUpdateCanvases();

            RectTransform masterRect = menu.SettingsPanel.MasterVolumeSlider.GetComponent<RectTransform>();
            Assert.Greater(masterRect.rect.width, 80f, "Settings slider width must be positive after layout.");
            Assert.Greater(masterRect.rect.height, 10f, "Settings slider height must be positive after layout.");

            menu.SettingsPanel.Close();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Settings_AllControlsReachableAndLabelsFitBothLanguages()
        {
            yield return LoadScene(MainMenuScenePath);
            var menu = UnityEngine.Object.FindAnyObjectByType<MainMenuUI>();
            ExecuteEvents.Execute(menu.SettingsButton.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerEnterHandler);
            Assert.AreSame(menu.SettingsButton.gameObject, EventSystem.current.currentSelectedGameObject);
            menu.SettingsButton.onClick.Invoke();
            yield return null;
            var panel = menu.SettingsPanel;
            Assert.AreSame(panel.MasterVolumeSlider.gameObject, EventSystem.current.currentSelectedGameObject);

            foreach (string language in new[] { "ru", "en" })
            {
                SettingsManager.SetLanguage(language, saveToPrefs: false);
                yield return null;
                Canvas.ForceUpdateCanvases();
                var reachable = new HashSet<Selectable>();
                var pending = new Queue<Selectable>();
                pending.Enqueue(panel.MasterVolumeSlider);
                while (pending.Count > 0)
                {
                    var current = pending.Dequeue();
                    if (!current || !reachable.Add(current))
                        continue;
                    Assert.IsTrue(current.transform.IsChildOf(panel.transform), current.name);
                    pending.Enqueue(current.FindSelectableOnDown());
                    pending.Enqueue(current.FindSelectableOnUp());
                    pending.Enqueue(current.FindSelectableOnLeft());
                    pending.Enqueue(current.FindSelectableOnRight());
                }
                foreach (var control in panel.GetComponentsInChildren<Selectable>())
                    Assert.IsTrue(reachable.Contains(control), $"{control.transform.parent.name}/{control.name}");
                foreach (var text in panel.GetComponentsInChildren<TMP_Text>())
                {
                    text.ForceMeshUpdate();
                    Assert.IsFalse(text.isTextOverflowing || text.isTextTruncated, text.text);
                    Assert.AreEqual(1, text.textInfo.lineCount, text.text);
                }
                var cameraBob = panel.CameraBobToggle.transform.parent.Find("Label").GetComponent<TMP_Text>();
                Assert.AreEqual(language == "ru" ? "Покачивание камеры" : "Camera Bob", cameraBob.text);
            }
            panel.Close();
            Assert.AreSame(menu.SettingsButton.gameObject, EventSystem.current.currentSelectedGameObject);
        }

        [UnityTest]
        public IEnumerator Graphics_ButtonsChangeActivePipelineAndPreserveVSyncAndRetroAcrossReload()
        {
            yield return LoadScene(MainMenuScenePath);
            var menu = UnityEngine.Object.FindAnyObjectByType<MainMenuUI>();
            menu.OpenSettings();
            SettingsMenuUI panel = menu.SettingsPanel;
            panel.ResetDefaultsButton.onClick.Invoke();
            panel.VSyncToggle.isOn = false;
            yield return null;

            void Check(int level, float scale, int distance, int cascades, int resolution, PixelationPreset retro)
            {
                var active = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
                Assert.IsNotNull(active);
                Assert.AreEqual(level, SettingsManager.Current.qualityLevel);
                Assert.AreEqual(level, SettingsManager.LoadFromPrefs().qualityLevel);
                Assert.AreEqual(scale, active.renderScale, 0.001f);
                Assert.AreEqual(distance, active.shadowDistance);
                Assert.AreEqual(cascades, active.shadowCascadeCount);
                Assert.AreEqual(resolution, active.mainLightShadowmapResolution);
                Assert.AreEqual(0, QualitySettings.vSyncCount);
                Assert.AreEqual(retro, PixelationRuntimeSettings.Preset);
            }

            Check(1, 1f, 55, 2, 2048, PixelationPreset.Retro360p);
            panel.QualityNextButton.onClick.Invoke();
            yield return null;
            Check(2, 1.25f, 80, 4, 4096, PixelationPreset.Retro360p);
            panel.QualityNextButton.onClick.Invoke();
            yield return null;
            Check(0, 0.7f, 24, 1, 1024, PixelationPreset.Retro270p);
            panel.PixelationToggle.isOn = false;
            panel.QualityPrevButton.onClick.Invoke();
            panel.ApplyBackButton.onClick.Invoke();
            SettingsManager.ResetStaticState();
            SettingsManager.LoadAndApplyAll();
            yield return null;
            Check(2, 1.25f, 80, 4, 4096, PixelationPreset.Off);
            SettingsManager.ResetToDefaults();
        }

        [UnityTest]
        public IEnumerator MainMenu_WithSavedEnglishLanguageBeforeSceneLoad_RendersEnglishImmediately()
        {
            PlayerPrefs.SetString(LocalizationService.LanguagePrefKey, "en");
            PlayerPrefs.Save();
            SettingsManager.LoadAndApplyAll(applyGraphics: false);
            Assert.AreEqual("en", LocalizationService.CurrentLanguage);

            yield return LoadScene(MainMenuScenePath);

            MainMenuUI menu = UnityEngine.Object.FindAnyObjectByType<MainMenuUI>();
            Assert.IsNotNull(menu);
            TMP_Text newGameLabel = menu.NewGameButton.GetComponentInChildren<TMP_Text>(true);
            Assert.AreEqual("New Game", newGameLabel.text,
                "MainMenuUI must render English labels immediately when 'en' was saved before scene load.");
            Assert.AreEqual("EN", menu.QuickLanguageLabel.text);
        }

        [UnityTest]
        public IEnumerator SettingsMenu_OpenAndCloseWithoutResolutionChange_PreservesDefaultResolutionPrefAndInvariantFormat()
        {
            yield return LoadScene(MainMenuScenePath);

            MainMenuUI menu = UnityEngine.Object.FindAnyObjectByType<MainMenuUI>();
            Assert.IsNotNull(menu);
            Assert.AreEqual(-1, SettingsManager.Current.resolutionIndex);

            menu.OpenSettings();
            yield return null;

            TMP_Text sensText = menu.SettingsPanel.transform
                .Find("SettingsOverlayRoot/SettingsCard/ColumnsContainer/LeftColumn/SensitivityRow/ValueText")
                ?.GetComponent<TMP_Text>();
            Assert.IsNotNull(sensText);
            Assert.AreEqual("1.0x", sensText.text, "Sensitivity display must use invariant dot decimal formatting.");

            menu.SettingsPanel.Close();
            yield return null;

            Assert.AreEqual(-1, SettingsManager.LoadFromPrefs().resolutionIndex,
                "Opening and closing Settings without changing resolution must keep default resolutionIndex == -1.");
        }
    }
}
