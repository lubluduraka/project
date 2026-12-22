using UnityEngine;

public static partial class Chapter01Builder
{
    static void DetailHouse(Transform t)
    {
        var shell=Group("LindExterior",t,new(6,0,49.5f));
        PitchRoof(shell,12.4f,10.4f,3.36f,3.7f,boards);
        Trim(shell,stone,new(-3.8f,5.72f,2),new(.95f,4.2f,.95f));
        Trim(shell,bark,new(-3.8f,7.76f,2),new(1.09f,.21f,1.05f));
        for(int i=-1;i<=1;i+=2)
        {
            Trim(shell,boards,new(i*4,1.67f,-5.24f),new(4.41f,3.22f,.055f));
            Trim(shell,dark,new(i*6.1f,1.67f,-5.31f),new(.19f,3.25f,.19f));
            Trim(shell,stone,new(i*4,.27f,-5.29f),new(4.38f,.54f,.19f));
            Window(shell,new(i*4.12f,1.79f,-5.31f),0,i==1?warmGlass:glass,1.82f);
            Window(shell,new(i*6.24f,4.67f,0),-i*90,glass,1.28f,1.41f);
            foreach(float z in new[]{-2.55f,2.6f}) Window(shell,new(i*6.24f,1.82f,z),-i*90,glass,1.62f);
            Trim(shell,wood,new(i*2.35f,1.38f,-6.69f),new(.21f,2.82f,.21f));
            Beam(shell,dark,new(i*2.35f,2,-6.69f),new(i*1.73f,2.62f,-6.69f),.13f);
            Trim(shell,dark,new(i*1.72f,1.27f,-5.13f),new(.19f,2.54f,.42f));
            Trim(shell,dark,new(i*2.32f,.92f,-6),new(.16f,.14f,1.67f));
            for(int j=0;j<5;j++) Trim(shell,wood,new(i*2.32f,.5f,-5.39f-j*.28f),new(.085f,.86f,.085f));
        }
        Trim(shell,roof,new(0,2.93f,-6.03f),new(5.47f,.2f,2.3f),0,-13);
        Trim(shell,dark,new(0,2.6f,-6.8f),new(5.35f,.2f,.2f));
        Trim(shell,ink,new(-1.3f,2.49f,-5.41f),new(.46f,.1f,.42f));
        Trim(shell,dark,new(0,2.42f,-5.16f),new(3.63f,.19f,.44f));
        var door=Group("OpenDoor",shell,new(.61f,1.29f,-5.36f),-95);
        Box("Door",new(-.72f,0,0),new(1.44f,2.29f,.13f),wood,door);
        for(int i=0;i<2;i++) Trim(door,dark,new(-.72f,0,i==0?-.078f:.078f),new(1.27f,2.07f,.033f));
        Trim(door,brass,new(-1.29f,-.15f,-.14f),new(.12f,.1f,.19f));
        PorchDetails(shell);
        Batch(shell);
        for(int i=-1;i<=1;i+=2)
        {
            Trim(t,dark,new(6+i*5.94f,.31f,49.5f),new(.1f,.31f,10));
            Trim(t,dark,new(6+i*4,.31f,44.57f),new(4.41f,.31f,.09f));
        }
        Trim(t,dark,new(6,.31f,54.43f),new(12,.31f,.09f));
        Trim(t,wallpaper,new(3.23f,1.68f,54.44f),new(6.32f,3.04f,.05f));
        Window(t,new(1.53f,1.92f,54.38f),0,glass,1.12f,1.25f);
        Trim(t,wallpaper,new(.06f,1.68f,52.18f),new(.04f,3.04f,4.51f));
        Trim(t,dark,new(3.23f,.27f,54.37f),new(6.31f,.24f,.1f));
        Trim(t,dark,new(3.23f,3.06f,54.37f),new(6.31f,.18f,.1f));
        foreach(float z in new[]{47.05f,52.1f})
        {
            Window(t,new(.12f,1.84f,z),-90,window,1.66f,1.68f);
            Trim(t,bark,new(.29f,2.81f,z),new(.09f,.085f,2.55f));
            foreach(float side in new[]{-.89f,.89f}) Trim(t,fabric,new(.3f,1.84f,z+side),new(.13f,1.96f,.55f));
        }
        Window(t,new(11.9f,1.81f,50.7f),90,window,2.3f);
        Window(t,new(10.9f,1.93f,54.34f),0,window,1.2f,1.46f);
        for(int j=0;j<6;j++) Trim(t,dark,new(6,3.13f,45.1f+j*1.72f),new(12,.17f,.17f));
        Trim(t,wood,new(5.38f,2.86f,49.8f),new(2.07f,.71f,.24f));
        Trim(t,wood,new(6.5f,2.86f,48.5f),new(.21f,.71f,2.26f));
    }

    static void Pendant(Transform root,string lamp,Vector3 p)
    {
        root.Find(lamp).localPosition=p;
        root.Find(lamp).GetComponent<Renderer>().enabled=false;
        var shade=Group(lamp+"Shade",root,p);
        var light=root.Find(lamp).GetComponent<Light>();
        light.renderMode=LightRenderMode.ForcePixel;
        light.range=5.8f;
        light.intensity=1.64f;
        Trim(root,ink,new(p.x,2.92f,p.z),new(.034f,.61f,.034f));
        Turn(shade,brass,Vector3.zero,new(.334f,.082f),new(.34f,.106f),new(.21f,.164f),new(.083f,.26f),new(.074f,.32f),new(0,.32f));
        Turn(shade,bulb,Vector3.zero,new(0,-.071f),new(.067f,-.05f),new(.105f,.006f),new(.094f,.069f),new(.053f,.118f));
        Turn(shade,paper,Vector3.zero,new(.051f,.195f),new(.326f,.081f));
        Batch(shade);
    }

    static void Legs(Transform t,float x,float z,float w,float d,float height=.56f)
    {
        for(int i=-1;i<=1;i+=2) for(int j=-1;j<=1;j+=2)
            Trim(t,dark,new(x+i*w,.16f+height/2,z+j*d),new(.085f,height,.085f));
    }

    static void Seat(Transform parent,Vector3 pos,float yaw)
    {
        var t=Group("Chair",parent,pos,yaw);
        Legs(t,0,0,.2f,.21f,.42f);
        Box("Seat",new(0,.61f,0),new(.52f,.09f,.51f),wood,t);
        for(int i=-1;i<=1;i+=2) Trim(t,dark,new(i*.21f,.91f,.19f),new(.063f,.72f,.06f));
        Trim(t,wood,new(0,1.13f,.19f),new(.48f,.25f,.07f));
    }

    static void Furnish(Transform t,Transform cab,Transform drawer,GameObject mugs,GameObject radio,GameObject drawing,GameObject battery)
    {
        RoomDetails(t);
        Pendant(t,"Nursery_Lamp",new(3,2.58f,52.3f));
        Pendant(t,"Living_Lamp",new(9.4f,2.56f,49));
        var kitchen=Trim(t,bulb,new(2.6f,2.55f,47.1f),new(.23f,.13f,.23f),name:"KitchenLamp").AddComponent<Light>();
        kitchen.type=LightType.Point; kitchen.color=Hex("#FFDFB1");
        Pendant(t,"KitchenLamp",kitchen.transform.localPosition);
        Legs(t,2.6f,47.1f,.78f,.4f);
        Legs(t,9.6f,50.7f,.63f,.33f);
        Seat(t,new(2.36f,0,48.07f),-13);
        Seat(t,new(1.64f,0,46.94f),-94);
        Seat(t,new(1.12f,0,50.58f),-111);
        mugs.GetComponent<Renderer>().enabled=false;
        for(int i=0;i<2;i++)
        {
            float h=i==0?.17f:.125f;
            var p=new Vector3(3.04f+i*.23f,.8f,46.94f+i*.28f);
            Cyl("Mug",p+Vector3.up*(h/2),new(h,h/2,h),i==0?paper:blue,t);
            Cyl("Tea",p+Vector3.up*h,new(h*.79f,.003f,h*.79f),dark,t);
            Trim(t,i==0?paper:blue,p+new Vector3(h*.53f,h*.47f,0),new(.065f,h*.55f,.041f));
            Trim(t,paper,new(4.62f+i*.55f,1.52f+i*.12f,49.66f),new(.42f,.51f,.023f),i==0?4:-6);
            Trim(t,i==0?blue:rust,new(4.62f+i*.55f,1.52f+i*.12f,49.64f),new(.18f,.15f,.022f));
        }
        Trim(t,metal,new(1.12f,1.57f,48),new(.08f,.055f,.81f));
        Trim(t,rust,new(1.17f,1.43f,48),new(.046f,.06f,.06f));
        Trim(t,dark,new(1.15f,.93f,47.72f),new(.08f,.41f,.063f));
        for(int i=0;i<4;i++) Trim(t,ink,new(1.156f,1.36f-i*.046f,48),new(.01f,.009f,.15f));
        for(int i=0;i<3;i++)
        {
            Trim(t,wood,new(3.35f,.34f+i*.29f,45.39f),new(.99f,.24f,.07f));
            Trim(t,brass,new(3.35f,.34f+i*.29f,45.46f),new(.17f,.04f,.09f));
        }
        Trim(t,dark,new(3.35f,1.2f,45.05f),new(.45f,.34f,.045f));
        Trim(t,paper,new(3.35f,1.2f,45.1f),new(.38f,.28f,.06f));
        Trim(t,metal,new(3.35f,1.2f,45.146f),new(.33f,.23f,.025f));
        for(int i=0;i<3;i++) Trim(t,i==2?rope:dark,new(3.23f+i*.09f,1.18f,45.166f),new(.057f,.19f-i*.036f,.022f));
        Trim(t,rug,new(3.94f,.171f,52.05f),new(2.73f,.02f,2.76f));
        Trim(t,rug,new(9.31f,.171f,48.54f),new(3.41f,.018f,2.54f));
        Trim(t,wood,new(1.3f,.78f,54.16f),new(1.52f,1.24f,.12f));
        Trim(t,paper,new(1.3f,.82f,53.79f),new(1.04f,.19f,.46f),0,10);
        Trim(t,quilt,new(1.3f,.78f,52.8f),new(1.45f,.13f,1.51f));
        foreach(float x in new[]{.62f,1.98f})
        {
            Trim(t,wood,new(x,.58f,52.05f),new(.12f,.87f,.11f));
            Trim(t,quilt,new(x,.65f,52.82f),new(.087f,.32f,1.49f));
        }
        var rabbit=Group("Rabbit",t,new(1.62f,.9f,53.62f),-23);
        Trim(rabbit,rope,new(0,.12f,0),new(.21f,.25f,.18f));
        Trim(rabbit,fabric,new(0,.32f,0),new(.23f,.21f,.22f));
        foreach(int i in new[]{-1,1})
        {
            Trim(rabbit,fabric,new(.065f*i,.51f,0),new(.063f,.23f,.066f),i*-15);
            Trim(rabbit,ink,new(.055f*i,.34f,-.119f),new(.026f,.036f,.02f));
            Trim(rabbit,fabric,new(.104f*i,.049f,-.073f),new(.108f,.1f,.12f));
        }
        // Наличники, ручки и ящик исчезают вместе с родительскими объектами Q.
        for(int i=-1;i<=1;i+=2)
        {
            Trim(cab,echoEdge,new(i*.47f,0,-.52f),new(.046f,1,.072f));
            Trim(cab,echoEdge,new(i*.22f,.22f,-.52f),new(.39f,.39f,.036f));
            Trim(cab,echo,new(i*.22f,.22f,-.55f),new(.32f,.33f,.03f));
            Trim(drawer,echo,new(i*.48f,0,2.2f),new(.04f,.86f,4.2f));
        }
        Trim(cab,echoEdge,new(0,.5f,0),new(1.08f,.041f,1.12f));
        Trim(cab,echoEdge,new(0,-.35f,-.52f),new(.94f,.042f,.05f));
        battery.GetComponent<Renderer>().enabled=false;
        Cyl("Cell",new(0,-.14f,0),new(.57f,.45f,.57f),brass,battery.transform,false,Quaternion.Euler(0,0,90));
        Cyl("Contact",new(.45f,-.14f,0),new(.31f,.06f,.31f),metal,battery.transform,false,Quaternion.Euler(0,0,90));
        for(int i=0;i<2;i++)
        {
            Trim(drawing.transform,i==0?rust:blue,new(-.2f+i*.38f,.54f,0),new(.13f,.04f,.41f));
            Trim(drawing.transform,wood,new(-.2f+i*.38f,.54f,.28f),new(.12f,.04f,.12f));
        }
        Trim(radio.transform,glass,new(0,0,-.52f),new(.92f,.85f,.09f));
        for(int i=0;i<7;i++) Trim(radio.transform,bark,new(-.207f,.3f-i*.1f,-.59f),new(.42f,.055f,.045f));
        Trim(radio.transform,brass,new(.235f,.16f,-.59f),new(.36f,.25f,.04f));
        foreach(float x in new[]{.12f,.34f}) Cyl("Dial",new(x,-.17f,-.61f),new(.12f,.1f,.21f),paper,radio.transform,false,Quaternion.Euler(90,0,0));
        Beam(radio.transform,metal,new(.34f,.42f,0),new(.69f,2.23f,0),.044f);
        Box("Sofa",new(10.98f,.54f,46.9f),new(1.14f,.75f,2.78f),bark,t);
        Trim(t,wood,new(11.45f,1,46.9f),new(.26f,.72f,2.8f));
        for(int i=-1;i<=1;i++) Trim(t,quilt,new(10.89f,.91f,46.9f+i*.89f),new(.86f,.19f,.86f));
        Box("Bookcase",new(8.84f,1.15f,53.97f),new(1.86f,2,.61f),dark,t);
        for(int j=0;j<4;j++)
        {
            Trim(t,wood,new(8.84f,.43f+j*.43f,53.59f),new(1.9f,.082f,.27f));
            for(int k=0;k<8;k++) Trim(t,(k+j)%3==0?bark:k%2==0?rust:rope,new(8.18f+k*.14f,.61f+j*.43f,53.56f),new(.118f,.31f-.043f*(k%3),.19f));
        }
    }

    static void Garden(Transform alley)
    {
        for(int i=0;i<2;i++)
        {
            float x=17.4f+i*1.19f;
            foreach(float side in new[]{-.26f,.26f})
            {
                Trim(alley,metal,new(x+side,2.53f,48.5f),new(.093f,.22f,.23f));
                Trim(alley,rope,new(x+side,i==0?1.58f:2.31f,48.5f),new(.031f,i==0?1.85f:.38f,.033f));
            }
        }
        for(int i=0;i<3;i++)
        {
            var p=new Vector3(13.8f,.88f,47.2f+i*.54f);
            Trim(alley,paper,p,new(.029f,.35f,.37f),i*3);
            Trim(alley,i==1?blue:rust,p+Vector3.right*.022f,new(.015f,.22f,.14f));
        }
    }
}
