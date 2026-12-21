using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using UnityEngine;

namespace MistAndEcho.Interaction
{
    /// <summary>
    /// World interactable (NPC or story object) that launches a <see cref="DialogueSequenceSO"/>
    /// via <see cref="DialogueEventChannelSO"/> when the player presses Interact.
    /// </summary>
    public sealed class DialogueInteractable : MonoBehaviour, IInteractable
    {
        [Header("Prompt")]
        [SerializeField] private string promptText = "Поговорить";
        [SerializeField] private string promptKey = string.Empty;

        [Header("Dialogue Data")]
        [SerializeField] private DialogueSequenceSO dialogueSequence;
        [Tooltip("Optional shorter dialogue used on subsequent interactions after the first conversation.")]
        [SerializeField] private DialogueSequenceSO repeatDialogueSequence;
        [SerializeField] private bool oneShot;

        [Header("Event Channel")]
        [SerializeField] private DialogueEventChannelSO onDialogueRequested;

        private bool _hasInteracted;

        public bool HasInteracted => _hasInteracted;

        public string GetPromptText()
        {
            string fallback = string.IsNullOrWhiteSpace(promptText) ? "Поговорить" : promptText;
            return LocalizationService.GetText(promptKey, fallback);
        }

        public void SetPromptKey(string localizationKey)
        {
            promptKey = localizationKey ?? string.Empty;
        }

        public bool CanInteract()
        {
            if (!isActiveAndEnabled)
                return false;

            if (oneShot && _hasInteracted)
                return false;

            DialogueSequenceSO active = ResolveActiveSequence();
            return active != null && active.HasLines && onDialogueRequested != null;
        }

        public void Interact(PlayerContext context)
        {
            if (!CanInteract())
                return;

            DialogueSequenceSO sequence = ResolveActiveSequence();
            _hasInteracted = true;
            onDialogueRequested.Raise(sequence);
        }

        // Restore a checkpoint without emitting a dialogue request.
        internal void RestoreInteractionState(bool hasInteracted)
        {
            _hasInteracted = hasInteracted;
        }

        public void ResetInteractionState()
        {
            _hasInteracted = false;
        }

        public void Configure(
            string prompt,
            DialogueSequenceSO initialSequence,
            DialogueEventChannelSO dialogueChannel,
            DialogueSequenceSO repeatSequence = null,
            bool isOneShot = false)
        {
            promptText = prompt ?? "Поговорить";
            dialogueSequence = initialSequence;
            repeatDialogueSequence = repeatSequence;
            onDialogueRequested = dialogueChannel;
            oneShot = isOneShot;
        }

        private DialogueSequenceSO ResolveActiveSequence()
        {
            if (_hasInteracted && repeatDialogueSequence != null && repeatDialogueSequence.HasLines)
                return repeatDialogueSequence;

            return dialogueSequence;
        }
    }
}
