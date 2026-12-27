using System.Collections.Generic;
using System.IO;
using System.Linq;
using MistAndEcho.Narrative;
using UnityEditor;
using UnityEngine;

public static partial class DirectorBuild
{
    static readonly Vector3 StationZero = new(256, 1.76f, 187);

    static StoryPoint Point(StoryStage stage, string id, Vector3 at, string ru, string en, float hold = 0, bool echo = false,
        bool examine = false, Vector3? size = null, Transform hand = null)
    {
        var owner = new GameObject("· " + id);
        owner.transform.SetParent(stage.transform, false);
        owner.transform.localPosition = at;
        var box = owner.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = size ?? new Vector3(.55f, .68f, .42f);
        var point = owner.AddComponent<StoryPoint>();
        point.stage = stage; point.id = id; point.prompt = ru; point.promptEn = en;
        point.hold = hold; point.needsEcho = echo; point.examine = examine; point.hand = hand;
        return point;
    }

    static MemoryForm Ghost(string model, Transform parent, Vector3 at, float yaw, float amber = .5f, float presence = 1.12f)
    {
        var form = Place(model, parent, at, yaw).gameObject.AddComponent<MemoryForm>();
        form.amber = amber; form.presence = presence;
        return form;
    }

    /// Одна вещь из общего файла: свой пустой родитель, правильный ноль.
    static Transform Keep(string name, Transform parent, Vector3 at, float yaw, params string[] parts)
    {
        var owner = new GameObject(name).transform;
        owner.SetParent(parent, false);
        owner.localPosition = at;
        owner.localRotation = Quaternion.Euler(0, yaw, 0);
        var all = Place("Keepsakes", owner);
        foreach (var part in parts)
        {
            var t = Part(all, part);
            t.SetParent(owner, false);
            t.localPosition = Vector3.zero;
            t.localRotation = Quaternion.identity;
        }
        Object.DestroyImmediate(all.gameObject);
        return owner;
    }

    /// Готовая модель из библиотеки проекта: нужный размер по большей горизонтали, дно на точке.
    static Transform Prop(string model, string name, Transform parent, Vector3 at, float yaw, float size)
    {
        const string library = "Assets/UnityProps/PolyHaven/Sources/";
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(library + model + ".glb") ?? AssetDatabase.LoadAssetAtPath<GameObject>(library + model + ".fbx");
        if (!asset) { Debug.LogError("Нет модели " + model); return null; }
        var set = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        set.name = name;
        var t = set.transform;
        t.SetParent(parent, false);
        t.localRotation = Quaternion.Euler(0, yaw, 0) * t.localRotation;
        var b = Bounds(t).size;
        t.localScale *= size / Mathf.Max(b.x, b.z);
        t.position += parent.TransformPoint(at) - Foot(Bounds(t));
        return t;
    }

    static void LeafCollider(Transform door)
    {
        var mesh = door.GetComponent<MeshFilter>().sharedMesh.bounds;
        var box = door.gameObject.AddComponent<BoxCollider>();
        box.center = mesh.center;
        box.size = new Vector3(Mathf.Clamp(mesh.size.x, .05f, 3), mesh.size.y, Mathf.Clamp(mesh.size.z, .05f, 3));
        // The hand wheel stands proud of the leaf. The leaf alone stops the player.
        if (box.size.x > box.size.z) box.size = new Vector3(box.size.x, box.size.y, .07f); else box.size = new Vector3(.07f, box.size.y, box.size.z);
        box.sharedMaterial = Surface("Wood");
    }

    [MenuItem("Tools/Veil/Режиссёрская версия/2. Станция")]
    public static string Station()
    {
        var root = Root("05_Station", StationZero);
        var stage = root.gameObject.AddComponent<StationStage>();
        var m = Place("Station", root);
        Solids(root, File.ReadAllText(Source + "Export/Station.json"), "Stone");
        Shadowless(m, "Station_Glass", "D_", "Station_Lamps", "L26");

        stage.doorMain = Part(m, "N_DoorMain"); stage.doorArchive = Part(m, "N_DoorArchive"); stage.doorCanal = Part(m, "N_DoorCanal");
        foreach (var door in new[] { stage.doorMain, stage.doorArchive, stage.doorCanal }) LeafCollider(door);
        stage.grate = Part(m, "N_Grate"); stage.counter = Part(m, "N_Counter");
        LeafCollider(stage.grate);
        stage.clockHour = Part(m, "N_ClockHour"); stage.clockMin = Part(m, "N_ClockMin"); stage.clockSec = Part(m, "N_ClockSec");
        string[] order = { "2", "1", "3" };
        stage.wheels = order.Select(n => Part(m, "N_Wheel" + n)).ToArray();
        stage.needles = order.Select(n => Part(m, "N_Needle" + n)).ToArray();

        // Архив: три секции, которых нет.
        string[] sections = { "I_SectionAlice", "I_SectionMikkel", "I_SectionMara" };
        string[] numbers = { "17", "9", "14" }, people = { "MaraWalk", "AliceStand", "MikkelWalk" };
        string[] things = { "K_Register", "K_Token", "K_Whistle" };
        float[] east = { 11.9f, 14.9f, 17.9f };
        for (int i = 0; i < 3; i++)
        {
            var section = Part(m, sections[i]);
            Keep("Plate " + numbers[i], section, new Vector3(0, 1.95f, 15.03f - 15.36f), 0, "K_Plate" + numbers[i], "K_PlateNo" + numbers[i]).localScale = Vector3.one * 1.7f;
            var form = section.gameObject.AddComponent<MemoryForm>();
            form.becomesReal = true; form.sway = 0; form.fade = 0; form.amber = .35f;
            stage.sections[i] = form;
            stage.owners[i] = Ghost(people[i], root, L(east[i] + .98f, 14.3f, 0), 196, .6f);
            var gift = i == 0 ? Keep("Gift register", root, L(east[i], 15.2f, 1.047f), 82, "K_Register", "K_RegisterLabel") :
                Keep("Gift " + things[i], root, L(east[i], 15.12f, 1.047f), i == 1 ? 12 : -20, things[i]);
            stage.gifts[i] = gift.gameObject;
        }
        stage.key = Keep("Archive key", root, L(3.45f, 9.13f, 1.52f), 180, "K_Key").gameObject;
        stage.tornReport = Part(m, "D_TornReport").gameObject;

        stage.clerk = Ghost("DutyClerk", root, L(3.55f, 9.72f, 0), 180);
        stage.attendant = Ghost("DutyValve", root, L(20.98f, 2.05f, 0), 270, .7f);
        stage.waiting = new[]
        {
            Ghost("WaitWoman", root, L(23.15f, 4.9f, 0), 236, .32f), Ghost("WaitGirl", root, L(22.95f, 4.32f, 0), 250, .32f),
            Ghost("WaitMan", root, L(23.3f, 8.25f, 0), 262, .32f), Ghost("WaitWoman", root, L(23.2f, 12.6f, 0), 215, .3f)
        };
        var cold = Ghost("DanStand", root, L(22, 14.75f, 0), 180, .1f);
        cold.cold = .6f; cold.sway = .03f;
        Trace(root, "station_double", L(22, 14.75f, 0), 16, 0, "CanalDoorOpen,!SouthServiceGateOpen", "", "", null, cold).unstable = true;

        // Радиостанция дежурного — сильнее, чем рация на поясе.
        Prop("vintage_radio_transceiver", "Duty radio", root, L(10.42f, 10.35f, 1.36f), 90, .46f);
        Prop("portable_cassette_player", "Duty recorder", root, L(14.38f, 11.55f, .765f), 186, .24f);

        stage.reports = root.gameObject.AddComponent<ReportBoard>();
        stage.reports.rough = AssetDatabase.LoadAssetAtPath<Texture2D>(Home + "Textures/Decal_ReportRough.png");
        stage.reports.final = AssetDatabase.LoadAssetAtPath<Texture2D>(Home + "Textures/Decal_ReportFinal.png");

        // Точки
        Point(stage, "main", L(5.42f, .62f, 1.05f), "Открыть дверь", "Open the door", 1.2f);
        Point(stage, "reports", L(4.98f, 11.62f, .95f), "Сверить два отчёта", "Compare the two reports", size: new Vector3(.62f, .6f, .5f));
        Point(stage, "key", L(3.45f, 9.3f, 1.42f), "За доской", "Behind the board", .8f, true, hand: stage.key.transform);
        Point(stage, "archive", L(9.74f, 14.05f, 1.05f), "Отпереть архив", "Unlock the archive", 1f, size: new Vector3(.42f, .68f, .55f));
        for (int i = 0; i < 3; i++) Point(stage, "bay" + i, L(east[i], 14.96f, 1.12f), "Положить в секцию", "Set it on the shelf", .8f, true, size: new Vector3(.8f, .7f, .42f));
        Point(stage, "tape", L(14.4f, 11.62f, .95f), "Включить кассету", "Play the tape", size: new Vector3(.6f, .5f, .8f));
        Point(stage, "nora", L(10.72f, 10.35f, 1.42f), "Вызвать Нору", "Call Nora", .7f, size: new Vector3(.5f, .6f, .6f));
        Point(stage, "canal", L(19.62f, 9.3f, 1.1f), "Повернуть маховик", "Turn the hand wheel", 1.7f, size: new Vector3(.42f, .68f, .6f));
        for (int i = 0; i < 3; i++)
            Point(stage, "valve" + i, L(20.62f, new[] { 2f, 7f, 11.2f }[i], 1.15f), "Повернуть вентиль", "Turn the valve", 2.1f, size: new Vector3(.42f, .68f, .6f), hand: stage.wheels[i]);
        Point(stage, "map", L(7.45f, 8.42f, 1.35f), "Осмотреть схему", "Study the plan", examine: true, size: new Vector3(1.2f, .7f, .4f));
        Point(stage, "L25", L(-.34f, 1.75f, 1.2f), "Осмотреть рейку", "Inspect the gauge", examine: true, size: new Vector3(.42f, .8f, .5f));
        Point(stage, "L26", L(23.7f, 11.35f, 1.35f), "Прислушаться к цепочке", "Listen to the chain", 0, true, true, new Vector3(.42f, .68f, .5f));
        Point(stage, "L27", L(2.14f, 1.22f, .95f), "Прочесть обрывок", "Read the scrap", examine: true, size: new Vector3(.34f, .5f, .5f));
        Point(stage, "L28", L(1.62f, 1.42f, .95f), "Открыть журнал дежурного", "Open the duty log", examine: true, size: new Vector3(.42f, .5f, .5f));
        Point(stage, "L29", L(5.82f, 11.8f, .95f), "Осмотреть копирку", "Inspect the carbon sheet", examine: true, size: new Vector3(.36f, .5f, .5f));
        Point(stage, "L30", L(19.5f, 10.5f, 1.72f), "Посмотреть на часы", "Look at the clock", examine: true, size: new Vector3(.42f, .7f, .7f));

        // Свет: трубки холодные, всё человеческое — тёплое.
        var lamps = new List<Light>();
        foreach (var t in m.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("P_")).OrderBy(t => t.name, System.StringComparer.Ordinal))
        {
            Vector3 at = root.InverseTransformPoint(t.position);
            Light lamp = t.name.StartsWith("P_Tube") ? Lamp(root, t.name, at + Vector3.down * .16f, "#CFEFDF", 1.75f, 9.5f) :
                t.name.StartsWith("P_Desk") ? Lamp(root, t.name, at, "#FFB46A", 1.9f, 4.2f) :
                t.name.StartsWith("P_Pumps") ? Lamp(root, t.name, at, "#FFB46A", 1.9f, 8.5f) :
                Lamp(root, t.name, at, "#FFC27A", 2.1f, 10, t.name.StartsWith("P_Door"));
            if (t.name.StartsWith("P_Tube"))
            {
                if (at.x is > 10 and < 19.5f && at.z > 8) { stage.archiveLamp = lamps.Count; lamp.shadows = LightShadows.Soft; }
                if (at.x > 19.8f) stage.corridorLamp = lamps.Count;
            }
            lamps.Add(lamp);
        }
        stage.lamps = lamps.ToArray();

        ClearYard();
        Save();
        return "station: points " + root.GetComponentsInChildren<StoryPoint>().Length + ", lamps " + lamps.Count;
    }

    static Bounds Bounds(Transform t)
    {
        var all = t.GetComponentsInChildren<Renderer>();
        var b = all[0].bounds;
        foreach (var r in all) b.Encapsulate(r.bounds);
        return b;
    }
    /// Убирает из слитых мешей треугольники, целиком лежащие в указанных объёмах. Исходный ассет не меняется.
    static int Cut(string key, params Bounds[] boxes)
    {
        const string folder = Home + "Cut/";
        Directory.CreateDirectory(folder);
        int removed = 0;
        foreach (var filter in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include))
        {
            var mesh = filter.sharedMesh;
            var view = filter.GetComponent<Renderer>();
            if (!mesh || !view || !boxes.Any(b => b.Intersects(view.bounds)) || filter.transform.root.name.StartsWith("0") && filter.transform.root.name != "04_Camp") continue;
            // Only the merged statics: a separate object is simply switched off.
            if (view.bounds.size.magnitude < 14) continue;
            var points = mesh.vertices.Select(filter.transform.TransformPoint).ToArray();
            Mesh copy = null;
            for (int sub = 0; sub < mesh.subMeshCount; sub++)
            {
                if (mesh.GetTopology(sub) != MeshTopology.Triangles) continue;
                var source = mesh.GetTriangles(sub);
                var kept = new List<int>(source.Length);
                for (int i = 0; i < source.Length; i += 3)
                {
                    int a = source[i], b = source[i + 1], c = source[i + 2];
                    if (boxes.Any(box => box.Contains(points[a]) && box.Contains(points[b]) && box.Contains(points[c]))) continue;
                    kept.Add(a); kept.Add(b); kept.Add(c);
                }
                if (kept.Count == source.Length) continue;
                removed += (source.Length - kept.Count) / 3;
                if (!copy) copy = Object.Instantiate(mesh);
                copy.SetTriangles(kept, sub, false);
            }
            if (!copy) continue;
            string path = folder + key + "_" + filter.name.Replace("/", "_") + "_" + Mathf.Abs(filter.transform.GetSiblingIndex()) + ".asset";
            copy.name = mesh.name;
            AssetDatabase.CreateAsset(copy, AssetDatabase.GenerateUniqueAssetPath(path));
            filter.sharedMesh = copy;
            EditorUtility.SetDirty(filter);
        }
        return removed;
    }

    static Vector3 Foot(Bounds b) => new(b.center.x, b.min.y, b.center.z);

    internal static EchoTrace Trace(Transform parent, string id, Vector3 at, float radius, float near, string requires, string ru, string en, string clip, params MemoryForm[] forms)
    {
        var owner = new GameObject("Echo · " + id).transform;
        owner.SetParent(parent, false);
        owner.localPosition = at;
        var trace = owner.gameObject.AddComponent<EchoTrace>();
        trace.id = id; trace.radius = radius; trace.near = near; trace.requires = requires;
        trace.thought = ru; trace.thoughtEn = en; trace.clip = clip; trace.forms = forms;
        return trace;
    }

    // Двор станции: куб-заглушка уходит, забор расступается перед зданием.
    static void ClearYard()
    {
        Cut("Floor", new Bounds(new Vector3(268.1f, 2.4f, 195.3f), new Vector3(24.8f, 1.7f, 16)));
        Cut("Yard", new Bounds(new Vector3(276, 3, 187), new Vector3(.5f, 4, 17.6f)), new Bounds(new Vector3(265.6f, 3, 195), new Vector3(22.2f, 4, .5f)),
            new Bounds(new Vector3(267, 5.4f, 187.1f), new Vector3(1.4f, 1, .9f)));
        var camp = GameObject.Find("04_Camp").transform;
        // Угол старых перил остался внутри пропускной: отдельные куски просто выключаются.
        var house = new Bounds(new Vector3(268.1f, 3, 195.3f), new Vector3(24, 5, 15.6f));
        foreach (var view in camp.GetComponentsInChildren<MeshRenderer>())
            if (view.bounds.size.magnitude < 14 && house.Contains(view.bounds.min) && house.Contains(view.bounds.max)) view.gameObject.SetActive(false);
        foreach (Transform t in camp.Cast<Transform>().ToArray())
        {
            Vector3 p = t.position;
            if (p.x < 250 || p.z < 140) continue;
            if (t.name == "Intake" || t.name == "Light" && p.z > 186 || t.name == "industrial_wall_lamp" && p.z > 186) t.gameObject.SetActive(false);
            if (t.name is "Post" or "Beam" or "Hawser" or "Shade" or "Bulb")
            {
                bool east = Mathf.Abs(p.x - 276) < .1f && p.z > 178.1f || t.name is "Shade" or "Bulb" && p.z > 186, north = Mathf.Abs(p.z - 195) < .1f && p.x > 254.6f;
                if (east || north) t.gameObject.SetActive(false);
            }
            if (t.name != "Rail") continue;
            var box = t.GetComponent<BoxCollider>();
            if (Mathf.Abs(p.x - 276) < .1f) { t.position = new Vector3(276, p.y, 161); box.size = new Vector3(.16f, 1.3f, 34); box.center = Vector3.zero; }
            if (Mathf.Abs(p.z - 195) < .1f) { t.position = new Vector3(252.8f, p.y, 195); box.size = new Vector3(.16f, 1.3f, 3.6f); box.center = Vector3.zero; }
        }
    }
}
