using MistAndEcho.Core;
using MistAndEcho.Interaction;
using MistAndEcho.Localization;
using UnityEngine;

namespace MistAndEcho.Narrative
{
    // One instance owns both markers; the same completed testimony cannot fire upstairs and downstairs.
    public sealed class KeeperCoatWitness:MonoBehaviour,IInteractable
    {
        public DialogueSequenceSO testimony;public GameObject upstairs,stairs,orderCopy;
        public BoolEventChannelSO overlay;
        GameStateManager state;DialogueManager manager;bool playing,hooked,downstairs;
        public void Bind(GameStateManager progress,DialogueManager dialogue,BoolEventChannelSO channel)
        { Unhook();state=progress;manager=dialogue;overlay=channel;downstairs=state!=null && state.Solved(StoryFactIds.TowerBox);Hook();Restore();}
        void Hook(){if(hooked || !isActiveAndEnabled || !manager || state==null)return;state.ProgressChanged+=Restore;manager.DialogueCompleted+=Completed;hooked=true;}
        void Unhook(){if(hooked){state.ProgressChanged-=Restore;if(manager)manager.DialogueCompleted-=Completed;}playing=hooked=false;}
        void OnEnable()=>Hook();void OnDisable()=>Unhook();
        void Restore(){
            if(state==null)return;
            if(!playing)downstairs=state.Solved(StoryFactIds.TowerBox);
            if(upstairs)upstairs.SetActive(!downstairs);if(stairs)stairs.SetActive(downstairs);
            if(orderCopy)orderCopy.SetActive(!state.Solved(StoryFactIds.Ledger) && state.Solved(StoryFactIds.TowerWitness));
        }
        public string GetPromptText()=>LocalizationService.GetText("ep47.ask");
        public bool CanInteract()=>isActiveAndEnabled && Time.timeScale>0 && state!=null && !state.Solved(StoryFactIds.TowerWitness) &&
            testimony && manager && !manager.IsDialogueActive && (!overlay||!UIOverlayGate.IsLocked(overlay));
        public void Interact(PlayerContext context){if(CanInteract())playing=manager.StartDialogue(testimony);}
        void Update(){if(state!=null && !playing && downstairs && CanInteract())Interact(null);
            if(playing && manager.CurrentSequence!=testimony){playing=false;Restore();}}
        void Completed(DialogueSequenceSO d){if(playing && d==testimony){playing=false;state.Solve(StoryFactIds.TowerWitness);Restore();}}
    }
}
