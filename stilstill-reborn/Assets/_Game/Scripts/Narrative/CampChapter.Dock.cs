using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using MistAndEcho.Core;
using MistAndEcho.UI;
using MistAndEcho.Evidence;
using MistAndEcho.Puzzles;
using MistAndEcho.Localization;

namespace MistAndEcho.Narrative
{
    public sealed partial class CampChapter
    {
        readonly AnchoredSpan span=new();
        bool fromEast, launched, fading;
        float fade;
        int dockCue;
        string DockGoal()
        {
            if(!launched)return null;
            if(span.Active)return English?"Keep your balance":"Держи равновесие";
            if(fading || (fromEast?P.x<=235:P.x>=248.2f))return null;
            if(span.Age<2.4f)
                return English?"Keep Echo active · wait for the planks":"Не выключай Q · дождись последней доски";
            if(span.Age>=12.4f)
                return English?"The planks are fading":"Настил исчезает · иди к берегу";
            if(OnSpan)return fromEast?(English?"Walk to the pier":"К причалу"):(English?"Walk to the boathouse":"К лодочному сараю");
            return English?"Cross now · Echo can be switched off":"Иди по настилу · Q можно выключить";
        }
        public bool DockIdle=>!launched;
        public bool OnSpan=>launched && P.x>235 && P.x<248.2f && Mathf.Abs(P.z-138)<1.7f;
        void Launch(bool east)
        {
            fromEast=east;
            span.Begin();
            launched=true;fade=0;fading=false;dockCue=0;
            plankRoot.SetActive(true);
            Fx("Wood");
            SetBoards(0);
        }
        void SetBoards(float age)
        {
            int count=planks.Length;
            for(int i=0;i<count;i++)
            {
                int section=(fromEast?count-1-i:i)*4/count;
                float rise=Mathf.SmoothStep(0,1,Mathf.Clamp01((age-.6f*section)/.6f));
                var plank=planks[i];
                float offset=0;
                if(fading)
                {
                    float side=span.Side==0?(fromEast?-1:1):span.Side;
                    float position=plank.localPosition.x*side;
                    float front=span.Active ? (P.x-241.6f)*side-1.05f : -7.8f+fade*16;
                    offset=Mathf.Clamp01((front-position)*1.6f);
                }
                var point=plank.localPosition;
                point.y=-.065f-1.58f*(1-rise+offset);
                plank.localPosition=point;
                plank.GetComponent<BoxCollider>().enabled=age>=2.4f && offset<.1f;
            }
        }
        void TickDock()
        {
            if (Has("DockUnlocked") && P.x>=248.2f && Near(250,138,3,2) && chapter.mover.IsGrounded && Set("BoathouseReached"))
                Save(NotebookSpread.Boathouse);
            if(!launched)return;
            if(!span.Advance(chapter,fading))return;
            if(!fading && span.Age<2.4f && (!Q || !Near(fromEast?249.5f:234,138,2.1f,1.8f)))
            {EndDock();return;}
            if(!fading && dockCue<4 && span.Age>=(dockCue+1)*.6f)
            {
                dockCue++;
                Fx("Footsteps/Wood/1",dockCue==4?.56f:.29f);
            }
            if(!fading && span.Age>=2.4f)
            {
                pathRails.SetActive(true); stops.SetActive(false);
                if(span.Age>=14.4f || !Near(241.6f,138,9,2.6f))
                {
                    fading=true;
                    if(OnSpan)span.Rescue(chapter.mover,P.x-241.6f,fromEast,.05f);
                    else stops.SetActive(true);
                }
            }
            if(fading)
            {
                if(span.Active)
                {
                    if(span.Step(plankRoot.transform,P.x-241.6f,6.94f,7.7f,.13f))
                    {
                        if(span.Side>0 && Set("BoathouseReached"))Save(NotebookSpread.Boathouse);
                        stops.SetActive(true);
                    }
                }
                else fade+=Time.deltaTime/2;
                if(fade>=1){EndDock();return;}
            }
            SetBoards(span.Age);
        }
        void EndDock()
        {
            span.Stop();
            launched=fading=false;
            plankRoot.SetActive(false);pathRails.SetActive(false);stops.SetActive(true);
            ring.localRotation=ringBack.localRotation=Quaternion.identity;
        }
    }
}
