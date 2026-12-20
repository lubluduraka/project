using MistAndEcho.Puzzles;
using UnityEngine;
using static MistAndEcho.Core.Palette;
using static UnityEngine.Mathf;

namespace MistAndEcho.Shore
{
    public sealed partial class CabinPreview
    {
        BoxCollider Barrier(string label,Vector3 centre,Vector3 size)
        {
            var hit=Child(label,centre).AddComponent<BoxCollider>();
            hit.size=size;
            return hit;
        }

        void Deck(Vector3 centre,float width,float depth,bool alongX)
        {
            Barrier("Boardwalk",centre-Vector3.up*.085f,new(width,.17f,depth));
            int count=CeilToInt((alongX?width:depth)/.225f);
            for(int i=0;i<count;i++)
            {
                float offset=(i+.5f)/count-.5f;
                var p=centre+new Vector3(alongX?width*offset:0,-.045f,alongX?0:depth*offset);
                var board=Board("Tarred larch",p,new((alongX?depth:width)+.023f*Sin(74*i),.086f,(alongX?width:depth)/count-.007f),
                    Color.Lerp(TimberDark,OvercastSky,.45f+.32f*Cos(13.71f*i)));
                if (alongX) board.localRotation=Quaternion.Euler(0,90,0);
                if (i%4==0) Plane("Pool",p+new Vector3(.28f*Cos(i),.046f,.012f),new(.42f,.085f,1),new(90,0,0),look.SoftLight(FogMist,.22f,2));
            }
        }

        void RopeRail(Vector3 a,Vector3 b,int bays)
        {
            var v=b-a;
            var size=new Vector3(Abs(v.x)+.08f,1,Abs(v.z)+.08f);
            Barrier("Rail",(a+b)*.5f+Vector3.up*.45f,size);
            for(int i=0;i<=bays;i++)
            {
                var foot=a+v*i/bays;
                var post=Board("Oak pile",foot-Vector3.up*.21f,new(.114f,2.13f,.115f),TimberDark);
                post.localEulerAngles=new(0,7*Cos(44*i),2*Sin(3*i));
                if(i==bays) break;
                var path=new Vector3[11];
                for(int j=0;j<=10;j++) path[j]=foot+v*(j*.1f/bays)+Vector3.up*(.74f-.144f*Sin(j*.31416f));
                Tube(transform,"Tarred hemp",path,.019f,Paint(FoliageDry));
            }
        }

        MemoryAnchor Memory(string id, Vector3 position, GameObject past)
        {
            past.SetActive(false);
            var obj=Child(id,position);
            var anchor=obj.AddComponent<MemoryAnchor>();
            anchor.mode=MemoryAnchorMode.Local;
            anchor.anchorId=id;
            anchor.localRadius=3.7f;
            anchor.viewAngle=360;
            var layer=obj.AddComponent<MemoryPastLayer>();
            layer.pastObjects=new[]{past};
            layer.playLocalSound=false;
            layer.autoCreateBeaconIfMissing=false;
            layer.applyGhostHighlight=false;
            return anchor;
        }

        void OpenGangway()
        {
            foreach(Transform part in transform)
                if(part.name is "Front guard" or "Gate" or "Gate brace" or "Strap" or "Bolt") part.gameObject.SetActive(false);
        }

        void BuildWalk()
        {
            if(state.Solved(MistAndEcho.Core.StoryFactIds.RoundStarted)) OpenGangway();
            Barrier("Porch left",new(-2.87f,.62f,4.72f),new(.52f,1.4f,.09f));
            Barrier("Porch right",new(.91f,.62f,4.72f),new(4.39f,1.4f,.09f));
            Barrier("Slope",new(-1.95f,-.35f,6.53f),new(1.46f,.18f,3.7f)).transform.eulerAngles=new(8.25f,0,0);
            foreach(int side in new[]{-1,1}) Barrier("Ramp edge",new(-1.95f+side*.704f,.18f,6.56f),new(.078f,1.29f,3.41f));
            Deck(new(-1.13f,-.52f,9.5f),12.94f,2.5f,true);
            Deck(new(-6,-.52f,12.85f),2.52f,4.2f,false);
            Deck(new(3.9f,-.52f,11.21f),3,.92f,false);
            RopeRail(new(-4.75f,-.52f,10.73f),new(2.4f,-.52f,10.73f),4);
            RopeRail(new(-1.26f,-.52f,8.29f),new(5.31f,-.52f,8.29f),4);
            RopeRail(new(5.31f,-.52f,8.29f),new(5.31f,-.52f,11.57f),2);
            RopeRail(new(-7.23f,-.52f,11.1f),new(-7.23f,-.52f,13.43f),2);
            RopeRail(new(-4.75f,-.52f,10.73f),new(-4.75f,-.52f,12.86f),2);
            RopeRail(new(-4.51f,-.52f,8.29f),new(-2.66f,-.52f,8.29f),2);
            Barrier("Shingle",Hull-Vector3.up*.13f,new(5.96f,.25f,4.95f));
            Barrier("Hull",Hull+new Vector3(0,.35f,.83f),new(4.58f,.8f,1.7f));
            var land=transform.Find("Saltmarsh • Ashwick");
            if(land) foreach(Transform part in land)
            {
                if (part.name is "PF_BoatWreck" or "PF_Pier") { part.gameObject.SetActive(false); continue; }
                var renderer=part.GetComponentInChildren<Renderer>();
                if(!renderer) continue;
                var b=renderer.bounds;
                if(b.max.y>-.58f && b.min.z<16 && b.max.z>7.7f && b.min.x<5.55f && b.max.x> -8 && b.size.x<14)
                    part.gameObject.SetActive(false);
            }
            // The original dressing includes a second wreck and pier, outside the saltmarsh group.
            foreach(var part in GetComponentsInChildren<Transform>())
                if(part.name is "PF_BoatWreck" or "PF_Pier") part.gameObject.SetActive(false);
            // Low rock shelves rather than a rectangular island floating above the water.
            for(int i=0;i<24;i++)
            {
                float a=i*PI/12;
                var rock=Prop("Prefabs/Props/PF_Rock_A.prefab",Hull+new Vector3(3.13f*Cos(a),-1.21f,2.54f*Sin(a)),1.42f+.27f*Sin(i*13),new(0,37*i,0));
                if(Sin(a)<-.65f && Abs(Cos(a))<.56f) rock.gameObject.SetActive(false);
            }
            BuildShed();
            BuildRise();
        }

        void BuildShed()
        {
            var shed=Child("Watch • shed",Shed).transform;
            foreach(int side in new[]{-1,1})
            {
                for(int j=-1;j<=1;j+=2)
                    Board("Post",new(1.48f*side,1.15f,1.18f*j),new(.12f,2.36f,.12f),GroundMuted,true,shed);
                Board("Pitch",new(.82f*side,2.55f,0),new(1.92f,.12f,3.14f),TimberDark,false,shed).localEulerAngles=new(0,0,-22*side);
                Board("Rafter",new(0,2.17f,side*1.175f),new(3.18f,.128f,.127f),FogMist,false,shed);
                for(int i=0;i<5;i++)
                {
                    var plank=Board("Broken siding",new(side*(.76f+.17f*i),1.08f,1.15f),new(2.15f,.161f,.063f),GroundMuted,true,shed);
                    plank.localRotation=Quaternion.Euler(0,0,90+side*(i==0?6:1));
                }
            }
            Board("Ridge",new(0,2.83f,0),new(.163f,.16f,3.23f),TimberDark,false,shed);
            for(int i=0;i<13;i++)
            {
                var shade=Color.Lerp(TimberDark,GroundMuted,.54f+.36f*Sin(33*i));
                Board("Wind side",new(-1.475f,.09f+i*.183f,0),new(2.48f,.176f,.076f),shade,true,shed).localEulerAngles=new(0,90,0);
                Board("Lee side",new(0,.09f+i*.183f,-1.185f),new(2.95f,.176f,.076f),shade,true,shed);
            }
            Board("Bench",new(0,.725f,-.748f),new(2.54f,.106f,.81f),FogMist,true,shed);
            foreach(int side in new[]{-1,1}) Board("Trestle",new(side*1.06f,.34f,-.73f),new(.12f,.696f,.56f),TimberDark,true,shed);
            Board("Clean print",new(.18f,.78f,-.82f),new(.63f,.004f,.39f),HeroSecondary,false,shed);
            oil=Child("Kerosene",Shed+new Vector3(-.69f,.782f,-.767f)).transform;
            var metal=Color.Lerp(GroundMuted,OvercastSky,.3f);
            Shape("Tin",new(0,.191f,0),new(.252f,.192f,.252f),metal,type:PrimitiveType.Cylinder,parent:oil);
            foreach(float y in new[]{.021f,.086f,.299f,.371f})
                Shape("Rim",new(0,y,0),new(.266f,.007f,.266f),Brass,type:PrimitiveType.Cylinder,parent:oil);
            Shape("Cap",new(.064f,.405f,0),new(.074f,.026f,.074f),TimberDark,type:PrimitiveType.Cylinder,parent:oil);
            Tube(oil,"Wire",new Vector3[]{new(0,.305f,.132f),new(-.08f,.48f,.112f),new(-.08f,.51f,-.101f),new(0,.305f,-.132f)},.008f,Paint(Brass));
            Lamp(Shed+new Vector3(-.3f,1.67f,-.25f),Color.Lerp(FogMist,HeroSecondary,.6f),3.4f).intensity=2.1f;
            var fibre=look.Lit(Color.Lerp(AccentWarm,new Color(.71f,.086f,.036f),.88f),.65f);
            Tube(shed,"Snag",new Vector3[]{new(.82f,.86f,1.14f),new(.58f,.78f,1.12f),new(.55f,.152f,1.06f),new(.39f,.014f,1.12f),new(.33f,.014f,1.72f)},.026f,fibre);
            foreach(int side in new[]{-1,1})
            {
                var path=new Vector3[24];
                for(int j=0;j<24;j++) path[j]=new(.208f*side+.047f*Sin(j*.47f),.003f,.31f+.207f*j);
                Tube(shed,"Drag mark",path,.019f,look.Lit(TimberDark));
            }
            var memorySet=Child("Lost cargo",Shed).transform;
            var echo=look.Lit(Color.Lerp(AccentMemory,ShadowCool,.56f),.27f);
            for(int i=0;i<7;i++) Shape("Door",new(.177f*i-.53f,1,1.14f),new(.16f,2,.07f),AccentMemory,parent:memorySet).GetComponent<Renderer>().sharedMaterial=echo;
            Board("Diagonal brace",new(0,1,1.08f),new(.108f,2.1f,.037f),FoliageDry,false,memorySet).localEulerAngles=new(0,0,-29);
            Shape("Latch",new(.429f,1.074f,1.03f),new(.074f,.074f,.082f),Brass,type:PrimitiveType.Sphere,parent:memorySet);
            phantom=Prop("Art/Models/Props/AshwickProps/SM_OrchardCrate.fbx",Shed,.6f,default);
            phantom.SetParent(memorySet,true);
            foreach(var renderer in phantom.GetComponentsInChildren<Renderer>()) renderer.sharedMaterial=echo;
            shedMemory=Memory("shore.shed",Shed,memorySet.gameObject);
        }
    }
}
