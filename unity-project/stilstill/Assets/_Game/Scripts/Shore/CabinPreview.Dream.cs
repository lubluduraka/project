using MistAndEcho.Core;
using UnityEngine;
using static MistAndEcho.Core.Palette;
using static UnityEngine.Mathf;

namespace MistAndEcho.Shore
{
    public sealed partial class CabinPreview
    {
        float dreamStart;
        Transform dream, finder, ans, sparks;
        AudioClip shards;
        bool broken;
        static readonly Vector3 Meadow=new(0,22,-9);

        void BuildDream()
        {
            dream=Child("Noon in the grass",Meadow).transform;
            var moss=Color.Lerp(FoliageDry,AccentWarm,.085f);
            var ground=Shape("Slope",new(0,-.256f,1.3f),new(22,.6f,19),moss,parent:dream);
            ground.localEulerAngles=new(0,0,-5);
            for(int i=0;i<230;i++)
            {
                float x=Sin(i*13.7f)*(i%4==0?1.26f:5), z=.49f+Repeat(.724f*i,6.8f);
                if(Abs(x)<.55f && z<2.8f) continue;
                var tuft=Prop("Prefabs/Props/PF_GrassTuft_A.prefab",Meadow+new Vector3(x,.027f-x*.087f,z),.38f+.25f*Cos(13*i),new(0,i*27,0));
                tuft.SetParent(dream,true);
            }
            for(int i=0;i<11;i++)
            {
                float x=5*Cos(i*37);
                Shape("Summer hill",new(x,-.25f,6+.28f*i),new(5.3f,1.28f+.47f*Sin(i),5.18f),moss,type:PrimitiveType.Sphere,parent:dream);
            }
            for(int i=0;i<56;i++)
            {
                float x=(i%2==0?1:-1)*(.57f+.74f*Abs(Sin(i*47)));
                Vector3 root=new(x,.024f-.087f*x,.61f+Repeat(.69f*i,1.54f));
                float h=.19f+.24f*Abs(Cos(147*i));
                Tube(dream,"Summer rye",new[]{root,root+new Vector3(.042f,h*.63f,0),root+new Vector3(.103f,h,0)},.004f,Paint(FoliageDry));
                Shape("Ear",root+new Vector3(.11f,h,0),new(.022f,.097f,.018f),Color.Lerp(AccentWarm,FoliageDry,.67f),type:PrimitiveType.Sphere,parent:dream).localEulerAngles=new(0,0,-20);
            }
            // Low horizon. The camera, shims and both bare feet share the same plane of focus.
            var oak=look.Wood(Color.Lerp(AccentWarm,TimberDark,.41f));
            var rig=Child("Three legs",Meadow+new Vector3(-.12f,0,2.1f)).transform;
            rig.SetParent(dream,true);
            for(int i=0;i<3;i++)
            {
                float a=i*PI*2/3-.54f;
                var foot=new Vector3(.412f*Sin(a),i==0?.152f:.046f,-.372f*Cos(a));
                Tube(rig,"Tripod",new[]{foot,new Vector3(.052f*Sin(a),1.035f,-.04f*Cos(a))},.019f,oak);
                if(i!=0) continue;
                for(int j=0;j<2;j++)
                {
                    var sandal=Shape("Sandal",foot+new Vector3(.014f*j,-.063f+.033f*j,0),new(.156f,.04f,.307f),TimberDark,type:PrimitiveType.Sphere,parent:rig);
                    sandal.localEulerAngles=new(0,44*j-10,0);
                    Tube(rig,"Strap",new[]{foot+new Vector3(-.062f,-.059f,.068f),foot+new Vector3(0,.01f,.137f),foot+new Vector3(.067f,-.06f,.085f)},.013f,Paint(Brass));
                }
            }
            finder=Child("Painted box",rig.position+Vector3.up*1.17f).transform;
            finder.SetParent(rig,true);
            var paint=Color.Lerp(AccentWarm,TimberDark,.28f);
            Shape("Camera",default,new(.364f,.287f,.236f),paint,parent:finder);
            for(int i=0;i<6;i++) Shape("Bellows",new(0,0,-.13f-.016f*i),new(.232f-.006f*i,.21f-.006f*i,.021f),i%2==0?HeroPrimary:TimberDark,parent:finder);
            for(int i=0;i<3;i++) Shape("Lens",new(0,0,-.23f-i*.018f),new(.144f-i*.023f,.011f,.144f-i*.023f),i==1?Brass:HeroPrimary,type:PrimitiveType.Cylinder,parent:finder).SetLocalPositionAndRotation(new(0,0,-.23f-i*.018f),Quaternion.Euler(90,0,0));
            for(int i=0;i<4;i++) Shape("Screw",new(i<2?-.15f:.15f,i%2==0?-.112f:.112f,-.123f),Vector3.one*.019f,Brass,type:PrimitiveType.Sphere,parent:finder);
            ans=Plane("Ansin",Meadow+new Vector3(.196f,1.397f,2.32f),new(.679f,.71f,1),default,PortraitGlass(true));
            ans.SetParent(dream,true);
            var shirt=Color.Lerp(FoliageDry,FogMist,.31f);
            Shape("Waistcoat",new(.174f,.921f,2.37f),new(.45f,.433f,.257f),shirt,type:PrimitiveType.Sphere,parent:dream);
            for(int side=-1;side<=1;side+=2)
            {
                var leg=Shape("Trousers",new(.174f+side*.122f,.51f,2.39f),new(.211f,.837f,.244f),HeroPrimary,type:PrimitiveType.Capsule,parent:dream);
                leg.localScale=new(.211f,.423f,.217f);
                leg.localEulerAngles=new(0,0,side*6);
                Shape("Foot",new(.174f+side*.164f,.088f,2.321f),new(.125f,.111f,.262f),Color.Lerp(AccentWarm,HeroSecondary,.45f),type:PrimitiveType.Sphere,parent:dream);
                Tube(dream,"Shirt sleeve",new Vector3[]{new(.175f+side*.212f,1.162f,2.395f),new(.138f+side*.238f,.937f,2.2f),new(-.095f+side*.168f,1.111f,2.114f)},.068f,Paint(shirt));
            }
            sparks=Child("Fire along the cloth",Meadow+new Vector3(0,.615f,.431f)).transform;
            sparks.SetParent(dream,true);
            Shape("Linen",new(0,-.007f,0),new(1.7f,.46f,1),ShadowCool,parent:sparks);
            for(int i=0;i<36;i++)
            {
                var ember=Shape("Thread",new(-.4f+i*.023f,.225f,.014f*Sin(i)),new(.037f,.024f+.027f*Sin(i*.42f),.036f),AccentWarm,type:PrimitiveType.Sphere,parent:sparks);
                ember.GetComponent<Renderer>().sharedMaterial=look.Lit(AccentWarm,7);
            }
            shards=Ring("Broken glass",2841,.58f);
            Cue(Sounds.grass[0]);
        }

        string DreamView(float t)
        {
            float elapsed=Time.time-dreamStart;
            if(elapsed<2.74f)
            {
                Look(new(.47f,1.17f,-1.057f),chair.position+Vector3.up*.62f);
                sleeves.gameObject.SetActive(true);
                ryeRight.Reach(eye.transform.position+Vector3.down*.24f,chair.TransformPoint(.01f,.99f,.21f));
                ryeLeft.Reach(eye.transform.position+new Vector3(-.18f,-.25f,0),chair.TransformPoint(-.184f,.81f,.19f));
                blink.color=Color.black*BeatAt(elapsed,1.45f,2.73f);
                return "";
            }
            if(!dream) { sleeves.gameObject.SetActive(false); BuildDream(); phaseStart=Time.time; t=0; }
            SkyAndFire(CabinPhase.Noon,t);
            RenderSettings.fogColor=Color.Lerp(HeroSecondary,AccentWarm,.18f);
            RenderSettings.fogDensity=.121f;
            sun.color=Color.Lerp(HeroSecondary,AccentWarm,.38f);
            sun.intensity=4.2f;
            horizon.SetColor("_Sky",Color.Lerp(FogMist,AccentMemory,.41f));
            horizon.SetColor("_Mist",Color.Lerp(HeroSecondary,AccentWarm,.24f));
            float laugh=lineNo<4?0:lineNo==4?BeatAt(t,.3f,1.05f):1;
            ans.localPosition=new(.19f+.08f*laugh,1.404f-.058f*laugh+.009f*Sin(Time.time*11)*laugh,2.32f);
            ans.localRotation=Quaternion.Euler(0,0,-7-9*laugh);
            finder.localRotation=Quaternion.Euler(0,-2,7*(1-BeatAt(elapsed,2.76f,5.6f)));
            float raise=BeatAt(elapsed,3.54f,5.65f);
            Look(Meadow+new Vector3(0,.451f,0),Meadow+new Vector3(0,.708f+.399f*raise,2.1f),60-14*raise);
            blink.color=Color.black*(1-BeatAt(elapsed,2.74f,3.65f));
            sparks.gameObject.SetActive(lineNo==5 && t>.15f);
            if(lineNo==5)
            {
                if(t>.15f)
                {
                    if(!broken) { broken=true; Cue(shards,.85f); Cue(Sounds.fold); }
                    Look(Meadow+new Vector3(0,1.038f,.04f),sparks.position+Vector3.up*.22f);
                    for(int i=1;i<sparks.childCount;i++) sparks.GetChild(i).gameObject.SetActive(i<(t-.14f)*51);
                    blink.color=Color.black*BeatAt(t,.83f,1.4f);
                }
                if(t>1.82f)
                {
                    FinishDream();
                    return "";
                }
            }
            return Word(SunLines[lineNo])+(lineNo==5?"":NextLine());
        }

        void FinishDream()
        {
            horizon.SetColor("_Sky",OvercastSky);
            horizon.SetColor("_Mist",FogMist);
            if (dream) dream.gameObject.SetActive(false);
            state.Solve(StoryFactIds.NightWindows);
            Dawn();
        }
    }
}
