using MistAndEcho.Audio;
using MistAndEcho.Evidence;
using MistAndEcho.Interaction;
using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using UnityEngine;
using UnityEngine.Events;

namespace MistAndEcho.Puzzles
{
    public sealed class CipherBoxPuzzle : MonoBehaviour, IInteractable
    {
        public string targetCode = "417";
        public Transform lidPivot;
        public EvidenceItemSO rewardEvidence;
        public CipherBoxEventChannelSO requested;
        public UnityEvent onSolved = new();
        public VoidEventChannelSO onSolvedChannel;
        public bool IsSolved { get; private set; }
        internal string LastEnteredCode { get; set; }
        private EvidenceInventory inventory;
        internal Transform Operator => inventory ? inventory.transform : null;

        public string GetPromptText() => LocalizationService.GetText("cipher.open", "Осмотреть шкатулку");

        public bool CanInteract() => isActiveAndEnabled && !IsSolved &&
            targetCode != null && targetCode.Length is 3 or 4 &&
            IsNumeric(targetCode);

        private static bool IsNumeric(string code)
        {
            foreach (char digit in code)
                if (digit < '0' || digit > '9')
                    return false;
            return true;
        }

        public void Interact(PlayerContext context)
        {
            if (!CanInteract() || context?.PlayerObject == null)
                return;
            inventory = context.PlayerObject.GetComponent<EvidenceInventory>();
            requested?.Raise(this);
        }

        public void RestoreSolved() => IsSolved = true;

        public bool TrySubmitCode(string enteredCode)
        {
            if (!CanInteract() || enteredCode != targetCode || (rewardEvidence && !inventory))
                return false;

            IsSolved = true;
            LastEnteredCode = null;
            if (rewardEvidence)
                inventory.AddItem(rewardEvidence);
            if (lidPivot)
                StartCoroutine(PuzzleFeedback.Rotate(lidPivot, Vector3.right * -100));
            PuzzleFeedback.Sound(PuzzleSoundCue.Unlock);
            onSolvedChannel?.Raise();
            onSolved.Invoke();
            return true;
        }
    }
}