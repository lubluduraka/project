using System;
using MistAndEcho.Core;
using MistAndEcho.Evidence;
using MistAndEcho.Interaction;
using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using UnityEngine;

namespace MistAndEcho.Puzzles
{
    // One manually operated shutter. The memory pulse may highlight the wood, never operate it.
    public sealed class AtticShutterExperiment : MonoBehaviour, IInteractable
    {
        public DialogueManager dialogue;
        public DialogueSequenceSO sill;
        public BoolEventChannelSO overlay;
        public Transform shoeMarks, shutter, board, cup, ray;
        public Transform[] path;
        public GameObject seaLight, distantFire, darkRoom, moth, halfPhoto;
        public AudioSource air, creak, knock, drag, cat;
        public EvidenceItemSO right;
        [Min(.05f)] public float radius=.51f;
        public bool Closed { get; private set; }
        public float Seconds { get; private set; }
        public bool Complete => state != null && state.Solved(StoryFactIds.AtticExperiment);
        public event Action<string> Cue;
        private GameStateManager state;
        private EvidenceInventory items;
        private Transform player;
        private float reprise;
        private bool cached, once, wasHere;
        private Quaternion open, flat, upright;
        private int fired;

        private bool Free => state != null && items && overlay && isActiveAndEnabled && Time.timeScale > 0
            && !UIOverlayGate.IsLocked(overlay);
        private bool InMarks(Transform feet)
        {
            if (!shoeMarks || !feet) return false;
            var d=feet.position-shoeMarks.position;
            return Mathf.Abs(d.y) <= 1.2f && new Vector2(d.x,d.z).sqrMagnitude <= radius*radius;
        }
        public bool PhotoAvailable => Complete && items && right && right.itemId=="Photo_Ashwick_B" &&
            !items.HasItem(right) && !items.HasItem("Photo_Ashwick_Full") &&
            !state.collectedIds.Contains(right.itemId) && !state.collectedIds.Contains("Photo_Ashwick_Full");
        public bool Take()
        {
            if (!Free || !PhotoAvailable || !items.AddItem(right)) return false;
            state.Capture(items);
            if (halfPhoto) halfPhoto.SetActive(false);
            Say("back");
            return true;
        }

        public void Bind(GameStateManager progress, EvidenceInventory inventory, DialogueManager manager, BoolEventChannelSO channel)
        {
            state=progress; items=inventory; dialogue=manager; overlay=channel;
            if(!cached)
            {
                if(shutter) open=shutter.localRotation;
                if(board) flat=board.localRotation;
                if(cup) upright=cup.localRotation;
                cached=true;
            }
            ResetAttempt(); once=Complete; wasHere=false;
        }

        public bool CanInteract() => Free && !Complete;
        public string GetPromptText() => LocalizationService.GetText(Closed ? "ep25.open" : "ep25.close");
        public void Interact(PlayerContext context) => Toggle(context?.PlayerTransform);
        public bool Toggle(Transform feet)
        {
            if (!CanInteract() || !feet) return false;
            if (Closed)
            {
                if(feet != player) return false;
                if (Seconds < 8) { ResetAttempt(); return true; }
                state.Solve(StoryFactIds.AtticExperiment);
                Closed=false; reprise=0; wasHere=true;
                Visuals();
                if (dialogue && sill && !dialogue.IsBlockingMovement) dialogue.StartDialogue(sill);
                return true;
            }
            if (!InMarks(feet)) { Say("marks"); return false; }
            Closed=true; player=feet;
            Sound(air); Say("air");
            Visuals();
            return true;
        }

        private void Say(string key)
        {
            Cue?.Invoke(key);
            if(dialogue) dialogue.ShowTransientSubtitle(LocalizationService.GetText("ep25."+key),"",1.82f);
        }
        private static void Sound(AudioSource source) { if(source && source.clip) source.PlayOneShot(source.clip); }

        public static float Lift(float time)
        {
            static float Pulse(float t,float span) => t>0 && t<span ? Mathf.Sin(Mathf.PI*t/span) : 0;
            return 7*Pulse(time-6,.18f)+7*Pulse(time-6.253f,.19f)+11*Pulse(time-6.53f,.73f);
        }

        public void Advance(float dt)
        {
            if (!Free || dt<=0) return;
            if (Complete)
            {
                reprise+=dt;
                wasHere &= InMarks(player);
                if (!once && reprise>=8)
                {
                    if (wasHere) { Sound(cat); Say("cat"); }
                    once=true;
                }
                Visuals();
                return;
            }
            if (!Closed) return;
            if (!player || (Seconds<8 && !InMarks(player))) { ResetAttempt(); return; }
            Seconds+=dt;
            if (fired==0 && Seconds>=4) { soundCue(creak,"creak"); fired++; }
            if (fired==1 && Seconds>=6) { soundCue(knock,"steps"); fired++; }
            if (fired==2 && Seconds>=6.253f) { Sound(knock); fired++; }
            if (fired==3 && Seconds>=6.53f) { Sound(drag); fired++; }
            if (fired==4 && Seconds>=8) { Say("light"); fired++; }
            Visuals();
            void soundCue(AudioSource src,string key) { Sound(src); Say(key); }
        }

        private void Visuals()
        {
            bool done=Complete;
            if(shutter) shutter.localRotation=open*Quaternion.Euler(0,Closed ? -84 : 0,0);
            if(darkRoom) darkRoom.SetActive(Closed);
            if(seaLight) seaLight.SetActive(Closed && Seconds>=8 && (Seconds-8)%8<1.38f);
            if(distantFire) distantFire.SetActive(done || (Closed && Seconds>=8));
            if(cup) cup.localRotation=upright*Quaternion.Euler(0,0,done?180:0);
            if(moth) moth.SetActive(!done);
            if(board) board.localRotation=flat*Quaternion.Euler(done ? -31f : -Lift(Seconds),0,0);
            if(halfPhoto) halfPhoto.SetActive(PhotoAvailable);
            if(!ray) return;
            float sweep=(reprise%8)/2.75f;
            bool show=done && sweep<1 && path!=null && path.Length>=2;
            ray.gameObject.SetActive(show);
            if (!show) return;
            float u=sweep*(path.Length-1);
            int i=Mathf.Min(Mathf.FloorToInt(u),path.Length-2);
            if(path[i] && path[i+1]) ray.position=Vector3.Lerp(path[i].position,path[i+1].position,u-i);
        }

        private void ResetAttempt()
        {
            player=null; Closed=false; Seconds=0; reprise=0; fired=0;
            foreach(var source in new[]{air,creak,knock,drag}) if(source) source.Stop();
            Visuals();
        }
        private void OnDisable() { if (cached) ResetAttempt(); }
        private void Update() => Advance(Time.deltaTime);
    }
}
