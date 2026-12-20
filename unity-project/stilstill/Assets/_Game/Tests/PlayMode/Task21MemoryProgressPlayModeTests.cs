#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using MistAndEcho.Core;
using MistAndEcho.Evidence;
using MistAndEcho.Interaction;
using MistAndEcho.Narrative;
using MistAndEcho.Player;
using MistAndEcho.Puzzles;
using MistAndEcho.Shore;
using MistAndEcho.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace MistAndEcho.Tests.PlayMode
{
    // Route all autosaves through a disposable directory, including direct scene loads.
    internal sealed class TemporaryCheckpointSlot : IDisposable
    {
        private readonly string directory, original, previousOverride;
        private readonly byte[] backup;
        public string FilePath { get; }

        public TemporaryCheckpointSlot()
        {
            previousOverride = CheckpointSaveProbe.TestSavePath;
            original = CheckpointSaveProbe.GetDefaultSavePath();
            backup = File.Exists(original) ? File.ReadAllBytes(original) : null;
            directory = Path.Combine(Path.GetTempPath(), "Mist21_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            FilePath = Path.Combine(directory, CheckpointSaveProbe.DefaultSaveFileName);
            CheckpointSaveProbe.TestSavePath = FilePath;
        }

        public void Dispose()
        {
            // Restore the original path, never replace a live user's file with stale bytes.
            CheckpointSaveProbe.TestSavePath = previousOverride;
            Directory.Delete(directory, true);
            Assert.AreEqual(original, CheckpointSaveProbe.GetDefaultSavePath());
            if (backup == null) Assert.IsFalse(File.Exists(original));
            else CollectionAssert.AreEqual(backup, File.ReadAllBytes(original));
        }
    }

    public sealed class Task21MemoryProgressPlayModeTests
    {
        private readonly InputTestFixture input = new();
        private Keyboard keyboard;
        private TemporaryCheckpointSlot slot;
        private string path => slot.FilePath;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.timeScale = 1;
            UIOverlayGate.ResetAll();
            input.Setup();
            keyboard = InputSystem.AddDevice<Keyboard>();
            slot = new TemporaryCheckpointSlot();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            try
            {
                Time.timeScale = 1;
                var active = SceneManager.GetActiveScene();
                var cleanup = SceneManager.CreateScene("Task21_" + Guid.NewGuid().ToString("N"));
                SceneManager.SetActiveScene(cleanup);
                if (active.IsValid() && active.isLoaded) yield return SceneManager.UnloadSceneAsync(active);
            }
            finally
            {
                input.TearDown();
                UIOverlayGate.ResetAll();
                slot?.Dispose();
            }
        }

        private static IEnumerator Load(string scene)
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode($"Assets/_Game/Scenes/{scene}.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
        }

        private static IEnumerator Arrive(string scene)
        {
            float deadline = Time.realtimeSinceStartup + 25;
            while (SceneLoader.IsLoading && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsFalse(SceneLoader.IsLoading);
            Assert.AreEqual(scene, SceneManager.GetActiveScene().name);
            yield return null;
        }

        private static IEnumerator Continue(string scene)
        {
            yield return Load("MainMenu");
            var menu = Object.FindAnyObjectByType<MainMenuUI>();
            Assert.IsTrue(menu.HasValidCheckpoint);
            menu.OnContinueClicked();
            yield return Arrive(scene);
        }

        private static QuestManager Quest => Object.FindAnyObjectByType<QuestManager>();
        private static PlayerContext Context(QuestManager quest) => new(quest.pocket.gameObject, null, null);

        [UnityTest]
        public IEnumerator NewGame_BeginsBelowDeck_ContinueRestoresOpening()
        {
            yield return Load("MainMenu");
            var menu=Object.FindAnyObjectByType<MainMenuUI>();
            MistAndEcho.Localization.LocalizationService.SetLanguage("ru", false);
            string language=MistAndEcho.Localization.LocalizationService.CurrentLanguage;
            // Direct Play from an open MainMenu must not need a sceneLoaded delegate.
            menu.SceneLoadOverride=null;
            menu.NewGameButton.onClick.Invoke();
            yield return PlayIntroduction(language);
            var items=SaveSystem.Read(SceneLoader.Shore).itemIds;
            yield return Continue(SceneLoader.Shore);
            Assert.IsNull(Object.FindAnyObjectByType<CabinPreview>());
            CollectionAssert.AreEquivalent(items,SaveSystem.Read(SceneLoader.Shore).itemIds);
            Assert.IsNotNull(Object.FindAnyObjectByType<PrologueShipwreckSequence>());
        }

        private IEnumerator PlayIntroduction(string language)
        {
            yield return Arrive(SceneLoader.Shore);
            Assert.AreEqual(language, MistAndEcho.Localization.LocalizationService.CurrentLanguage);
            var wreck = Object.FindAnyObjectByType<PrologueShipwreckSequence>();
            Assert.IsNotNull(wreck, "New game must begin aboard the ship");
            Assert.AreEqual(PrologueShipwreckSequence.Beat.Cabin, wreck.Current);
            Assert.AreEqual("shore.prologue", SaveSystem.Read(SceneLoader.Shore).questStepId);
        }

        [UnityTest]
        public IEnumerator Continue_DoesNotDuplicateItemsOrResetLateSlotToShore()
        {
            File.WriteAllText(path, "{\"currentScene\":\"Zone_02_House\",\"questStepId\":\"house.box\"," +
                "\"itemIds\":[\"ColdLighter\",\"BurnedLetter_Part1\",\"Photo_Ashwick_Full\",\"RetiredItem\"]," +
                "\"solvedIds\":[\"Zone_02_House.witness\"]}");
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Ignoring unknown evidence ID 'RetiredItem'"));
            yield return Continue(SceneLoader.House);
            var house = Quest;
            Assert.AreEqual("house.box", house.ActiveStep.stepId);
            Assert.IsTrue(house.pocket.HasItem(GameStateManager.ShoreKey));
            Assert.IsFalse(house.pocket.HasItem("RetiredItem"));
            Assert.IsNull(Object.FindAnyObjectByType<LivingPastPreview>());
            Assert.IsTrue(house.State.RecordSwingPhoto(SwingPhotoStates.Late));
            house.State.Solve(StoryFactIds.SwingJar);
            yield return null;
            var picture = SaveSystem.Read(SceneLoader.House);
            Assert.AreEqual(SwingPhotoStates.Late, picture.swingPhotoState);
            Assert.IsTrue(picture.swingJarMemory);
            house.box.Interact(Context(house));
            Assert.IsTrue(house.box.TrySubmitCode("417"));
            Object.FindAnyObjectByType<CipherBoxUI>().Close();
            yield return new WaitForSeconds(2.7f);
            house.gate.Interact(Context(house));
            Assert.AreEqual("house.exit", house.ActiveStep.stepId);
            Assert.IsFalse(house.pocket.HasItem("Key_TowerPath"));
            Assert.IsTrue(house.pocket.HasItem(GameStateManager.ShoreKey));
            Assert.IsTrue(SceneLoader.Request(SceneLoader.Tower, true));
            yield return Arrive(SceneLoader.Tower);
            Assert.AreEqual(SwingPhotoStates.Late, Quest.State.swingPhotoState);
            Assert.IsTrue(Quest.State.swingJarMemory);
            Assert.IsTrue(Quest.pocket.HasItem(GameStateManager.ShoreKey));

            File.WriteAllText(path, "{\"schemaVersion\":1,\"currentScene\":\"Zone_03_Tower\"," +
                "\"itemIds\":[\"ColdLighter\",\"BurnedLetter_Combined\",\"Photo_Ashwick_Full\",\"Photo_Lamp\",\"Photo_Lamp\"]," +
                "\"solvedIds\":[\"station.ebb\",\"truth\"]}");
            for (int i = 0; i < 2; ++i)
            {
                yield return Continue(SceneLoader.Tower);
                var tower = Quest;
                Assert.IsFalse(tower.box.CanInteract());
                Assert.IsFalse(tower.pickups.Single().gameObject.activeSelf);
                Assert.IsTrue(tower.State.CanInspectTicket);
                Assert.IsFalse(tower.State.CanRevealTicket);
                Assert.AreEqual("tower.choice", tower.ActiveStep.stepId);
                Assert.IsTrue(tower.State.Solved(StoryFactIds.Ebb));
                Assert.AreEqual(1, tower.pocket.ExportIds().Count(id => id == GameStateManager.ShoreKey));
                Assert.AreEqual(1, tower.pocket.ExportIds().Count(id => id == "Photo_Lamp"));
            }
        }

        [UnityTest]
        public IEnumerator ShoreGateTransferAndGardenRespawnKeepTheKey()
        {
            File.WriteAllText(path, "{\"currentScene\":\"Zone_01_Shore\",\"questStepId\":\"shore.key\"," +
                "\"itemIds\":[\"BurnedLetter_Part1\",\"ColdLighter\"],\"solvedIds\":[\"Zone_01_Shore.witness\"]}");
            yield return Continue(SceneLoader.Shore);
            var shore = Quest;
            Assert.IsTrue(shore.State.Solved(StoryFactIds.Rescued));
            Assert.IsFalse(Object.FindAnyObjectByType<ShoreWakeUpSequence>().IsPlaying);
            var key = shore.pickups.Single(p => p.evidenceItem.itemId == GameStateManager.ShoreKey);
            key.Interact(Context(shore));
            var gate = Object.FindAnyObjectByType<ShoreGateDemo>();
            gate.Interact(Context(shore));
            yield return null;
            Assert.IsTrue(gate.Open);
            Assert.IsTrue(shore.State.Solved(StoryFactIds.MorningKeyGiven));
            Assert.IsTrue(shore.State.Solved(StoryFactIds.ShoreGateOpened));
            Assert.IsTrue(shore.State.Solved(StoryFactIds.ShoreGate));
            Assert.IsTrue(SceneLoader.Request(SceneLoader.House, true));
            yield return Arrive(SceneLoader.House);
            yield return Continue(SceneLoader.House);
            var house = Quest;
            Assert.AreEqual(GardenPassage.StepId, house.ActiveStep.stepId);
            var garden = Object.FindAnyObjectByType<GardenPassage>();
            var cc = house.pocket.GetComponent<CharacterController>();
            var before = house.pocket.ExportIds();
            cc.enabled = false;
            cc.transform.position = Vector3.down * 20;
            cc.enabled = true;
            yield return null;
            yield return null;
            Assert.Less(Vector3.Distance(cc.transform.position, garden.Orchard.TransformPoint(new Vector3(0, .84f, 2.3f))), 1);
            CollectionAssert.AreEqual(before, house.pocket.ExportIds());
            Assert.AreEqual(1, before.Count(id => id == GameStateManager.ShoreKey));
            Assert.AreEqual(1, house.State.solvedIds.Count(id => id == StoryFactIds.MorningKeyGiven));
            Assert.IsFalse(house.State.Solved(GardenPassage.Completed));
        }

        [UnityTest]
        public IEnumerator TemporaryQAndPanelOpen_DoNotWritePersistentFacts()
        {
            var state = new GameStateManager { currentScene = SceneLoader.House };
            state.itemIds.Add("BurnedLetter_Part1");
            state.Solve(GardenPassage.Completed);
            SaveSystem.Write(state);
            yield return Load(SceneLoader.House);
            var quest = Quest;
            var solved = quest.State.solvedIds.ToArray();
            var collected = quest.State.collectedIds.ToArray();
            var snapshot = File.ReadAllText(path);
            var target = new GameObject("Temporary local memory");
            target.transform.position = quest.pocket.transform.position + Vector3.forward;
            var radius = target.AddComponent<SphereCollider>();
            radius.radius = 3;
            radius.isTrigger = true;
            var anchor = target.AddComponent<MemoryAnchor>();
            anchor.mode = MemoryAnchorMode.Local;
            anchor.anchorId = StoryFactIds.SwingVisited;
            anchor.priority = 1000;
            anchor.whisperText = "Test";
            yield return new WaitForFixedUpdate();
            Assert.IsFalse(anchor.IsPulsing);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Q));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            Assert.IsTrue(anchor.IsPulsing);
            var viewer = Object.FindAnyObjectByType<EvidenceViewerUI>();
            viewer.Open();
            Assert.IsTrue(viewer.IsOpen);
            viewer.Close();
            yield return null;
            var reader = Object.FindAnyObjectByType<NoteReaderUI>();
            Assert.IsTrue(reader.OpenNote(new NoteData("test", "Title", "Body")));
            reader.CloseNote();
            yield return null;
            quest.box.Interact(Context(quest));
            var cipher = Object.FindAnyObjectByType<CipherBoxUI>();
            Assert.IsTrue(cipher.IsOpen);
            cipher.Close();
            yield return null;
            CollectionAssert.AreEqual(solved, quest.State.solvedIds);
            CollectionAssert.AreEqual(collected, quest.State.collectedIds);
            Assert.IsFalse(quest.State.swingPhotoRecorded || quest.State.swingJarMemory);
            Assert.AreEqual(snapshot, File.ReadAllText(path));
        }

        [UnityTest]
        public IEnumerator EarlyCodesAndInterruptedConfessionCannotSkipStory()
        {
            var state = new GameStateManager { currentScene = SceneLoader.House };
            state.itemIds.Add("BurnedLetter_Part1");
            state.Solve(GardenPassage.Completed);
            SaveSystem.Write(state);
            yield return Load(SceneLoader.House);
            var house = Quest;
            house.box.Interact(Context(house));
            Assert.IsTrue(house.box.TrySubmitCode("417"));
            Object.FindAnyObjectByType<CipherBoxUI>().Close();
            Assert.AreEqual("house.talk", house.ActiveStep.stepId);
            Assert.IsFalse(house.exit.enabled);

            yield return Load(SceneLoader.Tower);
            var tower = Quest;
            var ctx = Context(tower);
            tower.box.Interact(ctx);
            Assert.IsTrue(tower.box.TrySubmitCode("071"));
            Object.FindAnyObjectByType<CipherBoxUI>().Close();
            tower.pickups.Single().Interact(ctx);
            yield return new WaitForSeconds(.3f);
            Assert.IsTrue(tower.pocket.HasItem("BurnedLetter_Combined"));
            Assert.AreEqual("tower.talk", tower.ActiveStep.stepId);
            Assert.IsNotNull(tower.dialogue.CurrentSequence);
            Assert.AreNotEqual(tower.confession, tower.dialogue.CurrentSequence);
            Assert.IsFalse(tower.State.Solved(StoryFactIds.TowerWitness));
            tower.dialogue.SkipDialogue();
            yield return new WaitForSeconds(1);
            Assert.AreEqual(tower.confession, tower.dialogue.CurrentSequence);
            Assert.IsFalse(tower.State.CanInspectTicket);
            tower.dialogue.enabled = false;
            yield return null;
            Assert.IsFalse(tower.State.Solved(StoryFactIds.Truth));
            yield return Continue(SceneLoader.Tower);
            tower = Quest;
            yield return new WaitForSeconds(1);
            Assert.AreEqual(tower.confession, tower.dialogue.CurrentSequence);
            tower.dialogue.SkipDialogue();
            yield return null;
            Assert.IsTrue(tower.State.CanInspectTicket);
            Assert.IsFalse(tower.State.CanRevealTicket);
            Assert.IsTrue(SaveSystem.Read(SceneLoader.Tower).CanInspectTicket);
        }

        [UnityTest]
        public IEnumerator ConfirmedBranchAndHandoverSurviveContinue()
        {
            foreach (bool a in new[] { true, false })
            {
                var state = new GameStateManager { currentScene = SceneLoader.Tower };
                state.itemIds.AddRange(new[] { GameStateManager.ShoreKey, "BurnedLetter_Combined", "Photo_Lamp" });
                state.Solve(StoryFactIds.Ebb);
                state.Solve(StoryFactIds.TowerWitness);
                state.Solve(StoryFactIds.TowerBox);
                state.Solve(StoryFactIds.Truth);
                SaveSystem.Write(state);
                yield return Continue(SceneLoader.Tower);
                Assert.IsTrue(Quest.State.CanInspectTicket);
                Assert.IsTrue(Quest.State.Solve(StoryFactIds.TicketInspected));
                Assert.IsTrue(Quest.State.Solve(a ? StoryFactIds.ConfirmedA : StoryFactIds.ConfirmedB));
                yield return null;
                yield return Continue(SceneLoader.Tower);
                Assert.AreEqual(a ? GameStateManager.EndingA : GameStateManager.EndingB, Quest.State.endingChoice);
                Assert.IsTrue(Quest.pocket.HasItem(GameStateManager.ShoreKey));
                Assert.IsTrue(Quest.State.Solve(a ? StoryFactIds.KeyReturnedA : StoryFactIds.KeyReturnedB));
                Assert.IsFalse(Quest.pocket.HasItem(GameStateManager.ShoreKey));
                yield return null;
                yield return Continue(SceneLoader.Tower);
                Assert.IsFalse(Quest.pocket.HasItem(GameStateManager.ShoreKey));
                Assert.IsTrue(Quest.State.Solved(StoryFactIds.Ebb));
                Assert.IsTrue(Quest.State.CanRevealTicket);
            }
        }

        [UnityTest]
        public IEnumerator NewGame_ClearsAllV2FlagsAndPhotoState()
        {
            var state = new GameStateManager { currentScene = SceneLoader.Shore };
            state.RecordSwingPhoto(SwingPhotoStates.Together);
            state.Solve(StoryFactIds.SwingJar);
            state.Solve(StoryFactIds.MorningKeyGiven);
            state.Solve(StoryFactIds.Truth);
            state.Solve(StoryFactIds.TicketInspected);
            state.Solve(StoryFactIds.ConfirmedB);
            state.Solve(StoryFactIds.KeyReturnedB);
            state.Solve(StoryFactIds.CompletedB);
            SaveSystem.Write(state);
            yield return Load("MainMenu");
            var menu = Object.FindAnyObjectByType<MainMenuUI>();
            Assert.IsFalse(menu.HasValidCheckpoint);
            menu.OnContinueClicked();
            Assert.IsFalse(SceneLoader.IsLoading);
            menu.OnNewGameClicked();
            Assert.IsTrue(menu.IsConfirmDialogOpen);
            MistAndEcho.Localization.LocalizationService.SetLanguage("en", false);
            menu.ConfirmNewGameOverwrite();
            yield return PlayIntroduction(MistAndEcho.Localization.LocalizationService.CurrentLanguage);
            var fresh = SaveSystem.Read(SceneLoader.Shore);
            Assert.AreEqual(SwingPhotoStates.Missed, fresh.swingPhotoState);
            Assert.IsFalse(fresh.swingPhotoRecorded || fresh.swingJarMemory || fresh.epilogueCompleted);
            Assert.IsEmpty(fresh.endingChoice);
            Assert.IsFalse(fresh.Solved(StoryFactIds.SupperDone));
            Assert.IsFalse(fresh.Solved(StoryFactIds.MorningKeyGiven));
            Assert.IsFalse(fresh.Solved(StoryFactIds.Truth) || fresh.Solved(StoryFactIds.TicketInspected));
            Assert.IsFalse(fresh.itemIds.Contains(GameStateManager.ShoreKey));
        }
    }
}
#endif
