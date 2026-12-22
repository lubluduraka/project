using UnityEngine;
using static UnityEngine.Mathf;

public static partial class Chapter01Builder
{
    // Точёные предметы: радиус и высота каждого кольца задают профиль.
    static void Turn(Transform parent,Material material,Vector3 position,params Vector2[] profile)
    {
        const int steps=16;
        var points=new Vector3[steps*profile.Length];
        var uv=new Vector2[points.Length];
        var indices=new int[(profile.Length-1)*steps*6];
        for(int i=0;i<profile.Length;i++) for(int j=0;j<steps;j++)
        {
            int k=i*steps+j;
            points[k]=Radial(2*PI*j/steps)*profile[i].x+Vector3.up*profile[i].y;
            uv[k]=new(j/(float)steps,i/(float)(profile.Length-1));
            if(i==0) continue;
            int next=i*steps+(j+1)%steps;
            int start=(k-steps)*6;
            indices[start]=k-steps; indices[start+1]=k; indices[start+2]=next;
            indices[start+3]=k-steps; indices[start+4]=next; indices[start+5]=next-steps;
        }
        var mesh=new Mesh { vertices=points,uv=uv,triangles=indices };
        mesh.RecalculateNormals();
        var t=Group("Profile",parent,position);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;
    }

    static void Lantern(Transform parent,Vector3 pos,bool post)
    {
        var lamp=Group("Lantern",parent,pos);
        if(post)
        {
            Turn(lamp,metal,Vector3.zero,new(.22f,0),new(.22f,.18f),new(.14f,.29f),new(.12f,.71f),new(.073f,.83f),new(.05f,3.22f),new(.12f,3.28f));
            Cyl("Base",new(0,.39f,0),new(.24f,.39f,.24f),ink,lamp,false);
            Trim(lamp,metal,new(0,3.19f,0),new(.85f,.055f,.055f));
        }
        float y=post?3.27f:0;
        Turn(lamp,ink,new(0,y,0),new(.05f,-.08f),new(.17f,0),new(.165f,.04f),new(.12f,.045f));
        Turn(lamp,warmGlass,new(0,y,0),new(.11f,.04f),new(.165f,.39f));
        Turn(lamp,metal,new(0,y,0),new(.16f,.38f),new(.25f,.405f),new(.238f,.44f),new(.063f,.58f),new(.02f,.69f),new(0,.69f));
        for(int i=0;i<6;i++)
        {
            var d=Radial(i*PI/3);
            Beam(lamp,ink,d*.124f+Vector3.up*y,d*.18f+Vector3.up*(y+.41f),.018f);
        }
    }

    static void SquareDetails(Transform env)
    {
        var t=Group("TownSquare",env,Vector3.zero);
        foreach(Vector3 p in new Vector3[]{new(-6,.04f,28),new(11,.04f,28),new(-4,.04f,37.5f),new(10,.04f,37.5f)})
        {
            Lantern(t,p,true);
            var pole=Group("LampPost",env,p).gameObject.AddComponent<CapsuleCollider>();
            pole.center=Vector3.up*1.6f; pole.height=3.2f; pole.radius=.15f;
        }
        var board=Group("VillageNotices",t,new(-5,0,33),-62);
        foreach(int i in new[]{-1,1}) Trim(board,dark,new(i,1,0),new(.14f,2.25f,.17f));
        Trim(board,wood,new(0,1.42f,0),new(1.95f,1.13f,.13f));
        Trim(board,roof,new(0,2.15f,-.08f),new(2.51f,.11f,.83f),0,-14);
        for(int i=0;i<5;i++)
        {
            var poster=Group("Notice",board,new(-.72f+i*.348f,1.5f+.18f*Sin(4*i),-.078f));
            poster.localRotation=Quaternion.Euler(0,0,8*Cos(13*i));
            Trim(poster,i==2?rope:paper,Vector3.zero,new(.31f,.46f,.018f));
            Trim(poster,i%2==0?rust:sign,new(0,.136f,-.013f),new(.24f,.095f,.014f));
            for(int j=0;j<7;j++) Trim(poster,dark,new(-.013f,.04f-j*.031f,-.015f),new(.23f-.03f*(j%3),.007f,.01f));
        }
        var collision=board.gameObject.AddComponent<BoxCollider>();
        collision.center=Vector3.up;
        collision.size=new(2.12f,2.12f,.14f);
        // Невысокий каменный цоколь со стороны площади.
        for(int i=0;i<12;i++) Trim(t,stone,new(-7.59f,.27f,31.25f+i*.78f),new(.4f,.55f,.76f));
        for(int j=0;j<3;j++)
        {
            var p=new Vector3(-6.3f+j*.52f,.048f,38.5f+Sin(j)*.42f);
            Barrel(t,p);
        }
        Batch(t);
    }

    static void Barrel(Transform root,Vector3 p)
    {
        Turn(root,wood,p,new(.218f,0),new(.268f,.37f),new(.233f,.71f),new(0,.715f));
        foreach(float y in new[]{.08f,.32f,.63f})
        {
            float w=y==.32f?.274f:.251f;
            Turn(root,metal,p,new(w,y),new(w,y+.043f));
        }
    }

    static void ShelterDetails(Transform stop)
    {
        var t=Group("BusShelterTrim",stop,Vector3.zero);
        for(int i=0;i<2;i++)
        {
            float z=i==0?.02f:2.95f;
            Trim(t,ink,new(-1.48f,.25f,z),new(.174f,.32f,.174f));
            Trim(t,metal,new(-1.48f,1.98f,z),new(.16f,.19f,.17f));
            Beam(t,metal,new(-1.48f,1.88f,z),new(-2,2.29f,z),.07f);
            Trim(t,boards,new(-3.65f,.92f,.63f+i*1.62f),new(.08f,.82f,.09f));
            Trim(t,metal,new(-1.29f,2.49f+(i==0?-.2f:.2f),-.65f),new(1.36f,.023f,.086f));
            foreach(float y in new[]{2.35f,2.62f})
                Cyl("Rivet",new(-1.9f+1.23f*i,y,-.68f),new(.036f,.012f,.036f),brass,t,false,Quaternion.Euler(90,0,0));
        }
        Trim(t,metal,new(-1.32f,2.47f,-.37f),new(.092f,.19f,.47f));
        Trim(t,dark,new(-3.65f,1.62f,1.54f),new(.09f,.69f,1.46f));
        Trim(t,sign,new(-3.59f,1.62f,1.54f),new(.05f,.59f,1.36f));
        for(int j=0;j<6;j++)
        {
            var spot=new Vector3(-3.555f,1.62f+Sin(j*2.15f)*.1f,1+j*.21f);
            Trim(t,paper,spot,new(.014f,.057f,.057f));
            if(j>0) Beam(t,rope,spot,new(-3.555f,1.62f+Sin((j-1)*2.15f)*.1f,1+(j-1)*.21f),.014f);
        }
        for(int j=0;j<3;j++) Trim(t,wood,new(-3.61f,.69f+j*.14f,1.54f),new(.09f,.12f,2.47f));
        for(int j=0;j<9;j++) Trim(t,metal,new(-2.51f,2.55f,-.41f+j*.48f),new(2.99f,.035f,.043f),-5);
        Trim(t,ink,new(-2.56f,2.33f,-.59f),new(3.12f,.042f,.048f),-5);
        Turn(t,metal,new(-3.23f,.08f,-.74f),new(.22f,0),new(.255f,.63f),new(.27f,.67f),new(.21f,.69f));
        Cyl("Bin",new(-3.23f,.687f,-.74f),new(.48f,.012f,.48f),ink,t);
        Batch(t);
    }

    static void PorchDetails(Transform shell)
    {
        // Мансардное окно выступает из ската, а не наклеено на кровлю.
        var attic=Group("Dormer",shell,new(0,4.27f,-2.36f),90);
        Trim(attic,boards,new(0,.69f,0),new(2.67f,1.38f,2.46f));
        PitchRoof(attic,2.67f,2.46f,1.37f,.91f,boards);
        Window(attic,new(1.38f,.76f,0),-90,glass,1.39f,1.02f);
        Trim(shell,stone,new(-3.8f,8.29f,2),new(.8f,1.14f,.8f));
        Trim(shell,dark,new(-3.8f,8.9f,2),new(1.11f,.16f,1.11f));
        foreach(int i in new[]{-1,1})
        {
            float x=i*6;
            Cyl("Gutter",new(x,1.57f,-5.51f),new(.092f,1.48f,.092f),metal,shell);
            for(int j=0;j<4;j++) Trim(shell,metal,new(x,.36f+j*.83f,-5.45f),new(.14f,.051f,.24f));
            Beam(shell,metal,new(x,.22f,-5.5f),new(x,.1f,-5.83f),.107f);
            Trim(shell,dark,new(i*2.36f,.31f,-6.69f),new(.34f,.45f,.34f));
            Trim(shell,wood,new(i*2.36f,2.42f,-6.69f),new(.37f,.19f,.37f));
            for(int j=0;j<2;j++)
            {
                float xx=i*4.12f+(j==0?-1.27f:1.27f);
                Trim(shell,sign,new(xx,1.8f,-5.34f),new(.51f,1.62f,.1f));
                for(int l=0;l<12;l++) Trim(shell,bark,new(xx,1.14f+l*.119f,-5.407f),new(.41f,.09f,.041f),0,-22);
                foreach(float y in new[]{1.14f,2.47f}) Trim(shell,metal,new(xx,y,-5.445f),new(.49f,.048f,.028f));
            }
        }
        Trim(shell,metal,new(0,3.1f,-5.53f),new(12.99f,.1f,.14f));
        Trim(shell,dark,new(1.17f,1.28f,-5.21f),new(1.02f,2.31f,.24f));
        Trim(shell,glass,new(1.15f,1.56f,-5.37f),new(.74f,1.42f,.09f));
        foreach(float y in new[]{1.26f,1.86f}) Trim(shell,wood,new(1.15f,y,-5.43f),new(.78f,.05f,.06f));
        Barrel(shell,new(-3.13f,0,-5.77f));
        Trim(shell,metal,new(-1.87f,1.94f,-5.38f),new(.14f,.079f,.46f));
        Lantern(shell,new(-1.87f,1.98f,-5.57f),false);
        Trim(shell,rug,new(-.37f,.134f,-5.79f),new(1.48f,.019f,.74f));
    }

    static void RoomDetails(Transform house)
    {
        var t=Group("Keepsakes",house,Vector3.zero);
        // Чайник, блюдца, полка для утвари, полотенце и стопка старых писем.
        var kettle=new Vector3(2.08f,.81f,47.26f);
        Turn(t,sign,kettle,new(.122f,0),new(.15f,.085f),new(.14f,.154f),new(.113f,.2f),new(0,.2f));
        Turn(t,metal,kettle,new(.115f,.2f),new(.072f,.219f),new(.031f,.22f),new(.027f,.26f),new(0,.26f));
        Beam(t,sign,kettle+new Vector3(.1f,.082f,0),kettle+new Vector3(.23f,.23f,0),.059f);
        Vector3 last=kettle+Vector3.left*.157f+Vector3.up*.132f;
        for(int i=1;i<=12;i++)
        {
            Vector3 next=kettle+new Vector3(-Cos(i*PI/12)*.157f,.132f+Sin(i*PI/12)*.22f,0);
            Beam(t,ink,last,next,.018f);
            last=next;
        }
        for(int j=0;j<3;j++)
            Turn(t,paper,new(2.51f,.804f+j*.019f,46.84f),new(.095f,0),new(.161f,.025f),new(.159f,.031f),new(.096f,.01f),new(0,.01f));
        Trim(t,wood,new(1.69f,1.82f,44.72f),new(2.05f,.065f,.33f));
        for(int j=0;j<6;j++)
        {
            float y=.17f+.039f*(j%3);
            Vector3 p=new(.94f+j*.264f,1.86f,44.73f);
            Turn(t,j%2==0?glass:sign,p,new(.079f,0),new(.084f,y),new(.048f,y+.043f),new(.048f,y+.09f),new(0,y+.09f));
            Cyl("Label",p+Vector3.up*.092f,new(.169f,.046f,.169f),j==1?rust:rope,t);
            Cyl("Lid",p+Vector3.up*(y+.09f),new(.113f,.023f,.113f),brass,t);
        }
        for(int j=0;j<2;j++) Trim(t,dark,new(1.1f+j*1.22f,1.63f,44.62f),new(.069f,.33f,.081f));
        Trim(t,metal,new(1.21f,1.27f,44.75f),new(.81f,.035f,.033f));
        Trim(t,quilt,new(1.13f,.995f,44.78f),new(.44f,.61f,.047f));
        for(int j=0;j<4;j++) Trim(t,paper,new(3.72f,1.07f+j*.014f,45.1f),new(.26f,.012f,.17f),j-2);
        for(int i=0;i<3;i++)
        {
            var p=new Vector3(9.14f,.816f+i*.051f,50.77f);
            Trim(t,i==2?sign:rust,p,new(.36f,.05f,.24f));
            Trim(t,paper,p+new Vector3(-.004f,.003f,-.012f),new(.34f,.031f,.231f));
        }
        for(int i=0;i<12;i++) Trim(t,ink,new(9.644f+i*.015f,1.025f,50.263f),new(.004f,i%3==0?.041f:.017f,.006f));
        Trim(t,rust,new(9.74f,1.025f,50.26f),new(.007f,.071f,.007f));
        foreach(int i in new[]{-1,1}) Trim(t,ink,new(9.6f+i*.19f,1.18f,50.44f),new(.024f,.11f,.041f));
        Trim(t,dark,new(9.6f,1.226f,50.44f),new(.41f,.04f,.04f));
        for(int i=0;i<6;i++) Trim(t,wood,new(8.33f+i*.22f,2,53.562f),new(.13f,.25f,.22f),i==0?-10:0);
        // Разные по высоте отметки на детской кровати и подвесной мобиль.
        for(int i=0;i<8;i++) Trim(t,wood,new(.705f+i*.17f,.557f,52.017f),new(.073f,.47f,.061f));
        Trim(t,wood,new(1.3f,.844f,52.013f),new(1.41f,.1f,.088f));
        var center=new Vector3(1.36f,2.39f,53.33f);
        Beam(t,rope,center,center+Vector3.up*.81f,.012f);
        for(int j=0;j<5;j++)
        {
            var p=center+Radial(2*PI*j/5)*.49f;
            Beam(t,wood,center,p,.025f);
            var bird=p-Vector3.up*(.19f+.18f*Sin(1.4f*j));
            Beam(t,rope,p,bird,.009f);
            foreach(int i in new[]{-1,1}) Trim(t,j%2==0?blue:paper,bird+new Vector3(i*.047f,0,0),new(.116f,.016f,.079f),i*29);
        }
        Batch(t);
    }
}
