#if UNITY_EDITOR
using System.Collections;
using MistAndEcho.Core;
using MistAndEcho.Interaction;
using MistAndEcho.Narrative;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace MistAndEcho.Tests.PlayMode
{
    public sealed class Task26WitnessViewPlayModeTests : EpisodeFixture
    {
        private NeighbourWitnessDialogue neighbour;
        private DialogueInteractable witness;

        [SetUp]
        public void StartWitness()
        {
            var source = Read<GameObject>("Prefabs/Expansion/Dialogue/PF_WitnessView.prefab");
            var instance = Object.Instantiate(source,root.transform);
            neighbour = instance.GetComponent<NeighbourWitnessDialogue>();
            witness = instance.GetComponent<DialogueInteractable>();
            neighbour.channel = bus;
            neighbour.Bind(state, pocket, talk);
        }

        [UnityTest]
        public IEnumerator StreetThenPhotoThenConfirmationAndContinue()
        {
            witness.Interact(null);
            Assert.AreSame(neighbour.first,talk.CurrentSequence);
            Assert.IsTrue(UIOverlayGate.IsLocked(overlay));
            yield return new WaitForSeconds(.46f);
            Assert.Less(neighbour.pin.localPosition.y, .53f);
            Assert.IsFalse(state.Solved(StoryFactIds.HouseWitness));
            Finish();
            Assert.IsTrue(state.Solved(StoryFactIds.HouseWitness));
            Assert.IsFalse(neighbour.pin.gameObject.activeSelf);
            Assert.IsFalse(state.Solved(StoryFactIds.AddressKnown));
            witness.Interact(null);
            Assert.AreSame(neighbour.repeat,talk.CurrentSequence);
            Finish();
            pocket.AddItem(Item("Photo_Ashwick_Full"));
            witness.Interact(null);
            Assert.AreSame(neighbour.afterPhoto,talk.CurrentSequence);
            Finish();
            Assert.IsTrue(state.Solved(StoryFactIds.AddressKnown));
            Assert.IsTrue(state.Solved(NeighbourWitnessDialogue.Confirmed));
            Assert.IsFalse(UIOverlayGate.IsLocked(overlay));
            state.Capture(pocket);
            pocket.RemoveItem(Item("Photo_Ashwick_Full"));
            neighbour.Bind(state,pocket,talk);
            Assert.AreSame(neighbour.afterPhoto,neighbour.Selected);
        }

        [Test]
        public void FullPhotoBeforeFirstTalkDoesNotEraseTestimony()
        {
            pocket.AddItem(Item("Photo_Ashwick_Full"));
            witness.Interact(null);
            Assert.AreSame(neighbour.firstWithPhoto, talk.CurrentSequence);
            Assert.IsFalse(state.Solved(StoryFactIds.HouseWitness));
            Finish();
            Assert.IsTrue(state.Solved(StoryFactIds.HouseWitness));
            Assert.IsTrue(state.Solved(StoryFactIds.AddressKnown));
            Assert.IsFalse(UIOverlayGate.IsLocked(overlay));
        }

        [UnityTest]
        public IEnumerator ReplacingConversationDoesNotConfirmAnything()
        {
            witness.Interact(null);
            talk.StartDialogue(Line("26_Reminder"));
            yield return null;
            Finish();
            Assert.IsFalse(state.Solved(StoryFactIds.HouseWitness));
            Assert.AreSame(neighbour.first,neighbour.Selected);
        }
    }
}
#endif
