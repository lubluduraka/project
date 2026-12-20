using UnityEngine;
using static MistAndEcho.Core.Palette;
using static UnityEngine.Mathf;

namespace MistAndEcho.Shore
{
    public sealed partial class CabinPreview
    {
        const float BailHeight=.382f;
        const float GripRadius=.0145f;
        static readonly Vector3 OnStove=new(2.492f,.903f,1.173f);

        void CookingPot()
        {
            kettle=Child("Iron cooking pot",OnStove).transform;
            var iron=Color.Lerp(HeroPrimary,OvercastSky,.28f);
            var trim=Color.Lerp(GroundMuted,OvercastSky,.5f);
            var shell=Child("Cast iron",Vector3.zero);
            shell.transform.SetParent(kettle,false);
            shell.AddComponent<MeshFilter>().sharedMesh=PrologueForms.Pottery(look,"Cast iron",true,
                (0,.092f),(.003f,.107f),(.012f,.119f),(.031f,.132f),(.056f,.145f),
                (.081f,.153f),(.102f,.156f),(.118f,.157f),(.132f,.156f),(.15f,.152f),
                (.167f,.146f),(.184f,.138f),(.192f,.135f),(.202f,.135f),(.207f,.14f),
                (.212f,.145f),(.216f,.144f),(.22f,.139f),(.22f,.13f),(.212f,.126f),
                (.192f,.125f),(.176f,.133f));
            var casting=look.Finish(iron,.32f,.31f);
            var copper=look.Finish(new Color(.83f,.49f,.24f),.39f,.48f);
            shell.AddComponent<MeshRenderer>().sharedMaterial=casting;
            Fitting(kettle,"Ears",casting);
            Fitting(kettle,"Collar",copper);
            TurnedPart(kettle,"Rolled copper lip",copper,false,(.205f,.139f),(.208f,.145f),
                (.213f,.147f),(.218f,.146f),(.221f,.141f),(.221f,.134f),(.219f,.13f));
            TurnedPart(kettle,"Casting ridge",casting,false,(.157f,.149f),(.159f,.152f),(.163f,.151f),(.166f,.146f));
            var vapour=look.SoftLight(new Color(.84f,.87f,.88f),1,10);
            Plane("Steam",new(-.043f,.434f,0),new(.25f,.48f,1),new(0,30,0),vapour,kettle);
            Plane("Steam",new(.043f,.384f,0),new(.214f,.38f,1),new(0,-38,0),vapour,kettle);
            Shape("Water",new(0,.188f,0),new(.259f,.001f,.259f),OvercastSky,type:PrimitiveType.Cylinder,parent:kettle);
            // The flat crown runs along Z through both end ferrules. The wire continues
            // all the way to the pivot pins on the pot, even in a low-angle shot.
            var path=new Vector3[27];
            path[13]=Vector3.up*BailHeight;
            foreach(int s in new[]{-1,1})
            {
                Shape("Pivot head",new(0,.144f,.181f*s),new(.017f,.017f,.008f),Brass,
                    type:PrimitiveType.Sphere,parent:kettle).GetComponent<Renderer>().sharedMaterial=copper;
                Shape("Pivot",new(0,.144f,.17f*s),new(.028f,.011f,.028f),trim,
                    type:PrimitiveType.Cylinder,parent:kettle).localEulerAngles=new(90,0,0);
                for(int i=0;i<13;i++)
                {
                    float a=PI*.5f*i/12;
                    path[13+s*(i+1)]=new(0,.144f+(BailHeight-.144f)*Cos(a),s*(.049f+.12f*Sin(a)));
                }
                Shape("Ferrule",new(0,BailHeight,s*.05f),new(.031f,.004f,.031f),Brass,
                    type:PrimitiveType.Cylinder,parent:kettle).localEulerAngles=new(90,0,0);
            }
            Tube(kettle,"Bail",path,.0056f,Paint(trim));
            var handle=Shape("Wood grip",new(0,BailHeight,0),new(GripRadius*2,.048f,GripRadius*2),
                TimberDark,type:PrimitiveType.Cylinder,parent:kettle);
            handle.localEulerAngles=new(90,0,0);
            handle.GetComponent<Renderer>().sharedMaterial=look.Wood(Color.Lerp(AccentWarm,TimberDark,.5f));
        }

        // Bring the open palm over the wooden grip, then close, then lift. Reverse the
        // motion at the end of the reply so the pot has a resting place before the cut.
        static float KettleLift(int shot,float t) => shot switch
        {
            2 => BeatAt(t,3.01f,3.91f),
            3 or 4 => 1,
            5 => 1-BeatAt(t,.71f,1.73f),
            _ => 0
        };

        Vector3 ReachForBail(int shot,float t)
        {
            float reach=shot==2?BeatAt(t,1.03f,2.52f):1;
            float settle=shot==2?BeatAt(t,2.52f,2.76f):1;
            float withdraw=shot==5?BeatAt(t,2.04f,2.69f):0;
            Vector3 at=kettle.TransformPoint(-.028f,BailHeight+.03f,0);
            Vector3 hand=Vector3.Lerp(new(1.19f,.936f,.834f),at,reach);
            hand.y+=Sin(PI*reach)*.145f+.079f*reach*(1-settle);
            hand+=Vector3.up*.085f*Sin(PI*withdraw);
            return Vector3.Lerp(hand,new(2.117f,1.17f,1.15f),withdraw);
        }

        void GraspBail(int shot,float t)
        {
            var hand=fishermanPose.Left;
            float aim=shot==2?BeatAt(t,1.72f,2.42f):shot==5?1-BeatAt(t,2.14f,2.66f):1;
            float grip=shot==2?BeatAt(t,2.73f,3f):shot==5?1-BeatAt(t,1.74f,2.02f):1;
            hand.Turn(Quaternion.Slerp(hand.Palm.rotation,Quaternion.LookRotation(kettle.right,Vector3.up),aim),
                .19f*(1-aim)+grip,aim);
            if(grip>0) hand.WrapBail(GripRadius,grip);
        }
    }
}