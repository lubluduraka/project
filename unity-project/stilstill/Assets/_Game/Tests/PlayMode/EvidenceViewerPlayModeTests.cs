#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using MistAndEcho.Evidence;
using MistAndEcho.Interaction;
using MistAndEcho.Narrative;
using MistAndEcho.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace MistAndEcho.Tests.PlayMode
{
    public sealed class EvidenceViewerPlayModeTests
    {
        readonly List<GameObject> spawned = new();
        readonly InputTestFixture input = new();
        Keyboard keyboard;

        GameObject Spawn(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/" + path + ".prefab");
            var instance = Object.Instantiate(prefab);
            spawned.Add(instance);
            return instance;
        }

        IEnumerator Tap(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            input.Setup();
            keyboard = InputSystem.AddDevice<Keyboard>();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            foreach (var go in spawned)
                Object.Destroy(go);
            spawned.Clear();
            yield return null;
            input.TearDown();
        }

        [UnityTest]
        public IEnumerator InspectPickUpAndRestoreControl()
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            spawned.Add(floor);
            floor.transform.position = Vector3.down * .5f;
            floor.transform.localScale = new Vector3(20, 1, 20);
            var player = Spawn("Prefabs/Player/Player");
            player.transform.position = Vector3.up * .05f;
            var mover = player.GetComponent<ThirdPersonMover>();
            var sensor = player.GetComponent<InteractionSensor>();
            var pocket = player.GetComponent<EvidenceInventory>();
            var rig = Spawn("Prefabs/Player/PlayerCameraRig").GetComponent<ThirdPersonCameraController>();
            var viewer = Spawn("Prefabs/UI/PF_NarrativeHUD").GetComponentInChildren<EvidenceViewerUI>();
            var pickup = Spawn("ScriptableObjects/Evidence/PF_Pickup_BurnedLetter_Part2");
            pickup.transform.position = new Vector3(0, 1.1f, 1.5f);
            sensor.SetCameraTransform(player.transform);
            yield return null;
            CollectionAssert.AreEqual(new[] { "ColdLighter", "BurnedLetter_Part1" }, pocket.ExportIds());
            yield return Tap(Key.Tab);
            Assert.IsTrue(viewer.IsOpen);
            Assert.IsTrue(UIOverlayGate.IsLocked(viewer.overlay));
            Assert.IsTrue(mover.IsInputPaused && sensor.IsPausedByOverlay);
            Assert.IsFalse(rig.IsCameraInputEnabled);
            Canvas.ForceUpdateCanvases();
            var firstSlot = (RectTransform)viewer.list.content.GetChild(1);
            Assert.IsTrue(viewer.list.horizontal);
            Assert.IsFalse(viewer.list.vertical);
            Assert.Greater(firstSlot.rect.width, 0);
            Assert.Less(firstSlot.rect.width, viewer.list.viewport.rect.width * .5f);
            var secondSlot = (RectTransform)viewer.list.content.GetChild(2);
            Assert.Greater(secondSlot.position.x, firstSlot.position.x);
            Assert.AreEqual(firstSlot.position.y, secondSlot.position.y, .1f);
            Assert.Greater(firstSlot.rect.height, 0);
            yield return Tap(Key.DownArrow);
            Assert.AreEqual("BurnedLetter_Part1", viewer.Selected.itemId);
            yield return Tap(Key.Escape);
            Assert.IsFalse(viewer.IsOpen);
            Assert.IsFalse(mover.IsInputPaused || sensor.IsPausedByOverlay);
            Assert.IsTrue(rig.IsCameraInputEnabled);
            if (!Application.isBatchMode)
                Assert.AreEqual(CursorLockMode.Locked, Cursor.lockState);

            // The camera sees the letter while Rye is facing away.
            var view = new GameObject("View towards letter");
            spawned.Add(view);
            sensor.SetCameraTransform(view.transform);
            player.transform.rotation = Quaternion.Euler(0, 180f, 0);
            Physics.SyncTransforms();
            sensor.RefreshTargetNow();
            Assert.AreSame(pickup.GetComponent<EvidencePickupInteractable>(), sensor.CurrentTarget);
            yield return Tap(Key.E);
            Assert.IsTrue(sensor.IsApproaching);
            Assert.IsTrue(pickup.activeSelf);
            Assert.IsFalse(pocket.HasItem("BurnedLetter_Combined"));
            yield return InteractionAndDialoguePlayModeTests.WaitForContact(sensor);
            Assert.Greater(Vector3.Dot(player.transform.forward, Vector3.forward), .96f);
            Assert.Greater(player.transform.position.z, .55f);
            sensor.SetCameraTransform(player.transform);
            Assert.IsFalse(pickup.activeSelf);
            Assert.IsTrue(pocket.HasItem("BurnedLetter_Combined"));
            yield return Tap(Key.I);
            Assert.AreEqual("BurnedLetter_Combined", viewer.Selected.itemId);
            Assert.AreEqual(viewer.Selected.Preview, viewer.preview.sprite);
            Assert.Greater(viewer.preview.rectTransform.rect.height, 0);
            viewer.closeButton.onClick.Invoke();
            Assert.IsFalse(UIOverlayGate.IsLocked(viewer.overlay));
            yield return Tap(Key.Tab);
            Assert.IsTrue(viewer.IsOpen);
            yield return Tap(Key.I);
            Assert.IsFalse(viewer.IsOpen);
            yield return Tap(Key.I);
            yield return Tap(Key.Tab);
            Assert.IsFalse(viewer.IsOpen);
            var key = Spawn("ScriptableObjects/Evidence/PF_Pickup_Key_ShoreGate");
            key.transform.position = pickup.transform.position;
            Physics.SyncTransforms();
            sensor.RefreshTargetNow();
            yield return Tap(Key.E);
            yield return InteractionAndDialoguePlayModeTests.WaitForContact(sensor);
            Assert.IsTrue(pocket.HasItem("Key_ShoreGate"));
            Assert.IsFalse(key.activeSelf);

            UIOverlayGate.Acquire(viewer.overlay, this);
            yield return Tap(Key.I);
            Assert.IsFalse(viewer.IsOpen);
            UIOverlayGate.Release(viewer.overlay, this);
        }
    }
}
#endif