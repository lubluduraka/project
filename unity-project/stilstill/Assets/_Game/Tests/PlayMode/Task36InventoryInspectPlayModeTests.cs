#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using MistAndEcho.Evidence;
using MistAndEcho.Narrative;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace MistAndEcho.Tests.PlayMode
{
    public sealed class Task36InventoryInspectPlayModeTests
    {
        private readonly List<GameObject> spawned = new();
        private readonly InputTestFixture input = new();
        private Keyboard keyboard;

        private GameObject Spawn(string path)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/" + path + ".prefab");
            GameObject instance = Object.Instantiate(prefab);
            spawned.Add(instance);
            return instance;
        }

        private IEnumerator Tap(Key key)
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
            for (int i = 0; i < spawned.Count; i++)
                Object.Destroy(spawned[i]);
            spawned.Clear();
            yield return null;
            input.TearDown();
        }

        [UnityTest]
        public IEnumerator TornLettersShowBlankReverseAndUseWholeViewportWhenZoomed()
        {
            Spawn("Prefabs/Player/Player");
            Spawn("Prefabs/Player/PlayerCameraRig");
            var viewer = Spawn("Prefabs/UI/PF_NarrativeHUD").GetComponentInChildren<EvidenceViewerUI>();
            yield return null;
            viewer.Open();
            Assert.IsTrue(viewer.SelectById("BurnedLetter_Part1"));
            var stage = viewer.inspectStage;
            var output = viewer.inspectImage.rectTransform;
            var viewport = (RectTransform)viewer.inspectViewport.transform;
            var properties = new MaterialPropertyBlock();
            var blank = AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/_Game/Art/Textures/Evidence/T_BurnedLetter_Blank_Full.png");
            Assert.IsNotNull(blank);

            foreach (int part in new[] { 1, 2 })
            {
                var item = AssetDatabase.LoadAssetAtPath<EvidenceItemSO>(
                    $"Assets/_Game/ScriptableObjects/Evidence/EV_BurnedLetter_Part{part}.asset");
                stage.ShowItem(item, output);
                var paper = System.Array.Find(Resources.FindObjectsOfTypeAll<MeshRenderer>(),
                    r => r.gameObject.scene.IsValid() && r.transform.parent &&
                         r.transform.parent.name == item.inspectPrefab.name && r.gameObject.layer == 31);
                Assert.IsNotNull(paper);
                Texture VisibleTexture()
                {
                    paper.GetPropertyBlock(properties, 0);
                    return properties.GetTexture("_BaseMap");
                }
                var front = VisibleTexture();
                Assert.IsNotNull(front);
                Assert.AreNotSame(blank, front);
                if (part == 1)
                    viewer.FlipSelected();
                else
                    viewer.RotateInspect(new Vector2(400f, 0f));
                stage.SnapTargetsImmediate();
                Assert.AreSame(blank, VisibleTexture());
                viewer.ResetInspectView();
                stage.SnapTargetsImmediate();
                Assert.AreSame(front, VisibleTexture());
            }

            viewer.ZoomInspect(8f);
            stage.SnapTargetsImmediate();
            yield return null;
            Assert.IsFalse(viewer.inspectBorder.enabled);
            Assert.AreEqual(viewer.inspectCard.rect.size, viewport.rect.size);
            Assert.AreEqual(viewport.rect.size, output.rect.size);
            viewer.ToggleText();
            yield return null;
            Assert.AreEqual(viewport.rect.size, output.rect.size);
            viewer.ResetInspectView();
            yield return null;
            Assert.IsTrue(viewer.inspectBorder.enabled);
            viewer.Close();
        }

        [UnityTest]
        public IEnumerator RotateFlipZoomAndResetWorkInsideEvidenceViewer()
        {
            GameObject player = Spawn("Prefabs/Player/Player");
            EvidenceInventory pocket = player.GetComponent<EvidenceInventory>();
            Spawn("Prefabs/Player/PlayerCameraRig");
            EvidenceViewerUI viewer = Spawn("Prefabs/UI/PF_NarrativeHUD").GetComponentInChildren<EvidenceViewerUI>();

            EvidenceItemSO photoA = AssetDatabase.LoadAssetAtPath<EvidenceItemSO>("Assets/_Game/ScriptableObjects/Evidence/EV_Photo_Ashwick_A.asset");
            EvidenceItemSO photoB = AssetDatabase.LoadAssetAtPath<EvidenceItemSO>("Assets/_Game/ScriptableObjects/Evidence/EV_Photo_Ashwick_B.asset");
            pocket.AddItem(photoA);
            pocket.AddItem(photoB);
            yield return null;

            Assert.IsTrue(pocket.HasItem("Photo_Ashwick_Full"));

            yield return Tap(Key.Tab);
            Assert.IsTrue(viewer.IsOpen);
            Assert.IsTrue(viewer.SelectById("Photo_Ashwick_Full"));

            EvidenceInspectStage stage = viewer.inspectStage;
            Assert.IsNotNull(stage);
            Assert.IsTrue(stage.HasActiveItem);
            Assert.IsNotNull(stage.OutputTexture);
            Assert.IsTrue(viewer.inspectImage.enabled);
            Assert.IsFalse(stage.IsFlipped);
            Assert.IsFalse(stage.IsShowingBackSide);

            // 1. Drag rotation changes yaw, pitch, and visual rotation
            Quaternion initialRot = stage.CurrentVisualRotation;
            float initialYaw = stage.TargetYaw;
            viewer.RotateInspect(new Vector2(120f, 45f));
            Assert.AreNotEqual(initialYaw, stage.TargetYaw);
            float rotateDeadline = Time.unscaledTime + 0.5f;
            while (Quaternion.Angle(initialRot, stage.CurrentVisualRotation) <= 5f && Time.unscaledTime < rotateDeadline)
                yield return null;
            Assert.Greater(Quaternion.Angle(initialRot, stage.CurrentVisualRotation), 5f);

            // 2. F key flips item 180 degrees to show the back side
            yield return Tap(Key.F);
            Assert.IsTrue(stage.IsFlipped);
            float flipDeadline = Time.unscaledTime + 1.0f;
            while (!stage.IsShowingBackSide && Time.unscaledTime < flipDeadline)
                yield return null;
            Assert.IsTrue(stage.IsShowingBackSide);

            // 3. Zoom clamps within bounds and changes distance
            float beforeZoom = stage.TargetDistance;
            viewer.ZoomInspect(3f);
            Assert.Less(stage.TargetDistance, beforeZoom);
            viewer.ZoomInspect(-20f);
            Assert.Greater(stage.TargetDistance, beforeZoom);

            // 4. R key resets flip, yaw, and distance cleanly
            yield return Tap(Key.R);
            Assert.IsFalse(stage.IsFlipped);
            Assert.AreEqual(stage.InitialYaw, stage.TargetYaw, 0.01f);
            float resetDeadline = Time.unscaledTime + 1.0f;
            while (stage.IsShowingBackSide && Time.unscaledTime < resetDeadline)
                yield return null;
            Assert.IsFalse(stage.IsShowingBackSide);

            // 5. Flip button works via UI click as well
            viewer.flipButton.onClick.Invoke();
            Assert.IsTrue(stage.IsFlipped);

            // 6. Escape closes viewer, hides stage, and releases overlay lock
            yield return Tap(Key.Escape);
            Assert.IsFalse(viewer.IsOpen);
            Assert.IsFalse(stage.HasActiveItem);
            Assert.IsFalse(UIOverlayGate.IsLocked(viewer.overlay));
        }
    }
}
#endif
