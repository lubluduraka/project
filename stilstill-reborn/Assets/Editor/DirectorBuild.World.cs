using System.Collections.Generic;
using System.Linq;
using MistAndEcho.Narrative;
using UnityEditor;
using UnityEngine;

public static partial class DirectorBuild
{
    /// Старый силуэт остаётся точкой в мире, а виден теперь настоящий человек.
    static MemoryForm Cast(Transform old, string model, float yaw, Vector3 shift = default, float presence = 1.12f, float cold = 0, float amber = .5f, float scale = 1)
    {
        var parent = old.name == "Silhouette" ? old.parent : old;
        for (int i = parent.childCount - 1; i >= 0; i--) if (parent.GetChild(i).name.StartsWith("Cast")) Object.DestroyImmediate(parent.GetChild(i).gameObject);
        if (old.TryGetComponent<Renderer>(out var flat)) { flat.enabled = false; EditorUtility.SetDirty(flat); }
        var person = Place(model, parent, shift, yaw, "Cast " + model);
        person.localScale = Vector3.one * scale;
        var form = person.gameObject.AddComponent<MemoryForm>();
        form.insist = true; form.presence = presence; form.cold = cold; form.amber = amber;
        return form;
    }

    static Transform Instead(Transform cube, float yaw, float scale, float lift, params string[] parts)
    {
        for (int i = cube.childCount - 1; i >= 0; i--) if (cube.GetChild(i).name == "Real") Object.DestroyImmediate(cube.GetChild(i).gameObject);
        cube.GetComponent<Renderer>().enabled = false;
        var real = new GameObject("Real").transform;
        real.SetParent(cube, false);
        var size = cube.lossyScale;
        real.localScale = new Vector3(1 / size.x, 1 / size.y, 1 / size.z);
        if (parts.Length > 0) Keep(parts[0] + " here", real, Vector3.up * lift, yaw, parts).localScale = Vector3.one * scale;
        return real;
    }

    static Vector3 Ground(float x, float z, float from = 9)
    {
        foreach (var hit in Physics.RaycastAll(new Vector3(x, from, z), Vector3.down, 20, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
            if (hit.normal.y > .6f) return hit.point;
        return new Vector3(x, 0, z);
    }

    static MemoryForm Kin(string model, Transform parent, Vector3 world, float yaw, float amber = .5f)
    {
        var form = Ghost(model, parent, world, yaw, amber);
        return form;
    }

    // The envelope was baked into one mesh with the timetable sheets. Give it a body of its own, so the bench can be empty in the epilogue.
    public static void Letter()
    {
        var stage = Object.FindAnyObjectByType<ReturnStage>(FindObjectsInactive.Include);
        var all = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include);
        var paper = all.First(f => f.name == "StopJoinery_Veil_Paper");
        var seal = all.First(f => f.name == "StopJoinery_Veil_Oxide");
        var letter = all.FirstOrDefault(f => f.name == "StopJoinery_Letter");
        const string home = "Assets/_Game/Data/Chapter01/Village/";
        if (!letter)
        {
            letter = Object.Instantiate(paper, paper.transform.parent);
            letter.name = "StopJoinery_Letter";
        }
        var source = AssetDatabase.LoadAssetAtPath<Mesh>(home + "StopJoinery_Veil_Paper.asset");
        letter.sharedMesh = Half("StopJoinery_Letter", true);
        paper.sharedMesh = Half("StopJoinery_Sheets", false);
        stage.letter = new[] { letter.gameObject, seal.gameObject };
        EditorUtility.SetDirty(stage);

        Mesh Half(string name, bool low)
        {
            var mesh = Object.Instantiate(source);
            mesh.name = name;
            var points = source.vertices;
            var old = source.triangles;
            var kept = new List<int>();
            for (int i = 0; i < old.Length; i += 3)
                if (paper.transform.TransformPoint(points[old[i]]).y < .9f == low) kept.AddRange(new[] { old[i], old[i + 1], old[i + 2] });
            mesh.triangles = kept.ToArray();
            mesh.Optimize();
            mesh.RecalculateBounds();
            string path = home + name + ".asset";
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!saved) { AssetDatabase.CreateAsset(mesh, path); return mesh; }
            EditorUtility.CopySerialized(mesh, saved);
            Object.DestroyImmediate(mesh);
            return saved;
        }
    }

    [MenuItem("Tools/Veil/Режиссёрская версия/6. Отголоски по миру")]
    static void RebuildEchoes()
    {
        World();
        Letter();
    }

    public static string World()
    {
        Physics.SyncTransforms();
        var school = Object.FindAnyObjectByType<SchoolChapter>();
        var camp = Object.FindAnyObjectByType<CampChapter>();

        var root = Root("05_Echoes", Vector3.zero, 0);

        // ---- Школа ----
        var student = school.desk.transform.Find("DrawingChild");
        var chair = school.desk.transform.Find("Chair");
        Cast(student, "AliceSit", -student.eulerAngles.y, student.InverseTransformPoint(chair.position + new Vector3(0, .085f, -.02f)), scale: 1.05f);
        foreach (var group in new[] { school.children, school.reflection })
        {
            bool wrong = group == school.reflection;
            foreach (Transform t in group.transform)
            {
                var form = Cast(t, t.name == "Alice" ? "AliceStand" : "DanStand", 180, presence: wrong ? .62f : .78f, cold: wrong ? .75f : 0, amber: .25f);
                form.mirror = .25f; form.fade = 0; form.sway = 0;
            }
        }
        {
            for (int i = school.windowChild.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(school.windowChild.transform.GetChild(i).gameObject);
            var flat = school.windowChild.GetComponent<Renderer>();
            flat.enabled = false;
            var girl = Place("AliceStand", school.windowChild.transform, Vector3.zero, 90);
            foreach (var r in girl.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(_ => flat.sharedMaterial).ToArray();
        }

        for (int i = school.adult.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(school.adult.transform.GetChild(i).gameObject);
        var grown = DanielStill(root, Vector3.zero, 0);
        if (grown)
        {
            grown.transform.SetParent(school.adult.transform, false);
            grown.transform.localPosition = Vector3.zero; grown.transform.localRotation = Quaternion.Euler(0, 180, 0); grown.transform.localScale = Vector3.one;
            grown.insist = true; grown.presence = .72f; grown.amber = 0; grown.cold = .35f; grown.mirror = .3f; grown.fade = 0; grown.sway = 0;
            school.adult.GetComponent<Renderer>().enabled = false;
        }

        // ---- Лагерь: четыре сцены Q6 и память на стекле ----
        Transform Who(int scene, int n) => camp.visions[scene].GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name == "Silhouette").ElementAt(n).transform;
        Cast(Who(0, 0), "DutyClerk", 172); Cast(Who(0, 1), "WaitWoman", 236);
        Cast(Who(1, 0), "AliceLead", 18); Cast(Who(1, 1), "WaitGirl", -8); Cast(Who(1, 2), "BoyBall", 12);
        Cast(Who(1, 3), "MikkelWalk", 205);
        Cast(Who(2, 0), "DanStand", 0); Cast(Who(2, 1), "DutyClerk", 90);
        Cast(Who(3, 0), "AliceStand", 200); Cast(Who(3, 1), "MaraWalk", 172);

        // ---- Берег: у валунов и дальних склонов не бывает кирпичной кладки ----
        Paint("Veil_Rock", "#8C8E84", "Concrete", .30f, .075f, .22f);
        Paint("Veil_Bank", "#7C7E68", null, .23f, .09f, .05f).mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Data/Chapter01/Village/Ground.asset");
        var rock = AssetDatabase.LoadAssetAtPath<Material>(Mats + "Veil_Rock.mat"); var bank = AssetDatabase.LoadAssetAtPath<Material>(Mats + "Veil_Bank.mat");
        int natural = 0;
        foreach (var view in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
        {
            bool cape = view.transform.root.name == "06_Cape", far = view.transform.parent && view.transform.parent.name == "StaticCamp" && view.bounds.size.x > 18 && view.bounds.size.y > 6;
            if (!cape && !far) continue;
            view.sharedMaterials = view.sharedMaterials.Select(m => m && m.name.StartsWith("Veil_Stone") ? cape ? rock : bank : m).ToArray();
            natural++;
        }

        // Крыша сарая не должна лежать на воде твёрдым чёрным клином.
        foreach (var view in Object.FindObjectsByType<MeshRenderer>())
            if (view.name is "Lake" or "Stream_Water" || view.name.StartsWith("Waterline")) view.receiveShadows = false;

        // ---- Вещи лагеря: вместо заглушек настоящие, те же, что потом лягут на полки архива ----
        foreach (Transform t in GameObject.Find("04_Camp").transform)
        {
            if (t.name == "Whistle") Instead(t, 74, 1.15f, 0, "K_Whistle");
            if (t.name == "Mail register") Instead(t, 8, 1.15f, -.04f, "K_Register", "K_RegisterLabel");
            if (t.name == "Tape")
            {
                var spare = GameObject.Find("04_Camp").GetComponentsInChildren<MeshFilter>(true).First(m => m.name == "portable_cassette_player_casette");
                var hold = Instead(t, 0, 1, 0);
                var copy = Object.Instantiate(spare.gameObject, hold).transform;
                copy.name = "Cassette"; copy.localRotation = Quaternion.Euler(90, 24, 0); copy.localScale = Vector3.one * 1.7f;
                copy.position += t.position + Vector3.down * .09f - copy.GetComponent<Renderer>().bounds.center;
            }
        }
        // Кубики-искры и кубики-реликвии первых версий.
        var lake = GameObject.Find("04_Camp").transform;
        foreach (var mote in lake.Cast<Transform>().Where(t => t.name == "Mote").ToArray()) Object.DestroyImmediate(mote.gameObject);
        foreach (var t in lake.GetComponentsInChildren<Transform>(true).Where(t => t.GetComponent<MeshFilter>()).ToArray())
        {
            if (!t) continue; // a rebuilt copy, already replaced above
            if (t.name == "Ledger") Instead(t, 6, 1.6f, -.01f, "K_Register", "K_RegisterLabel");
            if (t.name == "M" && t.parent.name == "Fire") Instead(t, 74, 1.4f, 0, "K_Whistle");
            if (t.name == "School token") Instead(t, 0, 1.25f, 0, "K_Token").GetChild(0).localRotation = Quaternion.Euler(-78, 12, 0);
            if (t.name == "EchoLever")
            {
                var lever = t.GetComponent<MeshRenderer>(); var skin = lever.sharedMaterials;
                skin[2] = Paint("Veil_Remembered", "#C9A47A", null, .75f, .02f, .22f, .26f);
                skin[2].mainTexture = AssetDatabase.LoadAssetAtPath<Material>(Mats + "Veil_Boards.mat").mainTexture;
                skin[2].enableInstancing = true; lever.sharedMaterials = skin;
            }
        }
        foreach (var t in GameObject.Find("04_Camp").GetComponentsInChildren<Transform>(true))
            if (t.name == "Veil_Wood 19 6 143" || t.name == "industrial_wall_lamp" && t.position.x > 300) t.gameObject.SetActive(false);

        // ---- Мгновения, о которых никто не писал ----
        EchoTrace Moment(string id, Vector3 at, float radius, float near, string requires, string ru, string en, string clip, params MemoryForm[] forms)
        {
            var trace = Trace(root, id, at, radius, near, requires, ru, en, clip, forms);
            foreach (var form in forms) if (!form.transform.IsChildOf(trace.transform)) form.transform.SetParent(trace.transform, true);
            return trace;
        }
        void Move(EchoTrace trace, Transform what, float speed, params float[] xz)
        {
            trace.moving = what; trace.speed = speed;
            trace.path = Enumerable.Range(0, xz.Length / 2).Select(i => Ground(xz[i * 2], xz[i * 2 + 1])).ToArray();
            what.position = trace.path[0];
        }
        const string before = ",!ReturnWalk";

        // Площадь: наперегонки.
        var race = new GameObject("Race").transform; race.SetParent(root, false);
        var first = Rider("NoraBike", race, new Vector3(0, 0, 1.3f), 0); var second = Rider("DanBike", race, new Vector3(-.95f, 0, -.9f), 0);
        var square = Trace(root, "square_race", Ground(2, 33), 30, 13, "QUnlocked" + before,
            "Мы гоняли до моста и обратно. Нора всегда выигрывала. Кто-то кричал нам вслед: «Подождите!»", "We raced to the bridge and back. Nora always won. Someone kept yelling after us: “Wait!”", "Post/Bell", first, second);
        square.pitch = 1.32f; square.gain = .3f;
        race.SetParent(square.transform, true);
        Move(square, race, 3.3f, -2, 25, 1.5f, 29, 5.5f, 33.5f, 5.5f, 38, 2, 40, -1.5f, 37, -1.5f, 31, 1.5f, 27);

        // Калитка: мать застёгивает куртку.
        var coat = Kin("MotherCoat", root, Ground(8.0f, 43.4f, 2), 200);
        Moment("gate_coat", Ground(8.0f, 43.4f, 2), 13, 6.5f, "QUnlocked" + before,
            "Мама застёгивала до самого подбородка. Сначала мне. Потом… ещё раз, ниже.", "Mum zipped it up to the chin. Mine first. Then… again, lower down.", "Chapter01/Gear", coat);

        // Качели во дворе.
        var pivot = new GameObject("Swing pivot").transform; pivot.SetParent(root, false);
        pivot.position = GameObject.Find("L05_SwingSeat").transform.position + Vector3.up * 1.9f;
        var girlUp = Ghost("AliceSwing", pivot, new Vector3(0, -2.265f, .04f), 180);
        var yard = Moment("home_swing", new Vector3(16.7f, .6f, 48.5f), 16, 7, "QUnlocked" + before,
            "«Выше!» Я толкал, пока руки не уставали.", "“Higher!” I pushed until my arms gave out.", "Chapter01/Swing", girlUp);
        pivot.SetParent(yard.transform, true); girlUp.transform.SetParent(pivot, true);
        yard.moving = pivot; yard.swing = true;

        // За мостом: мел на камне.
        var chalk = Kin("KidCrouch", root, Ground(35.9f, 28.2f), 300);
        Moment("bank_chalk", Ground(35.9f, 28.2f), 15, 6.5f, "BridgeCrossed" + before,
            "Она рисовала рыб мелом. К утру их смывало, и она рисовала снова.", "She drew fish in chalk. The rain took them by morning, and she drew them again.", "Notebook/Pencil", chalk);

        // Школьный двор: мяч.
        var ball = Kin("BoyBall", root, Ground(57.6f, 25.6f), 60); var watcher = Kin("NoraRun", root, Ground(60.4f, 27.6f), 236);
        Moment("yard_ball", Ground(59, 26.6f), 18, 8, "SchoolYard" + before,
            "Девочка с разбитым носом и мяч за забором. Нора права. Так и было.", "A girl with a bloody nose, a ball over the fence. Nora's right. It did happen.", "SchoolAudio/YardLaugh", ball, watcher).gain = .3f;

        // Лесная тропа: трое бегут к лагерю.
        var run = new GameObject("Run").transform; run.SetParent(root, false);
        var dan = Ghost("DanRun", run, new Vector3(-.5f, 0, .7f), 0); var nora = Ghost("NoraRun", run, new Vector3(.55f, 0, .2f), 0); var small = Ghost("AliceLead", run, new Vector3(0, 0, -1.7f), 0);
        var trail = Trace(root, "trail_run", Ground(75, 77), 26, 12, "SchoolTrail" + before,
            "Двое впереди. Третья отстаёт и считает вслух, чтобы не бояться леса.", "Two in front. The third falls behind, counting out loud so the forest won't scare her.", "Footsteps/Dirt/Boot1", dan, nora, small);
        run.SetParent(trail.transform, true);
        Move(trail, run, 2.6f, 71, 70, 71.5f, 73, 75, 77, 81, 78.4f, 87, 79, 92, 83, 96, 87);

        // Ложный отголосок: он сам, взрослый, стоит к себе спиной.
        var wrongOne = DanielStill(root, Ground(124.5f, 91.4f), 90);
        if (wrongOne)
        {
            wrongOne.cold = .8f; wrongOne.presence = .95f;
            var lie = Moment("trail_double", Ground(124.5f, 91.4f), 22, 0, "RavineMemory,!CampEntered", "", "", "Chapter01/BridgeWaterCue", wrongOne);
            lie.unstable = true; lie.vanish = 5; lie.pitch = .7f; lie.gain = .35f;
        }

        // Лагерь после разгадки: он садился последним.
        var guard = Kin("MikkelSit", root, Ground(233.83f, 183.3f, 1.95f), 215); var guest = Kin("AliceSit", root, Ground(232.55f, 184.0f, 2.1f), 205);
        Moment("camp_last", Ground(233.2f, 183.6f, 2.1f), 15, 7, "CampSequenceSolved" + before,
            "Миккель садился последним. Когда все уже пришли и всех посчитали.", "Mikkel was always the last to sit. Once everyone had come and been counted.", "Chapter01/Wood", guard, guest);

        // Дорога к станции: почтальон с пустым маршрутом.
        var mara = Kin("MaraWalk", root, Ground(257, 149), 0);
        var road = Moment("road_mara", Ground(260, 158), 26, 10, "TapeRecovered" + before,
            "Мара. С полной сумкой. А почту в тот день уже не разносили.", "Mara, with a full bag. But they'd stopped delivering mail that day.", "Footsteps/Dirt/Boot1", mara);
        Move(road, mara.transform, 1.25f, 256.5f, 149, 257.6f, 153, 260, 160, 262.4f, 168, 263, 172);
        Save();
        return "traces " + root.GetComponentsInChildren<EchoTrace>().Length + (wrongOne ? "" : " (без двойника: нет запечённой позы)");
    }

    /// Поза стоящего Даниэля, снятая с живой модели в Play Mode.
    static MemoryForm DanielStill(Transform parent, Vector3 at, float yaw)
    {
        var meshes = AssetDatabase.FindAssets("DanielStill_ t:Mesh", new[] { Home.TrimEnd('/') }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p).ToArray();
        if (meshes.Length == 0) return null;
        var skins = Object.FindAnyObjectByType<ChapterOneController>().mover.GetComponentsInChildren<Renderer>(true).ToDictionary(r => r.name);
        var owner = new GameObject("Daniel, seen from outside").transform;
        owner.SetParent(parent, false); owner.position = at; owner.rotation = Quaternion.Euler(0, yaw, 0);
        foreach (var path in meshes)
        {
            string name = System.IO.Path.GetFileNameWithoutExtension(path).Substring("DanielStill_".Length);
            var part = new GameObject(name).transform;
            part.SetParent(owner, false);
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            part.gameObject.AddComponent<MeshRenderer>().sharedMaterials = (skins.TryGetValue(name, out var skin) ? skin : skins["BackpackStraps"]).sharedMaterials;
        }
        return owner.gameObject.AddComponent<MemoryForm>();
    }
}
