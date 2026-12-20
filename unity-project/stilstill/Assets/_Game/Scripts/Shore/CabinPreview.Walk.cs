using System.Collections.Generic;
using MistAndEcho.Audio;
using MistAndEcho.Core;
using MistAndEcho.Evidence;
using MistAndEcho.Localization;
using MistAndEcho.Player;
using MistAndEcho.Puzzles;
using UnityEngine;
using UnityEngine.InputSystem;
using static MistAndEcho.Core.Palette;
using static UnityEngine.Mathf;

namespace MistAndEcho.Shore
{
    public sealed partial class CabinPreview
    {
        enum Watch { None, Kit, Walk, Print, Reverse, Flint, Lighting, Mirror, Signal, Dinner, Questions,
            Tea, Night, Windows, Rest, Dream, Shoes, Dawn, Goodbye, Trail, Title }
        Watch watch;
        EvidenceInventory pocket;
        readonly List<GameObject> kitchenTools = new();
        Transform shelfKit, crate, oil, phantom;
        EveningRound round;
        MemoryFlashController memory;
        MemoryAnchor shedMemory, plateMemory;
        float phaseStart, windowAt, echoAt, stepAt, noticeUntil;
        string notice;
        int lineNo, stepIndex;
        float Age => Time.time-phaseStart;
        Vector3 Feet => player.transform.position;
        static readonly Vector3 Hull = new(-6,-.52f,15.2f), Shed = new(-6,-.52f,9.5f), Rack = new(3.9f,-.52f,11.38f);
        static string Word(string key) => LocalizationService.GetText("watch."+key);
        static AudioBank Sounds => AudioManager.Bank;
        void Cue(AudioClip clip,float volume=.55f) => radio.PlayOneShot(clip,volume);
        void Notice(string key,float seconds=2.6f) { notice=key; noticeUntil=Time.time+seconds; }
        void SetWatch(Watch phase)
        {
            watch=phase;
            lineNo=0;
            phaseStart=Time.time;
            noticeUntil=0;
            player.SetMoveInput(Vector2.zero);
            player.ResetVelocity();
            player.SetSequenceLocked(!Free);
            glance=Vector2.zero;
            blur.weight=0;
            sleeves.gameObject.SetActive(false);
            blink.color=Color.clear;
        }
        bool Free => watch is Watch.Kit or Watch.Walk or Watch.Night or Watch.Rest or Watch.Dawn or Watch.Trail or Watch.Title;

        void Place(Vector3 point,float heading,float elevation=0)
        {
            var motor=player.GetComponent<CharacterController>();
            motor.enabled=false;
            player.transform.position=point+Vector3.up*.045f;
            player.ResetVelocity();
            motor.enabled=true;
            yaw=heading;
            pitch=elevation;
        }

        void SupperEyes(int shot)
        {
            // Follow the work from Rye's seat, including the radio and the injured ankle.
            blur.weight=0; // The reel's focus distances don't match the seated view.
            if (shot==19) return; // Leaning over the chart.
            Vector3 from = new(.95f,1.278f,-.045f);
            Vector3 aim = shot switch {
                0 or 1 => new(.95f,.882f,.445f),
                2 or 3 => new(1.91f,.82f,1.24f),
                4 or 5 => new(1.93f,1.38f,1.24f),
                8 => new(1.52f,.54f,2.1f),
                11 => new(-2.39f,1,-.38f),
                16 => new(.84f,1.05f,.85f),
                17 or 18 => logbook.position,
                _ => new(.95f,1.24f,1.19f)
            };
            if(shot==18) from+=new Vector3(0,.093f,.204f);
            eye.transform.SetPositionAndRotation(from,Quaternion.LookRotation(aim-from));
            eye.fieldOfView=shot is 0 or 1 or 18 ? 48 : 56;
        }

        void BeginWatch()
        {
            eveningShot=-1;
            PrepareWindow();
            SwingDoor(1);
            foreach(var tool in kitchenTools) tool.SetActive(false);
            sleeves.gameObject.SetActive(false);
            chair.position=new(.95f,0,1.31f);
            chair.localRotation=Quaternion.identity;
            kettle.position=OnStove;
            round=new EveningRound(state);
            memory=player.gameObject.AddComponent<MemoryFlashController>();
            memory.overlay=overlay;
            BuildWalk();
            PrepareBoat();
            BuildLamps();
            windowAt=state.Solved(StoryFactIds.RoundStarted) ? Time.time-8 : float.PositiveInfinity;
            shelfKit.gameObject.SetActive(!state.Solved(StoryFactIds.RoundStarted));
            oil.gameObject.SetActive(!state.Solved(EveningRound.Oil));
            if (state.Solved(EveningRound.Returned)) crate.position=Shed+new Vector3(.43f,.78f,1.38f);
            else if (state.Solved(StoryFactIds.CrateFound)) crate.gameObject.SetActive(false);
            SetWatch(shelfKit.gameObject.activeSelf ? Watch.Kit : Watch.Walk);
            if(watch==Watch.Kit) Place(new(-1.43f,0,.4f),41,9);
            else if(round.Lit || state.Solved(EveningRound.Prepared)) Place(Rack+new Vector3(0,0,-1.23f),0,9);
            else if(state.Solved(StoryFactIds.CrateFound)) Place(Shed+Vector3.right*.3f,0,12);
            else Place(new(-1.95f,0,3.8f),0,10);
            if(state.Solved(StoryFactIds.SupperDone)) { WindowLight(8); RestoreNight(); }
        }

        void WatchInput(Keyboard keys,bool next)
        {
            if (Free)
            {
                float Axis(Key plus,Key minus) => (keys[plus].isPressed?1:0)-(keys[minus].isPressed?1:0);
                player.SetMoveInput(new(Axis(Key.D,Key.A),Axis(Key.W,Key.S)));
                Vector2 delta=Mouse.current!=null ? Mouse.current.delta.ReadValue()*.125f : default;
                yaw+=delta.x+Axis(Key.RightArrow,Key.LeftArrow)*90*Time.deltaTime;
                pitch=Clamp(pitch-delta.y+Axis(Key.DownArrow,Key.UpArrow)*70*Time.deltaTime,-65,78);
                if (Feet.y < -1.65f)
                {
                    if (watch==Watch.Walk && round.Lit) Place(Rack+Vector3.back*1.25f,0);
                    else Place(new(-1.95f,0,3.7f),0,12);
                }
                if (player.CurrentHorizontalSpeed>.3f && Time.time>stepAt)
                {
                    stepAt=Time.time+.47f;
                    var steps=watch>=Watch.Trail && Feet.z<0 ? Sounds.grass : Sounds.wood;
                    Cue(steps[stepIndex++ % steps.Length],.18f);
                }
            }
            if (watch==Watch.Walk || watch==Watch.Kit)
            {
                if (keys.jKey.wasPressedThisFrame) { Notice("book",5); Cue(Sounds.paper); return; }
                if (watch==Watch.Walk && !round.Answered && keys.qKey.wasPressedThisFrame)
                {
                    var anchor=MemoryFlashController.FindBest(Feet,new[]{shedMemory,plateMemory},eye.transform.forward);
                    if (anchor && memory.TriggerFlash(anchor))
                    {
                        echoAt=Time.time;
                        Notice(anchor==shedMemory ? "wood" : "numbers",3);
                    }
                }
                if (next && !round.Answered) RoundAction(true);
                return;
            }
            if (watch==Watch.Print && next && Age>1.3f) { SetWatch(Watch.Reverse); Cue(Sounds.paper); }
            else if (watch==Watch.Reverse && next && Age>1.45f)
            {
                portrait.gameObject.SetActive(false);
                grip.gameObject.SetActive(false);
                paperShadow.gameObject.SetActive(false);
                crate.gameObject.SetActive(false);
                rake.intensity=.23f;
                state.Solve(StoryFactIds.FlounderPhoto);
                state.Solve(StoryFactIds.CrateFound);
                SetWatch(Watch.Walk); Notice("crate");
            }
            else if (watch==Watch.Flint && next && Age>1.1f)
            {
                wetCase.gameObject.SetActive(false);
                state.Solve(EveningRound.Wet);
                SetWatch(Watch.Walk);
            }
            else if (watch==Watch.Mirror && next && Age>.7f)
            {
                if(lineNo==0) { lineNo++; phaseStart=Time.time; }
                else { SetWatch(Watch.Signal); Cue(Sounds.unlock); }
            }
            else if (watch>=Watch.Dinner) LateInput(keys,next);
        }

        bool Near(Vector3 point,float radius=1.85f) => new Vector2(Feet.x-point.x,Feet.z-point.z).sqrMagnitude<radius*radius;
        void TakeEvidence(string id)
        {
            if (!pocket.HasItem(id)) pocket.AddItem(System.Array.Find(pocket.catalog,item=>item.itemId==id));
            state.Capture(pocket);
        }

        string RoundAction(bool use)
        {
            if (watch==Watch.Kit)
            {
                if (Feet.z>2.9f || !Near(shelfKitPoint,1.64f)) return Word("shelf");
                if(use)
                {
                    TakeEvidence("ColdLighter");
                    shelfKit.gameObject.SetActive(false);
                    OpenGangway();
                    state.Solve(StoryFactIds.RoundStarted);
                    Cue(Sounds.lighter); SetWatch(Watch.Walk);
                }
                return Word("kit");
            }
            if(round.Answered) return "";
            if(Near(Shed,2.05f))
            {
                if(oil.gameObject.activeSelf)
                {
                    if(use) { state.Solve(EveningRound.Oil); oil.gameObject.SetActive(false); Cue(Sounds.dial); Notice("shed"); }
                    return Word("oil");
                }
                if(state.Solved(StoryFactIds.CrateFound) && !state.Solved(EveningRound.Returned))
                {
                    if (use)
                    {
                        crate.position=Shed+new Vector3(.43f,.78f,1.38f);
                        crate.gameObject.SetActive(true); Cue(Sounds.wood[0]);
                        state.Solve(EveningRound.Returned);
                    }
                    return Word("return");
                }
                return state.Solved(EveningRound.Returned) ? "" : Word("shed");
            }
            if(Near(Hull,2.26f) && !state.Solved(StoryFactIds.CrateFound))
            {
                if(use) { SetWatch(Watch.Print); Cue(Sounds.paper); }
                return (state.Solved(StoryFactIds.KnockMarks)?LocalizationService.GetText("supper.hull")+"\n":"")+Word("box");
            }
            if(Near(Rack,2.25f)) return LampAction(use);
            return "";
        }
        static readonly Vector3 shelfKitPoint = new(.52f,1.2f,2.58f);

        void SwingDoor(float open)
        {
            var hinge=Quaternion.Euler(0,96*open,0);
            door.transform.SetPositionAndRotation(new Vector3(-2.55f,1.1f,2.86f)+hinge*Vector3.right*.60f,hinge);
        }

        void WatchView()
        {
            CursorMode(Free || watch==Watch.Tea && lineNo>=3);
            var view=eye.transform;
            if (Free)
            {
                eye.fieldOfView=64;
                view.SetPositionAndRotation(Feet+Vector3.up*1.53f,Quaternion.Euler(pitch,yaw,0));
            }
            float t=Age;
            bool day=watch>=Watch.Shoes;
            SkyAndFire(day ? CabinPhase.Morning : CabinPhase.Rain,t);
            if (watch is >=Watch.Dinner and <=Watch.Rest)
            {
                // Candlelight stays local. Keep cold fill at the window, not on the entire room.
                float flicker=Sin(Time.time*11)+Sin(Time.time*7.7f);
                supperCandle.intensity=.78f+.044f*flicker;
                candleFlame.localScale=new(1,1+.075f*flicker,1);
                window.color=new(.44f,.72f,1);
                window.intensity=watch>=Watch.Night ? .72f : 1.65f;
                key.intensity=.54f;
                fill.intensity=.34f;
                hearth.intensity=.93f;
                sun.intensity=.18f;
            }
            if (!day)
            {
                horizon.SetFloat("_Dusk",1);
                inlet.SetFloat("_Dusk",1);
            }

            RenderSettings.fogColor=day?FogMist:Color.Lerp(OvercastSky,FogMist,.12f);
            RenderSettings.fogDensity=day?.039f:.048f;
            // Fade the interior bed out across the porch; the shore already supplies surf.
            weather.volume=MoveTowards(weather.volume,.35f*(1-BeatAt(eye.transform.position.z,2.65f,5.1f)),Time.deltaTime*.52f);
            if (watch==Watch.Walk && float.IsPositiveInfinity(windowAt) && Feet.z>3.1f) windowAt=Time.time;
            glints.localScale=Vector3.one*Clamp(Vector3.Distance(Feet,glints.position)/1.07f,1,5.1f);
            if(watch<Watch.Dinner)
            {
                WindowLight(Max(0,Time.time-windowAt));
                float open=round.Answered ? BeatAt(7.7f-Feet.z,0,2.4f) : 1-BeatAt(Feet.z,5.1f,7.3f);
                SwingDoor(open);
                if (round.Answered && Feet.z<7.7f)
                {
                    fisherman.SetPositionAndRotation(new(-1.46f,0,2.38f),Quaternion.Euler(0,180,0));
                    PoseFisherman(0,6,-5,door.transform.TransformPoint(.37f,0,-.12f),null);
                    if (Feet.z<4.64f && Near(new(-1.95f,0,4.2f),1.25f)) StartDinner();
                }
            }
            if (shedMemory.IsPulsing)
            {
                float slide=BeatAt(Time.time-echoAt,.3f,1.3f);
                phantom.parent.localPosition=Shed+new Vector3(-1.06f*slide,0,.18f*slide);
                phantom.position=Vector3.Lerp(Shed+Vector3.forward*.73f,Hull-Vector3.forward*.47f,BeatAt(Time.time-echoAt,.6f,2.7f));
            }
            UpdateLamps(t);
            string text="";
            switch(watch)
            {
                case Watch.Kit: case Watch.Walk:
                    text=RoundAction(false);
                    if (watch==Watch.Walk && !round.Answered && text.Length!=0) text+="\n"+ActionText(Word("book"));
                    break;
                case Watch.Print: case Watch.Reverse:
                    bool back=watch==Watch.Reverse;
                    DirectBoat(back ? 2 : 1,t);
                    text=(back ? LocalizationService.GetText("supper.portrait")+"  "+LocalizationService.GetText("supper.half") : LocalizationService.GetText("supper.print"))+NextLine();
                    break;
                case Watch.Flint:
                    ShowFlint(t); text=LocalizationService.GetText("supper.wet")+NextLine(); break;
                case Watch.Lighting: case Watch.Mirror: case Watch.Signal:
                    text=LanternView(t); break;
                default: text=LateView(t); break;
            }
            if (Time.time<noticeUntil) text=notice=="book" ? LocalizationService.GetText("supper.log") : Word(notice);
            panel.gameObject.SetActive(!string.IsNullOrEmpty(text));
            subtitle.text=text;
        }
    }
}
