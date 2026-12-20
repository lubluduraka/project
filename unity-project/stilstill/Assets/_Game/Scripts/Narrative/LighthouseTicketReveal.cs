using MistAndEcho.Core;
using MistAndEcho.Evidence;
using MistAndEcho.Localization;
using UnityEngine;

namespace MistAndEcho.Narrative
{
    // Attach BeginConfession to the return from Thursday. Both packet views invoke OpenByHand;
    // a restored snapshot only updates the door. It never grants, opens or narrates the ticket.
    public sealed class LighthouseTicketReveal:MonoBehaviour
    {
        public DialogueSequenceSO confession, afterReading;
        public EvidenceItemSO ticket;
        public GameObject dawnDoor;public BoolEventChannelSO overlay;
        GameStateManager state;EvidenceInventory pocket;DialogueManager manager;bool hooked,confessing,reading;
        public bool Ready=>state!=null && state.CanInspectTicket;
        public bool Reading=>reading;
        public string Face=>reading?LocalizationService.GetText("ep32.front"):"";
        public string Fold=>reading?LocalizationService.GetText("ep32.fold"):"";
        public void Bind(GameStateManager progress,EvidenceInventory inventory,DialogueManager dialogue,BoolEventChannelSO channel)
        { Unhook();state=progress;pocket=inventory;manager=dialogue;overlay=channel;Hook();Restore();}
        void Hook(){if(hooked || !isActiveAndEnabled || !manager || state==null)return;manager.DialogueCompleted+=Finish;state.ProgressChanged+=Restore;hooked=true;}
        void Unhook(){CloseView();if(hooked){if(manager)manager.DialogueCompleted-=Finish;state.ProgressChanged-=Restore;}hooked=confessing=false;}
        void OnEnable(){Hook();Restore();}void OnDisable()=>Unhook();
        void Restore(){if(dawnDoor)dawnDoor.SetActive(state!=null && state.CanRevealTicket);}
        public void BeginConfession(){
            if(!isActiveAndEnabled || state==null || !state.Solved(ThursdayMemoryPlayback.Seen) || state.Solved(StoryFactIds.Truth) ||
                !manager || manager.IsDialogueActive || !confession || Time.timeScale<=0 || (overlay && UIOverlayGate.IsLocked(overlay)))return;
            confessing=manager.StartDialogue(confession);
        }
        void Finish(DialogueSequenceSO sequence){if(confessing && sequence==confession){confessing=false;state.Solve(StoryFactIds.Truth);}}
        public bool OpenByHand(){
            if(!isActiveAndEnabled || !Ready || reading || !pocket || !ticket || ticket.itemId!="ReturnTicket" || !overlay ||
                Time.timeScale<=0 || (manager && manager.IsDialogueActive) || UIOverlayGate.IsLocked(overlay) || !UIOverlayGate.Acquire(overlay,this))return false;
            reading=true;return true;
        }
        void CloseView(){if(reading){reading=false;UIOverlayGate.Release(overlay,this);}}
        public void FinishReading(){
            if(!reading || !Ready || !UIOverlayGate.IsTopOwner(overlay,this) || Time.timeScale<=0)return;
            CloseView();pocket.AddItem(ticket);if(!state.Solve(StoryFactIds.TicketInspected))return;
            if(manager && afterReading && !manager.IsDialogueActive)manager.StartDialogue(afterReading);
        }
        void OnGUI(){
            if(!reading || !UIOverlayGate.IsTopOwner(overlay,this) || Time.timeScale<=0)return;
            GUILayout.BeginArea(new Rect(Screen.width*.14f,Screen.height*.17f,Screen.width*.72f,Screen.height*.66f),GUI.skin.box);
            try{GUILayout.Label(Face);GUILayout.Space(8);GUILayout.Label(Fold);
                if(GUILayout.Button("✓"))FinishReading();}finally{GUILayout.EndArea();}
        }
    }
}
