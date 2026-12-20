using MistAndEcho.Interaction;
using UnityEngine;

namespace MistAndEcho.Puzzles
{
    public sealed class CellarAction : MonoBehaviour, IInteractable
    {
        public CellarPumpPuzzle room;
        public CellarPumpPuzzle.ActionId part;
        public bool CanInteract() => isActiveAndEnabled && room && room.Can(part);
        public string GetPromptText() => room ? room.Prompt(part) : string.Empty;
        public void Interact(PlayerContext context) { if (CanInteract()) room.Use(part); }
    }
}
