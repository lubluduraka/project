using MistAndEcho.Puzzles;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;

public static partial class Chapter01Builder
{
    static void BuildCourts(Transform env)
    {
        var root=Group("MarketCourt",env,Vector3.zero);
        var masonry=AssetDatabase.LoadAssetAtPath<Material>(CentreDir+"Ashlar.mat");
        var slate=AssetDatabase.LoadAssetAtPath<Material>(CentreDir+"Slate.mat");
        var lime=AssetDatabase.LoadAssetAtPath<Material>(CentreDir+"Limewash.mat");
        var gate=Group("MarketArch",root,new(-1.85f,0,24.8f));
        // Ворота во двор стоят в стороне от проезжей колеи.
        foreach(int s in new[]{-1,1})
        {
            float x=1.6f*s;
            Box("GatePier",new(x,1.24f,0),new(.43f,2.52f,.61f),masonry,gate);
            Trim(gate,masonry,new(x,.26f,0),new(.56f,.52f,.74f));
            Trim(gate,dark,new(x,2.43f,0),new(.54f,.16f,.72f));
            for(int j=0;j<10;j++){
                float a=(j+.5f)*PI/20;
                Trim(gate,j==0?masonry:boards,new(s*1.6f*Sin(a),2.44f+1.6f*Cos(a),0),new(.264f,.38f,.58f),-s*a*Rad2Deg);
                Trim(gate,metal,new(s*1.6f*Sin(a),2.44f+1.6f*Cos(a),.30f),new(.258f,.055f,.025f),-s*a*Rad2Deg);
            }
        }
        Box("GateCrown",new(0,3.98f,0),new(.32f,.57f,.69f),masonry,gate);
        Beam(gate,metal,new(0,3.88f,0),new(0,3.45f,0),.035f);
        Lantern(gate,new(0,3.04f,0),false);
        CentreLight(env,new(-1.85f,3.21f,24.8f),2.3f,4.6f);
        Fence(root,new(-5.95f,24.1f),new(-3.64f,24.8f),2);

        // Малый флигель, обращённый к боковой двери лавки.
        var wing=Group("CourtLodging",root,new(-4.22f,0,19.65f),-90);
        Box("LodgingWall",new(0,1.99f,0),new(5.36f,4.1f,3.26f),lime,wing);
        PitchRoof(wing,5.36f,3.26f,4.04f,1.26f,boards);
        Trim(wing,masonry,new(0,.27f,0),new(5.46f,.58f,3.37f));
        Trim(wing,dark,new(0,1.04f,-1.67f),new(1.05f,2.08f,.13f));
        Trim(wing,boards,new(0,1.02f,-1.75f),new(.87f,1.94f,.06f));
        Trim(wing,slate,new(0,2.28f,-1.97f),new(1.58f,.1f,.86f),0,-11);
        Trim(wing,brass,new(.31f,1,-1.81f),new(.18f,.04f,.05f));
        foreach(int s in new[]{-1,1}){
            Window(wing,new(s*1.65f,1.34f,-1.69f),0,glass,1.07f,1.25f);
            Window(wing,new(s*1.25f,3.1f,-1.69f),0,s<0?warmGlass:glass,1.05f,1.13f);
            Window(wing,new(s*2.71f,1.45f,0),-s*90,glass,1.06f,1.33f);
        }
        Trim(wing,masonry,new(1.56f,4.84f,.44f),new(.53f,2.2f,.55f));
        Trim(wing,dark,new(1.56f,5.94f,.44f),new(.63f,.12f,.65f));

        // Дебаркадер и дверь приёмки на глухой прежде стене магазина.
        var dock=Group("Delivery",root,new(5.58f,0,17.4f));
        Trim(dock,masonry,new(0,.26f,0),new(5.42f,.6f,.13f));
        for(int i=-1;i<=1;i++) Window(dock,new(i*1.62f,4.67f,-.03f),0,glass,1.1f,1.52f);
        foreach(int s in new[]{-1,1}){
            Trim(dock,boards,new(.49f*s,1.28f,-.1f),new(.957f,2.46f,.12f));
            Beam(dock,dark,new(.9f*s,.38f,-.19f),new(.09f*s,2.19f,-.19f),.083f);
            foreach(float y in new[]{.38f,2.18f})Trim(dock,metal,new(.49f*s,y,-.21f),new(.95f,.081f,.045f));
            Beam(dock,wood,new(1.28f*s,1.98f,-.12f),new(1.28f*s,2.61f,-1.05f),.092f);
            Window(dock,new(1.98f*s,1.52f,-.043f),0,glass,.88f,1.25f);
        }
        Trim(dock,slate,new(0,2.79f,-.64f),new(3.21f,.14f,1.48f),0,-12);
        Trim(dock,bulb,new(0,2.59f,-.44f),new(.65f,.06f,.12f));
        CentreLight(env,new(5.58f,2.43f,16.9f),2.5f,4.3f);
        CentreProp(env,"Storage/wooden_crate_01",new(3.77f,0,16.82f),9);
        CentreProp(env,"Storage/wooden_bucket_01",new(4.44f,0,16.91f));
        var laneWall=Group("StoreLane",root,new(8.29f,0,20.78f),-90);
        Trim(laneWall,masonry,new(0,.27f,0),new(6.62f,.57f,.115f));
        foreach(float x in new[]{-2.14f,0,2.14f}){
            Window(laneWall,new(x,4.7f,-.04f),0,glass,1.22f,1.5f);
            Window(laneWall,new(x,1.94f,-.04f),0,x==0?warmGlass:glass,1.28f,.91f);
            for(int j=-2;j<=2;j++) Trim(laneWall,metal,new(x+j*.24f,1.94f,-.205f),new(.028f,1.02f,.028f));
        }
        Trim(laneWall,metal,new(2.97f,3.16f,-.16f),new(.1f,6.14f,.1f));
        foreach(float y in new[]{.38f,2.4f,5.25f}) Trim(laneWall,dark,new(2.97f,y,-.134f),new(.15f,.08f,.27f));
        // Узкий дровник и палисадники вдоль прохода к почте.
        var shed=Group("WoodStore",root,new(10.98f,0,19.84f),90);
        Box("LogStack",new(0,.78f,0),new(2.94f,1.66f,.84f),dark,shed);
        Trim(shed,slate,new(0,1.95f,0),new(3.45f,.13f,1.47f),0,-12);
        foreach(float x in new[]{-1.48f,1.48f}) Trim(shed,wood,new(x,.91f,-.46f),new(.113f,1.84f,.13f));
        for(int j=0;j<8;j++)for(int i=0;i<14-j/3;i++)
            Cyl("SplitLog",new(-1.26f+.192f*i+.085f*(j%2),.12f+.181f*j,-.40f+.035f*Sin(i*13+j)),new(.186f,.17f,.18f),wood,shed,false,Quaternion.Euler(90,0,0));
        Fence(root,new(11.15f,21.75f),new(11.15f,25.9f),2);
        Fence(root,new(11.15f,25.9f),new(14.1f,26.55f),2);
        Fence(root,new(16.1f,26.55f),new(19.15f,26.55f),2);
        // Ограда отходит к воде, но не открывает проход на восточный берег.
        Vector3 last=new(24,Height(24,25),25);
        for(int i=1;i<=6;i++)
        {
            float z=25+8*i/6f, x=24+.96f*Sin(i*PI/6);
            Vector3 p=new(x,Height(x,z),z);
            if(i==3){last=p; continue;}
            if(i<6){
                Box("BankPost",p+Vector3.up*.51f,new(.18f,1.22f,.18f),dark,root);
                Trim(root,metal,p+Vector3.up*1.1f,new(.216f,.072f,.216f));
                Trim(root,rust,p+Vector3.up*.93f,new(.19f,.054f,.19f));
            }
            if(i==4){last=p; continue;}
            foreach(float y in new[]{.38f,.76f,1.02f})
                Beam(root,y>1?wood:boards,last+Vector3.up*y,p+Vector3.up*y,.104f);
            // Сплошная коллизия внутри перил, включая стыки со старой оградой.
            var rail=Group("BankRail",root,(last+p)*.5f);
            rail.localRotation=Quaternion.LookRotation(p-last);
            var box=rail.gameObject.AddComponent<BoxCollider>();
            box.center=Vector3.up*.53f;
            box.size=new(.12f,1.08f,Vector3.Distance(last,p)+.08f);
            last=p;
        }
        Batch(root);
        BrokenBridge(env);
    }

    [MenuItem("Stilstill/Chapter 01/Add Broken Bridge")]
    public static void AddBrokenBridge()
    {
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(EditorApplication.isPlayingOrWillChangePlaymode || scene.path!=ScenePath)
            throw new System.InvalidOperationException("Откройте Chapter01_Veil вне Play Mode");
        var env=GameObject.Find("Veil_Environment").transform;
        if(env.Find("BrokenBridge")) return;
        var court=env.Find("MarketCourt");
        var remove=new System.Collections.Generic.List<GameObject>();
        foreach(Transform t in court){
            if((t.name=="BankPost" || t.name=="BankRail") && Abs(t.localPosition.z-29)<1)
                remove.Add(t.gameObject);
        }
        if(remove.Count!=3) throw new System.InvalidOperationException("Ограда изменена, проверьте берег");
        var replacements=new System.Collections.Generic.Dictionary<MeshFilter,Mesh>();
        foreach(string key in new[]{"Boards","Metal","Oxide","Wood","WoodDark"}){
            var filter=court.Find("MarketCourt_Veil_"+key).GetComponent<MeshFilter>();
            var replacement=AssetDatabase.LoadAssetAtPath<Mesh>(artDir+"/BridgeApproach_"+key+".asset");
            if(!replacement) throw new System.InvalidOperationException("Нет сетки входа: "+key);
            replacements.Add(filter,replacement);
        }
        Material Mat(string key)=>AssetDatabase.LoadAssetAtPath<Material>(matDir+"/Veil_"+key+".mat");
        dark=Mat("WoodDark"); wood=Mat("Wood"); boards=Mat("Boards");
        rust=Mat("Oxide"); ink=Mat("Crow"); metal=Mat("Metal");
        Undo.IncrementCurrentGroup();
        const string label="Добавить мост через ручей";
        BrokenBridge(env);
        Undo.RegisterCreatedObjectUndo(env.Find("BrokenBridge").gameObject,label);
        foreach(var item in replacements){
            Undo.RecordObject(item.Key,label);
            item.Key.sharedMesh=item.Value;
        }
        foreach(var go in remove) Undo.DestroyObjectImmediate(go);
        Undo.SetCurrentGroupName(label);
    }

    static void BrokenBridge(Transform env)
    {
        var bridge=Group("BrokenBridge",env,new(29,0,29));
        bridge.localScale=new(1.04f,1f,1.1f);
        // В локальных координатах обеих опор ось X направлена к разрыву.
        foreach(int side in new[]{-1,1}){
            var end=Group(side<0?"WestAbutment":"EastAbutment",bridge,new(side*4.55f,side<0?-.11f:.09f,0),side<0?0:180);
            var deck=Group("BridgeDeck",end,new(1.38f,-.076f,0)).gameObject.AddComponent<BoxCollider>();
            deck.size=new(2.76f,.15f,2.65f);
            for(int j=0;j<12;j++){
                var plank=Trim(end,j%4==0?boards:wood,new(.115f+.23f*j,-.055f+.009f*Sin(j*4),0),new(.218f,.11f,2.72f+.08f*Sin(j*7)));
                plank.transform.localRotation=Quaternion.Euler(0,Sin(j*6.8f)*1.1f,0);
                foreach(int s in new[]{-1,1}) Cyl("Bolt",new(.115f+.23f*j,.009f,1.02f*s),new(.036f,.009f,.036f),metal,end);
            }
            foreach(int s in new[]{-1,1}){
                float z=1.24f*s;
                Trim(end,dark,new(1.48f,-.23f,s*.97f),new(3.08f,.27f,.22f));
                foreach(float x in new[]{.38f,1.53f,2.67f}){
                    Trim(end,dark,new(x,-.37f,z),new(.205f,3.04f,.21f));
                    Trim(end,metal,new(x,1.14f,z),new(.25f,.08f,.255f));
                    foreach(float y in new[]{.17f,.91f}) Trim(end,rust,new(x,y,z),new(.226f,.09f,.23f));
                }
                foreach(float y in new[]{.49f,.99f}) Trim(end,wood,new(1.53f,y,z),new(2.56f,.127f,.142f));
                Beam(end,boards,new(.4f,.12f,z),new(1.53f,.91f,z),.087f);
                Beam(end,boards,new(1.53f,.91f,z),new(2.68f,.12f,z),.087f);
                var rail=Group("BridgeRail",end,new(1.48f,.5f,z)).gameObject.AddComponent<BoxCollider>();
                rail.size=new(2.66f,1.11f,.19f);
                Beam(end,dark,new(2.7f,-.19f,s*.98f),new(3.42f+.33f*s*side,-.66f,s*.87f),.18f);
                // Парные гнёзда креплений на торцевых сваях.
                Trim(end,metal,new(2.67f,.59f,s*1.12f),new(.19f,.32f,.048f));
                Trim(end,ink,new(2.67f,.59f,s*1.085f),new(.096f,.16f,.034f));
            }
            Trim(end,dark,new(2.62f,-.36f,0),new(.22f,.21f,2.88f));
            for(int j=0;j<5;j++){
                float z=(j-2)*.49f;
                Beam(end,j%2==0?boards:wood,new(2.71f,-.08f,z),new(3.24f+.29f*Sin(j*4+side),-.49f+.13f*Cos(j*5),z+.08f),.15f);
            }
        }
        Batch(bridge);
        var puzzle=bridge.gameObject.AddComponent<EchoBridge>();
        var barriers=Group("SpanGuards",bridge,Vector3.zero);
        foreach(int side in new[]{-1,1}){
            var end=Group("Barrier",barriers,new(side*4.55f,side<0?-.11f:.09f,0),side<0?0:180);
            Beam(end,boards,new(2.63f,.19f,-1.23f),new(2.63f,.94f,1.23f),.16f);
            Beam(end,wood,new(2.59f,.88f,-1.23f),new(2.59f,.38f,1.23f),.12f);
            Group("BrokenSpanGuard",end,new(2.62f,.5f,0)).gameObject.AddComponent<BoxCollider>().size=new(.16f,1.06f,2.56f);
        }
        Batch(barriers);
        puzzle.barriers=barriers.gameObject;
        var trace=AssetDatabase.LoadAssetAtPath<Material>(matDir+"/Veil_EchoEdge.mat");
        var ghost=AssetDatabase.LoadAssetAtPath<Material>(matDir+"/Veil_EchoGhost.mat");
        puzzle.anchors=new EchoBridgeAnchor[2];
        for(int i=0;i<2;i++){
            int side=i*2-1;
            var socket=Box("BridgeLatch",new(-2.20f,.67f,side*.95f),new(.25f,.46f,.19f),trace,bridge,true,Quaternion.Euler(0,0,side*32));
            socket.GetComponent<BoxCollider>().isTrigger=true;
            puzzle.anchors[i]=socket.AddComponent<EchoBridgeAnchor>();
            socket.SetActive(false);
        }
        var span=Group("EchoSpan",bridge,new(0,-.01f,0));
        span.localRotation=Quaternion.Euler(0,0,Atan2(.2f,3.58f)*Rad2Deg);
        for(int i=0;i<16;i++)Trim(span,ghost,new((i-7.5f)*.225f,-.062f,0),new(.215f,.12f,2.63f));
        var deckCollider=span.gameObject.AddComponent<BoxCollider>();
        deckCollider.center=new(0,-.08f,0); deckCollider.size=new(3.64f,.16f,2.61f);
        foreach(int side in new[]{-1,1}){
            Box("EchoRail",new(0,.54f,side*1.24f),new(3.76f,1.08f,.13f),trace,span).GetComponent<Renderer>().enabled=false;
            foreach(float y in new[]{.12f,.58f,1}) Trim(span,trace,new(0,y,side*1.24f),new(3.77f,.073f,.09f));
            foreach(float x in new[]{-.89f,.89f}) Trim(span,trace,new(x,.51f,side*1.24f),new(.093f,1.13f,.094f));
        }
        puzzle.span=span.gameObject;
        puzzle.span.SetActive(false);
    }
}
