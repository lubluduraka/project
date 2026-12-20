using MistAndEcho.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using static MistAndEcho.Core.Palette;
using static UnityEngine.Mathf;

namespace MistAndEcho.Shore
{
    public sealed partial class CabinPreview
    {
        static readonly string[] SupperStory={"281","283","285","catch","289","293","295","297","299","303","305","307","309","311","315"};
        static readonly string[][] Questions={new[]{"321","322"},new[]{"324","325"},new[]{"327","328","330","332"},new[]{"334","335","337","339"}};
        static readonly string[] TeaStory={"sugar","343","347","351","355","357","quiet"};
        float mealTime, focusTime;
        const float FocusDelay = .35f, SlideEnd = 1.77f;
        Transform teaSurface;
        bool slideSoundPlayed;
        SupperTableLayout table;
        Transform white, dinnerware, sugarCone;
        int asked, question=-1, clinks;
        AudioClip china;
        Transform[] steam;
        readonly Vector3 seatEyes = new(.95f,1.259f,-.076f);
        string MealLine => watch switch
        {
            Watch.Tea => TeaStory[lineNo],
            Watch.Questions => question<0 ? null : Questions[question][lineNo],
            _ => SupperStory[lineNo]
        };

        void Look(Vector3 origin,Vector3 target,float lens=54)
        {
            eye.transform.SetPositionAndRotation(origin,Quaternion.LookRotation(target-origin));
            eye.fieldOfView=lens;
        }

        AudioClip Ring(string label,float frequency,float length)
        {
            int n=(int)(22050*length);
            var samples=new float[n];
            for(int i=0;i<n;i++)
            {
                float t=i/22050f, a=2*PI*frequency*t;
                samples[i]=.34f*Exp(-7*i/(float)n)*(Sin(a)+.54f*Sin(a*1.748f)+.23f*Sin(a*2.39f));
            }
            var clip=AudioClip.Create(label,n,1,22050,false);
            clip.SetData(samples,0);
            owned.Add(clip);
            return clip;
        }

        void SetTable()
        {
            if(table) return;
            table=Instantiate(Load<GameObject>("Prefabs/Props/PF_SupperTableLayout.prefab"),transform).GetComponent<SupperTableLayout>();
            table.transform.position=new(.95f,.822f,.55f);
            teaSurface.localRotation=Quaternion.identity;
            teaSurface.localPosition=Vector3.up*.145f;
            white=Instantiate(mug,transform);
            white.name="White cup";
            white.Find("Enamel stripe").gameObject.SetActive(false);
            white.SetPositionAndRotation(table.WhiteMug.position,Quaternion.identity);
            // The handle lies on local -X. Turn it towards Rye's right hand.
            mug.rotation=Quaternion.Euler(0,151,0);
            mug.position=table.BlueStripeMug.position-mug.rotation*CupAxis;
            white.gameObject.SetActive(false);
            mug.gameObject.SetActive(false);
            dullKnife.gameObject.SetActive(true);
            sharpKnife.gameObject.SetActive(true);
            dullKnife.SetPositionAndRotation(table.SmallKnife.position,table.SmallKnife.rotation);
            sharpKnife.SetPositionAndRotation(table.GoodKnife.position,table.GoodKnife.rotation);
            spoon.localScale=Vector3.one*.64f;
            sugarCone=Shape("Sugar",new(0,.15f,-.018f),new(.058f,.077f,.033f),HeroSecondary,type:PrimitiveType.Sphere,parent:spoon);
            sugarCone.gameObject.SetActive(false);
            dinnerware=Child("Supper",table.transform.position).transform;
            for(int side=-1;side<=1;side+=2)
            {
                Vector3 p=new(0,0,side*.198f);
                Shape("Rim",p+Vector3.up*.034f,new(.318f,.014f,.318f),OvercastSky,type:PrimitiveType.Cylinder,parent:dinnerware);
                Shape("Plate",p+Vector3.up*.041f,new(.301f,.009f,.301f),HeroSecondary,type:PrimitiveType.Cylinder,parent:dinnerware);
                Plane("Contact",table.transform.position+p+Vector3.up*.003f,new(.49f,.455f,1),new(90,0,0),look.SoftLight(Color.white,.76f,3)).SetParent(dinnerware,true);
                for(int i=0;i<(side<0 ? 13 : 5);i++)
                {
                    float a=2.4f*i;
                    float radius=side<0 ? (i>=9?.042f:.102f) : (i==4?0:.084f);
                    var at=p+new Vector3(radius*Sin(a),side<0 ? .071f+(i>=9?.029f:0) : .084f,radius*Cos(a));
                    var tuber=Shape("Potato",at,new(.086f,.061f,.099f),Color.Lerp(HeroSecondary,AccentWarm,.35f+.16f*Sin(i)),type:PrimitiveType.Sphere,parent:dinnerware);
                    tuber.localRotation=Quaternion.Euler(13*i,78*i,23*i);
                    tuber.localScale*=side<0?.63f:1.04f;
                }
            }
            steam=new Transform[9];
            for(int i=0;i<steam.Length;i++) steam[i]=look.Halo(transform,default,.138f,HeroSecondary,.071f);
            china=Ring("Enamel and silver",1642,.36f);
        }

        void StartDinner()
        {
            SetTable();
            SetWatch(Watch.Dinner);
            Place(new(-.31f,0,-.7f),0);
            SwingDoor(0);
            foreach(var prop in new[]{peels,potato,dullContact,sharpContact,wetCase,grip,paperShadow,glints})
                prop.gameObject.SetActive(false);
            chair.position=new(.95f,0,1.35f);
            fisherman.SetPositionAndRotation(new(.95f,0,1.217f),Quaternion.identity);
            radio.PlayOneShot(Load<AudioClip>("Art/Audio/SFX/Wood0.ogg"),.14f);
        }

        // Read look and action in the same frame so turning away cancels even a simultaneous E.
        void UpdateDinner(Keyboard keys, bool next)
        {
            mealTime+=Time.deltaTime;
            string line=MealLine;
            if(line is "351" or "355" or "357" or "quiet")
            {
                CursorMode(true);
                Vector2 delta=Mouse.current!=null ? Mouse.current.delta.ReadValue()*.098f : Vector2.zero;
                float Axis(Key plus,Key minus) => (keys[plus].isPressed?1:0)-(keys[minus].isPressed?1:0);
                delta+=new Vector2(Axis(Key.RightArrow,Key.LeftArrow),Axis(Key.UpArrow,Key.DownArrow))*85*Time.deltaTime;
                glance.x=Clamp(glance.x+delta.x,-125,125);
                glance.y=Clamp(glance.y-delta.y,-42,78);
                eye.transform.rotation=Quaternion.Euler(glance.y,glance.x,0);
                if(line=="351")
                {
                    var toCup=CupBase+Vector3.up*.08f-seatEyes;
                    bool focused=Vector3.Angle(eye.transform.forward,toCup)<11;
                    bool ready=focusTime>=FocusDelay;
                    focusTime=focused ? focusTime+Time.deltaTime : 0;
                    if(!focused || !ready) return;
                }
            }
            NextLineAtTable(keys,next);
        }

        void NextLineAtTable(Keyboard keys,bool next)
        {
            string line=MealLine;
            if(line==null)
            {
                for(int i=0;i<4;i++)
                {
                    if((asked&(1<<i))!=0 || !keys[(Key)((int)Key.Digit1+i)].wasPressedThisFrame) continue;
                    asked|=1<<i;
                    question=i;
                    lineNo=0;
                    mealTime=0;
                    return;
                }
                if(next)
                {
                    dinnerware.gameObject.SetActive(false);
                    dullKnife.gameObject.SetActive(false);
                    sharpKnife.gameObject.SetActive(false);
                    SetWatch(Watch.Tea);
                    lineNo=0;
                    mealTime=0;
                    white.gameObject.SetActive(true);
                    mug.gameObject.SetActive(true);
                    foreach(var part in spoon.GetComponentsInChildren<Renderer>())
                        part.sharedMaterial=Load<Material>("Art/Materials/M_RyeSilver.mat");
                }
                return;
            }
            float wait=line switch { "sugar"=>2.14f, "catch" or "quiet"=>1.5f, "355"=>SlideEnd+.22f, _=>.22f };
            if(!next || mealTime<wait) return;
            if(watch==Watch.Tea && lineNo==TeaStory.Length-1)
            {
                FinishDinner();
                return;
            }
            mealTime=0;
            lineNo++;
            if(watch==Watch.Dinner && lineNo==SupperStory.Length)
            {
                SetWatch(Watch.Questions);
                lineNo=0;
            }
            else if(watch==Watch.Questions && lineNo==Questions[question].Length) question=-1;
            else if(line=="347")
            {
                // Continue from the actual view instead of snapping to the mug.
                var angles=eye.transform.eulerAngles;
                glance=new Vector2(DeltaAngle(0,angles.y),DeltaAngle(0,angles.x));
            }
        }

        string DinnerView(float t)
        {
            string line=MealLine;
            bool tea=watch==Watch.Tea;
            bool sugar=line=="sugar";
            bool catchIt=line=="catch";
            bool picture=watch!=Watch.Dinner || lineNo>=5;
            bool offer=tea && lineNo>=4;
            bool hold=catchIt || offer;
            float reach=catchIt || line=="355" ? BeatAt(t,.08f,.52f) : 1;
            float pass=offer ? line=="355"?BeatAt(t,.6f,SlideEnd):1 : 0;
            var cupPos=table.BlueStripeMug.position+new Vector3(.126f,0,-.035f)*pass;
            mug.position=cupPos-mug.rotation*CupAxis;
            if(line=="355" && t>=.6f && !slideSoundPlayed)
            {
                radio.PlayOneShot(Load<AudioClip>("Art/Audio/SFX/Wood1.ogg"),.12f);
                slideSoundPlayed=true;
            }
            float wave=line=="355" ? Max(0,t-.6f) : 0;
            teaSurface.localRotation=Quaternion.Euler(0,0,3*Sin(13*wave)*Exp(-2.2f*wave));
            float dip=sugar ? Clamp(t-.22f,0,1.76f)/.88f : 0;
            float lift=Abs(Cos(PI*dip));
            sugarCone.gameObject.SetActive(sugar && dip<1.53f && Repeat(dip,1)<.53f);
            if(sugar && clinks<2 && dip>clinks+.53f) { clinks++; radio.PlayOneShot(china,.51f); }
            Vector3 spoonAt=sugar? cupPos+new Vector3(.027f,.128f+.108f*lift,.025f+.103f*lift) :
                catchIt ? Vector3.Lerp(new(1.235f,.865f,.572f),new(1.21f,.814f,.098f),reach)+Vector3.up*.057f*Sin(reach*PI) : new(1.209f,.841f,.357f);
            spoon.SetPositionAndRotation(spoonAt,Quaternion.Euler(sugar?155:90,sugar?4:21,catchIt?22*reach:0));
            var serve=sugar ? spoonAt+new Vector3(-.045f,.084f,.032f):new Vector3(.691f,.874f,.773f);
            PoseFisherman(1,sugar?19:7+3*Sin(Time.time*1.9f),line is "347" or "351"?23:0,serve,new(1.222f,.88f,.822f));
            fishermanPose.Right.Turn(Quaternion.Euler(0,177,6),sugar?.69f:.22f);
            portrait.gameObject.SetActive(picture);
            if(picture)
            {
                float put=line=="293" ? BeatAt(t,0,.94f) : 1;
                portrait.SetPositionAndRotation(new(.674f,.824f+.16f*(1-put),.535f-.18f*(1-put)),Quaternion.Euler(90*put,-9,0));
            }
            sleeves.gameObject.SetActive(hold);
            if(hold)
            {
                // Align the palm's grip axis with the vertical outer section of the handle.
                var turn=catchIt ? Quaternion.Euler(7,-22,47) : mug.rotation*Quaternion.Euler(0,180,-90);
                var palm=catchIt ? spoonAt+new Vector3(.017f,.036f,-.08f) :
                    mug.TransformPoint(-.0965f,.086f,0)-turn*new Vector3(0,-.030f,.028f);
                ryeRight.Reach(seatEyes+new Vector3(.197f,-.162f,-.144f),Vector3.Lerp(seatEyes+new Vector3(.23f,-.59f,0),palm,reach));
                ryeRight.Turn(turn,reach*.64f);
                if(offer) ryeRight.WrapBail(.012f,reach);
                // Rest the unused sleeve below the seat rather than across the foreground.
                ryeLeft.Reach(seatEyes+new Vector3(-.19f,-.42f,-.34f),new(.62f,.43f,-.44f));
            }
            for(int i=0;i<steam.Length;i++)
            {
                float f=Repeat(Time.time*.49f+i*.376f,1);
                steam[i].gameObject.SetActive(tea);
                steam[i].position=cupPos+new Vector3(.032f*Sin(i+f*6),.17f+.218f*f,.034f*Cos(i));
                steam[i].localScale=Vector3.one*.176f*Sin(f*PI)*(line=="quiet"?1-BeatAt(t,0,3):1);
            }
            if(line=="351")
                return Word(line)+(focusTime>=FocusDelay ? "\n"+ActionText(Word("pullMug")) : "");
            if(offer) return line=="355" && t<SlideEnd ? "" : Word(line)+NextLine();
            bool cup=tea && lineNo is 0 or 1;
            Vector3 target=catchIt ? new(1.139f,.886f,.308f) : cup ? cupPos+new Vector3(.04f,.168f,.065f) :
                line=="293"?portrait.position:line=="347"?new(.77f,.975f,.68f):line=="281"?new(.95f,1.058f,.68f):new(.95f,1.26f,1.211f);
            Look(seatEyes,target,cup?52:line=="347"?69:line=="281"?62:49);
            Glance(line,!hold && !sugar);
            if(line!=null) return Word(line)+NextLine();
            string choices="";
            for(int i=0;i<4;i++)
                if((asked&(1<<i))==0) choices+="["+(i+1)+"] "+Word(Questions[i][0])+"\n";
            return choices+ActionText(Word("clear"));
        }

        void FinishDinner()
        {
            state.Solve(StoryFactIds.SupperDone);
            RestoreNight();
        }
    }
}
