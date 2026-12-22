using MistAndEcho.Interaction;
using UnityEngine;

namespace MistAndEcho.Puzzles
{
    public sealed class EchoBridgeAnchor : MonoBehaviour, IInteractable
    {
        public bool secured { get; private set; }
        public string GetPromptText() => "Закрепить опору моста";
        public bool CanInteract() => isActiveAndEnabled && !secured;
        public void Interact(PlayerContext context)
        {
            if (!CanInteract()) return;
            Secure();
        }

        internal void Secure()
        {
            secured = true;
            transform.localRotation = Quaternion.identity;
            GetComponent<Collider>().enabled = false;
        }
    }
}
