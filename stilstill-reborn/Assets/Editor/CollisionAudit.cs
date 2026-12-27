using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using MistAndEcho.Player;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Walks a capsule of Daniel's size over everything he can reach and reports visible geometry that ends up inside him.
/// Seeds are places the full route has really stood on, so closed doors do not hide a room.
/// </summary>
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public static class CollisionAudit
{
    const float Cell = .2f, Radius = .34f, Height = 1.74f, Step = .17f;
    static readonly RaycastHit[] hits = new RaycastHit[24];
    static readonly Collider[] over = new Collider[24];
    static Transform player;
    public static Dictionary<(int, int), List<float>> floor;

    static bool Solid(Collider c) => c && !c.isTrigger && !c.transform.IsChildOf(player);

    static bool Ground(float x, float y, float z, float up, float down, out float at)
    {
        at = float.NegativeInfinity;
        int n = Physics.RaycastNonAlloc(new Vector3(x, y + up, z), Vector3.down, hits, up + down, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
            if (Solid(hits[i].collider) && hits[i].normal.y > .68f && hits[i].point.y > at) at = hits[i].point.y;
        return at > float.NegativeInfinity;
    }

    // A bank too steep to climb is still ground. Only the absence of any collider is a hole in the world.
    static bool Anything(float x, float y, float z)
    {
        int n = Physics.RaycastNonAlloc(new Vector3(x, y + 1.5f, z), Vector3.down, hits, 9, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++) if (Solid(hits[i].collider)) return true;
        return false;
    }

    static bool Fits(float x, float y, float z)
    {
        int n = Physics.OverlapCapsuleNonAlloc(new Vector3(x, y + Step + Radius, z), new Vector3(x, y + Height - Radius, z), Radius, over, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++) if (Solid(over[i])) return false;
        return true;
    }

    public static void Flood(IEnumerable<Vector3> seeds)
    {
        player = Object.FindAnyObjectByType<ThirdPersonMover>().transform;
        Physics.SyncTransforms();
        floor = new Dictionary<(int, int), List<float>>();
        var open = new Queue<(int, int, float)>();
        void Visit(int i, int j, float from, float down)
        {
            float x = i * Cell, z = j * Cell;
            if (!Ground(x, from, z, .27f, down, out float y)) return;
            if (floor.TryGetValue((i, j), out var known)) { foreach (float k in known) if (Mathf.Abs(k - y) < .5f) return; }
            if (!Fits(x, y, z)) return;
            if (known == null) floor[(i, j)] = known = new List<float>(1);
            known.Add(y);
            open.Enqueue((i, j, y));
        }
        foreach (var s in seeds) Visit(Mathf.RoundToInt(s.x / Cell), Mathf.RoundToInt(s.z / Cell), s.y + .1f, 1);
        while (open.Count > 0)
        {
            if (floor.Count > 2500000) throw new InvalidOperationException("Flood incomplete: check world boundaries");
            var (i, j, y) = open.Dequeue();
            Visit(i + 1, j, y, 2.5f); Visit(i - 1, j, y, 2.5f); Visit(i, j + 1, y, 2.5f); Visit(i, j - 1, y, 2.5f);
        }
    }

    // Coarse 2 m tiles with the lowest and highest floor in them: throws away nearly every triangle at once.
    static Dictionary<(int, int), Vector2> tiles;
    static void Tile()
    {
        tiles = new Dictionary<(int, int), Vector2>();
        foreach (var k in floor)
            foreach (float y in k.Value)
                for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++)
                {
                    var key = (Mathf.FloorToInt((k.Key.Item1 + i) * Cell / 2), Mathf.FloorToInt((k.Key.Item2 + j) * Cell / 2));
                    tiles[key] = tiles.TryGetValue(key, out var v) ? new Vector2(Mathf.Min(v.x, y), Mathf.Max(v.y, y)) : new Vector2(y, y);
                }
    }
    static bool Near(Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 lo = Vector3.Min(a, Vector3.Min(b, c)), hi = Vector3.Max(a, Vector3.Max(b, c));
        for (int i = Mathf.FloorToInt(lo.x / 2); i <= Mathf.FloorToInt(hi.x / 2); i++)
            for (int j = Mathf.FloorToInt(lo.z / 2); j <= Mathf.FloorToInt(hi.z / 2); j++)
                if (tiles.TryGetValue((i, j), out var v) && hi.y > v.x + .28f && lo.y < v.y + 1.62f) return true;
        return false;
    }

    public const float Unit = Cell;

    /// Places he can drop into and never leave: no way back to where the route runs.
    public static List<Vector3> Traps(IEnumerable<Vector3> seeds)
    {
        var back = new HashSet<(int, int, int)>();
        var open = new Queue<(int, int, int)>();
        foreach (var s in seeds)
        {
            var key = (Mathf.RoundToInt(s.x / Cell), Mathf.RoundToInt(s.z / Cell));
            if (floor.TryGetValue(key, out var ys)) for (int n = 0; n < ys.Count; n++) if (back.Add((key.Item1, key.Item2, n))) open.Enqueue((key.Item1, key.Item2, n));
        }
        var sides = new[] { (1, 0), (-1, 0), (0, 1), (0, -1) };
        while (open.Count > 0)
        {
            var (i, j, n) = open.Dequeue();
            float y = floor[(i, j)][n];
            foreach (var (dx, dz) in sides)
            {
                if (!floor.TryGetValue((i + dx, j + dz), out var ys)) continue;
                for (int m = 0; m < ys.Count; m++) // from there to here: a climb of one step, or a fall
                    if (y - ys[m] < .28f && ys[m] - y < 2.5f && back.Add((i + dx, j + dz, m))) open.Enqueue((i + dx, j + dz, m));
            }
        }
        var lost = new List<Vector3>();
        foreach (var k in floor) for (int n = 0; n < k.Value.Count; n++)
            if (!back.Contains((k.Key.Item1, k.Key.Item2, n))) lost.Add(new Vector3(k.Key.Item1 * Cell, k.Value[n], k.Key.Item2 * Cell));
        return lost;
    }

    /// Floor lying deeper than knee under a water surface.
    public static List<Vector3> Wet(float depth = .3f)
    {
        var wet = new List<Vector3>();
        var water = new List<MeshCollider>();
        foreach (var r in Object.FindObjectsByType<MeshRenderer>())
            if (r.sharedMaterials.Any(m => m && m.name.Contains("Stream")) && r.GetComponent<MeshFilter>() is { sharedMesh: not null } f)
            {
                var go = new GameObject("audit water") { hideFlags = HideFlags.HideAndDontSave };
                go.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
                go.transform.localScale = r.transform.lossyScale;
                var c = go.AddComponent<MeshCollider>(); c.sharedMesh = f.sharedMesh;
                water.Add(c);
            }
        Physics.SyncTransforms();
        foreach (var k in floor)
            foreach (float y in k.Value)
                foreach (var c in water)
                {
                    var b = c.bounds; float x = k.Key.Item1 * Cell, z = k.Key.Item2 * Cell;
                    if (y > b.max.y - depth || x < b.min.x || x > b.max.x || z < b.min.z || z > b.max.z) continue;
                    if (c.Raycast(new Ray(new Vector3(x, y + 12, z), Vector3.down), out var h, 12 - depth) && h.point.y < y + 6) { wet.Add(new Vector3(x, y, z)); break; }
                }
        foreach (var c in water) Object.DestroyImmediate(c.gameObject);
        Physics.SyncTransforms();
        return wet;
    }

    /// Cells from which one more step ends in nothing at all.
    public static List<Vector3> Voids()
    {
        var edge = new List<Vector3>();
        var sides = new[] { (1, 0), (-1, 0), (0, 1), (0, -1) };
        foreach (var k in floor)
            foreach (float y in k.Value)
                foreach (var (dx, dz) in sides)
                {
                    bool falls = true;
                    for (int s = 1; s <= 3 && falls; s++)
                    {
                        float x = (k.Key.Item1 + dx * s) * Cell, z = (k.Key.Item2 + dz * s) * Cell;
                        falls = !floor.ContainsKey((k.Key.Item1 + dx * s, k.Key.Item2 + dz * s)) && Fits(x, y, z) &&
                            !Anything(x, y, z);
                    }
                    if (falls) { edge.Add(new Vector3(k.Key.Item1 * Cell, y, k.Key.Item2 * Cell)); break; }
                }
        return edge;
    }

    static bool Inside(Vector3 p)
    {
        int ci = Mathf.RoundToInt(p.x / Cell), cj = Mathf.RoundToInt(p.z / Cell);
        for (int i = ci - 1; i <= ci + 1; i++)
            for (int j = cj - 1; j <= cj + 1; j++)
            {
                if (!floor.TryGetValue((i, j), out var ys)) continue;
                float dx = i * Cell - p.x, dz = j * Cell - p.z;
                if (dx * dx + dz * dz > .15f * .15f) continue;
                foreach (float y in ys) if (p.y - y > .28f && p.y - y < 1.62f) return true;
            }
        return false;
    }

    public class Find { public Renderer r; public int count; public Dictionary<(int, int), int> at = new(); public float low = 99, high = -99; }

    public static List<Find> Scan(Func<Renderer, bool> skip)
    {
        var found = new List<Find>();
        Tile();
        foreach (var r in Object.FindObjectsByType<MeshRenderer>())
        {
            if (!r.enabled || !r.gameObject.activeInHierarchy || r.transform.IsChildOf(player) || skip(r)) continue;
            var f = r.GetComponent<MeshFilter>();
            if (!f || !f.sharedMesh) continue;
            var b = r.bounds;
            if (!Near(b.min, b.max, b.center)) continue;
            Find find = null;
            var m = r.localToWorldMatrix;
            using var data = MeshUtility.AcquireReadOnlyMeshData(f.sharedMesh);
            using var v = new NativeArray<Vector3>(data[0].vertexCount, Allocator.Temp);
            data[0].GetVertices(v);
            var w = new Vector3[v.Length];
            for (int i = 0; i < w.Length; i++) w[i] = m.MultiplyPoint3x4(v[i]);
            for (int s = 0; s < data[0].subMeshCount; s++)
            {
                if (data[0].GetSubMesh(s).topology != MeshTopology.Triangles) continue;
                using var ix = new NativeArray<int>(data[0].GetSubMesh(s).indexCount, Allocator.Temp);
                data[0].GetIndices(ix, s);
                for (int t = 0; t + 2 < ix.Length; t += 3)
                {
                    Vector3 a = w[ix[t]], e1 = w[ix[t + 1]] - a, e2 = w[ix[t + 2]] - a;
                    if (Mathf.Abs(Vector3.Cross(e1, e2).normalized.y) > .8f && Mathf.Max(e1.sqrMagnitude, e2.sqrMagnitude) > 9) continue; // ground
                    if (!Near(a, a + e1, a + e2)) continue;
                    int n = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(e1.magnitude, e2.magnitude) / .12f), 1, 200);
                    for (int i = 0; i <= n; i++)
                        for (int j = 0; j <= n - i; j++)
                        {
                            Vector3 p = a + e1 * ((float)i / n) + e2 * ((float)j / n);
                            if (!Inside(p)) continue;
                            find ??= new Find { r = r };
                            find.count++;
                            var key = (Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.z));
                            find.at.TryGetValue(key, out int c); find.at[key] = c + 1;
                        }
                }
            }
            if (find != null) found.Add(find);
        }
        return found.OrderByDescending(x => x.count).ToList();
    }

    public static string PathOf(Transform t)
    {
        string s = t.name;
        for (var p = t.parent; p; p = p.parent) s = p.name + "/" + s;
        return s;
    }

    public static Vector3[] Seeds() => File.ReadAllLines("Tools/Audit/seeds.txt").Select(l => l.Split(',').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray())
        .Select(a => new Vector3(a[0], a[1], a[2])).ToArray();

    public static string Run()
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        Flood(Seeds());
        double flood = clock.Elapsed.TotalSeconds;
        var edge = Voids();
        var wet = Wet();
        var trap = Traps(Seeds());
        wet.AddRange(trap);
        var found = Scan(r => r.sharedMaterials.All(m => !m || m.renderQueue >= 3000 || m.shader.name.Contains("Plants") || m.shader.name.Contains("Memory") ||
            m.name.Contains("Stream") || m.name.Contains("Water")) || PathOf(r.transform).StartsWith("05_Echoes"));
        var sb = new StringBuilder();
        sb.AppendLine($"cells {floor.Count} flood {flood:F1}s total {clock.Elapsed.TotalSeconds:F1}s finds {found.Count} void {edge.Count} wet {wet.Count - trap.Count} trap {trap.Count}");
        sb.AppendLine("TRAP " + string.Join(" ", trap.GroupBy(e => (Mathf.RoundToInt(e.x / 8) * 8, Mathf.RoundToInt(e.z / 8) * 8)).OrderByDescending(g => g.Count()).Take(60).Select(g => $"({g.Key.Item1},{g.Key.Item2}):{g.Count()}")));
        foreach (var s in Seeds()) if (!floor.ContainsKey((Mathf.RoundToInt(s.x / Cell), Mathf.RoundToInt(s.z / Cell)))) sb.AppendLine("LOST " + s);
        sb.AppendLine("VOID " + string.Join(" ", edge.GroupBy(e => (Mathf.RoundToInt(e.x / 4) * 4, Mathf.RoundToInt(e.z / 4) * 4)).Select(g => $"({g.Key.Item1},{g.Key.Item2}):{g.Count()}")));
        foreach (var f in found)
            sb.AppendLine($"{f.count}\t{PathOf(f.r.transform)}\t{string.Join(",", f.r.sharedMaterials.Select(m => m ? m.name + "[" + m.shader.name + "]" : "null"))}\t" +
                string.Join(" ", f.at.OrderByDescending(k => k.Value).Take(8).Select(k => $"({k.Key.Item1},{k.Key.Item2}):{k.Value}")));
        File.WriteAllText("Logs/Director/audit.txt", sb.ToString());
        Map(found, edge, wet, "Logs/Director/audit.png");
        return sb.ToString().Substring(0, Mathf.Min(sb.Length, 200));
    }

    static void Map(List<Find> found, List<Vector3> edge, List<Vector3> wet, string path)
    {
        int x0 = floor.Keys.Min(k => k.Item1) - 5, x1 = floor.Keys.Max(k => k.Item1) + 5, z0 = floor.Keys.Min(k => k.Item2) - 5, z1 = floor.Keys.Max(k => k.Item2) + 5;
        var tex = new Texture2D(x1 - x0 + 1, z1 - z0 + 1, TextureFormat.RGB24, false);
        tex.SetPixels32(new Color32[tex.width * tex.height]);
        foreach (var k in floor) { float g = Mathf.InverseLerp(-2, 6, k.Value[0]); tex.SetPixel(k.Key.Item1 - x0, k.Key.Item2 - z0, new Color(.2f + g * .5f, .45f, .6f - g * .4f)); }
        foreach (var w in wet) tex.SetPixel(Mathf.RoundToInt(w.x / Cell) - x0, Mathf.RoundToInt(w.z / Cell) - z0, Color.cyan);
        foreach (var f in found)
            foreach (var c in f.at)
                if (c.Value > 6)
                    for (int i = -2; i <= 2; i++) for (int j = -2; j <= 2; j++)
                        tex.SetPixel(Mathf.RoundToInt(c.Key.Item1 / Cell) - x0 + i, Mathf.RoundToInt(c.Key.Item2 / Cell) - z0 + j, Color.red);
        foreach (var e in edge) for (int i = -3; i <= 3; i++) for (int j = -3; j <= 3; j++) tex.SetPixel(Mathf.RoundToInt(e.x / Cell) - x0 + i, Mathf.RoundToInt(e.z / Cell) - z0 + j, Color.magenta);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        File.WriteAllText(path + ".txt", $"{x0} {x1} {z0} {z1}");
    }
}
