using System;
using UnityEngine;
using UnityEditor;
using static UnityEngine.Mathf;

public static partial class Chapter01Builder
{
    const string CentreDir=AssetDir+"/Centre/";
    static Material CentreFinish(string name,string texture,string color,float scale,float relief,float sheen,float wet=0)
    {
        var image=AssetDatabase.LoadAssetAtPath<Texture2D>(CentreDir+texture+".jpg");
        if(!image) throw new InvalidOperationException(texture);
        var m=new Material(Shader.Find("Stilstill/VeilMatte")){mainTexture=image,color=Hex(color)};
        m.SetFloat("_Tiles",scale);
        Finish(m,relief,sheen,wet);
        return Bake(m,CentreDir+name+".mat");
    }

    static Transform CentreProp(Transform parent,string path,Vector3 position,float yaw=0)
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/UnityProps/PolyHaven/"+path+".prefab");
        if(!prefab) throw new InvalidOperationException(path);
        var t=((GameObject)PrefabUtility.InstantiatePrefab(prefab,parent)).transform;
        t.localPosition=position; t.localRotation=Quaternion.Euler(0,yaw,0);
        return t;
    }

    static void CentreLight(Transform root,Vector3 p,float power,float radius)
    {
        var light=Group("WarmPool",root,p).gameObject.AddComponent<Light>();
        light.type=LightType.Point; light.color=Hex("#FFD395");light.intensity=power;light.range=radius;
    }

    static void BuildCentre(Transform env)
    {
        var root=Group("VeilCentre",env,Vector3.zero);
        var masonry=CentreFinish("Ashlar","old_stone_wall_02","#CEC8C2",.3f,.03f,.085f);
        var lime=CentreFinish("Limewash","damaged_plaster","#E5DACC",.205f,.014f,.04f);
        var slate=CentreFinish("Slate","grey_roof_tiles","#A6AAB0",.36f,.027f,.16f);
        var setts=CentreFinish("Setts","cobblestone_square","#988E85",.34f,.019f,.11f,.34f);
        var moss=CentreFinish("MossSetts","mossy_cobblestone","#AAA79C",.38f,.016f,.105f,.18f);
        foreach(var m in new[]{setts,moss}){
            m.EnableKeyword("VEIL_SQUARE");
            m.SetVector("_SquareLamps",new Vector4(-6,28,11,28));
            m.SetVector("_FarLamps",new Vector4(-4,37.5f,10,37.5f));
            m.SetVector("_CentreLamp",new Vector4(6.43f,30.28f,0,0));
            EditorUtility.SetDirty(m);
        }
        env.Find("TownSquare/TownSquare_Veil_Lamplight").GetComponent<Renderer>().sharedMaterial=bulb;
        env.Find("Plaza_Square").GetComponent<Renderer>().sharedMaterial=setts;
        env.Find("PostOffice").gameObject.SetActive(false);
        // Вместе со стволом переносим его отдельную коллизию из объёма нового дома.
        foreach(Transform item in env.Find("Woodland")){
            var p=item.localPosition;
            if(Abs(p.x+4.65f)<.01f && Abs(p.z-46.6f)<.01f)item.localPosition+=new Vector3(-5.65f,0,-1.9f);
        }
        foreach(Transform rail in env.Find("Hedgerows")){
            var p=rail.localPosition;
            if(Abs(p.z-45)<.01f && p.x>=-12.1f && p.x<0)rail.gameObject.SetActive(false);
        }
        foreach(Transform child in env)
        {
            if(child.name=="Waypost"){
                bool village=child.position.z<20;
                foreach(var text in child.GetComponentsInChildren<TextMesh>())text.gameObject.SetActive(false);
                var panels=Group(village?"VillageDirections":"PostalDirections",root,child.position,child.eulerAngles.y);
                ShopSign(panels,village?"VillageName":"PostArrow",2,-.188f,1.9f,.405f);
                ShopSign(panels,village?"PlazaArrow":"SchoolArrow",1.46f,-.193f,1.72f,.308f);
                Batch(panels);
            }
            if(child.name!="Bench")continue;
            child.gameObject.SetActive(false);
            var bench=CentreProp(root,"Furniture/painted_wooden_bench",child.position+Vector3.up*.132f,child.eulerAngles.y+180);
            var col=bench.gameObject.AddComponent<BoxCollider>();col.center=new(0,.39f,0);col.size=new(1.16f,.78f,.48f);
        }
        // Восстанавливаем палитру после локальной замены материала кровли.
        var original=roof;
        roof=slate;
        try
        {
            CentreChapel(env,root,masonry,slate);
            CentreFronts(root,lime,masonry);
            CentrePaving(root,moss,masonry);
        }
        finally { roof=original; }
    }

    // Стрельчатый архивольт: две дуги сходятся в замковом камне.
    static void Arch(Transform t,Material mat,float half,float rise,float width)
    {
        foreach(int s in new[]{-1,1})
        {
            Vector3 At(float u)=>new(s*half*(1-u*u),rise*(1.46f*u-.46f*u*u),0);
            for(int j=0;j<10;j++) Beam(t,mat,At(j*.1f),At((j+1)*.1f),width);
        }
    }

    static void CentreChapel(Transform env,Transform root,Material rock,Material slate)
    {
        var church=env.Find("03_Chapel_Landmark");
        foreach(var r in church.GetComponentsInChildren<MeshRenderer>())
        {
            if(r.sharedMaterial==plaster || r.sharedMaterial==boards)r.sharedMaterial=rock;
            if(r.name.EndsWith("_Veil_Roof"))r.sharedMaterial=slate;
        }
        var t=Group("BellTowerStonework",root,church.position);
        for(int i=-1;i<=1;i++)
        {
            var w=Group("Lancet",t,new(3.995f,4.3f,i*2.9f),-90);
            Arch(w,rock,.724f,1.02f,.173f);
            Arch(Group("Reveal",w,new(0,0,-.013f)),dark,.58f,.825f,.089f);
            for(int k=-10;k<=10;k++)
            {
                float u=Sqrt(1-Abs(k)/10f), h=.83f*(1.46f*u-.46f*u*u)+.36f;
                Trim(w,glass,new(k*.056f,h*.5f-.36f,.058f),new(.059f,h,.062f));
            }
            for(int s=-1;s<=1;s+=2)
            {
                Trim(w,rock,new(.724f*s,-1.27f,0),new(.173f,2.58f,.21f));
                Trim(w,metal,new(.269f*s,-.91f,-.027f),new(.039f,3.24f,.05f));
            }
            Trim(w,rock,new(0,-2.61f,0),new(1.78f,.18f,.41f));
            Trim(w,metal,new(0,-.83f,-.045f),new(.065f,3.25f,.062f));
        }
        foreach(float z in new[]{-4.43f,-1.46f,1.46f,4.43f})
        {
            for(int j=0;j<3;j++)
            {
                float d=1.09f-.24f*j;
                Trim(t,rock,new(3.66f+d/2,.83f+j*1.6f,z),new(d,1.64f,.51f));
                Trim(t,slate,new(3.66f+d/2,1.67f+j*1.6f,z),new(d+.15f,.14f,.61f),-14);
            }
        }
        for(int i=0;i<4;i++)
        {
            var f=Group("Belfry",t,new(0,0,-4.56f),i*90);
            Trim(f,rock,new(1.44f,5.75f,-1.5f),new(.31f,11.5f,.34f));
            foreach(float y in new[]{.5f,3.43f,6.54f,9.12f,11.27f})
                Trim(f,rock,new(0,y,-1.565f),new(3.31f,.13f,.24f));
            for(int j=-4;j<=4;j++)Trim(f,dark,new(j*.35f,11.14f,-1.69f),new(.147f,.31f,.3f),0,19);
            Arch(Group("BellArch",f,new(0,10.57f,-1.68f)),rock,.83f,.65f,.14f);
            Beam(f,metal,new(1.79f,11.65f,-1.79f),new(0,16.79f,0),.073f);
            for(int j=0;j<4;j++)
            {
                float a=j*PI*.5f;
                Trim(f,brass,new(1.03f*Sin(a),8.35f+1.03f*Cos(a),-1.727f),new(.13f,.13f,.062f),45);
            }
        }
        var arch=Group("Portal",t,new(0,3.05f,-6.5f));
        Arch(arch,rock,1.3f,1.67f,.31f);Arch(arch,dark,1.075f,1.41f,.112f);
        for(int j=-1;j<=1;j+=2) {
            Turn(arch,rock,new(j*1.295f,-2.93f,0),new(.268f,0),new(.268f,.27f),new(.175f,.39f),new(.156f,2.68f),new(.245f,2.84f),new(.25f,3));
            Lantern(t,new(j*1.49f,2.23f,-6.83f),false);
        }
        for(int j=0;j<3;j++) Trim(t,rock,new(0,.061f+j*.094f,-6.95f+j*.31f),new(3.54f-.28f*j,.135f,1.29f-.26f*j));
        CentreLight(root,new(-11.5f,2.52f,28.16f),1.2f,4.7f);
        Batch(t);
    }

    static void ShopSign(Transform wall,string label,float y,float z,float width,float height=.6f)
    {
        var image=AssetDatabase.LoadAssetAtPath<Texture2D>(CentreDir+label+".png");
        var m=new Material(Shader.Find("Stilstill/VeilMatte")){mainTexture=image};
        m.SetFloat("_Glow",.44f);
        var panel=Bake(m,CentreDir+label+"Sign.mat");
        float a=width*.5f,h=height*.5f;
        var mesh=new Mesh {
            vertices=new Vector3[]{new(-a,y+h,z),new(a,y+h,z),new(-a,y-h,z),new(a,y-h,z)},
            uv=new Vector2[]{new(0,1),new(1,1),new(0,0),new(1,0)},triangles=new[]{0,1,2,2,1,3}
        };
        mesh.RecalculateNormals();
        var signObj=Group(label,wall,Vector3.zero).gameObject;
        signObj.AddComponent<MeshFilter>().sharedMesh=mesh;
        signObj.AddComponent<MeshRenderer>().sharedMaterial=panel;
    }

    static void CentreFronts(Transform root,Material lime,Material rock)
    {
        var t=Group("HighStreet",root,Vector3.zero);
        // Лавка справа от въезда, без перекрытия вида на башню и пути к сараю.
        var shop=Group("Store",t,new(5.58f,0,20.78f),180);
        Box("StoreShell",new(0,3.18f,0),new(5.36f,6.56f,6.7f),lime,shop);
        PitchRoof(shop,5.36f,6.7f,6.46f,2.36f,boards);
        var front=Group("Windows",shop,new(0,0,-3.39f));
        Trim(front,rock,new(0,.334f,0),new(5.47f,.67f,.21f));
        Trim(front,dark,new(0,1.68f,-.09f),new(5.33f,2.73f,.22f));
        for(int i=-1;i<=1;i++)
        {
            Window(front,new(i*1.69f,4.89f,-.031f),0,i==1?warmGlass:glass,1.09f,1.76f);
            Window(front,new(i*1.66f,1.69f,-.25f),0,glass,1.36f,1.82f);
            Trim(front,boards,new(i*1.66f,.49f,-.27f),new(1.33f,.54f,.1f));
            Trim(front,metal,new(i*1.66f,.79f,-.42f),new(1.54f,.082f,.33f));
            for(int j=0;j<5;j++)Cyl("Tin",new(i*1.66f-.49f+j*.219f,.93f,-.43f),new(.143f,.09f,.143f),j%2==0?rope:rust,front);
        }
        for(int i=0;i<4;i++)Moulding(front,sign,new(-2.51f+i*1.67f,1.71f,-.37f),new(.145f,3.23f,.16f),.031f,Vector3.zero);
        Trim(front,sign,new(0,3.52f,-.21f),new(5.48f,.64f,.24f));
        ShopSign(front,"Market",3.52f,-.342f,5.23f);
        for(int i=0;i<17;i++)
        {
            float x=(i-8)*.323f;
            Trim(front,i%2==0?rust:rope,new(x,2.987f,-.83f),new(.325f,.061f,1.48f),0,-19);
            Trim(front,i%2==0?rust:rope,new(x,2.65f,-1.51f),new(.324f,.22f,.054f));
        }
        foreach(float x in new[]{-2.46f,2.46f})Beam(front,metal,new(x,2.07f,-.3f),new(x,2.73f,-1.51f),.046f);
        Trim(shop,rock,new(1.5f,7.53f,.75f),new(.65f,3.64f,.67f));
        Trim(shop,metal,new(1.5f,9.32f,.75f),new(.86f,.18f,.86f));
        var side=Group("SideEntry",shop,new(2.73f,0,.03f),-90);
        Trim(side,dark,new(0,1.3f,0),new(1.57f,2.62f,.2f));
        Trim(side,wood,new(0,1.23f,-.108f),new(1.27f,2.46f,.1f));
        Window(side,new(0,1.76f,-.19f),0,warmGlass,.89f,1.03f);
        Trim(side,brass,new(.49f,1.03f,-.26f),new(.05f,.245f,.07f));
        for(int s=-1;s<=1;s+=2){
            Window(side,new(s*2.07f,1.68f,0),0,glass,1.52f,1.63f);
            Window(side,new(s*1.48f,4.8f,0),0,glass,1.16f,1.64f);
        }
        Trim(side,roof,new(0,2.75f,-.51f),new(2.42f,.163f,1.26f),0,-12);
        // Две северные кровли замыкают просветы, сохраняя свет в окне дома Линд.
        var inn=Group("NorthHouse",t,new(-5.25f,0,45.85f));
        Box("HouseShell",new(0,3.06f,0),new(6.7f,6.3f,4.62f),boards,inn);
        PitchRoof(inn,6.7f,4.62f,6.21f,2.44f,boards);
        Trim(inn,rock,new(0,.35f,0),new(6.8f,.73f,4.77f));
        Trim(inn,rock,new(-1.73f,7.44f,.53f),new(.74f,3.41f,.84f));
        Trim(inn,dark,new(0,1.2f,-2.36f),new(1.34f,2.4f,.12f));
        foreach(float x in new[]{-1.94f,1.94f}){
            Window(inn,new(x,1.78f,-2.35f),0,glass);
            Window(inn,new(x,4.78f,-2.35f),0,x<0?warmGlass:glass,1.36f,1.93f);
            Trim(inn,wood,new(x,3.62f,-2.87f),new(2.37f,.155f,1.23f));
            for(int i=0;i<10;i++)Trim(inn,metal,new(x-1.064f+i*.236f,4.078f,-3.42f),new(.044f,.866f,.044f));
            Trim(inn,dark,new(x,4.53f,-3.42f),new(2.39f,.08f,.095f));
            for(int s=-1;s<=1;s+=2){
                Beam(inn,wood,new(x+.94f*s,2.74f,-2.38f),new(x+.94f*s,3.57f,-3.37f),.13f);
                Trim(inn,metal,new(x+1.07f*s,4.53f,-2.88f),new(.072f,.074f,1.12f));
            }
        }
        var post=Group("Mail",t,new(18,0,35),76);
        var f=Group("Counter",post,new(0,0,-3.52f));
        Trim(f,lime,new(0,2.915f,.184f),new(7.09f,5.83f,.39f));
        Trim(f,rock,new(0,.35f,-.06f),new(7.21f,.7f,.26f));
        for(int i=-1;i<=1;i++)Window(f,new(i*2.23f,4.61f,-.063f),0,i==1?warmGlass:glass,1.2f,1.52f);
        Trim(f,sign,new(0,3.21f,-.2f),new(7.21f,.689f,.38f));
        foreach(float y in new[]{2.85f,3.56f})Trim(f,wood,new(0,y,-.269f),new(7.31f,.092f,.37f));
        ShopSign(f,"Postal",3.21f,-.403f,5.25f);
        for(int i=-1;i<=1;i+=2){
            Window(f,new(2.26f*i,1.68f,-.14f),0,i<0?warmGlass:glass,1.76f,1.87f);
            Trim(f,metal,new(3.43f*i,2.86f,-.27f),new(.127f,5.67f,.116f));
            Lantern(f,new(1.03f*i,2.015f,-.43f),false);
            Trim(f,wood,new(i*.437f,1.37f,-.318f),new(.86f,2.49f,.142f));
            Trim(f,glass,new(i*.44f,1.89f,-.411f),new(.63f,1.049f,.035f));
            Trim(f,brass,new(i*.134f,1.16f,-.442f),new(.044f,.32f,.08f));
        }
        for(int j=0;j<2;j++) Trim(f,rock,new(0,.076f+j*.105f,-.64f),new(2.26f-.26f*j,.187f,1.19f-.41f*j));
        // Кованая консоль навеса и почтовая щель в правой створке.
        Trim(f,roof,new(0,2.77f,-.834f),new(2.709f,.114f,1.43f),0,-7);
        Trim(f,metal,new(0,2.676f,-1.546f),new(2.82f,.127f,.086f));
        Trim(f,brass,new(.487f,1.076f,-.408f),new(.415f,.119f,.043f));
        Trim(f,ink,new(.487f,1.091f,-.434f),new(.351f,.045f,.021f));
        foreach(float sideX in new[]{-1.026f,1.026f}){
            Beam(f,metal,new(sideX,2.377f,-.102f),new(sideX,2.377f,-.434f),.048f);
            Beam(f,metal,new(sideX,2.41f,-.127f),new(sideX,2.66f,-1.38f),.053f);
            Trim(f,metal,new(sideX,2.55f,-.75f),new(.058f,.34f,.059f));
        }
        var box=Group("RedMailbox",f,new(1.61f,0,-.88f));
        Moulding(box,rust,new(0,.87f,0),new(.55f,1.41f,.422f),.078f,Vector3.zero);
        Trim(box,ink,new(0,1.246f,-.22f),new(.41f,.084f,.022f));
        Trim(box,paper,new(0,.98f,-.23f),new(.29f,.19f,.018f));
        Moulding(box,metal,new(0,.204f,0),new(.632f,.185f,.51f),.037f,Vector3.zero);
        CentreLight(root,f.TransformPoint(new(-1.15f,2.2f,-1.06f)),1.6f,4.5f);
        CentreLight(root,front.TransformPoint(new(.35f,2.33f,-.966f)),1.12f,4.1f);
        Batch(t);
    }

    static void OldBicycle(Transform root)
    {
        var bike=Group("Bicycle",root,new(-4.64f,.145f,32.83f),-62);
        bike.localRotation*=Quaternion.Euler(9,0,0);
        foreach(float x in new[]{-.53f,.53f}){
            Vector3 Rim(int i,float r)=>new(x+r*Cos(i*PI/16),.334f+r*Sin(i*PI/16),0);
            for(int i=0;i<32;i++){
                Beam(bike,ink,Rim(i,.319f),Rim(i+1,.319f),.036f);
                Beam(bike,metal,Rim(i,.291f),Rim(i+1,.291f),.013f);
                if(i%2==0)Beam(bike,metal,new(x,.334f,0),Rim(i,.291f),.006f);
            }
            Cyl("Hub",new(x,.334f,0),new(.068f,.063f,.068f),metal,bike,false,Quaternion.Euler(90,0,0));
        }
        Vector3 seat=new(-.205f,.822f,0),head=new(.357f,.813f,0),drive=new(-.042f,.293f,0),rear=new(-.53f,.334f,0);
        foreach(var p in new[]{head,seat,rear})Beam(bike,rust,drive,p,.035f);
        Beam(bike,rust,rear,seat,.024f);Beam(bike,rust,seat,head,.035f);
        Beam(bike,metal,new(.53f,.334f,0),new(.314f,.948f,0),.029f);
        Beam(bike,metal,seat,new(-.238f,.921f,0),.027f);
        Moulding(bike,dark,new(-.214f,.923f,0),new(.225f,.052f,.129f),.025f,Vector3.zero);
        Beam(bike,metal,new(.31f,.946f,-.21f),new(.31f,.946f,.21f),.024f);
        for(int s=-1;s<=1;s+=2)Beam(bike,ink,new(.31f,.946f,.21f*s),new(.193f,.978f,.247f*s),.033f);
        Cyl("Chainring",drive,new(.18f,.016f,.18f),metal,bike,false,Quaternion.Euler(90,0,0));
        var col=bike.gameObject.AddComponent<BoxCollider>();col.center=new(0,.448f,0);col.size=new(1.59f,.88f,.174f);
    }

    static void CentrePaving(Transform root,Material moss,Material rock)
    {
        var t=Group("Quayside",root,Vector3.zero);
        OldBicycle(t);
        foreach(float x in new[]{-4.9f,10.9f})
        {
            float edge=x<0?-2.27f:8.28f;
            Box("Walk",new(x,.066f,33),new(5.06f,.132f,14.95f),moss,t);
            for(int j=0;j<20;j++)
            {
                float z=25.875f+j*.75f;
                Moulding(t,rock,new(edge,.083f,z),new(.222f,.151f,.742f),.022f,new(0,0,Sin(j*4)*1.6f));
                if(j%6==1){
                    float drain=edge+(x<0?.29f:-.29f);
                    Trim(t,ink,new(drain,.043f,z),new(.307f,.011f,.616f));
                    for(int i=-4;i<=4;i++)Trim(t,metal,new(drain,.052f,z+.066f*i),new(.294f,.016f,.023f));
                }
            }
        }
        Box("PostWalk",new(13.71f,.052f,34),new(2.03f,.105f,8.13f),moss,t,false,Quaternion.Euler(0,-14,0));
        Box("StoreWalk",new(5.58f,.043f,24.815f),new(5.64f,.086f,1.37f),moss,t);
        foreach(float z in new[]{27.2f,29.3f,35.6f,38.2f})foreach(float x in new[]{-2.62f,8.69f}){
            Turn(t,metal,new(x,.13f,z),new(.145f,0),new(.145f,.086f),new(.099f,.129f),new(.066f,.59f),new(.095f,.61f),new(.098f,.66f),new(.061f,.721f),new(.001f,.741f));
            var c=Group("Bollard",root,new(x,.45f,z)).gameObject.AddComponent<CapsuleCollider>();c.height=.87f;c.radius=.113f;
        }
        foreach(var p in new Vector3[]{new(-6,.04f,28),new(11,.04f,28),new(-4,.04f,37.5f),new(10,.04f,37.5f)}){
            Turn(t,bulb,p,new(.111f,3.316f),new(.16f,3.65f));
            CentreLight(root,p+Vector3.up*3.4f,2.9f,6.65f);
        }
        var island=Group("Planter",t,new(6.43f,.04f,30.28f));
        Turn(island,rock,Vector3.zero,new(1.11f,0),new(1.11f,.095f),new(.99f,.155f),new(.99f,.54f),new(1.068f,.56f),new(1.07f,.67f),new(.85f,.67f),new(.85f,.52f));
        Cyl("Earth",new(0,.521f,0),new(1.79f,.044f,1.79f),dark,island);
        var tub=Group("StoneBed",root,island.position).gameObject.AddComponent<BoxCollider>();
        tub.center=Vector3.up*.335f;tub.size=new(1.81f,.67f,1.81f);
        Lantern(island,new(0,.54f,0),true);
        Turn(island,bulb,Vector3.up*.54f,new(.122f,3.319f),new(.172f,3.653f));
        CentreLight(root,island.position+Vector3.up*3.94f,4.2f,7.8f);
        var weeds=new NatureMesh();
        for(int i=0;i<38;i++){
            float a=i*2.39996f;
            var p=island.position+Radial(a)*(.34f+.48f*(i%9)/9f)+Vector3.up*.536f;
            weeds.Leaf(p,p+Vector3.up*(.33f+.21f*Sin(i*13.72f))+Radial(a)*.09f,Radial(a+1.57f)*.211f,i%2,Hex("#9D895E"),.22f);
        }
        Surface("SquareDryGrass",root,weeds.Finish(),grass);
        CentreProp(root,"Street/fire_hydrant_variant",new(9.39f,.132f,27.28f),-35);
        CentreProp(root,"Storage/wooden_crate_01",new(3.64f,.086f,24.91f),179);
        CentreProp(root,"Street/hand_truck",new(4.62f,.086f,24.77f),173);
        CentreProp(root,"Street/power_box_01",new(12.15f,.132f,37.63f),62);
        Batch(t);
    }
}
