using MistAndEcho.Core;
using MistAndEcho.Interaction;
using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace MistAndEcho.Puzzles
{
    // One observer can connect the same data/view to the keeper's copy. Viewing the copy
    // must not claim that the player investigated the station.
    public sealed class StationLedgerStand : MonoBehaviour, IInteractable
    {
        public enum Folder { Anchor, Seagull, Shell, Volna }
        public LocalizedStringTableSO standStrings;
        public BoolEventChannelSO overlay;
        public UnityEvent onFirstRead = new();
        public bool keeperCopy;
        public bool Opened { get; private set; }
        public bool Reverse { get; private set; }
        public bool AtWindow { get; private set; }
        public Folder Selected { get; private set; }
        public bool VisibleImprint => Opened && Selected==Folder.Volna && Reverse && AtWindow;
        public bool OnTop => Opened && UIOverlayGate.IsTopOwner(overlay,this) && Time.timeScale>0f;
        GameStateManager state;
        int openedFrame;
        public void Bind(GameStateManager progress, BoolEventChannelSO channel) {Close();state=progress;overlay=channel;}
        public bool CanInteract()=>isActiveAndEnabled && !Opened && state!=null && overlay && Time.timeScale>0f && !UIOverlayGate.IsLocked(overlay);
        public string GetPromptText()=>L("prompt");
        public void Interact(PlayerContext context)=>Open();
        public bool Open()
        {
            if(!CanInteract() || !UIOverlayGate.Acquire(overlay,this)) return false;
            Selected=keeperCopy?Folder.Volna:Folder.Anchor; Reverse=AtWindow=false;Opened=true;openedFrame=Time.frameCount;return true;
        }
        public void SelectFolder(Folder folder)
        {
            if(!OnTop || keeperCopy || (int)folder<0 || (int)folder>3)return;
            Selected=folder;Reverse=AtWindow=false;
        }
        public void Flip(){if(!OnTop || Selected!=Folder.Volna)return;Reverse=!Reverse;AtWindow=false;}
        public void MoveToWindow(bool near)
        {
            if(!OnTop || Selected!=Folder.Volna || !Reverse)return;
            AtWindow=near;
            if(VisibleImprint && !keeperCopy && state.Solve(StoryFactIds.Ledger)) onFirstRead.Invoke();
        }
        public void Close(){if(!Opened)return;Opened=Reverse=AtWindow=false;UIOverlayGate.Release(overlay,this);}
        void OnDisable()=>Close();
        string L(string key){string id="station.ledger."+key;string local="";if(standStrings)standStrings.TryGet(id,LocalizationService.CurrentLanguage,out local);return LocalizationService.GetText(id,local);}
        static readonly string[] Names={"anchor","seagull","shell","volna"};
        void Update()
        {
            var k=Keyboard.current;if(!OnTop || k==null || openedFrame==Time.frameCount)return;
            if(k.escapeKey.wasPressedThisFrame){Close();return;}
            if(k.leftArrowKey.wasPressedThisFrame)SelectFolder((Folder)(((int)Selected+3)%4));
            if(k.rightArrowKey.wasPressedThisFrame)SelectFolder((Folder)(((int)Selected+1)%4));
            if(k.fKey.wasPressedThisFrame)Flip();
            if(k.eKey.wasPressedThisFrame)MoveToWindow(!AtWindow);
        }
        void OnGUI()
        {
            if(!OnTop)return;
            const float w=620,h=410;
            float s=Mathf.Min(Screen.width/(w+16),Screen.height/(h+16));
            if(s<=0)return;
            Matrix4x4 old=GUI.matrix;var oldEnabled=GUI.enabled;var previousColor=GUI.color;
            try {
                GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-w*s)/2,(Screen.height-h*s)/2,0),Quaternion.identity,Vector3.one*s);
                GUI.Box(new Rect(0,0,w,h),GUIContent.none);
                var txt=new GUIStyle(GUI.skin.label){fontSize=21,wordWrap=true};
                var button=new GUIStyle(GUI.skin.button){fontSize=17,wordWrap=true};
                GUI.Label(new Rect(20,10,530,48),L("prompt"),txt);
                if(GUI.Button(new Rect(550,12,54,38),"Esc",button)){Close();return;}
                if(!keeperCopy) for(int i=0;i<4;i++){if(GUI.Button(new Rect(15+i*150,62,142,88),L(Names[i]),button))SelectFolder((Folder)i);}
                if(Selected!=Folder.Volna){GUI.Label(new Rect(22,164,580,80),L(Names[(int)Selected]),txt);return;}
                GUI.Label(new Rect(22,155,580,74),Reverse?(VisibleImprint?L("order28.back"):L("shaded")):L("order28.front"),txt);
                if(!Reverse){
                    GUI.color=new Color32(30,27,25,255);GUI.DrawTexture(new Rect(565,237,19,8),Texture2D.whiteTexture);GUI.color=previousColor;
                    GUI.Label(new Rect(22,241,575,68),L("guess_prompt"),txt);
                } else if(VisibleImprint)GUI.Label(new Rect(22,241,575,68),L("remark"),txt);
                if(GUI.Button(new Rect(20,333,270,54),L("flip"),button))Flip();
                GUI.enabled=Reverse;
                if(GUI.Button(new Rect(309,333,290,54),L(AtWindow?"away":"light"),button))MoveToWindow(!AtWindow);
            }finally{GUI.matrix=old;GUI.enabled=oldEnabled;GUI.color=previousColor;}
        }
    }
}
