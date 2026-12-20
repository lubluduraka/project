using UnityEngine;
using static MistAndEcho.Core.Palette;
using static UnityEngine.Mathf;

namespace MistAndEcho.Shore
{
    public sealed partial class CabinPreview
    {
        void FurnishBunk()
        {
            // Keep the footboard fixed relative to the serving chair.
            for (int i=0;i<4;i++)
                Board("Headboard",new(0,.29f+.16f*i,-4.008f),new(1.48f,.154f,.056f),GroundMuted);
            foreach (int side in new[]{-1,1})
            {
                Board("Bedpost",new(.72f*side,.44f,-3.994f),new(.09f,.88f,.09f),TimberDark);
                Board("Side rail",new(.681f*side,.216f,-2.89f),new(.073f,.284f,2.29f),GroundMuted);
                Board("Bunk leg",new(.642f*side,.19f,-1.81f),new(.102f,.38f,.115f),TimberDark);
                Shape("Pin",new(.642f*side,.285f,-1.698f),new(.026f,.026f,.012f),Brass,type:PrimitiveType.Sphere);
            }
            Pad("Flax pillow",new(0,.633f,-3.645f),new(.936f,.214f,.536f),new(4,-4,0),
                Load<Material>("Art/Materials/M_RyeFlax.mat"),FoliageDry);
            Board("Foot rail",new(0,.225f,-1.761f),new(1.411f,.327f,.097f),GroundMuted);
            Shape("Ticking",new(0,.552f,-2.86f),new(1.34f,.086f,2.17f),HeroSecondary).GetComponent<Renderer>().sharedMaterial=Load<Material>("Art/Materials/M_RyeFlax.mat");
            // A continuous woven cover over the footboard, with a tucked hem.
            const int n=38;
            var cloth=look.Geometry("Draped wool");
            var rows=new Vector2[]{new(-3.408f,.625f),new(-3.33f,.652f),new(-3.29f,.646f),new(-3.19f,.626f),
                new(-1.81f,.628f),new(-1.721f,.618f),new(-1.686f,.59f),new(-1.675f,.543f),
                new(-1.67f,.39f),new(-1.672f,.366f),new(-1.673f,.328f),new(-1.674f,.319f),new(-1.67f,.282f)};
            var verts=new Vector3[(n+1)*rows.Length];
            var tex=new Vector2[verts.Length];
            var weave=new System.Collections.Generic.List<int>();
            var border=new System.Collections.Generic.List<int>();
            for(int j=0;j<rows.Length;j++)
            for(int i=0;i<=n;i++)
            {
                float x=(i/(float)n-.5f)*1.47f;
                float fold=.011f*Sin(29*x+.21f*j)+.005f*Sin(47*x-.14f*j);
                int k=j*(n+1)+i;
                verts[k]=new(x,rows[j].y+fold-.026f*Pow(Abs(x)/.735f,12),
                    rows[j].x+(j>=6?.018f+fold:.008f*Sin(5*x)));
                tex[k]=new(i*.089f,j*.13f);
                if (i==n || j==0) continue;
                int a=k-n-1;
                (j is 2 or 9 or 11 ? border : weave).AddRange(new[]{a,k,k+1,a,k+1,a+1});
            }
            cloth.vertices=verts;
            cloth.uv=tex;
            cloth.subMeshCount=2;
            cloth.SetTriangles(weave,0);
            cloth.SetTriangles(border,1);
            cloth.RecalculateNormals();
            var blanket=Child("Watch blanket",Vector3.zero);
            blanket.AddComponent<MeshFilter>().sharedMesh=cloth;
            blanket.AddComponent<MeshRenderer>().sharedMaterials=new[]{
                Load<Material>("Art/Materials/M_RyeWool.mat"),look.Lit(FoliageDry)};

            // A pair of working oars on wooden brackets.
            foreach (int side in new[]{-1,1})
            {
                for(int j=-1;j<=1;j+=2)
                    Board("Oar cleat",new(j*.77f,1.73f+.134f*side,-3.946f),new(.065f,.069f,.203f),TimberDark);
                var oar=Child("Ash oar",new(0,1.79f+.134f*side,-3.938f));
                oar.transform.localRotation=Quaternion.Euler(0,0,side*90);
                oar.AddComponent<MeshFilter>().sharedMesh=PrologueForms.Sections(look,"Oar",.012f,
                    (-1.298f,.064f,.021f,0,0),(-1.27f,.087f,.024f,0,0),(-.907f,.096f,.026f,0,0),
                    (-.689f,.074f,.029f,0,0),(-.55f,.041f,.029f,0,0),(-.31f,.027f,.026f,0,0),
                    (1.13f,.026f,.026f,0,0),(1.19f,.021f,.02f,0,0),(1.235f,.029f,.029f,0,0));
                oar.AddComponent<MeshRenderer>().sharedMaterial=look.Wood(HeroSecondary);
                for(int i=0;i<2;i++)
                    Shape("Painted band",new(0,-1.19f+.072f*i,.026f),new(.17f,.039f,.005f),
                        i==0?OvercastSky:FoliageDry,parent:oar.transform);
                for(int i=0;i<11;i++)
                    Shape("Serving",new(0,.16f+i*.014f,0),new(.062f,.006f,.062f),
                        GroundMuted,type:PrimitiveType.Cylinder,parent:oar.transform);
            }
        }
    }
}