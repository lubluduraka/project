using UnityEngine;
using static MistAndEcho.Core.Palette;
using static UnityEngine.Mathf;

namespace MistAndEcho.Shore
{
    public sealed partial class CabinPreview
    {
        // Rounded rectangular sections. The welt follows the same contour as the fabric.
        void Pad(string label,Vector3 centre,Vector3 size,Vector3 angles,Material cloth,Color binding)
        {
            var pad=Child(label,centre);
            pad.transform.localEulerAngles=angles;
            const int count=40;
            float[] heights={-.49f,-.41f,-.28f,0,.28f,.42f,.5f};
            float[] widths={.06f,.76f,.93f,1,.97f,.81f,.04f};
            var mesh=look.Geometry(label);
            var vertices=new Vector3[heights.Length*(count+1)];
            var uv=new Vector2[vertices.Length];
            var indices=new System.Collections.Generic.List<int>();
            var welt=pad.AddComponent<LineRenderer>();
            welt.useWorldSpace=false;
            welt.loop=true;
            welt.positionCount=count;
            welt.sharedMaterial=Paint(binding);
            welt.generateLightingData=true;
            welt.widthMultiplier=.006f;
            float Round(float p)=>Sign(p)*Pow(Abs(p),.46f);
            for (int j=0;j<heights.Length;j++)
            for (int i=0;i<=count;i++)
            {
                float a=PI*2*(i%count)/count;
                float r=.5f*widths[j]*(1+.009f*Sin(7*a+j));
                int k=j*(count+1)+i;
                vertices[k]=Vector3.Scale(size,new(r*Round(Cos(a)),heights[j]+.009f*Sin(5*a)*widths[j],r*Round(Sin(a))));
                uv[k]=new(i*.064f,j*.137f);
                if (j==3 && i<count) welt.SetPosition(i,vertices[k]);
                if (i==count || j==0) continue;
                int v=k-count-1;
                indices.AddRange(new[]{v,k,k+1,v,k+1,v+1});
                if (j==1 && i>0 && i<count-1)
                {
                    indices.AddRange(new[]{0,i,i+1});
                    int top=(heights.Length-1)*(count+1);
                    indices.AddRange(new[]{top,top+i+1,top+i});
                }
            }
            mesh.vertices=vertices;
            mesh.uv=uv;
            mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();
            // The line renderer owns the parent renderer slot.
            var cover=Child("Cover",centre);
            cover.transform.SetParent(pad.transform,false);
            cover.transform.localPosition=Vector3.zero;
            cover.AddComponent<MeshFilter>().sharedMesh=mesh;
            cover.AddComponent<MeshRenderer>().sharedMaterial=cloth;
        }

        void ReadingCorner()
        {
            var tweed=Load<Material>("Art/Materials/M_RyeTweed.mat");
            var wool=Load<Material>("Art/Materials/M_RyeWool.mat");
            var leather=Color.Lerp(TimberDark,AccentWarm,.26f);
            var seam=Color.Lerp(FoliageDry,HeroSecondary,.26f);
            var stop=Child("Armchair",new(2.44f,.42f,-.52f)).AddComponent<BoxCollider>();
            stop.size=new(.95f,.84f,1);
            Board("Seat frame",new(2.42f,.275f,-.52f),new(.84f,.123f,.89f),TimberDark);
            foreach(int side in new[]{-1,1})
            {
                float z=-.52f+.396f*side;
                Board("Front leg",new(2.081f,.34f,z),new(.082f,.695f,.08f),TimberDark).localEulerAngles=new(0,0,-6);
                Board("Stile",new(2.786f,.58f,z),new(.084f,1.18f,.084f),TimberDark).localEulerAngles=new(0,0,-7);
                Board("Arm rail",new(2.414f,.609f,z),new(.747f,.085f,.143f),GroundMuted);
                Pad("Rolled arm",new(2.393f,.702f,z),new(.774f,.19f,.164f),new(0,0,3),tweed,seam);
                Shape("Dowel",new(2.059f,.559f,z),new(.018f,.031f,.031f),Brass,type:PrimitiveType.Sphere);
            }
            Pad("Seat cushion",new(2.34f,.417f,-.52f),new(.846f,.233f,.757f),new(0,0,-3),tweed,seam);
            Pad("Wing back",new(2.721f,.844f,-.52f),new(.884f,.253f,.905f),new(0,0,80),tweed,seam);
            for(int i=-1;i<=1;i++)
                Shape("Button",new(2.607f+.005f*Abs(i),.945f,-.52f+.21f*i),new(.034f,.032f,.032f),leather,type:PrimitiveType.Sphere);
            // The two lower rims disappear inside the pocket. The lone temple folds over its lip.
            Pad("Pocket",new(2.024f,.615f,-.124f),new(.121f,.257f,.211f),default,wool,leather);
            Shape("Pocket lip",new(1.968f,.701f,-.124f),new(.033f,.044f,.201f),leather);
            for(int i=0;i<9;i++)
                Shape("Stitch",new(1.95f,.699f,-.207f+.021f*i),new(.002f,.004f,.011f),seam);
            foreach (int side in new[]{-1,1})
            {
                var ring=Child("Spectacle rim",new(1.986f,.737f,-.124f+.049f*side)).AddComponent<LineRenderer>();
                ring.positionCount=32;
                ring.loop=true;
                ring.useWorldSpace=false;
                ring.widthMultiplier=.008f;
                ring.sharedMaterial=look.Lit(Color.Lerp(Brass,HeroPrimary,.35f),.21f);
                ring.generateLightingData=true;
                for(int i=0;i<32;i++)
                    ring.SetPosition(i,Quaternion.Euler(i*11.25f,0,0)*Vector3.up*.044f);
            }
            Shape("Bridge",new(1.986f,.746f,-.124f),new(.008f,.009f,.023f),Brass);
            Shape("Single arm",new(2.078f,.741f,-.03f),new(.19f,.009f,.009f),HeroPrimary);
            Board("Calendar backing",new(2.91f,1.641f,-.38f),new(.06f,.54f,.43f),TimberDark);
            Shape("Calendar",new(2.875f,1.64f,-.38f),new(.027f,.511f,.399f),HeroSecondary);
            Shape("Header",new(2.857f,1.822f,-.38f),new(.01f,.064f,.398f),leather);
            for (int i=0;i<2;i++) Shape("Clip",new(2.853f,1.88f,-.51f+i*.26f),new(.052f,.055f,.022f),Brass);
            var date=Child("April",new(2.85f,1.644f,-.38f)).AddComponent<TMPro.TextMeshPro>();
            date.transform.rotation=Quaternion.Euler(0,90,0);
            date.font=paperFont;
            date.gameObject.AddComponent<MistAndEcho.Localization.LocalizedTMPText>().SetKey("cabin.calendar");
            date.alignment=TMPro.TextAlignmentOptions.Center;
            date.fontSize=.69f;
            date.color=TimberDark;
            var mark=Child("Circled in pencil",new(2.848f,1.64f,-.38f)).AddComponent<LineRenderer>();
            mark.sharedMaterial=Paint(Color.Lerp(AccentWarm,TimberDark,.41f));
            mark.generateLightingData=true;
            mark.widthMultiplier=.005f;
            mark.useWorldSpace=false;
            mark.positionCount=53;
            for(int j=0;j<53;j++) mark.SetPosition(j,new(0,.097f*Cos(j*.13f),.185f*Sin(j*.13f+.1f)));
            for(int j=0;j<3;j++)
                Shape("Rule",new(2.859f,1.432f+.03f*j,-.38f),new(.003f,.003f,.32f),FoliageDry);
        }

        void Bedside()
        {
            var blue=Color.Lerp(OvercastSky,AccentMemory,.26f);
            var ochre=Color.Lerp(AccentWarm,TimberDark,.49f);
            foreach (int side in new[]{-1,1})
            {
                Board("Skirting",new(2.9f*side,.105f,-.55f),new(.1f,.21f,7.05f),TimberDark);
                Board("Corner stud",new(2.86f*side,1.48f,-3.96f),new(.16f,2.96f,.18f),TimberDark);
            }
            Board("Skirting",new(0,.105f,-3.995f),new(5.8f,.21f,.1f),TimberDark);
            Board("Chest",new(-1.415f,.266f,-3.601f),new(1.05f,.52f,.648f),GroundMuted,true);
            Board("Lid",new(-1.415f,.564f,-3.601f),new(1.086f,.079f,.672f),HeroSecondary);
            foreach(float x in new[]{-1.785f,-1.045f})
            {
                Shape("Iron strap",new(x,.317f,-3.272f),new(.052f,.585f,.021f),HeroPrimary);
                Shape("Iron strap",new(x,.605f,-3.601f),new(.052f,.012f,.663f),HeroPrimary);
                for(int i=0;i<3;i++)
                    Shape("Rivet",new(x,.101f+i*.218f,-3.257f),Vector3.one*.019f,Brass,type:PrimitiveType.Sphere);
            }
            Shape("Hasp",new(-1.415f,.481f,-3.253f),new(.103f,.15f,.022f),Brass);
            for (int i=0;i<3;i++)
            {
                var book=Board("Almanac",new(-1.51f,.64f+.069f*i,-3.55f),new(.336f,.068f,.215f),i==1?blue:ochre);
                book.localEulerAngles=new(0,7-9*i,0);
                var cloth=i==1 ? blue : ochre;
                Shape("Bound spine",new(-.483f,0,0),new(.049f,1.014f,1.012f),cloth,parent:book);
                for(int section=0;section<5;section++)
                {
                    var vellum=Color.Lerp(HeroSecondary,AccentWarm,.17f+.055f*Sin(4*section+i));
                    Shape("Folded pages",new(.014f,(section-2)*.154f,.004f),
                        new(.952f,.148f,1.008f+.003f*Sin(section+i)),vellum,parent:book);
                }
                Shape("Bookmark",new(.31f,.079f,.55f),new(.043f,.025f,.14f),cloth,parent:book);
            }
            var rug=Shape("Woven runner",new(1.37f,.011f,-2.433f),new(.961f,.009f,2.181f),blue);
            rug.GetComponent<Renderer>().sharedMaterial=Load<Material>("Art/Materials/M_RyeWool.mat");
            foreach(int side in new[]{-1,1})
            {
                for(int i=0;i<3;i++)
                    Shape("Woven band",new(1.37f,.016f,-2.433f+side*(.873f+.065f*i)),
                        new(.95f,.003f,i==1?.061f:.015f),i==1?ochre:FoliageDry);
                for(int j=0;j<24;j++)
                    Shape("Tassel",new(.917f+.039f*j,.011f,-2.433f+side*1.117f),
                        new(.021f,.005f,.068f+.025f*Sin(j)),FoliageDry);
            }
            Board("Peg rail",new(2.07f,1.87f,-3.953f),new(1.34f,.105f,.11f),GroundMuted);
            for(int i=0;i<4;i++)
                Shape("Peg",new(1.57f+.328f*i,1.87f,-3.846f),new(.042f,.093f,.042f),Brass,
                    type:PrimitiveType.Cylinder).localEulerAngles=new(76,0,0);
            for(int i=0;i<6;i++)
            {
                var loop=Child("Coiled line",new(1.565f,0,-3.884f+i*.017f)).AddComponent<LineRenderer>();
                loop.positionCount=42;
                loop.loop=true;
                loop.useWorldSpace=false;
                loop.sharedMaterial=Paint(FoliageDry);
                loop.generateLightingData=true;
                loop.widthMultiplier=.026f;
                for(int j=0;j<42;j++)
                {
                    float a=2*PI*j/42;
                    loop.SetPosition(j,new((.15f-.047f*Cos(a))*Sin(a)+.008f*i,1.49f+.404f*Cos(a)-.009f*i,.014f*Sin(2*a)));
                }
            }
            Lamp(new(1.48f,1.42f,-.66f),HeroSecondary,1.53f).intensity=.63f;
            Lamp(new(-1.2f,1.84f,-2.67f),Color.Lerp(HeroSecondary,AccentWarm,.53f),2.75f).intensity=1.22f;
        }
    }
}