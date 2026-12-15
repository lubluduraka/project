using UnityEngine;

namespace MistAndEcho.Audio
{
    // Unity delivers animation events to the child Animator, not the controller root.
    public sealed class FootstepEventRelay : MonoBehaviour
    {
        internal FootstepController owner;
        public void OnFootstep() => owner?.OnFootstep();
    }
}
