using UnityEngine;
using MistAndEcho.Narrative;
using MistAndEcho.Player;

namespace MistAndEcho.Puzzles
{
    // The local X axis runs from the first bank to the second on both crossings.
    public sealed class AnchoredSpan
    {
        public float Age { get; private set; }
        public float Side { get; private set; }
        public float Seconds { get; private set; }
        public bool Active { get; private set; }
        ThirdPersonMover mover;
        public void Begin()
        {
            Stop();
            Age=Side=Seconds=0;
        }
        public bool Advance(ChapterOneController chapter, bool fading)
        {
            if (Time.timeScale<=0 || UIOverlayGate.IsLocked(chapter.overlay)) return false;
            if (!fading) Age+=Time.deltaTime;
            return true;
        }
        public void Rescue(ThirdPersonMover actor,float x,bool east,float tolerance)
        {
            mover=actor;
            Side=Mathf.Abs(x)<=tolerance ? (east?1:-1) : Mathf.Sign(x);
            Seconds=0;
            Active=true;
        }
        public bool Step(Transform origin,float x,float threshold,float landing,float y)
        {
            if (!Active || mover.IsInputPaused || mover.IsSequenceLocked) return false;
            Seconds+=Time.deltaTime;
            float along=Side*x;
            var target=origin.TransformPoint(Side*landing,y,0);
            if(along>=threshold || Seconds>=5)
            {
                Stop();
                if(along<threshold)
                {
                    var cc=mover.GetComponent<CharacterController>();
                    cc.enabled=false;
                    mover.transform.position=target;
                    mover.ResetVelocity();
                    cc.enabled=true;
                }
                return true;
            }
            mover.GuideInteraction(target,Seconds<.38f ? 0 : landing-along);
            return false;
        }
        public void Stop()
        {
            if (Active && mover) mover.EndInteractionGuide();
            Active=false;
        }
    }
}