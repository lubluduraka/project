using System.Collections.Generic;
using System.IO;
using System.Linq;
using MistAndEcho.Evidence;
using MistAndEcho.Narrative;
using UnityEditor;
using UnityEngine;

public static partial class DirectorBuild
{
    /// Вырезает из мешей объёмы, заданные в осях frame: треугольник на границе режется, а не исчезает целиком.
    static int Carve(string key, Transform frame, IEnumerable<MeshFilter> filters, params Bounds[] boxes)
    {
        const string folder = Home + "Cut/";
        Directory.CreateDirectory(folder);
        int touched = 0;
        foreach (var filter in filters)
        {
            var mesh = filter.sharedMesh;
            if (!mesh) continue;
            var to = frame.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            var points = new List<Vector3>(mesh.vertices);
            var frameSpace = points.Select(p => to.MultiplyPoint3x4(p)).ToList();
            var normals = new List<Vector3>(mesh.normals);
            var colors = new List<Color>(mesh.colors);
            var tangents = new List<Vector4>(mesh.tangents);
            var uv = new List<Vector4>[4];
            for (int c = 0; c < 4; c++) { uv[c] = new List<Vector4>(); mesh.GetUVs(c, uv[c]); }
            int Mix(int a, int b, float t)
            {
                points.Add(Vector3.Lerp(points[a], points[b], t));
                frameSpace.Add(Vector3.Lerp(frameSpace[a], frameSpace[b], t));
                if (normals.Count > 0) normals.Add(Vector3.Lerp(normals[a], normals[b], t).normalized);
                if (colors.Count > 0) colors.Add(Color.Lerp(colors[a], colors[b], t));
                if (tangents.Count > 0) tangents.Add(Vector4.Lerp(tangents[a], tangents[b], t));
                foreach (var set in uv) if (set.Count > 0) set.Add(Vector4.Lerp(set[a], set[b], t));
                return points.Count - 1;
            }
            // One plane splits a convex polygon into the part kept outside and the part that goes on inside.
            void Split(List<int> poly, int axis, float at, float sign, List<int> outside, List<int> inside)
            {
                for (int i = 0; i < poly.Count; i++)
                {
                    int a = poly[i], b = poly[(i + 1) % poly.Count];
                    float da = (frameSpace[a][axis] - at) * sign, db = (frameSpace[b][axis] - at) * sign;
                    if (da >= 0) outside.Add(a);
                    if (da <= 0) inside.Add(a);
                    if (da * db >= 0) continue;
                    int cut = Mix(a, b, da / (da - db));
                    outside.Add(cut); inside.Add(cut);
                }
            }
            var subs = new List<int>[mesh.subMeshCount];
            bool any = false;
            for (int sub = 0; sub < mesh.subMeshCount; sub++)
            {
                var work = mesh.GetTriangles(sub).ToList();
                foreach (var box in boxes)
                {
                    var kept = new List<int>(work.Count);
                    for (int i = 0; i < work.Count; i += 3)
                    {
                        int a = work[i], b = work[i + 1], c = work[i + 2];
                        Vector3 lo = Vector3.Min(frameSpace[a], Vector3.Min(frameSpace[b], frameSpace[c])), hi = Vector3.Max(frameSpace[a], Vector3.Max(frameSpace[b], frameSpace[c]));
                        if (lo.x >= box.max.x || hi.x <= box.min.x || lo.y >= box.max.y || hi.y <= box.min.y || lo.z >= box.max.z || hi.z <= box.min.z)
                        {
                            kept.Add(a); kept.Add(b); kept.Add(c);
                            continue;
                        }
                        any = true;
                        var poly = new List<int> { a, b, c };
                        for (int axis = 0; axis < 3 && poly.Count > 2; axis++)
                            for (int side = 0; side < 2 && poly.Count > 2; side++)
                            {
                                var outside = new List<int>(); var inside = new List<int>();
                                Split(poly, axis, side == 0 ? box.min[axis] : box.max[axis], side == 0 ? -1 : 1, outside, inside);
                                for (int k = 2; k < outside.Count; k++) { kept.Add(outside[0]); kept.Add(outside[k - 1]); kept.Add(outside[k]); }
                                poly = inside;
                            }
                    }
                    work = kept;
                }
                subs[sub] = work;
            }
            if (!any) continue;
            var copy = new Mesh { name = mesh.name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            copy.SetVertices(points);
            if (normals.Count > 0) copy.SetNormals(normals);
            if (colors.Count > 0) copy.SetColors(colors);
            if (tangents.Count > 0) copy.SetTangents(tangents);
            for (int c = 0; c < 4; c++) if (uv[c].Count > 0) { if (c == 0) copy.SetUVs(0, uv[0].Select(v => (Vector2)v).ToList()); else copy.SetUVs(c, uv[c]); }
            copy.subMeshCount = subs.Length;
            for (int sub = 0; sub < subs.Length; sub++) copy.SetTriangles(subs[sub], sub);
            copy.Optimize();
            copy.RecalculateBounds();
            string path = folder + key + "_" + filter.name.Replace("/", "_") + ".asset";
            // The same key always owns the same file: a rebuild starts from the untouched mesh.
            AssetDatabase.CreateAsset(copy, path);
            filter.sharedMesh = copy;
            EditorUtility.SetDirty(filter);
            touched++;
        }
        return touched;
    }

    /// Человек на велосипеде вспоминается вместе с велосипедом.
    static MemoryForm Rider(string who, Transform parent, Vector3 at, float yaw, float amber = .5f)
    {
        var owner = new GameObject(who).transform;
        owner.SetParent(parent, false);
        owner.localPosition = at;
        owner.localRotation = Quaternion.Euler(0, yaw, 0);
        Place(who, owner); Place("Bike", owner);
        var form = owner.gameObject.AddComponent<MemoryForm>();
        form.amber = amber; form.presence = 1.12f;
        return form;
    }

    static EvidenceItemSO Item(string id, string title)
    {
        string path = Home + id + ".asset";
        var item = AssetDatabase.LoadAssetAtPath<EvidenceItemSO>(path);
        if (!item)
        {
            item = Object.Instantiate(AssetDatabase.LoadAssetAtPath<EvidenceItemSO>("Assets/_Game/Data/Chapter01/Camp/mail_register_copy.asset"));
            AssetDatabase.CreateAsset(item, path);
        }
        item.itemId = id; item.title = item.description = title;
        EditorUtility.SetDirty(item);
        var pocket = Object.FindAnyObjectByType<ChapterOneController>().inventory;
        if (!pocket.catalog.Contains(item)) { pocket.catalog = pocket.catalog.Append(item).ToArray(); EditorUtility.SetDirty(pocket); }
        return item;
    }

    [MenuItem("Tools/Veil/Режиссёрская версия/5. Почта")]
    public static string Post()
    {
        var mail = GameObject.Find("HighStreet").transform.Find("Mail");
        var cottage = Object.FindObjectsByType<BoxCollider>(FindObjectsInactive.Include)
            .Where(c => c.name == "Facade" && c.transform.parent.name == "Cottage")
            .OrderBy(c => (c.bounds.center - mail.position).sqrMagnitude).First().transform.parent;
        var root = Root("02_Post", mail.position, mail.eulerAngles.y);
        var stage = root.gameObject.AddComponent<PostStage>();

        // Фасад был сплошным: проём двери и пустой дом за ним.
        if (!AssetDatabase.LoadAssetAtPath<Mesh>(Home + "Cut/Post_Mail_Limewash.asset") && !AssetDatabase.LoadAssetAtPath<Mesh>(Home + "Cut/Post_Mail_Veil_Wood.asset"))
        {
            var door = new Bounds(); door.SetMinMax(new Vector3(-.9f, .16f, -3.98f), new Vector3(.9f, 2.42f, -2.7f));
            var room = new Bounds(); room.SetMinMax(new Vector3(-3.3f, .02f, -3.1f), new Vector3(3.3f, 2.86f, 2.96f));
            Carve("Post", root, mail.GetComponentsInChildren<MeshFilter>(true), door, room);
            Carve("Post", root, cottage.GetComponentsInChildren<MeshFilter>(true), door, room);
        }
        mail.Find("Postal frontage").GetComponent<Collider>().enabled = false;
        cottage.Find("Facade").GetComponent<Collider>().enabled = false;

        var m = Place("Post", root);
        Solids(root, File.ReadAllText(Source + "Export/Post.json").Replace("\"bay\"", "\"section\""), "Wood");
        var solids = root.Find("Solids");
        foreach (float x in new[] { -3.67f, 3.67f }) Solid(solids, "Outer side", new Vector3(x, 2.6f, 0), new Vector3(.18f, 5.2f, 8.1f));
        Solid(solids, "Outer back", new Vector3(0, 2.6f, 3.65f), new Vector3(7.4f, 5.2f, .9f));
        Solid(solids, "Above the door", new Vector3(0, 4.1f, -3.45f), new Vector3(7.4f, 2.5f, .9f));
        Shadowless(m, "D_");
        // Решётка прозрачна для глаз, но не для камеры.
        Solid(solids, "Grille", new Vector3(-.66f, 1.72f, -.3f), new Vector3(5, .95f, .05f), "Wood");
        // Мешки мягкие: за стойку можно пройти боком.
        var sacks = solids.Find("sacks").GetComponent<BoxCollider>();
        sacks.transform.localPosition += Vector3.back * .33f; sacks.size -= Vector3.forward * .62f;

        stage.leafL = Part(m, "N_PostDoorL"); stage.leafR = Part(m, "N_PostDoorR");
        foreach (var leaf in new[] { stage.leafL, stage.leafR }) LeafCollider(leaf);

        // Секция, которой нет. Всё, что к ней относится, вспоминается вместе.
        var section = new GameObject("The missing section").transform;
        section.SetParent(m, false);
        var bay = solids.Find("section");
        bay.SetParent(section, true);
        Part(m, "I_SortSection").SetParent(section, true);
        foreach (var t in m.GetComponentsInChildren<Transform>(true).Where(t => t.name == "D_PostLabels").ToArray()) t.SetParent(section, true);
        for (int i = 0; i < 8; i++)
        {
            stage.trays[i] = Part(m, "N_Tray" + i);
            stage.trays[i].SetParent(section, true);
            Part(m, "D_PostLabel" + i).SetParent(stage.trays[i], true);
        }
        stage.letter = Part(m, "I_PostLetter").gameObject; stage.register = Part(m, "I_Register").gameObject;
        foreach (var t in m.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("I_PostLetter") || t.name.StartsWith("I_Register") || t.name.StartsWith("D_Register")).ToArray())
            t.SetParent(stage.trays[7], true);
        stage.section = section.gameObject.AddComponent<MemoryForm>();
        stage.section.becomesReal = true; stage.section.sway = 0; stage.section.fade = 0; stage.section.amber = .35f;
        stage.maraWalks = Ghost("MaraWalk", root, new Vector3(-1.95f, .2f, .75f), 60, .6f);
        stage.maraFiles = Ghost("MaraLetter", root, new Vector3(.60f, .2f, 1.92f), 0, .6f);

        // Синий велосипед Норы у крыльца.
        var bike = Place("Bike", root, new Vector3(-2.35f, .10f, -4.40f), 0, "The blue bike");
        bike.localRotation = Quaternion.Euler(0, 86, 0) * Quaternion.Euler(0, 0, 8);
        stage.bike = bike;
        Solid(root, "Bike", new Vector3(-2.35f, .55f, -4.38f), new Vector3(1.7f, 1, .4f), "Wood");
        stage.bikeNora = Rider("NoraBike", root, new Vector3(-1.1f, .10f, -6.6f), 105);

        // Бумаги и находки
        Vector3 At(Vector3 world) => root.InverseTransformPoint(world);
        Transform Sheet(string name, Vector3 at, Quaternion turn, Vector2 size, string mat)
        {
            var leaf = Leaf(name, root, at, 0, size, mat);
            leaf.localRotation = turn;
            return leaf;
        }
        Sheet("L09 postcard", new Vector3(-2.86f, .975f, 1.02f), Quaternion.Euler(90, 108, 0), new Vector2(.21f, .138f), "Decal_Postcard");
        var receipt = Sheet("L07 receipt", At(new Vector3(3.55f, .46f, 24.86f)), Quaternion.Inverse(root.rotation) * Quaternion.Euler(90, 24, 0), new Vector2(.12f, .226f), "Decal_Receipt");
        Vector3 n = new Vector3(.883f, 0, -.469f);
        var facing = Quaternion.Inverse(root.rotation) * Quaternion.LookRotation(-n);
        var pinned = new Vector3(-4.86f, 1.24f, 32.93f) + n * .075f;
        Sheet("L08 bikes", At(pinned), facing * Quaternion.Euler(0, 0, -3), new Vector2(.36f, .255f), "Decal_BikeNotice");

        // Точная глубина стены: лист лежит на досках, а не в них.
        var temp = new List<MeshCollider>();
        foreach (var f in cottage.GetComponentsInChildren<MeshFilter>().Concat(mail.GetComponentsInChildren<MeshFilter>())) { var c = f.gameObject.AddComponent<MeshCollider>(); c.sharedMesh = f.sharedMesh; temp.Add(c); }
        Physics.SyncTransforms();
        float side = 3.9f;
        for (int i = -1; i <= 1; i++) foreach (var hit in Physics.RaycastAll(root.TransformPoint(6, 1.52f + i * .15f, -2.35f + i * .1f), -root.right, 3)) if (temp.Contains(hit.collider)) side = Mathf.Max(side == 3.9f ? 0 : side, root.InverseTransformPoint(hit.point).x);
        foreach (var c in temp) Object.DestroyImmediate(c);
        Sheet("L12 addresses", new Vector3(side + .012f, 1.52f, -2.35f), Quaternion.Euler(0, -90, 1.5f), new Vector2(.36f, .5f), "Decal_Addresses");
        stage.addressMara = Sheet("L12 memory", new Vector3(side + .018f, 1.52f + .5f * (430 - 528) / 860f, -2.35f), Quaternion.Euler(0, -90, 1.5f), new Vector2(.314f, .042f), "Decal_AddressMara").gameObject.AddComponent<MemoryForm>();
        stage.addressMara.sway = 0; stage.addressMara.fade = 0; stage.addressMara.cold = 0;

        var things = Place("PostThings", root);
        stage.bell = Part(things, "K_Bell");
        stage.bell.SetPositionAndRotation(new Vector3(23.92f, .86f, 32.62f), Quaternion.Euler(0, 90, 0));
        var token = Part(things, "K_YardToken");
        var ground = new Vector3(34.15f, 5, 30.75f);
        if (Physics.Raycast(ground, Vector3.down, out var floor, 12, ~0, QueryTriggerInteraction.Ignore)) ground = floor.point;
        token.SetPositionAndRotation(ground + Vector3.up * .012f, Quaternion.FromToRotation(Vector3.up, floor.normal) * Quaternion.Euler(4, 200, 0));
        token.localScale *= 1.6f;

        // Точки
        Vector3 Mid(string part) => At(Bounds(Part(m, part)).center);
        Point(stage, "door", new Vector3(0, 1.15f, -3.82f), "Открыть дверь почты", "Open the post office", 1f, size: new Vector3(1.2f, .8f, .4f));
        Point(stage, "stamp", new Vector3(-.42f, 1.32f, -.42f), "Сверить штемпель", "Compare the postmark", examine: true, size: new Vector3(.7f, .5f, .6f));
        Point(stage, "trays", new Vector3(-.05f, 1.4f, 2.3f), "Выбрать лоток", "Choose a tray", 0, true, size: new Vector3(2.08f, .8f, .5f));
        Point(stage, "box", Mid("D_PostLind"), "Открыть наш ящик", "Open our box", size: new Vector3(.4f, .5f, .5f));
        Point(stage, "notice", Mid("D_PostNotice"), "Прочесть объявление", "Read the notice", examine: true, size: new Vector3(.5f, .7f, .5f));
        Point(stage, "rules", Mid("D_PostRules"), "Прочесть правила", "Read the rules", examine: true, size: new Vector3(.5f, .7f, .5f));
        Point(stage, "call", new Vector3(-.3f, 1.3f, 1.4f), "Вызвать Нору", "Call Nora", size: new Vector3(2.4f, 1, 1.6f));
        Point(stage, "L09", new Vector3(-2.72f, 1.0f, 1.02f), "Прочесть открытку", "Read the postcard", examine: true, size: new Vector3(.5f, .5f, .6f));
        Point(stage, "L07", At(new Vector3(3.55f, .6f, 24.86f)), "Прочесть чек", "Read the receipt", examine: true, size: new Vector3(.7f, .6f, .7f));
        Point(stage, "L08", At(pinned), "Прочесть записку", "Read the note", examine: true, size: new Vector3(.6f, .7f, .6f));
        Point(stage, "L10", At(new Vector3(23.85f, .86f, 32.62f)), "Тронуть колокольчик", "Touch the bell", size: new Vector3(.6f, .8f, .6f));
        Point(stage, "L11", At(ground + Vector3.up * .2f), "Поднять жетон", "Pick up the token", size: new Vector3(.8f, .6f, .8f));
        Point(stage, "L12", new Vector3(side + .1f, 1.5f, -2.35f), "Прочесть список адресов", "Read the address list", 0, true, true, new Vector3(.5f, .8f, .6f));

        stage.lamps = m.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("P_Post_")).OrderBy(t => t.name)
            .Select(t => Lamp(root, t.name, At(t.position) + Vector3.down * .06f, "#FFBE78", 1.75f, 6.4f, true)).ToArray();
        stage.evening = Lamp(root, "That evening", new Vector3(-.1f, 2.05f, 1.35f), "#FFC98A", 0, 3.6f);
        stage.journal = Item("mail_register", "Почтовый журнал · Линд Д., дом 17");
        Save();
        return "post: points " + root.GetComponentsInChildren<StoryPoint>().Length + ", wall " + side.ToString("F2") + ", token " + ground.ToString("F2") + ", notice " + Mid("D_PostNotice").ToString("F2") + " rules " + Mid("D_PostRules").ToString("F2") + " box " + Mid("D_PostLind").ToString("F2");
    }
}
