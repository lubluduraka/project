using System;
using UnityEngine;

namespace MistAndEcho.Core
{
    /// <summary>
    /// ScriptableObject event channel carrying a boolean payload (e.g. OnUIOverlayToggled).
    /// </summary>
    [CreateAssetMenu(fileName = "BoolEventChannel", menuName = "Mist & Echo/Events/Bool Event Channel")]
    public sealed class BoolEventChannelSO : ScriptableObject
    {
        public event Action<bool> Raised;

        public void Raise(bool value)
        {
            Raised?.Invoke(value);
        }
    }
}
