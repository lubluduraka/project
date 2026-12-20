#if UNITY_EDITOR
using System.Collections;
using MistAndEcho.Core;
using MistAndEcho.Interaction;
using MistAndEcho.Narrative;
using MistAndEcho.Puzzles;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace MistAndEcho.Tests.PlayMode
{
    public sealed class Task24SwingEchoPlayModeTests
    {
        private GameObject root, runner;
        private SwingMemorySequence swing;
        private GameStateManager run;
        private BoolEventChannelSO channel;
        private PlayerContext Context => new PlayerContext(runner, null, null);

        private static DialogueSequenceSO Load(string id) =>
            AssetDatabase.LoadAssetAtPath<DialogueSequenceSO>("Assets/_Game/ScriptableObjects/Dialogue/DLG_24_" + id + ".asset");

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Trunk fixture");
            runner = new GameObject("Runner"); runner.transform.position = Vector3.left * 10;
            channel = ScriptableObject.CreateInstance<BoolEventChannelSO>();
            run = new GameStateManager();
            var d = root.AddComponent<DialogueManager>();
            d.Configure(null, channel, null);
            swing = root.AddComponent<SwingMemorySequence>();
            swing.jar = Load("Jar"); swing.setup = Load("Setup"); swing.held = Load("Held");
            swing.released = Load("Released"); swing.after = Load("After");
            swing.secondSeat = root.transform;
            swing.Bind(run, d, channel);
        }
        [TearDown]
        public void CleanUp()
        {
            Object.DestroyImmediate(root); Object.DestroyImmediate(runner); Object.DestroyImmediate(channel);
        }

        private void FinishBlock()
        {
            int length = swing.dialogue.CurrentSequence.Lines.Count;
            for (int i = 0; i < length; i++) swing.dialogue.AdvanceOrComplete();
        }
        private void StartRun(bool held)
        {
            swing.Interact(Context);
            Assert.AreSame(swing.jar, swing.dialogue.CurrentSequence);
            FinishBlock();
            Assert.IsTrue(run.swingJarMemory);
            Assert.IsFalse(run.swingPhotoRecorded);
            FinishBlock();
            Assert.IsTrue(swing.ChooseFirst(held));
            Assert.AreSame(held ? swing.held : swing.released, swing.dialogue.CurrentSequence);
            FinishBlock();
            Assert.IsTrue(swing.PressShutter());
            Assert.IsFalse(UIOverlayGate.IsLocked(channel));
        }

        [TestCase(true, true)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(false, false)]
        public void FirstJokeDoesNotChooseTheLastImage(bool hold, bool madeIt)
        {
            StartRun(hold);
            swing.AdvanceRun(7.5f);
            var viewer = new object(); UIOverlayGate.Acquire(channel, viewer);
            runner.transform.position = Vector3.zero;
            swing.AdvanceRun(30); Assert.AreEqual(7.5, swing.Timer.Elapsed);
            Assert.IsFalse(swing.Timer.Arrived);
            UIOverlayGate.Release(channel, viewer);
            runner.transform.position = Vector3.left * 8;
            swing.AdvanceRun(.5f);
            Assert.IsTrue(swing.Timer.Counted);
            Assert.IsFalse(run.swingPhotoRecorded);
            if (madeIt) runner.transform.position = Vector3.zero;
            swing.AdvanceRun(2);
            Assert.AreEqual(madeIt ? SwingPhotoStates.Together : SwingPhotoStates.Late, run.swingPhotoState);
            Assert.IsTrue(run.swingPhotoRecorded);
            Assert.AreEqual(madeIt ? "T_Photo_Swing_Together" : "T_Photo_Swing_Late", SwingShutter.PhotoKey(run));
            FinishBlock();
            Assert.IsFalse(swing.CanInteract() || UIOverlayGate.IsLocked(channel));
            Assert.IsEmpty(run.itemIds);
            swing.Bind(run, swing.dialogue, channel);
            Assert.IsFalse(swing.CanInteract());
        }

        [UnityTest]
        public IEnumerator RealPauseAndInterruption_KeepJarNotPhoto()
        {
            StartRun(false);
            float old = Time.timeScale;
            try
            {
                Time.timeScale = 0;
                yield return null;
                yield return null;
                Assert.AreEqual(0, swing.Timer.Elapsed);
                swing.AdvanceRun(12);
                Assert.IsFalse(swing.Timer.Fired);
            }
            finally { Time.timeScale = old; }
            swing.Cancel();
            Assert.IsTrue(run.swingJarMemory);
            Assert.IsFalse(run.swingPhotoRecorded || UIOverlayGate.IsLocked(channel));
            Assert.IsTrue(swing.CanInteract());
            StartRun(true);
            runner.transform.position = Vector3.zero;
            swing.AdvanceRun(9.95f);
            Assert.IsFalse(swing.Timer.Counted);
            Assert.IsFalse(run.swingPhotoRecorded);
            swing.AdvanceRun(.06f);
            FinishBlock();
            Assert.IsTrue(run.swingPhotoRecorded);
        }
    }
}
#endif
