using MistAndEcho.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using static MistAndEcho.Core.Palette;
using static UnityEngine.Mathf;

namespace MistAndEcho.Shore
{
    public sealed partial class CabinPreview
    {
        static readonly string[] WindowLines={"369","371","373","377","waveBack","381","383","387","389"};
        static readonly string[] SunLines={"397","399","401","403","405","shutter"};
        static readonly Vector3 Hill = new(13.45f,5.86f,26.8f);
        Transform distant, curtain, blanket, bandage;
        bool byBed;
        float answerAt=-50;

        void BuildRise()
        {
            var house=Child("Above the orchards",Hill).transform;
            house.localEulerAngles=new(0,23,0);
            Board("Gable",new(0,-1.47f,1.39f),new(4.22f,4.55f,2.7f),HeroPrimary,false,house);
            for(int s=-1;s<=1;s+=2)
            {
                Board("Roof",new(1.13f*s,1.11f,1.37f),new(2.94f,.204f,3.98f),ShadowCool,false,house).localEulerAngles=new(0,0,-s*28);
                Shape("Shutter",new(.54f*s,0,-.077f),new(.25f,.91f,.101f),TimberDark,parent:house);
            }
            Shape("Chimney",new(.99f,1.46f,1.31f),new(.38f,1.98f,.54f),ShadowCool,parent:house);
            distant=Child("A moving light",house.TransformPoint(0,0,-.15f)).transform;
            distant.rotation=house.rotation;
            Shape("Pane",default,new(.47f,.61f,.07f),HeroSecondary,parent:distant).GetComponent<Renderer>().sharedMaterial=look.Lit(HeroSecondary,21);
            look.Halo(distant,Vector3.back*.091f,3.9f,AccentWarm,3.8f);
            distant.gameObject.SetActive(false);
            Shape("Headland",Hill+new Vector3(3,-7,4),new(19.1f,9.5f,22),GroundMuted,type:PrimitiveType.Sphere);
            for(int i=0;i<16;i++)
            {
                float a=i*2.39f;
                var foot=new Vector3(12.2f+Sin(a)*3.54f,.18f+Cos(21*i)*.71f,21.67f+i*.4f);
                var tree=Child("Apple tree",foot).transform;
                Tube(tree,"Trunk",new Vector3[]{new(0,-2,0),new(.11f,1.7f,.06f),new(-.14f,2.8f,.17f)},.105f,Paint(TimberDark));
                for(int j=0;j<3;j++)
                {
                    var at=new Vector3(.69f*Sin(j*2.1f+a),2.88f+.5f*Cos(j+a),.81f*Cos(j*2+a));
                    Tube(tree,"Crotch",new Vector3[]{new(.08f,1.68f,0),at},.058f,Paint(TimberDark));
                    Shape("Crown",at,new(1.74f,1.23f,1.66f),Color.Lerp(HeroPrimary,FoliageDry,.18f+.13f*Sin(j+i)),type:PrimitiveType.Sphere,parent:tree);
                }
            }
            curtain=Child("Window linen",new(2.61f,1.86f,2.72f)).transform;
            for(int i=0;i<11;i++)
            {
                var strip=Shape("Pleat",new(-i*.118f,.013f*Cos(i),.025f*Sin(i)),new(.15f,1.29f,.026f),FogMist,parent:curtain);
                strip.localEulerAngles=new(0,i%2==0?24:-24,0);
                strip.GetComponent<Renderer>().sharedMaterial=Load<Material>("Art/Materials/M_RyeFlax.mat");
            }
            curtain.gameObject.SetActive(false);
        }

        void RestoreNight()
        {
            SwingDoor(1);
            SetTable();
            mug.position=table.BlueStripeMug.position+new Vector3(.126f,0,-.035f)-mug.rotation*CupAxis;
            white.gameObject.SetActive(true);
            mug.gameObject.SetActive(true);
            dinnerware.gameObject.SetActive(false);
            dullKnife.gameObject.SetActive(false);
            sharpKnife.gameObject.SetActive(false);
            foreach(var puff in steam) puff.gameObject.SetActive(false);
            portrait.gameObject.SetActive(false);
            spoon.position=new(1.23f,.84f,.46f);
            spoon.localEulerAngles=new(90,27,0);
            weather.Stop();
            chair.position=new(.95f,0,1.31f);
            fisherman.SetPositionAndRotation(new(.95f,0,1.242f),Quaternion.identity);
            PoseFisherman(1,6,9);
            Place(new(-.48f,0,-.705f),3,3);
            SetWatch(Watch.Night);
            if(state.Solved(StoryFactIds.NightWindows)) Dawn();
        }

        bool OnPorch => Feet.z>2.91f && Feet.z<4.86f;

        void LateInput(Keyboard keys,bool next)
        {
            switch(watch)
            {
                case Watch.Dinner: case Watch.Questions: case Watch.Tea:
                    UpdateDinner(keys,next); break;
                case Watch.Night:
                    if(next && (OnPorch || Near(bed,1.94f) || Near(lamp.position,1.48f)))
                    {
                        byBed=Feet.z<0;
                        SetWatch(Watch.Windows);
                        if (byBed) { curtain.gameObject.SetActive(true); Cue(Sounds.fold); }
                    }
                    break;
                case Watch.Windows:
                    if(!next || Age<(lineNo==0 && byBed?2.45f:lineNo==5?1.86f:.25f)) break;
                    if(lineNo==4) answerAt=Time.time;
                    phaseStart=Time.time;
                    if(++lineNo==WindowLines.Length)
                    {
                        FinishWindows();
                    }
                    break;
                case Watch.Rest:
                    if(next && Near(new(2.31f,0,-.51f),1.96f))
                    {
                        SetWatch(Watch.Dream); Cue(Sounds.wood[1]);
                        dreamStart=Time.time;
                    }
                    break;
                case Watch.Dream:
                    if(next && dream && lineNo<5 && Age>.46f)
                    {
                        phaseStart=Time.time;
                        if(++lineNo==5) Cue(Sounds.click,1);
                    }
                    break;
                default: MorningInput(next); break;
            }
        }

        string LateView(float t)
        {
            if(watch<=Watch.Tea) return DinnerView(mealTime);
            float flick=Time.time-answerAt;
            bool seen=watch==Watch.Windows && lineNo<7 && (flick<2.1f?flick>.67f:Repeat(Time.time,4.1f)<1.86f);
            distant.gameObject.SetActive(seen);
            distant.position=Hill+new Vector3(.16f*Sin(Time.time*1.35f),0,-.137f);
            if(watch==Watch.Night)
            {
                if(Near(bed,1.94f)) return Word("bed");
                if(OnPorch || Near(lamp.position,1.48f)) return Word("porch");
                return "";
            }
            if(watch==Watch.Windows) return WindowView(t,flick);
            if(watch is Watch.Rest or Watch.Dream)
            {
                SitByFire(watch==Watch.Rest ? 0 : Time.time-dreamStart);
                if(watch==Watch.Rest) return Near(new(2.31f,0,-.51f),1.96f)?Word("chair"):"";
                return DreamView(t);
            }
            return MorningView(t);
        }

        string WindowView(float t,float flick)
        {
            bool talking=lineNo>=7;
            float open=lineNo==0?BeatAt(t,.42f,2.11f):1;
            Vector3 from=byBed?SeatedEye:OnPorch?Feet+Vector3.up*1.53f:new(1.71f,1.56f,2.29f);
            if(byBed)
            {
                curtain.localScale=new(1-.91f*open,1,1);
                fisherman.SetPositionAndRotation(new(.904f,0,2.09f),Quaternion.Euler(0,194,0));
                PoseFisherman(0,11,-14,new Vector3(1.362f+open*.984f,1.77f-.5f*BeatAt(open,.72f,1),2.64f),null);
            }
            if(talking) { SitByFire(0); from=SeatedEye; }
            var focus=talking?new Vector3(2.31f,1.11f,-.5f):Hill;
            Look(from,focus,byBed && !talking?36:55);
            if(!talking)
            {
                bool waving=lineNo==5 && flick<1.86f;
                sleeves.gameObject.SetActive(true);
                var view=eye.transform;
                fragment.SetPositionAndRotation(view.TransformPoint(-.167f,-.184f,.45f),view.rotation*Quaternion.Euler(36,-12,6));
                ryeLeft.Reach(from-view.right*.198f-Vector3.up*.21f,fragment.TransformPoint(-.077f,-.091f,.016f));
                ryeLeft.Turn(view.rotation*Quaternion.Euler(-18,10,37),.42f);
                float raise=waving?BeatAt(flick,0,.4f)-BeatAt(flick,1.29f,1.83f):0;
                ryeRight.Reach(from+view.right*.18f-Vector3.up*.19f,view.TransformPoint(.167f+.041f*Sin(flick*9)*raise,-.312f+.33f*raise,.405f));
                ryeRight.Turn(view.rotation*Quaternion.Euler(-68*raise,0,-22+21*Sin(flick*9)*raise),.48f-.43f*raise);
                Glance(WindowLines[lineNo],true);
            }
            else { sleeves.gameObject.SetActive(false); fragment.gameObject.SetActive(false); }
            return Word(WindowLines[lineNo])+(lineNo==4?"":NextLine());
        }

        void SitByFire(float elapsed)
        {
            if(!blanket)
            {
                Pad("Worn plaid",new(2.156f,.649f,-.51f),new(.779f,.296f,.751f),new(0,0,11),Load<Material>("Art/Materials/M_RyeWool.mat"),GroundMuted);
                blanket=transform.Find("Worn plaid");
                bandage=Child("Bandaged ankle",new(1.813f,.473f,-.348f)).transform;
                for(int j=0;j<6;j++) Shape("Wrap",new(j*.024f,0,0),new(.123f,.019f,.119f),j%2==0?HeroSecondary:FogMist,type:PrimitiveType.Cylinder,parent:bandage).localEulerAngles=new(0,7*j,87);
            }
            float push=BeatAt(elapsed,.15f,1.66f);
            chair.SetPositionAndRotation(Vector3.Lerp(new(1.086f,0,-1.354f),new(1.693f,0,-.398f),push),Quaternion.Euler(0,0,0));
            fisherman.SetPositionAndRotation(new(2.317f,0,-.517f),Quaternion.Euler(0,90,0));
            PoseFisherman(1,11+Sin(Time.time*1.65f),-16);
            bandage.position=new(1.815f,.225f+.369f*push,-.35f);
        }

        void FinishWindows()
        {
            Place(new(.041f,0,-1.176f),73,19);
            SetWatch(Watch.Rest);
        }
    }
}
