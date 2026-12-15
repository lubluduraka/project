using System.Collections;
using MistAndEcho.Audio;
using MistAndEcho.Core;
using MistAndEcho.Narrative;
using MistAndEcho.Puzzles;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MistAndEcho.Player
{
    public sealed class MemoryFlashController : MonoBehaviour
    {
        public InputActionAsset controls;
        public BoolEventChannelSO overlay;
        public VoidEventChannelSO onMemoryFlashTriggered;
        public float cooldown = 5;
        private InputAction flash;
        private float nextFlash;
        private float nextCooldownCue;
        private Transform spark;
        private Coroutine guideRoutine;
        private MemoryAnchor guideAnchor;

        private void Awake()
        {
            if (controls != null)
                flash = controls.FindAction("Player/MemoryFlash", true).Clone();
        }

        private void OnEnable() => flash?.Enable();

        private void OnDisable()
        {
            flash?.Disable();
            StopGuide();
        }

        private void OnDestroy() => flash?.Dispose();

        private void Update()
        {
            if (Time.timeScale <= 0f || flash == null || !flash.WasPressedThisFrame())
                return;

            var view = TryGetComponent<ThirdPersonMover>(out var mover) ? mover.CameraTransform : null;
            TriggerFlash(FindBest(transform.position, FindObjectsByType<MemoryAnchor>(),
                view ? view.forward : transform.forward));
        }

        public static MemoryAnchor FindBest(Vector3 origin, MemoryAnchor[] anchors) =>
            FindBest(origin, anchors, Vector3.zero);

        public static MemoryAnchor FindBest(Vector3 origin, MemoryAnchor[] anchors, Vector3 viewForward)
        {
            MemoryAnchor best = null;
            float distance = float.PositiveInfinity;
            foreach (var anchor in anchors)
            {
                if (!anchor || anchor.EntryOnly || !anchor.isActiveAndEnabled || !anchor.isActiveAnchor)
                    continue;
                var offset = anchor.transform.position - origin;
                if (anchor.mode == MemoryAnchorMode.Local && !anchor.IsInLocalRange(offset, viewForward))
                    continue;
                float squared = offset.sqrMagnitude;
                if (!best || IsBetter(anchor, squared, best, distance))
                {
                    best = anchor;
                    distance = squared;
                }
            }
            return best;
        }

        private static bool IsBetter(MemoryAnchor candidate, float distance, MemoryAnchor best, float bestDistance)
        {
            if (candidate.mode != best.mode)
                return candidate.mode == MemoryAnchorMode.Local;
            if (candidate.priority != best.priority)
                return candidate.priority > best.priority;
            if (distance != bestDistance)
                return distance < bestDistance;
            return string.CompareOrdinal(candidate.anchorId, best.anchorId) < 0;
        }

        public bool TriggerFlash(MemoryAnchor anchor)
        {
            if (!isActiveAndEnabled || !anchor || !anchor.isActiveAndEnabled || !anchor.isActiveAnchor ||
                UIOverlayGate.IsLocked(overlay) || UIOverlayGate.GetLastReleaseFrame(overlay) == Time.frameCount)
                return false;
            if (Time.time < nextFlash)
            {
                if (Time.time >= nextCooldownCue)
                {
                    nextCooldownCue = Time.time + 0.35f;
                    PuzzleFeedback.Sound(PuzzleSoundCue.CooldownBlocked);
                }
                return false;
            }
            nextFlash = Time.time + cooldown;
            StopGuide();
            anchor.TriggerEcho();
            if (anchor.IsPulsing && anchor.glow)
            {
                guideAnchor = anchor;
                guideAnchor.EchoEnded += OnEchoEnded;
                guideRoutine = StartCoroutine(Guide(anchor.glow));
            }
            FindAnyObjectByType<DialogueManager>()?.ShowTransientSubtitle(
                anchor.Whisper, duration: anchor.pulseDuration, isMemoryWhisper: true);
            onMemoryFlashTriggered?.Raise();
            return true;
        }

        private void OnEchoEnded(MemoryAnchor anchor)
        {
            if (anchor == guideAnchor)
                StopGuide();
        }

        private void StopGuide()
        {
            if (guideRoutine != null)
                StopCoroutine(guideRoutine);
            guideRoutine = null;
            if (guideAnchor)
                guideAnchor.EchoEnded -= OnEchoEnded;
            guideAnchor = null;
            if (spark)
            {
                spark.gameObject.SetActive(false);
                Destroy(spark.gameObject);
                spark = null;
            }
        }

        private IEnumerator Guide(Transform target)
        {
            Vector3 start = transform.position + Vector3.up * 1.2f;
            Vector3 offset = Vector3.ClampMagnitude(target.position - start, 10);
            spark = Instantiate(target, start, Quaternion.identity);
            spark.gameObject.SetActive(true);
            foreach (var col in spark.GetComponentsInChildren<Collider>(true))
                col.enabled = false;
            if (!spark.TryGetComponent<Light>(out var light))
                light = spark.gameObject.AddComponent<Light>();
            light.color = Palette.AccentMemory;
            light.range = 3;
            for (float t = 0; t < 1; t += Time.deltaTime / 1.45f)
            {
                float weight = Mathf.Sin(t * Mathf.PI);
                spark.position = start + offset * t + Vector3.up * (.35f * weight);
                spark.localScale = Vector3.one * (.19f * weight);
                light.intensity = 5 * weight;
                yield return null;
            }
            guideRoutine = null;
            StopGuide();
        }
    }
}
