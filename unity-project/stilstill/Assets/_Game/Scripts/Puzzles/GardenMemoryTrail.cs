using System.Collections.Generic;
using MistAndEcho.Audio;
using UnityEngine;
using UnityEngine.Rendering;

namespace MistAndEcho.Puzzles
{
    // Built once per comparison session. The slats are decorative, the broad supports
    // rise from the existing ground so feet cannot catch in the gaps or fall through.
    internal sealed class GardenMemoryTrail
    {
        public const float Lifetime = 20f;
        internal const float Height = .235f;
        private const float Width = 1.68f;
        private readonly Transform deck;
        private readonly Material material;
        // Only visual slats descend. The four continuous supports keep their own lift curve.
        internal const float FallHeight = .52f;
        internal const float FallTime = .42f;
        private const float SprintFactor = 1.04f;
        private const float FirstStepsInterval = .055f;
        private readonly List<(MeshRenderer renderer, Vector3 seat, Vector3 up)> slats = new();
        private readonly List<(int index, float delay)> arrival = new();
        private readonly MaterialPropertyBlock fade = new();
        private float dropStart, routeLength;
        private int landed;
        private float expires;
        private float lift;
        private static readonly int Reveal = Shader.PropertyToID("_Reveal");

        private bool Visible => deck && deck.gameObject.activeSelf;

        public GardenMemoryTrail(Transform parent, Transform sample, Material boards)
        {
            material = boards;
            deck = new GameObject("Memory boardwalk").transform;
            deck.SetParent(parent, false);
            deck.gameObject.SetActive(false);
            deck.gameObject.AddComponent<SurfaceTag>().surface = Surface.Wood;

            // Keep both inside corners flush. The ramp follows Floodplain/Slipway.
            float gate = parent.Find("Wicket").localPosition.z;
            Vector3 swing = parent.Find("PastBoards/Swing_Right").localPosition;
            Vector3 cart = parent.Find("PastBoards/Cart_Left").localPosition;
            float half = Width * .5f;
            int index = 0;
            Section(new Vector3(swing.x, 0, gate + 1.5f), new Vector3(swing.x, 0, swing.z - half));
            Section(new Vector3(swing.x + half, 0, swing.z), new Vector3(cart.x + half, 0, cart.z));
            Section(new Vector3(cart.x, 0, cart.z - half), new Vector3(cart.x, 0, 5.45f));
            Section(new Vector3(cart.x, 0, 5.45f), new Vector3(cart.x, .64f, 1.9f));

            void Section(Vector3 from, Vector3 to)
            {
                var section = new GameObject("Plank").transform;
                section.SetParent(deck, false);
                section.localPosition = (from + to) * .5f;
                section.localRotation = Quaternion.LookRotation(to - from);
                Vector3 up = Quaternion.Inverse(section.localRotation) * Vector3.up;
                float length = Vector3.Distance(from, to);
                routeLength += Vector3.ProjectOnPlane(to - from, Vector3.up).magnitude;
                var support = section.gameObject.AddComponent<BoxCollider>();
                support.center = Vector3.down * .065f;
                support.size = new Vector3(Width, .13f, length);
                int count = Mathf.RoundToInt(length / .53f);
                float spacing = length / count;
                for (int i = 0; i < count; i++)
                {
                    var template = sample.GetChild(index++ % sample.childCount);
                    var plank = new GameObject("Slat").transform;
                    plank.SetParent(section, false);
                    plank.localPosition = new Vector3(template.localPosition.x * .5f, -.044f,
                        (i + .5f) * spacing - length * .5f);
                    plank.localRotation = template.localRotation;
                    plank.localScale = new Vector3(template.localScale.x, .088f, spacing - .046f);
                    plank.gameObject.AddComponent<MeshFilter>().sharedMesh = template.GetComponent<MeshFilter>().sharedMesh;
                    var renderer = plank.gameObject.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = material;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    slats.Add((renderer, plank.localPosition, up));
                }
            }
        }

        public void Show(Vector3? dropOrigin = null, float sprintSpeed = 3.6f)
        {
            expires = Time.time + Lifetime;
            if (Visible) return; // Refresh the lifetime, never replay a drop under the player.
            deck.gameObject.SetActive(true);
            SetLift(0);
            material.SetFloat(Reveal, 0);
            if (!dropOrigin.HasValue) return;

            int nearest = NearestSlat(dropOrigin.Value);
            foreach (var slat in slats) slat.renderer.enabled = false;
            arrival.Add((nearest, 0f));
            for (int step = 1; arrival.Count < slats.Count; step++)
            {
                float delay = DropDelay(step, sprintSpeed);
                if (nearest - step >= 0) arrival.Add((nearest - step, delay));
                if (nearest + step < slats.Count) arrival.Add((nearest + step, delay));
            }
            dropStart = Time.time;
            landed = 0;
            DropSlats();
        }

        // Both previews fan out along the path, never cutting across the bends.
        internal int NearestSlat(Vector3 origin)
        {
            int nearest = 0;
            float best = float.PositiveInfinity;
            for (int i = 0; i < slats.Count; i++)
            {
                var renderer = slats[i].renderer;
                var delta = renderer.transform.position - origin;
                delta.y = 0;
                if (delta.sqrMagnitude >= best) continue;
                best = delta.sqrMagnitude;
                nearest = i;
            }
            return nearest;
        }

        internal float DropDelay(int step, float sprintSpeed)
        {
            // Match horizontal sprint along the whole path. When one side reaches an end,
            // keep the same pace on the other side rather than doubling its speed.
            float stepTime = routeLength / slats.Count / (Mathf.Max(.1f, sprintSpeed) * SprintFactor);
            return Mathf.Max(step * FirstStepsInterval, step * stepTime - FallTime - .08f);
        }

        private void DropSlats()
        {
            float elapsed = Time.time - dropStart;
            for (int i = landed; i < arrival.Count; i++)
            {
                // The nearest board first, then two at a time. The shader eases opacity.
                float t = (elapsed - arrival[i].delay) / FallTime;
                if (t < 0f) break;
                var (renderer, seat, up) = slats[arrival[i].index];
                renderer.enabled = true;
                if (t >= 1f && lift >= 1f)
                {
                    renderer.transform.localPosition = seat;
                    renderer.SetPropertyBlock(null);
                    landed++;
                    continue;
                }

                // Cancel the support's upward motion, even on the ramp, for a vertical descent.
                float height = Height - deck.localPosition.y + Mathf.SmoothStep(FallHeight, 0f, t);
                renderer.transform.localPosition = seat + up * height;
                fade.SetFloat(Reveal, Mathf.Clamp01(t));
                renderer.SetPropertyBlock(fade);
            }
            if (landed == arrival.Count) arrival.Clear();
        }

        public void Tick()
        {
            if (!Visible || Time.timeScale <= 0f) return;
            float remaining = expires - Time.time;
            if (remaining <= 0)
            {
                Hide();
                return;
            }

            // The last second eases feet back onto the permanent silt, including on a stop.
            SetLift(Mathf.MoveTowards(lift, Mathf.Clamp01(remaining), Time.deltaTime * 1.6f));
            material.SetFloat(Reveal, Mathf.Min(lift, Mathf.Clamp01(remaining)));
            if (arrival.Count > 0) DropSlats();
        }

        private void SetLift(float value)
        {
            lift = value;
            deck.localPosition = Vector3.up * (Height * Mathf.SmoothStep(0, 1, value));
        }

        public void Hide()
        {
            if (!deck) return;
            deck.gameObject.SetActive(false);
            if (arrival.Count == 0) return;
            foreach (var (renderer, seat, _) in slats)
            {
                if (!renderer) continue;
                renderer.enabled = true;
                renderer.transform.localPosition = seat;
                renderer.SetPropertyBlock(null);
            }
            arrival.Clear();
        }

        public void Dispose()
        {
            Hide();
            if (deck) Object.Destroy(deck.gameObject);
        }
    }
}
