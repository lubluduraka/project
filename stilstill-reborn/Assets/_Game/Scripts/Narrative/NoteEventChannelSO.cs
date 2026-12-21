using System;
using UnityEngine;

namespace MistAndEcho.Narrative
{
    /// <summary>
    /// ScriptableObject event channel raised when the player opens a readable note or letter.
    /// </summary>
    [CreateAssetMenu(fileName = "OnNoteRequested", menuName = "Mist & Echo/Events/Note Event Channel")]
    public sealed class NoteEventChannelSO : ScriptableObject
    {
        public event Action<NoteData> Raised;

        public void Raise(NoteData note)
        {
            if (!note.IsValid)
                return;

            Raised?.Invoke(note);
        }
    }
}
