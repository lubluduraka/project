#if UNITY_EDITOR
using System.Collections.Generic;
using MistAndEcho.Core;
using MistAndEcho.Narrative;
using MistAndEcho.Puzzles;
using NUnit.Framework;
using UnityEngine;

namespace MistAndEcho.Tests.PlayMode
{
    public sealed class Task25AtticPlayModeTests : EpisodeFixture
    {
        private AtticShutterExperiment attic;
        private Transform feet;
        private readonly List<string> cues=new();

        [SetUp]
        public void Prepare()
        {
            attic=root.AddComponent<AtticShutterExperiment>();
            feet=Point("Feet");attic.shoeMarks=Point("Marks");attic.cup=Point("Cup");attic.board=Point("Board");
            attic.shutter=Point("Shutter");attic.seaLight=Point("Sea").gameObject;
            attic.distantFire=Point("Fire").gameObject;attic.halfPhoto=Point("Photo").gameObject;
            attic.right=Item("Photo_Ashwick_B");attic.sill=Line("25_Sill");
            attic.Bind(state,pocket,talk,overlay);
            cues.Clear();attic.Cue+=cues.Add;
        }

        [Test]
        public void ResetByLeavingOrEarlyOpeningAndPause()
        {
            feet.position=Vector3.right;Assert.IsFalse(attic.Toggle(feet));
            feet.position=Vector3.zero;Assert.IsTrue(attic.Toggle(feet));attic.Advance(3);attic.Toggle(feet);
            Assert.AreEqual(0,attic.Seconds);Assert.IsFalse(attic.Take());
            attic.Toggle(feet);attic.Advance(7);feet.position=Vector3.forward;attic.Advance(1.1f);
            Assert.IsFalse(attic.Closed);Assert.IsFalse(attic.Complete);
            feet.position=Vector3.zero;attic.Toggle(feet);
            UIOverlayGate.Acquire(overlay,attic);
            try{attic.Advance(21);Assert.AreEqual(0,attic.Seconds);}
            finally{UIOverlayGate.Release(overlay,attic);}
            attic.Advance(8);
            Assert.IsTrue(attic.seaLight.activeSelf);Assert.IsTrue(attic.distantFire.activeSelf);
            attic.Advance(1.5f);Assert.IsFalse(attic.seaLight.activeSelf);Assert.IsTrue(attic.distantFire.activeSelf);
            Assert.IsFalse(attic.Complete);Assert.IsTrue(attic.Toggle(feet));
            Assert.IsTrue(attic.Complete);Assert.Greater(Quaternion.Angle(attic.cup.localRotation,Quaternion.identity),179);
            Finish(); attic.Advance(8.1f); CollectionAssert.Contains(cues,"cat");
            Assert.IsTrue(attic.Take());Assert.IsFalse(attic.Take());
            attic.Bind(state,pocket,talk,overlay);
            Assert.IsFalse(attic.CanInteract());Assert.IsFalse(attic.Take());
        }

        [TestCase(true)]
        [TestCase(false)]
        public void BothFloorsGiveExactlyOneFullPicture(bool atticFirst)
        {
            var cellar=root.AddComponent<CellarPumpPuzzle>();
            cellar.left=Item("Photo_Ashwick_A");cellar.Bind(state,pocket,talk,overlay);
            void Attic()
            {
                attic.Toggle(feet);attic.Advance(8);attic.Toggle(feet);Finish();Assert.IsTrue(attic.Take());
            }
            void Cellar()
            {
                cellar.Use(CellarPumpPuzzle.ActionId.Inflow);cellar.Use(CellarPumpPuzzle.ActionId.Handle);
                cellar.Advance(3);cellar.Use(CellarPumpPuzzle.ActionId.Handle);cellar.Advance(1);
                Assert.IsTrue(cellar.Use(CellarPumpPuzzle.ActionId.Envelope));
            }
            if(atticFirst){Attic();Cellar();}else{Cellar();Attic();}
            CollectionAssert.AreEqual(new[]{"Photo_Ashwick_Full"},pocket.ExportIds());
            Assert.IsFalse(attic.Take());Assert.IsFalse(cellar.Use(CellarPumpPuzzle.ActionId.Envelope));
        }
    }
}
#endif
