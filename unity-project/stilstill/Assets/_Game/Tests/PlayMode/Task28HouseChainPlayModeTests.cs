#if UNITY_EDITOR
using MistAndEcho.Core;
using MistAndEcho.Evidence;
using MistAndEcho.Interaction;
using MistAndEcho.Narrative;
using MistAndEcho.Puzzles;
using NUnit.Framework;
using UnityEngine;

namespace MistAndEcho.Tests.PlayMode
{
    public sealed class Task28HouseChainPlayModeTests:EpisodeFixture
    {
        [TestCase(true,true)] [TestCase(true,false)] [TestCase(false,true)] [TestCase(false,false)]
        public void TwoFloorsEitherOrderEarlyOrLateBoxToPort(bool early,bool atticFirst)
        {
            var key=Item("Key_TowerPath");var farewell=Read<EvidenceItemSO>("ScriptableObjects/Quests/EV_Farewell.asset");
            pocket.AddItem(Item("Key_ShoreGate"));var ctx=new PlayerContext(root,null,null);
            var box=root.AddComponent<CipherBoxPuzzle>();box.rewardEvidence=key;
            box.onSolved.AddListener(()=>{state.Solve(StoryFactIds.HouseBox);pocket.AddItem(farewell);});
            void Box(){box.Interact(ctx);Assert.IsTrue(box.TrySubmitCode("417"));}
            if(early)Box();
            var cellar=root.AddComponent<CellarPumpPuzzle>();cellar.left=Item("Photo_Ashwick_A");cellar.Bind(state,pocket,talk,overlay);
            var attic=root.AddComponent<AtticShutterExperiment>();var feet=Point("Feet");attic.shoeMarks=Point("Marks");
            attic.cup=Point("Cup");attic.board=Point("Board");attic.shutter=Point("Shutter");attic.seaLight=Point("Sea").gameObject;
            attic.distantFire=Point("Fire").gameObject;attic.halfPhoto=Point("Photo").gameObject;attic.right=Item("Photo_Ashwick_B");
            attic.sill=Line("25_Sill");attic.Bind(state,pocket,talk,overlay);
            void Cellar(){cellar.Use(CellarPumpPuzzle.ActionId.Inflow);cellar.Use(CellarPumpPuzzle.ActionId.Handle);cellar.Advance(3);
                cellar.Use(CellarPumpPuzzle.ActionId.Handle);cellar.Advance(1);Assert.IsTrue(cellar.Use(CellarPumpPuzzle.ActionId.Envelope));}
            void Attic(){attic.Toggle(feet);attic.Advance(8);attic.Toggle(feet);Finish();Assert.IsTrue(attic.Take());}
            if(atticFirst){Attic();Cellar();}else{Cellar();Attic();}
            var frames=Object.Instantiate(Read<GameObject>("Prefabs/Expansion/House/PF_PhotoAlignment.prefab"),root.transform).GetComponent<PhotoAlignmentPuzzle>();
            frames.Bind(state,pocket,overlay);var k=root.AddComponent<AprilKitchenSequence>();k.memory=Line("46_April");k.Bind(state,pocket,talk);
            frames.onAligned.AddListener(k.OnFramesAligned);Assert.IsTrue(frames.Open());frames.Choose(PhotoAlignmentPuzzle.Frame.Swallow);
            frames.Flip();Assert.IsTrue(frames.Align());Finish();if(!early)Box();
            var prefab=Object.Instantiate(Read<GameObject>("Prefabs/Expansion/Dialogue/PF_WitnessView.prefab"),root.transform);
            var n=prefab.GetComponent<NeighbourWitnessDialogue>();n.channel=bus;n.Bind(state,pocket,talk);
            prefab.GetComponent<DialogueInteractable>().Interact(ctx);Assert.AreSame(n.firstWithPhoto,talk.CurrentSequence);Finish();
            var sign=root.AddComponent<SignBurlapInteractable>();sign.sacking=Point("Sacking").gameObject;sign.lettering=Point("Lettering").gameObject;sign.Bind(state);
            sign.Interact(ctx);sign.Interact(ctx);Assert.IsTrue(sign.lettering.activeSelf);Assert.IsFalse(sign.sacking.activeSelf);
            var gate=root.AddComponent<KeyLockInteractable>();gate.requiredKey=key;gate.consumeKeyOnUnlock=true;gate.onUnlocked.AddListener(()=>state.Solve(StoryFactIds.HouseGate));
            Assert.IsFalse(SignBurlapInteractable.MayPass(state,pocket));state.Capture(pocket);gate.Interact(ctx);
            Assert.IsTrue(SignBurlapInteractable.MayPass(state,pocket));Assert.IsFalse(pocket.HasItem(key));Assert.IsTrue(pocket.HasItem("Key_ShoreGate"));
            state.Capture(pocket);var reload=JsonUtility.FromJson<GameStateManager>(JsonUtility.ToJson(state));sign.Bind(reload);
            Assert.IsFalse(sign.CanInteract());Assert.IsTrue(SignBurlapInteractable.MayPass(reload,pocket));Assert.IsFalse(UIOverlayGate.IsLocked(overlay));
        }
    }
}
#endif
