using MistAndEcho.Interaction;
using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using UnityEngine;

namespace MistAndEcho.Evidence
{
    public sealed class EvidencePickupInteractable : MonoBehaviour, IInteractable
    {
        public EvidenceItemSO evidenceItem;
        public string pickupWhisperKey;

        public string GetPromptText() =>
            LocalizationService.GetText("evidence.take", "Взять") + ": " + evidenceItem.Title;

        public bool CanInteract() => isActiveAndEnabled && evidenceItem;

        public void Interact(PlayerContext context)
        {
            if (!CanInteract() || context?.PlayerObject == null ||
                !context.PlayerObject.TryGetComponent<EvidenceInventory>(out var inventory))
                return;

            if (!inventory.AddItem(evidenceItem))
            {
                if (inventory.HasItem(evidenceItem) || inventory.HasItem(evidenceItem.combinedResult))
                    gameObject.SetActive(false);
                return;
            }

            gameObject.SetActive(false);
            if (!string.IsNullOrEmpty(pickupWhisperKey))
                FindAnyObjectByType<DialogueManager>()?.ShowTransientSubtitle(
                    LocalizationService.GetText(pickupWhisperKey), isMemoryWhisper: true);
        }
    }
}