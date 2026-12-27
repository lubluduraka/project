using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Solid things are solid and the world has a shore. Everything here is derived from the audit, never placed by eye:
/// trunks from their own vertices, props from their own bounds, the outer limit from where the floor really ends.
/// </summary>
public static partial class DirectorBuild
{
    const string CollisionRoot = "08_Collision";

    static GameObject CollisionGroup(string name)
    {
        var root = GameObject.Find(CollisionRoot) ?? new GameObject(CollisionRoot);
        var old = root.transform.Find(name);
        if (old) Object.DestroyImmediate(old.gameObject);
        var go = new GameObject(name);
        go.transform.SetParent(root.transform, false);
        return go;
    }

    static List<Vector3> WorldVertices(MeshRenderer r)
    {
        var list = new List<Vector3>();
        var mesh = r.GetComponent<MeshFilter>()?.sharedMesh;
        if (!mesh) return list;
        using var data = MeshUtility.AcquireReadOnlyMeshData(mesh);
        using var v = new NativeArray<Vector3>(data[0].vertexCount, Allocator.Temp);
        data[0].GetVertices(v);
        var m = r.localToWorldMatrix;
        foreach (var p in v) list.Add(m.MultiplyPoint3x4(p));
        return list;
    }

    public static string Trunks()
    {
        var group = CollisionGroup("Trunks");
        Physics.SyncTransforms();
        int made = 0, had = 0;
        foreach (var r in Object.FindObjectsByType<MeshRenderer>())
        {
            if (!r.name.StartsWith("Trunk_") && r.name != "BareBranches_Veil_Bark") continue;
            var all = WorldVertices(r);
            if (all.Count == 0) continue;
            float low = all.Min(p => p.y);
            // Grove emits ten nine-sided stem sections before the roots and branches.
            // Low branches on small trees must not pull the capsule off the trunk.
            var stem = all.Take(10 * 9 * 2).Where(p => p.y > low + .5f && p.y < low + 2.2f).ToList();
            // Tall shoreline spruces have their first ring just above 2.2 m.
            if (stem.Count < 6) stem = all.Skip(18).Take(18).ToList();
            var c = new Vector3(stem.Average(p => p.x), 0, stem.Average(p => p.z));
            float radius = Mathf.Clamp(stem.Select(p => Vector2.Distance(new(p.x, p.z), new(c.x, c.z))).OrderBy(d => d).ElementAt(stem.Count * 2 / 3), .12f, .55f);
            if (Physics.OverlapSphere(new Vector3(c.x, low + 1.2f, c.z), .1f, ~0, QueryTriggerInteraction.Ignore).Any(x => x is CapsuleCollider)) { had++; continue; }
            var go = new GameObject("Trunk");
            go.transform.SetParent(group.transform, false);
            go.transform.position = new Vector3(c.x, low + 2, c.z);
            var cap = go.AddComponent<CapsuleCollider>();
            cap.radius = radius; cap.height = 5;
            made++;
        }
        EditorSceneManager.MarkSceneDirty(group.scene);
        return $"trunks made {made}, already solid {had}";
    }

    // The school asset has both leaves baked into three larger batches. Open them
    // around their hinges without changing the source used by the standalone school.
    static void OpenCampEntrance()
    {
        var ridge = GameObject.Find("Veil_Environment/03_SchoolHill/Ridge").transform;
        foreach (string part in new[] { "Veil_Boards", "Veil_Wood", "Veil_WoodDark" })
        {
            var filter = ridge.Find(part).GetComponent<MeshFilter>();
            string path = "Assets/_Game/Data/Chapter03/OpenGate_" + part + ".asset";
            if (AssetDatabase.GetAssetPath(filter.sharedMesh) == path) continue;
            var mesh = Object.Instantiate(filter.sharedMesh);
            var vertices = mesh.vertices;
            var normals = mesh.normals;
            var tangents = mesh.tangents;
            for (int i = 0; i < vertices.Length; i++)
            {
                var p = ridge.TransformPoint(vertices[i]);
                if (Mathf.Abs(p.x - 139) > .25f || Mathf.Abs(p.z - 91) > 2.3f || p.y > 3.6f) continue;
                float side = Mathf.Sign(p.z - 91);
                var hinge = new Vector3(139, 0, 91 + side * 2.27f);
                var turn = Quaternion.Euler(0, -side * 90, 0);
                vertices[i] = ridge.InverseTransformPoint(hinge + turn * (p - hinge));
                if (normals.Length > 0) normals[i] = turn * normals[i];
                if (tangents.Length > 0)
                {
                    Vector3 t = turn * (Vector3)tangents[i];
                    tangents[i] = new Vector4(t.x, t.y, t.z, tangents[i].w);
                }
            }
            mesh.vertices = vertices; mesh.normals = normals; mesh.tangents = tangents;
            mesh.RecalculateBounds();
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing) { EditorUtility.CopySerialized(mesh, existing); Object.DestroyImmediate(mesh); }
            else AssetDatabase.CreateAsset(mesh, path);
            filter.sharedMesh = existing ? existing : mesh;
        }
    }

    public static void Obstacles()
    {
        var group = CollisionGroup("Obstacles");
        void Box(string name, Vector3 center, Vector3 size, float yaw = 0, bool invisible = false)
        {
            var go = new GameObject(name) { layer = invisible ? 2 : 0 };
            go.transform.SetParent(group.transform, false);
            go.transform.SetPositionAndRotation(center, Quaternion.Euler(0, yaw, 0));
            go.AddComponent<BoxCollider>().size = size;
        }
        // Tie into Cut bank and both Ravine lips, keeping the bridge and trail open.
        void Limit(params Vector2[] points)
        {
            for (int i = 1; i < points.Length; i++)
            {
                var d = points[i] - points[i-1]; var p = (points[i] + points[i-1]) * .5f;
                Box("Forest edge", new(p.x, 5, p.y), new(.22f, 26, d.magnitude + .45f), Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, true);
            }
        }
        Limit(new(32, -5), new(49, -5), new(65, 6), new(95, 6), new(97, 63), new(94, 72), new(89, 76));
        Limit(new(32, 75), new(48, 75), new(60, 72), new(67.3f, 71));
        Limit(new(141, 95.33f), new(136, 97));
        Limit(new(141, 86.67f), new(141, 82));
        // The updated camp supplies its own gate mesh and approach colliders.
        if (!GameObject.Find("04_Camp/Camp approach"))
        {
            OpenCampEntrance();
            for (int i = 0; i < 3; i++) Box("Cabin", new(148 + 9*i, 3.3f, 85 + 4*i), new(6.7f, 3.3f, 5.2f));
            foreach (int side in new[] { -1, 1 })
            {
                Box("Gate post", new(139, 3.58f, 91 + side*2.39f), new(.4f, 4, .4f));
                Box("Open gate", new(140.14f, 2.52f, 91 + side*2.27f), new(2.28f, 1.65f, .22f));
                Box("Gate rail", new(138.56f, 2.44f, 91 + side*3.61f), new(9.25f, 1.6f, .14f));
                for (int j = 0; j < 5; j++) Box("Landing post", new(148 + side*1.14f, 2.1f, 100.16f + j*2.205f), new(.16f, 1.2f, .16f));
            }
            foreach (float x in new[] { 150f, 152f }) foreach (float z in new[] { 97f, 99f })
                Box("Tower footing", new(x, 5.95f, z), new(.7f, 9.12f, .7f));
        }
        Box("Viewfinder", new(170.5f, 2.38f, 152), new(.45f, 1.25f, .44f));
        Box("Direction", new(211, 2.42f, 154), new(1.6f, 1.45f, .16f));
        Box("Hanging lines", new(254, 3.45f, 133.7f), new(6, 2.5f, .65f));
        Box("Shed braces", new(258.23f, 2.88f, 134), new(2.56f, 2.35f, .65f));
        foreach (var r in Object.FindObjectsByType<MeshRenderer>())
        {
            var path = CollisionAudit.PathOf(r.transform);
            if (path.StartsWith("05_Echoes/")) continue;
            var b = r.bounds;
            if (r.name is "hand_truck" or "rusted_spade_01" or "fire_hydrant_aged" or "metal_jerrycan_green_body" or "wooden_crate_01" or "wooden_bucket_01" or "metal_toolbox_lid" or "wooden_ladder_steps" or "old_tyre" or "vintage_suitcase_01_bottom" or "vintage_suitcase_01_top" or "LindDrape")
            {
                if (b.size.magnitude < .36f || b.min.y > 2.6f) continue;
                Box(r.name, b.center, Vector3.Max(b.size, new(.12f,.25f,.12f)));
            }
            if (path.StartsWith("PolyHaven_Dressings/Ravine ") || r.name is "Skiff" or "Station_Pipes" or "BareTree" ||
                r.name is "RiverStones" or "Orchard_Veil_Cord" or "power_box_01_box" or "Post_Small" or "Room_Dispatch" ||
                path.Contains("/03_Chapel_Landmark/03_Chapel_Landmark_Veil_") ||
                path.StartsWith("04_Camp/StaticCamp/Veil_Stone ") && b.min.x > 290 && b.min.z < 110 ||
                path == "06_Cape/Cape/Quay" || path.Contains("/BendSign/") || path.Contains("/Waypost/") ||
                path.Contains("/BusShelterTrim/") || path.Contains("/HighStreet/Store/Store_Veil_Boards") ||
                path.Contains("/04_LindHouse/") && r.name == "Trim" && b.min.y < 1.95f ||
                path.Contains("/03_SchoolHill/Courts/") && r.name is "Zinc" or "Veil_Wood" or "Veil_Metal" or "Veil_Boards" ||
                path.Contains("/BellTowerStonework/") || path.Contains("/ForestRail/") ||
                path.Contains("/MarketCourt/MarketCourt_Veil_") || path.Contains("/Village/Cottage/Cottage_Veil_") ||
                path.Contains("/Pasture/Pasture_Veil_") || path.Contains("/Scarecrow/Scarecrow_Veil_") ||
                path.Contains("/LindExterior/LindExterior_Veil_") || path.Contains("/Quayside/Quayside_Veil_") ||
                path.Contains("/Orchard boundary/Orchard boundary_Veil_"))
            {
                var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                if (r.GetComponent<Collider>() || r.sharedMaterial.renderQueue >= 3000) continue;
                var go = new GameObject(r.name);
                go.transform.SetParent(group.transform, false);
                go.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
                go.transform.localScale = r.transform.lossyScale;
                go.AddComponent<MeshCollider>().sharedMesh = mesh;
            }
        }
        EditorSceneManager.MarkSceneDirty(group.scene);
    }

    /// The outer limit: a contour around everywhere the floor ends in nothing or goes under water.
    public static string Shore()
    {
        var group = CollisionGroup("Shore");
        Physics.SyncTransforms();
        CollisionAudit.Flood(CollisionAudit.Seeds());
        var bad = new HashSet<(int, int)>();
        const float grid = .4f;
        void Mark(Vector3 p, float reach)
        {
            int n = Mathf.CeilToInt(reach / grid), i = Mathf.RoundToInt(p.x / grid), j = Mathf.RoundToInt(p.z / grid);
            for (int a = -n; a <= n; a++) for (int b = -n; b <= n; b++)
                if ((a * a + b * b) * grid * grid <= reach * reach) bad.Add((i + a, j + b));
        }
        foreach (var p in CollisionAudit.Wet()) Mark(p, .3f);
        foreach (var p in CollisionAudit.Traps(CollisionAudit.Seeds())) Mark(p, .3f);
        // Piers and the station yard end close to where people have to stand.
        foreach (var p in CollisionAudit.Voids()) Mark(p, p.x > 215 ? .3f : 2.6f);
        var good = new Dictionary<(int, int), float>();
        foreach (var k in CollisionAudit.floor)
        {
            var key = (Mathf.RoundToInt(k.Key.Item1 * CollisionAudit.Unit / grid), Mathf.RoundToInt(k.Key.Item2 * CollisionAudit.Unit / grid));
            if (!bad.Contains(key)) good[key] = k.Value.Max();
        }
        // Unit edges between good and bad, joined into runs.
        var next = new Dictionary<(int, int), List<(int, int)>>();
        var height = new Dictionary<(int, int), float>();
        void Edge((int, int) a, (int, int) b, float y)
        {
            foreach (var (s, t) in new[] { (a, b), (b, a) })
            {
                if (!next.TryGetValue(s, out var l)) next[s] = l = new List<(int, int)>();
                l.Add(t);
                height[s] = height.TryGetValue(s, out float h) ? Mathf.Max(h, y) : y;
            }
        }
        foreach (var g in good)
        {
            var (i, j) = g.Key;
            if (bad.Contains((i + 1, j))) Edge((i + 1, j), (i + 1, j + 1), g.Value);
            if (bad.Contains((i - 1, j))) Edge((i, j), (i, j + 1), g.Value);
            if (bad.Contains((i, j + 1))) Edge((i, j + 1), (i + 1, j + 1), g.Value);
            if (bad.Contains((i, j - 1))) Edge((i, j), (i + 1, j), g.Value);
        }
        int boxes = 0; float length = 0;
        while (true)
        {
            var start = next.Where(k => k.Value.Count == 1).Select(k => ((int, int)?)k.Key).FirstOrDefault() ?? next.Where(k => k.Value.Count > 0).Select(k => ((int, int)?)k.Key).FirstOrDefault();
            if (start == null) break;
            var line = new List<Vector3>();
            var at = start.Value;
            while (true)
            {
                line.Add(new Vector3((at.Item1 - .5f) * grid, height[at], (at.Item2 - .5f) * grid));
                if (next[at].Count == 0) break;
                var to = next[at][0];
                next[at].RemoveAt(0); next[to].Remove(at);
                at = to;
            }
            var bend = Simplify(line, .32f);
            for (int i = 0; i + 1 < bend.Count; i++)
            {
                Vector3 a = bend[i], b = bend[i + 1], flat = new(b.x - a.x, 0, b.z - a.z);
                if (flat.sqrMagnitude < .01f) continue;
                var go = new GameObject("Shore") { layer = 2 }; // the camera must not feel it
                go.transform.SetParent(group.transform, false);
                go.transform.SetPositionAndRotation(new Vector3((a.x + b.x) / 2, (a.y + b.y) / 2 + .8f, (a.z + b.z) / 2), Quaternion.LookRotation(flat));
                go.AddComponent<BoxCollider>().size = new Vector3(.24f, 6 + Mathf.Abs(a.y - b.y), flat.magnitude + .2f);
                boxes++; length += flat.magnitude;
            }
        }
        EditorSceneManager.MarkSceneDirty(group.scene);
        return $"shore boxes {boxes}, {length:F0} m";
    }

    static List<Vector3> Simplify(List<Vector3> p, float e)
    {
        if (p.Count < 3) return p;
        bool ring = Vector2.Distance(new(p[0].x, p[0].z), new(p[^1].x, p[^1].z)) < .01f;
        if (ring)
        {
            int half = p.Count / 2;
            var one = Simplify(p.GetRange(0, half + 1), e);
            one.AddRange(Simplify(p.GetRange(half, p.Count - half), e).Skip(1));
            return one;
        }
        int far = 0; float worst = 0;
        var a = new Vector2(p[0].x, p[0].z); var d = (new Vector2(p[^1].x, p[^1].z) - a).normalized;
        for (int i = 1; i < p.Count - 1; i++)
        {
            var q = new Vector2(p[i].x, p[i].z) - a;
            float off = Mathf.Max(Mathf.Abs(q.x * d.y - q.y * d.x), Mathf.Abs(p[i].y - Mathf.Lerp(p[0].y, p[^1].y, (float)i / (p.Count - 1))) * .15f);
            if (off > worst) { worst = off; far = i; }
        }
        if (worst < e) return new List<Vector3> { p[0], p[^1] };
        var left = Simplify(p.GetRange(0, far + 1), e);
        left.AddRange(Simplify(p.GetRange(far, p.Count - far), e).Skip(1));
        return left;
    }
}
