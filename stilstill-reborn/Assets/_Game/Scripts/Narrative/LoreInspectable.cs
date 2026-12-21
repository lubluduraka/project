using System;
using MistAndEcho.Interaction;
using MistAndEcho.Player;
using UnityEngine;

namespace MistAndEcho.Narrative
{
    /// <summary>
    /// Optional lore inspection item (L01-L36).
    /// Records Lore_Lxx into the notebook/lore flags independently of story flags.
    /// </summary>
    public sealed class LoreInspectable : MonoBehaviour, IInteractable
    {
        public string loreId;
        public string title;
        [TextArea(2, 6)] public string body;
        public string promptText = "Осмотреть";
        public bool requiresEcho;
        public MemoryFlashController echoController;

        public event Action<LoreInspectable> Inspected;

        private void Awake()
        {
            if (requiresEcho && !echoController)
                echoController = FindAnyObjectByType<MemoryFlashController>();
        }

        public string GetPromptText() => string.IsNullOrWhiteSpace(promptText) ? "Осмотреть" : promptText;

        public bool CanInteract()
        {
            if (!isActiveAndEnabled)
                return false;
            if (requiresEcho && (echoController == null || !echoController.IsEchoActive))
                return false;
            return true;
        }

        public void Interact(PlayerContext context)
        {
            if (!CanInteract())
                return;
            Inspected?.Invoke(this);
        }
    }
}
