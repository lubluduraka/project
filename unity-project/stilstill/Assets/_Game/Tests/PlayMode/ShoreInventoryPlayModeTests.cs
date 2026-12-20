#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using MistAndEcho.Evidence;
using MistAndEcho.Interaction;
using MistAndEcho.Narrative;
using MistAndEcho.Player;
using MistAndEcho.Puzzles;
using MistAndEcho.Shore;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MistAndEcho.Tests.PlayMode
{
    public sealed class ShoreInventoryPlayModeTests
    {
        const string Shore = "Zone_01_Shore";
        readonly InputTestFixture input = new();
        Keyboard keyboard;
        ShoreGateDemo gate;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            input.Setup();
            keyboard = InputSystem.AddDevice<Keyboard>();
            yield return SceneManager.LoadSceneAsync(Shore, LoadSceneMode.Additive);
            gate = Object.FindAnyObjectByType<ShoreGateDemo>();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (SceneManager.GetSceneByName(Shore).isLoaded)
                yield return SceneManager.UnloadSceneAsync(Shore);
            input.TearDown();
        }

        [UnityTest]
        public IEnumerator Scarecrow_WindMovesOnlyLooseStrawAndStopsOnPause()
        {
            var prop = GameObject.Find("Scarecrow").transform;
            var perch = prop.Find("CrowPerch");
            var anchor = perch.position;
            var mesh = prop.Find("Model").GetComponentInChildren<MeshFilter>().sharedMesh;
            Assert.IsTrue(mesh.isReadable, "The animated scarecrow needs a readable instance mesh");
            var ids = mesh.uv2;
            Assert.AreEqual(mesh.vertexCount, ids.Length);
            // Off-screen props skip animation. The player's starting camera faces away from the road.
            var view = new GameObject("Wind test view").AddComponent<Camera>();
            var target = RenderTexture.GetTemporary(128, 128, 24);
            float speed = Time.timeScale;
            try
            {
                view.targetTexture = target;
                view.transform.position = prop.position + new Vector3(0, 1.5f, -4);
                view.Render();
                yield return null;
                var start = mesh.vertices;
                yield return new WaitForSeconds(.65f);
                var end = mesh.vertices;
                var moved = new System.Collections.Generic.HashSet<int>();
                for (int i = 0; i < ids.Length; i++)
                {
                    if (start[i] == end[i]) continue;
                    Assert.Greater(ids[i].x, 0, "A fixed point moved");
                    Assert.Less((start[i] - end[i]).magnitude, .06f);
                    moved.Add(Mathf.RoundToInt(ids[i].x));
                }
                Assert.Greater(moved.Count, 425);
                Assert.AreEqual(anchor, perch.position);
                Time.timeScale = 0;
                yield return null;
                var held = mesh.vertices;
                yield return null;
                CollectionAssert.AreEqual(held, mesh.vertices);
            }
            finally
            {
                Time.timeScale = speed;
                view.targetTexture = null;
                Object.Destroy(view.gameObject);
                RenderTexture.ReleaseTemporary(target);
            }
        }

        IEnumerator Tap(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        void Approach(Vector3 target)
        {
            gate.player.enabled = false;
            gate.player.transform.SetPositionAndRotation(
                new Vector3(target.x, gate.transform.position.y + .06f, target.z - 1.6f),
                Quaternion.identity);
            gate.player.enabled = true;
            Physics.SyncTransforms();
            gate.player.GetComponent<InteractionSensor>().RefreshTargetNow();
        }

        [UnityTest]
        public IEnumerator ShoreUsesOneInventoryForReadingAndUnlocking()
        {
            var sensor = gate.player.GetComponent<InteractionSensor>();
            var inventory = gate.player.GetComponent<EvidenceInventory>();
            var viewer = Object.FindAnyObjectByType<EvidenceViewerUI>();
            var pickup = Object.FindAnyObjectByType<EvidencePickupInteractable>();
            CollectionAssert.AreEqual(new[] { "ColdLighter", "BurnedLetter_Part1" }, inventory.ExportIds());
            yield return Tap(Key.Tab);
            Assert.IsTrue(viewer.IsOpen);
            Assert.AreEqual(1, UIOverlayGate.GetLockCount(gate.overlay));
            yield return Tap(Key.DownArrow);
            Assert.AreEqual("BurnedLetter_Part1", viewer.Selected.itemId);
            yield return Tap(Key.I);
            Assert.IsFalse(UIOverlayGate.IsLocked(gate.overlay));

            Approach(gate.transform.position);
            Assert.AreSame(gate, gate.player.GetComponent<InteractionSensor>().CurrentTarget);
            yield return Tap(Key.E);
            yield return InteractionAndDialoguePlayModeTests.WaitForContact(sensor);
            Assert.IsFalse(gate.Open);
            Approach(pickup.transform.position);
            yield return Tap(Key.E);
            yield return InteractionAndDialoguePlayModeTests.WaitForContact(sensor);
            Assert.IsTrue(inventory.HasItem("Key_ShoreGate"));
            Assert.IsFalse(pickup.gameObject.activeSelf);
            gate.ReturnToShore();
            yield return null;
            Assert.IsTrue(gate.HasKey);
            Approach(gate.transform.position);
            yield return Tap(Key.E);
            yield return InteractionAndDialoguePlayModeTests.WaitForContact(sensor);
            yield return new WaitForSeconds(1.7f);
            Assert.IsTrue(gate.Open && gate.exit.enabled);
            Approach(gate.exit.transform.position);
            yield return new WaitForSeconds(.25f);
            Assert.IsTrue(gate.ending.activeSelf);
        }

        [UnityTest]
        public IEnumerator ShoreUsesCuratedModelsAndSingleMemoryFlashController()
        {
            var flashControllers = gate.player.GetComponents<MemoryFlashController>();
            Assert.AreEqual(1, flashControllers.Length);
            var flash = flashControllers[0];
            Assert.IsNotNull(flash.controls);
            Assert.IsNotNull(flash.overlay);
            Assert.IsNotNull(flash.onMemoryFlashTriggered);

            var fisherman = GameObject.Find("Fisherman");
            Assert.IsNotNull(fisherman);
            Assert.IsNotNull(fisherman.transform.Find("ModelVisual"));
            Assert.IsTrue(fisherman.GetComponentsInChildren<MeshFilter>(true)
                .Any(mf => mf.sharedMesh != null && mf.sharedMesh.name != "Cube" && mf.sharedMesh.name != "Capsule" && mf.sharedMesh.name != "Cylinder"));

            var scarecrow = GameObject.Find("Scarecrow");
            Assert.IsNotNull(scarecrow);
            Assert.IsNotNull(scarecrow.transform.Find("CrowPerch"));

            var pickup = Object.FindAnyObjectByType<EvidencePickupInteractable>();
            Assert.IsNotNull(pickup);
            Assert.IsNotNull(pickup.transform.Find("ModelVisual"));

            var anchors = Object.FindObjectsByType<MemoryAnchor>();
            Assert.GreaterOrEqual(anchors.Length, 3);
            Assert.IsNull(Object.FindObjectsByType<ShoreMarker>().FirstOrDefault(m => m.kind == ShoreMarker.Kind.Scarecrow));

            yield return Tap(Key.Q);
            Assert.IsTrue(anchors.Any(a => a.IsPulsing));
        }
    }
}
#endif