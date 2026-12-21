using MistAndEcho.Core;
using UnityEngine;
using static MistAndEcho.Core.Palette;
using static UnityEngine.Mathf;

namespace MistAndEcho.Shore
{
    public sealed partial class CabinPreview
    {
        readonly Transform[] plates=new Transform[3], lamps=new Transform[3], shutters=new Transform[3];
        readonly Light[] pools=new Light[3];
        readonly float[] heights=new float[3];
        Transform lever, answer, reflection, fracture, match;
        float resetAt=-10;
        int litCount;
        static readonly string[] Stamps={"knot","roof","wave"};
        static readonly Vector3 SignalAt=new(-2.2f,.43f,31);

        void BuildLamps()
        {
            var rack=Child("Last watch",Rack).transform;
            Barrier("Lantern rail",Rack+new Vector3(0,.71f,.021f),new(2.69f,1.42f,.31f));
            foreach(int i in new[]{-1,1}) Board("King post",new(1.16f*i,.37f,.062f),new(.146f,2.1f,.165f),TimberDark,false,rack);
            foreach(float y in new[]{.42f,.98f}) Board("Through rail",new(0,y,0),new(2.6f,.116f,.26f),FogMist,false,rack);
            var numerals=Child("Old watch numbers",Rack).transform;
            for(int i=0;i<3;i++)
            {
                float x=(i-1)*.745f;
                var station=Child("Wake • "+Stamps[i],Rack+Vector3.right*x).transform;
                var metal=Color.Lerp(TimberDark,AccentWarm,.39f);
                void Round(string label,float y,float width,float height,Color colour)
                {
                    Shape(label,new(0,y,0),new(width,height*.5f,width),colour,type:PrimitiveType.Cylinder,parent:station);
                }
                Round("Cistern",1.118f,.348f,.152f,HeroPrimary);
                Round("Burner",1.199f,.266f,.032f,metal);
                Round("Cotton",1.236f,.028f,.068f,TimberDark);
                Round("Crown",1.627f,.388f,.044f,metal);
                Round("Vent",1.685f,.214f,.102f,HeroPrimary);
                Round("Cowl",1.749f,.283f,.034f,metal);
                for(int j=0;j<12;j++)
                {
                    float a=PI*j/6;
                    Shape("Vent slot",new(.106f*Sin(a),1.69f,.106f*Cos(a)),new(.027f,.051f,.012f),ShadowCool,parent:station).localEulerAngles=new(0,j*30,0);
                }
                var wire=new Vector3[15];
                for(int j=0;j<wire.Length;j++) wire[j]=new(.178f*Cos(PI*j/14),1.598f+.245f*Sin(PI*j/14),.077f*Sin(PI*j/14));
                Tube(station,"Bail",wire,.009f,Paint(TimberDark));
                for(int s=-1;s<=1;s+=2)
                    Shape("Stay",new(s*.144f,1.412f,0),new(.024f,.415f,.025f),metal,parent:station);
                var glass=Shape("Chimney",new(0,1.401f,0),new(.281f,.203f,.281f),FogMist,type:PrimitiveType.Cylinder,parent:station);
                glass.GetComponent<Renderer>().sharedMaterial=look.SoftLight(HeroSecondary,.48f,5);
                if(i==1) fracture=Tube(station,"Crack",new Vector3[]{new(-.064f,1.57f,-.132f),new(.012f,1.44f,-.147f),new(-.017f,1.39f,-.148f),new(.048f,1.31f,-.139f)},.005f,Paint(HeroSecondary));
                shutters[i]=Shape("Seaward shutter",new(0,1.405f,.168f),new(.334f,.437f,.032f),ShadowCool,parent:station);
                lamps[i]=Child("Wick light",station.position+Vector3.up*1.333f).transform;
                Shape("Oil flame",default,new(.069f,.173f,.065f),AccentWarm,type:PrimitiveType.Sphere,parent:lamps[i]).GetComponent<Renderer>().sharedMaterial=look.Lit(AccentWarm,9);
                look.Halo(lamps[i],new(0,0,-.074f),.89f,AccentWarm,.84f);
                pools[i]=Lamp(lamps[i].position+Vector3.back*.21f,AccentWarm,2.67f);
                plates[i]=Shape("Keeper",new(0,.884f,-.163f),new(.188f,.268f,.038f),metal,parent:station);
                for(int j=-1;j<=1;j+=2)
                    Shape("Rivet",new(0,.29f*j,-.58f),new(.128f,.087f,.37f),GroundMuted,type:PrimitiveType.Sphere,parent:plates[i]);
                // The marks stay fixed when the actual brass latch slides.
                var ink=look.Lit(Color.Lerp(AccentWarm,HeroSecondary,.52f),.46f);
                var mark=new Vector3(0,1.118f,-.182f);
                var path=new Vector3[31];
                for(int j=0;j<path.Length;j++)
                {
                    float a=2*PI*j/30;
                    path[j]=mark+(i==0 ? new Vector3(.087f*Cos(a),.048f*Sin(2*a),.008f*Sin(a)) : new Vector3((j-15)*.0065f,.031f*Sin(a*1.65f),0));
                }
                if(i==1) path=new[]{mark+new Vector3(-.09f,-.024f,0),mark+Vector3.up*.053f,mark+new Vector3(.09f,-.024f,0)};
                Tube(station,"Stamp",path,.009f,ink);
                int count=i==2?1:i+2;
                for(int j=0;j<count;j++) Shape("Index",new(x+(j-(count-1)*.5f)*.077f,1.94f,0),new(.029f,.17f,.025f),AccentMemory,parent:numerals)
                    .GetComponent<Renderer>().sharedMaterial=look.Lit(AccentMemory,3);
            }
            plateMemory=Memory("shore.plates",Rack,numerals.gameObject);
            lever=Child("Release",Rack+new Vector3(1.11f,1.19f,-.172f)).transform;
            Shape("Arm",new(0,.148f,0),new(.042f,.31f,.041f),Brass,parent:lever);
            Shape("Grip",new(0,.306f,0),new(.082f,.069f,.081f),GroundMuted,type:PrimitiveType.Sphere,parent:lever);
            Lamp(Rack+new Vector3(0,1.94f,-.87f),HeroSecondary,3.8f).intensity=2.1f;
            answer=Child("Launch beyond the spit",SignalAt).transform;
            Shape("White light",default,Vector3.one*.153f,HeroSecondary,type:PrimitiveType.Sphere,parent:answer).GetComponent<Renderer>().sharedMaterial=look.Lit(HeroSecondary,38);
            look.Halo(answer,Vector3.back*.05f,1.14f,HeroSecondary,10);
            answer.gameObject.SetActive(false);
            match=Child("Match",Vector3.zero).transform;
            Shape("Stick",new(.045f,-.023f,-.028f),new(.006f,.006f,.125f),GroundMuted,parent:match).localEulerAngles=new(23,-51,0);
            Shape("Tip",Vector3.up*.014f,new(.015f,.042f,.016f),AccentWarm,type:PrimitiveType.Sphere,parent:match).GetComponent<Renderer>().sharedMaterial=look.Lit(AccentWarm,8);
            look.Halo(match,default,.233f,AccentWarm,1.8f);
            match.gameObject.SetActive(false);
            BuildReflection();
        }

        Material watchGlass;
        Material PortraitGlass(bool daylight)
        {
            var material=new Material(Resources.Load<Shader>("WatchGlass"));
            material.SetTexture("_Faces",Resources.Load<Texture2D>("WatchPortraits"));
            material.SetFloat("_Dream",daylight ? 1 : 0);
            owned.Add(material);
            return material;
        }

        void BuildReflection()
        {
            watchGlass=PortraitGlass(false);
            reflection=Plane("Silvered glass",Rack+new Vector3(0,1.42f,-.163f),new(.266f,.35f,1),default,watchGlass);
            reflection.gameObject.SetActive(false);
        }

        int Plate()
        {
            var forward=eye.transform.forward;
            float x=Feet.x-Rack.x;
            if(forward.z>.25f) x+=forward.x*(Rack.z-Feet.z)/forward.z;
            return Clamp(RoundToInt(x/.745f)+1,0,2);
        }

        string LampAction(bool use)
        {
            if (!state.Solved(EveningRound.Oil)) return Word("needOil");
            if (!state.Solved(EveningRound.Returned)) return Word(state.Solved(StoryFactIds.CrateFound)?"carry":"spares");
            if (!state.Solved(EveningRound.Prepared))
            {
                bool clean=state.Solved("shore.wiped"), fixedGlass=state.Solved("shore.new_glass");
                if(use)
                {
                    state.Solve(!clean?"shore.wiped":!fixedGlass?"shore.new_glass":EveningRound.Prepared);
                    Cue(!clean?Sounds.fold:!fixedGlass?Sounds.dial:Sounds.lighter);
                }
                return Word(!clean?"clean":!fixedGlass?"replace":"pour");
            }
            if(!state.Solved(EveningRound.Wet))
            {
                if(use) { lastStrikeTime=-1; SetWatch(Watch.Flint); Cue(Sounds.lighter); }
                return Word("strike");
            }
            if(round.Count<3)
            {
                int index=Plate();
                if(use && Time.time>resetAt+.46f)
                {
                    if(!round.Lift(index)) { resetAt=Time.time; Cue(Sounds.locked); Notice("reset",1.35f); }
                    else { noticeUntil=0; Cue(round.Count==3?Sounds.unlock:Sounds.dial); }
                }
                return Word(Stamps[index]);
            }
            if(!round.Lit)
            {
                if(use) { SetWatch(Watch.Lighting); litCount=0; }
                return Word("matches");
            }
            if(use) SetWatch(Watch.Mirror);
            return Word("handle");
        }

        void UpdateLamps(float t)
        {
            fracture.gameObject.SetActive(!state.Solved("shore.new_glass") && !round.Lit);
            Vector3 centre=Vector3.zero;
            int burning=0;
            float opened=round.Answered ? 1 : watch==Watch.Signal ? BeatAt(t,0,.91f) : 0;
            lever.localRotation=Quaternion.Euler(-91*opened,0,0);
            for(int i=0;i<3;i++)
            {
                float h=Time.time-resetAt;
                heights[i]=MoveTowards(heights[i],round.Raised(i)?.154f:0,Time.deltaTime*.51f);
                plates[i].localPosition=new(0,.884f+heights[i]+(h<.43f?.017f*Sin(47*h):0),-.163f);
                shutters[i].localPosition=new(0,1.405f-.47f*opened,.168f);
                bool on=watch<Watch.Shoes && (round.Lit || watch==Watch.Lighting && i<litCount);
                lamps[i].gameObject.SetActive(on);
                pools[i].enabled=on;
                if(on) { centre+=lamps[i].position; burning++; }
                pools[i].intensity=1.11f+.089f*Sin(Time.time*11+i*2);
            }
            if(burning>0) centre/=burning;
            var signals=new Vector4(centre.x,centre.y,centre.z,.038f*burning);
            inlet.SetVector("_Signals",signals);
            wetDeck.SetVector("_Signals",signals);
            SetHarbourLamp(watch<Watch.Shoes);
            if (watch==Watch.Walk && round.Lit && !round.Answered) plateMemory.SetAnchorActive(false);
        }

        void ShowFlint(float t)
        {
            wetCase.gameObject.SetActive(true);
            var view=eye.transform;
            view.SetPositionAndRotation(Rack+new Vector3(0,1.48f,-.84f),Quaternion.Euler(22,0,0));
            eye.fieldOfView=38;
            float pull=BeatAt(t,.24f,.56f)-BeatAt(t,.735f,.96f);
            float strike=BeatAt(t,.57f,.735f);
            wetCase.SetPositionAndRotation(view.TransformPoint(.018f,-.032f,.275f),view.rotation*Quaternion.Euler(9,-12,-12+6*pull));
            steel.localRotation=Quaternion.Euler(0,0,120*strike);
            lidPivot.localRotation=Quaternion.Euler(0,0,-125*BeatAt(t,.1f,.32f));
            Strike(pull,strike,1-BeatAt(t,.12f,.31f));
            if(lastStrikeTime<.55f && t>=.55f) Cue(Sounds.click,.24f);
            lastStrikeTime=t;
            bead.localPosition=new(-.005f,.043f-.018f*BeatAt(t,.56f,2),-.0085f);
        }

        string LanternView(float t)
        {
            var view=eye.transform;
            if(watch==Watch.Lighting)
            {
                float lane=Clamp(t/1.49f,0,2.999f);
                int i=(int)lane;
                float reach=Sin(PI*(lane-i));
                view.position=Rack+new Vector3(.745f*(SmoothStep(0,1,BeatAt(lane,.67f,1.32f))+BeatAt(lane,1.67f,2.32f)-1),1.52f,-.763f);
                view.rotation=Quaternion.Euler(10,0,0);
                eye.fieldOfView=54;
                sleeves.gameObject.SetActive(true);
                match.gameObject.SetActive(true);
                match.position=lamps[i].position+new Vector3(.054f*(1-reach),-.046f,-.39f+.353f*reach);
                ryeRight.Reach(view.position+new Vector3(.185f,-.21f,-.08f),match.position+new Vector3(.148f,-.066f,-.112f));
                ryeRight.Turn(Quaternion.Euler(6,-43,36),.68f);
                ryeLeft.Reach(view.position+new Vector3(-.17f,-.31f,0),view.position+new Vector3(-.28f,-.49f,.31f));
                if(reach>.94f && litCount<=i) { litCount=i+1; Cue(Sounds.lighter,.31f); }
                if(t>4.5f) { match.gameObject.SetActive(false); round.Ignite(); SetWatch(Watch.Walk); }
                return "";
            }
            var glass=reflection.position;
            var close=glass+new Vector3(.004f,.024f,-.438f);
            if(watch==Watch.Mirror)
            {
                reflection.gameObject.SetActive(true);
                view.position=close; view.LookAt(glass);
                eye.fieldOfView=38;
                float tug=BeatAt(t,0,.8f);
                if(lineNo==1) tug=1-tug;
                watchGlass.SetFloat("_Lean",tug);
                return Word(lineNo==0?"collar":"slept")+NextLine();
            }
            watchGlass.SetFloat("_Echo",1-BeatAt(t,0,.52f));
            reflection.gameObject.SetActive(t<.88f);
            float pull=BeatAt(t,.57f,2.11f);
            // Look between the two cowls, not through them.
            view.position=Vector3.Lerp(close,Rack+new Vector3(-.34f,1.73f,-.26f),pull);
            view.rotation=Quaternion.Slerp(Quaternion.LookRotation(glass-close),Quaternion.LookRotation(SignalAt-view.position),pull);
            eye.fieldOfView=Lerp(35,42,pull);
            float pulse=t-5.22f;
            bool light=pulse>=0 && pulse<3.12f && Repeat(pulse,1.04f)<.54f;
            answer.gameObject.SetActive(light);
            if(pulse>=3.2f && lineNo==0) { lineNo=1; Cue(Sounds.wood[1]); }
            if(pulse>5.85f)
            {
                round.Reply(); SetWatch(Watch.Walk);
                yaw=view.eulerAngles.y; pitch=3;
            }
            return pulse<0?"":Word(pulse<3.2f?"flashes":"reply");
        }
    }
}
