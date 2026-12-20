#if UNITY_EDITOR
using System.Collections.Generic;
using MistAndEcho.Core;
using MistAndEcho.Narrative;
using MistAndEcho.Shore;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Beat = MistAndEcho.Shore.PrologueNightSequence.Beat;

namespace MistAndEcho.Tests.PlayMode
{
    public sealed class Task22NightAndDreamPlayModeTests
    {
        private GameObject root;
        private BoolEventChannelSO channel;
        private PrologueNightSequence night;
        private GameStateManager state;

        private DialogueSequenceSO Load(string id) =>
            AssetDatabase.LoadAssetAtPath<DialogueSequenceSO>("Assets/_Game/ScriptableObjects/Dialogue/DLG_22_" + id + ".asset");
        private GameObject Part()
        {
            var obj = new GameObject("set piece");
            obj.transform.SetParent(root.transform);
            return obj;
        }

        [SetUp]
        public void Init()
        {
            root = new GameObject("Night fixture");
            channel = ScriptableObject.CreateInstance<BoolEventChannelSO>();
            night = root.AddComponent<PrologueNightSequence>();
            night.overlay = channel;
            night.dialogue = root.AddComponent<DialogueManager>();
            night.dialogue.Configure(null, channel, null);
            night.windows = Load("Windows"); night.road = Load("Road"); night.tripod = Load("Tripod");
            night.curtains = Part(); night.distantGlint = Part(); night.fire = Part(); night.summer = Part();
            night.threeLanterns = new[] { Part(), Part(), Part() };
            night.chair = Part().transform;
            night.underFoot = Part().transform;
            night.underFoot.position = new Vector3(1, 0, 3);
            state = new GameStateManager();
        }

        [TearDown]
        public void Dispose()
        {
            Object.DestroyImmediate(root); Object.DestroyImmediate(channel);
        }

        private void Finish()
        {
            int length = night.dialogue.CurrentSequence.Lines.Count;
            for (int i = 0; i < length; i++) night.dialogue.AdvanceOrComplete();
        }

        [TestCase(true)]
        [TestCase(false)]
        public void SameWindowsAndTripod_FromBedOrPorch_NoPhotoRecorded(bool bed)
        {
            Assert.IsFalse(night.TryBegin(state, bed));
            state.Solve(StoryFactIds.SupperDone);
            var events = new List<Beat>();
            night.BeatChanged += events.Add;
            int mornings = 0;
            night.MorningRequested += () => mornings++;
            Assert.IsTrue(night.TryBegin(state, bed));
            Assert.AreEqual(!bed, night.curtains.activeSelf);
            foreach (var light in night.threeLanterns) Assert.IsTrue(light.activeSelf);
            Assert.IsTrue(night.Glint);
            night.Tick(1.8f); Assert.IsFalse(night.Glint);
            night.Tick(2.5f); Assert.IsTrue(night.Glint);
            Finish(); Assert.IsFalse(night.Glint);
            var pause = new object(); UIOverlayGate.Acquire(channel, pause);
            night.Tick(9); Assert.AreEqual(Beat.Wave, night.Current);
            UIOverlayGate.Release(channel, pause);
            night.Tick(.6f); Assert.IsTrue(night.Glint);
            night.Tick(.7f); Finish();
            night.Tick(1.7f);
            Assert.AreEqual(night.underFoot.position, night.chair.position);
            Assert.AreEqual(Beat.Dream, night.Current);
            Finish();
            night.Tick(.13f); night.Tick(.2f); Assert.IsTrue(night.fire.activeSelf);
            night.Tick(.7f); Assert.AreEqual(Beat.Awake, night.Current);
            Assert.IsFalse(state.Solved(StoryFactIds.NightWindows));
            night.Tick(.7f);
            Assert.IsTrue(state.Solved(StoryFactIds.NightWindows));
            Assert.AreEqual(PrologueStages.NightComplete, state.prologueStage);
            Assert.IsFalse(state.swingPhotoRecorded || state.swingJarMemory);
            Assert.AreEqual(SwingPhotoStates.Missed, state.swingPhotoState);
            Assert.IsEmpty(state.itemIds);
            Assert.AreEqual(1, mornings);
            Assert.IsFalse(night.TryBegin(state, bed));
            Assert.IsFalse(UIOverlayGate.IsLocked(channel));
            CollectionAssert.AreEqual(new[] { Beat.Windows, Beat.Wave, Beat.Road, Beat.Chair, Beat.Dream,
                Beat.Shutter, Beat.Glass, Beat.Flame, Beat.Awake, Beat.Complete }, events);
        }

        [Test]
        public void InterruptedGesture_DoesNotSaveOrConsumeAnExistingPhoto()
        {
            state.Solve(StoryFactIds.SupperDone);
            state.RecordSwingPhoto(SwingPhotoStates.Late);
            state.Solve(StoryFactIds.SwingJar);
            Assert.IsTrue(night.TryBegin(state, false));
            Finish();
            night.enabled = false;
            Assert.IsFalse(UIOverlayGate.IsLocked(channel));
            Assert.IsFalse(state.Solved(StoryFactIds.NightWindows));
            Assert.IsTrue(state.swingJarMemory && state.swingPhotoRecorded);
            Assert.AreEqual(SwingPhotoStates.Late, state.swingPhotoState);
        }
    }
}
#endif
