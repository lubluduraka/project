using System;
using UnityEngine;

namespace MistAndEcho.Narrative
{
    /// <summary>
    /// ScriptableObject event channel used by world interactables and triggers to request a dialogue sequence.
    /// </summary>
    [CreateAssetMenu(fileName = "OnDialogueRequested", menuName = "Mist & Echo/Events/Dialogue Event Channel")]
    public sealed class DialogueEventChannelSO : ScriptableObject
    {
        public event Action<DialogueSequenceSO> Raised;

        public void Raise(DialogueSequenceSO sequence)
        {
            if (sequence == null)
                return;

            Raised?.Invoke(sequence);
        }
    }
}
