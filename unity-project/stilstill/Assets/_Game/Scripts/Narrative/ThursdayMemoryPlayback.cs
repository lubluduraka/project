using MistAndEcho.Core;
using MistAndEcho.Localization;
using MistAndEcho.Player;
using UnityEngine;
using UnityEngine.Events;

namespace MistAndEcho.Narrative
{
    // One autonomous, scaled timeline. No aim checks, input prompts or alternate outcomes.
    public sealed class ThursdayMemoryPlayback:MonoBehaviour
    {
        public const string Seen="tower.thursday_seen";
        public DialogueSequenceSO script;public GameObject pastSet;public ThirdPersonMover mover;
        public UnityEvent<int> onBeat=new();public UnityEvent onReturned=new();
        public bool Playing {get;private set;} public int Beat {get;private set;}=-1;
        public string Caption=>Playing?LocalizationService.GetText(script.Lines[Beat].textKey,script.Lines[Beat].text):"";
        GameStateManager state;float remaining;bool lockedHere;
        public void Bind(GameStateManager progress){Stop();state=progress;if(pastSet)pastSet.SetActive(false);}
        public void Begin(){
            if(!isActiveAndEnabled || Time.timeScale<=0 || Playing || state==null || !script || !script.HasLines ||
               !state.Solved(LighthouseFirstCompartment.Dent) || state.Solved(Seen) || (mover && mover.IsSequenceLocked))return;
            Playing=true;lockedHere=mover!=null;if(lockedHere)mover.SetSequenceLocked(true);
            if(pastSet)pastSet.SetActive(true);Beat=0;remaining=Duration();onBeat.Invoke(Beat);
        }
        float Duration()=>Mathf.Max(.1f,script.Lines[Beat].displayDuration);
        void Update()=>Advance(Time.deltaTime);
        public void Advance(float scaledSeconds){
            if(!Playing || Time.timeScale<=0 || !(scaledSeconds>0))return;
            remaining-=scaledSeconds;
            while(Playing && remaining<=0){
                if(Beat+1>=script.Lines.Count){Stop();state.Solve(StoryFactIds.Thursday);state.Solve(Seen);onReturned.Invoke();break;}
                Beat++;remaining+=Duration();onBeat.Invoke(Beat);
            }
        }
        void Stop(){Playing=false;Beat=-1;if(pastSet)pastSet.SetActive(false);if(lockedHere && mover)mover.SetSequenceLocked(false);lockedHere=false;}
        void OnDisable()=>Stop();
        void OnGUI(){
            if(!Playing)return;
            var style=new GUIStyle(GUI.skin.box){wordWrap=true,fontSize=Mathf.Clamp(Screen.height/25,13,28),alignment=TextAnchor.MiddleCenter};
            GUI.Box(new Rect(Screen.width*.09f,Screen.height*.72f,Screen.width*.82f,Screen.height*.23f),Caption,style);
        }
    }
}
