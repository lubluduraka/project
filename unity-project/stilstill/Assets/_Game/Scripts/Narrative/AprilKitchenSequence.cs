using MistAndEcho.Core;
using MistAndEcho.Evidence;
using MistAndEcho.Interaction;
using MistAndEcho.Localization;
using UnityEngine;

namespace MistAndEcho.Narrative
{
    // Wire the frame puzzle's onAligned to OnFramesAligned. Also an E retry after an interrupted memory.
    // Box rewards and the kitchen memory have different owners. This component never grants a reward.
    public sealed class AprilKitchenSequence : MonoBehaviour, IInteractable
    {
        public const string FramesAligned = "house.photo_aligned";
        public const string Completed = "house.kitchen_flashback";
        public DialogueSequenceSO memory;
        GameStateManager state;
        EvidenceInventory pocket;
        DialogueManager director;
        bool playing, subscribed;

        public void Bind(GameStateManager progress, EvidenceInventory inventory, DialogueManager dialogue)
        {
            Unsubscribe(); state=progress; pocket=inventory; director=dialogue; Subscribe();
        }
        void Subscribe()
        {
            if(subscribed || !isActiveAndEnabled || !director) return;
            director.DialogueCompleted += Finish;
            subscribed=true;
        }
        void Unsubscribe()
        {
            if(subscribed && director) director.DialogueCompleted -= Finish;
            subscribed=false; playing=false;
        }
        void OnEnable() => Subscribe();
        void OnDisable() => Unsubscribe();
        public bool CanInteract() => isActiveAndEnabled && state!=null && memory && pocket && director &&
            director.CurrentSequence == null && Time.timeScale>0 && state.Solved(FramesAligned) &&
            pocket.HasItem("Photo_Ashwick_Full") && !state.Solved(Completed);
        public string GetPromptText() => LocalizationService.GetText("ep46.recall");
        public void Interact(PlayerContext context) => OnFramesAligned();
        public void OnFramesAligned()
        {
            if(CanInteract()) playing=director.StartDialogue(memory);
        }
        void Finish(DialogueSequenceSO finished)
        {
            if(!playing || finished!=memory) return;
            playing=false; state.Solve(Completed);
        }
    }
}
