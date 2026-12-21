using System;
using UnityEngine;

namespace MistAndEcho.Narrative
{
    /// <summary>
    /// Parameterless ScriptableObject event channel for loosely coupled narrative and puzzle triggers.
    /// </summary>
    [CreateAssetMenu(fileName = "VoidEventChannel", menuName = "Mist & Echo/Events/Void Event Channel")]
    public sealed class VoidEventChannelSO : ScriptableObject
    {
        public event Action Raised;

        public void Raise()
        {
            Raised?.Invoke();
        }
    }
}
