using MistAndEcho.Interaction;
using MistAndEcho.Localization;
using UnityEngine;
namespace MistAndEcho.Puzzles
{
    public sealed class AtticPhotoPickup : MonoBehaviour,IInteractable
    {
        public AtticShutterExperiment experiment;
        public bool CanInteract()=>isActiveAndEnabled && experiment && experiment.PhotoAvailable;
        public void Interact(PlayerContext context){if(CanInteract())experiment.Take();}
        public string GetPromptText()=>LocalizationService.GetText("ep25.plank");
    }
}
