#if UNITY_EDITOR
using System.Collections.Generic;
using MistAndEcho.Core;
using MistAndEcho.Narrative;
using MistAndEcho.Puzzles;
using NUnit.Framework;
using UnityEngine;
using Id=MistAndEcho.Puzzles.CellarPumpPuzzle.ActionId;

namespace MistAndEcho.Tests.PlayMode
{
    public sealed class Task45CellarPlayModeTests : EpisodeFixture
    {
        private CellarPumpPuzzle room;
        private readonly List<string> events=new();

        [SetUp]
        public void Place()
        {
            room=root.AddComponent<CellarPumpPuzzle>(); room.water=Point("water");room.lever=Point("lever");
            room.envelope=Point("envelope").gameObject;room.proof=Point("proof").gameObject;
            room.left=Item("Photo_Ashwick_A"); room.Bind(state,pocket,talk,overlay);
            events.Clear();room.Cue += events.Add; room.InRoom=true;
        }

        [Test]
        public void OpenWaterReturnsThenStepsAllowLeavingAndRestoring()
        {
            Assert.IsFalse(room.Use(Id.Envelope));
            Assert.IsTrue(room.Use(Id.Handle)); room.Advance(.21f);
            Assert.Less(room.water.localPosition.y,0);room.Advance(.6f);
            Assert.AreEqual(6,room.Level);Assert.AreEqual(0,room.water.localPosition.y,.001f);
            Assert.IsTrue(room.Use(Id.Inflow));
            Assert.IsTrue(room.Use(Id.Handle));
            Assert.AreEqual(3,room.Level);
            Assert.IsFalse(room.Use(Id.Envelope));
            Assert.IsFalse(UIOverlayGate.IsLocked(overlay));
            room.InRoom=false;room.Advance(4);
            CollectionAssert.DoesNotContain(events,"ash");
            room.Bind(JsonUtility.FromJson<GameStateManager>(JsonUtility.ToJson(state)),pocket,talk,overlay);
            Assert.AreEqual(3,room.Level);
            Assert.IsTrue(room.Use(Id.Handle));room.Advance(.7f);
            Assert.IsTrue(room.Use(Id.Envelope));Assert.IsTrue(room.Use(Id.Proof));
            Assert.IsTrue(room.Use(Id.Handle));Assert.IsFalse(room.Use(Id.Envelope));
            Assert.IsTrue(pocket.HasItem("Photo_Ashwick_A")); Assert.AreEqual(1,pocket.Items.Count);
            CollectionAssert.AreEqual(new[]{"flood","steps","back","mustache","dry"},events);
        }

        [Test]
        public void AtticFirstBoardRecognisedThenOneFullPhoto()
        {
            state.Solve(StoryFactIds.AtticExperiment);
            pocket.AddItem(Item("Photo_Ashwick_B"));
            room.Use(Id.Inflow);room.Use(Id.Handle);room.Advance(3);
            CollectionAssert.AreEqual(new[]{"steps","again","ash"},events);
            room.Use(Id.Handle);room.Advance(.7f);room.Use(Id.Envelope);
            Assert.IsTrue(pocket.HasItem("Photo_Ashwick_Full"));
            Assert.IsFalse(room.envelope.activeSelf);Assert.IsTrue(room.proof.activeSelf);
            room.Bind(state,pocket,talk,overlay);
            Assert.IsFalse(room.Use(Id.Envelope));Assert.IsTrue(room.Use(Id.Proof));
            Assert.AreEqual(1,pocket.Items.Count);
        }
    }
}
#endif
