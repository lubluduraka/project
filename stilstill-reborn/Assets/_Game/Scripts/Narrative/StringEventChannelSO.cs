using System;
using UnityEngine;

namespace MistAndEcho.Narrative
{
    /// <summary>
    /// ScriptableObject event channel carrying a string payload (e.g. one-line ambient subtitles or barks).
    /// </summary>
    [CreateAssetMenu(fileName = "StringEventChannel", menuName = "Mist & Echo/Events/String Event Channel")]
    public sealed class StringEventChannelSO : ScriptableObject
    {
        public event Action<string> Raised;

        public void Raise(string value)
        {
            Raised?.Invoke(value);
        }
    }
}
