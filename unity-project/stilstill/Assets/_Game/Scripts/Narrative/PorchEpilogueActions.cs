using MistAndEcho.Core;
using MistAndEcho.Evidence;
using UnityEngine;

namespace MistAndEcho.Narrative
{
    // Stage callbacks for the scene owner. Bind only to a confirmed branch; none start on load.
    public sealed class PorchEpilogueActions:MonoBehaviour
    {
        public const string Jar="ending.a.jar_taken", Confessed="ending.a.confessed", Knocked="ending.a.knocked";
        GameStateManager s;EvidenceInventory p;
        public void Bind(GameStateManager progress,EvidenceInventory inventory){s=progress;p=inventory;}
        bool Active=>isActiveAndEnabled && s!=null && p && s.endingChoice==GameStateManager.EndingA && !s.epilogueCompleted;
        public bool ReturnKey(){
            if(!Active || s.ShoreKeyReturned || !p.HasItem(GameStateManager.ShoreKey))return false;
            Remove(p,GameStateManager.ShoreKey);LeavePapers(p);s.Capture(p);return s.Solve(StoryFactIds.KeyReturnedA);
        }
        public bool TakeJar()=>Active && s.Solved(StoryFactIds.KeyReturnedA) && (s.swingJarMemory || s.Solved(StoryFactIds.SwingJar)) && !s.Solved(Confessed) && s.Solve(Jar);
        public bool FinishNeighbourConversation()=>Active && s.Solved(StoryFactIds.KeyReturnedA) && s.Solve(Confessed);
        public bool KnockByHand()=>Active && s.Solved(Confessed) && s.Solve(Knocked);
        public bool ShowTitleAfterBolt()=>Active && s.Solved(Knocked) && s.Solve(StoryFactIds.CompletedA);
        internal static void LeavePapers(EvidenceInventory pocket){
            Remove(pocket,"BurnedLetter_Combined");Remove(pocket,"Photo_Ashwick_Full");Remove(pocket,"ReturnTicket");
        }
        internal static void Remove(EvidenceInventory pocket,string id){
            for(int i=pocket.Items.Count-1;i>=0;i--)if(pocket.Items[i].itemId==id){pocket.RemoveItem(pocket.Items[i]);break;}
        }
    }
}
