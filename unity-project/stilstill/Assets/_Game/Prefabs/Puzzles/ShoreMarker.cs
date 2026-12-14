using UnityEngine;

namespace MistAndEcho.Shore
{
    public sealed class ShoreMarker : MonoBehaviour
    {
        public enum Kind { Scarecrow = 1, DeepWater = 2, Exit = 3 }
        public Kind kind;
        public ShoreGateDemo gate;

        void OnTriggerEnter(Collider other)
        {
            if (other != gate.player) return;
            switch (kind)
            {
                case Kind.Scarecrow:
                    gate.StartCoroutine(gate.Remember());
                    gameObject.SetActive(false);
                    break;
                case Kind.DeepWater: gate.ReturnToShore(); break;
                case Kind.Exit: gate.Finish(); break;
            }
        }
    }
}