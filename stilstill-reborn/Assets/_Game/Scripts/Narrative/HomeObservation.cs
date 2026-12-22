using MistAndEcho.Interaction;
using UnityEngine;

namespace MistAndEcho.Narrative
{
    // These are memories of the house and road, not inventory or numbered lore.
    public sealed class HomeObservation : MonoBehaviour, IInteractable
    {
        public ChapterOneController chapter;
        public bool isDrawing;
        public string customPrompt;
        public string customSubtitle;
        public string observationFlag;

        public string GetPromptText() => !string.IsNullOrEmpty(customPrompt)
            ? customPrompt
            : isDrawing ? "Рассмотреть рисунок" : "Осмотреть старую куртку";

        public bool CanInteract() => isActiveAndEnabled && chapter && !chapter.IsCalling;

        public void Interact(PlayerContext context)
        {
            if (!CanInteract()) return;
            if (!string.IsNullOrEmpty(customPrompt))
                chapter.ObserveDetail(observationFlag, customSubtitle);
            else
                chapter.ObserveHome(isDrawing);
        }
    }
}
