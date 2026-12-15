#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using MistAndEcho.Evidence;
using MistAndEcho.Interaction;
using MistAndEcho.Narrative;
using MistAndEcho.Player;
using MistAndEcho.Puzzles;
using MistAndEcho.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MistAndEcho.Tests.PlayMode
{
    public sealed class PuzzlesAndMemoryFlashPlayModeTests
    {
        private readonly InputTestFixture input = new();
        private Keyboard keyboard;
        private Scene sandbox;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            input.Setup();
            keyboard = InputSystem.AddDevice<Keyboard>();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Game/Scenes/Sandbox_Test.unity",
                new LoadSceneParameters(LoadSceneMode.Additive));
            sandbox = SceneManager.GetSceneByName("Sandbox_Test");
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (sandbox.isLoaded)
                yield return SceneManager.UnloadSceneAsync(sandbox);
            input.TearDown();
        }

        private IEnumerator Tap(params Key[] keys)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        private static void MovePlayer(MemoryFlashController player, Vector3 position)
        {
            var controller = player.GetComponent<CharacterController>();
            controller.enabled = false;
            player.transform.position = position;
            controller.enabled = true;
            Physics.SyncTransforms();
        }

        [UnityTest]
        public IEnumerator OverlappingLocalsFireOnceAndExitRestoresCurrentStep()
        {
            var flash = Object.FindAnyObjectByType<MemoryFlashController>();
            var start = flash.transform.position;
            var swing = Object.FindObjectsByType<MemoryAnchor>().Single(a => a.anchorId == "garden.turn.swing");
            var cart = Object.Instantiate(swing);
            SceneManager.MoveGameObjectToScene(cart.gameObject, sandbox);
            cart.anchorId = "garden.turn.cart";
            cart.transform.position += Vector3.right;
            var quest = flash.gameObject.AddComponent<QuestManager>();
            quest.anchors = Object.FindObjectsByType<MemoryAnchor>();
            var fog = quest.anchors.Single(a => a.anchorId == "fog");
            var subtitles = Object.FindAnyObjectByType<SubtitleUI>();
            quest.SetStoryAnchor("fisherman");
            MovePlayer(flash, swing.transform.position + Vector3.left + Vector3.up * .05f);
            int pulses = 0;
            void Count() => pulses++;
            flash.onMemoryFlashTriggered.Raised += Count;
            try
            {
                yield return Tap(Key.Q);
                Assert.AreSame(swing, quest.anchors.Single(a => a.IsPulsing));
                Assert.IsNotEmpty(swing.Whisper);
                Assert.AreEqual(swing.Whisper, subtitles.CurrentFullText);
                quest.SetStoryAnchor("fog");
                Assert.IsTrue(swing.isActiveAnchor && swing.IsPulsing);
                Assert.IsTrue(fog.isActiveAnchor);
                yield return Tap(Key.Q);
                Assert.AreEqual(1, pulses);
                MovePlayer(flash, start);
                yield return new WaitForSeconds(flash.cooldown);
                yield return Tap(Key.Q);
                Assert.AreSame(fog, quest.anchors.Single(a => a.IsPulsing));
                Assert.AreNotEqual(swing.Whisper, fog.Whisper);
                Assert.AreEqual(fog.Whisper, subtitles.CurrentFullText);
                Assert.AreEqual(2, pulses);
            }
            finally
            {
                flash.onMemoryFlashTriggered.Raised -= Count;
            }
        }

        [UnityTest]
        public IEnumerator PauseDialogueAndReleaseFrameBlockLocalFlash()
        {
            var flash = Object.FindAnyObjectByType<MemoryFlashController>();
            var local = Object.FindObjectsByType<MemoryAnchor>().Single(a => a.mode == MemoryAnchorMode.Local);
            MovePlayer(flash, local.transform.position + Vector3.up * .05f);
            var pause = Object.FindAnyObjectByType<PauseMenuController>();
            var dialogue = Object.FindAnyObjectByType<DialogueManager>();
            var lines = ScriptableObject.CreateInstance<DialogueSequenceSO>();
            lines.Configure("test", new() { new DialogueLine("", "Test") });
            int pulses = 0;
            void Count() => pulses++;
            flash.onMemoryFlashTriggered.Raised += Count;
            try
            {
                yield return Tap(Key.Escape);
                Assert.IsTrue(pause.IsPaused);
                yield return Tap(Key.Q);
                yield return Tap(Key.Escape, Key.Q);
                Assert.IsFalse(pause.IsPaused);
                Assert.AreEqual(0, pulses);
                Assert.IsTrue(dialogue.StartDialogue(lines));
                yield return Tap(Key.Q);
                Assert.AreSame(lines, dialogue.CurrentSequence);
                dialogue.SkipDialogue();
                Assert.IsFalse(UIOverlayGate.IsLocked(flash.overlay));
                Assert.IsFalse(flash.TriggerFlash(local));
                Assert.AreEqual(0, pulses);
                yield return Tap(Key.Q);
                Assert.IsTrue(local.IsPulsing);
                Assert.AreEqual(1, pulses);
            }
            finally
            {
                flash.onMemoryFlashTriggered.Raised -= Count;
                Object.Destroy(lines);
            }
        }

        [UnityTest]
        public IEnumerator DirectConfessionFlashKeepsExplicitTargetInsideLocalRadius()
        {
            var flash = Object.FindAnyObjectByType<MemoryFlashController>();
            var anchors = Object.FindObjectsByType<MemoryAnchor>();
            var local = anchors.Single(a => a.mode == MemoryAnchorMode.Local);
            var story = anchors.Single(a => a.anchorId == "fog");
            MovePlayer(flash, local.transform.position + Vector3.up * .05f);
            Assert.AreSame(local, MemoryFlashController.FindBest(flash.transform.position, anchors));
            Assert.IsTrue(flash.TriggerFlash(story));
            yield return Tap(Key.Q);
            Assert.AreSame(story, anchors.Single(a => a.IsPulsing));
        }

        [UnityTest]
        public IEnumerator OpenCancelRetryAndCombine()
        {
            var sensor = Object.FindAnyObjectByType<InteractionSensor>();
            var box = Object.FindAnyObjectByType<CipherBoxPuzzle>();
            var ui = Object.FindAnyObjectByType<CipherBoxUI>();
            var rig = Object.FindAnyObjectByType<ThirdPersonCameraController>();
            var player = sensor.GetComponent<CharacterController>();
            player.enabled = false;
            player.transform.position = new Vector3(0, .05f, 1.8f);
            player.enabled = true;
            sensor.SetCameraTransform(player.transform);
            Physics.SyncTransforms();
            sensor.RefreshTargetNow();
            Assert.AreSame(box, sensor.CurrentTarget);
            yield return Tap(Key.E);
            yield return InteractionAndDialoguePlayModeTests.WaitForContact(sensor);
            Assert.IsTrue(ui.IsOpen);
            Assert.IsFalse(rig.IsCameraInputEnabled);
            yield return Tap(Key.Q);
            Assert.IsFalse(Object.FindObjectsByType<MemoryAnchor>().Any(anchor => anchor.IsPulsing));
            yield return Tap(Key.Escape);
            Assert.IsFalse(ui.IsOpen);
            Assert.IsTrue(rig.IsCameraInputEnabled);
            yield return Tap(Key.E);
            yield return InteractionAndDialoguePlayModeTests.WaitForContact(sensor);
            yield return Tap(Key.W);
            yield return Tap(Key.Enter);
            Assert.AreEqual("100", ui.Code);
            Assert.IsFalse(box.IsSolved);
            for (int i = 0; i < 3; i++)
                ui.dials[0].up.onClick.Invoke();
            yield return Tap(Key.D);
            yield return Tap(Key.UpArrow);
            ui.dials[2].OnScroll(new PointerEventData(EventSystem.current) { scrollDelta = Vector2.down });
            ui.dials[2].down.onClick.Invoke();
            ui.dials[2].down.onClick.Invoke();
            Assert.AreEqual("417", ui.Code);
            Assert.Greater(ui.dials[0].border.rectTransform.rect.width, 0);
            var lid = box.lidPivot.localRotation;
            yield return Tap(Key.E);
            Assert.IsTrue(box.IsSolved);
            Assert.IsFalse(ui.IsOpen);
            Assert.IsTrue(rig.IsCameraInputEnabled);
            Assert.IsTrue(player.GetComponent<EvidenceInventory>().HasItem("BurnedLetter_Combined"));
            yield return new WaitForSeconds(.8f);
            Assert.Greater(Quaternion.Angle(lid, box.lidPivot.localRotation), 90);
        }

        [UnityTest]
        public IEnumerator KeyOpensDoorAndMovesEchoToFog()
        {
            var player = Object.FindAnyObjectByType<MemoryFlashController>();
            var inventory = player.GetComponent<EvidenceInventory>();
            var sensor = player.GetComponent<InteractionSensor>();
            var door = Object.FindAnyObjectByType<KeyLockInteractable>();
            var pickup = Object.FindObjectsByType<EvidencePickupInteractable>()
                .Single(item => item.evidenceItem == door.requiredKey);
            var controller = player.GetComponent<CharacterController>();
            sensor.SetCameraTransform(player.transform);
            void Approach(Transform target)
            {
                controller.enabled = false;
                var position = target.position - Vector3.forward * 1.25f;
                position.y = .05f;
                player.transform.position = position;
                controller.enabled = true;
                Physics.SyncTransforms();
                sensor.RefreshTargetNow();
            }

            Approach(door.transform);
            Assert.AreSame(door, sensor.CurrentTarget);
            yield return Tap(Key.E);
            yield return InteractionAndDialoguePlayModeTests.WaitForContact(sensor);
            Assert.IsFalse(door.IsUnlocked);
            Approach(pickup.transform);
            yield return Tap(Key.E);
            yield return InteractionAndDialoguePlayModeTests.WaitForContact(sensor);
            Assert.IsTrue(inventory.HasItem(door.requiredKey));
            Approach(door.transform);
            yield return Tap(Key.E);
            yield return InteractionAndDialoguePlayModeTests.WaitForContact(sensor);
            Assert.IsTrue(door.IsUnlocked);
            yield return new WaitForSeconds(.8f);
            Assert.AreEqual(90, Quaternion.Angle(Quaternion.identity, door.doorPivot.localRotation), .1f);
            yield return Tap(Key.Q);
            Assert.IsTrue(Object.FindObjectsByType<MemoryAnchor>().Single(a => a.anchorId == "fog").IsPulsing);
        }

        [UnityTest]
        public IEnumerator EntryEchoTriggersOnlyOnce()
        {
            var flash = Object.FindAnyObjectByType<MemoryFlashController>();
            var anchor = Object.FindObjectsByType<MemoryAnchor>().Single(a => a.anchorId == "fisherman");
            var player = flash.GetComponent<CharacterController>();
            flash.cooldown = 0;
            int pulses = 0;
            void Count() => pulses++;
            flash.onMemoryFlashTriggered.Raised += Count;
            try
            {
                player.enabled = false;
                player.transform.position = anchor.transform.position + new Vector3(.5f, .05f, 0);
                player.enabled = true;
                yield return new WaitForSeconds(.3f);
                Assert.AreEqual(1, pulses);
                Assert.IsTrue(anchor.IsPulsing);
            }
            finally
            {
                flash.onMemoryFlashTriggered.Raised -= Count;
            }
        }

        [UnityTest]
        public IEnumerator DisablingTargetStopsItsGuideLightImmediately()
        {
            var flash = Object.FindAnyObjectByType<MemoryFlashController>();
            var local = Object.FindObjectsByType<MemoryAnchor>().Single(a => a.anchorId == "garden.turn.swing");
            MovePlayer(flash, local.transform.position + Vector3.left);
            yield return Tap(Key.Q);
            var guide = GameObject.Find(local.glow.name + "(Clone)");
            Assert.IsTrue(guide && guide.GetComponent<Light>().isActiveAndEnabled);

            local.SetAnchorActive(false);
            Assert.IsFalse(guide && guide.activeInHierarchy, "The guide must disappear with the interrupted echo.");
            yield return null;
            Assert.IsTrue(guide == null);
        }

        [UnityTest]
        public IEnumerator FlashGuidesOnceDuringCooldown()
        {
            var flash = Object.FindAnyObjectByType<MemoryFlashController>();
            var near = MemoryFlashController.FindBest(flash.transform.position, Object.FindObjectsByType<MemoryAnchor>());
            Assert.AreEqual("fisherman", near.anchorId);
            yield return Tap(Key.Q);
            Assert.IsTrue(near.IsPulsing);
            Assert.IsTrue(near.pulseLight.enabled);
            Assert.AreEqual(near.Whisper, Object.FindAnyObjectByType<SubtitleUI>().CurrentFullText);
            near.SetAnchorActive(false);
            yield return Tap(Key.Q);
            Assert.IsFalse(Object.FindObjectsByType<MemoryAnchor>().Any(anchor => anchor.IsPulsing));
        }
    }
}
#endif
