using System;
using UnityEngine;
using UnityEditor;

public static partial class Chapter01Builder
{
    const string StopDir = AssetDir + "/Stop/";

    static Texture2D StopTexture(string file) => AssetDatabase.LoadAssetAtPath<Texture2D>(StopDir + file)
        ?? throw new InvalidOperationException("Не найдена текстура остановки: " + file);

    static Material StopFinish(string key, string file, string tint, float tiles, float relief, float sheen, float wear)
    {
        var m = new Material(Shader.Find("Stilstill/VeilMatte")) { mainTexture = StopTexture(file), color = Hex(tint) };
        m.SetFloat("_Tiles", tiles);
        m.SetFloat("_Weathering", wear);
        Finish(m, relief, sheen);
        return Bake(m, StopDir + key + ".mat");
    }

    static void DressStop(Transform stop, Material earth)
    {
        var wall = StopFinish("StopWall", "Wall.jpg", "#C2B6AB", .55f, .022f, .06f, 1);
        var seat = StopFinish("StopSeat", "Seat.jpg", "#AEA091", 1.15f, .009f, .15f, .4f);
        var back = StopFinish("StopBack", "Seat.jpg", "#988976", 1.15f, .009f, .11f, .4f);
        var iron = StopFinish("StopIron", "Iron.jpg", "#918887", 1.23f, .011f, .29f, .85f);
        var slab = StopFinish("StopSlab", "Slab.jpg", "#A4A5A6", .42f, .025f, .12f, .42f);
        var timetable = StopFinish("StopSchedule", "Schedule.png", "#C9C4BA", 0, .001f, .03f, 0);
        earth.EnableKeyword("VEIL_APPROACH");
        earth.SetTexture("_Track", StopTexture("Track.jpg"));
        earth.SetTexture("_Verge", StopTexture("Verge.jpg"));
        EditorUtility.SetDirty(earth);
        foreach (var r in stop.GetComponentsInChildren<MeshRenderer>())
        {
            switch (r.name)
            {
                case "Shelter_Slab": r.sharedMaterial = slab; break;
                case "Shelter_Back": case "Shelter_SideN": r.sharedMaterial = wall; break;
                case "Shelter_Bench":
                    r.sharedMaterial = seat;
                    r.transform.localScale = new(2.4f,.08f,.55f);
                    r.transform.localRotation = Quaternion.Euler(0,90,0);
                    break;
                case "BusShelterTrim_Veil_Wood": r.sharedMaterial = back; break;
                case "Trim" when Mathf.Abs(r.transform.localPosition.x+2.72f)<.001f && r.transform.parent==stop:
                    r.sharedMaterial = iron;
                    break;
                case "Support": case "BusSign_Post": case "BusShelterTrim_Veil_Metal": r.sharedMaterial = iron; break;
            }
        }
        var trim = Group("StopWear",stop,Vector3.zero);
        // Водосток и стальные подпятники. Высота настила — 10 см над землёй.
        Trim(trim,iron,new(-1.138f,2.29f,1.5f),new(.095f,.094f,4.04f));
        foreach (float z in new[]{.02f,2.95f})
        {
            Trim(trim,iron,new(-1.48f,.119f,z),new(.29f,.038f,.29f));
            foreach(float x in new[]{-1.59f,-1.37f})
                foreach(float off in new[]{-.11f,.11f}) Cyl("Anchor",new(x,.15f,z+off),new(.037f,.014f,.037f),iron,trim);
        }
        for(int i=0;i<4;i++)
            Trim(trim,iron,new(-3.2f,.417f,.41f+i*.72f),new(.57f,.045f,.055f));
        // Бумага выступает перед старой подложкой. Нижний край отходит от стены.
        var sheet = new Mesh {
            vertices = new Vector3[]{ new(-3.083f,1.83f,3.015f),new(-2.357f,1.83f,3.015f),
                new(-3.083f,1.11f,3.014f),new(-2.357f,1.11f,3.014f),new(-3.083f,.995f,2.996f),new(-2.357f,1.01f,2.94f) },
            uv = new Vector2[]{new(0,1),new(1,1),new(0,.14f),new(1,.14f),new(0,0),new(1,0)},
            triangles = new[]{0,1,2,2,1,3,2,3,4,4,3,5}
        };
        sheet.RecalculateNormals();
        Surface("StopTimetable",stop,sheet,timetable);
        foreach(float x in new[]{-3.056f,-2.384f}) Cyl("Pin",new(x,1.8f,3.008f),new(.024f,.008f,.024f),iron,trim,false,Quaternion.Euler(90,0,0));
        var scrap=StopFinish("StopPaper","Slab.jpg","#E7D7B5",1,.002f,0,0);
        Trim(trim,scrap,new(-2.07f,1.48f,3.068f),new(.32f,.43f,.008f),-6);
        Trim(trim,scrap,new(-2.064f,1.226f,3.034f),new(.29f,.096f,.009f),-6,32);
        Trim(trim,iron,new(-2.08f,1.63f,3.056f),new(.245f,.047f,.012f),-6);
        Trim(trim,scrap,new(-2.29f,1.22f,3.05f),new(.18f,.24f,.008f),9);
        Trim(trim,scrap,new(-2.83f,.11f,.79f),new(.114f,.006f,.19f),4);
        var litter = new NatureMesh();
        var stones = new NatureMesh();
        var brown = Hex("#BC773A");
        var pale = Hex("#CCB88B");
        var rng = new System.Random(271);
        float Pick(float min,float max) => Mathf.Lerp(min,max,(float)rng.NextDouble());
        for(int i=0;i<85;i++)
        {
            float z=Pick(-.28f,3.01f);
            float x=i<40?Pick(-3.64f,-2.86f):Pick(-1.84f,-1.34f);
            float size=Pick(.064f,.14f);
            litter.Pebble(new(x,Pick(.104f,.109f),z),new(size*.28f,.008f,size*.61f),Pick(0,6.28f),Color.Lerp(brown,pale,Pick(0,.64f)));
        }
        for(int i=0;i<260;i++)
        {
            float z=Pick(-27,-10), x=Lane(z)+(i%2==0?1:-1)*Pick(1.48f,2.68f);
            if(z<-23.5f && x<-1.25f) continue;
            float size=Pick(.025f,.091f);
            stones.Pebble(new(x,Height(x,z)+.005f,z),new(size*.67f,size*.37f,size*.5f),Pick(0,6.28f),Color.white*Pick(.7f,1.3f));
        }
        var tufts = new NatureMesh();
        for(int i=0;i<165;i++)
        {
            float z=Pick(-28,-10);
            float x=Lane(z)+(i%2==0?1:-1)*Pick(1.76f,2.52f);
            if(z<-23.45f && x<-1.22f) continue;
            var p=new Vector3(x,Height(x,z)-.028f,z);
            float h=Pick(.11f,.29f), a=Pick(0,6.28f);
            for(int j=0;j<2;j++,a+=1.57f)
                tufts.Leaf(p,p+Vector3.up*h+Radial(a+1.57f)*.04f,Radial(a)*.19f,i%2,pale,h);
        }
        var straw=AssetDatabase.LoadAssetAtPath<Material>(matDir+"/Veil_Straw.mat");
        // Обочины у поля остаются в мировых координатах независимо от остановки.
        Surface("StopVerge",stop.parent,tufts.Finish(),straw);
        Surface("StopLeaves",stop,litter.Finish(),slab);
        Surface("StopGravel",stop.parent,stones.Finish(),slab);
        Batch(trim);
    }
}
