using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MistAndEcho.Narrative
{
    // Draw the imported Blender meshes offscreen: no scene lights, colliders or camera layers
    // to restore. The moving leaf carries the old recto and the new verso at the same time.
    internal sealed class NotebookModel : IDisposable
    {
        readonly GameObject binding;
        readonly Dictionary<string, Mesh> pieces = new();
        readonly SkinnedMeshRenderer leaf;
        readonly Mesh curled = new() { name = "Turning sheet" };
        readonly Material material = new(Resources.Load<Shader>("Notebook/Binding"));
        readonly Texture linen = Resources.Load<Texture2D>("Notebook/Linen");
        readonly TextGenerator generator = new();
        readonly RenderTexture result = Surface(1280, 864);
        RenderTexture current = Surface(1200, 780), previous = Surface(1200, 780);
        NotebookSpread? painted;
        float echo = -1;
        readonly Action<NotebookSpread> draw;
        bool moving;
        readonly string[] leftEdges = new string[8], rightEdges = new string[8];

        static RenderTexture Surface(int w, int h) => new(w * 2, h * 2, 0) {
            name = "Notebook", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
        };

        public NotebookModel(Action<NotebookSpread> paint)
        {
            draw = paint;
            binding = Object.Instantiate(Resources.Load<GameObject>("Notebook/FieldBook"));
            binding.hideFlags = HideFlags.HideAndDontSave;
            foreach (var renderer in binding.GetComponentsInChildren<Renderer>()) renderer.enabled = false;
            foreach (var part in binding.GetComponentsInChildren<MeshFilter>()) pieces.Add(part.name, part.sharedMesh);
            leaf = binding.GetComponentInChildren<SkinnedMeshRenderer>();
            for (int i = 0; i < 8; ++i) { leftEdges[i] = "LeftEdge" + i; rightEdges[i] = "RightEdge" + i; }
        }

        public void Invalidate() => painted = null;
        public void Dispose()
        {
            Object.Destroy(binding);
            Object.Destroy(material);
            Object.Destroy(curled);
            foreach (var rt in new[] { result, current, previous }) { rt.Release(); Object.Destroy(rt); }
        }

        // The art uses a 1200 x 780 top-left coordinate system. Request glyphs at twice
        // that resolution and bake them together with the evidence before animating.
        public void Write(Rect rect, string words, Font font, float size, Color ink)
        {
            var settings = new TextGenerationSettings {
                font = font, fontSize = Mathf.RoundToInt(size * 2), color = Color.white,
                generationExtents = rect.size * 2, scaleFactor = 1, lineSpacing = .98f,
                textAnchor = TextAnchor.UpperLeft, pivot = Vector2.up,
                horizontalOverflow = HorizontalWrapMode.Wrap, verticalOverflow = VerticalWrapMode.Overflow,
                generateOutOfBounds = true, alignByGeometry = true
            };
            while (settings.fontSize > size * 1.65f && generator.GetPreferredHeight(words, settings) > rect.height * 2)
                settings.fontSize--;
            generator.Populate(words, settings);
            material.mainTexture = font.material.mainTexture;
            material.SetColor("_Ink", ink);
            material.SetPass(1);
            var vertices = generator.verts;
            GL.Begin(GL.QUADS);
            for (int i = 0; i < vertices.Count; i++)
            {
                var v = vertices[i];
                GL.TexCoord2(v.uv0.x, v.uv0.y);
                GL.Vertex3(rect.x + v.position.x / 2, rect.y - v.position.y / 2, 0);
            }
            GL.End();
        }

        public int CountLines(float width, string words, Font font, float size)
        {
            if (string.IsNullOrEmpty(words) || !font) return 0;
            var settings = new TextGenerationSettings
            {
                font = font, fontSize = Mathf.RoundToInt(size * 2f), color = Color.white,
                generationExtents = new Vector2(width * 2f, 2000f), scaleFactor = 1f, lineSpacing = 1f,
                textAnchor = TextAnchor.UpperLeft, pivot = Vector2.up,
                horizontalOverflow = HorizontalWrapMode.Wrap, verticalOverflow = VerticalWrapMode.Overflow,
                generateOutOfBounds = true, alignByGeometry = false
            };
            generator.Populate(words, settings);
            return generator.lineCount;
        }

        public void WriteOnRules(float x, float width, float[] ruleYs, string words, Font font, float size, Color ink, float baselineLift = 2f)
        {
            if (string.IsNullOrEmpty(words) || !font || ruleYs == null || ruleYs.Length == 0) return;

            int maxFont = Mathf.RoundToInt(size * 2f);
            int minFont = Mathf.Max(12, Mathf.RoundToInt(size * 1.45f));
            int fontSize = maxFont;
            TextGenerationSettings wrapSettings;
            do
            {
                wrapSettings = new TextGenerationSettings
                {
                    font = font, fontSize = fontSize, color = Color.white,
                    generationExtents = new Vector2(width * 2f, 2000f), scaleFactor = 1f, lineSpacing = 1f,
                    textAnchor = TextAnchor.UpperLeft, pivot = Vector2.up,
                    horizontalOverflow = HorizontalWrapMode.Wrap, verticalOverflow = VerticalWrapMode.Overflow,
                    generateOutOfBounds = true, alignByGeometry = false
                };
                generator.Populate(words, wrapSettings);
                if (generator.lineCount <= ruleYs.Length || fontSize <= minFont) break;
                fontSize--;
            } while (true);

            var lines = new List<string>(generator.lineCount);
            var genLines = generator.lines;
            for (int i = 0; i < genLines.Count; i++)
            {
                int start = genLines[i].startCharIdx;
                int end = i + 1 < genLines.Count ? genLines[i + 1].startCharIdx : words.Length;
                if (start >= words.Length) break;
                end = Mathf.Clamp(end, start, words.Length);
                lines.Add(words.Substring(start, end - start).TrimEnd('\r', '\n', ' '));
            }

            var lineSettings = new TextGenerationSettings
            {
                font = font, fontSize = fontSize, color = Color.white,
                generationExtents = new Vector2(width * 2f, 400f), scaleFactor = 1f, lineSpacing = 1f,
                textAnchor = TextAnchor.UpperLeft, pivot = Vector2.up,
                horizontalOverflow = HorizontalWrapMode.Overflow, verticalOverflow = VerticalWrapMode.Overflow,
                generateOutOfBounds = true, alignByGeometry = false
            };

            generator.Populate("Н", lineSettings);
            float minY = -fontSize * 0.85f;
            var probeVerts = generator.verts;
            if (probeVerts.Count > 0)
            {
                minY = probeVerts[0].position.y;
                for (int i = 1; i < probeVerts.Count; i++)
                    if (probeVerts[i].position.y < minY) minY = probeVerts[i].position.y;
            }

            int count = Mathf.Min(lines.Count, ruleYs.Length);
            for (int i = 0; i < count; i++)
            {
                if (string.IsNullOrWhiteSpace(lines[i])) continue;
                generator.Populate(lines[i], lineSettings);
                var vertices = generator.verts;
                if (vertices.Count == 0) continue;

                material.mainTexture = font.material.mainTexture;
                material.SetColor("_Ink", ink);
                material.SetPass(1);

                float yTop = ruleYs[i] - baselineLift + minY / 2f;
                GL.Begin(GL.QUADS);
                for (int vIdx = 0; vIdx < vertices.Count; vIdx++)
                {
                    var v = vertices[vIdx];
                    GL.TexCoord2(v.uv0.x, v.uv0.y);
                    GL.Vertex3(x + v.position.x / 2f, yTop - v.position.y / 2f, 0);
                }
                GL.End();
            }
        }

        void Paint(RenderTexture target, NotebookSpread page)
        {
            RenderTexture.active = target;
            GL.LoadPixelMatrix(0, 1200, 780, 0);
            GL.Clear(false, true, new Color(.89f,.85f,.77f));
            draw(page);
        }

        void Part(Mesh part, int kind, Texture face, Color tint, float hinge = 0, float side = 1)
        {
            material.SetFloat("_Kind", kind);
            material.SetFloat("_Hinge", hinge);
            material.SetFloat("_Side", side);
            material.SetColor("_Tint", tint);
            material.mainTexture = face;
            material.SetPass(0);
            Graphics.DrawMeshNow(part, Matrix4x4.identity);
        }

        void Half(bool left, Texture face, float angle)
        {
            string[] edges = left ? leftEdges : rightEdges;
            void Cover() => Part(pieces[left ? "LeftCover" : "RightCover"], 1, linen, Color.white, angle);
            void Page() => Part(pieces[left ? "LeftPage" : "RightPage"], 2, face, Color.white, angle, left ? -1 : 1);
            bool reverse = angle > Mathf.PI / 2;
            if (reverse) Page(); else Cover();
            for (int n = 0; n < edges.Length; n++)
            {
                int i = reverse ? edges.Length - n - 1 : n;
                float k = .74f + i*.027f + i%2*.087f;
                Part(pieces[edges[i]], 0, null, new Color(.88f*k,.79f*k,.65f*k), angle);
            }
            if (reverse) Cover(); else Page();
        }

        void Curl(float position, Texture recto, Texture verso)
        {
            int count = leaf.sharedMesh.blendShapeCount;
            float pose = position * count;
            for (int i = 0; i < count; ++i)
                leaf.SetBlendShapeWeight(i, 100 * Mathf.Max(0, 1 - Mathf.Abs(pose - i - 1)));
            leaf.BakeMesh(curled);
            material.SetTexture("_Back", verso);
            Part(curled, 3, recto, Color.white);
        }

        public Texture Render(NotebookReader reader)
        {
            bool changed = painted != reader.Current || !current.IsCreated();
            bool animating = reader.Opening > 0 || reader.Turn != 0;
            if (!changed && echo == reader.EchoBlend && !moving && !animating && result.IsCreated()) return result;
            var saved = RenderTexture.active;
            GL.PushMatrix();
            try
            {
                bool flipping = reader.Turn != 0;
                if (changed && flipping)
                {
                    (previous,current) = (current,previous);
                    if (painted != reader.Previous || !previous.IsCreated()) Paint(previous, reader.Previous);
                }
                if (changed || echo != reader.EchoBlend)
                {
                    Paint(current, reader.Current);
                    echo = reader.EchoBlend;
                    painted = reader.Current;
                }
                RenderTexture.active = result;
                GL.LoadPixelMatrix(0,1280,0,864);
                GL.Clear(false,true,Color.clear);
                float hinge = Mathf.SmoothStep(0,Mathf.PI,reader.Opening);
                float t = Mathf.SmoothStep(0,1,reader.Turn > 0 ? 1-reader.Turn : -reader.Turn);
                material.SetFloat("_Shadow", flipping ? Mathf.Sin(t*Mathf.PI) : 0);
                material.SetFloat("_ShadowSide", Mathf.Cos(t*Mathf.PI));
                material.SetFloat("_Offset", -295 * Mathf.SmoothStep(0,1,reader.Opening));
                Part(pieces["Ribbon"],0,null,new Color(.62f,.22f,.13f),hinge);
                Half(false, reader.Turn < 0 ? previous : current, 0);
                Half(true, reader.Turn > 0 ? previous : current, hinge);
                if (hinge < 1.5f) Part(pieces["Stitches"],0,null,new Color(.75f,.63f,.47f));
                if (flipping) Curl(t, reader.Turn > 0 ? previous : current, reader.Turn > 0 ? current : previous);
                moving = animating;
                return result;
            }
            finally { GL.PopMatrix(); RenderTexture.active = saved; }
        }
    }
}
