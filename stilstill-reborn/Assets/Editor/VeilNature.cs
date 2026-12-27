using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

public static partial class Chapter01Builder
{
    // В одном атласе — луговая трава, злаки, осенняя ветка и хвойная лапа.
    static Texture2D PlantAtlas()
    {
        const int size=192, width=size*4;
        var pixels=new Color32[width*size];
        var rng=new System.Random(812);
        float Random01() => (float)rng.NextDouble();
        int cell=0;
        void Stroke(Vector2 a,Vector2 b,float start,float end,Color c)
        {
            int steps=CeilToInt(Vector2.Distance(a,b))+1;
            for(int j=0;j<=steps;j++)
            {
                float t=j/(float)steps;
                Vector2 p=Vector2.Lerp(a,b,t);
                float r=Lerp(start,end,t);
                for(int y=Max(1,FloorToInt(p.y-r)); y<=Min(size-2,CeilToInt(p.y+r));y++)
                for(int x=Max(1,FloorToInt(p.x-r)); x<=Min(size-2,CeilToInt(p.x+r));x++)
                {
                    if((p-new Vector2(x,y)).sqrMagnitude>r*r) continue;
                    Color value=c*(.83f+.17f*Random01()+.14f*t);
                    value.a=1;
                    pixels[y*width+cell*size+x]=value;
                }
            }
        }
        for(cell=0;cell<2;cell++) for(int i=0;i<(cell==0?76:32);i++)
        {
            float x=48+96*Random01();
            float bend=Random01()*90-45+(x-96)*.45f;
            float h=40+Random01()*117;
            bool wheat=cell==1 && i%4==0;
            if(wheat) { h=130+Random01()*41; bend*=.5f; }
            Color c=Color.Lerp(Hex("#74764B"),Hex("#D0AD73"),Random01())*(.62f+Random01()*.46f);
            Vector2 a=new(x,0);
            for(int j=1;j<=6;j++)
            {
                float t=j/6f;
                Vector2 b=new(x+bend*t*t,h*t-Abs(bend)*t*t*t*.6f);
                Stroke(a,b,wheat?1:2.2f-t*1.25f,wheat?.8f:1.75f-t*1.2f,c*(.6f+t*.47f));
                a=b;
            }
            if(wheat) for(int j=0;j<12;j++)
            {
                var p=a+new Vector2(bend*.015f,1.4f)*j;
                Stroke(p,p+new Vector2((j%2==0?3:-3)+bend*.04f,6),1.25f,.54f,Hex("#DFC795"));
            }
        }
        for(cell=2;cell<4;cell++)
        {
            bool spruce=cell==3;
            var baseColor=Hex(spruce?"#687565":"#BB8B50");
            Stroke(new(96,0),new(96,180),3,.6f,Hex("#493F36"));
            for(int i=0;i<30;i++)
            {
                float side=i%2==0?1:-1;
                Vector2 a=new(96,8+i*5.45f);
                Vector2 b=a+new Vector2(side*(35+Random01()*45)*(1-i*.026f),12+Random01()*26);
                Stroke(a,b,1.5f,.5f,Hex("#574C38"));
                for(int k=0;k<16;k++)
                {
                    Vector2 p=Vector2.Lerp(a,b,k/15f);
                    var v=new Vector2((5+10*Random01())*side,(Random01()-.4f)*25);
                    Color c=baseColor*(.5f+.7f*Random01());
                    if(spruce)
                    {
                        Stroke(p,p+v,1.7f,.53f,c);
                        Stroke(p,p+new Vector2(v.x*.75f,-v.y),1,.5f,c);
                    }
                    else if(Random01()<.48f)
                    {
                        Stroke(p,p+v*.45f,.68f,3.8f,c);
                        Stroke(p+v*.45f,p+v,3.8f,.55f,c*1.14f);
                    }
                }
            }
        }
        var atlas=new Texture2D(width,size,TextureFormat.RGBA32,true) {filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp,mipMapBias=-.65f};
        atlas.SetPixels32(pixels);
        atlas.Apply();
        return atlas;
    }

    sealed class NatureMesh
    {
        readonly List<Vector3> points=new();
        readonly List<Vector2> uv=new();
        readonly List<Color32> colors=new();
        readonly List<int> indices=new();

        void Vertex(Vector3 p,Vector2 tex,Color color)
        {
            points.Add(p); uv.Add(tex); colors.Add(color);
        }
        void Quad(int a,int b,int c,int d)
        {
            indices.Add(a); indices.Add(b); indices.Add(c);
            indices.Add(c); indices.Add(d); indices.Add(a);
        }
        public void Leaf(Vector3 origin,Vector3 tip,Vector3 span,int type,Color tint,float motion)
        {
            int k=points.Count;
            var darkBase=tint*.62f;
            darkBase.a=0;
            tint.a=motion;
            float left=type*.25f+.001f, right=left+.248f;
            Vertex(origin-span,new(left,0),darkBase);
            Vertex(origin+span,new(right,0),darkBase);
            Vertex(tip+span,new(right,1),tint);
            Vertex(tip-span,new(left,1),tint);
            Quad(k,k+1,k+2,k+3);
        }
        public void Stem(Vector3 p,Vector3 tip,float r0,float r1,int sides,Color tint)
        {
            var axis=(tip-p).normalized;
            var u=Vector3.Cross(axis,Abs(axis.y)>.9f?Vector3.right:Vector3.up).normalized;
            var v=Vector3.Cross(axis,u);
            int k=points.Count;
            for(int i=0;i<sides;i++)
            {
                float a=i*2*PI/sides;
                var d=u*Cos(a)+v*Sin(a);
                Vertex(p+d*r0,new(i/(float)sides,0),tint*.81f);
                Vertex(tip+d*r1,new(i/(float)sides,(tip-p).magnitude),tint);
                int next=k+2*((i+1)%sides);
                Quad(k+2*i,next,next+1,k+2*i+1);
            }
        }
        public void Pebble(Vector3 center,Vector3 stretch,float angle,Color tint)
        {
            int k=points.Count;
            tint.a=0;
            for(int j=0;j<5;j++)
            {
                float a=angle+2*PI*j/5;
                var delta=new Vector3(Cos(a)*stretch.x,-stretch.y*.36f,Sin(a)*stretch.z);
                Vertex(center+delta,new(delta.x,delta.z),tint*.66f);
                Vertex(center+delta*.63f+Vector3.up*stretch.y*(1.1f+.23f*Sin(a*3)),new(delta.x,.5f+delta.z),tint);
                int next=k+2*((j+1)%5);
                Quad(k+j*2,k+j*2+1,next+1,next);
                if(j>0 && j<4) { indices.Add(k+1); indices.Add(next+1); indices.Add(k+j*2+1); }
            }
        }
        public Mesh Finish()
        {
            var mesh=new Mesh {indexFormat=points.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
            mesh.SetVertices(points); mesh.SetColors(colors); mesh.SetUVs(0,uv);
            mesh.SetTriangles(indices,0); mesh.RecalculateNormals();
            return mesh;
        }
    }

    static Vector3 Radial(float a) => new(Cos(a),0,Sin(a));

    // Несколько разных силуэтов на общих сетках: лес не создаёт объект для каждой ветки.
    public static void RefreshTreeMeshes() => Grove(null);

    static void Grove(Transform env)
    {
        var rng=new System.Random(437);
        float Rand() => (float)rng.NextDouble();
        // Passing no environment refreshes only the shared meshes in a dressed scene.
        var forest=env ? Group("Woodland",env,Vector3.zero) : null;
        var models=new GameObject[6];
        for(int variant=0;variant<models.Length;variant++)
        {
            var stems=new NatureMesh();
            var foliage=new NatureMesh();
            bool spruce=variant>=4;
            float height=spruce?12:8.7f;
            float lean=Rand()*6;
            Color shade=variant==1?Hex("#EFDBBD"):Color.white;
            Vector3 Trunk(float t) => Vector3.up*height*t+Radial(lean)*t*t*(spruce?.26f:.92f)+Radial(t*11)*.1f*t;
            for(int i=0;i<10;i++)
            {
                float a=i*.1f;
                stems.Stem(Trunk(a)-Vector3.up*.034f,Trunk(a+.1f),.225f*(1-a)+(i==0?.1f:0),.225f*(.92f-a),9,shade);
            }
            for(int j=0;j<7;j++) stems.Stem(new(0,.41f,0),Radial(j*.9f)*(.45f+Rand()*.55f)-Vector3.up*.06f,.15f,.03f,5,shade);
            void Fork(Vector3 p,Vector3 dir,float radius,int level)
            {
                var mid=p+dir*.54f+Radial(Rand()*6)*dir.magnitude*.09f;
                var tip=p+dir;
                stems.Stem(p,mid,radius,radius*.76f,5,shade);
                stems.Stem(mid,tip,radius*.78f,radius*.45f,5,shade);
                if(level>0)
                {
                    Fork(mid,dir*.44f+(Radial(Rand()*6.28f)*.41f+Vector3.up*.13f)*dir.magnitude,radius*.48f,level-1);
                    Fork(tip,dir*.52f+(Radial(Rand()*6.28f)*.36f+Vector3.up*.19f)*dir.magnitude,radius*.57f,level-1);
                    return;
                }
                for(int i=0;i<5;i++)
                {
                    var basePoint=Vector3.Lerp(mid,tip,Rand());
                    var v=dir*.41f+Radial(Rand()*6.28f)*(.18f+Rand()*.37f)+Vector3.up*Rand()*.48f;
                    stems.Stem(basePoint,basePoint+v,.014f,.002f,3,shade);
                    if(Rand()<.12f+variant*.135f)
                        foliage.Leaf(basePoint,basePoint+v*1.48f,Radial(Rand()*PI)*(.24f+Rand()*.28f),2,Color.white*(.61f+Rand()*.39f),.42f);
                }
            }
            int count=spruce?78:13;
            for(int j=0;j<count;j++)
            {
                float t=.19f+.79f*j/count;
                // Keep the spread and random sequence, but raise the lowest boughs
                // above a walker even on the smaller trees along the path.
                var p=Trunk(Lerp(spruce ? .335f : .36f, .98f, (float)j/count));
                float a=j*2.4f+Rand()*.49f;
                float length=(.7f+Rand()*.43f)*(1-t)*3.76f+.17f;
                if(!spruce)
                {
                    Fork(p,Radial(a)*length+Vector3.up*(.44f+Rand()*1.23f),.013f+.073f*(1-t),2);
                    continue;
                }
                var v=(Radial(a)-Vector3.up*.21f)*length;
                stems.Stem(p,p+v,.047f,.005f,4,shade);
                for(int i=-1;i<=1;i++)
                    foliage.Leaf(p,p+v*1.16f,(Radial(a+1.57f)+Vector3.up*i*.85f)*length*.43f,3,Color.white*(.52f+Rand()*.38f),.29f);
            }
            string stemName=variant==0?"BareBranches_Veil_Bark":"Trunk_"+variant;
            if(!forest)
            {
                Bake(stems.Finish(),$"{artDir}/{stemName}.asset");
                Bake(foliage.Finish(),$"{artDir}/Crown_{variant}.asset");
                continue;
            }
            var tree=Group("Tree_"+variant,forest,Vector3.zero);
            Surface(stemName,tree,stems.Finish(),bark);
            Surface("Crown_"+variant,tree,foliage.Finish(),grass);
            models[variant]=tree.gameObject;
        }
        if(!forest) return;
        void Tree(float x,float z,int variant,float scale,bool solid)
        {
            var tree=Object.Instantiate(models[variant],forest);
            tree.transform.localPosition=new(x,Height(x,z)-.13f,z);
            tree.transform.localRotation=Quaternion.Euler(0,Rand()*360,0);
            tree.transform.localScale=Vector3.one*scale;
            if(solid)
            {
                var col=Group("Trunk",forest,tree.transform.position).gameObject.AddComponent<CapsuleCollider>();
                col.center=Vector3.up*1.65f; col.height=3.6f; col.radius=.25f*scale;
            }
        }
        for(int i=0;i<models.Length;i++) Tree(-20+i*7,58+i%2,i,.9f,true);
        for(int i=0;i<290;i++)
        {
            float x=-47+Rand()*91,z=-49+Rand()*133;
            if(x>-24 && x<32 && z>-34 && z<62 || Abs(x-Bank(z)-3)<3) continue;
            Tree(x,z,rng.Next(6),.74f+Rand()*.86f,false);
        }
        foreach(Vector2 p in new Vector2[]{new(-11,-17),new(16,-9),new(-10,6),new(-18,17),new(-7.3f,18.3f),new(21,24),new(-13.8f,46.6f),new(-3.65f,55.8f),new(19,53),new(23,41),new(4,57),new(22,56),new(-20,35),new(-7,-12),new(13,-19),new(-6,1),new(-7.55f,24),new(19.9f,25.7f),new(-4.65f,46.6f),new(21,45),new(19,-4),new(-12,-19),new(-15,-10),new(-15,23),new(21,11),new(22,-12),new(8,-27),new(-9,-27)})
            Tree(p.x,p.y,rng.Next(4),(.69f+Rand()*.61f)*(p.y>41?.76f:1),true);
        for(int i=0;i<42;i++)
        {
            float x=(i%2==0?-1:1)*(18+Rand()*5),z=-31+Rand()*44;
            if(z>0 && x>0 || z>1 && x>-21) continue;
            Tree(x,z,rng.Next(4,6),.62f+Rand()*.68f,true);
        }
        foreach(var model in models) Object.DestroyImmediate(model);
    }

    static void WildGrass(Transform env)
    {
        var rng=new System.Random(43);
        float Rand() => (float)rng.NextDouble();
        var meadow=new NatureMesh();
        var gravel=new NatureMesh();
        var leafLitter=new NatureMesh();
        var autumn=Hex("#B57A46"); var flint=Hex("#857B6B");
        for(int i=0;i<26500;i++)
        {
            float z=-35+Rand()*97;
            float x=i<21500?-24+Rand()*59:Lane(z)+(Rand()-.5f)*9;
            float d=Abs(x-Lane(z)), bank=Abs(x-Bank(z)-3);
            if(bank<2.8f || x>16 && x<18.4f && z>46.8f && z<49.9f ||
               x>-.6f && x<12.6f && z>42 && z<55.4f || x<-1.2f && x>-4 && z>-28 && z<-23 ||
               x<-10 && x>-15 && z>19 && z<23 || Vector2.Distance(new(x,z),new(16,6))<5) continue;
            bool square=x>-9.2f && x<13.2f && z>25.4f && z<40.6f;
            float path=PathDistance(x,z);
            float edge=z<25.5f?Min(d-1.92f,path-.81f):path-.81f;
            float patch=PerlinNoise(x*.51f+20,z*.31f+12);
            var p=new Vector3(x,square?.04f:Height(x,z),z);
            float a=Rand()*PI*2;
            if((edge<1.38f || square) && Rand()<.31f || patch>.64f && Rand()<.28f)
            {
                float size=.065f+Rand()*.09f;
                leafLitter.Pebble(p+Vector3.up*.006f, new(size*.29f,.008f,size*.64f),a,Color.Lerp(autumn,flint,Rand())*(.63f+Rand()*.58f));
            }
            if(square) continue;
            if(bank<3.86f || edge<.53f && Rand()<.38f || edge>2 && Rand()<.017f)
            {
                float r=bank<3.86f?.14f+Rand()*.42f:edge>2?.08f+Rand()*.21f:.019f+Rand()*.049f;
                gravel.Pebble(p,new(r,r*(edge<0?.35f:.7f),r*.83f),a,flint*(.62f+.69f*Rand()));
            }
            bool median=d<.33f && z<25.5f;
            if(edge<-.22f && !(median && Rand()<.3f) || Rand()>patch*1.41f+.16f) continue;
            float w=(.28f+Rand()*.63f)*Lerp(.46f,1.28f,patch);
            float h=w*(.4f+Rand()*.44f)*(median?.31f:1);
            if(bank<4.2f) h*=2.6f;
            int type=Rand()>.67f?1:0;
            if(edge>1 && patch>.64f && Rand()<.19f) {type=2; h*=1.83f;}
            var tint=Color.Lerp(new(.47f,.51f,.35f),new(.99f,.94f,.81f),Rand()*.59f+patch*.47f);
            int blades=type==2?5:2;
            for(int j=0;j<blades;j++,a+=1.38f)
            {
                var basePoint=p-Vector3.up*.047f;
                var tip=basePoint+Vector3.up*h+Radial(a+1.57f)*h*(type==2?.77f:.24f);
                meadow.Leaf(basePoint,tip,Radial(a)*w*.55f,type,tint,h);
            }
        }
        Surface("WildGrass",env,meadow.Finish(),grass).GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
        Surface("RiverStones",env,gravel.Finish(),field);
        Surface("FallenLeaves",env,leafLitter.Finish(),field).GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
    }
}
