using System;
using System.Collections.Generic;
using MistAndEcho.Audio;
using MistAndEcho.Core;
using MistAndEcho.Interaction;
using MistAndEcho.Localization;
using UnityEngine;

namespace MistAndEcho.Puzzles
{
    /// <summary>
    /// Per-anchor past-layer controller (TASK-19):
    /// - Reveals non-interactive past objects (and optionally hides present objects) for anchor.pulseDuration
    /// - Neutralizes colliders, rigidbodies, interactables, nested triggers, and child playOnAwake audio on past copies
    /// - Plays a single spatialized local 3D world sound routed to AudioBank.sfx + visible beacon + localized caption
    /// - Restores exact original visibility/states on completion, interruption, disable, or scene unload.
    /// </summary>
    public sealed class MemoryPastLayer : MonoBehaviour
    {
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [Header("Anchor Binding")]
        [Tooltip("Target MemoryAnchor that drives this past layer. Defaults to GetComponent<MemoryAnchor>().")]
        public MemoryAnchor anchor;

        [Header("Past & Present Groups")]
        [Tooltip("Scene objects or prefabs revealed for anchor.pulseDuration while the echo plays.")]
        public GameObject[] pastObjects = Array.Empty<GameObject>();

        [Tooltip("Optional present-day decorative objects hidden for anchor.pulseDuration and restored afterward.")]
        public GameObject[] presentObjectsToHide = Array.Empty<GameObject>();

        [Tooltip("Pulses subtle AccentMemory emission via MaterialPropertyBlock on past renderers.")]
        public bool applyGhostHighlight = true;

        [Header("Local World Sound & Visible Source")]
        public bool playLocalSound = true;

        [Tooltip("Optional spatial clip. Falls back to AudioManager.Bank.memory when left empty.")]
        public AudioClip localSoundClip;

        [Range(0f, 1f)] public float localSoundVolume = 0.75f;
        [Min(0.5f)] public float soundMinDistance = 1.5f;
        [Min(1f)] public float soundMaxDistance = 14f;

        [Tooltip("World transform where local 3D sound & visible beacon appear. Defaults to this transform.")]
        public Transform soundSourcePoint;

        [Tooltip("Optional visible world marker toggled during the echo so direction is clear without sound.")]
        public GameObject soundBeaconVisual;

        [Tooltip("Optional AccentMemory point light at the sound source.")]
        public Light soundBeaconLight;

        [Tooltip("Creates a single reusable non-colliding AccentMemory orb if soundBeaconVisual is unassigned.")]
        public bool autoCreateBeaconIfMissing = true;

        [Header("Localized Sound Caption")]
        public string soundCaptionKey;
        public string soundCaptionFallbackRu;
        public string soundCaptionFallbackEn;

        private struct SavedGameObjectState
        {
            public GameObject Target;
            public bool OriginalActive;
        }

        private struct SavedColliderState
        {
            public Collider Target;
            public bool OriginalEnabled;
        }

        private struct SavedRigidbodyState
        {
            public Rigidbody Target;
            public bool OriginalKinematic;
            public bool OriginalDetectCollisions;
        }

        private struct SavedBehaviourState
        {
            public Behaviour Target;
            public bool OriginalEnabled;
        }

        private struct SavedRendererMaterials
        {
            public Renderer Target;
            public Material[] OriginalMaterials;
        }

        private readonly List<SavedGameObjectState> savedPastStates = new();
        private readonly List<SavedGameObjectState> savedPresentStates = new();
        private readonly List<SavedColliderState> savedColliders = new();
        private readonly List<SavedRigidbodyState> savedRigidbodies = new();
        private readonly List<SavedBehaviourState> savedBehaviours = new();
        private readonly List<SavedRendererMaterials> savedRendererMaterials = new();
        private readonly List<(Renderer Target, MaterialPropertyBlock Original)> trackedPastRenderers = new();
        private readonly List<GameObject> spawnedGhosts = new();
        private readonly Dictionary<Material, Material> ghostMaterialCache = new();

        private AudioSource localAudioSource;
        private GameObject createdAudioObject;
        private GameObject createdBeaconObject;
        private GameObject activeBeaconVisual;
        private MaterialPropertyBlock highlightBlock;
        private Material autoBeaconMaterial;

        private bool savedBeaconVisualValid;
        private bool savedBeaconVisualActive;
        private Vector3 savedBeaconVisualScale;
        private bool savedBeaconLightValid;
        private bool savedBeaconLightEnabled;
        private float savedBeaconLightIntensity;
        private Color savedBeaconLightColor;
        private Vector3 baseBeaconScale = Vector3.one * 0.18f;
        private bool pausedAudio;
        private float elapsed;
        private MemoryAnchor boundAnchor;
        private Func<bool> suppressAudioProvider;
        private Func<string> captionProvider;

        public bool IsShowingPast { get; private set; }
        public AudioSource LocalAudioSource => localAudioSource;
        public GameObject ActiveBeaconVisual => activeBeaconVisual;
        public int SpawnedGhostCount => spawnedGhosts.Count;
        public string ResolvedSoundCaption => ResolveSoundCaption();
        public bool IsUsingLocalAudio => ShouldUseLocalAudio();

        private void Awake()
        {
            if (anchor == null)
                anchor = GetComponent<MemoryAnchor>();
        }

        private void OnEnable()
        {
            BindAnchor();
        }

        private void OnDisable()
        {
            RestoreAll();
            UnbindAnchor();
        }

        private void OnDestroy()
        {
            RestoreAll();
            UnbindAnchor();

            if (createdAudioObject != null)
            {
                DestroySafe(createdAudioObject);
                createdAudioObject = null;
                localAudioSource = null;
            }

            if (createdBeaconObject != null)
            {
                DestroySafe(createdBeaconObject);
                createdBeaconObject = null;
                activeBeaconVisual = null;
            }

            if (autoBeaconMaterial != null)
            {
                DestroySafe(autoBeaconMaterial);
                autoBeaconMaterial = null;
            }

            foreach (Material ghostMat in ghostMaterialCache.Values)
            {
                if (ghostMat != null)
                    DestroySafe(ghostMat);
            }
            ghostMaterialCache.Clear();
        }

        public void BindAnchor()
        {
            if (anchor == null)
                anchor = GetComponent<MemoryAnchor>();
            if (boundAnchor == anchor)
            {
                SyncAnchorHooks();
                return;
            }

            UnbindAnchor();
            if (anchor == null)
                return;

            boundAnchor = anchor;
            boundAnchor.EchoStarted += HandleEchoStarted;
            boundAnchor.EchoEnded += HandleEchoEnded;
            SyncAnchorHooks();
        }

        private void UnbindAnchor()
        {
            if (boundAnchor == null)
                return;

            boundAnchor.EchoStarted -= HandleEchoStarted;
            boundAnchor.EchoEnded -= HandleEchoEnded;
            if (suppressAudioProvider != null && boundAnchor.SuppressDefaultEchoAudioProvider == suppressAudioProvider)
                boundAnchor.SuppressDefaultEchoAudioProvider = null;
            if (captionProvider != null && boundAnchor.SoundCaptionProvider == captionProvider)
                boundAnchor.SoundCaptionProvider = null;
            boundAnchor = null;
        }

        private void SyncAnchorHooks()
        {
            if (boundAnchor == null)
                return;

            suppressAudioProvider ??= () => isActiveAndEnabled && ShouldUseLocalAudio();
            captionProvider ??= () => isActiveAndEnabled ? ResolveSoundCaption() : string.Empty;
            boundAnchor.SuppressDefaultEchoAudioProvider = suppressAudioProvider;
            boundAnchor.SoundCaptionProvider = captionProvider;
        }

        private bool ShouldUseLocalAudio()
        {
            if (!playLocalSound)
                return false;
            return ResolveClip() != null;
        }

        private AudioClip ResolveClip()
        {
            if (localSoundClip != null)
                return localSoundClip;
            return AudioManager.Bank != null ? AudioManager.Bank.memory : null;
        }

        private string ResolveSoundCaption()
        {
            string fallback = string.Equals(
                LocalizationService.CurrentLanguage,
                LocalizationService.EnglishLanguage,
                StringComparison.OrdinalIgnoreCase)
                ? (!string.IsNullOrWhiteSpace(soundCaptionFallbackEn) ? soundCaptionFallbackEn : soundCaptionFallbackRu)
                : (!string.IsNullOrWhiteSpace(soundCaptionFallbackRu) ? soundCaptionFallbackRu : soundCaptionFallbackEn);

            return LocalizationService.GetText(soundCaptionKey, fallback ?? string.Empty);
        }

        private void HandleEchoStarted(MemoryAnchor source)
        {
            if (source != boundAnchor || !isActiveAndEnabled)
                return;

            SyncAnchorHooks();
            ActivatePast();
        }

        private void HandleEchoEnded(MemoryAnchor source)
        {
            if (source != boundAnchor)
                return;

            RestoreAll();
        }

        private void Update()
        {
            if (!IsShowingPast || boundAnchor == null)
                return;

            if (Time.timeScale <= 0f)
            {
                if (localAudioSource != null && localAudioSource.isPlaying)
                {
                    localAudioSource.Pause();
                    pausedAudio = true;
                }
                return;
            }

            if (pausedAudio)
            {
                if (localAudioSource != null)
                    localAudioSource.UnPause();
                pausedAudio = false;
            }

            elapsed += Time.deltaTime;
            float duration = Mathf.Max(0.05f, boundAnchor.pulseDuration);
            float strength = Mathf.Sin(Mathf.PI * Mathf.Clamp01(elapsed / duration));
            ApplyVisualPulse(strength);
        }

        [ContextMenu("Preview Past Layer")]
        public void PreviewPast()
        {
            BindAnchor();
            ActivatePast();
            ApplyVisualPulse(0.85f);
        }

        private void ActivatePast()
        {
            RestoreAll();

            elapsed = 0f;
            pausedAudio = false;
            IsShowingPast = true;

            var pastSet = new HashSet<GameObject>();
            if (pastObjects != null)
            {
                for (int i = 0; i < pastObjects.Length; i++)
                {
                    GameObject go = pastObjects[i];
                    if (go == null || !pastSet.Add(go))
                        continue;

                    if (!go.scene.IsValid())
                    {
                        // Instantiate beneath an inactive root so playOnAwake and triggers
                        // cannot run before the copy has been made non-interactive.
                        var ghost = new GameObject(go.name + "_Ghost") { hideFlags = HideFlags.DontSave };
                        ghost.SetActive(false);
                        ghost.transform.SetParent(transform, false);
                        spawnedGhosts.Add(ghost);
                        GameObject clone = Instantiate(go, ghost.transform);
                        NeutralizePastHierarchy(clone);
                        clone.SetActive(true);
                        CollectRenderers(clone);
                        ghost.SetActive(true);
                    }
                    else
                    {
                        savedPastStates.Add(new SavedGameObjectState
                        {
                            Target = go,
                            OriginalActive = go.activeSelf
                        });
                        NeutralizePastHierarchy(go);
                        go.SetActive(true);
                        CollectRenderers(go);
                    }
                }
            }

            if (presentObjectsToHide != null)
            {
                var presentSet = new HashSet<GameObject>();
                for (int i = 0; i < presentObjectsToHide.Length; i++)
                {
                    GameObject go = presentObjectsToHide[i];
                    if (go == null || !presentSet.Add(go) || pastSet.Contains(go))
                        continue;
                    if (transform.IsChildOf(go.transform) || (boundAnchor != null && boundAnchor.transform.IsChildOf(go.transform)))
                        continue;

                    savedPresentStates.Add(new SavedGameObjectState
                    {
                        Target = go,
                        OriginalActive = go.activeSelf
                    });
                    go.SetActive(false);
                }
            }

            ActivateBeaconAndAudio();
            ApplyVisualPulse(0.15f);
        }

        public void RestoreAll()
        {
            for (int i = trackedPastRenderers.Count - 1; i >= 0; i--)
            {
                var (r, original) = trackedPastRenderers[i];
                if (r != null)
                    r.SetPropertyBlock(original);
            }
            trackedPastRenderers.Clear();

            for (int i = savedRendererMaterials.Count - 1; i >= 0; i--)
            {
                SavedRendererMaterials state = savedRendererMaterials[i];
                if (state.Target != null)
                    state.Target.sharedMaterials = state.OriginalMaterials;
            }
            savedRendererMaterials.Clear();

            for (int i = 0; i < spawnedGhosts.Count; i++)
            {
                if (spawnedGhosts[i] != null)
                {
                    spawnedGhosts[i].SetActive(false);
                    DestroySafe(spawnedGhosts[i]);
                }
            }
            spawnedGhosts.Clear();

            // Deactivate scene past objects before restoring behaviours/colliders/rigidbodies
            // so playOnAwake AudioSources and OnEnable hooks never fire during teardown.
            for (int i = savedPastStates.Count - 1; i >= 0; i--)
            {
                SavedGameObjectState state = savedPastStates[i];
                if (state.Target != null)
                    state.Target.SetActive(state.OriginalActive);
            }
            savedPastStates.Clear();

            for (int i = savedColliders.Count - 1; i >= 0; i--)
            {
                SavedColliderState state = savedColliders[i];
                if (state.Target != null)
                    state.Target.enabled = state.OriginalEnabled;
            }
            savedColliders.Clear();

            for (int i = savedRigidbodies.Count - 1; i >= 0; i--)
            {
                SavedRigidbodyState state = savedRigidbodies[i];
                if (state.Target != null)
                {
                    state.Target.isKinematic = state.OriginalKinematic;
                    state.Target.detectCollisions = state.OriginalDetectCollisions;
                }
            }
            savedRigidbodies.Clear();

            for (int i = savedBehaviours.Count - 1; i >= 0; i--)
            {
                SavedBehaviourState state = savedBehaviours[i];
                if (state.Target != null)
                    state.Target.enabled = state.OriginalEnabled;
            }
            savedBehaviours.Clear();

            for (int i = savedPresentStates.Count - 1; i >= 0; i--)
            {
                SavedGameObjectState state = savedPresentStates[i];
                if (state.Target != null)
                    state.Target.SetActive(state.OriginalActive);
            }
            savedPresentStates.Clear();

            if (localAudioSource != null)
                localAudioSource.Stop();
            pausedAudio = false;

            if (savedBeaconVisualValid && soundBeaconVisual != null)
            {
                soundBeaconVisual.transform.localScale = savedBeaconVisualScale;
                soundBeaconVisual.SetActive(savedBeaconVisualActive);
            }
            if (createdBeaconObject != null)
            {
                createdBeaconObject.transform.localScale = Vector3.one * 0.18f;
                createdBeaconObject.SetActive(false);
            }
            savedBeaconVisualValid = false;

            if (savedBeaconLightValid && soundBeaconLight != null)
            {
                soundBeaconLight.color = savedBeaconLightColor;
                soundBeaconLight.intensity = savedBeaconLightIntensity;
                soundBeaconLight.enabled = savedBeaconLightEnabled;
            }
            savedBeaconLightValid = false;

            if (!Application.isPlaying)
            {
                if (createdAudioObject != null)
                {
                    DestroySafe(createdAudioObject);
                    createdAudioObject = null;
                    localAudioSource = null;
                }
                if (createdBeaconObject != null)
                {
                    DestroySafe(createdBeaconObject);
                    createdBeaconObject = null;
                }
            }

            activeBeaconVisual = soundBeaconVisual != null ? soundBeaconVisual : createdBeaconObject;
            IsShowingPast = false;
        }

        private void ActivateBeaconAndAudio()
        {
            Transform origin = soundSourcePoint != null ? soundSourcePoint : transform;

            if (soundBeaconVisual != null)
            {
                savedBeaconVisualValid = true;
                savedBeaconVisualActive = soundBeaconVisual.activeSelf;
                savedBeaconVisualScale = soundBeaconVisual.transform.localScale;
                baseBeaconScale = savedBeaconVisualScale;
                soundBeaconVisual.SetActive(true);
                activeBeaconVisual = soundBeaconVisual;
            }
            else if (autoCreateBeaconIfMissing)
            {
                EnsureAutoBeacon(origin);
                createdBeaconObject.SetActive(true);
                activeBeaconVisual = createdBeaconObject;
            }
            else
            {
                activeBeaconVisual = null;
            }

            if (soundBeaconLight != null)
            {
                savedBeaconLightValid = true;
                savedBeaconLightEnabled = soundBeaconLight.enabled;
                savedBeaconLightIntensity = soundBeaconLight.intensity;
                savedBeaconLightColor = soundBeaconLight.color;
                soundBeaconLight.color = Palette.AccentMemory;
                soundBeaconLight.enabled = true;
            }

            AudioClip clip = ResolveClip();
            if (playLocalSound && clip != null)
            {
                EnsureLocalAudioSource(origin);
                localAudioSource.Stop();
                localAudioSource.clip = clip;
                localAudioSource.volume = localSoundVolume;
                localAudioSource.minDistance = Mathf.Max(0.5f, soundMinDistance);
                localAudioSource.maxDistance = Mathf.Max(localAudioSource.minDistance + 0.5f, soundMaxDistance);
                localAudioSource.outputAudioMixerGroup = AudioManager.Bank != null ? AudioManager.Bank.sfx : null;
                localAudioSource.Play();
            }
        }

        private void EnsureLocalAudioSource(Transform origin)
        {
            if (localAudioSource != null)
            {
                if (createdAudioObject != null && createdAudioObject.transform.parent != origin)
                    createdAudioObject.transform.SetParent(origin, false);
                return;
            }

            createdAudioObject = new GameObject("LocalEchoAudioSource")
            {
                hideFlags = HideFlags.DontSave
            };
            createdAudioObject.transform.SetParent(origin, false);
            createdAudioObject.transform.localPosition = Vector3.zero;
            localAudioSource = createdAudioObject.AddComponent<AudioSource>();
            localAudioSource.playOnAwake = false;
            localAudioSource.loop = false;
            localAudioSource.spatialBlend = 1f;
            localAudioSource.rolloffMode = AudioRolloffMode.Logarithmic;
            localAudioSource.dopplerLevel = 0f;
        }

        private void EnsureAutoBeacon(Transform origin)
        {
            if (createdBeaconObject != null)
            {
                if (createdBeaconObject.transform.parent != origin)
                    createdBeaconObject.transform.SetParent(origin, false);
                return;
            }

            createdBeaconObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            createdBeaconObject.name = "LocalEchoBeacon";
            createdBeaconObject.hideFlags = HideFlags.DontSave;
            createdBeaconObject.transform.SetParent(origin, false);
            createdBeaconObject.transform.localPosition = Vector3.zero;
            baseBeaconScale = Vector3.one * 0.18f;
            createdBeaconObject.transform.localScale = baseBeaconScale;

            Collider col = createdBeaconObject.GetComponent<Collider>();
            if (col != null)
            {
                col.enabled = false;
                DestroySafe(col);
            }

            Renderer mr = createdBeaconObject.GetComponent<Renderer>();
            if (mr != null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                autoBeaconMaterial = new Material(shader)
                {
                    hideFlags = HideFlags.DontSave
                };
                autoBeaconMaterial.SetColor("_BaseColor", Palette.AccentMemory);
                autoBeaconMaterial.EnableKeyword("_EMISSION");
                autoBeaconMaterial.SetColor("_EmissionColor", Palette.AccentMemory * 1.4f);
                mr.sharedMaterial = autoBeaconMaterial;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            createdBeaconObject.SetActive(false);
        }

        private void ApplyVisualPulse(float strength)
        {
            if (soundBeaconLight != null && soundBeaconLight.enabled)
                soundBeaconLight.intensity = Mathf.Max(0.4f, strength * 4.5f);

            if (activeBeaconVisual != null && activeBeaconVisual.activeSelf)
                activeBeaconVisual.transform.localScale = baseBeaconScale * Mathf.Lerp(0.75f, 1.25f, strength);

            if (!applyGhostHighlight || trackedPastRenderers.Count == 0)
                return;

            highlightBlock ??= new MaterialPropertyBlock();
            Color glowColor = Palette.AccentMemory * (0.45f * Mathf.Clamp01(strength + 0.15f));
            for (int i = 0; i < trackedPastRenderers.Count; i++)
            {
                Renderer r = trackedPastRenderers[i].Target;
                if (r == null)
                    continue;

                r.GetPropertyBlock(highlightBlock);
                highlightBlock.SetColor(EmissionColorId, glowColor);
                r.SetPropertyBlock(highlightBlock);
            }
        }

        private void NeutralizePastHierarchy(GameObject root)
        {
            foreach (Collider col in root.GetComponentsInChildren<Collider>(true))
            {
                savedColliders.Add(new SavedColliderState { Target = col, OriginalEnabled = col.enabled });
                col.enabled = false;
            }

            foreach (Rigidbody rb in root.GetComponentsInChildren<Rigidbody>(true))
            {
                savedRigidbodies.Add(new SavedRigidbodyState
                {
                    Target = rb,
                    OriginalKinematic = rb.isKinematic,
                    OriginalDetectCollisions = rb.detectCollisions
                });
                rb.isKinematic = true;
                rb.detectCollisions = false;
            }

            foreach (MonoBehaviour mb in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb == null || mb == this)
                    continue;
                if (mb is IInteractable || (mb is MemoryAnchor nestedAnchor && nestedAnchor != boundAnchor))
                {
                    savedBehaviours.Add(new SavedBehaviourState { Target = mb, OriginalEnabled = mb.enabled });
                    mb.enabled = false;
                }
            }

            foreach (AudioSource src in root.GetComponentsInChildren<AudioSource>(true))
            {
                if (src == localAudioSource)
                    continue;
                if (src.playOnAwake)
                {
                    src.Stop();
                    savedBehaviours.Add(new SavedBehaviourState { Target = src, OriginalEnabled = src.enabled });
                    src.enabled = false;
                }
            }
        }

        private void CollectRenderers(GameObject root)
        {
            if (!applyGhostHighlight)
                return;

            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null)
                    continue;

                MaterialPropertyBlock original = null;
                if (r.HasPropertyBlock())
                {
                    original = new MaterialPropertyBlock();
                    r.GetPropertyBlock(original);
                }
                trackedPastRenderers.Add((r, original));
                EnsureEmissiveVariantForGhost(r);
            }
        }

        private void EnsureEmissiveVariantForGhost(Renderer r)
        {
            Material[] current = r.sharedMaterials;
            if (current == null || current.Length == 0)
                return;

            bool needsSwap = false;
            for (int i = 0; i < current.Length; i++)
            {
                Material mat = current[i];
                if (mat != null && !mat.IsKeywordEnabled("_EMISSION"))
                {
                    needsSwap = true;
                    break;
                }
            }

            if (!needsSwap)
                return;

            Material[] swapped = new Material[current.Length];
            for (int i = 0; i < current.Length; i++)
            {
                Material mat = current[i];
                if (mat == null || mat.IsKeywordEnabled("_EMISSION"))
                {
                    swapped[i] = mat;
                    continue;
                }

                if (!ghostMaterialCache.TryGetValue(mat, out Material variant) || variant == null)
                {
                    variant = new Material(mat)
                    {
                        hideFlags = HideFlags.DontSave
                    };
                    variant.EnableKeyword("_EMISSION");
                    variant.SetColor(EmissionColorId, Color.black);
                    ghostMaterialCache[mat] = variant;
                }

                swapped[i] = variant;
            }

            savedRendererMaterials.Add(new SavedRendererMaterials
            {
                Target = r,
                OriginalMaterials = current
            });
            r.sharedMaterials = swapped;
        }

        private static void DestroySafe(UnityEngine.Object obj)
        {
            if (obj == null)
                return;
            if (Application.isPlaying)
                Destroy(obj);
            else
                DestroyImmediate(obj);
        }
    }
}
