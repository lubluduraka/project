#if UNITY_EDITOR
using System.Collections.Generic;
using MistAndEcho.Core;
using MistAndEcho.Narrative;
using MistAndEcho.Puzzles;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace MistAndEcho.Tests.PlayMode
{
    public sealed class Task44FieldLinePlayModeTests
    {
        [Test]
        public void SingleRouteOf81LeadsToTheCabin()
        {
            int hits = 0;
            for (int d = 1; d <= 3; d++)
            for (int c = 1; c <= 3; c++)
            for (int r = 1; r <= 3; r++)
            for (int o = 1; o <= 3; o++)
            {
                bool answer = FieldLinePuzzle.RoutesToCabin(d, c, r, o);
                Assert.AreEqual(d == 2 && c == 1 && r == 3 && o == 3, answer);
                if (answer) hits++;
            }
            Assert.AreEqual(1, hits);
        }

        [Test]
        public void WrongLinePauseRetryAndCompletion_LeaveInventoryAlone()
        {
            var root = new GameObject("Switchboard fixture");
            var channel = ScriptableObject.CreateInstance<BoolEventChannelSO>();
            try
            {
                var f = root.AddComponent<FieldLinePuzzle>();
                f.overlay = channel;
                f.dialogue = root.AddComponent<DialogueManager>();
                f.dialogue.Configure(null, channel, null);
                f.panel = new GameObject("Panel", typeof(RectTransform));
                f.panel.transform.SetParent(root.transform, false);
                T Part<T>() where T : Component
                {
                    var gameObject = new GameObject("Widget", typeof(RectTransform));
                    gameObject.transform.SetParent(f.panel.transform, false);
                    return gameObject.AddComponent<T>();
                }
                TMP_Dropdown Selector()
                {
                    var menu = Part<TMP_Dropdown>();
                    menu.ClearOptions();
                    menu.AddOptions(new List<string> { "1", "2", "3" });
                    return menu;
                }
                f.ditch = Selector(); f.cart = Selector(); f.ridge = Selector(); f.destination = Selector();
                f.connect = Part<Button>(); f.close = Part<Button>(); f.feedback = Part<TextMeshProUGUI>();
                f.phone = AssetDatabase.LoadAssetAtPath<DialogueSequenceSO>(
                    "Assets/_Game/ScriptableObjects/Dialogue/DLG_44_FieldPhoneCall.asset");
                var run = new GameStateManager();
                f.Bind(run);
                Assert.IsFalse(f.TryOpen());
                run.Solve(StoryFactIds.MorningKeyGiven);
                run.itemIds.Add(GameStateManager.ShoreKey);
                Assert.IsTrue(f.TryOpen());
                f.Submit(); Assert.IsTrue(f.IsOpen);
                Assert.IsFalse(run.Solved(StoryFactIds.FieldCall));
                f.Close(); Assert.IsFalse(UIOverlayGate.IsLocked(channel));
                Assert.IsTrue(f.TryOpen());
                f.ditch.value = 1; f.cart.value = 0; f.ridge.value = 2; f.destination.value = 2;
                var pause = new object(); UIOverlayGate.Acquire(channel, pause);
                f.Submit(); Assert.IsTrue(f.IsOpen);
                UIOverlayGate.Release(channel, pause);
                f.Submit(); Assert.AreSame(f.phone, f.dialogue.CurrentSequence);
                Assert.IsFalse(run.Solved(StoryFactIds.FieldCall));
                for (int i = 0; i < f.phone.Lines.Count; ++i) f.dialogue.AdvanceOrComplete();
                Assert.IsTrue(run.Solved(StoryFactIds.FieldCall));
                Assert.IsFalse(f.TryOpen() || UIOverlayGate.IsLocked(channel));
                CollectionAssert.AreEqual(new[] { GameStateManager.ShoreKey }, run.itemIds);
                Assert.IsFalse(run.Solved(StoryFactIds.ShoreGateOpened));
            }
            finally { Object.DestroyImmediate(root); Object.DestroyImmediate(channel); }
        }
    }
}
#endif
