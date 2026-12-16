#if UNITY_EDITOR
using System.Collections.Generic;
using MistAndEcho.Audio;
using MistAndEcho.Core;
using MistAndEcho.Player;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace MistAndEcho.Puzzles
{
    // Opt-in comparison on the live garden only. No prefab, scene or player settings are written.
    [DisallowMultipleComponent, DefaultExecutionOrder(100)]
    public sealed class MemoryLookPreview : MonoBehaviour
    {
        public const string MenuPath = "Tools/Mist & Echo/TASK-54/Compare Q";
        public const string Garden = "Assets/_Game/Scenes/Dev_GardenTrial.unity";
        public const string ShaderPath = "Assets/_Game/Scripts/Editor/MemoryBoardsPreview.shader";
        public enum Look { Original, Frost, Tide, Ember }

        public Look Selected { get; private set; } = Look.Frost;
        public float Strength { get; private set; }

        private readonly Dictionary<MemoryAnchor, MemoryPastLayer> layers = new();
        private readonly Dictionary<Renderer, Material> originals = new();
        private GardenMemoryTrail trail;
        private GameObject trailAnchors;
        private readonly List<Renderer> hidden = new();
        private MemoryPastLayer active;
        private AmbientZonePlayer ambience;
        private Material boards, wisp;
        private Color fog, targetFog;
        private float density, densityScale, background, start;
        private Vector3 beaconScale;
        private static readonly int Glint = Shader.PropertyToID("_Glint");

        [MenuItem(MenuPath, true)]
        private static bool CanCompare() =>
            Application.isPlaying && SceneManager.GetActiveScene().path == Garden;

        [MenuItem(MenuPath)]
        private static void Toggle()
        {
            if (!CanCompare()) return;
            var root = GameObject.Find("PF_GardenTrial");
            if (!root || root.scene != SceneManager.GetActiveScene()) return;
            if (root.TryGetComponent(out MemoryLookPreview preview) && preview.enabled)
            {
                preview.enabled = false;
                return;
            }
            foreach (var layer in root.GetComponentsInChildren<MemoryPastLayer>())
                if (layer.IsShowingPast)
                {
                    Debug.Log("TASK-54: wait for the current echo to finish before starting preview.");
                    return;
                }
            if (preview) preview.enabled = true;
            else root.AddComponent<MemoryLookPreview>();
        }

        private void OnEnable()
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            if (!CanCompare() || !shader || !shader.isSupported)
            {
                enabled = false;
                return;
            }
            boards = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            wisp = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            wisp.SetFloat("_Wisp", 1f);
            ambience = FindAnyObjectByType<AmbientZonePlayer>();
            var sample = transform.Find("PastBoards/Swing_Right");
            trail = new GardenMemoryTrail(transform, sample, boards);
            CreateTrailAnchors();
            foreach (var layer in GetComponentsInChildren<MemoryPastLayer>())
            {
                var anchor = layer.anchor;
                if (!anchor || anchor.mode != MemoryAnchorMode.Local) continue;
                layers.Add(anchor, layer);
                var glow = anchor.glow.GetComponent<MeshRenderer>();
                var beacon = layer.soundBeaconVisual.GetComponent<MeshRenderer>();
                originals[glow] = glow.sharedMaterial;
                originals[beacon] = beacon.sharedMaterial;
                anchor.EchoStarted += Begin;
                anchor.EchoEnded += End;
            }
            trailAnchors.SetActive(Selected != Look.Original);
            SceneManager.activeSceneChanged += SceneChanged;
        }

        private void CreateTrailAnchors()
        {
            // Lower priority keeps the existing dialogue at the cart and the swings.
            // Use the garden's existing beacon and localized creak off the two junctions.
            trailAnchors = new GameObject("Boardwalk echoes");
            trailAnchors.transform.SetParent(transform, false);
            var template = transform.Find("MemorySockets/garden.turn.swing").GetComponent<MemoryPastLayer>();
            Add("gate", -9.5f, 24f, Vector3.back);
            Add("orchard", -9.5f, 19f, Vector3.back);
            Add("approach", -9.5f, 14.6f, Vector3.back);
            Add("crossing", -4.75f, 10.45f, Vector3.right);
            Add("slope", 0f, 5.5f, Vector3.forward);
            Add("bank", 0f, .5f, Vector3.forward);

            void Add(string id, float x, float z, Vector3 direction)
            {
                var local = Instantiate(template, trailAnchors.transform);
                local.name = "garden.trail." + id;
                local.transform.localPosition = new Vector3(x, 1.1f, z);
                local.anchor.anchorId = local.name;
                local.anchor.priority = 0;
                local.anchor.whisperText = local.anchor.whisperKey = string.Empty;
                local.pastObjects = System.Array.Empty<GameObject>();
                local.soundSourcePoint.localPosition = direction * 1.4f + Vector3.down * (id == "bank" ? .08f : .65f);
            }
        }

        private void OnDisable()
        {
            SceneManager.activeSceneChanged -= SceneChanged;
            Restore();
            foreach (var anchor in layers.Keys)
            {
                if (!anchor) continue;
                anchor.EchoStarted -= Begin;
                anchor.EchoEnded -= End;
            }
            layers.Clear();
            originals.Clear();
            trail?.Dispose();
            if (trailAnchors)
            {
                trailAnchors.SetActive(false);
                Destroy(trailAnchors);
            }
            if (boards) Destroy(boards);
            // The existing Q guide clones the glow for a 1.45 s flight.
            if (wisp) Destroy(wisp, 1.5f);
        }

        private void SceneChanged(Scene oldScene, Scene newScene)
        {
            if (oldScene == gameObject.scene) enabled = false;
        }

        private void Begin(MemoryAnchor anchor)
        {
            Restore();
            if (Selected == Look.Original) return;
            active = layers[anchor];
            fog = RenderSettings.fogColor;
            density = RenderSettings.fogDensity;
            start = Time.time;
            beaconScale = active.soundBeaconVisual.transform.localScale;

            bool warm = Selected == Look.Ember;
            Color light = warm ? Palette.AccentWarm : Selected == Look.Frost
                ? Color.Lerp(Palette.AccentMemory, Palette.HeroSecondary, .65f) : Palette.AccentMemory;
            var origin = warm ? active.soundSourcePoint.position : anchor.transform.position;
            float travel;
            (travel, densityScale, background) = Selected switch
            {
                Look.Frost => (0f, 1.35f, .55f),
                Look.Tide => (2.6f, 2.15f, .32f),
                _ => (1.7f, 1.65f, .40f)
            };
            targetFog = Selected == Look.Frost
                ? Color.Lerp(fog, Palette.HeroSecondary, .28f)
                : Color.Lerp(fog, light, warm ? .38f : .52f);

            Color wood = Color.Lerp(Palette.TimberDark, light, .25f);
            if (QualitySettings.activeColorSpace == ColorSpace.Linear)
            {
                light = light.linear;
                wood = wood.linear;
            }
            light.a = Selected == Look.Frost ? .64f : .88f;
            boards.SetVector("_Origin", new Vector4(origin.x, origin.y, origin.z, warm ? 5f : 7.5f));
            boards.SetFloat("_Travel", travel);
            boards.SetColor("_Wood", wood);
            boards.SetColor("_Light", light);
            wisp.SetColor("_Light", light);
            active.soundBeaconVisual.GetComponent<MeshRenderer>().sharedMaterial = wisp;
            anchor.glow.GetComponent<MeshRenderer>().sharedMaterial = wisp;
            // Show one uninterrupted deck instead of drawing the short sample twice.
            foreach (var group in active.pastObjects)
                foreach (var r in group.GetComponentsInChildren<MeshRenderer>(true))
                    if (!r.forceRenderingOff)
                    {
                        hidden.Add(r);
                        r.forceRenderingOff = true;
                    }
            if (Selected == Look.Frost)
            {
                // Local echoes may be up to 3.5 m from Rye. Start the first plank at the feet.
                var runner = FindAnyObjectByType<ThirdPersonMover>();
                if (runner) trail.Show(runner.transform.position, runner.SprintSpeed);
                else trail.Show(origin);
            }
            else trail.Show();
            Apply(0f);
        }

        private void Update()
        {
            if (active is not null && (!active || !active.IsShowingPast || !active.anchor || !active.anchor.IsPulsing))
            {
                trail.Hide();
                Restore();
            }
            trail.Tick();
            if (Time.timeScale <= 0f) return;
            if (active)
            {
                Apply((Time.time - start) / Mathf.Max(.01f, active.anchor.pulseDuration));
                return;
            }

            var keys = Keyboard.current;
            if (keys == null) return;
            var previous = Selected;
            if (keys.f5Key.wasPressedThisFrame) Selected = Look.Original;
            if (keys.f6Key.wasPressedThisFrame) Selected = Look.Frost;
            if (keys.f7Key.wasPressedThisFrame) Selected = Look.Tide;
            if (keys.f8Key.wasPressedThisFrame) Selected = Look.Ember;
            if (Selected != previous)
            {
                trail.Hide();
                trailAnchors.SetActive(Selected != Look.Original);
            }
        }

        private void Apply(float phase)
        {
            // The sound, beacon and fog retain the short echo window even on a long walk.
            float ramp = Mathf.Clamp01(Mathf.Min(phase / .24f, (1f - phase) / .29f));
            Strength = Mathf.SmoothStep(0f, 1f, ramp);
            boards.SetFloat(Glint, Selected == Look.Tide
                ? Mathf.Lerp(-.16f, 1.16f, Mathf.InverseLerp(.27f, .70f, phase)) : -1f);
            RenderSettings.fogColor = Color.Lerp(fog, targetFog, Strength);
            RenderSettings.fogDensity = density * Mathf.Lerp(1f, densityScale, Strength);
            if (ambience) ambience.MemoryPreviewGain = Mathf.Lerp(1f, background, Strength);
            active.soundBeaconVisual.transform.localScale = beaconScale * (1.2f * Strength);
            active.soundBeaconLight.intensity = 2.4f * Strength;
            active.soundBeaconLight.color = Selected == Look.Ember ? Palette.AccentWarm : Palette.AccentMemory;
        }

        private void LateUpdate()
        {
            // MemoryAnchor sets the original sphere size each coroutine tick, after Update.
            if (active && active.anchor.glow)
                active.anchor.glow.localScale = Vector3.one * (.10f * Strength);
        }

        private void End(MemoryAnchor anchor)
        {
            if (!active || active.anchor != anchor) return;
            if (!anchor.isActiveAndEnabled || !anchor.isActiveAnchor)
                trail.Hide();
            Restore();
        }

        private void Restore()
        {
            if (active is null) return;
            if (gameObject.scene == SceneManager.GetActiveScene())
            {
                RenderSettings.fogColor = fog;
                RenderSettings.fogDensity = density;
            }
            if (ambience) ambience.MemoryPreviewGain = 1f;
            foreach (var r in hidden)
                if (r) r.forceRenderingOff = false;
            hidden.Clear();
            foreach (var pair in originals)
                if (pair.Key && pair.Key.sharedMaterial == wisp)
                    pair.Key.sharedMaterial = pair.Value;
            if (active && active.IsShowingPast)
            {
                active.soundBeaconVisual.transform.localScale = beaconScale;
                active.soundBeaconLight.color = Palette.AccentMemory;
            }
            active = null;
            Strength = 0f;
        }

        private void OnGUI()
        {
            if (active) return;
            GUI.Box(new Rect(12, 12, 266, 44),
                $"Q   /   {Selected}\nF5 Original    F6 Frost    F7 Tide    F8 Ember");
        }
    }
}
#endif
