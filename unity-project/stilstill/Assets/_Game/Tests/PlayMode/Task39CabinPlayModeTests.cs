#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using MistAndEcho.Core;
using MistAndEcho.Evidence;
using MistAndEcho.Interaction;
using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using MistAndEcho.Player;
using MistAndEcho.Shore;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace MistAndEcho.Tests.PlayMode
{
    public sealed class Task39CabinPlayModeTests
    {
        GameObject room;
        GameStateManager state;
        CabinSequence sequence;
        ThirdPersonMover player;
        EvidenceInventory pocket;
        NoteReaderUI reader;

        void StartRoom(string language = "ru", GameStateManager restored = null)
        {
            state = restored ?? new GameStateManager { currentScene = SceneLoader.Shore };
            if (restored == null) state.Solve(StoryFactIds.Rescued);
            room = new GameObject("Cabin test");
            room.AddComponent<CabinPreview>().Build(state, language);
            player = room.GetComponentInChildren<ThirdPersonMover>();
            pocket = player.GetComponent<EvidenceInventory>();
            sequence = room.GetComponent<CabinSequence>();
            reader = room.GetComponentInChildren<NoteReaderUI>();
        }

        [UnityTearDown]
        public IEnumerator Clean()
        {
            if (room) Object.Destroy(room);
            yield return null;
        }

        CabinPoint Point(CabinObject target) =>
            room.GetComponentsInChildren<CabinPoint>().Single(p => p.target == target);

        void Choose(bool waiting)
        {
            Assert.True(player.IsSequenceLocked);
            Assert.False(Point(CabinObject.Letter).CanInteract());
            Assert.AreEqual(CabinPhase.Morning, sequence.Phase);
            sequence.Tick(4);
            Assert.AreEqual(CabinPhase.Noon, sequence.Phase);
            sequence.Tick(4);
            Assert.AreEqual(CabinPhase.Rain, sequence.Phase);
            sequence.Tick(4);
            for (int i = 0; i < 6; i++) sequence.Advance();
            Assert.AreEqual("swallow", sequence.Line);
            StringAssert.Contains(LocalizationService.CurrentLanguage == "ru" ? "Ласточка" : "Swallow",
                LocalizationService.GetText("cabin.swallow"));
            sequence.Advance();
            sequence.Advance();
            Assert.AreEqual(CabinPhase.Choice, sequence.Phase);
            sequence.Choose(waiting);
            for (int i = 0; i < 3; i++) sequence.Advance();
            Assert.AreEqual(waiting ? "dry" : "boot", sequence.Line);
            sequence.Advance();
            Assert.AreEqual("shelf", sequence.Line);
            sequence.Advance();
            sequence.Advance();
            Assert.AreEqual(CabinPhase.Sitting, sequence.Phase);
            Assert.False(state.Solved(StoryFactIds.CabinAwake));
            sequence.Tick(2);
            Assert.AreEqual(PrologueStages.CabinAwake, state.prologueStage);
            Assert.True(state.Solved(StoryFactIds.CabinAwake));
            Assert.True(Point(CabinObject.Letter).CanInteract());
            Assert.False(player.IsSequenceLocked);
            Assert.IsEmpty(pocket.Items);
        }

        void ReadShelf()
        {
            Point(CabinObject.Letter).Interact(new PlayerContext(player.gameObject, null, null));
            Assert.AreEqual("soot", sequence.Line);
            sequence.Advance();
            Assert.True(reader.IsOpen);
            Assert.True(player.IsSequenceLocked);
            Assert.AreEqual("BurnedLetter_Part1", reader.CurrentNote.NoteId);
            StringAssert.Contains(LocalizationService.CurrentLanguage == "ru" ? "на наш порог" : "cross our threshold",
                reader.CurrentNote.Body);
            reader.CloseNote();
            Assert.AreEqual("back", sequence.Line);
            for (int i = 0; i < 3; i++) sequence.Advance();
            Assert.IsFalse(player.IsSequenceLocked || player.IsInputPaused);
            Assert.IsTrue(sequence.EveningReady);
            Assert.IsTrue(state.Solved(StoryFactIds.LetterPart1));
            CollectionAssert.AreEqual(new[] { "BurnedLetter_Part1" }, pocket.ExportIds());
            CollectionAssert.AreEqual(pocket.ExportIds(), state.itemIds);
            CollectionAssert.AreEqual(pocket.ExportIds(), state.collectedIds);
        }

        [UnityTest]
        public IEnumerator CabinBranches_AloneAndWaitingForMe_BothConvergeToShelf()
        {
            foreach (bool waiting in new[] { false, true })
            {
                StartRoom(waiting ? "en" : "ru");
                yield return null;
                Choose(waiting);
                ReadShelf();
                yield return Clean();
            }
        }

        [UnityTest]
        public IEnumerator DirectPathToShelf_WithoutOptionalInspects_GrantsPart1OnceAndUnlocksEvening()
        {
            StartRoom();
            Choose(false);
            int changes = 0;
            pocket.InventoryChanged += () => changes++;
            ReadShelf();
            yield return null;
            ReadShelf();
            Assert.AreEqual(1, changes);
            sequence.Inspect(CabinObject.Saucer);
            Assert.AreEqual("full", sequence.Line);
            sequence.Advance();
            sequence.Advance();
            Assert.AreEqual("button", sequence.Line);
            Assert.IsFalse(pocket.HasItem("ColdLighter") || pocket.HasItem("BurnedLetter_Part2"));
        }

        [UnityTest]
        public IEnumerator ContinueAfterLetterInspect_DoesNotDuplicateEvidenceOrReplayAwakening()
        {
            using var slot = new TemporaryCheckpointSlot();
            StartRoom();
            Choose(true);
            foreach (bool read in new[] { false, true })
            {
                if (read) ReadShelf();
                SaveSystem.Write(state, slot.FilePath);
                yield return Clean();
                var restored = SaveSystem.Read(SceneLoader.Shore, slot.FilePath);
                Assert.NotNull(restored);
                StartRoom("en", restored);
                yield return null;
                Assert.AreEqual(CabinPhase.Walking, sequence.Phase);
                Assert.IsFalse(player.IsSequenceLocked);
                Assert.AreEqual(read, sequence.EveningReady);
                Assert.AreEqual(read ? 1 : 0, pocket.Items.Count);
            }
            ReadShelf();
        }

        [UnityTest]
        public IEnumerator WalkFromBed_KeyboardOpensAndClosesLetter()
        {
            var input = new InputTestFixture();
            input.Setup();
            float previousStep = Time.captureDeltaTime;
            try
            {
                Time.captureDeltaTime = 1f / 60f;
                var keyboard = InputSystem.AddDevice<Keyboard>();
                StartRoom();
                Choose(false);
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
                for (int frame = 0; frame < 180 && player.transform.position.z < .88f; frame++)
                    yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                Assert.GreaterOrEqual(player.transform.position.z, .88f);
                for (int i = 0; i < 3; i++)
                {
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                    yield return null;
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    yield return null;
                    if (i == 0) Assert.AreEqual("soot", sequence.Line);
                    if (i == 1) Assert.True(reader.IsOpen);
                }
                Assert.False(reader.IsOpen);
                Assert.AreEqual("back", sequence.Line);
                Assert.True(sequence.EveningReady);
                sequence.CloseInspection();
                Assert.False(player.IsSequenceLocked || player.IsInputPaused);
                yield return Clean();
            }
            finally
            {
                Time.captureDeltaTime = previousStep;
                input.TearDown();
            }
        }

        [UnityTest]
        public IEnumerator OptionalPoints_ClearBlurAndLeavePocketEmpty()
        {
            StartRoom();
            Choose(true);
            var volume = room.GetComponentInChildren<Volume>();
            foreach (var target in new[]{ CabinObject.Map, CabinObject.Radio, CabinObject.Lighter, CabinObject.Glasses })
            {
                var point = Point(target);
                Assert.IsNotEmpty(point.GetPromptText());
                point.Interact(new PlayerContext(player.gameObject, null, null));
                yield return null;
                Assert.AreEqual(target, sequence.Focus);
                if (target == CabinObject.Glasses) Assert.Greater(volume.weight, 0);
                sequence.CloseInspection();
                yield return null;
                Assert.AreEqual(0, volume.weight);
                Assert.False(player.IsSequenceLocked);
            }
            Assert.IsEmpty(pocket.Items);
            ReadShelf();
        }
    }
}
#endif
