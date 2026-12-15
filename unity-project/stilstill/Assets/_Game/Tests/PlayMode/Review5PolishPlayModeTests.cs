#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using MistAndEcho.Audio;
using MistAndEcho.Core;
using MistAndEcho.Evidence;
using MistAndEcho.Interaction;
using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using MistAndEcho.Player;
using MistAndEcho.PlayerVisuals;
using MistAndEcho.Puzzles;
using MistAndEcho.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MistAndEcho.Tests.PlayMode
{
    public sealed class Review5PolishPlayModeTests
    {
        private const string SandboxScenePath = "Assets/_Game/Scenes/Sandbox_Test.unity";
        private const string OverlayEventPath = "Assets/_Game/ScriptableObjects/Events/OnUIOverlayToggled.asset";
        private const string ObjectivePrefabPath = "Assets/_Game/Prefabs/UI/PF_QuestObjectiveUI.prefab";

        private readonly InputTestFixture input = new();
        private Keyboard keyboard;
        private Scene sandbox;
        private string tempDir;
        private string defaultSavePath;
        private bool hadDefaultSave;
        private string defaultSaveBackup;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.timeScale = 1f;
            UIOverlayGate.ResetAll();
            SettingsManager.ResetStaticState();
            SettingsManager.DeleteSavedPrefs();
            LocalizationService.Reset();
            defaultSavePath = CheckpointSaveProbe.GetDefaultSavePath();
            hadDefaultSave = File.Exists(defaultSavePath);
            defaultSaveBackup = hadDefaultSave ? File.ReadAllText(defaultSavePath) : null;
            input.Setup();
            keyboard = InputSystem.AddDevice<Keyboard>();
            tempDir = Path.Combine(Path.GetTempPath(), "Review5_PlayMode_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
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

            if (sandbox.isLoaded)
                yield return SceneManager.UnloadSceneAsync(sandbox);

            input.TearDown();
            if (!string.IsNullOrEmpty(defaultSavePath))
            {
                if (hadDefaultSave)
                    File.WriteAllText(defaultSavePath, defaultSaveBackup);
                else if (File.Exists(defaultSavePath))
                    File.Delete(defaultSavePath);
            }
            if (!string.IsNullOrEmpty(tempDir) && Directory.Exists(tempDir))
            {
                try { Directory.Delete(tempDir, true); }
                catch { /* ignore temp cleanup */ }
            }
        }

        private IEnumerator LoadSandbox()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                SandboxScenePath,
                new LoadSceneParameters(LoadSceneMode.Additive));
            sandbox = SceneManager.GetSceneByName("Sandbox_Test");
            SceneManager.SetActiveScene(sandbox);
            yield return null;
            yield return null;
        }

        private IEnumerator Tap(params Key[] keys)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        [UnityTest]
        public IEnumerator CipherBoxUI_PreservesCodeAcrossCloseAcceptsDigitKeysAndShakesOnError()
        {
            yield return LoadSandbox();

            var player = Object.FindAnyObjectByType<ThirdPersonMover>();
            var box = Object.FindAnyObjectByType<CipherBoxPuzzle>();
            var boxUi = Object.FindAnyObjectByType<CipherBoxUI>(FindObjectsInactive.Include);
            Assert.IsNotNull(player);
            Assert.IsNotNull(box);
            Assert.IsNotNull(boxUi);

            box.Interact(new PlayerContext(player.gameObject, null, null));
            yield return null;
            Assert.IsTrue(boxUi.IsOpen);

            // Direct keyboard digit entry (4, 1, 2 -> wrong code "412")
            yield return Tap(Key.Digit4);
            yield return Tap(Key.Digit1);
            yield return Tap(Key.Digit2);
            Assert.AreEqual("412", boxUi.Code);

            // Submit wrong code -> stays open and shakes horizontal frame position
            Vector2 restPos = boxUi.frame.rectTransform.anchoredPosition;
            yield return Tap(Key.Enter);
            Assert.IsTrue(boxUi.IsOpen);
            bool movedDuringShake = !Mathf.Approximately(boxUi.frame.rectTransform.anchoredPosition.x, restPos.x);
            yield return null;
            movedDuringShake |= !Mathf.Approximately(boxUi.frame.rectTransform.anchoredPosition.x, restPos.x);
            Assert.IsTrue(movedDuringShake, "Wrong code should visibly shake the cipher frame.");

            // Close and reopen -> remembers "412" instead of resetting to "000"
            yield return Tap(Key.Escape);
            Assert.IsFalse(boxUi.IsOpen);
            box.Interact(new PlayerContext(player.gameObject, null, null));
            yield return null;
            Assert.IsTrue(boxUi.IsOpen);
            Assert.AreEqual("412", boxUi.Code, "Reopening unsolved cipher box must keep entered digits.");

            // Fix last digit (arrow/left back to index 2 -> Digit7) and solve
            yield return Tap(Key.LeftArrow);
            yield return Tap(Key.Digit7);
            Assert.AreEqual("417", boxUi.Code);
            yield return Tap(Key.Enter);
            Assert.IsFalse(boxUi.IsOpen);
            Assert.IsTrue(box.IsSolved);
        }

        [UnityTest]
        public IEnumerator PauseMenu_RestartZoneAsksConfirmAndDoesNotCrossLoadForeignCheckpoint()
        {
            yield return LoadSandbox();

            PauseMenuController pause = Object.FindAnyObjectByType<PauseMenuController>(FindObjectsInactive.Include);
            Assert.IsNotNull(pause);

            string foreignSave = Path.Combine(tempDir, "foreign_save.json");
            File.WriteAllText(foreignSave, "{\"currentScene\":\"Zone_02_House\",\"questStepId\":\"house.intro\"}");
            pause.SetSaveFilePathOverride(foreignSave);

            string loadedScene = null;
            pause.SceneLoadOverride = s => loadedScene = s;

            Assert.IsTrue(pause.TryOpenPause());
            yield return null;

            pause.RestartZoneButton.onClick.Invoke();
            yield return null;
            Assert.IsTrue(pause.IsMainMenuConfirmOpen, "Clicking Restart Zone must ask confirmation first.");
            Assert.IsTrue(pause.IsConfirmingRestartZone);
            Assert.IsNull(loadedScene);

            pause.ConfirmMainMenuYesButton.onClick.Invoke();
            yield return null;
            Assert.AreEqual("Sandbox_Test", loadedScene,
                "Restart Zone must reload the active scene rather than warping to a foreign checkpoint scene.");
        }

        [UnityTest]
        public IEnumerator SettingsMenu_CameraBobToggleDisablesMotionBobLive()
        {
            yield return LoadSandbox();

            PauseMenuController pause = Object.FindAnyObjectByType<PauseMenuController>(FindObjectsInactive.Include);
            ThirdPersonCameraController cam = Object.FindAnyObjectByType<ThirdPersonCameraController>();
            Assert.IsNotNull(pause);
            Assert.IsNotNull(cam);
            Assert.IsTrue(cam.CameraBobEnabled);

            pause.TryOpenPause();
            pause.OpenSettings();
            yield return null;

            SettingsMenuUI settingsUi = pause.SettingsPanel;
            Assert.IsNotNull(settingsUi.CameraBobToggle, "SettingsMenuUI must expose a cloned CameraBobToggle.");
            Assert.IsTrue(settingsUi.CameraBobToggle.isOn);

            settingsUi.CameraBobToggle.isOn = false;
            yield return null;
            Assert.IsFalse(cam.CameraBobEnabled);
            Assert.IsFalse(SettingsManager.Current.cameraBobEnabled);

            settingsUi.ResetToDefaults();
            yield return null;
            Assert.IsTrue(cam.CameraBobEnabled);
            Assert.IsTrue(settingsUi.CameraBobToggle.isOn);

            pause.Resume();
        }

        private static QuestObjectiveUI LoadObjectivePrefab() =>
            UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(ObjectivePrefabPath).GetComponent<QuestObjectiveUI>();

        private static BoolEventChannelSO LoadOverlayChannel() =>
            UnityEditor.AssetDatabase.LoadAssetAtPath<BoolEventChannelSO>(OverlayEventPath);

        [UnityTest]
        public IEnumerator ShoreWakeUpSequence_SkipsRestoredProgressAndAllowsSoftSkip()
        {
            yield return LoadSandbox();

            var mover = Object.FindAnyObjectByType<ThirdPersonMover>();
            var inventory = mover.GetComponent<EvidenceInventory>();
            var quest = mover.gameObject.AddComponent<QuestManager>();
            quest.overlay = LoadOverlayChannel();
            quest.objectivePrefab = LoadObjectivePrefab();
            quest.pocket = inventory;
            quest.pickups = Array.Empty<EvidencePickupInteractable>();
            quest.anchors = Array.Empty<MemoryAnchor>();
            quest.chapterItems = Array.Empty<EvidenceItemSO>();

            var step0 = ScriptableObject.CreateInstance<QuestStepSO>();
            step0.stepId = "shore.start";
            step0.completedBy = "shore.witness";
            var step1 = ScriptableObject.CreateInstance<QuestStepSO>();
            step1.stepId = "shore.next";
            step1.completedBy = "never";
            quest.steps = new[] { step0, step1 };

            var restored = new GameStateManager { currentScene = "Sandbox_Test" };
            restored.Solve("shore.witness");
            quest.Begin(restored);

            var wakeGo = new GameObject("TestShoreWakeUp");
            SceneManager.MoveGameObjectToScene(wakeGo, sandbox);
            var wake = wakeGo.AddComponent<ShoreWakeUpSequence>();
            yield return null; // Start() sees solved progress -> skips automatically

            Assert.IsFalse(wake.IsPlaying, "ShoreWakeUpSequence must skip replay when progress already exists.");
            Assert.IsFalse(mover.IsSequenceLocked);

            // Manual BeginSequence allows soft skip after minSkipDelay (1.0s)
            wake.BeginSequence();
            Assert.IsTrue(wake.IsPlaying);
            Assert.IsTrue(mover.IsSequenceLocked);
            yield return new WaitForSeconds(1.1f);
            yield return Tap(Key.Space);

            Assert.IsFalse(wake.IsPlaying, "Pressing Space after minSkipDelay must skip wake-up cleanly.");
            Assert.IsFalse(mover.IsSequenceLocked);
        }

        [UnityTest]
        public IEnumerator EndingManager_EscapeCancelsChoiceAndReplayChoiceButtonCreated()
        {
            yield return LoadSandbox();

            var inventory = Object.FindAnyObjectByType<EvidenceInventory>();
            var questGo = new GameObject("TestTowerQuest");
            SceneManager.MoveGameObjectToScene(questGo, sandbox);
            var quest = questGo.AddComponent<QuestManager>();
            quest.overlay = LoadOverlayChannel();
            quest.objectivePrefab = LoadObjectivePrefab();
            quest.pocket = inventory;
            quest.pickups = Array.Empty<EvidencePickupInteractable>();
            quest.anchors = Array.Empty<MemoryAnchor>();
            quest.chapterItems = Array.Empty<EvidenceItemSO>();

            var choiceStep = ScriptableObject.CreateInstance<QuestStepSO>();
            choiceStep.stepId = "tower.choice";
            choiceStep.completedBy = "never";
            quest.steps = new[] { choiceStep };
            quest.Begin(new GameStateManager { currentScene = "Sandbox_Test" });

            var lighter = ScriptableObject.CreateInstance<EvidenceItemSO>();
            lighter.itemId = "ColdLighter";
            var letter = ScriptableObject.CreateInstance<EvidenceItemSO>();
            letter.itemId = "BurnedLetter_Combined";
            var photo = ScriptableObject.CreateInstance<EvidenceItemSO>();
            photo.itemId = "Photo_Ashwick_Full";
            inventory.AddItem(lighter);
            inventory.AddItem(letter);
            inventory.AddItem(photo);

            var canvasGo = new GameObject("TestEndingCanvas", typeof(Canvas));
            SceneManager.MoveGameObjectToScene(canvasGo, sandbox);
            Button MakeButton(string name)
            {
                var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
                go.transform.SetParent(canvasGo.transform, false);
                var lblGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
                lblGo.transform.SetParent(go.transform, false);
                return go.GetComponent<Button>();
            }

            var choicesPanel = new GameObject("Choices", typeof(RectTransform));
            choicesPanel.transform.SetParent(canvasGo.transform, false);
            choicesPanel.SetActive(false);

            var endingGo = new GameObject("TestEndingManager");
            SceneManager.MoveGameObjectToScene(endingGo, sandbox);
            endingGo.SetActive(false);
            var ending = endingGo.AddComponent<EndingManager>();
            ending.quests = quest;
            ending.choices = choicesPanel;
            ending.accept = MakeButton("Accept");
            ending.burn = MakeButton("Burn");
            ending.menu = MakeButton("ReturnToMenu");
            endingGo.SetActive(true);
            yield return null;

            Assert.IsNotNull(ending.replayChoice, "EndingManager must provide ReplayChoice button beside ReturnToMenu.");
            Assert.IsTrue(ending.CanInteract());

            ending.Interact(new PlayerContext(inventory.gameObject, null, null));
            Assert.IsTrue(choicesPanel.activeSelf);
            yield return null;

            yield return Tap(Key.Escape);
            Assert.IsFalse(choicesPanel.activeSelf, "Escape must cancel the ending choice dialog cleanly.");
            Assert.IsTrue(ending.CanInteract(), "Player must be able to re-open the choice after Escape.");
        }

        [UnityTest]
        public IEnumerator AudioManager_SinglePulseComponentOnReload()
        {
            yield return LoadSandbox();
            var cam = Object.FindAnyObjectByType<ThirdPersonCameraController>();
            Assert.IsNotNull(cam);
            Assert.LessOrEqual(cam.GetComponents<MemoryFovPulse>().Length, 1);

            yield return SceneManager.UnloadSceneAsync(sandbox);
            yield return LoadSandbox();
            cam = Object.FindAnyObjectByType<ThirdPersonCameraController>();
            Assert.LessOrEqual(cam.GetComponents<MemoryFovPulse>().Length, 1,
                "Reloading a scene must not stack duplicate MemoryFovPulse components.");
        }
    }
}
#endif
