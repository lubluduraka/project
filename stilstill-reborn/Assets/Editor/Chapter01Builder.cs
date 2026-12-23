using System;
using System.IO;
using System.Linq;
using MistAndEcho.Core;
using MistAndEcho.Evidence;
using MistAndEcho.Interaction;
using MistAndEcho.Narrative;
using MistAndEcho.Player;
using MistAndEcho.Puzzles;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

// Палитра заполняется при сборке сцены, а не при входе в Play Mode.
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public static partial class Chapter01Builder
{
    public const string ScenePath = "Assets/Scenes/Chapter01_Veil.unity";
    const string AssetDir = "Assets/_Game/Data/Chapter01";
    const string ScreenshotDir = "Logs/Veil";
    const string matDir = AssetDir + "/Materials";
    const string artDir = AssetDir + "/Village";
    static readonly Color ColMistFog = Hex("#93949A");

    static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.gray;

    static T FindGameAsset<T>(string name) where T : Object =>
        AssetDatabase.FindAssets(name, new[] { "Assets/_Game" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => Path.GetFileNameWithoutExtension(p) == name)
            .Select(AssetDatabase.LoadAssetAtPath<T>)
            .First(o => o != null);

    static GameObject Box(string name, Vector3 pos, Vector3 scale, Material mat, Transform parent = null, bool collider = true, Quaternion? rot = null)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        if (rot.HasValue) go.transform.localRotation = rot.Value;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static GameObject Cyl(string name, Vector3 pos, Vector3 scale, Material mat, Transform parent = null, bool collider = false, Quaternion? rot = null)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        if (rot.HasValue) go.transform.localRotation = rot.Value;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace("\\", "/");
        string leaf = Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, leaf);
    }

    static EvidenceItemSO EnsureEvidence(string id, string title, string desc)
    {
        string path = $"{AssetDir}/{id}.asset";
        var existing = AssetDatabase.LoadAssetAtPath<EvidenceItemSO>(path);
        if (existing) return existing;
        var item = ScriptableObject.CreateInstance<EvidenceItemSO>();
        item.itemId = id;
        item.title = title;
        item.description = desc;
        AssetDatabase.CreateAsset(item, path);
        return item;
    }

    [MenuItem("Stilstill/Chapter 01/Build Veil Scene")]
    public static void Build()
    {
        // The west bank and the Lind interior are authored in the scene, not by the legacy generator.
        if (File.Exists(ScenePath) && AssetDatabase.GetDependencies(ScenePath).Contains(AssetDir + "/Veil/WestBank.asset"))
        {
            Debug.Log("Chapter01_Veil: сохранена авторская карта. Для проверки используйте Capture Verification Shots.");
            return;
        }

        EnsureFolder("Assets/Scenes");
        EnsureFolder(AssetDir);
        EnsureFolder(matDir);

        EnsureFolder(artDir);
        MakePalette();
        var matWood = wood;
        var matWoodDark = dark;
        var matStone = stone;
        var matPaper = paper;
        var matMetal = metal;
        var matLamp = bulb;
        var matRoof = roof;
        var matFloor = floor;
        var matPlaster = plaster;
        var matInterior = wallpaper;
        var matBurlap = quilt;
        var matBattery = brass;
        var matEcho = echo;
        var matEchoEdge = echoEdge;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Lighting & Atmosphere (late overcast day, heavy silence)
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.46f, 0.48f, 0.47f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = ColMistFog;
        RenderSettings.fogDensity = 0.021f;

        var sun = new GameObject("Overcast Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = Hex("#FFE3C7");
        sun.intensity = .93f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = .72f;
        sun.shadowBias = .025f;
        sun.shadowNormalBias = .24f;
        sun.transform.rotation = Quaternion.Euler(31f, -56f, 0f);

        // Camera
        var camObj = new GameObject("Main Camera");
        camObj.tag = "MainCamera";
        var cam = camObj.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = ColMistFog;
        cam.allowMSAA = false;
        cam.allowHDR = false;
        camObj.AddComponent<VeilFilm>().film = film;
        cam.fieldOfView = 55f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 340f;
        camObj.AddComponent<AudioListener>();

        // World Root
        var env = new GameObject("Veil_Environment").transform;
        BuildLandscape(env);
        BuildVillage(env);
        BuildCentre(env);
        BuildCourts(env);
        ForestApproach(env);

        // === Stage 1.01: Bus Stop ===
        var stop = new GameObject("01_BusStop").transform;
        stop.SetParent(env, false);
        stop.localPosition = new Vector3(0,0,RoadStart);
        Box("Shelter_Slab", new Vector3(-2.6f, 0.05f, 1.5f), new Vector3(2.6f, 0.1f, 3.8f), matStone, stop);
        Box("Shelter_Back", new Vector3(-3.8f, 1.25f, 1.5f), new Vector3(0.14f, 2.3f, 3.4f), matWoodDark, stop);
        Box("Shelter_SideN", new Vector3(-2.6f, 1.25f, 3.15f), new Vector3(2.4f, 2.3f, 0.14f), matWoodDark, stop);
        // Горизонтальная преграда для камеры: скат блокировал подъём капсулы при шаге с плиты.
        Box("Shelter_Roof", new Vector3(-2.55f, 2.48f, 1.5f), new Vector3(2.9f, 0.07f, 4.0f), matRoof, stop);
        Box("Shelter_Bench", new Vector3(-3.2f, 0.48f, 1.5f), new Vector3(0.55f, 0.08f, 2.4f), matWood, stop);
        Cyl("BusSign_Post", new Vector3(BusSignX, 1.53f, 3.8f), new Vector3(0.08f, 1.53f, 0.08f), matMetal, stop, true);
        DetailStop(stop);
        DressStop(stop, field);
        var stopLampBulb = Box("Stop_Lamp", new Vector3(-2.3f, 2.28f, 1.5f), new Vector3(0.2f, 0.12f, 0.2f), matLamp, stop, false);
        var stopLight = stopLampBulb.AddComponent<Light>();
        stopLight.type = LightType.Point;
        stopLight.color = new Color(1f, 0.85f, 0.58f);
        stopLight.range = 7.5f;
        stopLight.intensity = 1.6f;

        // Channels & Assets
        var overlay = FindGameAsset<BoolEventChannelSO>("OnUIOverlayToggled");
        var promptChannel = FindGameAsset<InteractionPromptEventChannelSO>("OnInteractionPromptChanged");
        var noteChannel = FindGameAsset<NoteEventChannelSO>("OnNoteRequested");
        var flashChannel = FindGameAsset<VoidEventChannelSO>("OnMemoryFlashTriggered");

        var batteryItem = EnsureEvidence("battery", "Батарейка", "Тяжёлая старая батарейка, выпавшая из отголоска тумбы.");
        var drawingItem = EnsureEvidence("alice_drawing", "Обрывок рисунка «ЭЛИС»", "Половина детского рисунка двух детей. На обороте имя: ЭЛИС.");

        // Alice's Envelope on the bus stop bench
        var letterObj = Box("Alice_Envelope", new Vector3(-3.12f, 0.58f, 1.7f), new Vector3(0.32f, 0.04f, 0.22f), matPaper, stop);
        letterObj.transform.localPosition += Vector3.right*.075f;
        ShapeStop(stop);
        var letterInteract = letterObj.AddComponent<ReadableNoteInteractable>();
        letterInteract.ConfigureInline(
            "Прочитать письмо",
            "Письмо из Вейла",
            "Если меня забудут, найди дом.\nЯ оставила тебе кое-что.",
            noteChannel,
            "");

        // === Stage 1.02: Yard Loop + Woodshed + L01/L02 ===
        var yard = new GameObject("02_YardLoop").transform;
        yard.SetParent(env, false);
        Box("Shed_Floor", new Vector3(-12.5f, 0.05f, 21f), new Vector3(4.4f, 0.1f, 3.6f), matFloor, yard);
        Box("Shed_Back", new Vector3(-14.6f, 1.35f, 21f), new Vector3(0.2f, 2.6f, 3.6f), matWood, yard);
        Box("Shed_SideN", new Vector3(-12.5f, 1.35f, 22.7f), new Vector3(4.4f, 2.6f, 0.2f), matWood, yard);
        Box("Shed_SideS", new Vector3(-12.5f, 1.35f, 19.3f), new Vector3(4.4f, 2.6f, 0.2f), matWood, yard);
        Box("Shed_Roof", new Vector3(-12.4f, 2.67f, 21f), new Vector3(4.8f, 0.2f, 4.1f), matRoof, yard, true, Quaternion.Euler(0f, 0f, -3f));
        DetailShed(yard);

        // L01: Mailbox with two scratches
        Cyl("Mailbox_Post", new Vector3(-10.1f, 0.55f, 18.2f), new Vector3(0.08f, 0.55f, 0.08f), matWood, yard, true, Quaternion.Euler(0f, 0f, 8f));
        var l01Obj = Box("L01_Mailbox", new Vector3(-10.02f, 1.15f, 18.2f), new Vector3(0.36f, 0.26f, 0.52f), matMetal, yard, true, Quaternion.Euler(0f, 0f, 8f));
        var l01 = l01Obj.AddComponent<LoreInspectable>();
        l01.loreId = "L01";
        l01.title = "Почтовый ящик с двумя отметками";
        l01.body = "Две маленькие царапины: «Д» и едва заметная «Э». Даниэль: «Зачем я делал две метки?»";
        l01.promptText = "Осмотреть ящик";

        // L02: Height chart inside shed (requires Q on return)
        var l02Visual = Box("L02_HeightChart_Echo", new Vector3(-14.42f, 1.1f, 20.1f), new Vector3(0.06f, 1.3f, 0.35f), matEchoEdge, yard, false);
        var l02Obj = Box("L02_HeightChart_Trigger", new Vector3(-14.35f, 1.1f, 20.1f), new Vector3(0.25f, 1.3f, 0.5f), matWoodDark, yard, true);
        l02Obj.GetComponent<Renderer>().enabled = false;
        var l02 = l02Obj.AddComponent<LoreInspectable>();
        l02.loreId = "L02";
        l02.title = "Детская линейка роста";
        l02.body = "При Q рядом со шкалой Даниэля появляется более низкая: «Э. 10».";
        l02.promptText = "Осмотреть отметки (Q)";
        l02.requiresEcho = true;
        var l02Echo = Group("SecondMeasure", yard, Vector3.zero).gameObject.AddComponent<EchoObject>();
        l02Visual.transform.SetParent(l02Echo.transform, true);
        l02Echo.state = EchoObjectState.EchoHidden;
        l02Echo.echoVisuals = new[] { l02Visual };

        // === Stage 1.03–1.05: Parent's House (Lind Home) ===
        var house = new GameObject("04_LindHouse").transform;
        house.SetParent(env, false);
        Vector3 hc = new Vector3(6f, 0f, 49.5f);
        // Floor & Porch
        Box("House_Floor", new Vector3(hc.x, 0.08f, hc.z), new Vector3(12.4f, 0.16f, 10.4f), matFloor, house);
        Box("House_Porch", new Vector3(hc.x, 0.06f, hc.z - 6.0f), new Vector3(5.2f, 0.12f, 1.8f), matWood, house);
        var porchLamp = Box("Porch_Lamp", new Vector3(hc.x - 1.3f, 2.4f, hc.z - 5.3f), new Vector3(0.2f, 0.14f, 0.2f), matLamp, house, false);
        var porchLight = porchLamp.AddComponent<Light>();
        porchLight.type = LightType.Point;
        porchLight.color = new Color(1f, 0.84f, 0.56f);
        porchLight.range = 8f;
        porchLight.intensity = 1.5f;

        // Outer Walls (with wide south entrance doorway + interior rooms)
        float wh = 3.2f, wy = 1.6f;
        Box("Wall_FrontL", new Vector3(hc.x - 4.0f, wy, hc.z - 5.1f), new Vector3(4.4f, wh, 0.24f), matPlaster, house);
        Box("Wall_FrontR", new Vector3(hc.x + 4.0f, wy, hc.z - 5.1f), new Vector3(4.4f, wh, 0.24f), matPlaster, house);
        Box("Wall_FrontHeader", new Vector3(hc.x, 2.8f, hc.z - 5.1f), new Vector3(3.6f, 0.8f, 0.24f), matPlaster, house);
        Box("Wall_Back", new Vector3(hc.x, wy, hc.z + 5.1f), new Vector3(12.4f, wh, 0.24f), matPlaster, house);
        Box("Wall_Left", new Vector3(hc.x - 6.1f, wy, hc.z), new Vector3(0.24f, wh, 10.4f), matPlaster, house);
        Box("Wall_Right", new Vector3(hc.x + 6.1f, wy, hc.z), new Vector3(0.24f, wh, 10.4f), matPlaster, house);
        // Interior partition between West (Kitchen/Nursery) and East (Living Room), with wide doorway
        Box("Wall_Mid_Back", new Vector3(hc.x + 0.5f, wy, hc.z + 2.6f), new Vector3(0.2f, wh, 5.0f), matInterior, house);
        Box("Wall_Mid_Front", new Vector3(hc.x + 0.5f, wy, hc.z - 3.6f), new Vector3(0.2f, wh, 3.0f), matInterior, house);
        // Partition between Kitchen (front-left) and Nursery (back-left), doorway on right
        Box("Wall_Nursery", new Vector3(hc.x - 3.8f, wy, hc.z + 0.3f), new Vector3(4.6f, wh, 0.2f), matInterior, house);
        // Ceiling / Roof (slightly high so camera stays comfortable inside)
        Box("House_Ceiling", new Vector3(hc.x, 3.35f, hc.z), new Vector3(13.2f, 0.26f, 11.2f), matRoof, house);
        Box("Vestibule",new(7.17f,1.28f,44.29f),new(1.02f,2.31f,.24f),dark,house).GetComponent<Renderer>().enabled=false;
        DetailHouse(house);

        // Kitchen props (L03 two mugs, L06 shopping list)
        Box("Kitchen_Table", new Vector3(hc.x - 3.4f, 0.76f, hc.z - 2.4f), new Vector3(1.8f, 0.08f, 1.0f), matWood, house);
        var l03Obj = Box("L03_TwoMugs", new Vector3(hc.x - 2.82f, 0.89f, hc.z - 2.4f), new Vector3(0.64f, 0.18f, 0.96f), matPaper, house);
        var l03 = l03Obj.AddComponent<LoreInspectable>();
        l03.loreId = "L03";
        l03.title = "Две кружки";
        l03.body = "Одна кружка большая; на маленькой сколот край и нарисована ласточка. «Эта не моя».";
        l03.promptText = "Осмотреть кружки";

        Box("Kitchen_Fridge", new Vector3(hc.x - 5.3f, 0.95f, hc.z - 1.5f), new Vector3(0.8f, 1.8f, 0.8f), matPlaster, house);
        var l06Obj = Box("L06_ShoppingList", new Vector3(hc.x - 4.88f, 1.3f, hc.z - 1.5f), new Vector3(0.06f, 0.34f, 0.24f), matPaper, house);
        var l06 = l06Obj.AddComponent<LoreInspectable>();
        l06.loreId = "L06";
        l06.title = "Семейный список покупок";
        l06.body = NotebookContent.ShoppingList;
        l06.promptText = "Прочитать список";

        // L04: Family photo on hallway dresser
        Box("Hall_Dresser", new Vector3(hc.x - 2.65f, 0.61f, hc.z - 4.4f), new Vector3(1.1f, 0.9f, 0.55f), matWoodDark, house);
        var l04Obj = Box("L04_FamilyPhoto", new Vector3(hc.x - 2.65f, 1.20f, hc.z - 4.4f), new Vector3(0.38f, 0.28f, 0.48f), matPaper, house);
        l04Obj.GetComponent<Renderer>().enabled=false;
        var l04 = l04Obj.AddComponent<LoreInspectable>();
        l04.loreId = "L04";
        l04.title = "Семейная фотография";
        l04.body = "Край снимка выцвел так, будто оттуда вырезали ещё одного человека.";
        l04.promptText = "Осмотреть фотографию";

        // === Nursery (Stage 1.04 — Q1 Echo Cabinet!) ===
        var nurseryLamp = Box("Nursery_Lamp", new Vector3(hc.x - 3.0f, 3.05f, hc.z + 2.8f), new Vector3(0.26f, 0.16f, 0.26f), matLamp, house, false);
        var nLight = nurseryLamp.AddComponent<Light>();
        nLight.type = LightType.Point;
        nLight.color = new Color(1f, 0.87f, 0.64f);
        nLight.range = 8.5f;
        nLight.intensity = 1.9f;

        Box("Nursery_Bed", new Vector3(hc.x - 4.7f, 0.35f, hc.z + 3.6f), new Vector3(1.4f, 0.55f, 2.2f), matWoodDark, house);
        Box("Nursery_Mattress", new Vector3(hc.x - 4.7f, 0.68f, hc.z + 3.6f), new Vector3(1.3f, 0.18f, 2.0f), matBurlap, house, false);

        // Echo Cabinet (EchoAnchored — ONLY visible & interactable while holding Q!)
        var cabinetRoot = new GameObject("Q1_EchoCabinet");
        cabinetRoot.transform.SetParent(house, false);
        cabinetRoot.transform.localPosition = new Vector3(hc.x - 1.5f, 0.16f, hc.z + 4.35f);

        var cabBody = Box("Cabinet_Body_Echo", new Vector3(0f, 0.82f, 0f), new Vector3(1.35f, 1.64f, 0.72f), matEcho, cabinetRoot.transform, true);
        var drawerPivot = new GameObject("Cabinet_Drawer").transform;
        drawerPivot.SetParent(cabinetRoot.transform, false);
        drawerPivot.localPosition = new Vector3(0f, 0.55f, -0.36f);
        var drawerFront = Box("Cabinet_DrawerFront_Echo", new Vector3(0f, 0f, -0.02f), new Vector3(1.18f, 0.34f, 0.06f), matEcho, drawerPivot, false);
        var handle = Box("Cabinet_Handle_Echo", new Vector3(0f, 0f, -0.08f), new Vector3(0.36f, 0.10f, 0.12f), matEchoEdge, drawerPivot, true);

        // Real physical Battery & Drawing dropped when cabinet opens (stay even after Q released!)
        var batteryObj = Box("Pickup_Battery", cabinetRoot.transform.localPosition + new Vector3(0.25f, 0.14f, -0.95f), new Vector3(0.26f, 0.22f, 0.26f), matBattery, house);
        var batteryPickup = batteryObj.AddComponent<EvidencePickupInteractable>();
        batteryPickup.evidenceItem = batteryItem;
        batteryObj.SetActive(false);

        var drawingObj = Box("Pickup_AliceDrawing", cabinetRoot.transform.localPosition + new Vector3(-0.35f, 0.04f, -0.88f), new Vector3(0.36f, 0.04f, 0.26f), matPaper, house);
        var drawingPickup = drawingObj.AddComponent<EvidencePickupInteractable>();
        drawingPickup.evidenceItem = drawingItem;
        drawingObj.SetActive(false);

        var echoCabObj = cabinetRoot.AddComponent<EchoObject>();
        echoCabObj.state = EchoObjectState.EchoAnchored;
        echoCabObj.echoVisuals = new[] { cabBody, drawerFront, handle };
        echoCabObj.stateColliders = new[] { cabBody.GetComponent<Collider>(), handle.GetComponent<Collider>() };

        var cabPuzzle = handle.AddComponent<EchoCabinetPuzzle>();
        cabPuzzle.echoObject = echoCabObj;
        cabPuzzle.batteryPickup = batteryObj;
        cabPuzzle.drawingPickup = drawingObj;
        cabPuzzle.drawerPivot = drawerPivot;

        // === Living Room (Stage 1.05 — Father's Radio) ===
        var lrLamp = Box("Living_Lamp", new Vector3(hc.x + 3.4f, 3.05f, hc.z - 0.5f), new Vector3(0.26f, 0.16f, 0.26f), matLamp, house, false);
        var lrLight = lrLamp.AddComponent<Light>();
        lrLight.type = LightType.Point;
        lrLight.color = new Color(1f, 0.85f, 0.6f);
        lrLight.range = 8.5f;
        lrLight.intensity = 1.6f;

        Box("Living_Table", new Vector3(hc.x + 3.6f, 0.76f, hc.z + 1.2f), new Vector3(1.5f, 0.08f, 0.85f), matWood, house);
        var radioObj = Box("Father_Radio", new Vector3(hc.x + 3.6f, 0.97f, hc.z + 1.2f), new Vector3(0.58f, 0.34f, 0.28f), matMetal, house);
        radioObj.transform.localPosition += Vector3.back*.26f;
        var radio = radioObj.AddComponent<RadioInteractable>();
        radio.batteryItem = batteryItem;

        // === Quiet Alley Backyard (L05 Swing set) ===
        var alley = new GameObject("05_QuietAlley").transform;
        alley.SetParent(env, false);
        Box("Swing_LeftLeg", new Vector3(16.5f, 1.3f, 48.5f), new Vector3(0.14f, 2.6f, 0.14f), matWoodDark, alley);
        Box("Swing_RightLeg", new Vector3(19.5f, 1.3f, 48.5f), new Vector3(0.14f, 2.6f, 0.14f), matWoodDark, alley);
        Box("Swing_TopBar", new Vector3(18.0f, 2.55f, 48.5f), new Vector3(3.3f, 0.14f, 0.14f), matWoodDark, alley);
        var l05Obj = Box("L05_SwingSeat", new Vector3(17.4f, 0.65f, 48.5f), new Vector3(0.65f, 0.12f, 0.38f), matWood, alley);
        var l05 = l05Obj.AddComponent<LoreInspectable>();
        l05.loreId = "L05";
        l05.title = "Качели и два следа";
        l05.body = "На земле две вытоптанные дорожки; одна ведёт к давно убранной второй качели.";
        l05.promptText = "Осмотреть качели";

        Furnish(house, cabBody.transform, drawerFront.transform, l03Obj, radioObj, drawingObj, batteryObj);
        Garden(alley);
        alley.localPosition = new Vector3(-.72f,0,0);
        echoCabObj.ApplyState(false);
        l02Echo.ApplyState(false);

        // Даниэль: один контроллер, дочерняя модель с родными анимациями.
        var player = new GameObject("Player");
        player.tag = "Player";
        player.transform.position = new Vector3(0f, 0.05f, RoadStart);
        var cc = player.AddComponent<CharacterController>();
        cc.minMoveDistance = 0f;
        cc.radius = 0.36f;
        cc.height = 1.78f;
        cc.center = new Vector3(0f, 0.89f, 0f);

        var hero = (GameObject)PrefabUtility.InstantiatePrefab(FindGameAsset<GameObject>("Ashfall"), player.transform);
        var body = hero.GetComponentInChildren<SkinnedMeshRenderer>();
        body.sharedMaterial = coat;
        PrefabUtility.RecordPrefabInstancePropertyModifications(body);

        var controls = FindGameAsset<InputActionAsset>("PlayerInputActions");
        var actions = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(controls)).OfType<InputActionReference>();
        InputActionReference Bind(string key) => actions.First(a => a.action == controls.FindAction("Player/" + key, true));

        var mover = player.AddComponent<ThirdPersonMover>();
        mover.ConfigureInputActions(Bind("Move"), Bind("Sprint"), Bind("Interact"));
        mover.SetCameraTransform(cam.transform);
        mover.SetUIOverlayChannel(overlay);

        var sensor = player.AddComponent<InteractionSensor>();
        sensor.SetPlayerMover(mover);
        sensor.SetCameraTransform(cam.transform);
        sensor.ConfigureChannels(overlay, promptChannel);

        var echoCtrl = player.AddComponent<MemoryFlashController>();
        echoCtrl.controls = controls;
        echoCtrl.overlay = overlay;
        echoCtrl.onMemoryFlashTriggered = flashChannel;
        echoCtrl.echoModeEnabled = true;
        echoCtrl.cooldown = 0f;
        echoCtrl.qUnlocked = false;
        echoCtrl.inputMode = EchoInputMode.Hold;

        var pocket = player.AddComponent<EvidenceInventory>();
        pocket.catalog = new[] { batteryItem, drawingItem };

        // Wire echo refs
        echoCabObj.controller = echoCtrl;
        cabPuzzle.echoController = echoCtrl;
        l02Echo.controller = echoCtrl;
        l02.echoController = echoCtrl;

        // Follow Camera
        var followCam = camObj.AddComponent<SimpleFollowCamera>();
        followCam.target = player.transform;
        followCam.overlay = overlay;
        followCam.targetOffset = new Vector3(0.36f, 1.51f, 0f);
        followCam.distance = 1.94f;
        followCam.pitch = 1.5f;
        cam.transform.rotation = Quaternion.Euler(followCam.pitch, 0, 0);
        cam.transform.position = player.transform.position + followCam.targetOffset - cam.transform.forward * followCam.distance;

        // === Trigger Zones ===
        TriggerZone MakeZone(string name, string id, Vector3 pos, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            var box = go.AddComponent<BoxCollider>();
            box.size = size;
            box.isTrigger = true;
            var z = go.AddComponent<TriggerZone>();
            z.zoneId = id;
            z.oneShot = (id != "exit_to_square");
            return z;
        }

        var zForest = MakeZone("Trigger_ForestPath", "forest_path", new Vector3(2f, 1.5f, 10f), new Vector3(26f, 3f, 2f));
        var zHouse = MakeZone("Trigger_HouseEntry", "house_entry", new Vector3(hc.x, 1.5f, hc.z - 4.3f), new Vector3(3.4f, 3f, 1.5f));
        var zNursery = MakeZone("Trigger_Nursery", "nursery", new Vector3(hc.x - 1.6f, 1.5f, hc.z + 2.2f), new Vector3(3.2f, 3f, 2.8f));
        var zExit = MakeZone("Trigger_ExitToSquare", "exit_to_square", new Vector3(hc.x, 1.5f, hc.z - 8.2f), new Vector3(8f, 3f, 2f));

        // === Chapter One Controller & Dialogue Manager ===
        var systems = new GameObject("Chapter01_Systems");
        var dm = systems.AddComponent<DialogueManager>();
        dm.Configure(null, overlay);

        var ch = systems.AddComponent<ChapterOneController>();
        ch.baseFogColor = ColMistFog;
        ch.baseFogDensity = RenderSettings.fogDensity;
        ch.mover = mover;
        ch.sensor = sensor;
        ch.inventory = pocket;
        ch.echoController = echoCtrl;
        ch.dialogueManager = dm;
        ch.overlay = overlay;
        ch.onNoteRequested = noteChannel;
        ch.onPromptChanged = promptChannel;
        ch.forestPathTrigger = zForest;
        ch.houseEntryTrigger = zHouse;
        ch.nurseryTrigger = zNursery;
        ch.exitToSquareTrigger = zExit;
        ch.echoCabinet = cabPuzzle;
        ch.radio = radio;
        ch.batteryItem = batteryItem;
        ch.loreItems = new[] { l01, l02, l03, l04, l05, l06 };

        var spawn = new GameObject("Spawn_BusStop").transform;
        spawn.position = player.transform.position;
        systems.AddComponent<OutOfBoundsRespawn>().Configure(spawn, cc);

        InstallStory(ch, env);

        // Save Scene & update Build Settings
        if (!EditorSceneManager.SaveScene(scene, ScenePath))
            throw new InvalidOperationException("Failed to save " + ScenePath);

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(ScenePath, true),
            new EditorBuildSettingsScene("Assets/Scenes/MechanicsLab.unity", true)
        };
        AssetDatabase.SaveAssets();
        Debug.Log("CHAPTER 01 SCENE BUILT: " + ScenePath);
    }

    public static void BuildAndCapture()
    {
        Build();
        CaptureShots();
    }

    [MenuItem("Stilstill/Chapter 01/Capture Verification Shots")]
    public static void CaptureShots()
    {
        Directory.CreateDirectory(ScreenshotDir);
        EditorSceneManager.OpenScene(ScenePath);
        var cam = Camera.main;
        if (!cam) throw new InvalidOperationException("No Main Camera in " + ScenePath);

        var hero = GameObject.FindWithTag("Player");
        var animator = hero.GetComponentInChildren<Animator>();
        var clip = animator.runtimeAnimatorController.animationClips.First(c => c.name.Contains("Idle"));
        clip.SampleAnimation(animator.gameObject, .6f);
        var start = hero.transform.position;
        var initial = cam.transform.position;
        var look = cam.transform.forward;
        var fov = cam.fieldOfView;
        var echoes = Object.FindObjectsByType<EchoObject>(FindObjectsInactive.Include);
        try
        {
            Shot(cam, "01_stop.png", initial, initial + look, fov);
            hero.transform.position = new Vector3(1,0,-17);
            Shot(cam, "02_road.png", new(1.5f,1.96f,-20.8f), new(4.5f,.4f,-3), 51);
            hero.transform.position = new Vector3(1,0,24);
            Shot(cam, "03_square.png", new(.8f,2.22f,18.1f), new(-2.2f,5.6f,34), 66);
            hero.transform.position = new Vector3(5,0,39);
            Shot(cam, "04_home.png", new(4,2,34.4f), new(6,1.67f,45), 56);
            hero.transform.position = new Vector3(2.83f,.16f,51.89f);
            foreach(var e in echoes) e.ApplyState(true);
            Shot(cam, "05_nursery.png", new(3.04f,1.8f,50.16f), new(3.48f,1.36f,53.7f), 64);
            foreach(var e in echoes) e.ApplyState(false);
            hero.transform.position = start;
            Shot(cam, "06_yard.png", new(-6,1.65f,17), new(-13,1.3f,21), 58);
            Shot(cam, "07_garden.png", new(15,1.6f,43), new(17,1.25f,48), 56);
            Shot(cam, "08_kitchen.png", new(5.8f,1.8f,49.3f), new(2.4f,1.05f,46.6f), 62);
            var radio = GameObject.Find("Father_Radio").transform;
            Shot(cam, "09_radio.png", radio.position - radio.forward * 1.8f - radio.right * 1.3f + Vector3.up * .63f, radio.position, 54);
            Shot(cam, "10_scarecrow.png", new(5.33f,1.55f,-13.68f), new(7.17f,1.52f,-10), 46);
        }
        finally
        {
            foreach(var e in echoes) e.ApplyState(false);
            hero.transform.position = start;
            cam.transform.SetPositionAndRotation(initial, Quaternion.LookRotation(look));
            cam.fieldOfView = fov;
        }
        Debug.Log("CHAPTER 01 SHOTS CAPTURED TO " + ScreenshotDir);
    }

    static void Shot(Camera cam, string file, Vector3 pos, Vector3 target, float fov)
    {
        cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(target - pos, Vector3.up));
        cam.fieldOfView = fov;
        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
        var prevActive = RenderTexture.active;
        var prevTarget = cam.targetTexture;
        cam.targetTexture = rt;
        RenderTexture.active = rt;
        cam.Render();
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        tex.Apply();
        File.WriteAllBytes(Path.Combine(ScreenshotDir, file), tex.EncodeToPNG());
        cam.targetTexture = prevTarget;
        RenderTexture.active = prevActive;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
    }
}
