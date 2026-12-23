using System.IO;
using System.Linq;
using MistAndEcho.Interaction;
using MistAndEcho.Narrative;
using MistAndEcho.Puzzles;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;

public static partial class Chapter01Builder
{
    const string StoryDir = AssetDir + "/Story/";
    static Material Existing(string name) => AssetDatabase.LoadAssetAtPath<Material>(matDir + "/Veil_" + name + ".mat");

    static Transform Prop(string name, Transform parent, Vector3 position, float angle = 0)
    {
        var root = Group(name, parent, position, angle);
        var model = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(StoryDir + name + ".fbx"), root);
        var renderer = model.GetComponentInChildren<MeshRenderer>();
        renderer.sharedMaterials = renderer.sharedMaterials.Select(m => Existing(m.name switch {
            "Cream" => "Linen", "Glass" => "Glass", "Tyre" => "Crow", "Stripe" => "Enamel",
            "Rear" => "Oxide", "Light" => "LampGlow", "Trim" => "Metal", "Dark" => "WoodDark",
            "Fabric" => "SwallowRibbon", "Patch" => "Cord", "Flap" => "Coat", "Bone" => "Paper",
            "Rust" => "Oxide", "Bark" => "Bark", _ => "Wood"
        })).ToArray();
        return root;
    }

    static GameObject Print(Transform parent, string name, Vector3 position, float w, float h, float angle = 0, float pitch = 0)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localRotation = Quaternion.Euler(pitch, angle, 0);
        go.transform.localScale = new(w,h,1);
        var mat = new Material(Shader.Find("Stilstill/VeilMatte")) {
            mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(StoryDir + name + ".png")
        };
        mat.SetFloat("_Glow", .17f);
        go.GetComponent<Renderer>().sharedMaterial = Bake(mat, StoryDir + name + ".mat");
        return go;
    }

    static void InstallStory(ChapterOneController ch, Transform env)
    {
        // Step-up clearance is tested against the sloping roof while leaving the shelter.
        ch.mover.GetComponent<CharacterController>().stepOffset = .16f;
        var stop = env.Find("01_BusStop");
        ch.envelope = stop.GetComponentInChildren<ReadableNoteInteractable>();
        ch.radio.drawingItem = ch.inventory.catalog.Single(item => item.itemId == "alice_drawing");
        foreach (var text in stop.GetComponentsInChildren<TextMesh>()) text.gameObject.SetActive(false);
        var plaque = Print(stop,"Lind",new(-1.29f,2.49f,-.673f),1.22f,.312f);
        plaque.name = "StopName";
        plaque.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(CentreDir + "VillageNameSign.mat");
        ch.busPath = new Vector3[27];
        for (int i=0; i<ch.busPath.Length; i++)
        {
            float z = -143f - i * 2f;
            float x = Lane(z) + 1.45f;
            float tDown = Clamp01((-183f - z) / 13f);
            float y = (z >= -183f ? Height(x, z) : 5f - 2.8f * tDown * tDown * (3f - 2f * tDown)) - .02f;
            ch.busPath[i] = new(x, y, z);
        }
        ch.departingBus = Prop("LastBus",env,ch.busPath[0]);
        var pack = Prop("Satchel",ch.mover.transform,new(0,1.235f,-.191f),180);
        pack.SetParent(ch.mover.GetComponentsInChildren<Transform>().Single(b => b.name == "spine.002"),true);
        ForestShore(env);
        var bend = env.Find("SouthRoad/BendSign");
        if (bend)
        {
            var woodPart = bend.Find("BendSign_Veil_WoodDark");
            var polePart = bend.Find("Pole");
            if (woodPart) woodPart.localPosition += Vector3.forward * .105f;
            if (polePart) polePart.localPosition += Vector3.forward * .105f;
        }
        var smoke = env.Find("Pasture/Pasture_Veil_Smoke");
        if (smoke) smoke.gameObject.SetActive(false);
        var postalDir = env.Find("VeilCentre/PostalDirections");
        if (postalDir) postalDir.gameObject.SetActive(false);
        var post = env.Cast<Transform>().FirstOrDefault(t => t.name=="Waypost" && t.position.z>20);
        if (post) post.gameObject.SetActive(false);
        // Placed at southeastern dead-end so Denis's MarketCourt loop and BrokenBridge approach stay completely clear.
        var gate = Prop("Crossing",env,new(21.5f,.04f,12.8f),-25);
        var barrier = gate.gameObject.AddComponent<BoxCollider>();
        barrier.center = new(0,1,0); barrier.size = new(4.86f,.86f,.22f);
        Print(gate,"Closed",new(0,.98f,-.136f),1.69f,.38f);
        var direction = Group("SchoolTurn",env,new(10.49f,.13f,29.63f),-26);
        Box("Pole",new(0,1,0),new(.096f,2.06f,.096f),Existing("WoodDark"),direction);
        Trim(direction,Existing("Oxide"),new(0,1.88f,-.105f),new(1.82f,.42f,.095f));
        Print(direction,"School",new(0,1.88f,-.156f),1.76f,.37f);
        foreach(Transform t in env.Find("Woodland"))
        {
            var p = t.position;
            // Move each tree together with its separate trunk collider, away from pavement and barrels.
            if (Abs(p.x-8.15f)<.01f && Abs(p.z-25.9f)<.01f) t.position = new(9.4f,Height(9.4f,14.4f)-.13f,14.4f);
            if (Abs(p.x+6)<.01f && Abs(p.z-39)<.01f) t.position = new(-7.93f,-.13f,39.8f);
            if (Abs(p.x+5.3f)<.01f && Abs(p.z-29.9f)<.01f) t.position = new(-7.49f,-.13f,23.64f);
        }
        var house = env.Find("04_LindHouse");
        Print(house,"Lind",new(4.795f,1.52f,44.207f),.61f,.195f);
        var coat = Prop("WinterCoat",house,new(6.99f,.16f,51.25f),-90);
        var closet = coat.gameObject.AddComponent<BoxCollider>();
        closet.size = new(1.26f,2.07f,.73f); closet.center=new(0,1.03f,-.05f);
        coat.gameObject.AddComponent<HomeObservation>().chapter = ch;
        // The child's picture hangs on the kitchen side of the nursery partition, clear of the doorway.
        foreach(Transform child in house)
        {
            var p = child.localPosition;
            if (child.name == "Trim" && p.z is > 49.62f and < 49.68f && p.x is > 4.5f and < 5.3f)
                child.gameObject.SetActive(false);
        }
        var page = Print(house,"Together",new(3.84f,1.56f,49.683f),1.03f,.63f);
        page.AddComponent<BoxCollider>().size=new(1,1,.034f);
        var observation = page.AddComponent<HomeObservation>();
        observation.chapter = ch; observation.isDrawing = true;
        var paper = ch.echoCabinet.drawingPickup.transform;
        foreach(Transform stroke in paper) stroke.gameObject.SetActive(false);
        Print(paper,"Fragment",new(0,.54f,0),.99f,.99f,0,90);
        var list = house.Find("L06_ShoppingList");
        Print(list,"List",new(.52f,0,0),.97f,.99f,-90);
        var normal = Print(house,"Family",new(3.35f,1.21f,45.185f),.38f,.278f,180);
        var other = Print(house,"Outline",new(3.35f,1.21f,45.185f),.38f,.278f,180);
        ch.photoEcho = Group("MissingFace",house,Vector3.zero).gameObject.AddComponent<EchoObject>();
        ch.photoEcho.controller=ch.echoController;
        ch.photoEcho.state=EchoObjectState.EchoHidden;
        ch.photoEcho.echoJitterAmplitude=0;
        ch.photoEcho.echoVisuals=new[] {other};
        ch.photoEcho.presentVisualsToHide=new[] {normal};
        ch.photoEcho.ApplyState(false);
        var yard=env.Find("02_YardLoop");
        ch.measureEcho=yard.Find("SecondMeasure").GetComponent<EchoObject>();
        Print(ch.measureEcho.echoVisuals[0].transform,"Measure",new(.54f,0,0),.94f,.99f,-90);
        ch.nurseryTrigger.transform.position = new(3.24f,1.55f,52.4f);
        ch.nurseryTrigger.GetComponent<BoxCollider>().size = new(6.18f,3,3.8f);
        ch.exitToSquareTrigger.transform.position = new(2,1.5f,33);
        ch.exitToSquareTrigger.GetComponent<BoxCollider>().size = new(21.7f,3,14.7f);
        InstallPolishProps(ch, env);
    }

    static void InstallPolishProps(ChapterOneController ch, Transform env)
    {
        var terrain = env.Find("VeilMeadow");
        var ground = terrain ? terrain.GetComponent<MeshCollider>() : null;
        float GroundY(float x, float z) => ground && ground.Raycast(new Ray(new(x, 30f, z), Vector3.down), out var hit, 45f)
            ? hit.point.y : Height(x, z);

        // 1. Roadside bicycle (Г01.02) on right verge, clear of road & departing bus
        float bx = Lane(-102f) + 3.65f;
        var bike = Prop("Bicycle", env, new Vector3(bx, GroundY(bx, -102f), -102f), -14f);
        bike.localRotation *= Quaternion.Euler(0f, 0f, -14f);
        var bikeCol = bike.gameObject.AddComponent<BoxCollider>();
        bikeCol.center = new Vector3(0f, 0.52f, 0f);
        bikeCol.size = new Vector3(0.45f, 1.04f, 1.55f);
        var bikeObs = bike.gameObject.AddComponent<HomeObservation>();
        bikeObs.chapter = ch;
        bikeObs.customPrompt = "Осмотреть велосипед";
        bikeObs.customSubtitle = "Брошен прямо у обочины. Цепь вся в ржавчине.";
        bikeObs.observationFlag = "SawBicycle";

        // 2. Wet firewood stack & axe (Г01.02) on left verge
        float fx = Lane(-36f) - 3.65f;
        var woodPile = Prop("FirewoodAxe", env, new Vector3(fx, GroundY(fx, -36f), -36f), 28f);
        var woodCol = woodPile.gameObject.AddComponent<BoxCollider>();
        woodCol.center = new Vector3(0.15f, 0.42f, 0f);
        woodCol.size = new Vector3(1.55f, 0.85f, 0.72f);
        var woodObs = woodPile.gameObject.AddComponent<HomeObservation>();
        woodObs.chapter = ch;
        woodObs.customPrompt = "Осмотреть поленницу";
        woodObs.customSubtitle = "Дрова ещё не сгнили. Как будто кололи совсем недавно.";
        woodObs.observationFlag = "SawFirewood";

        // 3. Swaying open shutter on village corner facing the square
        var shutterRoot = Group("SwayShutter", env, new Vector3(-6.2f, 1.95f, 34.4f), 22f);
        Box("ShutterLeaf", new Vector3(0.28f, 0f, 0f), new Vector3(0.56f, 1.18f, 0.06f), Existing("Boards"), shutterRoot);
        Trim(shutterRoot, Existing("Metal"), new Vector3(0.05f, 0.35f, 0.035f), new Vector3(0.16f, 0.06f, 0.02f));
        Trim(shutterRoot, Existing("Metal"), new Vector3(0.05f, -0.35f, 0.035f), new Vector3(0.16f, 0.06f, 0.02f));

        // 4. Lind House lived-in details (Г01.03), all clear of doorways & L03/L04/L06/Radio
        var house = env.Find("04_LindHouse");
        if (!house) return;

        // Wall clock on kitchen/hall partition facing south (-Z)
        var clock = Group("WallClock", house, new Vector3(4.35f, 2.08f, 49.65f));
        Box("ClockFrame", Vector3.zero, new Vector3(0.38f, 0.38f, 0.08f), Existing("WoodDark"), clock);
        Box("ClockDial", new Vector3(0f, 0f, -0.044f), new Vector3(0.30f, 0.30f, 0.01f), Existing("Paper"), clock);
        var hand = Group("WallClockHand", clock, new Vector3(0f, 0f, -0.055f));
        Trim(hand, Existing("Crow"), new Vector3(0f, 0.06f, 0f), new Vector3(0.02f, 0.12f, 0.01f));
        Trim(clock, Existing("Crow"), new Vector3(0.035f, 0.02f, -0.053f), new Vector3(0.08f, 0.022f, 0.01f));
        var clockCol = clock.gameObject.AddComponent<BoxCollider>();
        clockCol.size = new Vector3(0.42f, 0.42f, 0.14f);
        var clockObs = clock.gameObject.AddComponent<HomeObservation>();
        clockObs.chapter = ch;
        clockObs.customPrompt = "Осмотреть настенные часы";
        clockObs.customSubtitle = "Стрелки идут… значит, завод ещё не кончился.";
        clockObs.observationFlag = "SawClock";

        // Worn boots & folded umbrella tucked by vestibule wall (clear of front doorway)
        var boots = Group("PorchBoots", house, new Vector3(4.15f, 0.16f, 44.82f));
        for (int i = -1; i <= 1; i += 2)
        {
            Box("BootFoot", new Vector3(i * 0.11f, 0.055f, 0.04f), new Vector3(0.11f, 0.11f, 0.28f), Existing("Crow"), boots);
            Box("BootShaft", new Vector3(i * 0.11f, 0.18f, -0.03f), new Vector3(0.105f, 0.19f, 0.12f), Existing("WoodDark"), boots);
        }
        Trim(boots, Existing("Enamel"), new Vector3(-0.30f, 0.42f, -0.08f), new Vector3(0.06f, 0.84f, 0.06f), 0f, -12f);
        Trim(boots, Existing("WoodDark"), new Vector3(-0.32f, 0.85f, -0.17f), new Vector3(0.04f, 0.12f, 0.04f), 0f, -12f);

        // Weathered kettle on kitchen table away from L03 mugs
        var kettle = Group("KitchenKettle", house, new Vector3(3.62f, 0.94f, 47.42f));
        Cyl("KettleBody", new Vector3(0f, 0.10f, 0f), new Vector3(0.22f, 0.18f, 0.22f), Existing("Metal"), kettle);
        Cyl("KettleLid", new Vector3(0f, 0.20f, 0f), new Vector3(0.14f, 0.03f, 0.14f), Existing("Metal"), kettle);
        Trim(kettle, Existing("Crow"), new Vector3(0f, 0.25f, 0f), new Vector3(0.16f, 0.03f, 0.03f));
        Trim(kettle, Existing("Metal"), new Vector3(0.12f, 0.12f, 0f), new Vector3(0.11f, 0.035f, 0.035f), 0f, 0f);

        // Open book on living room table beside Father's radio
        var book = Group("LivingBook", house, new Vector3(9.12f, 0.95f, 50.32f), -18f);
        Box("BookCover", new Vector3(0f, 0.015f, 0f), new Vector3(0.32f, 0.025f, 0.23f), Existing("WoodDark"), book);
        Box("BookPages", new Vector3(0f, 0.032f, 0f), new Vector3(0.29f, 0.02f, 0.20f), Existing("Paper"), book);
        Trim(book, Existing("WoodDark"), new Vector3(0f, 0.043f, 0f), new Vector3(0.012f, 0.008f, 0.205f));
    }

    static void ForestShore(Transform env)
    {
        // Sparse heights baked from the Blender shore over the existing road grid.
        var terrain = env.Find("VeilMeadow");
        var mesh = terrain.GetComponent<MeshFilter>().sharedMesh;
        var vertices = mesh.vertices;
        using (var file = new BinaryReader(File.OpenRead(StoryDir + "Shore.bytes")))
            while (file.BaseStream.Position < file.BaseStream.Length) vertices[file.ReadInt32()].y = file.ReadSingle();
        mesh.vertices=vertices;
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        var ground = terrain.GetComponent<MeshCollider>();
        ground.sharedMesh=null; ground.sharedMesh=mesh;
        var lake = Prop("Waterline",env,new(21,-.57f,-79));
        lake.GetComponentInChildren<MeshRenderer>().sharedMaterial = Existing("Stream");
        var road = env.Find("SouthRoad");
        float Y(Vector3 p) => ground.Raycast(new Ray(new(p.x,30,p.z),Vector3.down),out var hit,40) ? hit.point.y : 0;
        foreach(Transform tree in road.Find("SouthWoods"))
        {
            var p=tree.position;
            if (p.z is < -94 or > -64 || p.x < Lane(p.z) + 4) continue;
            p.y=Y(p)-.13f;
            tree.position=p;
            if (p.y < -.57f) tree.gameObject.SetActive(false);
        }
        foreach (var name in new[]{"SouthGrass1","SouthStone1","SouthGrass2","SouthStone2"})
        {
            var plants=road.Find(name).GetComponent<MeshFilter>().sharedMesh;
            var points=plants.vertices;
            for(int i=0;i<points.Length;i++)
            {
                var p=points[i];
                if (p.z is < -94 or > -64 || p.x < Lane(p.z)+3) continue;
                points[i].y+=Y(p)-Height(p.x,p.z);
            }
            plants.vertices=points;
            EditorUtility.SetDirty(plants);
        }
        var fence=Group("ForestRail",road,Vector3.zero);
        void Span(Vector3 a,Vector3 b)
        {
            var delta=b-a;
            var segment=Prop("Boundary",fence,(a+b)*.5f);
            segment.right=delta.normalized;
            segment.localScale=new(delta.magnitude,1,1);
        }
        foreach(Transform limit in road)
        {
            if(limit.name!="ForestLimit" || limit.position.z < RoadStart-11) continue;
            var col=limit.GetComponent<BoxCollider>();
            float length=col.size.z-.5f;
            int count=CeilToInt(length/2.5f);
            Vector3 last=default;
            for(int j=0;j<=count;j++)
            {
                var p=limit.position+limit.forward*(length*(j/(float)count-.5f));
                p.y=Y(p);
                if(j>0 && p.y>-.6f && last.y>-.6f) Span(last,p);
                last=p;
            }
        }
        Batch(fence);
    }
}
