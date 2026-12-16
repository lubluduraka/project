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
    [DisallowMultipleComponent, DefaultExecutionOrder(120)]
    public sealed class LivingPastPreview : MonoBehaviour
    {
        public const string MenuPath = "Tools/Mist & Echo/TASK-55/Living Past";
        public const string ShaderPath = "Assets/_Game/Scripts/Editor/LivingPast.shader";
        public enum Look { Surf, Negative, Fireflies }

        public Look Selected { get; private set; }
        public bool Playing { get; private set; }
        public int Steps { get; private set; }
        private readonly List<MemoryPastLayer> layers = new();
        private readonly List<Renderer> hidden = new();
        private LivingPastSurface surface;
        private LivingPastScenery scenery;
        private LivingPastAudio sound;
        private AmbientZonePlayer ambience;
        private Transform rye;
        private MemoryAnchor source;
        private Color fog;
        private float density, gain, start;
        private bool laughed;

        [MenuItem(MenuPath, true)]
        private static bool InGarden() => Application.isPlaying &&
            SceneManager.GetActiveScene().path == MemoryLookPreview.Garden;

        [MenuItem(MenuPath)]
        private static void Toggle()
        {
            if (!InGarden()) return;
            var root = GameObject.Find("PF_GardenTrial");
            if (!root || root.scene != SceneManager.GetActiveScene()) return;
            if (root.TryGetComponent(out LivingPastPreview preview) && preview.enabled)
            {
                preview.enabled = false;
                return;
            }
            if (root.transform.Find("Memory boardwalk"))
            {
                Debug.Log("TASK-55: switch off TASK-54 / Compare Q first.");
                return;
            }
            foreach (var layer in root.GetComponentsInChildren<MemoryPastLayer>())
                if (layer.IsShowingPast)
                {
                    Debug.Log("TASK-55: wait until the active three-second echo ends.");
                    return;
                }
            if (preview) preview.enabled = true;
            else root.AddComponent<LivingPastPreview>();
        }

        private void OnEnable()
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            var player = FindAnyObjectByType<MemoryFlashController>();
            if (!InGarden() || !shader || !shader.isSupported || !player)
            {
                enabled = false;
                return;
            }
            rye = player.transform;
            ambience = FindAnyObjectByType<AmbientZonePlayer>();
            surface = new LivingPastSurface(transform, shader);
            scenery = new LivingPastScenery(transform);
            sound = new LivingPastAudio(transform);
            foreach (var layer in GetComponentsInChildren<MemoryPastLayer>())
            {
                if (!layer.anchor || layer.anchor.mode != MemoryAnchorMode.Local) continue;
                layers.Add(layer);
                layer.anchor.EchoStarted += Begin;
                layer.anchor.EchoEnded += EndPulse;
            }
            SceneManager.activeSceneChanged += SceneChanged;
        }

        private void Begin(MemoryAnchor anchor)
        {
            if (!rye || !anchor.TryGetComponent(out MemoryPastLayer layer) || !layer.IsShowingPast) return;
            if (!Playing)
            {
                fog = RenderSettings.fogColor;
                density = RenderSettings.fogDensity;
                gain = ambience ? ambience.MemoryPreviewGain : 1;
            }
            else sound.Stop();

            // Let the original three-second echo own the guide, creak and RU/EN captions.
            // Only suppress the short duplicate planks, never the underlying objects.
            foreach (var group in layer.pastObjects)
                foreach (var renderer in group.GetComponentsInChildren<MeshRenderer>(true))
                    if (!renderer.forceRenderingOff)
                    {
                        hidden.Add(renderer);
                        renderer.forceRenderingOff = true;
                    }
            source = anchor;
            Steps = 0;
            laughed = false;
            start = Time.time;
            surface.Show(rye.position, anchor.transform.position, Selected, Playing);
            Playing = true;
        }

        private void EndPulse(MemoryAnchor anchor)
        {
            if (source != anchor) return;
            RestorePlanks();
            if (!anchor.isActiveAndEnabled || !anchor.isActiveAnchor) ResetScene();
        }

        private void RestorePlanks()
        {
            foreach (var item in hidden)
                if (item) item.forceRenderingOff = false;
            hidden.Clear();
        }

        private void Update()
        {
            if (!rye || (TryGetComponent(out MemoryLookPreview other) && other.isActiveAndEnabled))
            {
                enabled = false;
                return;
            }

            if (Time.timeScale > 0f && Keyboard.current is { } keys)
            {
                var next = keys.f6Key.wasPressedThisFrame ? Look.Surf :
                    keys.f7Key.wasPressedThisFrame ? Look.Negative :
                    keys.f8Key.wasPressedThisFrame ? Look.Fireflies : Selected;
                if (next != Selected)
                {
                    ResetScene();
                    Selected = next;
                }
            }
            if (!Playing) return;
            float age = Time.time - start;
            if (!source || !source.isActiveAndEnabled || !source.isActiveAnchor || age >= GardenMemoryTrail.Lifetime)
            {
                ResetScene();
                return;
            }

            float fade = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(17, GardenMemoryTrail.Lifetime, age));
            sound.Tick(fade);
            if (Time.timeScale <= 0f) return;
            surface.Sample(age, fade);
            scenery.Sample(age, (int)Selected);
            if (surface.TryStep(age, Steps, out var footprint))
            {
                sound.Step(footprint, Steps);
                Steps++;
            }
            if (!laughed && age >= 4.55f)
            {
                sound.Laugh(scenery.SwingPosition);
                laughed = true;
            }

            float swell = Mathf.SmoothStep(0, 1, age / 1.45f) * fade;
            var (tint, depth) = Selected switch
            {
                Look.Surf => (Palette.AccentMemory, 1.24f),
                Look.Negative => (Palette.HeroSecondary, 1.78f),
                _ => (Color.Lerp(Palette.ShadowCool, Palette.AccentWarm, .23f), 1.46f)
            };
            RenderSettings.fogColor = Color.Lerp(fog, tint, .69f * swell);
            RenderSettings.fogDensity = density * Mathf.Lerp(1, depth, swell);
            if (ambience) ambience.MemoryPreviewGain = gain * (1 - .52f * swell);
        }

        private void ResetScene()
        {
            if (!Playing) return;
            if (gameObject.scene == SceneManager.GetActiveScene())
            {
                RenderSettings.fogColor = fog;
                RenderSettings.fogDensity = density;
            }
            if (ambience) ambience.MemoryPreviewGain = gain;
            surface.Hide();
            scenery.Reset();
            sound.Stop();
            RestorePlanks();
            source = null;
            Playing = false;
        }

        private void SceneChanged(Scene previous, Scene next)
        {
            if (previous == gameObject.scene) enabled = false;
        }

        private void OnDisable()
        {
            SceneManager.activeSceneChanged -= SceneChanged;
            foreach (var layer in layers)
            {
                if (!layer || !layer.anchor) continue;
                layer.anchor.EchoStarted -= Begin;
                layer.anchor.EchoEnded -= EndPulse;
            }
            layers.Clear();
            ResetScene();
            sound?.Dispose();
            surface?.Dispose();
            scenery?.Dispose();
            sound = null;
            scenery = null;
            surface = null;
        }

        private void OnGUI()
        {
            if (!Playing)
                GUI.Box(new Rect((Screen.width - 312) / 2, 12, 312, 44),
                    $"Q   /   {Selected}\nF6 Surf     F7 Negative     F8 Fireflies");
        }
    }
}
#endif
