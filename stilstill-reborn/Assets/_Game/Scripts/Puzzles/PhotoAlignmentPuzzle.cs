using MistAndEcho.Core;
using MistAndEcho.Evidence;
using MistAndEcho.Interaction;
using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using UnityEngine;
using UnityEngine.Events;

namespace MistAndEcho.Puzzles
{
    public sealed class PhotoAlignmentPuzzle : MonoBehaviour,IInteractable
    {
        public string Aligned = "alignment";
        public string requiredItemId;
        public enum Frame { First, Second }
        public BoolEventChannelSO overlay;
        public event System.Action Changed;
        public UnityEvent onAligned = new();
        public bool IsSolved => state!=null && state.Solved(Aligned);
        public bool Opened { get; private set; }
        public Frame Selected { get; private set; }
        public bool Mirrored { get; private set; }
        public string Message { get; private set; }
        private GameStateManager state;
        private EvidenceInventory items;

        public void Bind(GameStateManager progress, EvidenceInventory inventory, BoolEventChannelSO channel)
        {
            Close();
            state=progress;items=inventory;overlay=channel;
        }
        public static bool Match(Frame frame,bool flip)=>frame==Frame.Second && flip;
        public bool CanInteract()=>isActiveAndEnabled && !Opened && state!=null && items && (string.IsNullOrEmpty(requiredItemId) || items.HasItem(requiredItemId))
            && overlay && !UIOverlayGate.IsLocked(overlay) && Time.timeScale>0;
        public string GetPromptText()=>LocalizationService.GetText("alignment.inspect", "Совместить");
        public void Interact(PlayerContext context)=>Open();

        public bool Open()
        {
            if(!CanInteract() || !UIOverlayGate.Acquire(overlay,this)) return false;
            Opened=true;Selected=IsSolved?Frame.Second:Frame.First;Mirrored=IsSolved;
            Message=IsSolved?"alignment.date":"alignment.pick";
            Changed?.Invoke();
            return true;
        }

        public bool OnTop => Opened && UIOverlayGate.IsTopOwner(overlay,this) && Time.timeScale>0;
        private bool Editable => OnTop && !IsSolved;
        public void Choose(Frame frame)
        {
            if(!Editable || (frame!=Frame.First && frame!=Frame.Second))return;
            Selected=frame; Message="alignment.pick";
            Changed?.Invoke();
        }
        public void Flip()
        {
            if(!Editable)return;
            Mirrored=!Mirrored;Message="alignment.pick";
            Changed?.Invoke();
        }
        public void Hint()
        {
            if(!Editable)return;
            Message="alignment.hint";Changed?.Invoke();
        }
        public bool Align()
        {
            if(!Editable)return false;
            if(!items || !(string.IsNullOrEmpty(requiredItemId) || items.HasItem(requiredItemId))){Close();return false;}
            if(!Match(Selected,Mirrored))
            {
                Message=Selected==Frame.First?"alignment.post":"alignment.window";
                Changed?.Invoke();
                return false;
            }
            Close();
            if(!state.Solve(Aligned))return false;
            onAligned.Invoke();
            return true;
        }
        public void Close()
        {
            if(!Opened)return;
            Opened=false;
            Changed?.Invoke();
            UIOverlayGate.Release(overlay,this);
        }
        private void OnDisable()=>Close();
    }
}
