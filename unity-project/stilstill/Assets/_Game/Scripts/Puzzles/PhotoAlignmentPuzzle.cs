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
        public const string Aligned="house.photo_aligned";
        public enum Frame { Branch, Swallow }
        public BoolEventChannelSO overlay;
        public PhotoAlignmentUI view;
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
        public static bool Match(Frame frame,bool flip)=>frame==Frame.Swallow && flip;
        public bool CanInteract()=>isActiveAndEnabled && !Opened && state!=null && items && items.HasItem("Photo_Ashwick_Full")
            && overlay && !UIOverlayGate.IsLocked(overlay) && Time.timeScale>0;
        public string GetPromptText()=>LocalizationService.GetText("ep27.inspect");
        public void Interact(PlayerContext context)=>Open();

        public bool Open()
        {
            if(!CanInteract() || !UIOverlayGate.Acquire(overlay,this)) return false;
            Opened=true;Selected=IsSolved?Frame.Swallow:Frame.Branch;Mirrored=IsSolved;
            Message=IsSolved?"ep27.date":"ep27.pick";
            if(view)view.Present(this);
            return true;
        }

        public bool OnTop => Opened && UIOverlayGate.IsTopOwner(overlay,this) && Time.timeScale>0;
        private bool Editable => OnTop && !IsSolved;
        public void Choose(Frame frame)
        {
            if(!Editable || (frame!=Frame.Branch && frame!=Frame.Swallow))return;
            Selected=frame; Message="ep27.pick";
            if(view)view.Refresh();
        }
        public void Flip()
        {
            if(!Editable)return;
            Mirrored=!Mirrored;Message="ep27.pick";
            if(view)view.Refresh();
        }
        public void Hint()
        {
            if(!Editable)return;
            Message="ep27.hint";if(view)view.Refresh();
        }
        public bool Align()
        {
            if(!Editable)return false;
            if(!items || !items.HasItem("Photo_Ashwick_Full")){Close();return false;}
            if(!Match(Selected,Mirrored))
            {
                Message=Selected==Frame.Branch?"ep27.post":"ep27.window";
                if(view)view.Refresh();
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
            if(view)view.Hide();
            UIOverlayGate.Release(overlay,this);
        }
        private void OnDisable()=>Close();
    }
}
