using MistAndEcho.Core;
using TMPro;
using UnityEngine;
using static MistAndEcho.Core.Palette;
using static UnityEngine.Mathf;

namespace MistAndEcho.Shore
{
    public sealed partial class CabinPreview
    {
        static readonly string[] Goodbye={"423","425","427","429","433","435","437","key","441","443","447","449","453"};
        static readonly Vector3 Nets=new(-3.71f,-.52f,10.06f);
        Transform bundle, keyring, slippers;
        TMP_Text title;
        bool dressing;
        Transform otherBoot;

        void Dawn()
        {
            glints.gameObject.SetActive(false);
            lamp.gameObject.SetActive(false);
            lanternLight.enabled=porchLight.enabled=false;
            supperCandle.enabled=false;
            candleFlame.gameObject.SetActive(false);
            if(curtain) curtain.gameObject.SetActive(false);
            if(bandage) bandage.gameObject.SetActive(false);
            if(blanket) blanket.gameObject.SetActive(false);
            Pad("Folded plaid",new(2.36f,.613f,-.54f),new(.441f,.135f,.625f),new(0,7,0),Load<Material>("Art/Materials/M_RyeWool.mat"),GroundMuted);
            chair.position=new(.95f,0,1.31f);
            white.SetPositionAndRotation(new(1.734f,1.223f,3.051f),Quaternion.identity);
            mug.SetPositionAndRotation(new(2.189f,1.223f,3.011f),Quaternion.Euler(0,180,0));
            // Move the existing button, including its holes, rather than leaving a second one in the saucer.
            var button=new Vector3(1.511f,.042f,2.23f);
            foreach(Transform part in transform)
                if ((part.name is "Button" or "Bakelite" or "Hole") && (part.position-button).sqrMagnitude<.01f)
                    part.position+=new Vector3(.395f,.011f,.274f)-button;
            bundle=Child("Bread for the train",new(.932f,.834f,.485f)).transform;
            var cloth=Shape("Linen",new(0,.068f,0),new(.414f,.154f,.276f),HeroSecondary,type:PrimitiveType.Sphere,parent:bundle);
            cloth.GetComponent<Renderer>().sharedMaterial=Load<Material>("Art/Materials/M_RyeFlax.mat");
            for(int i=-3;i<=3;i++)
            {
                float x=i*.046f;
                var weave=new Vector3[11];
                for(int j=0;j<=10;j++)
                {
                    float a=PI*j/10;
                    float extent=Sqrt(1-x*x/.043f);
                    weave[j]=new(x,.068f+.079f*Sin(a)*extent,.139f*Cos(a)*extent);
                }
                Tube(bundle,"Check",weave,.004f,Paint(OvercastSky));
            }
            for(int i=-2;i<=2;i++)
            {
                float z=i*.042f;
                var weave=new Vector3[15];
                for(int j=0;j<15;j++)
                {
                    float a=PI*j/14,extent=Sqrt(1-z*z/.019f);
                    weave[j]=new(.208f*Cos(a)*extent,.068f+.079f*Sin(a)*extent,z);
                }
                Tube(bundle,"Weft",weave,.004f,Paint(OvercastSky));
            }
            bundle.gameObject.SetActive(!state.Solved("shore.bread_taken"));
            slippers=Child("Rye’s slippers",new(0,0,-1.23f)).transform;
            var small=Child("Small slippers",new(.425f,0,-1.679f)).transform;
            small.localScale=Vector3.one*.63f;
            foreach(var pair in new[]{slippers,small})
            foreach(int side in new[]{-1,1})
            {
                var sole=new Vector3(.091f*side,.028f,0);
                Shape("Sole",sole,new(.143f,.053f,.31f),TimberDark,type:PrimitiveType.Sphere,parent:pair);
                Shape("Felt",sole+new Vector3(0,.032f,-.064f),new(.146f,.117f,.214f),pair==small?FoliageDry:GroundMuted,type:PrimitiveType.Sphere,parent:pair);
            }
            boot.gameObject.SetActive(true);
            boot.SetPositionAndRotation(new(-.134f,0,-.893f),Quaternion.Euler(0,-12,0));
            otherBoot=Instantiate(boot,transform);
            otherBoot.SetPositionAndRotation(new(.046f,0,-.897f),Quaternion.Euler(0,14,0));
            net.gameObject.SetActive(true);
            net.SetPositionAndRotation(Nets+new Vector3(-.089f,.938f,-.343f),Quaternion.identity);
            fisherman.SetPositionAndRotation(Nets,Quaternion.identity);
            // Bounce from the pale sky brings out the eyes and key under the cap.
            Lamp(Nets+new Vector3(.69f,1.72f,-.89f),HeroSecondary,2.4f).intensity=.91f;
            keyring=Prop("Prefabs/Props/PF_RustyKey.prefab",Nets,.063f,default);
            foreach(var part in keyring.GetComponentsInChildren<Renderer>()) part.sharedMaterial=Paint(Color.Lerp(Brass,AccentWarm,.54f));
            Tube(keyring,"Cord",new[]{new Vector3(0,.156f,.008f),new Vector3(-.026f,.133f,.012f)},.004f,Paint(TimberDark));
            Shape("Cork float",new(-.026f,.133f,.012f),new(.054f,.095f,.054f),Color.Lerp(new Color(.19f,.43f,.27f),AccentMemory,.35f),type:PrimitiveType.Sphere,parent:keyring);
            keyring.gameObject.SetActive(false);
            if(state.Solved(StoryFactIds.MorningKeyGiven)) BuildPath();
            if(state.Solved(StoryFactIds.MorningKeyGiven)) { SetWatch(Watch.Trail); Place(new(-1.95f,0,3.91f),-90); }
            else if(state.Solved("shore.boots")) { SetWatch(Watch.Dawn); Place(start,0); }
            else { SetWatch(Watch.Shoes); Place(start,0); }
        }

        void BuildPath()
        {
            foreach(Transform item in transform)
                if(item.position.x<0 && item.name is "Return rail" or "Return") item.gameObject.SetActive(false);
            Deck(new(-5.65f,0,3.864f),4.97f,1.49f,true);
            Deck(new(-7.396f,0,-.469f),1.48f,7.194f,false);
            for(int i=0;i<5;i++)
            {
                Vector3 p=new(-8.66f,0,2.6f-i*6);
                Prop("Prefabs/Props/PF_UtilityPole.prefab",p,1.63f,default);
                if(i==0) continue;
                var wire=new Vector3[21];
                for(int j=0;j<=20;j++)wire[j]=p+new Vector3(0,4.35f-.48f*Sin(PI*j/20),.3f*j);
                Tube(transform,"Line",wire,.018f,Paint(TimberDark));
            }
            var rise=Shape("Trail",new(-7.35f,.48f,-13.93f),new(4.5f,.571f,20.05f),GroundMuted,true);
            rise.localEulerAngles=new(4.32f,0,0);
            for(int i=0;i<37;i++)
                Prop("Prefabs/Props/PF_GrassTuft_A.prefab",new(-7.35f+(i%2==0?1:-1)*(.94f+.84f*Abs(Sin(i*1.38f))),.034f*i,-4.18f-.453f*i),.57f+.146f*Cos(i),new(0,17*i,0));
        }

        void MorningInput(bool next)
        {
            if(!next) return;
            if(watch==Watch.Shoes && !dressing)
            {
                dressing=true; phaseStart=Time.time; Cue(Sounds.fold); return;
            }
            if(watch==Watch.Dawn && bundle.gameObject.activeSelf && Near(bundle.position,1.54f))
            {
                bundle.gameObject.SetActive(false); state.Solve("shore.bread_taken"); Cue(Sounds.paper); Notice("button"); return;
            }
            if(watch==Watch.Dawn && Near(Nets,1.93f)) { SetWatch(Watch.Goodbye); return; }
            if(watch==Watch.Goodbye && Age>.26f)
            {
                phaseStart=Time.time;
                if(++lineNo==7) Cue(china);
                if(lineNo<Goodbye.Length) return;
                FinishGoodbye();
            }
        }

        string MorningView(float t)
        {
            Tension(.51f+.49f*Sin(Time.time*1.95f));
            thread.enabled=false;
            bool puttingOn=watch==Watch.Shoes;
            boot.gameObject.SetActive(puttingOn);
            otherBoot.gameObject.SetActive(puttingOn);
            bool talking=watch==Watch.Goodbye;
            bool handover=talking && lineNo is >=4 and <=7;
            bool bread=talking && lineNo<3 && !state.Solved("shore.bread_taken");
            if(bread) bundle.position=Nets+new Vector3(.039f,1.02f,-.469f);
            if(talking) bundle.gameObject.SetActive(bread);
            net.gameObject.SetActive(!handover && !bread);
            keyring.gameObject.SetActive(handover);
            keyring.SetPositionAndRotation(Nets+new Vector3(.069f,1.04f,-.507f),Quaternion.Euler(20,0,-36));
            Vector3 left=handover ? keyring.position+new Vector3(.011f,.015f,.046f) : net.position+new Vector3(.23f,.028f,.037f);
            PoseFisherman(1,talking?4:18,0,net.position+new Vector3(-.048f,.126f+.074f*Sin(Time.time*3),0),left);
            if(watch==Watch.Shoes)
            {
                if(!dressing)
                {
                    Look(SeatedEye,new(0,1.92f,2.78f));
                    sleeves.gameObject.SetActive(true);
                    ryeRight.Reach(SeatedEye+new Vector3(.172f,-.14f,-.08f),SeatedEye+new Vector3(.103f,.137f,.32f));
                    ryeRight.Turn(Quaternion.Euler(-53,-16,33),1);
                    ryeLeft.Reach(SeatedEye+new Vector3(-.22f,-.27f,-.087f),SeatedEye+new Vector3(-.35f,-.52f,.137f));
                    blink.color=Color.black*(1-BeatAt(t,0,.76f));
                    return Word("shoes");
                }
                float first=BeatAt(t,.04f,.78f),second=BeatAt(t,.7f,1.51f);
                boot.position=new(-.134f,.053f*Sin(PI*first),-.893f+.45f*first);
                otherBoot.position=new(.046f,.06f*Sin(PI*second),-.897f+.48f*second);
                sleeves.gameObject.SetActive(t<2.66f);
                slippers.position=Vector3.Lerp(new(0,0,-1.23f),new(.105f,0,-1.623f),BeatAt(t,1.2f,2.45f));
                var origin=Vector3.Lerp(new(.018f,.773f,-.279f),new(.224f,.519f,-.847f),second);
                Look(origin,Vector3.Lerp(new(0,.16f,-.952f),new(.228f,0,-1.525f),second));
                ryeRight.Reach(origin+new Vector3(-.19f,-.21f,.04f),boot.position+new Vector3(.046f,.232f,.046f));
                var push=BeatAt(t,1.18f,1.61f)-BeatAt(t,2.33f,2.64f);
                ryeLeft.Reach(origin+new Vector3(.19f,-.21f,.04f),Vector3.Lerp(otherBoot.position+new Vector3(.06f,.23f,.016f),slippers.position+new Vector3(.115f,.075f,.103f),push));
                if(t>3.18f) { state.Solve("shore.boots"); SetWatch(Watch.Dawn); }
                return Word("slippers");
            }
            slippers.position=new(.105f,0,-1.623f);
            if(talking)
            {
                Look(Nets+new Vector3(.026f,1.49f,-1.39f),handover?keyring.position:Nets+Vector3.up*1.206f,49);
                Glance(Goodbye[lineNo],true);
                return Word(Goodbye[lineNo])+NextLine();
            }
            if(watch==Watch.Dawn)
            {
                if(Near(Nets,1.93f)) return Word("nets");
                if(bundle.gameObject.activeSelf && Near(bundle.position,1.54f)) return Word("bread");
                return "";
            }
            if(watch==Watch.Trail)
            {
                if(Feet.x< -4.11f && Feet.z>2.91f && Feet.z<4.89f && state.Solve(StoryFactIds.TitleShown))
                {
                    SetWatch(Watch.Title);
                    title=Instantiate(subtitle,blink.transform.parent);
                    title.name="MIST & ECHO";
                    title.alpha=0;
                    title.rectTransform.anchorMin=new(.02f,.39f);
                    title.rectTransform.anchorMax=new(.98f,.7f);
                    title.rectTransform.sizeDelta=Vector2.zero;
                    title.fontSizeMax=52; title.characterSpacing=12;
                    title.text="MIST & ECHO";
                }
                else if (Near(Nets,1.72f)) return Word("again");
            }
            else if(watch==Watch.Title)
            {
                title.alpha=BeatAt(t,0,1.17f)-BeatAt(t,3.36f,4.92f);
                if(t>5 && !SceneLoader.IsLoading) SceneLoader.Request(SceneLoader.Shore,true);
            }
            return "";
        }

        void FinishGoodbye()
        {
            TakeEvidence(GameStateManager.ShoreKey);
            bundle.gameObject.SetActive(false);
            state.Solve("shore.bread_taken");
            state.Solve(StoryFactIds.MorningKeyGiven);
            BuildPath();
            SetWatch(Watch.Trail);
            Place(Nets+Vector3.back*1.13f,110);
        }
    }
}
