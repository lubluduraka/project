using System;

namespace MistAndEcho.Interaction
{
    /// <summary>
    /// Immutable UI state describing the active interaction prompt (e.g. "[E] Поговорить").
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public readonly struct InteractionPromptState : IEquatable<InteractionPromptState>
    {
        public static readonly InteractionPromptState Hidden =
            new InteractionPromptState(false, string.Empty, string.Empty, null);

        public readonly bool IsVisible;
        public readonly string KeyLabel;
        public readonly string PromptText;
        public readonly IInteractable Target;

        public InteractionPromptState(bool isVisible, string keyLabel, string promptText, IInteractable target)
        {
            IsVisible = isVisible;
            KeyLabel = keyLabel ?? string.Empty;
            PromptText = promptText ?? string.Empty;
            Target = target;
        }

        public bool Equals(InteractionPromptState other)
        {
            return IsVisible == other.IsVisible &&
                   string.Equals(KeyLabel, other.KeyLabel, StringComparison.Ordinal) &&
                   string.Equals(PromptText, other.PromptText, StringComparison.Ordinal) &&
                   ReferenceEquals(Target, other.Target);
        }

        public override bool Equals(object obj)
        {
            return obj is InteractionPromptState other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(IsVisible, KeyLabel, PromptText, Target);
        }

        public static bool operator ==(InteractionPromptState left, InteractionPromptState right) => left.Equals(right);
        public static bool operator !=(InteractionPromptState left, InteractionPromptState right) => !left.Equals(right);
    }
}
