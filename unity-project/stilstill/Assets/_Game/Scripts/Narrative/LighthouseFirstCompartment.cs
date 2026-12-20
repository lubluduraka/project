using MistAndEcho.Core;
using MistAndEcho.Evidence;
using UnityEngine;
using UnityEngine.Events;

namespace MistAndEcho.Narrative
{
    // Attach to separate interaction points; the real CipherBoxPuzzle owns the code and calls LidOpened().
    public sealed class LighthouseFirstCompartment:MonoBehaviour
    {
        public const string Explained="tower.letter_explained", Dent="tower.thursday_ready";
        public EvidenceItemSO lamp,letterHalf;
        public DialogueSequenceSO explanation;public UnityEvent onDent=new();
        GameStateManager state;EvidenceInventory pouch;DialogueManager dialogue;bool playing,hooked;
        public string ChildhoodPhoto=>state!=null && SwingPhotoStates.IsValid(state.swingPhotoState)?state.swingPhotoState:SwingPhotoStates.Missed;
        public void Bind(GameStateManager progress,EvidenceInventory inventory,DialogueManager manager)
        { Unhook();state=progress;pouch=inventory;dialogue=manager;Hook(); }
        void Hook(){if(hooked || !isActiveAndEnabled || !dialogue)return;dialogue.DialogueCompleted+=Completed;hooked=true;}
        void Unhook(){if(hooked && dialogue)dialogue.DialogueCompleted-=Completed;hooked=playing=false;}
        void OnEnable()=>Hook();void OnDisable()=>Unhook();
        public void LidOpened(){if(state!=null)state.Solve(StoryFactIds.TowerBox);}
        public bool TakeContents(){
            if(!isActiveAndEnabled || state==null || !state.Solved(StoryFactIds.TowerBox) || !pouch || !lamp || !letterHalf)return false;
            bool a=pouch.AddItem(lamp), b=pouch.AddItem(letterHalf);
            return a||b;
        }
        public bool ExplainLetter(){
            if(state==null || !pouch || !pouch.HasItem("BurnedLetter_Combined") || !state.Solved(StoryFactIds.TowerWitness) ||
                state.Solved(Explained) || !dialogue || dialogue.IsDialogueActive || !explanation)return false;
            return playing=dialogue.StartDialogue(explanation);
        }
        void Completed(DialogueSequenceSO finished){if(playing && finished==explanation){playing=false;state.Solve(Explained);}}
        public bool InspectDent(){
            if(!isActiveAndEnabled || Time.timeScale<=0 || state==null || !pouch || !pouch.HasItem("Photo_Lamp") ||
                !state.Solved(Explained) || (dialogue && dialogue.IsDialogueActive) || state.Solved("tower.thursday_seen"))return false;
            state.Solve(Dent);onDent.Invoke();return true;
        }
    }
}
