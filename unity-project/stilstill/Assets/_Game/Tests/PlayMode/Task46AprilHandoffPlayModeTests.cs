#if UNITY_EDITOR
using System.Collections;
using MistAndEcho.Core;
using MistAndEcho.Interaction;
using MistAndEcho.Narrative;
using MistAndEcho.Puzzles;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace MistAndEcho.Tests.PlayMode
{
    public sealed class Task46AprilHandoffPlayModeTests : EpisodeFixture
    {
        [TestCase(true)] [TestCase(false)]
        public void CodeAndFrameOrderRemainIndependent(bool boxFirst)
        {
            var ctx=new PlayerContext(root,null,null);
            var box=root.AddComponent<CipherBoxPuzzle>();
            box.rewardEvidence=Item("Key_TowerPath");
            var farewell=Read<MistAndEcho.Evidence.EvidenceItemSO>("ScriptableObjects/Quests/EV_Farewell.asset");
            box.onSolved.AddListener(()=>{if(state.Solve(StoryFactIds.HouseBox)) pocket.AddItem(farewell);});
            pocket.AddItem(Item("Key_ShoreGate"));
            var p=Object.Instantiate(Read<GameObject>("Prefabs/Expansion/House/PF_PhotoAlignment.prefab"),root.transform).GetComponent<PhotoAlignmentPuzzle>();
            p.Bind(state,pocket,overlay);
            var kitchen=root.AddComponent<AprilKitchenSequence>();
            kitchen.memory=Line("46_April"); kitchen.Bind(state,pocket,talk);
            p.onAligned.AddListener(kitchen.OnFramesAligned);
            void OpenBox() {
                box.Interact(ctx);Assert.IsFalse(box.TrySubmitCode("174"));Assert.IsTrue(box.TrySubmitCode("417"));
                Assert.IsFalse(box.TrySubmitCode("417"));
            }
            if(boxFirst) OpenBox();
            Assert.IsFalse(kitchen.CanInteract());pocket.AddItem(Item("Photo_Ashwick_A"));pocket.AddItem(Item("Photo_Ashwick_B"));
            Assert.IsTrue(p.Open()); p.Choose(PhotoAlignmentPuzzle.Frame.Swallow);p.Flip();Assert.IsTrue(p.Align());
            Assert.AreSame(kitchen.memory,talk.CurrentSequence);Assert.IsFalse(state.Solved(AprilKitchenSequence.Completed));
            Finish();Assert.IsTrue(state.Solved(AprilKitchenSequence.Completed));Assert.IsFalse(UIOverlayGate.IsLocked(overlay));
            if(!boxFirst) OpenBox();
            CollectionAssert.AreEquivalent(new[]{"Key_ShoreGate","Key_TowerPath","Photo_Ashwick_Full","Farewell"},pocket.ExportIds());
            state.Capture(pocket);
            var restored=JsonUtility.FromJson<GameStateManager>(JsonUtility.ToJson(state));kitchen.Bind(restored,pocket,talk);
            kitchen.Interact(ctx);Assert.IsNull(talk.CurrentSequence);Assert.IsTrue(restored.Solved(StoryFactIds.HouseBox));
        }
        [UnityTest]
        public IEnumerator InterruptedOrBusyCanRetryWithoutOpeningBox()
        {
            var k=root.AddComponent<AprilKitchenSequence>();k.memory=Line("46_April");k.Bind(state,pocket,talk);
            state.Solve(AprilKitchenSequence.FramesAligned);pocket.AddItem(Item("Photo_Ashwick_Full"));
            Assert.IsTrue(talk.StartDialogue(Line("26_Reminder")));k.OnFramesAligned();Finish();
            Assert.IsFalse(state.Solved(AprilKitchenSequence.Completed)); k.OnFramesAligned();Assert.AreSame(k.memory,talk.CurrentSequence);
            talk.enabled=false;yield return null; talk.enabled=true;
            Assert.IsFalse(state.Solved(AprilKitchenSequence.Completed));k.Interact(null);Finish();
            Assert.IsTrue(state.Solved(AprilKitchenSequence.Completed));Assert.IsFalse(state.Solved(StoryFactIds.HouseBox));
        }
    }
}
#endif
