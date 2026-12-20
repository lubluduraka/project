using MistAndEcho.Core;
using MistAndEcho.Evidence;
using UnityEngine;

namespace MistAndEcho.Narrative
{
    public sealed class NextDepartureActions:MonoBehaviour
    {
        public const string Burned="ending.b.burned", LeftPier="ending.b.under_pier_done", Knives="ending.b.knives_changed";
        GameStateManager s;EvidenceInventory p;
        public void Bind(GameStateManager progress,EvidenceInventory inventory){s=progress;p=inventory;}
        bool Active=>isActiveAndEnabled && s!=null && p && s.endingChoice==GameStateManager.EndingB && !s.epilogueCompleted;
        public bool Burn(){
            if(!Active || s.Solved(Burned))return false;
            PorchEpilogueActions.LeavePapers(p);s.Capture(p);return s.Solve(Burned);
        }
        // No timer or "answer" action. A scene trigger calls this only when the player walks out.
        public bool LeaveUnderPier()=>Active && s.Solved(Burned) && s.Solve(LeftPier);
        public bool GiveKeyToFisherman(){
            if(!Active || !s.Solved(LeftPier) || s.ShoreKeyReturned || !p.HasItem(GameStateManager.ShoreKey))return false;
            PorchEpilogueActions.Remove(p,GameStateManager.ShoreKey);s.Capture(p);return s.Solve(StoryFactIds.KeyReturnedB);
        }
        public bool SwapKnives()=>Active && s.Solved(StoryFactIds.KeyReturnedB) && s.Solve(Knives);
        public bool ShowTitleAfterPeel()=>Active && s.Solved(Knives) && s.Solve(StoryFactIds.CompletedB);
    }
}
