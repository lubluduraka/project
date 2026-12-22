using MistAndEcho.Interaction;
using UnityEngine;

namespace MistAndEcho.Narrative
{
    // These are memories of the house, not inventory or numbered lore.
    public sealed class HomeObservation : MonoBehaviour, IInteractable
    {
        public ChapterOneController chapter;
        public bool isDrawing;
        public string GetPromptText() => isDrawing ? "Рассмотреть рисунок" : "Осмотреть старую куртку";
        public bool CanInteract() => isActiveAndEnabled && chapter && !chapter.IsCalling;
        public void Interact(PlayerContext context)
        {
            if (CanInteract()) chapter.ObserveHome(isDrawing);
        }
    }
}
