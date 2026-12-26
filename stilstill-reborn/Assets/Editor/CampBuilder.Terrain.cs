using UnityEngine;
using System.Collections.Generic;

public static partial class Chapter01Builder
{
    sealed partial class CampSite
    {
        float DistanceToPath(Vector2 p)
        {
            float result=10000;
            foreach(var pair in roads)
            {
                var a=p-pair.Item1;
                var b=pair.Item2-pair.Item1;
                float t=Mathf.Clamp01(Vector2.Dot(a,b)/b.sqrMagnitude);
                result=Mathf.Min(result,(a-b*t).sqrMagnitude);
            }
            return Mathf.Sqrt(result);
        }
        void CoverGround()
        {
            var meadow=new NatureMesh();
            var leaves=new NatureMesh();
            var rand=new System.Random(442);
            float Rand()=>(float)rand.NextDouble();
            int number=0;
            foreach(Transform tr in root)
            {
                if(tr.name!="Permanent ground" || tr.GetComponent<Renderer>().sharedMaterial!=M("Ground"))continue;
                tr.GetComponent<Renderer>().enabled=false;
                var scale=tr.localScale;
                int width=1+Mathf.RoundToInt(scale.x*2),depth=1+Mathf.RoundToInt(scale.z*2);
                var vertices=new Vector3[width*depth];var uv=new Vector2[width*depth];
                var colors=new Color32[vertices.Length];var tri=new List<int>();
                var start=tr.position-scale*.5f;
                for(int j=0;j<depth;j++)for(int i=0;i<width;i++)
                {
                    int k=j*width+i;
                    float x=start.x+i*.5f,z=start.z+j*.5f;
                    var point=new Vector2(x,z);
                    float dist=DistanceToPath(point);
                    float n=Mathf.PerlinNoise(x*.35f,z*.35f);
                    float edge=dist+.89f*n;
                    float path=Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.4f,1.3f,edge));
                    Color tone=Color.Lerp(Hex("#383A2A"),Hex("#706343"),n);
                    tone=Color.Lerp(tone,Hex("#827463"),path);
                    tone*=.69f+.54f*Rand();tone.a=path*.4f;
                    vertices[k]=new(x,1.709f+.021f*n,z);uv[k]=point*.48f;colors[k]=tone;
                    if(i*j!=0)tri.AddRange(new[]{k-width-1,k-1,k,k-width-1,k,k-width});
                    if(x>183 && x<197 && z>179 && z<191 || x>214 && x<228 && z>162 && z<174 ||
                       x>199 && x<213 && z>187 && z<199 || x>226 && z>178 && z<189 || x>259 && z>185)continue;
                    float t=Rand()*6.28f;
                    var p=new Vector3(x,1.735f,z);
                    if(edge>1.68f && Rand()<.57f)
                    {
                        float h=(.13f+Rand()*.54f)*Mathf.Clamp01(edge-1.6f);
                        for(int m=0;m<2;m++,t+=1.38f)
                            meadow.Leaf(p-Vector3.up*.053f,p+Vector3.up*h+Radial(t+1.57f)*.1f,Radial(t)*h*.72f,m,new(.62f,.60f,.42f),h);
                    }
                }
                var mesh=new Mesh {vertices=vertices,uv=uv,colors32=colors,triangles=tri.ToArray()};
                mesh.RecalculateNormals();
                Surface("CampSoil"+number++,root,mesh,M("Ground"));
            }
            Surface("CampWild",root,meadow.Finish(),M("Straw")).GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            Surface("CampLitter",root,leaves.Finish(),M("Stone"));
        }
        void Horizon()
        {
            var model=GameObject.Find("Spruce 4");
            var rng=new System.Random(845);
            for(int i=0;i<100;i++)
            {
                float t=-1.85f+i*.033f;
                var p=new Vector3(237+Mathf.Cos(t)*91,0,144+Mathf.Sin(t)*78);
                float y=3+9*Mathf.PerlinNoise(p.x*.054f,p.z*.043f);
                Part("Headland","Stone",p,new(18,y*2,16),false,null,new(0,0,0),PrimitiveType.Sphere);
                var pine=Object.Instantiate(model,root);
                pine.name="Shoreline";
                pine.transform.position=p+Vector3.up*(y-.52f);
                pine.transform.localScale*=1f+rng.Next(12)*.08f;
            }
            for(int j=0;j<16;j++)
            {
                float x=210+Mathf.Sin(j*.4f)*10;
                float z=192+Mathf.Cos(j*.4f)*5;
                var pine=Object.Instantiate(model,root); pine.name="Ridge";
                pine.transform.position=new(x,1.69f,z+9);
            }
        }
        void Dressing()
        {
            Lamp(251.1f,4.12f,136.7f);
            Lamp(257.1f,4.44f,142.91f);
            Lamp(190.5f,4.53f,179.6f);
            Beam(new(249.8f,5.31f,138),new(249.1f,5.31f,138),.09f,"Metal");
            Part("Shed lintel","Bark",new(249.65f,4.96f,138),new(.25f,.31f,6));
            for(int i=0;i<13;i++)
            {
                Part("Pile","Bark",new(248.32f+i*.9f,.92f,133.12f),new(.28f,1.69f,.28f));
                Part("Fence","Boards",new(250.13f,2.77f,181.16f+.299f*i),new(.07f,2.18f,.24f),false,c.shortcut.parent).transform.SetParent(c.shortcut,true);
            }
            Part("Bolt","Metal",new(250.22f,2.82f,182.98f),new(.11f,.11f,.99f)).transform.SetParent(c.shortcut,true);
            Beam(new(250.19f,1.86f,181.2f),new(250.19f,3.83f,184.78f),.16f,"WoodDark",null);
            root.GetChild(root.childCount-1).SetParent(c.shortcut,true);
            Lamp(251,4.32f,181.28f);
            Part("Post","Wood",new(251,3.04f,181.28f),new(.18f,2.72f,.19f),true);
            for(int i=-1;i<=1;i+=2)
            {
                Beam(new(211+i*.38f,1.71f,154),new(211+i*.38f,3.09f,154),.1f);
                Beam(new(305+i,15,109),new(308+i,15,109),.4f);
                for(int j=0;j<12;j++)
                {
                    Beam(new(255+j*.27f,4.85f,133.6f),new(254+j*.27f,2,134),.018f,"Cord");
                    Beam(new(254,2+.25f*j,134-.03f*j),new(258,2+.25f*j,134-.03f*j),.018f,"Cord");
                }
            }
            Part("Direction","Boards",new(211,2.85f,154),new(1.7f,.36f,.15f));
            Beam(new(210.5f,2.86f,153.9f),new(211.5f,2.86f,153.9f),.037f,"Paper");
            for(int i=-1;i<=1;i+=2)Beam(new(211.5f,2.86f,153.9f),new(211.3f,2.86f+.12f*i,153.9f),.037f,"Paper");
        }
    }
}