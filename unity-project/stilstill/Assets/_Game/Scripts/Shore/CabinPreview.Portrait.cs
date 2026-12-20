using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace MistAndEcho.Shore
{
    public sealed partial class CabinPreview
    {
        // A small posed scene in print millimetres. Light the faceted meshes in model space
        // so the shadows in the photograph do not move with the oil lamp.
        void SilverPrint(Transform paper)
        {
            var points = new List<Vector3>();
            var tones = new List<Color>();
            var faces = new List<int>();
            void Part(Vector3 at, Vector3 radii, float tone, float tilt=0, int n=12, float bulge=0)
            {
                var turn=Quaternion.Euler(0,0,tilt);
                const int rows=9;
                for(int j=0;j<=rows;j++)
                {
                    float v=j*PI/rows, z=Cos(v), r=Sin(v);
                    int start=points.Count;
                    for(int i=0;i<n;i++)
                    {
                        float a=i*PI*2/n;
                        Vector3 p = new(r*Sin(a),r*Cos(a),z);
                        p.x*=1+p.y*bulge;
                        points.Add(at + turn*Vector3.Scale(p,radii));
                        tones.Add(Color.white*tone);
                        if(j==0) continue;
                        int k=start+i,w=start+(i+1)%n;
                        faces.Add(k-n);faces.Add(w-n);faces.Add(k);
                        faces.Add(k);faces.Add(w-n);faces.Add(w);
                    }
                }
            }
            void Bar(Vector3 from,Vector3 to,float radius,float tone)
            {
                Vector3 v=to-from;
                Part((from+to)*.5f,new(v.magnitude*.55f,radius,radius),tone,Atan2(v.y,v.x)*Rad2Deg,8);
            }
            void Bank(float y,float z,float tone)
            {
                int start=points.Count;
                points.Add(new(-87,y,z)); points.Add(new(87,y,z));
                points.Add(new(-87,-69,z)); points.Add(new(87,-69,z));
                for (int i=0;i<4;i++) tones.Add(Color.white*tone);
                faces.Add(start);faces.Add(start+1);faces.Add(start+2);
                faces.Add(start+2);faces.Add(start+1);faces.Add(start+3);
            }
            Bank(69,54,.85f);
            for (int i=0;i<8;i++)
                Part(new(-82+25*i,1+6*Sin(i),39),new(27,11+i%3*3,5),.44f+.06f*(i%3),i*7%25-12,7);
            // Beyond the harbour, the same tower as on the keeper's chart.
            Bar(new(-65,8,27),new(-64,29,27),3.7f,.77f);
            Bar(new(-68,21,23),new(-61,24,23),1.6f,.25f);
            Bar(new(-69,29,24),new(-59,29,24),1.25f,.2f);
            Part(new(-64,32,23),new(2.4f,3,1),.98f);
            Bar(new(-68,35,22),new(-60,35,22),1.5f,.19f);
            for(int i=0;i<3;i++)
            {
                var bird=new Vector3(3+i*8,46-i%2*4,25);
                Bar(bird,bird+new Vector3(-3,1.6f,0),.48f,.23f);
                Bar(bird,bird+new Vector3(3,1.25f,0),.43f,.23f);
            }
            Bank(1,30,.61f);
            for(int i=0;i<36;i++)
                Part(new(Sin(43*i)*82,-2-i*1.6f,28),new(4+i%8,.61f,.48f),i%3==0?.97f:.4f);
            for(int i=0;i<3;i++)
                Bar(new(54+11*i,-63,21),new(56+10*i,2+7*(i%2),21),2.3f,.23f);
            Bar(new(53,0,18),new(79,-2,18),1.2f,.47f);

            // Coat, knitted hood, silver fringe, warm cheeks and a pair of wire spectacles.
            Part(new(-19,-46,1),new(47,43,17),.216f,-4,16,-.21f);
            Part(new(-25,22,0),new(28,34,16),.32f,-7,16,.09f);
            Part(new(-22,19,-9),new(21,25,11),.91f,-6,16,.18f);
            Part(new(-21,17,-15),new(18,22,11),.73f,-7,16,.12f);
            for(int i=0;i<7;i++)
                Part(new(-38+4.4f*i,32+4*Sin(i*.51f),-21),new(3.9f,8,2.1f),.88f,35+i*4);
            for(int side=-1;side<=1;side+=2)
            {
                float x=-19+side*7.7f,y=19-.65f*side;
                Part(new(x,y-5,-24.5f),new(6.6f,3.8f,1.24f),.62f);
                Part(new(x,y+5,-25.5f),new(5,.97f,.96f),.28f,-side*10);
                Part(new(x,y,-26),new(2.8f,1.88f,.72f),.93f);
                Part(new(x+1.1f,y,-27),new(1.43f,1.84f,.72f),.11f);
                Part(new(x+.7f,y+.72f,-28),new(.48f,.5f,.2f),1);
                for(int j=0;j<20;j++)
                {
                    Vector3 Wire(int index)
                    {
                        float a=index*PI/10;
                        return new(x+6.6f*Sin(a),y-1+5.9f*Cos(a),-27.5f);
                    }
                    Bar(Wire(j),Wire(j+1),.43f,.17f);
                }
                Bar(new(x+side*4,y-5,-26),new(x+side*6.3f,y-7,-26),.31f,.42f);
                Bar(new(-18,6,-25),new(-18+5.8f*side,7.8f,-25),.68f,.19f);
                Part(new(-24+side*17,4,-21),new(5,21,4),.35f,-42*side);
            }
            Bar(new(-21,18,-28),new(-17,18,-28),.53f,.21f);
            Part(new(-18.9f,14,-27),new(3.2f,4.7f,3.2f),.76f,-4,9,-.35f);
            Part(new(-22,-7,-24),new(7,5,4),.46f,23);
            Part(new(-30,-18,-22),new(5,14,4),.39f,-34,8,.35f);
            Part(new(-19,-19,-22),new(5,13,4),.39f,11,8,.3f);

            // The flounder hangs from the tail. Both eyes are on the near side.
            Bar(new(2,-43,-1),new(52,-31,-2),13,.18f);
            Bar(new(52,-36,-3),new(50,38,-4),9,.29f);
            Part(new(48,31,-13),new(11,5,7),.20f,9);
            Part(new(41,40,-20),new(12,7,5),.7f,10);
            Part(new(28,-6,-27),new(19,31,5),.48f,-8,17,-.22f);
            for(int side=-1;side<=1;side+=2)
            for(int i=0;i<21;i++)
            {
                float a=(i-10)*.117f;
                Vector3 p=new(28+side*18*Cos(a)+4*Sin(a),-6+26*Sin(a),-25);
                Bar(p,p+new Vector3(side*4*Cos(a),4*Sin(a),0),1.14f,.37f+.14f*(i%2));
            }
            Part(new(33,28,-27),new(5.2f,15,3),.52f,-8,9,.73f);
            for(int i=0;i<4;i++)
                Part(new(31+3*i,39-i*.31f,-32),new(1.8f,5.1f,2),.73f,7);
            Bar(new(47,37,-31),new(36,34,-34),2.15f,.64f);
            for(int i=0;i<23;i++)
                Part(new(28+11*Cos(i*7),-2+16*Sin(i*13),-32),new(.81f+i%3*.55f,1.46f,.58f),i%3==0?.72f:.3f);
            for(int i=0;i<2;i++)
            {
                var at=new Vector3(23+6*i,-26+i*4,-32);
                Part(at,new(3,3,1),.94f);
                Part(at+new Vector3(-.48f,.48f,-1),new(1.6f,1.8f,.94f),.1f);
            }
            Bar(new(20,-32,-31),new(29,-30,-31),.82f,.16f);
            Bar(new(-54,-52,-20),new(4,-39,-23),11,.29f);
            Part(new(11,-38,-30),new(14,6,3),.7f,13);
            for (int i=0;i<4;i++)
                Bar(new(10,-35-i*2.7f,-33),new(23-i*1.3f,-31-i*3,-34),1.8f,.68f);

            var mesh=look.Geometry("Portrait • the catch");
            mesh.SetVertices(points);
            mesh.SetColors(tones);
            mesh.SetTriangles(faces,0);
            mesh.RecalculateNormals();
            // The projection happens in the vertex shader. Cull against the actual paper.
            mesh.bounds=new Bounds(Vector3.zero,new(.168f,.124f,.004f));
            var ink=new Material(Load<Shader>("Art/Shaders/ProloguePrint.shader"));
            owned.Add(ink);
            var print=Child("Flounder",Vector3.zero);
            print.transform.SetParent(paper,false);
            print.transform.localPosition=new(0,.0007f,0);
            print.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=print.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=ink;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}