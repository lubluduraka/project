using UnityEngine;
using static UnityEngine.Mathf;

namespace MistAndEcho.Shore
{
    internal static class PrologueForms
    {
        // Keep the outside of the loop under the fisherman's original handle grip.
        internal static Mesh MugHandle(PrologueLook look)
        {
            const int steps=28, sides=12;
            var vertices=new Vector3[(steps+1)*sides];
            var triangles=new int[steps*sides*6];
            int k=0;
            for(int i=0;i<=steps;i++)
            {
                float a=PI*i/steps;
                var centre=new Vector3(-.032f-.0645f*Sin(a),.086f+.043f*Cos(a),0);
                var radial=new Vector3(-.043f*Sin(a),.0645f*Cos(a),0).normalized;
                float thickness=.009f+.004f*Pow(Cos(a),8);
                for(int j=0;j<sides;j++)
                {
                    float b=2*PI*j/sides;
                    int v=i*sides+j,w=i*sides+(j+1)%sides;
                    vertices[v]=centre+radial*(thickness*Cos(b))+Vector3.back*(.012f*Sin(b));
                    if (i==0) continue;
                    triangles[k++]=v-sides; triangles[k++]=w-sides; triangles[k++]=v;
                    triangles[k++]=w-sides; triangles[k++]=w; triangles[k++]=v;
                }
            }
            var mesh=look.Geometry("Enamel loop");
            mesh.vertices=vertices;
            mesh.triangles=triangles;
            mesh.RecalculateNormals();
            return mesh;
        }

        // Cross sections along Y. Nonuniform depth and offset allow folded cloth and curved lasts.
        internal static Mesh Sections(PrologueLook look, string name, float fold,
            params (float y, float width, float depth, float x, float z)[] profile)
            => Sections(look, name, fold, true, profile);

        internal static Mesh Sections(PrologueLook look, string name, float fold, bool caps,
            params (float y, float width, float depth, float x, float z)[] profile)
        {
            return Profile(look,name,fold,caps,20,profile);
        }

        internal static Mesh Pottery(PrologueLook look,string name,bool caps,params (float y,float radius)[] rings)
        {
            var profile=new (float,float,float,float,float)[rings.Length];
            for(int i=0;i<rings.Length;i++)
                profile[i]=(rings[i].y,rings[i].radius,rings[i].radius,0,0);
            return Profile(look,name,0,caps,64,profile);
        }

        static Mesh Profile(PrologueLook look,string name,float fold,bool caps,int n,
            (float y,float width,float depth,float x,float z)[] profile)
        {
            var mesh=look.Geometry(name);
            var vertices=new Vector3[profile.Length*n+(caps ? 2 : 0)];
            var tex=new Vector2[vertices.Length];
            var indices=new int[(profile.Length-(caps ? 0 : 1))*n*6];
            int k=0;
            for (int j=0;j<profile.Length;j++)
            {
                var row=profile[j];
                for(int i=0;i<n;i++)
                {
                    float a=2*PI*i/n;
                    float r=1+fold*(Sin(4*a+j*.24f)*.72f+Cos(6*a-j*.4f)*.3f);
                    int v=j*n+i, w=j*n+(i+1)%n;
                    vertices[v]=new(row.x+row.width*r*Sin(a),row.y,row.z+row.depth*r*Cos(a));
                    tex[v]=new(.5f+.5f*Sin(a),j/(profile.Length-1f));
                    if (j==0) continue;
                    indices[k++]=v-n; indices[k++]=w-n; indices[k++]=v;
                    indices[k++]=w-n; indices[k++]=w; indices[k++]=v;
                }
            }
            for(int j=0;caps && j<2;j++)
            {
                int row=j*(profile.Length-1), center=vertices.Length-2+j;
                // With x=sin(a), z=cos(a), increasing angles face +Y. The liquid
                // surface needs an upward cap; the foot needs a downward cap.
                int first = j==0 ? 1 : 0;
                var p=profile[row];
                vertices[center]=new(p.x,p.y,p.z);
                for(int i=0;i<n;i++)
                {
                    indices[k++]=center;
                    indices[k++]=row*n+(i+first)%n;
                    indices[k++]=row*n+(i+1-first)%n;
                }
            }
            mesh.vertices=vertices;
            mesh.uv=tex;
            mesh.triangles=indices;
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}
