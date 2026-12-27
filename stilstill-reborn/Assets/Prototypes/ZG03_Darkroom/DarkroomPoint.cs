using MistAndEcho.Interaction;
using UnityEngine;

namespace Veil.Darkroom
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class DarkroomPoint : MonoBehaviour, IInteractable
    {
        public DarkroomPuzzle puzzle;
        public Station station;
        public bool CanInteract() => isActiveAndEnabled && puzzle && puzzle.Available(station);
        public string GetPromptText() => puzzle.Prompt(station);
        public void Interact(PlayerContext context)
        {
            if (CanInteract() && context.Sensor == puzzle.sensor) puzzle.Use(station);
        }
    }
}
