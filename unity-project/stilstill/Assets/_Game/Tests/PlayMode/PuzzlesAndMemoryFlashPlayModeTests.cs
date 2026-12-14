#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using MistAndEcho.Evidence;
using MistAndEcho.Interaction;
using MistAndEcho.Narrative;
using MistAndEcho.Player;
using MistAndEcho.Puzzles;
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

        private IEnumerator Tap(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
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
            Assert.IsTrue(ui.IsOpen);
            Assert.IsFalse(rig.IsCameraInputEnabled);
            yield return Tap(Key.Q);
            Assert.IsFalse(Object.FindObjectsByType<MemoryAnchor>().Any(anchor => anchor.IsPulsing));
            yield return Tap(Key.Escape);
            Assert.IsFalse(ui.IsOpen);
            Assert.IsTrue(rig.IsCameraInputEnabled);
            yield return Tap(Key.E);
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
            Assert.IsFalse(door.IsUnlocked);
            Approach(pickup.transform);
            yield return Tap(Key.E);
            Assert.IsTrue(inventory.HasItem(door.requiredKey));
            Approach(door.transform);
            yield return Tap(Key.E);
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