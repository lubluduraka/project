using MistAndEcho.Interaction;
using UnityEngine;

namespace MistAndEcho.Narrative
{
    public enum SchoolClue { Graduates, Desk, Board, Drawing, Register, Notice, Bolt, Mitten, Team, Bike, Pencil, Duty, Reflection, Copybook, FallenToken }

    public sealed class SchoolPoint : MonoBehaviour, IInteractable
    {
        public SchoolChapter school;
        public SchoolClue clue;
        public string prompt;
        public bool echoOnly;
        public string loreId, caption;
        [TextArea] public string observation;

        public bool CanInteract() => isActiveAndEnabled && school && school.Available(this);
        public string GetPromptText() => school.Prompt(this);
        public void Interact(PlayerContext context)
        {
            // Echo mode may have ended while Daniel was approaching the object.
            if (CanInteract()) school.Inspect(this);
        }
    }
}
