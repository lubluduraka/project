using MistAndEcho.Interaction;
using MistAndEcho.Localization;
using UnityEngine;

namespace MistAndEcho.Shore
{
    public sealed class ShoreMarker : MonoBehaviour, IInteractable
    {
        public enum Kind { Key, Scarecrow, DeepWater, Exit }
        public Kind kind;
        public ShoreGateDemo gate;

        public string GetPromptText() => LocalizationService.GetText("shore.pick");
        public bool CanInteract() => kind == Kind.Key && isActiveAndEnabled && !gate.HasKey;
        public void Interact(PlayerContext context)
        {
            if (!CanInteract()) return;
            gate.TakeKey();
            gameObject.SetActive(false);
        }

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