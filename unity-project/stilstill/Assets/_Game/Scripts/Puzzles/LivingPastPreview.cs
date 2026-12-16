using System.Collections.Generic;
using MistAndEcho.Audio;
using MistAndEcho.Core;
using MistAndEcho.Player;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace MistAndEcho.Puzzles
{
    [DisallowMultipleComponent, DefaultExecutionOrder(120)]
    public sealed class LivingPastPreview : MonoBehaviour
    {
        public const string MenuPath = "Tools/Mist & Echo/TASK-55/Living Past";
        public const string ShaderPath = "Assets/_Game/Scripts/Puzzles/LivingPast.shader";
        public enum Look { Surf, Negative, Fireflies }

        public Look Selected { get; private set; } = Look.Fireflies;
        public bool Playing { get; private set; }
        public int Steps { get; private set; }
        private readonly List<MemoryPastLayer> layers = new();
        private readonly List<Renderer> hidden = new();
        private LivingPastSurface surface;
        private LivingPastScenery scenery;
        private LivingPastAudio sound;
        private AmbientZonePlayer ambience;
        private Transform rye;
        private MemoryPastLayer active;
        private Vector3 glowPosition, lightPosition;
        private Material wisp, originalGlow, originalBeacon;
        private Renderer glowRenderer, beaconRenderer;
        private bool guiding;
        private Color fog;
        private float density, gain, start, sceneStart, fade;
        private bool laughed;

        public float Age => Playing ? Time.time - start : 0;
        private bool comparison;

#if UNITY_EDITOR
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
            if (!InGarden()) return;
            comparison = true;
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            var wispShader = AssetDatabase.LoadAssetAtPath<Shader>(MemoryLookPreview.ShaderPath);
            Initialize(shader, wispShader, FindAnyObjectByType<MemoryFlashController>());
        }
#endif

        internal void Initialize(Shader shader, Shader wispShader, MemoryFlashController player)
        {
            if (!shader || !shader.isSupported || !wispShader || !wispShader.isSupported || !player)
            {
                enabled = false;
                return;
            }
            rye = player.transform;
            wisp = new Material(wispShader) { hideFlags = HideFlags.HideAndDontSave };
            wisp.SetFloat("_Wisp", 1f);
            wisp.SetColor("_Light", QualitySettings.activeColorSpace == ColorSpace.Linear
                ? Palette.AccentMemory.linear : Palette.AccentMemory);
            ambience = FindAnyObjectByType<AmbientZonePlayer>();
            surface = new LivingPastSurface(transform, shader);
            scenery = new LivingPastScenery(transform);
            sound = new LivingPastAudio(transform);
            foreach (var layer in GetComponentsInChildren<MemoryPastLayer>())
            {
                if (!layer.anchor || layer.anchor.mode != MemoryAnchorMode.Local ||
                    !layer.anchor.glow || !layer.anchor.pulseLight || !layer.soundSourcePoint ||
                    !layer.soundBeaconVisual) continue;
                layers.Add(layer);
                layer.anchor.EchoStarted += Begin;
                layer.anchor.EchoEnded += EndPulse;
            }
            SceneManager.activeSceneChanged += SceneChanged;
        }

        private void Begin(MemoryAnchor anchor)
        {
            // The layer can re-subscribe after us if a socket is turned off and on.
            if (!rye || !anchor.TryGetComponent(out MemoryPastLayer layer) ||
                layer.anchor != anchor || !layer.isActiveAndEnabled) return;
            ReadLook();
            RestorePulse();
            if (!Playing)
            {
                sceneStart = Time.time;
                fade = 1f;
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
            active = layer;
            // Guide() samples the destination immediately after EchoStarted. Keep the spark
            // out of Rye's head even when the player is standing exactly on the socket.
            glowRenderer = anchor.glow.GetComponent<Renderer>();
            beaconRenderer = layer.soundBeaconVisual.GetComponent<Renderer>();
            originalGlow = glowRenderer.sharedMaterial;
            originalBeacon = beaconRenderer.sharedMaterial;
            glowRenderer.sharedMaterial = beaconRenderer.sharedMaterial = wisp;
            glowPosition = anchor.glow.localPosition;
            lightPosition = anchor.pulseLight.transform.localPosition;
            var direction = Vector3.ProjectOnPlane(layer.soundSourcePoint.position - rye.position, Vector3.up);
            if (direction.sqrMagnitude < .1f) direction = rye.forward;
            var target = rye.position + direction.normalized * 1.4f + Vector3.up * .84f;
            anchor.glow.position = target;
            anchor.pulseLight.transform.position = target;
            guiding = true;
            Steps = 0;
            laughed = false;
            start = Time.time;
            surface.Show(rye.position, anchor.transform.position, Selected, Playing);
            Playing = true;
        }

        private void EndPulse(MemoryAnchor anchor)
        {
            if (!active || active.anchor != anchor) return;
            RestorePulse();
            if (!anchor.isActiveAndEnabled || !anchor.isActiveAnchor) ResetScene();
        }

        // The original coroutine animates scale and intensity after Update each frame.
        private void LateUpdate()
        {
            if (!guiding || !active || !active.anchor || !active.anchor.IsPulsing) return;
            var anchor = active.anchor;
            float phase = Mathf.Clamp01((Time.time - start) / Mathf.Max(.01f, anchor.pulseDuration));
            float energy = Mathf.Sin(phase * Mathf.PI);
            anchor.glow.localScale = Vector3.one * (.115f * energy);
            anchor.pulseLight.intensity = .85f * energy;
            active.soundBeaconVisual.transform.localScale = Vector3.one * (.28f * energy);
        }

        private void RestorePulse()
        {
            if (guiding && active && active.anchor)
            {
                var anchor = active.anchor;
                if (anchor.glow) anchor.glow.localPosition = glowPosition;
                if (anchor.pulseLight) anchor.pulseLight.transform.localPosition = lightPosition;
            }
            if (glowRenderer && glowRenderer.sharedMaterial == wisp) glowRenderer.sharedMaterial = originalGlow;
            if (beaconRenderer && beaconRenderer.sharedMaterial == wisp) beaconRenderer.sharedMaterial = originalBeacon;
            glowRenderer = beaconRenderer = null;
            guiding = false;
            foreach (var item in hidden)
                if (item) item.forceRenderingOff = false;
            hidden.Clear();
        }

        // Q may be processed before this component's Update on the same frame as F6–F8.
        private void ReadLook()
        {
            if (!comparison || Time.timeScale <= 0f || Keyboard.current is not { } keys) return;
            var next = keys.f6Key.wasPressedThisFrame ? Look.Surf :
                keys.f7Key.wasPressedThisFrame ? Look.Negative :
                keys.f8Key.wasPressedThisFrame ? Look.Fireflies : Selected;
            if (next == Selected) return;
            ResetScene();
            Selected = next;
        }

        private void Update()
        {
#if UNITY_EDITOR
            if (comparison && TryGetComponent(out MemoryLookPreview other) && other.isActiveAndEnabled)
                enabled = false;
#endif
            if (!enabled || !rye)
            {
                enabled = false;
                return;
            }
            ReadLook();
            if (!Playing) return;
            float age = Time.time - start;
            if (!active || !active.isActiveAndEnabled || !active.anchor || !active.anchor.isActiveAndEnabled ||
                !active.anchor.isActiveAnchor || age >= GardenMemoryTrail.Lifetime)
            {
                ResetScene();
                return;
            }

            // Replaying Q renews the trail. Keep the pendulum and lighting on a continuous clock.
            float sceneAge = Time.time - sceneStart;
            float target = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(17, GardenMemoryTrail.Lifetime, age));
            fade = Mathf.MoveTowards(fade, target, Time.deltaTime * 1.6f);
            sound.Tick(fade);
            if (Time.timeScale <= 0f) return;
            surface.Sample(age, sceneAge, fade);
            scenery.Sample(sceneAge, fade, Selected);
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

            float swell = Mathf.SmoothStep(0, 1, sceneAge / 1.45f) * fade;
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
            // RenderSettings points at the new scene by the time activeSceneChanged fires.
            // If the garden stays loaded additively, restore it when it becomes active again.
            if (gameObject.scene == SceneManager.GetActiveScene()) RestoreFog();
            else if (gameObject.scene.isLoaded) SceneManager.activeSceneChanged += RestoreFogOnReturn;
            if (ambience) ambience.MemoryPreviewGain = gain;
            surface.Hide();
            scenery.Reset();
            sound.Stop();
            RestorePulse();
            active = null;
            Playing = false;
        }

        private void RestoreFog()
        {
            RenderSettings.fogColor = fog;
            RenderSettings.fogDensity = density;
        }

        private void RestoreFogOnReturn(Scene previous, Scene next)
        {
            if (next != gameObject.scene) return;
            SceneManager.activeSceneChanged -= RestoreFogOnReturn;
            RestoreFog();
        }

        private void OnDestroy() => SceneManager.activeSceneChanged -= RestoreFogOnReturn;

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
            // The existing flying guide can outlive a toggle by up to 1.45 s.
            if (wisp) Destroy(wisp, 1.5f);
            wisp = null;
            sound?.Dispose();
            surface?.Dispose();
            scenery?.Dispose();
            sound = null;
            scenery = null;
            surface = null;
        }

#if UNITY_EDITOR
        private void OnGUI()
        {
            if (comparison && !Playing)
                GUI.Box(new Rect((Screen.width - 312) / 2, 12, 312, 44),
                    $"Q   /   {Selected}\nF6 Surf     F7 Negative     F8 Fireflies");
        }
#endif
    }
}
