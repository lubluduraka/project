using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;

public static partial class Chapter01Builder
{
    // Сечение в XY, длина по Z. Крайние кольца образуют фаску на торцах.
    static void Moulding(Transform parent, Material material, Vector3 center, Vector3 size,
        float radius, Vector3 rotation, int plank = -1, float bow = 0)
    {
        var part=Group("Moulding",parent,center);
        part.localRotation=Quaternion.Euler(rotation);
        part.gameObject.AddComponent<MeshFilter>().sharedMesh=RoundedTimber(size, radius, plank, bow);
        part.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;
    }

    static Mesh RoundedTimber(Vector3 size, float radius, int plank = -1, float bow = 0)
    {
        var vertices = new List<Vector3>();
        var uv = new List<Vector2>();
        var triangles = new List<int>();
        float w=size.x*.5f, h=size.y*.5f, l=size.z*.5f;
        float r=Min(radius,Min(w,h)*.98f), bevel=Min(r*.46f,l*.4f);
        const int count=16;
        for(int ring=0;ring<5;ring++)
        {
            float end=ring==0 || ring==4 ? bevel : 0;
            float z=ring switch {0=>-l,1=>-l+bevel,2=>0,3=>l-bevel,_=>l};
            for(int j=0;j<count;j++)
            {
                float angle=(j/4+j%4/3f)*PI*.5f;
                float x=(j<4 || j>=12 ? w-r : r-w)+(r-end)*Cos(angle);
                float y=(j<8 ? h-r : r-h)+(r-end)*Sin(angle);
                vertices.Add(new(x,y+(ring==2?bow:0),z));
                // На рейках выбираем одну доску из атласа, не печатаем стык поперёк дерева.
                float across=(h>w ? y/h : x/w)*.5f+.5f;
                uv.Add(plank<0 ? new Vector2(x,z) : new Vector2(.5f+z*.39f+plank*.177f,(.065f+(plank%6)/6f)+across*.12f));
                if(ring==0) continue;
                int a=(ring-1)*count+j,b=(ring-1)*count+(j+1)%count;
                triangles.AddRange(new[]{a,b,b+count,a,b+count,a+count});
            }
        }
        for(int j=1;j<count-1;j++)
        {
            int k=count*4;
            triangles.AddRange(new[]{0,j+1,j,k,k+j,k+j+1});
        }
        var mesh=new Mesh();
        mesh.SetVertices(vertices);
        mesh.SetUVs(0,uv);
        mesh.SetTriangles(triangles,0);
        mesh.RecalculateNormals();
        return mesh;
    }

    static void ShapeStop(Transform stop)
    {
        // Сохраняем исходные коллайдеры, свет и взаимодействия.
        foreach(var r in stop.GetComponentsInChildren<MeshRenderer>())
        {
            Vector3 p=r.transform.localPosition;
            if(r.name is "Shelter_Slab" or "Shelter_Back" or "Shelter_SideN" or "Shelter_Roof" or "Shelter_Bench"
                or "Support" or "Stop_Lamp" or "Alice_Envelope" or "BusShelterTrim_Veil_Wood" or "BusShelterTrim_Veil_Boards"
                or "BusShelterTrim_Veil_Crow" or "BusShelterTrim_Veil_Paper" or "BusShelterTrim_Veil_Enamel" || (r.name=="Trim" && r.transform.parent==stop &&
                (Abs(p.x+2.97f)<.001f || Abs(p.x+3.62f)<.001f || Abs(p.x+3.2f)<.001f || Abs(p.x+2.3f)<.001f || Abs(p.x+2.56f)<.001f || Abs(p.x+1.29f)<.001f)))
                r.enabled=false;
        }
        var t=Group("StopJoinery",stop,Vector3.zero);
        Material StopMat(string name) => AssetDatabase.LoadAssetAtPath<Material>(StopDir+"Stop"+name+".mat");
        Material Common(string name) => AssetDatabase.LoadAssetAtPath<Material>(matDir+"/Veil_"+name+".mat");
        var iron=StopMat("Iron"); var wall=StopMat("Wall"); var enamel=Common("Enamel");
        var slats=new Material(StopMat("Seat"));
        slats.SetFloat("_Tiles",0);
        slats=Bake(slats,StopDir+"StopSlats.mat");
        var rng=new System.Random(481);
        float Vary(float amount) => ((float)rng.NextDouble()*2-1)*amount;
        Moulding(t,StopMat("Slab"),new(-2.6f,.032f,1.5f),new(2.62f,.136f,3.83f),.032f,Vector3.zero);
        // Вертикальная обшивка, с небольшим короблением и разной высотой нижних торцов.
        for(int side=0;side<2;side++)
        {
            int n=side==0?19:13;
            float pitch=(side==0?3.4f:2.33f)/n;
            for(int i=0;i<n;i++)
            {
                float x=side==0?-3.8f:-3.73f+(i+.5f)*pitch;
                float z=side==0?-.2f+(i+.5f)*pitch:3.15f;
                float top=2.39f-(x+2.55f)*.0875f, bottom=.105f+Abs(Vary(.025f));
                Moulding(t,wall,new(x,(top+bottom)*.5f,z),new(pitch-.003f,.126f+Vary(.012f),top-bottom),.009f,
                    new(-90,(side==0?90:0)+Vary(1.3f),0),-1,Vary(.014f));
            }
        }
        // Прогиб сиденья, закруглённая передняя кромка и наклон спинки.
        for(int i=0;i<5;i++)
            Moulding(t,slats,new(-2.971f-i*.116f,.525f-.015f*Sin(i*PI*.25f),1.5f+Vary(.006f)),
                new(.108f,.068f,2.4f+Vary(.014f)),.016f,new(0,0,i==0?-7:Vary(1)),i,Vary(.004f));
        for(int i=0;i<4;i++)
            Moulding(t,slats,new(-3.48f-.024f*i,.637f+i*.119f,1.5f),new(.056f,.108f,2.38f+Vary(.025f)),.014f,new(0,0,11),i+2,Vary(.006f));
        foreach(float z in new[]{.5f,2.43f})
        {
            Moulding(t,iron,new(-3.22f,.451f,z),new(.58f,.068f,.067f),.021f,Vector3.zero);
            Moulding(t,iron,new(-3.22f,.134f,z),new(.52f,.064f,.118f),.024f,Vector3.zero);
            foreach(float sign in new[]{-1f,1f})
                Moulding(t,iron,new(-3.22f+.151f*sign,.293f,z),new(.082f,.33f,.068f),.027f,new(0,0,sign*17));
            Moulding(t,iron,new(-3.569f,.747f,z),new(.046f,.634f,.06f),.016f,new(0,0,11));
            foreach(float x in new[]{-2.971f,-3.087f,-3.203f,-3.319f,-3.435f})
                Cyl("Bolt",new(x,.561f-.015f*Sin((-2.971f-x)/.116f*PI*.25f),z),new(.019f,.003f,.019f),iron,t);
        }
        foreach(float z in new[]{.02f,2.95f})
        {
            Turn(t,iron,new(-1.48f,0,z),new(.114f,.127f),new(.114f,.18f),new(.096f,.2f),new(.088f,.32f),new(.086f,.34f),new(.06f,.363f),new(.058f,1.92f),new(.082f,1.95f),new(.082f,2.03f),new(.06f,2.05f),new(.06f,2.28f));
            // Подкос с выгнутым внутренним ребром.
            for(int i=0;i<7;i++)
            {
                float a=i*PI/14,b=(i+1)*PI/14;
                Vector3 Arc(float u)=>new(-2.1f+.62f*Cos(u),1.73f+.58f*Sin(u),z);
                Beam(t,iron,Arc(a),Arc(b),.036f);
            }
        }
        // Отдельные листы с закатанным краем и рёбрами вдоль ската.
        for(int i=0;i<8;i++)
        {
            float z=-.285f+i*.51f;
            Moulding(t,iron,new(-2.55f,2.453f,z),new(2.99f,.072f,.516f),.018f,new(0,0,-5),-1,Vary(.012f));
            Moulding(t,iron,new(-2.55f,2.508f,z-.252f),new(2.99f,.067f,.038f),.017f,new(0,0,-5));
        }
        Moulding(t,wall,new(-2.55f,2.383f,-.5f),new(2.94f,.147f,.105f),.018f,new(0,0,-5));
        Moulding(t,iron,new(-1.29f,2.49f,-.617f),new(1.33f,.407f,.07f),.087f,Vector3.zero);
        Moulding(t,enamel,new(-1.29f,2.49f,-.658f),new(1.276f,.354f,.017f),.066f,Vector3.zero);
        // Рамка маршрутной схемы, шестёрка круглых эмалевых отметок поверх старой линии.
        Moulding(t,iron,new(-3.592f,1.62f,1.54f),new(1.425f,.665f,.061f),.048f,new(0,90,0));
        Moulding(t,enamel,new(-3.563f,1.62f,1.54f),new(1.36f,.59f,.014f),.042f,new(0,90,0));
        for(int i=0;i<6;i++)
            Cyl("RoutePin",new(-3.549f,1.62f+Sin(i*2.15f)*.1f,1+i*.21f),new(.058f,.009f,.058f),Common("Paper"),t,false,Quaternion.Euler(0,0,90));
        // Эмалированный плафон, патрон и матовый стеклянный рассеиватель.
        var lamp=new Vector3(-2.68f,2.135f,.78f);
        stop.Find("Stop_Lamp").localPosition=lamp-Vector3.up*.053f;
        Turn(t,iron,lamp,new(.208f,0),new(.218f,.012f),new(.21f,.028f),new(.137f,.071f),new(.095f,.115f),new(.054f,.123f),new(.048f,.26f));
        Turn(t,Common("LampGlow"),lamp,new(.001f,-.088f),new(.052f,-.073f),new(.085f,-.042f),new(.094f,-.002f),new(.089f,.042f));
        // Кромка плафона видна и снизу.
        Turn(t,iron,lamp,new(.05f,.10f),new(.119f,.058f),new(.208f,0));
        ShopSign(Group("StopName",t,new(-1.29f,0,0)),"VillageName",2.49f,-.672f,1.22f,.312f);
        var note=Group("Fold",t,new(-3.066f,.56f,1.7f),-8);
        var paperMat=Common("Paper");
        Moulding(note,paperMat,Vector3.zero,new(.201f,.008f,.292f),.003f,Vector3.zero);
        var flap=new Mesh {
            vertices=new Vector3[]{new(-.1f,.0045f,-.145f),new(-.1f,.0045f,.145f),new(.024f,.008f,0)},
            uv=new Vector2[]{new(0,0),new(0,1),new(1,.5f)},triangles=new[]{0,1,2}
        };
        flap.RecalculateNormals();
        var fold=Group("Flap",note,Vector3.zero);
        fold.gameObject.AddComponent<MeshFilter>().sharedMesh=flap;
        fold.gameObject.AddComponent<MeshRenderer>().sharedMaterial=paperMat;
        var wax=Common("Oxide");
        foreach(float z in new[]{-.145f,.145f})
            Beam(note,iron,new(-.099f,.005f,z),new(.024f,.008f,0),.0018f);
        Turn(note,wax,new(.017f,.007f,0),new(.021f,0),new(.019f,.004f),new(.016f,.005f),new(.014f,.003f),new(.0001f,.003f));
        Batch(t);
    }
}
