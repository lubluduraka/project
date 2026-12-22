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
        new Vector2[]{new(-1.85f,26),new(-1.3f,18),new(.4f,14.4f),new(4.1f,15.2f),new(5.5f,16),new(9.55f,16),new(9.4f,24),new(10.3f,26.6f),new(11.9f,27.15f),new(12.4f,27)},
        new Vector2[]{new(12.4f,33),new(14,30),new(18,29),new(24.8f,29)}
    };
    static float Ramp(float a,float b,float t) => SmoothStep(0,1,InverseLerp(a,b,t));
    public const int RoadStart=-158;
    internal static float Lane(float z) => z>=-31 ? 4*Ramp(-27,-4,z)-3*Ramp(-4,18,z) :
        13*Ramp(RoadStart+7,-110,z)-24*Ramp(-110,-63,z)+11*Ramp(-63,-34,z);
    static float Bank(float z) => 26 + Sin(z*.22f)*.85f;
    static float Height(float x,float z)
    {
        float r = Vector2.Distance(new(x,z),new(16,6));
        float h = 3.65f*Ramp(13,5.5f,r);
        h += Ramp(-6,-24,x)*Ramp(16,4,z)*(3.1f+Sin(z*.16f));
        h += (Ramp(-22,-45,x)+Ramp(58,83,z))*(4+2*Sin(x*.16f+z*.13f));
        h += .45f*Ramp(3,8,Abs(x-Lane(z)))*Ramp(15,5,z)*Ramp(-25,-15,z)*PerlinNoise(x*.21f,z*.17f);
        float laneDistance=Abs(x-Lane(z));
        float verge=Ramp(1.7f,3.8f,laneDistance)*Ramp(16,6,z)*Ramp(-29,-20,z)*Ramp(5.5f,7,r);
        h+=verge*(.54f*(PerlinNoise(x*.24f,z*.22f)-.36f)+.13f*(PerlinNoise(x*.95f,z*.78f)-.5f));
        h-=.071f*Exp(-Pow((laneDistance-1.05f)/.33f,2))*Ramp(25,17,z);
        // Отмостка квартала плавно сходится со склоном фермы.
        h*=1-Ramp(11,14,z)*Ramp(27,25,z)*Ramp(-8,-5,x)*Ramp(25,23,x);
        h*=1-Ramp(15,16.75f,x)*Ramp(10,12.25f,z)*Ramp(19,17,z)*Ramp(25,23.8f,x);
        h-=.21f*Ramp(20,24.5f,x)*Ramp(24,28,z)*Ramp(34,30,z)*Ramp(27,25,x);
        h=Lerp(h,-1.8f,Ramp(4.4f,2.4f,Abs(x-Bank(z)-3)));
        if(z>=-31)return h;
        float rise=3.25f*Ramp(RoadStart+7,-110,z)-2.94f*Ramp(-110,-79,z)+1.4f*Ramp(-79,-60,z)-1.71f*Ramp(-60,-32,z);
        float apron=(1-Ramp(3,6,Abs(z-RoadStart-1)))*(1-Ramp(-4,-6,x));
        float shoulder=Ramp(2.1f,6.7f,laneDistance)*(1-apron);
        float hollow=Exp(-Pow((laneDistance-3.23f)/.67f,2));
        float slope=PerlinNoise(31+x*.072f,45+z*.051f);
        float forest=rise+shoulder*(slope*3.1f-.62f+Ramp(6,23,laneDistance)*4.3f)
            -.4f*hollow*(1-apron)-.058f*Exp(-Pow((laneDistance-1.05f)/.39f,2))
            +Ramp(RoadStart-10,RoadStart-25,z)*5;
        return Lerp(h,forest,Ramp(-31,-41,z));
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
        // Один непрерывный коллайдер от остановки до площади без швов между участками.
        const int south=RoadStart-26, nx=201,nz=1+2*(80-south);
        var pos=new Vector3[nx*nz]; var uv=new Vector2[pos.Length]; var color=new Color32[pos.Length];
        var tri=new List<int>();
        var soil=Hex("#716355"); var mud=Hex("#3E3630"); var moss=Hex("#454834"); var straw=Hex("#80755A");
        for(int j=0;j<nz;j++) for(int i=0;i<nx;i++)
        {
            int k=j*nx+i;
            float x=Axis(i*.4f-38,-21,31),z=Axis(j*.5f+south,south,59);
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
            // Мокрые участки только в углублениях дороги и у кромки воды.
            float rain=Ramp(.33f,.66f,PerlinNoise(x*.64f+9,z*.36f+70));
            c.a=Max(rut*road*rain,Ramp(.1f,-.5f,Height(x,z)));
            color[k]=c;
            pos[k]=new(x,Height(x,z),z);
            // На лесном участке U хранит поперечное смещение от центра дороги.
            uv[k]=new((z<-31 ? x-Lane(z) : x)*.42f,z*.42f);
            if(i==0||j==0) continue;
            tri.AddRange(new[]{k-nx-1,k-1,k,k-nx-1,k,k-nx});
        }
        var mesh=new Mesh {indexFormat=IndexFormat.UInt32,vertices=pos,uv=uv,colors32=color,triangles=tri.ToArray()};
        mesh.RecalculateNormals();
        var go=Surface("VeilMeadow",env,mesh,field);
        go.AddComponent<MeshCollider>().sharedMesh=go.GetComponent<MeshFilter>().sharedMesh;
        Box("Plaza_Square",new(2,.005f,33),new(22,.065f,15),tile,env);
        Box("Stream_Water",new(29,-.73f,13),new(11,.06f,159),river,env,false);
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
        int i=-9;
        foreach(float z in new[]{-170,-149,-134,-120,-106,-93,-80,-65,-51,-37,-19,-5,9,23,39,55,72})
        {
            // Линия уходит за часовню, не пересекает циферблат и крыши площади.
            float x=z==23 || z==39 ? -17.65f : z==55 ? -14.2f : Lane(z)-4.5f;
            var pole=Group("Telegraph",env,new(x,Height(x,z),z));
            pole.localRotation=Quaternion.Euler(1,0,i%2==0?3:-5);
            Box("Pole",new(0,3.2f,0),new(.21f,6.8f,.21f),dark,pole);
            Trim(pole,bark,new(0,6.12f,0),new(2.15f,.14f,.22f));
            if(i==1||i==5) {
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
        var sky=Paint("Clouds","#FFFFFF",WeatherMap(),shader:"VeilSky");
        sky.SetColor("_HorizonColor",ColMistFog);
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
        R.BuildFarmhouse(props,new(16,3.65f,6),29,boards,roof,wood,stone,glass,null);
        var farm=props.Find("RuinedFarmhouse").gameObject.AddComponent<BoxCollider>();
        farm.center=new(0,1,0); farm.size=new(8.7f,6,6.6f);
        Batch(props);
        var sc=Group("Scarecrow",env,Vector3.zero);
        R.BuildScarecrowAndCrow(sc,new(7.7f,Height(7.7f,-10),-10),dark,
            Paint("Rags","#FFFFFF",R.MakeCoatTex(64,64,707),shader:"RetroCutout"),rope,
            Paint("Sack","#FFFFFF",R.MakeBurlapTex(64,64,false,606)),Paint("Smile","#FFFFFF",R.MakeBurlapTex(64,64,true,606)),dark,ink);
        var figure=sc.Find("ScarecrowAndCrow");
        var cross=figure.Find("Crossbar");
        var head=figure.Find("BurlapHead");
        // Повторяем изгиб мешковины вместо плоской квадратной маски.
        var smile=head.Find("FaceSmiley").GetComponent<MeshFilter>().sharedMesh;
        var positions=new Vector3[35];
        var tex=new Vector2[35];
        var triangles=new List<int>();
        for(int y=0;y<5;y++) for(int x=0;x<7;x++)
        {
            int k=y*7+x;
            float a=(x-3)*.361f, r=.218f-Abs(y-2)*.021f;
            positions[k]=new(Sin(a)*r,(y-2)*.078f,-Cos(a)*r*.94f);
            tex[k]=new(x/6f,y/4f);
            if(x>0 && y>0) triangles.AddRange(new[]{k-8,k-1,k,k-8,k,k-7});
        }
        smile.Clear(false);
        smile.vertices=positions;
        smile.colors=Enumerable.Repeat(Color.white,positions.Length).ToArray();
        smile.uv=tex;
        smile.triangles=triangles.ToArray();
        smile.RecalculateNormals();
        for(int j=0;j<3;j++)
            Cyl("Twine",new(0,1.05f+.031f*j,-.02f),new(.738f,.011f,.545f),rope,figure,false,Quaternion.Euler(-2,0,j-1));
        foreach(int side in new[]{-1,1})
        {
            Trim(cross,dark,new(.49f*side,-.036f,0),new(.61f,.188f,.22f),-5*side);
            for(int j=0;j<9;j++)
                Beam(cross,rope,new(.73f*side,.02f,-.02f),new((.91f+.08f*Sin(j))*side,-.11f+.13f*Cos(j*2.7f),Sin(j*1.76f)*.1f),.012f);
            Beam(figure,dark,new(.196f*side,1.6f,-.196f),new(.014f*side,1.24f,-.237f),.055f);
        }
        for(int j=0;j<5;j++) Trim(figure,metal,new(.011f,.77f+.12f*j,-.265f),new(.032f,.037f,.031f));
        Trim(cross,blue,new(-.82f,-.21f,-.13f),new(.087f,.54f,.03f),-13);
        var post=sc.Find("ScarecrowAndCrow").gameObject.AddComponent<BoxCollider>();
        post.center=new(0,1,0); post.size=new(.45f,2,.34f);
        Batch(sc);
        var fences=Group("Hedgerows",env,Vector3.zero);
        Fence(fences,new(-3.2f,-22),new(-.8f,-5),6);
        Fence(fences,new(-.8f,-5),new(-2.2f,13),6);
        Fence(fences,new(4,-32),new(6.6f,-15),6);
        Fence(fences,new(6.6f,-15),new(12,-11),2);
        Fence(fences,new(7,-7),new(5,13.3f),8);
        Fence(fences,new(-4,14),new(-16,14),5);
        Fence(fences,new(-6,18),new(-6,24),3);
        Fence(fences,new(-19,22),new(-19,43),8);
        Fence(fences,new(-13,41),new(2,41),6);
        Fence(fences,new(-12,45),new(-1,45),4);
        Fence(fences,new(13,46.6f),new(13,56),4);
        Fence(fences,new(21,39),new(21,55),6);
        Fence(fences,new(13,56),new(21,55),3);
        Fence(fences,new(24,-33),new(24,25),20);
        Fence(fences,new(24,33),new(24,60),9);
        // Страховка за берегом и частоколом, а не поперёк игрового маршрута.
        Fence(fences,new(-24,-34),new(-24,61),32);
        Fence(fences,new(-24,61),new(24,60),16);
        // С юга к полю теперь примыкает дорога, а не поперечная ограда.
    }
}
