using MistAndEcho.Audio;
using MistAndEcho.Evidence;
using MistAndEcho.Interaction;
using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using UnityEngine;
using UnityEngine.Events;

namespace MistAndEcho.Puzzles
{
    public sealed class KeyLockInteractable : MonoBehaviour, IInteractable
    {
        public EvidenceItemSO requiredKey;
        public bool consumeKeyOnUnlock;
        public Transform doorPivot;
        public string lockedHintKey = "lock.hint";
        public string lockedHintText = "Нужен ключ.";
        public UnityEvent onUnlocked = new();
        public VoidEventChannelSO onUnlockedChannel;
        public bool IsUnlocked { get; private set; }

        internal string PendingGoalKey { get; set; }
        private EvidenceInventory inventory;

        public void RestoreUnlocked()
        {
            if (IsUnlocked) return;
            IsUnlocked = true;
            if (doorPivot) doorPivot.localRotation *= Quaternion.Euler(0, -90, 0);
        }

        public string GetPromptText()
        {
            if (!string.IsNullOrEmpty(PendingGoalKey))
                return LocalizationService.GetText("lock.pending", "Проверить замок");
            if (!inventory)
                inventory = FindAnyObjectByType<EvidenceInventory>();
            return inventory && inventory.HasItem(requiredKey)
                ? LocalizationService.GetText("lock.open", "Отпереть ключом")
                : LocalizationService.GetText("lock.closed", "Открыть (нужен ключ)");
        }

        public bool CanInteract() => isActiveAndEnabled && !IsUnlocked;

        public void Interact(PlayerContext context)
        {
            if (!CanInteract() || context?.PlayerObject == null)
                return;
            if (!string.IsNullOrEmpty(PendingGoalKey))
            {
                FindAnyObjectByType<DialogueManager>()?.ShowTransientSubtitle(
                    LocalizationService.GetText(PendingGoalKey, lockedHintText));
                PuzzleFeedback.Sound(PuzzleSoundCue.Locked);
                return;
            }
            if (!context.PlayerObject.TryGetComponent(out inventory) || !inventory.HasItem(requiredKey))
            {
                FindAnyObjectByType<DialogueManager>()?.ShowTransientSubtitle(
                    LocalizationService.GetText(lockedHintKey, lockedHintText));
                PuzzleFeedback.Sound(PuzzleSoundCue.Locked);
                return;
            }

            IsUnlocked = true;
            if (consumeKeyOnUnlock)
                inventory.RemoveItem(requiredKey);
            if (doorPivot)
                StartCoroutine(PuzzleFeedback.Rotate(doorPivot, Vector3.up * -90));
            PuzzleFeedback.Sound(PuzzleSoundCue.Unlock);
            onUnlockedChannel?.Raise();
            onUnlocked.Invoke();
        }
    }
}