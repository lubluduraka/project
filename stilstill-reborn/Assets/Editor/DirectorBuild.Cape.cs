using System.Collections.Generic;
using System.IO;
using System.Linq;
using MistAndEcho.Narrative;
using UnityEditor;
using UnityEngine;

public static partial class DirectorBuild
{
    [System.Serializable] class CapeSpan { public float start, length; }
    [System.Serializable] class CapePlace { public float[] o; public float yaw; }
    [System.Serializable] class CapeData { public Block[] solid; public CapePlace shelter; }

    static readonly Vector3 QuayStart = new(25.5f, -.75f, -8.8f), QuayWay = new(.2791f, 0, -.9602f), QuayRight = new(-.9602f, 0, -.2791f);
    static Vector3 OnQuay(float t, float side = 0, float up = 0) => QuayStart + QuayWay * t + QuayRight * side + Vector3.up * up;
    const float QuayYaw = 73.79f, WalkYaw = 163.79f;

    static Transform Leaf(string name, Transform parent, Vector3 at, float yaw, Vector2 size, string material, bool memory = false)
    {
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.DestroyImmediate(quad.GetComponent<Collider>());
        quad.name = name;
        quad.transform.SetParent(parent, false);
        quad.transform.localPosition = at;
        quad.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        quad.transform.localScale = new Vector3(size.x, size.y, 1);
        var view = quad.GetComponent<MeshRenderer>();
        view.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Home + "Materials/" + material + ".mat");
        view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return quad.transform;
    }

    [MenuItem("Tools/Veil/Режиссёрская версия/3. Набережная и мыс")]
    public static string Cape()
    {
        var root = Root("06_Cape", StationZero);
        var stage = root.gameObject.AddComponent<CapeStage>();
        var m = Place("Cape", root);
        string json = File.ReadAllText(Source + "Export/Cape.json");
        var data = JsonUtility.FromJson<CapeData>(json);
        var solids = new GameObject("Solids").transform;
        solids.SetParent(root, false);
        foreach (var b in data.solid) Solid(solids, b.tag, L(b.c[0], b.c[1], b.c[2]), L(b.s[0], b.s[1], b.s[2]));
        Shadowless(m, "CapeGrass", "N_Flame");

        // Пролёты
        float[] from = { 0, 23, 46.5f }, length = { 14, 14.5f, 16.192f };
        for (int s = 0; s < 3; s++)
        {
            var span = new GameObject("Span " + s).transform;
            span.SetParent(root, false);
            span.localPosition = OnQuay(from[s] + length[s] * .5f);
            span.localRotation = Quaternion.Euler(0, QuayYaw, 0);
            var memory = new GameObject("Stones " + s).transform;
            memory.SetParent(root, false);
            for (int i = 0; i < 12; i++)
            {
                var block = Part(m, "Blk_" + s + "_" + i.ToString("00"));
                block.SetParent(memory, true);
                var tread = Solid(block, "Tread", new Vector3(0, -.23f, 0), new Vector3(length[s] / 12 + .02f, .46f, 2.4f), "Stone", QuayYaw);
                stage.blocks[s * 12 + i] = block;
                stage.tread[s * 12 + i] = tread;
            }
            var form = memory.gameObject.AddComponent<MemoryForm>();
            form.becomesReal = true; form.sway = 0; form.fade = 0; form.amber = .45f; form.leave = .75f;
            stage.stone[s] = form;
            stage.spans[s] = span;
            stage.lengths[s] = length[s];
            foreach (bool front in new[] { true, false })
            {
                var wall = Solid(span, front ? "Edge ahead" : "Edge behind", Vector3.zero, new Vector3(.2f, 2.4f, 2.6f));
                if (front) stage.ahead[s] = wall; else stage.behind[s] = wall;
            }
            foreach (float side in new[] { -1.32f, 1.32f }) Solid(span, "Water", new Vector3(0, .9f, side), new Vector3(length[s], 2.4f, .2f));
            stage.rings[s] = Part(m, "N_Ring_" + s);
        }
        // Площадки и спуск
        foreach (var (a, b, half) in new[] { (14f, 23f, 2.5f), (37.5f, 46.5f, 2.5f), (62.64f, 65.09f, 1.5f) })
        {
            float mid = (a + b) * .5f;
            Solid(root, "Platform", OnQuay(mid, 0, -.4f), new Vector3(b - a, .8f, half * 2), "Stone", QuayYaw);
            if (half < 2) continue;
            foreach (float side in new[] { -1f, 1f })
            {
                Solid(root, "Water", OnQuay(mid, side * (half + .1f), .9f), new Vector3(b - a, 2.4f, .2f), "Stone", QuayYaw);
                foreach (float end in new[] { a, b })
                    Solid(root, "Water", OnQuay(end, side * (half + 1.32f) * .5f, .9f), new Vector3(.2f, 2.4f, half - 1.32f), "Stone", QuayYaw);
            }
        }
        // Нижняя площадка у станции: вода вокруг
        foreach (var (c, z) in new[] { (new Vector3(27.65f, .2f, -4.6f), new Vector3(.2f, 2.8f, 10)), (new Vector3(22.35f, .2f, -9.35f), new Vector3(3.8f, 2.8f, .2f)), (new Vector3(27.35f, .2f, -9.35f), new Vector3(1.1f, 2.8f, .2f)) })
            Solid(root, "Water", c, z);

        var ground = Part(m, "CapeGround").gameObject.AddComponent<MeshCollider>();
        ground.sharedMaterial = Surface("Grass");
        Part(m, "CapeRocks").gameObject.AddComponent<MeshCollider>().sharedMaterial = Surface("Stone");
        // Границы тропы: ширина земли, дальше камни и вода
        var path = ReadPath(json);
        stage.trail = path.Select(p => new Vector3(p.x, p.y, p.z)).ToArray();
        for (int i = 0; i + 3 < path.Count; i += 3)
        {
            Vector3 a = path[i], b = path[i + 3], way = b - a, side = Vector3.Cross(Vector3.up, way).normalized;
            float yaw = Quaternion.LookRotation(new Vector3(way.x, 0, way.z)).eulerAngles.y;
            foreach (float k in new[] { -1f, 1f })
            {
                Vector3 p = a + side * k * (path[i].w + .7f), q = b + side * k * (path[i + 3].w + .7f), edge = q - p;
                if (i == 0) continue;
                float turn = Quaternion.LookRotation(new Vector3(edge.x, 0, edge.z)).eulerAngles.y;
                Solid(root, "Shore", (p + q) * .5f + Vector3.up * .8f, new Vector3(.2f, 4.4f, new Vector2(edge.x, edge.z).magnitude + .25f), "Stone", turn);
            }
        }
        // От спуска к началу границ
        foreach (float k in new[] { -1f, 1f })
        {
            Vector3 a = OnQuay(62.7f, k * 1.6f), side = Vector3.Cross(Vector3.up, (Vector3)(path[6] - path[3])).normalized, b = (Vector3)path[3] + side * k * (path[3].w + .7f);
            Vector3 edge = b - a;
            Solid(root, "Shore", (a + b) * .5f + Vector3.up * .8f, new Vector3(.2f, 4.4f, new Vector2(edge.x, edge.z).magnitude + .2f), "Stone", Quaternion.LookRotation(new Vector3(edge.x, 0, edge.z)).eulerAngles.y);
        }

        // Те, кто шёл первым
        var walkers = new GameObject("Walkers").transform;
        walkers.SetParent(root, false);
        walkers.localPosition = OnQuay(19.4f);
        walkers.localRotation = Quaternion.Euler(0, WalkYaw, 0);
        var mara = Ghost("MaraWalk", walkers, new Vector3(.45f, 0, .75f), -4, .75f);
        var alice = Ghost("AliceLead", walkers, new Vector3(-.35f, 0, 0), 6, .5f);
        var mikkel = Ghost("MikkelWalk", walkers, new Vector3(-.2f, 0, -.85f), 0, .5f);
        stage.walkers = walkers;
        stage.walkerForms = new[] { mara, alice, mikkel };
        stage.lantern = Lamp(walkers, "Lantern light", new Vector3(.75f, .85f, 1.1f), "#FFB765", 1.5f, 9);

        // Укрытие
        var house = new GameObject("Shelter space").transform;
        house.SetParent(root, false);
        house.localPosition = L(data.shelter.o[0], data.shelter.o[1], data.shelter.o[2]);
        house.localRotation = Quaternion.Euler(0, 14, 0);
        stage.shelter = house;
        Solid(house, "Floor", new Vector3(0, .05f, 0), new Vector3(3.3f, .15f, 5.4f), "Wood");
        Solid(house, "Step", new Vector3(-1.85f, -.02f, 0), new Vector3(.5f, .15f, 5.4f), "Wood");
        Solid(house, "Back", new Vector3(1.66f, 1.2f, 0), new Vector3(.12f, 2.6f, 5.2f), "Wood");
        foreach (float s in new[] { -2.6f, 2.6f }) Solid(house, "Side", new Vector3(0, 1.2f, s), new Vector3(3.1f, 2.6f, .12f), "Wood");
        Solid(house, "Table", new Vector3(.62f, .47f, 0), new Vector3(.84f, .8f, 1.66f), "Wood");
        foreach (float s in new[] { -1.56f, 1.56f }) Solid(house, "Bench", new Vector3(1.28f, .4f, s), new Vector3(.42f, .55f, 1.5f), "Wood");

        for (int i = 0; i < 3; i++)
        {
            Vector3 strip = new(1.5625f, 1.7125f - i * .25f, 0);
            Leaf("Strip " + i, house, strip, 90, new Vector2(1.2f, .164f), "Decal_NameEmpty");
            stage.names[i] = Leaf("Name " + i, house, strip + Vector3.left * .0016f, 90, new Vector2(1.2f, .164f), "Decal_Name" + i);
            var ghost = Leaf("Name echo " + i, house, strip + Vector3.left * .0012f, 90, new Vector2(1.2f, .164f), "Decal_Name" + i).gameObject.AddComponent<MemoryForm>();
            ghost.sway = 0; ghost.fade = 0; ghost.amber = .35f; ghost.presence = .72f;
            stage.ghostNames[i] = ghost;
        }
        stage.birdNote = Leaf("Bird note", house, new Vector3(1.548f, 1.90f, -.40f), 90, new Vector2(.30f, .22f), "Decal_BirdNote").gameObject;
        stage.birdNote.transform.localRotation = Quaternion.Euler(0, 90, -5);
        const float top = .785f;
        stage.gifts[0] = Keep("Table token", house, new Vector3(.45f, top, .48f), 100, "K_Token").gameObject;
        stage.gifts[1] = Keep("Table whistle", house, new Vector3(.50f, top, .02f), 60, "K_Whistle").gameObject;
        stage.gifts[2] = Keep("Table register", house, new Vector3(.56f, top, -.46f), 96, "K_Register", "K_RegisterLabel").gameObject;
        stage.flame = Part(m, "N_Flame").gameObject;
        stage.shelterLight = Lamp(house, "Candle", new Vector3(.42f, 1.08f, .60f), "#FFB566", 0, 7.5f, true);

        stage.aliceSit = Ghost("AliceSit", house, new Vector3(1.05f, .13f, -.02f), 270, .55f);
        stage.mikkel = Ghost("MikkelSit", house, new Vector3(1.05f, .13f, -.95f), 276, .5f);
        stage.mara = Ghost("MaraSit", house, new Vector3(1.05f, .13f, 1.10f), 262, .6f);
        stage.aliceLead = Ghost("AliceLead", house, new Vector3(-.15f, .13f, -1.25f), 270, .55f);
        stage.aliceStand = Ghost("AliceStand", house, new Vector3(-.75f, .13f, -1.15f), 276, .55f);

        // Верёвка поперёк тропы: два столбика и пеньковый трос из лагеря
        stage.rope = Barrier(root, path[37]);

        for (int i = 0; i < 3; i++)
            Point(stage, "ring" + i, root.InverseTransformPoint(stage.rings[i].position) + Vector3.up * .12f, "Потянуть кольцо", "Pull the ring", 1.6f, true, size: new Vector3(.6f, .8f, .6f), hand: stage.rings[i]);
        Vector3 Out(float x, float y, float z) => root.InverseTransformPoint(house.TransformPoint(x, y, z));
        Point(stage, "names", Out(.12f, 1.15f, 0), "Вписать имена", "Write the names", size: new Vector3(.4f, .9f, 1.5f));
        Point(stage, "hand", Out(.12f, 1.05f, -.05f), "Взять её за руку", "Take her hand", .9f, true, size: new Vector3(.4f, .9f, 1.2f));
        Point(stage, "pin", Out(.12f, 1.15f, -.35f), "Приколоть рисунок", "Pin the drawing", 1.3f, true, size: new Vector3(.4f, .9f, 1.4f));
        Point(stage, "rope", (Vector3)path[37] + Vector3.up * .75f, "Отвязать верёвку", "Untie the rope", 1.1f, size: new Vector3(1.6f, .9f, 1.6f), hand: null);
        Point(stage, "L31", OnQuay(17.45f, -1.85f, .45f), "Осмотреть камень", "Inspect the stone", examine: true, size: new Vector3(.8f, .9f, .8f));
        Point(stage, "L32", OnQuay(40, 1.9f, .6f), "Осмотреть верёвку", "Inspect the rope", examine: true, size: new Vector3(.7f, .9f, .7f));
        Point(stage, "L33", new Vector3(27.25f, -.1f, -7.6f), "Смотреть на воду", "Look at the water", 0, true, true, new Vector3(.7f, .9f, .9f));
        Point(stage, "L34", Out(1.15f, .62f, 1.5f), "Осмотреть скамью", "Inspect the bench", examine: true, size: new Vector3(.6f, .6f, .8f));
        Point(stage, "L35", Out(1.1f, .32f, -1.7f), "Заглянуть под сиденье", "Look under the seat", 0, true, true, new Vector3(.6f, .5f, .8f));

        // Отражение того, кого на берегу нет
        var twin = Ghost("DanStand", root, new Vector3(30.4f, -1.48f, -11.6f), 300, .1f);
        twin.transform.localScale = new Vector3(1, -1, 1);
        twin.cold = .5f; twin.fade = 0; twin.sway = .03f;
        Trace(root, "cape_double", new Vector3(30.4f, -1.4f, -11.6f), 9, 0, "SouthServiceGateOpen,!FinalAnchorsFixed", "", "", "Chapter01/BridgeWaterCue", twin);

        ClearShore();
        Save();
        return "cape: points " + root.GetComponentsInChildren<StoryPoint>().Length + ", trail " + path.Count;
    }

    static List<Vector4> ReadPath(string json)
    {
        int i = json.IndexOf("\"path\":"), depth = 0, j = json.IndexOf('[', i);
        int k = j;
        do { if (json[k] == '[') depth++; if (json[k] == ']') depth--; k++; } while (depth > 0);
        var numbers = json.Substring(j, k - j).Replace("[", "").Replace("]", "").Split(',').Select(s => float.Parse(s.Trim(), System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        var path = new List<Vector4>();
        for (int n = 0; n + 3 < numbers.Length; n += 4) path.Add(new Vector4(numbers[n], numbers[n + 2], numbers[n + 1], numbers[n + 3]));
        return path;
    }

    static GameObject Barrier(Transform root, Vector4 at)
    {
        var owner = new GameObject("Rope across the path").transform;
        owner.SetParent(root, false);
        owner.localPosition = (Vector3)at;
        var box = Solid(owner, "Closed", Vector3.up * 1f, new Vector3(9, 2.6f, .3f), "Wood", 32);
        var mats = new[] { "Veil_Bark", "Veil_Cord" }.Select(n => AssetDatabase.LoadAssetAtPath<Material>(Mats + n + ".mat")).ToArray();
        var set = Place("RopeGate", owner, Vector3.zero, 32);
        return owner.gameObject;
    }

    // Невидимое кольцо старых скал стояло там, где теперь мыс.
    static void ClearShore()
    {
        var land = new Bounds(new Vector3(293.5f, 4, 99), new Vector3(31, 16, 46));
        foreach (var view in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
        {
            string top = view.transform.root.name;
            if (top is "05_Station" or "06_Cape" || !land.Contains(view.bounds.center) || view.bounds.size.magnitude > 16 || view.name.StartsWith("Veil_Glass")) continue;
            Debug.Log("мыс накрывает: " + top + "/" + view.name + " " + view.bounds.center.ToString("F0"));
            view.gameObject.SetActive(false);
        }
    }

    [MenuItem("Tools/Veil/Режиссёрская версия/4. Возвращение")]
    public static string Return()
    {
        var root = Root("07_Return", Vector3.zero);
        var stage = root.gameObject.AddComponent<ReturnStage>();
        stage.arrival = new GameObject("Arrival").transform;
        stage.arrival.SetParent(root, false);
        stage.arrival.SetPositionAndRotation(new Vector3(2, .16f, 9), Quaternion.identity);
        stage.stop = new GameObject("Bus stop").transform;
        stage.stop.SetParent(root, false);
        stage.stop.position = new Vector3(-2.4f, 0, -156.6f);
        var board = Place("SquareBoard", root, new Vector3(1.2f, .06f, 38.7f), 0);
        stage.stand = board.gameObject;
        Solid(board, "Board", new Vector3(0, 1, 0), new Vector3(2.2f, 2.1f, .3f), "Wood");
        stage.list = Part(board, "D_SquareList").gameObject;
        var strip = Part(board, "I_FourthStrip").gameObject.AddComponent<MemoryForm>();
        strip.sway = 0; strip.fade = 0; strip.cold = .35f; strip.amber = .2f;
        stage.fourth = strip;
        var paper = Bounds(stage.list.transform);
        var photo = AssetDatabase.LoadAssetAtPath<Material>(Home + "Materials/Decal_Photo.mat");
        if (!photo) { photo = new Material(AssetDatabase.LoadAssetAtPath<Material>(Home + "Materials/Decal_PhotoPaper.mat")); AssetDatabase.CreateAsset(photo, Home + "Materials/Decal_Photo.mat"); }
        photo.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Resources/Notebook/PhotoRestored.png");
        stage.photo = Leaf("Photo", board, board.InverseTransformPoint(paper.center + new Vector3(.62f, .06f, -.004f)), 0, new Vector2(.42f, .42f * photo.mainTexture.height / photo.mainTexture.width), "Decal_Photo").gameObject;
        stage.photo.transform.localRotation = Quaternion.Euler(0, 0, 3);
        Vector3 At(Vector3 world) => root.InverseTransformPoint(world);
        Point(stage, "list", At(paper.center), "Повесить список", "Hang the list", 1.1f, size: new Vector3(1.2f, 1.2f, .5f));
        Point(stage, "photo", At(paper.center), "Приколоть снимок", "Pin the photo", .9f, size: new Vector3(1.2f, 1.2f, .5f));
        Point(stage, "bus", new Vector3(-2.4f, .8f, -157.4f), "Ждать автобус", "Wait for the bus", size: new Vector3(1.8f, 1.2f, .8f));
        Letter();
        Save();
        return "return: photo " + stage.photo.transform.position + " list " + paper;
    }
}
