using MistAndEcho.Interaction;
using MistAndEcho.Localization;
using UnityEngine;

namespace MistAndEcho.Shore
{
    public sealed class CabinPoint : MonoBehaviour, IInteractable
    {
        public CabinSequence sequence;
        public CabinObject target;
        public string GetPromptText() => LocalizationService.GetText("cabin." + target);
        public bool CanInteract() => isActiveAndEnabled && sequence && sequence.Phase == CabinPhase.Walking;
        public void Interact(PlayerContext context)
        {
            if (CanInteract()) sequence.Inspect(target);
        }
    }
}
