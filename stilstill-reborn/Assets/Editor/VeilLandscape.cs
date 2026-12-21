using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using R = RuralRoadBlockoutPreview;
using static UnityEngine.Mathf;
using Object = UnityEngine.Object;

public static partial class Chapter01Builder
{
    static readonly Vector2[][] Paths = {
        new Vector2[]{new(1,16),new(-9,16),new(-9,21),new(-12,21)},
        new Vector2[]{new(-9,21),new(-9,26),new(-17,28),new(-17,42),new(-5,43),new(6,42)},
        new Vector2[]{new(1,33),new(6,41),new(6,44)},
        new Vector2[]{new(6,42),new(15,39),new(19,43),new(19,47),new(15,53),new(14,46),new(11,42),new(6,42)},
        new Vector2[]{new(12,33),new(19,30),new(23,29)}
    };
    static float Ramp(float a,float b,float t) => SmoothStep(0,1,InverseLerp(a,b,t));
    static float Lane(float z) => 4*Ramp(-27,-4,z)-3*Ramp(-4,18,z);
    static float Bank(float z) => 26 + Sin(z*.22f)*.85f;
    static float Height(float x,float z)
    {
        float r = Vector2.Distance(new(x,z),new(16,6));
        float h = 3.65f*Ramp(13,5.5f,r);
        h += Ramp(-6,-24,x)*Ramp(16,4,z)*(3.1f+Sin(z*.16f));
        h += (Ramp(-22,-45,x)+Ramp(58,83,z)+Ramp(-31,-49,z))*(4+2*Sin(x*.16f+z*.13f));
        h += .45f*Ramp(3,8,Abs(x-Lane(z)))*Ramp(15,5,z)*Ramp(-25,-15,z)*PerlinNoise(x*.21f,z*.17f);
        h -= .052f*Exp(-Pow((Abs(x-Lane(z))-1.05f)/.35f,2))*Ramp(25,17,z);
        return Lerp(h,-1.8f,Ramp(4.4f,2.4f,Abs(x-Bank(z)-3)));
    }

    static float PathDistance(float x,float z)
    {
        Vector2 p=new(x,z);
        float d=100;
        foreach(var path in Paths) for(int i=1;i<path.Length;i++)
        {
            var v=path[i]-path[i-1]; var offset=p-path[i-1];
            d=Min(d,(offset-v*Clamp01(Vector2.Dot(offset,v)/v.sqrMagnitude)).sqrMagnitude);
        }
        return Sqrt(d);
    }

    static GameObject Surface(string name, Transform parent, Mesh mesh, Material material)
    {
        var go=Group(name,parent,Vector3.zero).gameObject;
        go.AddComponent<MeshFilter>().sharedMesh=Bake(mesh,$"{artDir}/{name}.asset");
        go.AddComponent<MeshRenderer>().sharedMaterial=material;
        return go;
    }

    static void Ground(Transform env)
    {
        // Плотная сетка нужна только на тропах; холмы за оградой крупнее.
        float Axis(float i,int low,int high) => i<low?low+(i-low)*2:i>high?high+(i-high)*2:i;
        const int nx=201,nz=251;
        var pos=new Vector3[nx*nz]; var uv=new Vector2[pos.Length]; var color=new Color32[pos.Length];
        var tri=new List<int>();
        var soil=Hex("#746452"); var mud=Hex("#43372F"); var moss=Hex("#59593F"); var straw=Hex("#888060");
        for(int j=0;j<nz;j++) for(int i=0;i<nx;i++)
        {
            int k=j*nx+i;
            float x=Axis(i*.4f-38,-21,31),z=Axis(j*.5f-45,-32,59);
            float n=PerlinNoise(35+x*.35f,231+z*.35f);
            float dx=Abs(x-Lane(z));
            float road=(1-Ramp(1.7f,2.7f,dx+n*.45f))*Ramp(28,24,z);
            float path=1-Ramp(.54f,1.52f,PathDistance(x,z)+n*.45f);
            float rut=Exp(-Pow((dx-1.08f+n*.16f)/.41f,2));
            Color c=Color.Lerp(moss,straw,n);
            c=Color.Lerp(c,Color.Lerp(soil,mud,rut),road);
            c=Color.Lerp(c,soil,path);
            c*=.81f+.38f*PerlinNoise(x*1.35f,z*1.45f);
            if(z>46 && z<50) {
                float worn=Min(Abs(x-16.68f),Abs(x-17.87f));
                c=Color.Lerp(c,mud,Ramp(.52f,.14f,worn)*Ramp(1.67f,.83f,Abs(z-48.3f)));
            }
            if(z>41 && z<56 && x>-1 && x<13 || z>18 && z<24 && x<-10 && x>-15) c*=.76f;
            color[k]=c;
            pos[k]=new(x,Height(x,z),z);
            uv[k]=new(x*.32f,z*.32f);
            if(i==0||j==0) continue;
            tri.AddRange(new[]{k-nx-1,k-1,k,k-nx-1,k,k-nx});
        }
        var mesh=new Mesh {vertices=pos,uv=uv,colors32=color,triangles=tri.ToArray()};
        mesh.RecalculateNormals();
        var go=Surface("VeilMeadow",env,mesh,field);
        go.AddComponent<MeshCollider>().sharedMesh=go.GetComponent<MeshFilter>().sharedMesh;
        Box("Plaza_Square",new(2,.005f,33),new(22,.065f,15),tile,env);
        Box("Stream_Water",new(29,-.73f,13),new(11,.06f,159),river,env,false);
    }

    static void WildGrass(Transform env)
    {
        var rng=new System.Random(43);
        float Rand()=>(float)rng.NextDouble();
        var verts=new List<Vector3>(); var colors=new List<Color32>(); var uv=new List<Vector2>(); var indices=new List<int>();
        for(int i=0;i<14500;i++)
        {
            float x=-26+Rand()*61, z=-36+Rand()*99;
            float d=Abs(x-Lane(z));
            if(x>16 && x<18.4f && z>46.8f && z<49.9f || z<26 && d<2.1f && (d>.4f || Rand()<.91f) || PathDistance(x,z)<.88f ||
               x>-9 && x<13 && z>25 && z<41 || x>-.4f && x<12.5f && z>42 && z<55 ||
               x<-1.2f && x>-4 && z>-28 && z<-23 || x<-10 && x>-15 && z>19 && z<23 ||
               Abs(x-Bank(z)-3)<3 || Vector2.Distance(new(x,z),new(16,6))<5) continue;
            float w=.18f+Rand()*.52f, h=w*(.41f+.43f*Rand());
            if(d<.4f && z<26) h*=.36f;
            float a=Rand()*PI;
            var p=new Vector3(x,Height(x,z)-.045f,z);
            var top=p+Vector3.up*h+new Vector3(.13f*w,0,.1f*w);
            float b=.87f+.13f*Rand();
            for(int q=0;q<2;q++,a+=PI*.5f)
            {
                var v=new Vector3(Cos(a),0,Sin(a))*w*.5f;
                int k=verts.Count;
                verts.AddRange(new[]{p-v,p+v,top+v,top-v});
                uv.AddRange(new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up});
                colors.Add(Color.white*.78f);colors.Add(Color.white*.78f);colors.Add(Color.white*b);colors.Add(Color.white*b);
                indices.AddRange(new[]{k,k+2,k+1,k,k+3,k+2});
            }
        }
        var mesh=new Mesh {indexFormat=IndexFormat.UInt32,vertices=verts.ToArray(),colors32=colors.ToArray(),uv=uv.ToArray(),triangles=indices.ToArray()};
        mesh.RecalculateNormals();
        Surface("WildGrass",env,mesh,grass).GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
    }

    // Неподвижные детали объединены по материалу в пределах одного объекта.
    static void Batch(Transform root)
    {
        var filters=root.GetComponentsInChildren<MeshFilter>();
        foreach(var group in filters.GroupBy(f=>f.GetComponent<Renderer>().sharedMaterial))
        {
            var mesh=new Mesh { indexFormat=IndexFormat.UInt32 };
            mesh.CombineMeshes(group.Select(f=>new CombineInstance {mesh=f.sharedMesh,transform=root.worldToLocalMatrix*f.transform.localToWorldMatrix}).ToArray());
            Surface(root.name+"_"+group.Key.name,root,mesh,group.Key);
        }
        foreach(var f in filters)
        {
            var mesh=f.sharedMesh;
            Object.DestroyImmediate(f.GetComponent<Renderer>());
            Object.DestroyImmediate(f);
            if(!UnityEditor.AssetDatabase.Contains(mesh)) Object.DestroyImmediate(mesh);
        }
        foreach(var t in root.GetComponentsInChildren<Transform>().Reverse())
            if(t!=root && t.childCount==0 && t.GetComponents<Component>().Length==1) Object.DestroyImmediate(t.gameObject);
    }

    static void Grove(Transform env)
    {
        var grove=Group("BareBranches",env,Vector3.zero);
        var rng=new System.Random(118);
        float Rand()=>(float)rng.NextDouble();
        void Branch(Vector3 p,Vector3 v,float w,int depth)
        {
            Beam(grove,bark,p,p+v,w);
            if(depth==0) return;
            float a=Rand()*PI*2;
            for(int i=0;i<2;i++,a+=PI)
            {
                var next=v*.42f+new Vector3(Cos(a),Rand()*.45f,Sin(a))*v.magnitude*.38f;
                Branch(p+v*(i==0?1:.64f),next,w*.55f,depth-1);
            }
        }
        for(int i=0;i<140;i++)
        {
            float x=-42+Rand()*85,z=-44+Rand()*122;
            if(x>-21 && x<30 && z>-34 && z<60) continue;
            Branch(new(x,Height(x,z)-.28f,z),new(Rand()-.5f,2.4f+Rand()*4,Rand()-.5f),.27f,3);
        }
        foreach(Vector2 p in new Vector2[]{new(-11,-17),new(16,-9),new(-10,6),new(-18,17),new(6,22),new(21,24),new(-6,39),new(-2,52),new(19,53),new(23,41),new(4,57),new(22,56),new(-20,35)})
        {
            Vector3 a=new(p.x,Height(p.x,p.y)-.24f,p.y);
            Branch(a,new(.23f,2.7f+Rand()*1.5f,.14f),.32f,4);
            var col=Group("Trunk",env,a).gameObject.AddComponent<CapsuleCollider>();
            col.center=new(.1f,1.55f,0); col.height=3.5f; col.radius=.21f;
        }
        Batch(grove);
    }

    static void Fence(Transform root,Vector2 start,Vector2 end,int count)
    {
        Vector3 last=default;
        for(int i=0;i<=count;i++)
        {
            var p=Vector2.Lerp(start,end,i/(float)count);
            var v=new Vector3(p.x,Height(p.x,p.y),p.y);
            Box("Pale",v+Vector3.up*.51f,new(.12f,1.2f,.13f),bark,root,true,Quaternion.Euler(0,9,Sin(p.x+p.y)*6));
            if(i>0) foreach(float h in new[]{.42f,.84f}) Beam(root,boards,last+Vector3.up*h,v+Vector3.up*h,.092f,h>.5f);
            last=v;
        }
    }

    static void Lines(Transform env)
    {
        var cables=Group("PowerLines",env,Vector3.zero);
        Vector3[] prev=null;
        int i=0;
        foreach(float z in new[]{-37,-19,-5,9,23,39,55,72})
        {
            float x=Lane(z)-4.5f;
            var pole=Group("Telegraph",env,new(x,Height(x,z),z));
            pole.localRotation=Quaternion.Euler(1,0,i%2==0?3:-5);
            Box("Pole",new(0,3.2f,0),new(.21f,6.8f,.21f),dark,pole);
            Trim(pole,bark,new(0,6.12f,0),new(2.15f,.14f,.22f));
            if(i==1||i==4) {
                Trim(pole,metal,new(.34f,5.14f,0),new(.5f,.83f,.48f));
                for(int j=-1;j<2;j++) Trim(pole,ink,new(.34f+j*.14f,5.66f,0),new(.06f,.29f,.07f));
            }
            var points=new Vector3[3];
            for(int j=0;j<3;j++)
            {
                var p=new Vector3((j-1)*.86f,6.31f,0);
                Trim(pole,glass,p,new(.1f,.26f,.1f));
                points[j]=pole.TransformPoint(p);
                if(prev!=null) R.AddSaggingCable("Line",cables,prev[j],points[j],1.13f+j*.15f,.041f,14,ink);
            }
            prev=points; i++;
        }
        Batch(cables);
    }

    static void BuildLandscape(Transform env)
    {
        var sky=Paint("Clouds","#FFFFFF",R.MakeSkyTex(512,256,913),shader:"RetroSky");
        sky.SetColor("_HorizonColor",ColMistFog);
        sky.SetColor("_ZenithTint",Hex("#CDCED2"));
        UnityEditor.EditorUtility.SetDirty(sky);
        var dome=GameObject.CreatePrimitive(PrimitiveType.Sphere);
        dome.name="SkyDome";
        dome.transform.SetParent(env,false);
        dome.transform.localPosition=new(0,0,14);
        dome.transform.localScale=Vector3.one*430;
        Object.DestroyImmediate(dome.GetComponent<Collider>());
        dome.GetComponent<Renderer>().sharedMaterial=sky;
        dome.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
        Ground(env); WildGrass(env); Grove(env); Lines(env);
        var props=Group("Pasture",env,Vector3.zero);
        R.BuildFarmhouse(props,new(16,3.65f,6),29,boards,roof,wood,stone,glass,smoke);
        var farm=props.Find("RuinedFarmhouse").gameObject.AddComponent<BoxCollider>();
        farm.center=new(0,1,0); farm.size=new(8.7f,6,6.6f);
        Batch(props);
        var sc=Group("Scarecrow",env,Vector3.zero);
        R.BuildScarecrowAndCrow(sc,new(7.7f,Height(7.7f,-10),-10),dark,
            Paint("Rags","#FFFFFF",R.MakeCoatTex(64,64,707),shader:"RetroCutout"),rope,
            Paint("Sack","#FFFFFF",R.MakeBurlapTex(64,64,false,606)),Paint("Smile","#FFFFFF",R.MakeBurlapTex(64,64,true,606)),dark,ink);
        var cross=sc.Find("ScarecrowAndCrow/Crossbar");
        Trim(cross,blue,new(-.82f,-.21f,-.13f),new(.087f,.54f,.03f),-13);
        var post=sc.Find("ScarecrowAndCrow").gameObject.AddComponent<BoxCollider>();
        post.center=new(0,1,0); post.size=new(.45f,2,.34f);
        Batch(sc);
        var fences=Group("Hedgerows",env,Vector3.zero);
        Fence(fences,new(-3.2f,-22),new(-.8f,-5),6);
        Fence(fences,new(-.8f,-5),new(-2.2f,13),6);
        Fence(fences,new(4,-32),new(6.6f,-15),6);
        Fence(fences,new(6.6f,-15),new(12,-11),2);
        Fence(fences,new(7,-7),new(5,15),8);
        Fence(fences,new(-4,14),new(-16,14),5);
        Fence(fences,new(-6,18),new(-6,24),3);
        Fence(fences,new(-19,22),new(-19,43),8);
        Fence(fences,new(-13,41),new(2,41),6);
        Fence(fences,new(-12,45),new(-1,45),4);
        Fence(fences,new(13,46.6f),new(13,56),4);
        Fence(fences,new(21,39),new(21,55),6);
        Fence(fences,new(13,56),new(21,55),3);
        Fence(fences,new(24,-33),new(24,60),32);
        // Страховка за берегом и частоколом, а не поперёк игрового маршрута.
        Fence(fences,new(-24,-34),new(-24,61),32);
        Fence(fences,new(-24,61),new(24,60),16);
        Fence(fences,new(-24,-34),new(24,-33),16);
    }
}
