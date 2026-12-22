using UnityEngine;
using R = RuralRoadBlockoutPreview;
using static UnityEngine.Mathf;

public static partial class Chapter01Builder
{
    static void Window(Transform root,Vector3 pos,float yaw,Material pane,float w=1.28f,float h=1.52f)
    {
        var t=Group("Sash",root,pos,yaw);
        Trim(t,pane,Vector3.zero,new(w,h,.06f));
        for(int i=-1;i<=1;i++)
        {
            Trim(t,dark,new(i*w/2,0,-.055f),new(i==0?.045f:.09f,h+.1f,.075f));
            Trim(t,wood,new(0,i*h/2,-.057f),new(w+.09f,i==0?.045f:.09f,.07f));
        }
        Trim(t,boards,new(0,h/2+.065f,-.108f),new(w+.29f,.138f,.216f));
        for(int j=-1;j<=1;j+=2) Trim(t,bark,new(0,j*h*.25f,-.058f),new(w,.024f,.051f));
        Trim(t,boards,new(0,-h/2,-.13f),new(w+.24f,.1f,.26f));
    }

    static void PitchRoof(Transform root,float w,float depth,float y,float rise,Material end)
    {
        float half=depth*.5f, slope=Atan2(rise,half)*Rad2Deg;
        float len=Sqrt(half*half+rise*rise);
        for(int i=-1;i<=1;i+=2)
        {
            R.AddGableWallX("Gable",root,i*w/2,depth,y,rise,i,end);
            Trim(root,roof,new(0,y+rise*.5f,i*half*.5f),new(w+.68f,.18f,len+.52f),0,i*slope);
            Trim(root,dark,new(0,y-.12f,i*(half+.18f)),new(w+.7f,.22f,.13f));
        }
        Trim(root,dark,new(0,y+rise+.09f,0),new(w+.66f,.15f,.21f));
    }

    static void Caption(Transform parent,string label,Vector3 pos,float size)
    {
        var text=Group(label,parent,pos).gameObject.AddComponent<TextMesh>();
        text.anchor=TextAnchor.MiddleCenter;
        text.alignment=TextAlignment.Center;
        text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.GetComponent<Renderer>().sharedMaterial=text.font.material;
        text.fontSize=48;
        text.characterSize=size*.2f;
        text.color=Hex("#D4C9A9");
        text.text=label;
    }

    static void Waypost(Transform parent,Vector3 pos,float yaw,string line,string second)
    {
        var t=Group("Waypost",parent,pos,yaw);
        Box("Post",new(0,1.17f,0),new(.15f,2.38f,.16f),dark,t);
        Trim(t,sign,new(0,2,-.12f),new(1.95f,.48f,.1f),-1);
        Trim(t,bark,new(0,1.46f,-.12f),new(1.78f,.36f,.11f),2);
        Caption(t,line,new(0,2,-.181f),.29f);
        Caption(t,second,new(0,1.46f,-.185f),.205f);
    }

    static void DetailStop(Transform t)
    {
        ShelterDetails(t);
        foreach(float z in new[]{.02f,2.95f})
        {
            Box("Support",new(-1.48f,1.23f,z),new(.11f,2.42f,.11f),metal,t);
            Trim(t,metal,new(-3.2f,.27f,z*.66f+.48f),new(.38f,.41f,.09f));
        }
        Trim(t,boards,new(-3.62f,.76f,1.5f),new(.09f,.4f,2.4f));
        Trim(t,metal,new(-2.56f,2.42f,-.54f),new(3.06f,.23f,.13f),-5);
        Trim(t,dark,new(-2.6f,2.31f,3.09f),new(2.5f,.28f,.2f));
        Trim(t,ink,new(-2.3f,2.34f,1.5f),new(.68f,.12f,.4f));
        Trim(t,bulb,new(-2.3f,2.24f,1.5f),new(.53f,.09f,.25f));
        Trim(t,sign,new(-1.29f,2.49f,-.62f),new(1.3f,.39f,.08f));
        Caption(t,"В Е Й Л",new(-1.29f,2.49f,-.671f),.31f);
        Trim(t,paper,new(-2.72f,1.41f,3.06f),new(.74f,.85f,.045f));
        for(int i=0;i<9;i++) Trim(t,i==0?rust:metal,new(-2.72f,1.76f-i*.078f,3.03f),new(.58f,i==0?.078f:.016f,.01f));
        var p=new Vector3(BusSignX,3.03f,3.8f);
        Cyl("BusStop",p,new(.83f,.05f,.83f),rust,t,false,Quaternion.Euler(90,0,0));
        Trim(t,paper,p+new Vector3(0,0,-.064f),new(.54f,.31f,.04f));
        for(int i=-1;i<=1;i++) Trim(t,glass,p+new Vector3(i*.17f,.042f,-.089f),new(.13f,.13f,.02f));
        foreach(float x in new[]{-.16f,.16f}) Cyl("Wheel",p+new Vector3(x,-.15f,-.09f),new(.12f,.015f,.12f),ink,t,false,Quaternion.Euler(90,0,0));
        Trim(t,rust,new(-2.97f,.604f,1.75f),new(.054f,.006f,.049f));
    }

    static void DetailShed(Transform t)
    {
        Trim(t,dark,new(-14.57f,2.64f,21),new(.23f,.23f,3.61f));
        for(int row=0;row<5;row++) for(int i=0;i<7-row/2;i++)
        {
            var p=new Vector3(-13.71f,.21f+row*.18f,21.04f+i*.21f+row*.04f);
            var rot=Quaternion.Euler(0,0,90);
            Cyl("Log",p,new(.203f,.63f,.203f),bark,t,false,rot);
            Cyl("End",p+Vector3.right*.64f,new(.167f,.013f,.167f),rope,t,false,rot);
        }
        Box("Woodpile",new(-13.7f,.53f,21.64f),new(1.29f,.95f,1.46f),dark,t).GetComponent<Renderer>().enabled=false;
        foreach(float z in new[]{19.35f,22.64f})
        {
            Trim(t,dark,new(-10.31f,1.25f,z),new(.24f,2.5f,.24f));
            Beam(t,dark,new(-14.35f,.2f,z),new(-10.42f,2.35f,z),.14f);
        }
        Trim(t,plaster,new(-14.43f,1.15f,20.52f),new(.09f,1.54f,.29f));
        for(int i=0;i<15;i++) Trim(t,dark,new(-14.37f,.49f+i*.09f,20.49f),new(.036f,.019f,i%5==0?.24f:.12f));
        Trim(t,rust,new(-9.85f,1.22f,18.19f),new(.06f,.08f,.48f),8);
        for(int i=0;i<2;i++) Trim(t,paper,new(-9.825f,1.134f,18.11f+i*.11f),new(.03f,.075f,.012f),12);
    }

    static void Church(Transform env)
    {
        var t=Group("03_Chapel_Landmark",env,new(-11.5f,0,35.5f));
        Box("Nave",new(0,2.75f,0),new(7.5f,5.5f,9.5f),plaster,t);
        PitchRoof(t,7.5f,9.5f,5.5f,3.35f,boards);
        for(int i=-1;i<=1;i++) Window(t,new(3.78f,3.2f,i*2.9f),-90,glass,1.05f,2.9f);
        for(int i=-1;i<=1;i+=2) Window(t,new(i*2.6f,3,-4.78f),0,glass,1.02f,2.62f);
        Box("Belfry",new(0,5.77f,-4.56f),new(3.07f,11.54f,3.02f),boards,t);
        Trim(t,dark,new(0,1.65f,-6.12f),new(2,3.3f,.21f));
        Trim(t,metal,new(0,1.65f,-6.24f),new(.06f,3.3f,.08f));
        for(int j=0;j<4;j++)
        {
            var face=Group("Dial",t,new(0,8.35f,-4.56f),j*90);
            Cyl("Rim",new(0,0,-1.56f),new(2.21f,.09f,2.21f),dark,face,false,Quaternion.Euler(90,0,0));
            Cyl("Clock",new(0,0,-1.67f),new(1.95f,.04f,1.95f),paper,face,false,Quaternion.Euler(90,0,0));
            for(int i=0;i<12;i++) Trim(face,ink,new(.81f*Sin(i*PI/6),.81f*Cos(i*PI/6),-1.72f),new(.064f,.21f,.05f),-i*30);
            Beam(face,ink,new(0,0,-1.76f),new(-.44f,.24f,-1.76f),.1f);
            Beam(face,ink,new(0,0,-1.76f),new(.6f,.37f,-1.76f),.08f);
            Trim(face,glass,new(0,2.16f,-1.55f),new(1.54f,1.32f,.1f));
            for(int k=0;k<5;k++) Trim(face,dark,new(0,1.65f+k*.25f,-1.63f),new(1.53f,.084f,.12f));
        }
        Trim(t,roof,new(0,11.52f,-4.56f),new(3.63f,.28f,3.63f));
        var mesh=new Mesh { vertices=new Vector3[]{new(-1.8f,0,-1.8f),new(1.8f,0,-1.8f),new(1.8f,0,1.8f),new(-1.8f,0,1.8f),new(0,5.2f,0)},triangles=new[]{0,4,1,1,4,2,2,4,3,3,4,0} };
        mesh.RecalculateNormals();
        var spire=Group("Spire",t,new(0,11.57f,-4.56f));
        spire.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        spire.gameObject.AddComponent<MeshRenderer>().sharedMaterial=roof;
        Trim(t,ink,new(0,16.9f,-4.56f),new(.11f,2,.11f));
        Trim(t,ink,new(0,17.4f,-4.56f),new(1,.11f,.11f));
        foreach(int i in new[]{-1,1})
        {
            Trim(t,stone,new(1.2f*i,1.82f,-6.17f),new(.3f,3.64f,.39f));
            Trim(t,wood,new(i*.51f,1.91f,-6.24f),new(.73f,2.1f,.07f));
            Trim(t,brass,new(i*.17f,1.41f,-6.31f),new(.044f,.37f,.096f));
            Trim(t,stone,new(3.76f,2.39f,1.47f*i),new(.43f,4.78f,.36f));
            Trim(t,stone,new(3.76f,4.81f,1.47f*i),new(.56f,.18f,.52f));
            for(int j=0;j<3;j++) Trim(t,metal,new(i*.63f,.58f+1.11f*j,-6.31f),new(.72f,.06f,.025f));
        }
        Trim(t,stone,new(0,3.55f,-6.2f),new(3.08f,.22f,.46f));
        for(int i=0;i<3;i++) Trim(t,stone,new(0,6.65f+i*2.59f,-4.56f),new(3.42f,.17f,3.42f));
        Batch(t);
    }

    static void Cottage(Transform root,Vector3 pos,float yaw,float h,Material siding)
    {
        var t=Group("Cottage",root,pos,yaw);
        Box("Facade",new(0,h/2-.2f,0),new(7,h+.4f,6),siding,t);
        PitchRoof(t,7,6,h,2.54f,siding);
        Trim(t,stone,new(0,.24f,0),new(7.14f,.48f,6.13f));
        foreach(int side in new[]{-1,1}) {
            Trim(t,bark,new(side*3.47f,h/2,-3.02f),new(.16f,h,.17f));
            Beam(t,dark,new(side*.93f,1.83f,-3.07f),new(side*.93f,2.34f,-4.19f),.1f);
        }
        Trim(t,metal,new(0,h-.19f,-3.29f),new(7.71f,.096f,.12f));
        Trim(t,metal,new(-3.41f,h*.48f,-3.29f),new(.082f,h-.12f,.1f));
        Trim(t,stone,new(2.3f,h+1.6f,.85f),new(.76f,3.7f,.8f));
        Trim(t,dark,new(0,1.2f,-3.04f),new(1.34f,2.4f,.12f));
        Trim(t,roof,new(0,2.52f,-3.6f),new(2.4f,.16f,1.5f),0,-12);
        for(int i=-1;i<=1;i+=2)
        {
            Window(t,new(i*2.1f,1.72f,-3.04f),0,glass);
            Window(t,new(i*3.54f,1.72f,0),-i*90,glass);
            Window(t,new(i*3.54f,h+.78f,0),-i*90,glass,.8f,.95f);
            if(h>5) Window(t,new(i*2.1f,4.52f,-3.04f),0,glass);
        }
    }

    static void BuildVillage(Transform env)
    {
        Waypost(env,new(-1,0,12.5f),-12,"В Е Й Л","ПЛОЩАДЬ  ↑");
        Waypost(env,new(12,0,31),38,"ПОЧТА  →","ШКОЛА  →");
        Church(env);
        SquareDetails(env);
        var row=Group("Village",env,Vector3.zero);
        Cottage(row,new(-15,0,7),-24,4.2f,boards);
        Cottage(row,new(-21,0,50),-38,5.8f,plaster);
        Cottage(row,new(-8,0,52),-12,3.6f,boards);
        Cottage(row,new(13,0,21),148,3.8f,boards);
        Cottage(row,new(18,0,35),76,5.84f,plaster);
        Cottage(row,new(21,0,17),30,4.1f,boards);
        Cottage(row,new(5,0,66),4,5.6f,plaster);
        Cottage(row,new(18,0,64),35,4,boards);
        Batch(row);
        var post=Group("PostOffice",env,new(14.98f,2.97f,34.19f),76);
        Trim(post,sign,Vector3.zero,new(2.54f,.51f,.11f));
        Caption(post,"П О Ч Т А",new(0,0,-.07f),.34f);
        for(int i=0;i<2;i++)
        {
            var bench=Group("Bench",env,new(i==0?-5:10,0,36),i==0?-75:65);
            Box("Seat",new(0,.52f,0),new(2.44f,.13f,.56f),wood,bench);
            Trim(bench,bark,new(0,.86f,.24f),new(2.44f,.44f,.08f),0,6);
            foreach(float x in new[]{-.95f,.95f}) Trim(bench,metal,new(x,.25f,0),new(.14f,.5f,.43f));
        }
    }
}
