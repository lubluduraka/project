#if UNITY_EDITOR
using System.IO;
using MistAndEcho.Core;
using MistAndEcho.Evidence;
using MistAndEcho.Narrative;
using MistAndEcho.Shore;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace MistAndEcho.Tests.PlayMode
{
    public sealed class Task43MorningKeyPlayModeTests
    {
        private GameObject root;
        private BoolEventChannelSO overlay;
        private MorningKeySequence morning;
        private GameStateManager run;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Morning fixture");
            overlay = ScriptableObject.CreateInstance<BoolEventChannelSO>();
            morning = root.AddComponent<MorningKeySequence>();
            morning.dialogue = root.AddComponent<DialogueManager>();
            morning.dialogue.Configure(null, overlay, null);
            morning.overlay = overlay;
            morning.pocket = root.AddComponent<EvidenceInventory>();
            const string dir = "Assets/_Game/ScriptableObjects/";
            morning.greenFloatKey = AssetDatabase.LoadAssetAtPath<EvidenceItemSO>(dir + "Evidence/EV_Key_ShoreGate.asset");
            morning.pocket.catalog = new[] { morning.greenFloatKey };
            morning.farewell = AssetDatabase.LoadAssetAtPath<DialogueSequenceSO>(dir + "Dialogue/DLG_43_Nets.asset");
            morning.reminder = AssetDatabase.LoadAssetAtPath<DialogueSequenceSO>(dir + "Dialogue/DLG_43_Way.asset");
            var title = new GameObject("Title", typeof(RectTransform), typeof(CanvasGroup), typeof(TextMeshProUGUI));
            title.transform.SetParent(root.transform, false);
            morning.title = title.GetComponent<CanvasGroup>();
            morning.lettering = title.GetComponent<TMP_Text>();
            run = new GameStateManager { currentScene = SceneLoader.Shore };
            Assert.IsTrue(morning.Bind(run));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(root); Object.DestroyImmediate(overlay);
        }

        private void EndDialogue()
        {
            int n = morning.dialogue.CurrentSequence.Lines.Count;
            for (int i = 0; i < n; i++) morning.dialogue.AdvanceOrComplete();
        }

        [TestCase(true)]
        [TestCase(false)]
        public void FromNight_TheKeyAndBreadReachThePathOnce(bool tookBread)
        {
            Assert.IsFalse(morning.PutShoesOn() || morning.Talk() || morning.EnterPath());
            run.Solve(StoryFactIds.NightWindows);
            Assert.IsFalse(morning.Talk());
            Assert.IsTrue(morning.PutShoesOn());
            if (tookBread) Assert.IsTrue(morning.TakeBread());
            int count = 0;
            morning.KeyGiven += () => count++;
            Assert.IsTrue(morning.Talk());
            Assert.IsFalse(morning.CanLeave || morning.EnterPath());
            Assert.IsEmpty(morning.pocket.Items);
            EndDialogue();
            Assert.IsTrue(morning.CanLeave && run.Solved(MorningKeySequence.Bread));
            Assert.IsTrue(morning.Talk());
            Assert.AreSame(morning.reminder, morning.dialogue.CurrentSequence);
            EndDialogue();
            Assert.AreEqual(1, count);
            Assert.AreEqual(1, morning.pocket.Items.Count);
            Assert.IsTrue(morning.EnterPath());
            Assert.IsFalse(morning.title.interactable || morning.title.blocksRaycasts || UIOverlayGate.IsLocked(overlay));
            Assert.AreEqual("MIST & ECHO", morning.lettering.text);
            Assert.AreEqual(0, MorningKeySequence.Opacity(0));
            Assert.AreEqual(1, MorningKeySequence.Opacity(2));
            Assert.AreEqual(0, MorningKeySequence.Opacity(5));
            Assert.IsFalse(morning.EnterPath());
            string testSlot = Path.Combine(Application.temporaryCachePath, "Morning-" + System.Guid.NewGuid().ToString("N") + ".json");
            try
            {
                SaveSystem.Write(run, testSlot);
                var restored = SaveSystem.Read(SceneLoader.Shore, testSlot);
                Assert.IsTrue(morning.pocket.ImportIds(restored.itemIds));
                Assert.IsTrue(morning.Bind(restored));
                Assert.IsTrue(morning.CanLeave);
                Assert.IsFalse(morning.EnterPath());
                Assert.AreEqual(1, restored.itemIds.Count);
                Assert.AreEqual(1, morning.pocket.Items.Count);
                Assert.AreEqual(PrologueStages.MorningKeyGiven, restored.prologueStage);
            }
            finally { if (File.Exists(testSlot)) File.Delete(testSlot); }
        }

        [Test]
        public void InterruptedFarewell_NoKeyNoTitle()
        {
            run.Solve(StoryFactIds.NightWindows);
            morning.PutShoesOn();
            Assert.IsTrue(morning.Talk());
            morning.enabled = false;
            EndDialogue();
            Assert.IsFalse(run.Solved(StoryFactIds.MorningKeyGiven) || run.Solved(StoryFactIds.TitleShown));
            Assert.IsEmpty(morning.pocket.Items);
        }
    }
}
#endif
