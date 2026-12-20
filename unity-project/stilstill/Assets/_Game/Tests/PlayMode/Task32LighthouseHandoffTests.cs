#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using MistAndEcho.Core;
using MistAndEcho.Evidence;
using MistAndEcho.Interaction;
using MistAndEcho.Narrative;
using MistAndEcho.Puzzles;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace MistAndEcho.Tests.PlayMode
{
    public sealed class Task32LighthouseHandoffTests:EpisodeFixture
    {
        [UnityTest]
        public IEnumerator CacheFirstCallsWitnessDownOnceAndUsesSameCopyAfterBypass()
        {
            var w=root.AddComponent<KeeperCoatWitness>();w.testimony=Line("47_Coat");w.upstairs=Point("Up").gameObject;
            w.stairs=Point("Stairs").gameObject;w.orderCopy=Point("Order").gameObject;w.Bind(state,talk,overlay);
            var box=root.AddComponent<CipherBoxPuzzle>();box.targetCode="071";var c=root.AddComponent<LighthouseFirstCompartment>();
            c.Bind(state,pocket,talk);box.onSolved.AddListener(c.LidOpened);box.Interact(new PlayerContext(root,null,null));
            Assert.IsFalse(box.TrySubmitCode("070"));Assert.IsTrue(box.TrySubmitCode("071"));yield return null;
            Assert.AreSame(w.testimony,talk.CurrentSequence);Assert.IsTrue(w.stairs.activeSelf);Finish();
            Assert.IsTrue(w.orderCopy.activeSelf);w.Interact(null);yield return null;Assert.IsNull(talk.CurrentSequence);
            Assert.IsFalse(state.Solved(StoryFactIds.Ledger));Assert.IsTrue(state.Solved(StoryFactIds.TowerWitness));
        }

        [TestCase("Together")] [TestCase("Late")] [TestCase("Missed")] [TestCase("")]
        public void WitnessFirstDentMemoryManualTicketAcrossReloads(string photo)
        {
            state.swingPhotoState=photo;state.Solve(StoryFactIds.Ledger);var w=root.AddComponent<KeeperCoatWitness>();
            w.orderCopy=Point("Copy").gameObject;w.testimony=Line("47_Coat");w.Bind(state,talk,overlay);
            w.Interact(null);Finish();Assert.IsFalse(w.orderCopy.activeSelf);
            var c=root.AddComponent<LighthouseFirstCompartment>();c.lamp=Read<EvidenceItemSO>("ScriptableObjects/Quests/EV_Photo_Lamp.asset");c.letterHalf=Item("BurnedLetter_Part2");
            c.explanation=Line("48_Letter");c.Bind(state,pocket,talk);Assert.AreEqual(photo==""?"Missed":photo,c.ChildhoodPhoto);
            pocket.AddItem(Item("BurnedLetter_Part1"));Assert.IsFalse(c.TakeContents());c.LidOpened();Assert.IsTrue(c.TakeContents());
            Assert.IsFalse(c.TakeContents());Assert.IsTrue(pocket.HasItem("BurnedLetter_Combined"));Assert.IsFalse(c.InspectDent());
            Assert.IsTrue(c.ExplainLetter());Finish();Assert.IsFalse(c.ExplainLetter());var m=root.AddComponent<ThursdayMemoryPlayback>();
            m.script=Line("49_Thursday");m.pastSet=Point("Past").gameObject;m.Bind(state);c.onDent.AddListener(m.Begin);
            Assert.IsTrue(c.InspectDent());Assert.IsTrue(m.Playing);
            float old=Time.timeScale;try{Time.timeScale=0;int b=m.Beat;m.Advance(1000);Assert.AreEqual(b,m.Beat);}finally{Time.timeScale=old;}
            m.enabled=false;Assert.IsFalse(state.Solved(ThursdayMemoryPlayback.Seen));Assert.IsFalse(m.pastSet.activeSelf);
            m.enabled=true;Assert.IsTrue(c.InspectDent());var beats=new List<int>();m.onBeat.AddListener(beats.Add);m.Advance(1000);
            Assert.IsFalse(m.Playing);Assert.AreEqual(m.script.Lines.Count-1,beats.Count);Assert.IsTrue(state.Solved(ThursdayMemoryPlayback.Seen));Assert.IsFalse(state.Solved(StoryFactIds.Truth));
            var r=root.AddComponent<LighthouseTicketReveal>();r.confession=Line("32_Confession");r.afterReading=Line("32_Ticket");r.ticket=Item("ReturnTicket");r.dawnDoor=Point("Dawn").gameObject;
            GameStateManager Reload(GameStateManager s)=>JsonUtility.FromJson<GameStateManager>(JsonUtility.ToJson(s));
            var afterMemory=Reload(state);r.Bind(afterMemory,pocket,talk,overlay);Assert.IsFalse(r.OpenByHand());Assert.IsEmpty(r.Face);Assert.IsEmpty(r.Fold);
            r.BeginConfession();Assert.IsFalse(afterMemory.Solved(StoryFactIds.Truth));Finish();Assert.IsTrue(r.Ready);
            var afterTruth=Reload(afterMemory);r.Bind(afterTruth,pocket,talk,overlay);r.BeginConfession();Assert.IsNull(talk.CurrentSequence);
            Assert.IsFalse(r.Reading);Assert.IsFalse(pocket.HasItem("ReturnTicket"));Assert.IsFalse(r.dawnDoor.activeSelf);
            Assert.IsTrue(r.OpenByHand());Assert.IsTrue(r.Reading);r.FinishReading();Finish();Assert.IsTrue(pocket.HasItem("ReturnTicket"));
            Assert.IsTrue(r.dawnDoor.activeSelf);Assert.IsFalse(r.OpenByHand());r.Bind(Reload(afterTruth),pocket,talk,overlay);
            Assert.IsFalse(r.Reading);Assert.IsTrue(r.dawnDoor.activeSelf);Assert.IsFalse(UIOverlayGate.IsLocked(overlay));
        }
    }
}
#endif
