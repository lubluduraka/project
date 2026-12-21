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

        private void Awake()
        {
            if (controls != null)
                flash = controls.FindAction("Player/MemoryFlash", true).Clone();
        }

        private void OnEnable() => flash?.Enable();

        private void OnDisable()
        {
            flash?.Disable();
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
            anchor.TriggerEcho();
            FindAnyObjectByType<DialogueManager>()?.ShowTransientSubtitle(
                anchor.Whisper, duration: anchor.pulseDuration, isMemoryWhisper: true);
            onMemoryFlashTriggered?.Raise();
            return true;
        }
    }
}
