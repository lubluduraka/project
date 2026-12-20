using MistAndEcho.Core;
using MistAndEcho.Evidence;
using MistAndEcho.Interaction;
using UnityEngine;

namespace MistAndEcho.Narrative
{
    // Binds the existing witness component. The quest still owns its checkpoint and HUD.
    [RequireComponent(typeof(DialogueInteractable))]
    public sealed class NeighbourWitnessDialogue : MonoBehaviour
    {
        public const string FullPhoto = "Photo_Ashwick_Full", Confirmed = "house.address_confirmed";
        public DialogueSequenceSO first, repeat, firstWithPhoto, afterPhoto;
        public DialogueEventChannelSO channel;
        public Transform pin, pocket, pillow, basket;
        public DialogueSequenceSO Selected { get; private set; }
        private DialogueInteractable witness;
        private DialogueManager dialogue;
        private GameStateManager state;
        private EvidenceInventory items;
        private DialogueSequenceSO playing;
        private bool firstVisit, sawPhoto;
        private float clock;
        private Vector3 pinHome, linenHome, linenScale;
        private Quaternion linenRotation, pinRotation;
        private bool cached;

        public DialogueSequenceSO Select(bool met, bool photo) =>
            photo ? (met ? afterPhoto : firstWithPhoto) : (met ? repeat : first);

        public void Bind(GameStateManager progress, EvidenceInventory inventory, DialogueManager manager)
        {
            Unhook();
            state = progress; items = inventory; dialogue = manager;
            witness = GetComponent<DialogueInteractable>();
            if (!cached && pin && pillow && pocket && basket)
            {
                pinHome = pin.localPosition; pinRotation = pin.localRotation;
                linenHome = pillow.localPosition; linenScale = pillow.localScale;
                linenRotation = pillow.localRotation; cached = true;
            }
            Hook();
        }

        private void Hook()
        {
            if (!isActiveAndEnabled || !witness || !channel || state == null || !items || !dialogue) return;
            items.InventoryChanged += Refresh;
            state.ProgressChanged += Refresh;
            dialogue.DialogueStarted += Started;
            dialogue.DialogueCompleted += Completed;
            Refresh();
        }

        private void Refresh()
        {
            if (playing) return;
            bool met = state.Solved(StoryFactIds.HouseWitness);
            bool photo = items.HasItem(FullPhoto) || state.collectedIds.Contains(FullPhoto);
            Selected = Select(met, photo);
            witness.Configure("Поговорить", Selected, channel);
            witness.SetPromptKey("ep26.talk");
            witness.RestoreInteractionState(met);
            Pose(met ? 3f : 0f);
        }

        private void Started(DialogueSequenceSO sequence)
        {
            if (sequence != Selected || !witness.HasInteracted) return;
            playing = sequence;
            firstVisit = sequence == first || sequence == firstWithPhoto;
            sawPhoto = sequence == firstWithPhoto || sequence == afterPhoto;
            clock = 0f;
        }

        private void Completed(DialogueSequenceSO sequence)
        {
            if (!playing || sequence != playing) return;
            playing = null;
            state.Solve(StoryFactIds.HouseWitness);
            if (sawPhoto)
            {
                state.Solve(StoryFactIds.AddressKnown);
                state.Solve(Confirmed);
            }
            Refresh();
        }

        private void Update()
        {
            if (!playing) return;
            if (!dialogue || dialogue.CurrentSequence != playing)
            {
                playing = null;
                Refresh();
                return;
            }
            if (firstVisit) Pose(clock += Time.deltaTime);
        }

        private void Pose(float time)
        {
            if (!cached) return;
            var ground = new Vector3(pinHome.x - .096f, .046f, pinHome.z - .18f);
            pin.localPosition = time < .51f
                ? Vector3.Lerp(pinHome, ground, time*time / .2601f)
                : Vector3.Lerp(ground, pocket.localPosition, Mathf.SmoothStep(0,1,(time-.77f)/.72f));
            pin.localRotation = pinRotation * Quaternion.Euler(0,0,Mathf.Min(time,1.43f)*425);
            pin.gameObject.SetActive(time < 1.49f);
            float a = Mathf.SmoothStep(0,1,(time-1.42f)/.48f);
            float b = Mathf.SmoothStep(0,1,(time-2.04f)/.49f);
            pillow.localPosition = Vector3.Lerp(linenHome,basket.localPosition,(a+b)*.5f);
            pillow.localScale = Vector3.Scale(linenScale,new Vector3(1-.5f*b,1-.5f*a,1+a+b));
            pillow.localRotation = linenRotation * Quaternion.Euler(90*b,0,0);
        }

        private void Unhook()
        {
            if (items) items.InventoryChanged -= Refresh;
            if (state != null) state.ProgressChanged -= Refresh;
            if (dialogue) { dialogue.DialogueStarted -= Started; dialogue.DialogueCompleted -= Completed; }
            playing = null;
        }
        private void OnEnable() => Hook();
        private void OnDisable() => Unhook();
    }
}
