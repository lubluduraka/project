using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace MistAndEcho.Shore
{
    // West Wind 06: UV2 holds (one-based strand ID, bend weight). Zero means fixed.
    [DisallowMultipleComponent]
    public sealed class ScarecrowWind : MonoBehaviour
    {
        public TextAsset clip;
        MeshFilter filter;
        Mesh source, mesh;
        Renderer surface;
        Vector3[] vertices, offsets, motion;
        readonly List<(int vertex, int strand, float weight, Vector3 rest)> moving = new();
        float[] samples;
        int frames, fps;

        void Awake()
        {
            var model = transform.Find("Model");
            filter = model ? model.GetComponentInChildren<MeshFilter>() : null;
            source = filter ? filter.sharedMesh : null;
            if (!clip || !source || !source.isReadable || !source.HasVertexAttribute(VertexAttribute.TexCoord1))
            {
                Debug.LogError("Scarecrow needs its wind clip and readable UV2 bindings.", this);
                enabled = false;
                return;
            }

            // bake_wind.py writes WND1, strand count, frame count and fps, then one
            // local-space bend vector and a sampled influence curve per strand.
            using var reader = new BinaryReader(new MemoryStream(clip.bytes));
            if (reader.ReadUInt32() != 0x31444E57) throw new InvalidDataException("Expected WND1");
            int count = reader.ReadInt32();
            frames = reader.ReadInt32();
            fps = reader.ReadInt32();
            if (count < 1 || frames < 1 || fps < 1 || reader.BaseStream.Length != 16 + 4L * count * (3L + frames))
                throw new InvalidDataException("Invalid wind clip dimensions.");
            offsets = new Vector3[count + 1];
            motion = new Vector3[count + 1];
            samples = new float[(count + 1) * frames];
            for (int id = 1; id <= count; id++)
            {
                offsets[id] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                for (int i = 0; i < frames; i++) samples[id * frames + i] = reader.ReadSingle();
            }

            // Decode once so the rigid body and tied roots need no per-frame work.
            vertices = source.vertices;
            var bindings = source.uv2;
            for (int i = 0; i < bindings.Length; i++)
            {
                int id = Mathf.RoundToInt(bindings[i].x);
                if (id == 0) continue;
                if (id < 1 || id > count) throw new InvalidDataException("Wind clip and mesh do not match.");
                moving.Add((i, id, bindings[i].y, vertices[i]));
            }
            surface = filter.GetComponent<Renderer>();
            mesh = filter.mesh;
            mesh.MarkDynamic();
            var bounds = source.bounds;
            bounds.Expand(.10f);
            mesh.bounds = bounds;
            Pose(0);
        }

        void LateUpdate()
        {
            if (mesh && Time.timeScale > 0 && surface.isVisible)
                Pose(Time.timeAsDouble * fps);
        }

        void Pose(double frame)
        {
            // Wrap before narrowing to float: a value just below the end can round up to frames.
            frame %= frames;
            int a = (int)frame, b = (a + 1) % frames;
            float t = (float)(frame - a);
            for (int id = 1; id < offsets.Length; id++)
            {
                int start = id * frames;
                motion[id] = offsets[id] * Mathf.Lerp(samples[start + a], samples[start + b], t);
            }
            foreach (var point in moving)
                vertices[point.vertex] = point.rest + motion[point.strand] * point.weight;
            mesh.SetVertices(vertices, 0, vertices.Length, MeshUpdateFlags.DontRecalculateBounds);
        }

        void OnDestroy()
        {
            if (!mesh) return;
            if (filter && filter.sharedMesh == mesh) filter.sharedMesh = source;
            Destroy(mesh);
        }
    }
}
