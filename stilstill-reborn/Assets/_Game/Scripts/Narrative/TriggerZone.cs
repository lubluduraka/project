using System;
using UnityEngine;

namespace MistAndEcho.Narrative
{
    [RequireComponent(typeof(Collider))]
    public sealed class TriggerZone : MonoBehaviour
    {
        public string zoneId;
        public bool oneShot = true;
        public string requiredTag = "Player";

        public event Action<TriggerZone> Entered;

        private bool fired;

        private void Awake()
        {
            var col = GetComponent<Collider>();
            col.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (oneShot && fired)
                return;
            if (!string.IsNullOrEmpty(requiredTag) && !other.CompareTag(requiredTag) &&
                (other.transform.root == null || !other.transform.root.CompareTag(requiredTag)))
                return;
            fired = true;
            Entered?.Invoke(this);
        }

        public void ResetZone() => fired = false;
    }
}
