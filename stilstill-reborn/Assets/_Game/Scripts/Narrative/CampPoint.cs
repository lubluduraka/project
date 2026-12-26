using UnityEngine;
using MistAndEcho.Interaction;

namespace MistAndEcho.Narrative
{
    public sealed class CampPoint : MonoBehaviour,IInteractable
    {
        public CampChapter camp;
        public string id, prompt;
        public bool CanInteract() => isActiveAndEnabled && camp && camp.Available(this);
        public string GetPromptText() => camp.Prompt(this);
        public void Interact(PlayerContext context)
        {
            if(CanInteract()) camp.Use(this);
        }
    }
}