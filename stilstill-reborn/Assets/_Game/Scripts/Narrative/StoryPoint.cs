using UnityEngine;
using MistAndEcho.Interaction;

namespace MistAndEcho.Narrative
{
    // Points that ask for a long hold tell the sensor so themselves. No type switch per chapter.
    public interface IHeldInteractable
    {
        float HoldDuration { get; }
        bool OwnsKeyHint { get; }
    }

    public sealed class StoryPoint : MonoBehaviour, IInteractable, IHeldInteractable
    {
        public StoryStage stage;
        public string id, prompt, promptEn;
        [Min(0)] public float hold;
        public bool needsEcho, examine;
        public Transform hand;

        public Vector3 Contact => hand ? hand.position : transform.position;
        public float HoldDuration => hold > 0 && stage && (!needsEcho || stage.Echo) ? hold : 0;
        public bool OwnsKeyHint => HoldDuration > 0 || (needsEcho && stage && !stage.Echo);
        public bool CanInteract() => isActiveAndEnabled && stage && stage.Offers(this);
        public string GetPromptText() => stage.PromptFor(this);
        public void Interact(PlayerContext context)
        {
            if (CanInteract()) stage.Use(this);
        }
    }
}
