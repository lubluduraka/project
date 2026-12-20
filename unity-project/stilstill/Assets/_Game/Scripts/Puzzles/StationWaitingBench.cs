using MistAndEcho.Core;
using MistAndEcho.Interaction;
using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MistAndEcho.Puzzles
{
    // Private authoring hooks; does not decide the player's spawn or rewrite legacy slots.
    public sealed class StationWaitingBench:MonoBehaviour,IInteractable
    {
        public GameObject floodedWater, wetStones, waterBarrier, wrappedBread;
        public Transform hourHand,minuteHand;
        public BoolEventChannelSO overlay;
        GameStateManager state;int frame;bool subscribed;
        public bool Seated {get;private set;}
        public bool Drained=>state!=null && (state.Solved(StoryFactIds.Ebb)||state.Solved(StoryFactIds.TideDrained));
        public void Bind(GameStateManager progress,BoolEventChannelSO channel)
        { Unhook();state=progress;overlay=channel;Hook();Apply();}
        void Hook(){if(!subscribed && state!=null && isActiveAndEnabled){state.ProgressChanged+=Apply;subscribed=true;}}
        void Unhook(){Stand();if(subscribed)state.ProgressChanged-=Apply;subscribed=false;}
        void OnEnable(){Hook();Apply();}void OnDisable()=>Unhook();
        void Apply(){
            if(floodedWater)floodedWater.SetActive(!Drained);if(waterBarrier)waterBarrier.SetActive(!Drained);
            if(wetStones)wetStones.SetActive(Drained);if(wrappedBread)wrappedBread.SetActive(Seated && !Drained);
            int hour=Drained?4:3, minute=Drained?8:10;
            if(hourHand)hourHand.localRotation=Quaternion.Euler(0,0,-(hour*30+minute*.5f));
            if(minuteHand)minuteHand.localRotation=Quaternion.Euler(0,0,-minute*6);
        }
        public string GetPromptText()=>LocalizationService.GetText("ep31.sit");
        public bool CanInteract()=>isActiveAndEnabled && Time.timeScale>0 && state!=null && overlay && !Drained && !Seated && !UIOverlayGate.IsLocked(overlay);
        public void Interact(PlayerContext context){if(!CanInteract() || !UIOverlayGate.Acquire(overlay,this))return;Seated=true;frame=Time.frameCount;Apply();}
        public bool Sleep()
        {
            if(!Seated || Drained || Time.timeScale<=0 || !UIOverlayGate.IsTopOwner(overlay,this))return false;
            Stand();state.Solve(StoryFactIds.TideDrained);state.Solve(StoryFactIds.Ebb);Apply();return true;
        }
        public void Stand(){if(!Seated)return;Seated=false;UIOverlayGate.Release(overlay,this);Apply();}
        void Update(){
            var k=Keyboard.current;if(k==null||!Seated||Time.frameCount==frame||Time.timeScale<=0||!UIOverlayGate.IsTopOwner(overlay,this))return;
            if(k.escapeKey.wasPressedThisFrame)Stand();else if(k.eKey.wasPressedThisFrame)Sleep();
        }
        void OnGUI(){
            if(!Seated || !UIOverlayGate.IsTopOwner(overlay,this) || Time.timeScale<=0)return;
            GUILayout.BeginArea(new Rect(Screen.width*.15f,Screen.height*.22f,Screen.width*.7f,Screen.height*.62f),GUI.skin.box);
            try{GUILayout.Label(LocalizationService.GetText("ep31.bread"));if(GUILayout.Button(LocalizationService.GetText("ep31.sleep")))Sleep();
                if(GUILayout.Button(LocalizationService.GetText("ep31.stand")))Stand();}finally{GUILayout.EndArea();}
        }
    }
}
