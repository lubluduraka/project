using UnityEngine;
using static MistAndEcho.Core.Palette;

namespace MistAndEcho.Shore
{
    public sealed partial class CabinPreview
    {
        Transform needle, cupArms;
        FishermanPose.Arm cupLeft, cupRight;
        Transform cupShadow;
        static readonly Color Brass = Color.Lerp(AccentWarm, TimberDark, .59f);

        Transform ripple;

        void DryingLine()
        {
            var line = clothes.transform;
            Board("Drying rack",new(1.98f,2.83f,2.27f),new(1.94f,.275f,.103f),TimberDark);
            foreach (float x in new[]{1.04f,2.916f})
            {
                Shape("Hanger",new(x,2.52f,2.27f),new(.026f,.206f,.026f),HeroPrimary,type:PrimitiveType.Cylinder);
                Shape("Eyelet",new(x,2.32f,2.27f),new(.048f,.042f,.048f),Brass,type:PrimitiveType.Sphere);
            }
            HangLaundry(line);
            ripple = Child("Ripple",new(1.47f,.069f,2.27f)).transform;
            var circle = ripple.gameObject.AddComponent<LineRenderer>();
            circle.useWorldSpace=false;
            circle.sharedMaterial=look.SoftLight(AccentMemory,.49f,6);
            circle.generateLightingData=true;
            circle.positionCount=36;
            circle.loop=true;
            circle.widthMultiplier=.003f;
            for (int i=0;i<36;i++) circle.SetPosition(i,new(Mathf.Cos(i*Mathf.PI/18),0,Mathf.Sin(i*Mathf.PI/18)));
        }

        void RadioPanel()
        {
            var trim=look.Finish(Color.Lerp(Brass,AccentWarm,.32f),.42f,.41f);
            Shape("Bakelite",new(-2.401f,1,-.217f),new(.023f,.254f,.196f),HeroPrimary);
            Shape("Speaker cloth",new(-2.397f,1,-.48f),new(.009f,.212f,.283f),ShadowCool)
                .GetComponent<Renderer>().sharedMaterial=look.Surface("Twill",new Color(.49f,.335f,.215f),1.25f,1.3f);
            foreach(int s in new[]{-1,1})
            {
                Shape("Dial surround",new(-2.383f,1.067f+.042f*s,-.218f),new(.009f,.006f,.181f),Brass)
                    .GetComponent<Renderer>().sharedMaterial=trim;
            }
            Lamp(new(-2.292f,1.062f,-.22f),AccentWarm,.46f).intensity=.044f;
            var dial=Engraving("Dial");
            dial.SetColor("_EmissionColor",new Color(1.32f,.92f,.51f));
            Plane("Tuning scale",new(-2.381f,1.067f,-.218f),new(.174f,.077f,1),new(0,-90,0),dial);
            needle = Shape("Needle",new(-2.374f,1.067f,-.188f),new(.003f,.065f,.002f),new Color(.72f,.12f,.045f));
            Craft(transform,"DialTrim",trim);
            Craft(transform,"DialKnobs",look.Finish(new Color(.145f,.10f,.087f),.38f));
            Craft(transform,"Ivory",look.Lit(HeroSecondary));
            Craft(transform,"Grille",look.Wood(new Color(.68f,.362f,.21f)),"Radio grille");
            for(int i=0;i<2;i++)
                Shape("Aerial",new(-2.67f,1.27f,-.19f-i*.26f),new(.008f,.273f,.008f),OvercastSky)
                    .localEulerAngles=new(26-i*52,0,0);
            look.Halo(transform,new(-2.345f,1.067f,-.218f),.42f,AccentWarm,.31f);
        }

        void BuildStove()
        {
            var soot = Color.Lerp(FogMist,HeroPrimary,.74f);
            Shape("Stove",new(2.57f,.44f,1.36f),new(.71f,.88f,.76f),soot,true);
            Shape("Firestop",new(2.59f,2.936f,1.5f),new(.36f,.019f,.36f),soot,type:PrimitiveType.Cylinder);
            Shape("Pipe",new(2.59f,1.9f,1.5f),new(.19f,1.08f,.19f),ShadowCool,type:PrimitiveType.Cylinder);
            foreach(float y in new[]{.95f,1.13f,2.1f,2.85f})
                Shape("Flue collar",new(2.59f,y,1.5f),new(.23f,.025f,.23f),soot,type:PrimitiveType.Cylinder);
            glowCore = look.Halo(transform,new(2.57f,.45f,.86f),1.2f,AccentWarm,.79f);
            var fittings=Load<GameObject>("Art/Prologue/Props/SM_CabinJoinery.obj");
            var hardware=look.Finish(new Color(.83f,.51f,.245f),.4f,.42f);
            var iron=look.Finish(new Color(.16f,.19f,.225f),.3f,.32f);
            foreach(var part in fittings.GetComponentsInChildren<MeshFilter>())
            {
                var item=Child(part.name,Vector3.zero);
                item.AddComponent<MeshFilter>().sharedMesh=part.sharedMesh;
                item.AddComponent<MeshRenderer>().sharedMaterial=part.name switch
                {
                    "Teak" => look.Wood(new Color(.69f,.425f,.265f)),
                    "Bark" => look.Lit(new Color(.25f,.144f,.082f)),
                    "CutEnd" => look.Lit(new Color(.73f,.48f,.265f)),
                    "Growth" => look.Lit(new Color(.53f,.335f,.168f)),
                    "Edge" => look.Lit(new Color(.63f,.38f,.205f)),
                    "Hardware" => hardware,
                    "ClockFace" => look.Lit(new Color(.69f,.605f,.46f),.07f),
                    "Tackle" => look.Lit(new Color(.72f,.55f,.34f)),
                    "Lashing" => look.Lit(TimberDark),
                    "Paint" => look.Lit(new Color(.59f,.202f,.115f)),
                    "Drape" => look.Surface("Twill",new Color(.68f,.247f,.13f),1.5f,1.5f),
                    "Hem" or "Cork" => look.Lit(new Color(.925f,.736f,.462f)),
                    "Glass" => look.Lit(new Color(.085f,.039f,.028f)),
                    "Embers" => look.Lit(new Color(1,.33f,.068f),4.6f),
                    "StoveDoor" => look.Finish(soot,.27f,.24f),
                    _ => iron
                };
                if(part.name=="Embers") coals=item;
            }
            lamp=Child("Storm lantern",new(.81f,1.18f,2.57f)).transform;
            var brass=look.Finish(new Color(.88f,.51f,.21f),.41f,.34f);
            var blue=look.Finish(new Color(.11f,.285f,.315f),.42f,.24f);
            Craft(lamp,"Reservoir",blue);
            Craft(lamp,"Hood",blue);
            Craft(lamp,"Burner",brass);
            Craft(lamp,"Gilt",brass);
            Craft(lamp,"LampCage",look.Finish(new Color(.41f,.254f,.123f),.38f,.46f));
            Craft(lamp,"Vent",iron);
            var chimney=Craft(lamp,"Chimney",look.SoftLight(AccentWarm,1,11));
            chimney.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            lanternLight=Lamp(lamp.position+Vector3.up*.21f,AccentWarm,2.6f);
            lanternLight.transform.SetParent(lamp,true);
            lanternLight.transform.localPosition = new(0,.198f,-.098f);
            lanternLight.range = 2.45f;
            lanternLight.color = AccentWarm;
            wickGlow = look.Halo(lamp,new(0,.182f,-.092f),.74f,AccentWarm,.82f);
            // Spare line, floats and the line of pegs break the silhouette above the shelf.
            Board("Peg rail",new(-.13f,1.99f,2.87f),new(1.86f,.102f,.1f),FogMist);
            for (int i=0;i<5;i++)
                Shape("Peg",new(-.91f+i*.38f,1.99f,2.79f),new(.042f,.08f,.042f),Brass,type:PrimitiveType.Cylinder)
                    .localEulerAngles = new(-68,0,0);
        }

        GameObject coals;
        LineRenderer thread;
        readonly LineRenderer[] strands = new LineRenderer[30];
        void Tension(float pull)
        {
            for (int i=0;i<strands.Length;i++)
            for (int k=0;k<9;k++)
            {
                float x = Mathf.Clamp((i/2-7)*.095f+(i%2*2-1)*(k-4)*.044f,-.54f,.54f);
                float draw = Mathf.Exp(-21*(x-.083f)*(x-.083f)-.36f*k)*pull;
                float bow = Mathf.Cos(x*2.7f);
                strands[i].SetPosition(k,new(x+.081f*draw,-k*.075f+.22f*x*x-.064f*bow+.089f*draw,
                    -.12f*Mathf.Sin(k*.49f)-.058f*draw+.013f*Mathf.Sin(21*x+k*.7f)));
            }
        }
        Transform BuildNet()
        {
            var web = Child("Herring net",Vector3.zero).transform;
            thread = Child("Mending twine",Vector3.zero).AddComponent<LineRenderer>();
            thread.transform.SetParent(web,false);
            thread.useWorldSpace=false;
            thread.positionCount=4;
            thread.generateLightingData=true;
            thread.sharedMaterial=Paint(HeroSecondary);
            thread.widthMultiplier=.003f;
            for(int i=-7;i<=7;i++)
            foreach(int side in new[]{-1,1})
            {
                var cord = Child("Hemp",Vector3.zero).AddComponent<LineRenderer>();
                cord.transform.SetParent(web,false);
                cord.useWorldSpace=false;
                cord.generateLightingData=true;
                cord.sharedMaterial=look.Lit(Color.Lerp(FoliageDry,HeroSecondary,.31f),.12f);
                cord.widthMultiplier=.006f;
                cord.positionCount=9;
                strands[(i+7)*2+(side+1)/2] = cord;
            }
            Tension(0);
            for(int i=-3;i<=3;i++)
                Shape("Cork",new(.177f*i,.007f*i*i-.064f*Mathf.Cos(i*.478f),0),new(.067f,.044f,.044f),i==0 ? AccentWarm : Brass,
                    type:PrimitiveType.Sphere,parent:web);
            return web;
        }

        void PoseAtBed(CabinPhase phase, float t)
        {
            bool morning = phase == CabinPhase.Morning, noon = phase == CabinPhase.Noon;
            bool talking = phase is CabinPhase.Conversation or CabinPhase.Choice;
            bool mending = phase == CabinPhase.Rain || sequence.Line is "warn" or "water" or "where" or "bed";
            bool visit = talking && !mending;
            float time = Time.time;
            coals.SetActive(!morning && !noon);
            boot.gameObject.SetActive(morning || noon);
            lamp.gameObject.SetActive(!morning && !noon);
            lanternLight.intensity = .96f+.051f*Mathf.Sin(11*time);
            needle.position = new(-2.374f,1.067f,sequence.Line=="dial" ? -.27f+.11f*Mathf.SmoothStep(0,1,t) : -.16f);
            float motion = .027f*Mathf.Sin(time*4.25f);
            spoon.SetPositionAndRotation(morning ? new(-2.21f,.918f+motion,2.11f) : new(-2.011f,.859f,.14f),
                Quaternion.Euler(morning ? 12 : 90,0,19));
            net.gameObject.SetActive(mending);
            net.SetPositionAndRotation(new(-.59f,.913f,1.224f),Quaternion.Euler(0,-29,0));
            fisherman.gameObject.SetActive(!noon);
            chair.gameObject.SetActive(!noon);
            cupArms.gameObject.SetActive(false);
            cupShadow.gameObject.SetActive(false);
            if (visit) ServeTea(t);
            else
            {
                var seat = new Vector3(-.84f,0,.79f);
                var feet = morning ? new(-1.95f,0,2.45f) : mending ? seat : new(1.88f,0,2.025f);
                float angle = morning ? 0 : mending ? 210 : 49;
                var seatOffset=Quaternion.Euler(0,angle,0)*Vector3.forward*.116f;
                chair.position = morning || mending ? feet+seatOffset : new(-1.43f,0,-.31f);
                chair.localEulerAngles = new(0,angle,0);
                mug.SetPositionAndRotation(new(-2.29f,.85f,-.79f),Quaternion.identity);
                fisherman.SetPositionAndRotation(feet,Quaternion.Euler(0,angle,0));
                if (morning)
                {
                    var grasp=spoon.TransformPoint(0,-.031f,0);
                    var hand=grasp+new Vector3(-.022f,0,.026f);
                    PoseFisherman(1,Mathf.Lerp(18,2,BeatAt(t,.3f,3)), -12,hand,new(-1.79f,.63f,2.08f));
                    fishermanPose.Right.Turn(Quaternion.LookRotation(Vector3.back,Vector3.left),1);
                }
                else if (mending)
                {
                    float pass = Mathf.Repeat(time,4.6f);
                    float pull = BeatAt(pass,.82f,1.77f)-BeatAt(pass,2.83f,3.98f);
                    Tension(pull);
                    Vector3 knot = strands[19].GetPosition(0);
                    Vector3 draw = new(.117f+.115f*pull,.025f+.087f*pull,-.048f-.091f*pull);
                    PoseFisherman(1,14-pull*6,-4,net.TransformPoint(draw),net.TransformPoint(-.131f,.045f,-.038f));
                    fishermanPose.Right.Turn(Quaternion.LookRotation(net.forward,Vector3.down),.79f);
                    fishermanPose.Left.Turn(Quaternion.LookRotation(net.forward,Vector3.down),.66f);
                    thread.SetPosition(0,knot);
                    thread.SetPosition(1,Vector3.Lerp(knot,draw,.4f)-Vector3.up*(.052f*(1-pull)));
                    thread.SetPosition(2,Vector3.Lerp(knot,draw,.77f)-Vector3.up*(.024f*(1-pull)));
                    thread.SetPosition(3,draw);
                }
                else PoseFisherman(0,8,2);
            }
            fishermanPose.RemoveBoot(morning);
        }

        // The chair faces sideways. Its back stays left of the serving path and both of Rye's hands.
        static readonly Vector3 CupAxis = new(.03696f,0,0);
        static readonly Quaternion HandleAway = Quaternion.Euler(0,90,0);
        Vector3 CupBase => mug.TransformPoint(CupAxis);

        void ServeTea(float t)
        {
            bool push = sequence.Line=="ship";
            bool place = sequence.Line=="bow";
            float step = push ? BeatAt(t,.34f,1.92f) : 1;
            float lower = push ? 0 : place ? BeatAt(t,.16f,1.52f) : 1;
            float open = push ? 0 : place ? BeatAt(t,1.56f,1.87f) : 1;
            float retreat = push ? 0 : place ? BeatAt(t,1.85f,2.96f) : 1;
            float unclasp = push ? 0 : place ? BeatAt(t,1.96f,2.195f) : 1;
            float raiseHand = push ? 0 : place ? BeatAt(t,2.17f,2.43f) : 1;
            float leaveRail = push ? 0 : place ? BeatAt(t,2.43f,2.99f) : 1;
            float rock = Mathf.Sin(step*Mathf.PI*2);
            var basePoint = new Vector3(-.467f+.33f*step,0,-1.289f);
            chair.SetPositionAndRotation(basePoint,Quaternion.Euler(0,-90,0));
            Vector3 feet = new(basePoint.x-.17f,0,-.548f);
            fisherman.SetPositionAndRotation(feet,Quaternion.identity);
            Vector3 onSeat = basePoint + new Vector3(.041f,.535f,-.098f);
            Vector3 carry = basePoint + new Vector3(.076f,.956f+.009f*rock,.102f);
            Vector3 floor = Vector3.Lerp(carry,onSeat,lower);
            // Present the handle in profile during the carry. Turn it clear of both palms before set-down.
            var wristTurn = Quaternion.Euler(0,59*(1-lower),0);
            var carried = wristTurn*HandleAway;
            mug.SetPositionAndRotation(floor-carried*CupAxis,carried);
            float contact = BeatAt(lower,.78f,1);
            cupShadow.position = onSeat+Vector3.up*.00075f;
            cupShadow.localScale = new(.21f*contact,.21f*contact,1);
            cupShadow.gameObject.SetActive(contact>0);

            // Right fingers hook over the rail from above. Lift clear before drawing the elbow back.
            var rail = chair.TransformPoint(new Vector3(.054f,1.0145f,.22f));
            var right = Vector3.Lerp(rail+new Vector3(-.031f,.008f,0)*unclasp,feet+new Vector3(-.304f,.843f,-.137f),leaveRail)
                + Vector3.up*(.119f*raiseHand*(1-leaveRail)+.081f*Mathf.Sin(leaveRail*Mathf.PI));
            // The enamel handle, not the cup axis, drives the serving wrist.
            var handle = mug.TransformPoint(new Vector3(-.09652f,.09124f,0));
            var left = Vector3.Lerp(handle+wristTurn*new Vector3(.022f,0,.024f),
                feet+new Vector3(.302f,.837f,-.105f),retreat)
                + new Vector3(.03f*open*(1-retreat),.029f*open*(1-retreat)+.102f*Mathf.Sin(retreat*Mathf.PI),.029f*open*(1-retreat));
            float lean = (16+31*lower)*(1-retreat)+5;
            if (sequence.Line is "shelf" or "leg")
            {
                // Step around the chair before the cut and turn the whole torso to the shelf.
                float turn = sequence.Line=="leg" ? 1 : BeatAt(t,0,.9f);
                float show = sequence.Line=="leg" ? 1-BeatAt(t,.08f,.84f) : BeatAt(t,.55f,1.31f);
                var stance=new Vector3(-.939f,0,-.275f);
                fisherman.SetPositionAndRotation(stance,Quaternion.Euler(0,Mathf.Lerp(-35,-154,turn),0));
                var letter=new Vector3(-.18f,1.213f,2.58f);
                var shoulder=fisherman.TransformPoint(-.205f,1.324f,-.03f);
                var aim=(letter-shoulder).normalized;
                var wrist=Vector3.Lerp(fisherman.TransformPoint(-.318f,.836f,-.105f),shoulder+.566f*aim,show);
                PoseFisherman(0,9,turn*10,wrist,null,Mathf.Sin(Mathf.PI*2*turn)*.34f);
                if (show>.05f)
                    fishermanPose.Right.PointAt(Quaternion.Slerp(fishermanPose.Right.Palm.rotation,
                        Quaternion.LookRotation(aim,Vector3.up)*Quaternion.Euler(-14,0,0),show));
                return;
            }
            PoseFisherman(0,17-lean*.55f,-6);
            fishermanPose.Serve(lean,step,right,left,1-unclasp,1-open,leaveRail,wristTurn);
            if (sequence.Line=="swallow") HoldCup(t,onSeat);
        }

        void HoldCup(float t,Vector3 start)
        {
            cupArms.gameObject.SetActive(true);
            float touch = BeatAt(t,.04f,.57f);
            float lift = BeatAt(t,.61f,1.67f);
            float draw = BeatAt(t,.86f,2.09f);
            float tremor = Mathf.Sin(31*t)*(.0013f+.00085f*Mathf.Cos(5*t))*lift;
            // Lift vertically off the seat before pulling across the edge of the blanket.
            var floor = new Vector3(Mathf.Lerp(start.x,-.012f,draw)+tremor,
                start.y+.306f*lift+.72f*tremor,Mathf.Lerp(start.z,-1.709f,draw));
            // The cup moves to the lips; neither the horizon nor the player's eyes shake.
            float sip=BeatAt(t,1.94f,2.52f)-BeatAt(t,2.78f,3.38f);
            floor+=new Vector3(.026f,.123f,-.175f)*sip;
            var tilt = Quaternion.Euler(-11*sip,0,tremor*285);
            mug.SetPositionAndRotation(floor-tilt*HandleAway*CupAxis,tilt*HandleAway);
            teaSurface.rotation=Quaternion.Euler(0,0,Mathf.Sin(t*19)*lift*(1-sip)*1.6f);
            teaSurface.localPosition=Vector3.up*(.145f-.009f*sip-.005f*BeatAt(t,2.52f,2.94f));
            cupShadow.gameObject.SetActive(lift<.31f);
            cupShadow.localScale *= 1-BeatAt(lift,0,.31f);
            void Hand(FishermanPose.Arm arm,int side)
            {
                var palm = floor + tilt*new Vector3(side*(.092f+.066f*(1-touch)),.080f+side*.004f,-.142f*(1-touch));
                arm.Reach(new Vector3(side*.214f,.911f,-1.986f),palm);
                arm.Turn(tilt*Quaternion.LookRotation(Vector3.forward,Vector3.right*side),touch);
            }
            Hand(cupLeft,-1);
            Hand(cupRight,1);
        }

        static readonly Vector3 SeatedEye=new(.031f,1.197f,-2.166f);

        void FrameBed(CabinPhase phase, float t)
        {
            var view=eye.transform;
            float ease=Mathf.SmoothStep(0,1,t/3.6f);
            float breath=.006f*Mathf.Sin(Time.time*1.76f);
            void Watch(Vector3 from,Vector3 focus,float fov)
            {
                eye.fieldOfView = fov;
                view.position=from+Vector3.up*breath;
                view.LookAt(focus);
            }
            switch (phase)
            {
                case CabinPhase.Morning:
                    Watch(bed,new(-1.54f,.75f+ease*.128f,2.2f),33-ease*4);
                    break;
                case CabinPhase.Noon:
                    Watch(bed,new(-.87f+ease*1.53f,2.11f+ease*.28f,2.12f),47);
                    break;
                case CabinPhase.Rain:
                    Watch(bed,new(.52f-ease*.36f,1.07f,1.23f),51-ease*4);
                    break;
                case CabinPhase.Conversation:
                case CabinPhase.Choice:
                    if(sequence.Line is "warn" or "water" or "where" or "bed")
                        Watch(bed,new(-.57f,1.04f,.93f),34);
                    else if(sequence.Line is "shelf" or "leg")
                    {
                        float pan = sequence.Line=="leg" ? 1 : BeatAt(t,.78f,2.28f);
                        Watch(inStory ? SeatedEye : new Vector3(1.37f,1.47f,-1.62f),Vector3.Lerp(new(-.784f,1.26f,.39f),inStory ? PaperCentre : new Vector3(-.786f,1.162f,1.21f),pan),inStory ? 43 : (39-5*pan)*Mathf.Clamp(1.69f/eye.aspect,1,1.31f));
                    }
                    else if(sequence.Line=="pocket")
                        Watch(new(.174f,1.14f,-2.14f),new(.28f,1.24f,2.58f),27);
                    else if(sequence.Line=="ship")
                        Watch(bed+new Vector3(.20f,.086f,-.074f),new(-.298f,1.076f,-.847f),51);
                    else if(sequence.Line=="swallow")
                        Watch(SeatedEye,CupBase+Vector3.up*.060f,Mathf.Lerp(33,46,BeatAt(t,.59f,2.05f)));
                    else if(sequence.Line is "bow" or "sorry")
                        Watch(Vector3.Lerp(bed+new Vector3(.164f,.122f,.092f),SeatedEye,BeatAt(t,.38f,2.4f)),
                            CupBase+new Vector3(-.044f,.04f,.013f),38);
                    else
                        Watch(SeatedEye,new(-.29f,1.444f,-.66f),36-ease*1.5f);
                    break;
                case CabinPhase.Inspecting:
                    if (sequence.Focus==CabinObject.Letter) { FramePage(t); break; }
                    eye.fieldOfView = 56-ease*2;
                    if(sequence.Focus==CabinObject.Glasses)
                    {
                        float down=sequence.Line=="april" ? BeatAt(t,1.62f,3.54f) : 1;
                        eye.fieldOfView=Mathf.Lerp(59,42,down);
                        view.position=Vector3.Lerp(new(1.07f,1.31f,-.66f),new(1.35f,.987f,.042f),down);
                        view.LookAt(Vector3.Lerp(new(2.46f,1.124f,-.295f),new(2.023f,.669f,-.13f),down));
                    }
                    else view.Rotate(sequence.Focus==CabinObject.Map ? 1 : 4,0,0);
                    break;
            }
        }
    }
}