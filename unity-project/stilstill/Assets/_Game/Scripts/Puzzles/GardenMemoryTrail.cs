#if UNITY_EDITOR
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
        private const float Height = .235f;
        private const float Width = 1.68f;
        private readonly Transform deck;
        private readonly Material material;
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
                float length = Vector3.Distance(from, to);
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
                }
            }
        }

        public void Show()
        {
            expires = Time.time + Lifetime;
            if (Visible) return;
            deck.gameObject.SetActive(true);
            SetLift(0);
            material.SetFloat(Reveal, 0);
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
        }

        private void SetLift(float value)
        {
            lift = value;
            deck.localPosition = Vector3.up * (Height * Mathf.SmoothStep(0, 1, value));
        }

        public void Hide()
        {
            if (deck) deck.gameObject.SetActive(false);
        }

        public void Dispose()
        {
            Hide();
            if (deck) Object.Destroy(deck.gameObject);
        }
    }
}
#endif
