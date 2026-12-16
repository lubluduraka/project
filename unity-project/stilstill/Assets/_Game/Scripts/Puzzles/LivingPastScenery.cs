using System.Collections.Generic;
using MistAndEcho.Core;
using UnityEngine;
using Look = MistAndEcho.Puzzles.LivingPastPreview.Look;

namespace MistAndEcho.Puzzles
{
    // The preview clock owns time, including pausing, replay and cancellation.
    internal sealed class LivingPastScenery : System.IDisposable
    {
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        private readonly Echo high, low, windows;
        private readonly Lamp left, right;
        private readonly Light attic;

        public Vector3 SwingPosition { get; }

        public LivingPastScenery(Transform garden)
        {
            var frame = garden.Find("TwinSwing");
            SwingPosition = frame.TransformPoint(Vector3.up * 1.4f);
            high = new Echo(frame, "Memory swing high");
            low = new Echo(frame, "Memory swing low");
            foreach (Transform part in frame)
            {
                if (part.name != "Seat") continue;
                var swing = part.localPosition.x < 0 ? high : low;
                swing.Add(part);
            }

            // The visible chains are separate scenery meshes. TwinSwing/Rope is disabled.
            foreach (var chain in garden.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!chain.name.StartsWith("Oxidised chain ", System.StringComparison.Ordinal)) continue;
                var swing = frame.InverseTransformPoint(chain.transform.position).x < 0 ? high : low;
                swing.Add(chain.transform);
            }

            var house = garden.Find("Sightline/HouseFrame");
            windows = new Echo(house, "Memory windows");
            foreach (Transform pane in house)
            {
                if (pane.name != "Lower window") continue;
                var lamp = new Lamp(windows, pane);
                if (pane.localPosition.x < 0) left = lamp;
                else right = lamp;
            }
            // Keep the gap to the lighthouse open. Only brush the wooden frame with light.
            attic = windows.Spill(Vector3.zero);
        }

        public void Sample(float age, float fade, Look style)
        {
            Color silver = Color.Lerp(Palette.HeroSecondary, Palette.AccentMemory, .14f);
            Color tint = style == Look.Negative ? silver : style == Look.Fireflies ? Palette.AccentWarm : Palette.AccentMemory;
            high.Swing(age - 2f, 17f, fade, tint, style);
            low.Swing(age - 2.72f, -11f, fade, tint, style);

            float glow = Ease(3.15f, 4f, age) * fade;
            windows.Show(glow > 0f);
            if (glow <= 0f) return;
            Color light = style == Look.Negative ? silver : Palette.AccentWarm;
            left.Illuminate(age - 3.15f, fade, light, style);
            right.Illuminate(age - 4.1f, fade, light, style);
            float sweep = Mathf.Sin((age - 5f) * Mathf.PI / 4f);
            attic.transform.localPosition = new Vector3(sweep * 1.1f, 5.06f, -1.42f);
            attic.color = light;
            attic.intensity = glow * (2.6f + 2.2f * sweep * sweep);
        }

        private static float Ease(float from, float to, float age) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, age));

        private static Color Radiance(Color tint, float strength) =>
            (QualitySettings.activeColorSpace == ColorSpace.Linear ? tint.linear : tint) * strength;

        public void Reset()
        {
            high.Show(false);
            low.Show(false);
            windows.Show(false);
        }

        public void Dispose()
        {
            Reset();
            high.Dispose();
            low.Dispose();
            windows.Dispose();
        }

        private sealed class Lamp
        {
            private readonly Material glass;
            private readonly Light spill;

            public Lamp(Echo windows, Transform pane)
            {
                glass = windows.Add(pane);
                spill = windows.Spill(pane.localPosition + Vector3.back * .96f);
            }

            public void Illuminate(float age, float fade, Color color, Look style)
            {
                float intensity = Ease(0f, style == Look.Negative ? .32f : .82f, age) * fade;
                if (style == Look.Fireflies)
                    intensity *= 1f + .22f * Mathf.Sin(age * 2.6f) + .1f * Mathf.Sin(age * 4.9f);
                glass.SetColor(Emission, Radiance(color, intensity * (style == Look.Negative ? 1.8f : 2.4f)));
                spill.color = color;
                spill.intensity = intensity * 4.6f;
            }
        }

        // Render-only copies keep the original seat colliders, joints and all shared assets intact.
        private sealed class Echo
        {
            private readonly Transform root;
            private readonly List<Renderer> originals = new();
            private readonly List<Material> materials = new();
            private float frequency;

            public Echo(Transform parent, string name)
            {
                root = new GameObject(name).transform;
                root.SetParent(parent, false);
                root.gameObject.SetActive(false);
                if (parent.name == "TwinSwing")
                {
                    root.localPosition = Vector3.up * parent.Find("Knot").localPosition.y;
                }
            }

            public Material Add(Transform source)
            {
                var original = source.GetComponent<MeshRenderer>();
                if (!original.forceRenderingOff) originals.Add(original);
                var copy = new GameObject(source.name).transform;
                copy.SetParent(root, false);
                copy.SetPositionAndRotation(source.position, source.rotation);
                copy.localScale = source.localScale;
                copy.gameObject.AddComponent<MeshFilter>().sharedMesh = source.GetComponent<MeshFilter>().sharedMesh;
                var material = new Material(original.sharedMaterial) { hideFlags = HideFlags.HideAndDontSave };
                material.EnableKeyword("_EMISSION");
                materials.Add(material);
                var renderer = copy.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.enabled = original.enabled && !original.forceRenderingOff;
                if (source.name == "Seat")
                {
                    // A shorter rope swings faster. The two seats gradually drift out of phase.
                    Vector3 arm = copy.localPosition;
                    arm.x = 0f;
                    frequency = Mathf.Sqrt(9.81f / arm.magnitude);
                }
                return material;
            }

            public Light Spill(Vector3 position)
            {
                var lamp = new GameObject("Window spill").AddComponent<Light>();
                lamp.transform.SetParent(root, false);
                lamp.transform.localPosition = position;
                lamp.type = LightType.Point;
                lamp.shadows = LightShadows.None;
                lamp.range = 3.6f;
                lamp.intensity = 0f;
                return lamp;
            }

            public void Show(bool visible)
            {
                if (!root || root.gameObject.activeSelf == visible) return;
                foreach (var original in originals)
                    if (original) original.forceRenderingOff = visible;
                if (!visible) root.localRotation = Quaternion.identity;
                root.gameObject.SetActive(visible);
            }

            public void Swing(float t, float amplitude, float fade, Color tint, Look style)
            {
                float strength = Ease(0f, .55f, t) * fade;
                Show(strength > 0f);
                if (strength <= 0f) return;
                float phase = t * frequency;
                // Fade the initial push into a free, damped pendulum.
                float angle = amplitude * Mathf.Sin(phase) * Mathf.Exp(-.075f * t) * strength;
                root.localRotation = Quaternion.AngleAxis(angle, Vector3.right);
                float intensity = style switch
                {
                    Look.Surf => .36f + .18f * Mathf.Cos(phase * 2f),
                    Look.Negative => .62f,
                    _ => .41f + .16f * Mathf.Sin(phase * .81f)
                };
                Color glow = Radiance(tint, strength * intensity);
                foreach (var material in materials) material.SetColor(Emission, glow);
            }

            public void Dispose()
            {
                if (root) Object.Destroy(root.gameObject);
                foreach (var material in materials)
                    if (material) Object.Destroy(material);
            }
        }
    }
}
