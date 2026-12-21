using System;
using UnityEngine;

namespace MistAndEcho.Interaction
{
    /// <summary>
    /// ScriptableObject event channel decoupling <see cref="InteractionSensor"/> from <see cref="InteractionPromptUI"/>.
    /// </summary>
    [CreateAssetMenu(
        fileName = "OnInteractionPromptChanged",
        menuName = "Mist & Echo/Events/Interaction Prompt Event Channel")]
    public sealed class InteractionPromptEventChannelSO : ScriptableObject
    {
        public event Action<InteractionPromptState> Raised;

        public InteractionPromptState LastState { get; private set; } = InteractionPromptState.Hidden;

        private void OnEnable()
        {
            LastState = InteractionPromptState.Hidden;
        }

        public void Raise(InteractionPromptState state)
        {
            LastState = state;
            Raised?.Invoke(state);
        }

        public void ResetState()
        {
            LastState = InteractionPromptState.Hidden;
        }
    }
}
