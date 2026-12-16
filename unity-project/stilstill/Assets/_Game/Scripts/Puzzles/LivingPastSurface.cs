using System.Collections.Generic;
using MistAndEcho.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace MistAndEcho.Puzzles
{
    // The original trail still owns the support, wood surface and lifetime.
    // Bake its decorative slats once so every print, nail and crest shares a single draw.
    internal sealed class LivingPastSurface : System.IDisposable
    {
        private readonly GardenMemoryTrail trail;
        private readonly Transform deck;
        private readonly GameObject water, motes;
        private readonly Mesh planks, sparks;
        private readonly Material[] materials = new Material[3];
        private readonly List<Vector3> steps = new();
        private readonly int turn;
        private readonly List<Vector4> pivots = new();
        private readonly MistAndEcho.Player.ThirdPersonMover runner;
        private int first;
        private static readonly int Clock = Shader.PropertyToID("_Clock");
        private const float FirstStep = 1.48f, StrideTime = .36f;

        public LivingPastSurface(Transform garden, Shader shader)
        {
            runner = Object.FindAnyObjectByType<MistAndEcho.Player.ThirdPersonMover>();
            var swing = garden.Find("PastBoards/Swing_Right");
            var cart = garden.Find("PastBoards/Cart_Left");
            for (int kind = 0; kind < materials.Length; kind++)
            {
                var mat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave, renderQueue = 3001 + kind };
                materials[kind] = mat;
                mat.SetFloat("_Kind", kind);
                mat.SetColor("_Dark", Tint(Palette.ShadowCool));
                mat.SetColor("_Silver", Tint(Palette.HeroSecondary));
            }
            trail = new GardenMemoryTrail(garden, swing, materials[1]);
            deck = garden.Find("Memory boardwalk");
            planks = BakePlanks(cart.localPosition, swing.localPosition, out turn);
            sparks = BakeMotes();
            Draw("Living planks", deck, planks, 1);
            var lake = garden.Find("Floodplain/Shallow water • 16cm");
            water = Draw("Living ripples", garden, lake.GetComponent<MeshFilter>().sharedMesh, 0);
            water.transform.localPosition = lake.localPosition + Vector3.up * .006f;
            motes = Draw("Living motes", garden, sparks, 2);
            Hide();

            GameObject Draw(string name, Transform parent, Mesh mesh, int kind)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.sharedMaterial = materials[kind];
                return go;
            }
        }

        private static Color Tint(Color color) =>
            QualitySettings.activeColorSpace == ColorSpace.Linear ? color.linear : color;

        private Mesh BakePlanks(Vector3 cart, Vector3 swing, out int corner)
        {
            var vertices = new List<Vector3>();
            var indices = new List<int>();
            var local = new List<Vector3>();
            var slats = deck.GetComponentsInChildren<MeshFilter>(true);
            var cube = slats[0].sharedMesh;
            var points = cube.vertices;
            var faces = cube.triangles;
            corner = -1;
            // Walk opposite the construction order, from the cart towards the gate.
            for (int i = slats.Length - 1; i >= 0; i--)
            {
                var slat = slats[i];
                slat.GetComponent<Renderer>().enabled = false;
                var pose = deck.worldToLocalMatrix * slat.transform.localToWorldMatrix;
                var center = pose.MultiplyPoint3x4(Vector3.zero);
                bool across = center.x < cart.x - .65f && center.x > swing.x + .65f;
                bool orchard = center.x <= swing.x + .65f && center.z >= swing.z - .15f;
                int id = -100;
                if (across || orchard)
                {
                    if (orchard && corner < 0) corner = steps.Count;
                    id = steps.Count;
                    var foot = new Vector3((id % 2 == 0 ? 1 : -1) * .092f, .5f, 0);
                    steps.Add(pose.MultiplyPoint3x4(foot));
                }
                int offset = vertices.Count;
                foreach (int index in faces) indices.Add(offset + index);
                foreach (var p in points)
                {
                    vertices.Add(pose.MultiplyPoint3x4(p));
                    local.Add(p);
                    pivots.Add(new Vector4(0, 0, id, i));
                }
            }
            var mesh = new Mesh { name = "Living past • boards" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, local);
            mesh.SetUVs(1, pivots);
            mesh.SetTriangles(indices, 0);
            mesh.bounds = new Bounds(mesh.bounds.center, mesh.bounds.size + Vector3.up * 1.6f);
            return mesh;
        }

        private Mesh BakeMotes()
        {
            // Seeded quads along the same route. Their drift and silhouettes are evaluated on the GPU.
            const int count = 320;
            var positions = new Vector3[count * 4];
            var uv = new Vector3[count * 4];
            var indices = new int[count * 6];
            var random = new System.Random(55);
            for (int i = 0; i < count; i++)
            {
                var center = steps[i % steps.Count];
                float spread = (i % 3 == 0) ? .94f : 4.4f;
                center.x += ((float)random.NextDouble() * 2 - 1) * spread;
                center.z += ((float)random.NextDouble() * 2 - 1) * spread;
                float seed = (float)random.NextDouble();
                for (int k = 0; k < 4; k++)
                {
                    positions[i * 4 + k] = center;
                    uv[i * 4 + k] = new Vector3((k & 1) * 2 - 1, (k >> 1) * 2 - 1, seed);
                }
                int n = 6 * i, v = 4 * i;
                indices[n] = indices[n + 3] = v;
                indices[n + 1] = v + 2;
                indices[n + 2] = indices[n + 4] = v + 3;
                indices[n + 5] = v + 1;
            }
            var mesh = new Mesh { name = "Living past • drifting lights", vertices = positions, triangles = indices };
            mesh.SetUVs(0, uv);
            mesh.bounds = new Bounds(mesh.bounds.center + Vector3.up * 2, mesh.bounds.size + Vector3.one * 6);
            return mesh;
        }

        public void Show(Vector3 origin, Vector3 anchor, LivingPastPreview.Look style, bool refresh)
        {
            if (!refresh)
            {
                // The combined mesh uses the same ordered landing times as TASK-54.
                int nearest = trail.NearestSlat(origin);
                float speed = runner ? runner.SprintSpeed : 3.6f;
                for (int i = 0; i < pivots.Count; i++)
                {
                    var p = pivots[i];
                    p.x = trail.DropDelay(Mathf.Abs((int)p.w - nearest), speed);
                    pivots[i] = p;
                }
                planks.SetUVs(1, pivots);
            }
            first = deck.InverseTransformPoint(anchor).x < -5 ? turn + 1 : 0;
            var tint = style switch
            {
                LivingPastPreview.Look.Surf => Palette.AccentMemory,
                LivingPastPreview.Look.Negative => Palette.HeroSecondary,
                _ => Palette.AccentWarm
            };
            foreach (var mat in materials)
            {
                mat.SetColor("_Tint", Tint(tint));
                mat.SetVector("_Start", new Vector4(origin.x, origin.z, first, 0));
                mat.SetFloat("_Style", (float)style);
            }
            trail.Show();
            water.SetActive(true);
            motes.SetActive(true);
        }

        public void Sample(float age, float sceneAge, float fade)
        {
            trail.Tick();
            materials[1].SetVector("_Drop", new Vector4(sceneAge, GardenMemoryTrail.FallTime,
                GardenMemoryTrail.FallHeight, GardenMemoryTrail.Height - deck.localPosition.y));
            var time = new Vector4(age, fade, (age - FirstStep) / StrideTime + first, StrideTime);
            foreach (var mat in materials) mat.SetVector(Clock, time);
        }

        public bool TryStep(float age, int index, out Vector3 position)
        {
            position = default;
            if (first + index >= steps.Count || age < FirstStep + index * StrideTime) return false;
            position = deck.TransformPoint(steps[first + index]);
            return true;
        }

        public void Hide()
        {
            trail.Hide();
            if (water) water.SetActive(false);
            if (motes) motes.SetActive(false);
        }

        public void Dispose()
        {
            Hide();
            trail.Dispose();
            if (water) Object.Destroy(water);
            if (motes) Object.Destroy(motes);
            Object.Destroy(planks);
            Object.Destroy(sparks);
            foreach (var mat in materials) Object.Destroy(mat);
        }
    }
}
