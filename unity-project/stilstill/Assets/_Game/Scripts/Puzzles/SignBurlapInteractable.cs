using MistAndEcho.Core;
using MistAndEcho.Evidence;
using MistAndEcho.Interaction;
using MistAndEcho.Localization;
using UnityEngine;

namespace MistAndEcho.Puzzles
{
    // Prefab/owner assigns only visual children; the sign never controls the navigation collider.
    public sealed class SignBurlapInteractable : MonoBehaviour,IInteractable
    {
        public const string Uncovered="house.sign_uncovered";
        public GameObject sacking, lettering;
        GameStateManager state;
        public void Bind(GameStateManager progress){state=progress;Apply();}
        void Apply(){bool seen=state!=null && state.Solved(Uncovered);
            if(sacking)sacking.SetActive(!seen);if(lettering)lettering.SetActive(seen);}
        public string GetPromptText()=>LocalizationService.GetText("ep28.sign");
        public bool CanInteract()=>isActiveAndEnabled && Time.timeScale>0 && state!=null && !state.Solved(Uncovered);
        public void Interact(PlayerContext context){if(CanInteract()&&state.Solve(Uncovered))Apply();}
        // Additional condition for the House owner to combine with QuestManager.CanLeave.
        // Uncovering the sign and returning to the neighbour a second time are not locks.
        public static bool MayPass(GameStateManager state,EvidenceInventory pocket) =>
            state!=null && pocket && state.Solved("house.kitchen_flashback") && state.Solved(StoryFactIds.HouseWitness) &&
            state.Solved(StoryFactIds.HouseBox) && state.Solved(StoryFactIds.HouseGate) &&
            pocket.HasItem("Photo_Ashwick_Full") && pocket.HasItem("Farewell");
    }
}
