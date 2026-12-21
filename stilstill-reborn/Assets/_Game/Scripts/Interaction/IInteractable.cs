namespace MistAndEcho.Interaction
{
    /// <summary>
    /// Unified contract for all world interactables (NPCs, readable notes, doors, cipher boxes, pickups).
    /// </summary>
    public interface IInteractable
    {
        string GetPromptText();
        bool CanInteract();
        void Interact(PlayerContext context);
    }
}
