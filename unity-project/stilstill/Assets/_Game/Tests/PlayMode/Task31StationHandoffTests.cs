#if UNITY_EDITOR
using MistAndEcho.Core;
using MistAndEcho.Narrative;
using MistAndEcho.Puzzles;
using NUnit.Framework;
using UnityEngine;

namespace MistAndEcho.Tests.PlayMode
{
    public sealed class Task31StationHandoffTests:EpisodeFixture
    {
        [TestCase(true)][TestCase(false)]
        public void WaitOrCancelRegardlessOfOrder28(bool readLedger)
        {
            if(readLedger)state.Solve(StoryFactIds.Ledger);
            var b=root.AddComponent<StationWaitingBench>();b.floodedWater=Point("Water").gameObject;b.waterBarrier=Point("Deep water gate").gameObject;
            b.wetStones=Point("Causeway").gameObject;b.wrappedBread=Point("Bread").gameObject;b.hourHand=Point("Hours");b.minuteHand=Point("Minutes");
            b.Bind(state,overlay);Assert.IsTrue(b.waterBarrier.activeSelf);Assert.IsFalse(b.wetStones.activeSelf);var before=b.hourHand.localRotation;
            b.Interact(null);Assert.IsTrue(b.wrappedBread.activeSelf);b.Stand();Assert.IsFalse(b.Drained);Assert.IsFalse(UIOverlayGate.IsLocked(overlay));
            b.Interact(null);Assert.IsTrue(b.Sleep());Assert.IsFalse(b.Sleep());Assert.IsTrue(state.Solved(StoryFactIds.Ebb));Assert.IsTrue(state.Solved(StoryFactIds.TideDrained));
            var reload=JsonUtility.FromJson<GameStateManager>(JsonUtility.ToJson(state));b.Bind(reload,overlay);
            Assert.AreEqual(readLedger,reload.Solved(StoryFactIds.Ledger));Assert.IsFalse(b.CanInteract());Assert.IsFalse(b.waterBarrier.activeSelf);
            Assert.IsFalse(b.floodedWater.activeSelf);Assert.IsTrue(b.wetStones.activeSelf);Assert.IsFalse(b.wrappedBread.activeSelf);
            Assert.Greater(Quaternion.Angle(before,b.hourHand.localRotation),20);Assert.Less(Quaternion.Angle(b.minuteHand.localRotation,Quaternion.Euler(0,0,-48)),.1f);
        }
        [Test] public void TicketEchoMarksAfterLastLineAndDropsPencilOnce()
        {
            var e=root.AddComponent<StationTicketEcho>();e.pencil=Point("pencil");e.echo=Line("29_TicketEcho");e.Bind(state,talk);
            var start=e.pencil.localPosition;e.Interact(null);Assert.IsFalse(state.Solved(StationTicketEcho.Heard));Finish();
            Assert.IsTrue(state.Solved(StationTicketEcho.Heard));Assert.AreEqual(start+e.pencilDrop,e.pencil.localPosition);
            e.Bind(JsonUtility.FromJson<GameStateManager>(JsonUtility.ToJson(state)),talk);e.Interact(null);Assert.IsNull(talk.CurrentSequence);
            Assert.AreEqual(start+e.pencilDrop,e.pencil.localPosition);
        }
    }
}
#endif
