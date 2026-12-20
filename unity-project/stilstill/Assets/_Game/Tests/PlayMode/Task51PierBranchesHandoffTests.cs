#if UNITY_EDITOR
using System.Linq;
using MistAndEcho.Core;
using MistAndEcho.Narrative;
using NUnit.Framework;
using UnityEngine;

namespace MistAndEcho.Tests.PlayMode
{
    public sealed class Task51PierBranchesHandoffTests:EpisodeFixture
    {
        [TestCase("Together",true,false)] [TestCase("Late",true,true)] [TestCase("Missed",true,false)]
        [TestCase("Together",false,true)] [TestCase("Late",false,false)] [TestCase("",false,false)]
        public void ConfirmCancelReturnAndContinueStayOnOneBranch(string snap,bool porch,bool jar)
        {
            state.swingPhotoState=snap;if(jar)state.Solve(StoryFactIds.SwingJar);
            var ids=new[]{"Key_ShoreGate","ColdLighter","Photo_Ashwick_Full","BurnedLetter_Combined","ReturnTicket"};
            pocket.catalog=ids.Select(Item).ToArray();foreach(var id in ids)pocket.AddItem(Item(id));
            var c=root.AddComponent<PierBranchChoice>();c.Bind(state,overlay);Assert.IsFalse(c.CanInteract());state.Solve(StoryFactIds.Truth);
            Assert.IsFalse(c.CanInteract());state.Solve(StoryFactIds.TicketInspected);Assert.AreEqual(snap==""?"Missed":snap,c.ChildhoodPhoto);
            c.Interact(null);c.Cancel();CollectionAssert.AreEquivalent(ids,pocket.ExportIds());Assert.IsEmpty(state.endingChoice);
            c.Interact(null);Assert.IsTrue(c.Confirm(porch));Assert.IsFalse(c.Confirm(!porch));Assert.IsFalse(state.epilogueCompleted);
            var a=root.AddComponent<PorchEpilogueActions>();var b=root.AddComponent<NextDepartureActions>();
            void Reload(){state.Capture(pocket);state=JsonUtility.FromJson<GameStateManager>(JsonUtility.ToJson(state));Assert.IsTrue(pocket.ImportIds(state.itemIds));
                c.Bind(state,overlay);a.Bind(state,pocket);b.Bind(state,pocket);Assert.IsFalse(c.CanInteract());}
            Reload();if(porch){
                Assert.IsFalse(b.Burn());Assert.IsFalse(a.KnockByHand());Assert.IsTrue(a.ReturnKey());Reload();Assert.IsFalse(a.ReturnKey());
                Assert.AreEqual(jar,a.TakeJar());Assert.IsTrue(a.FinishNeighbourConversation());Assert.IsTrue(a.KnockByHand());Assert.IsTrue(a.ShowTitleAfterBolt());
            }else{
                Assert.IsFalse(a.ReturnKey());Assert.IsTrue(b.Burn());Reload();Assert.IsTrue(pocket.HasItem("Key_ShoreGate"));Assert.IsFalse(b.Burn());
                Assert.IsFalse(b.GiveKeyToFisherman());Assert.IsTrue(b.LeaveUnderPier());Reload();Assert.IsTrue(b.GiveKeyToFisherman());Reload();
                Assert.IsFalse(b.GiveKeyToFisherman());Assert.IsFalse(b.ShowTitleAfterPeel());Assert.IsTrue(b.SwapKnives());Assert.IsTrue(b.ShowTitleAfterPeel());
            }
            Reload();CollectionAssert.AreEquivalent(new[]{"ColdLighter"},pocket.ExportIds());Assert.IsTrue(state.epilogueCompleted);
            Assert.IsFalse(a.ShowTitleAfterBolt());Assert.IsFalse(b.ShowTitleAfterPeel());Assert.IsFalse(UIOverlayGate.IsLocked(overlay));
        }
    }
}
#endif
