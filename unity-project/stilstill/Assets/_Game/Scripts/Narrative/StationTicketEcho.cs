using MistAndEcho.Core;
using MistAndEcho.Interaction;
using MistAndEcho.Localization;
using UnityEngine;

namespace MistAndEcho.Narrative
{
    public sealed class StationTicketEcho:MonoBehaviour,IInteractable
    {
        public const string Heard="station.ticket_echo";
        public DialogueSequenceSO echo; public Transform pencil;
        public Vector3 pencilDrop=new(.1f,-.2f,.04f);
        GameStateManager state;DialogueManager dialogue;Vector3 start;bool playing,hooked,measured;
        public void Bind(GameStateManager progress,DialogueManager manager)
        {
            Unhook();state=progress;dialogue=manager;if(pencil&&!measured){measured=true;start=pencil.localPosition;}
            Pose();Hook();
        }
        void Pose(){if(pencil && measured)pencil.localPosition=start+(state!=null && state.Solved(Heard)?pencilDrop:Vector3.zero);}
        void Hook(){if(hooked || !isActiveAndEnabled || !dialogue)return;dialogue.DialogueCompleted+=End;hooked=true;}
        void Unhook(){if(hooked && dialogue)dialogue.DialogueCompleted-=End;playing=hooked=false;}
        void OnEnable()=>Hook();void OnDisable()=>Unhook();
        public bool CanInteract()=>isActiveAndEnabled && Time.timeScale>0 && state!=null && !state.Solved(Heard) && dialogue && !dialogue.IsDialogueActive && echo;
        public string GetPromptText()=>LocalizationService.GetText("ep29.listen");
        public void Interact(PlayerContext context){if(CanInteract())playing=dialogue.StartDialogue(echo);}
        void End(DialogueSequenceSO finished){if(playing && finished==echo){playing=false;state.Solve(Heard);Pose();}}
    }
}
