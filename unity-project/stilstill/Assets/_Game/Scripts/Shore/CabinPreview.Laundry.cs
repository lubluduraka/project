using UnityEngine;
using static MistAndEcho.Core.Palette;
using static UnityEngine.Mathf;

namespace MistAndEcho.Shore
{
    public sealed partial class CabinPreview
    {
        // A three-dimensional cord stays visible looking along its length from the stove.
        Transform Tube(Transform parent,string label,Vector3[] path,float radius,Material material)
        {
            const int count=10;
            var v=new Vector3[path.Length*count];
            var triangles=new int[(path.Length-1)*count*6];
            int k=0;
            Vector3 axis=Vector3.forward;
            for (int j=0;j<path.Length;j++)
            {
                var tangent=(path[Min(j+1,path.Length-1)]-path[Max(0,j-1)]).normalized;
                if(j==0 && Abs(Vector3.Dot(axis,tangent))>.97f) axis=Vector3.right;
                axis=Vector3.ProjectOnPlane(axis,tangent).normalized;
                var normal=Vector3.Cross(tangent,axis);
                for (int i=0;i<count;i++)
                {
                    float a=2*PI*i/count;
                    int l=j*count+i,r=j*count+(i+1)%count;
                    v[l]=path[j]+radius*(axis*Cos(a)+normal*Sin(a));
                    if (j==0) continue;
                    triangles[k++]=l-count; triangles[k++]=r-count; triangles[k++]=l;
                    triangles[k++]=l; triangles[k++]=r-count; triangles[k++]=r;
                }
            }
            var part=Child(label,Vector3.zero);
            part.transform.SetParent(parent,false);
            var mesh=look.Geometry(label);
            mesh.vertices=v;
            mesh.triangles=triangles;
            mesh.RecalculateNormals();
            part.AddComponent<MeshFilter>().sharedMesh=mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial=material;
            return part.transform;
        }

        static float CordHeight(float x)=>2.32f-.126f*Sin(PI*(x-1.04f)/1.876f);

        void HangLaundry(Transform line)
        {
            var cord=new Vector3[41];
            for(int i=0;i<cord.Length;i++)
            {
                float x=Lerp(1.04f,2.916f,i/40f);
                cord[i]=new(x,CordHeight(x),2.27f);
            }
            Tube(line,"Hemp line",cord,.005f,Paint(FoliageDry));
            var wool=Load<Material>("Art/Materials/M_RyeWool.mat");
            var flax=Load<Material>("Art/Materials/M_RyeFlax.mat");

            // Matching front and back edges. A soft twist below the pins gives the flattened
            // fabric a different profile from the front, from below and end-on.
            void Cloth(string name,Material face,Material trim,float twist,
                params (float y,float x,float width,float depth,int band)[] rows)
            {
                const int n=24;
                var mesh=look.Geometry(name);
                var verts=new Vector3[rows.Length*n];
                var uv=new Vector2[verts.Length];
                var baseFaces=new System.Collections.Generic.List<int>();
                var bands=new System.Collections.Generic.List<int>();
                for(int j=0;j<rows.Length;j++)
                {
                    var row=rows[j];
                    float t=InverseLerp(rows[^1].y,rows[0].y,row.y);
                    for(int i=0;i<n;i++)
                    {
                        float a=2*PI*i/n, u=Sin(a);
                        float dx=row.width*u;
                        float x=row.x+dx;
                        float w=SmoothStep(0,1,InverseLerp(2.18f,2.23f,row.y));
                        float tilt=twist*Sin(t*2.7f)+t*.16f;
                        float z=Cos(a)*row.depth+.012f*Sin(dx*53+row.y*5)*t+.009f*Sin(12*row.y)*t;
                        float y=row.y+.008f*Sin(5*u+row.y*14)*t+(CordHeight(x)-2.207f)*w;
                        int k=j*n+i,l=j*n+(i+1)%n;
                        verts[k]=new(row.x+dx*Cos(tilt)-z*Sin(tilt),y,2.27f+z*Cos(tilt)+dx*Sin(tilt));
                        uv[k]=new(.5f+dx*4,y*1.65f);
                        if(j==0) continue;
                        var list=row.band==1?bands:baseFaces;
                        list.AddRange(new[]{k-n,l-n,k,k,l-n,l});
                    }
                }
                for(int i=1;i<n-1;i++)
                {
                    int top=(rows.Length-1)*n;
                    baseFaces.AddRange(new[]{0,i+1,i,top,top+i,top+i+1});
                }
                mesh.vertices=verts;
                mesh.uv=uv;
                mesh.subMeshCount=2;
                mesh.SetTriangles(baseFaces,0);
                mesh.SetTriangles(bands,1);
                mesh.RecalculateNormals();
                var cloth=Child(name,Vector3.zero);
                cloth.transform.SetParent(line,false);
                cloth.AddComponent<MeshFilter>().sharedMesh=mesh;
                cloth.AddComponent<MeshRenderer>().sharedMaterials=new[]{face,trim};
            }

            // Knit stripes belong to the cuff itself and the toe ends over the drip.
            Cloth("Dripping stocking",flax,Paint(OvercastSky),.46f,
                (1.557f,1.47f,.009f,.006f,0),(1.57f,1.471f,.036f,.013f,0),
                (1.603f,1.493f,.059f,.019f,0),(1.658f,1.542f,.072f,.016f,0),
                (1.692f,1.564f,.078f,.021f,0),(1.73f,1.572f,.066f,.024f,0),
                (1.761f,1.57f,.055f,.018f,0),(1.795f,1.566f,.053f,.02f,0),
                (1.872f,1.562f,.058f,.016f,0),(1.958f,1.576f,.06f,.018f,0),
                (2.028f,1.579f,.057f,.02f,0),(2.09f,1.581f,.056f,.015f,0),
                (2.107f,1.58f,.061f,.016f,0),(2.119f,1.58f,.062f,.017f,1),
                (2.134f,1.58f,.062f,.017f,0),(2.145f,1.58f,.062f,.017f,1),
                (2.18f,1.58f,.059f,.014f,0),(2.226f,1.58f,.057f,.009f,0));
            var hem=Paint(Color.Lerp(HeroPrimary,OvercastSky,.47f));
            foreach(int s in new[]{-1,1})
            {
                float x=2.33f+s*.114f,y=1.336f+s*.023f;
                Cloth("Trouser leg",wool,hem,s*.39f,
                    (y,x,.081f,.024f,0),(y+.013f,x,.085f,.023f,1),(y+.046f,x,.086f,.021f,0),
                    (y+.053f,x,.083f,.024f,1),(y+.077f,x,.078f,.018f,0),
                    (1.498f,x+s*.009f,.081f,.023f,0),(1.616f,x,.087f,.024f,0),
                    (1.693f,x-s*.012f,.081f,.027f,0),(1.732f,x-s*.006f,.088f,.024f,0),
                    (1.794f,x,.095f,.028f,0),(1.918f,x-s*.01f,.098f,.033f,0),
                    (2.024f,2.33f+s*.093f,.104f,.034f,0));
            }
            Cloth("Waistband",wool,hem,.04f,
                (1.942f,2.33f,.068f,.011f,0),(1.996f,2.33f,.193f,.033f,0),
                (2.05f,2.33f,.199f,.043f,0),(2.131f,2.33f,.188f,.035f,0),
                (2.161f,2.33f,.184f,.019f,0),(2.175f,2.33f,.188f,.018f,1),
                (2.226f,2.33f,.187f,.01f,0));
            foreach(float x in new[]{1.58f,2.192f,2.469f})
            {
                var pin=Child("Clothes peg",new(x,CordHeight(x)+.016f,2.27f)).transform;
                pin.SetParent(line,true);
                pin.localEulerAngles=new(0,0,9*Sin(x*17));
                for(int s=-1;s<=1;s+=2)
                    Board("Jaw",new(0,0,.013f*s),new(.019f,.088f,.012f),HeroSecondary,parent:pin)
                        .localEulerAngles=new(6*s,0,0);
                Shape("Spring",new(0,.01f,0),new(.019f,.012f,.019f),GroundMuted,
                    type:PrimitiveType.Cylinder,parent:pin).localEulerAngles=new(0,0,90);
            }
        }
    }
}