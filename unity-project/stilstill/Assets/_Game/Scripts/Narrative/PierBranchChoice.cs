using MistAndEcho.Core;
using MistAndEcho.Interaction;
using MistAndEcho.Localization;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace MistAndEcho.Narrative
{
    // Choice-only: no spending, quest restart, credits or cinematics before the confirmed handoff.
    public sealed class PierBranchChoice:MonoBehaviour,IInteractable
    {
        public BoolEventChannelSO overlay;public UnityEvent onPorch=new(),onDeparture=new();
        GameStateManager state;int frame;bool open;
        public bool Opened=>open;
        public string ChildhoodPhoto=>state!=null && SwingPhotoStates.IsValid(state.swingPhotoState)?state.swingPhotoState:SwingPhotoStates.Missed;
        public void Bind(GameStateManager progress,BoolEventChannelSO channel){Cancel();state=progress;overlay=channel;}
        public bool CanInteract()=>isActiveAndEnabled && Time.timeScale>0 && state!=null && state.CanRevealTicket &&
            string.IsNullOrEmpty(state.endingChoice) && overlay && !UIOverlayGate.IsLocked(overlay);
        public string GetPromptText()=>LocalizationService.GetText("ep33.papers");
        public void Interact(PlayerContext context){if(CanInteract() && UIOverlayGate.Acquire(overlay,this)){open=true;frame=Time.frameCount;}}
        public void Cancel(){if(!open)return;open=false;UIOverlayGate.Release(overlay,this);}
        public bool Confirm(bool porch){
            if(!open || Time.timeScale<=0 || !UIOverlayGate.IsTopOwner(overlay,this))return false;
            if(!state.Solve(porch?StoryFactIds.ConfirmedA:StoryFactIds.ConfirmedB))return false;
            Cancel();if(porch)onPorch.Invoke();else onDeparture.Invoke();return true;
        }
        void OnDisable()=>Cancel();
        void Update(){
            var k=Keyboard.current;if(!open || k==null || frame==Time.frameCount || Time.timeScale<=0 || !UIOverlayGate.IsTopOwner(overlay,this))return;
            if(k.escapeKey.wasPressedThisFrame)Cancel();
        }
        void OnGUI(){
            if(!open || !UIOverlayGate.IsTopOwner(overlay,this) || Time.timeScale<=0)return;
            var option=new GUIStyle(GUI.skin.button){wordWrap=true,fontSize=Mathf.Clamp(Screen.height/28,13,28)};
            float w=Screen.width*.72f,h=Screen.height*.15f,x=(Screen.width-w)/2,y=Screen.height*.29f;
            if(GUI.Button(new Rect(x,y,w,h),LocalizationService.GetText("ep33.porch"),option)){Confirm(true);return;}
            if(GUI.Button(new Rect(x,y+h+4,w,h),LocalizationService.GetText("ep33.burn"),option)){Confirm(false);return;}
            if(GUI.Button(new Rect(x,y+2*h+8,w,h*.65f),LocalizationService.GetText("ep33.back"),option))Cancel();
        }
    }
}
