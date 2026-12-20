#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using MistAndEcho.Core;
using MistAndEcho.Narrative;
using MistAndEcho.Shore;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace MistAndEcho.Tests.PlayMode
{
    public sealed class Task42SupperPlayModeTests
    {
        private GameObject root;
        private PrologueSupperSequence supper;
        private GameStateManager state;
        private BoolEventChannelSO channel;
        private readonly List<DialogueSequenceSO> played = new();
        private int nights;

        private static DialogueSequenceSO Get(string id) =>
            AssetDatabase.LoadAssetAtPath<DialogueSequenceSO>("Assets/_Game/ScriptableObjects/Dialogue/DLG_42_" + id + ".asset");

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Supper fixture");
            channel = ScriptableObject.CreateInstance<BoolEventChannelSO>();
            supper = root.AddComponent<PrologueSupperSequence>();
            supper.overlay = channel;
            supper.dialogue = root.AddComponent<DialogueManager>();
            supper.dialogue.Configure(null, channel, null);
            supper.portrait = Get("Portrait");
            supper.twoSpoons = Get("TwoSpoons");
            supper.panel = new GameObject("Tea", typeof(RectTransform));
            supper.panel.transform.SetParent(root.transform, false);
            supper.clearTable = MakeButton("Clear");
            for (int i = 0; i < 4; i++)
            {
                supper.questions[i] = MakeButton("Question " + i);
                supper.answers[i] = Get("Tea" + (i + 1));
            }
            played.Clear();
            nights = 0;
            supper.dialogue.DialogueStarted += s => played.Add(s);
            supper.NightRequested += () => nights++;
            state = new GameStateManager();
        }

        private Button MakeButton(string label)
        {
            var b = new GameObject(label, typeof(RectTransform), typeof(Button)).GetComponent<Button>();
            b.transform.SetParent(supper.panel.transform, false);
            return b;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(channel);
        }

        private void FinishBlock()
        {
            var d = supper.dialogue;
            Assert.IsNotNull(d.CurrentSequence);
            int length = d.CurrentSequence.Lines.Count;
            for (int i = 0; i < length; i++) d.AdvanceOrComplete();
            Assert.IsNull(d.CurrentSequence);
        }

        private void StartTea()
        {
            state.Solve(StoryFactIds.BoatReplied);
            Assert.IsTrue(supper.TryBegin(state));
            supper.dialogue.SkipDialogue();
            Assert.AreSame(supper.portrait, supper.dialogue.CurrentSequence);
            Assert.IsFalse(supper.ClearTable());
            FinishBlock();
            Assert.IsTrue(supper.AtTea);
            Assert.IsTrue(supper.clearTable.interactable);
            Assert.IsTrue(UIOverlayGate.IsTopOwner(channel, supper));
        }

        private void CheckClose()
        {
            supper.clearTable.onClick.Invoke();
            Assert.AreSame(supper.twoSpoons, supper.dialogue.CurrentSequence);
            Assert.IsFalse(state.Solved(StoryFactIds.SupperDone));
            supper.dialogue.SkipDialogue();
            Assert.AreSame(supper.twoSpoons, supper.dialogue.CurrentSequence);
            FinishBlock();
            Assert.IsTrue(state.Solved(StoryFactIds.SupperDone));
            Assert.AreEqual(PrologueStages.SupperDone, state.prologueStage);
            Assert.AreEqual(1, nights);
            Assert.IsFalse(supper.TryBegin(state));
            Assert.IsFalse(UIOverlayGate.IsLocked(channel));
        }

        [UnityTest]
        public IEnumerator Supper_ZeroQuestions_PlaysBothMandatoryStories_AndRequestsNight()
        {
            Assert.IsFalse(supper.TryBegin(state));
            StartTea();
            CheckClose();
            CollectionAssert.AreEqual(new[] { supper.portrait, supper.twoSpoons }, played);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Supper_AllFourQuestions_PlayOnceAndLeadToSameNightRequest()
        {
            StartTea();
            foreach (int i in new[] { 2, 0, 3, 1 })
            {
                supper.questions[i].onClick.Invoke();
                Assert.AreSame(supper.answers[i], supper.dialogue.CurrentSequence);
                Assert.IsFalse(supper.ClearTable());
                FinishBlock();
                Assert.IsFalse(supper.questions[i].interactable);
                Assert.IsFalse(supper.Ask(i));
                Assert.IsFalse(state.Solved(StoryFactIds.SupperDone));
            }
            Assert.AreEqual(15, supper.AskedMask);
            CheckClose();
            Assert.AreEqual(6, played.Count);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Supper_OverlayAndInterruption_CannotSkipTheFinalStory()
        {
            StartTea();
            var pause = new object();
            UIOverlayGate.Acquire(channel, pause);
            Assert.IsFalse(supper.Ask(1));
            Assert.IsFalse(supper.ClearTable());
            UIOverlayGate.Release(channel, pause);
            supper.enabled = false;
            Assert.IsFalse(UIOverlayGate.IsLocked(channel));
            Assert.IsFalse(state.Solved(StoryFactIds.SupperDone));
            Assert.AreEqual(0, nights);
            supper.enabled = true;
            StartTea();
            Assert.IsTrue(supper.Ask(1));
            FinishBlock();
            CheckClose();
            yield return null;
        }
    }
}
#endif
