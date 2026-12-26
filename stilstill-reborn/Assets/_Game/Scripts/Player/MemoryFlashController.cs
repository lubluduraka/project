using System;
using MistAndEcho.Audio;
using MistAndEcho.Core;
using MistAndEcho.Narrative;
using MistAndEcho.Puzzles;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MistAndEcho.Player
{
    public enum EchoInputMode
    {
        Hold = 0,
        Toggle = 1
    }

    [DefaultExecutionOrder(-100)]
    public sealed class MemoryFlashController : MonoBehaviour
    {
        public InputActionAsset controls;
        public BoolEventChannelSO overlay;
        public VoidEventChannelSO onMemoryFlashTriggered;

        [Header("Legacy Pulse Settings (MechanicsLab)")]
        public float cooldown = 5;

        [Header("Canonical Echo Q Settings (Chapter 1+)")]
        [Tooltip("When true, Q acts as continuous Echo (Hold or Toggle, no cooldown, 0.25s transition) driving all EchoObject instances.")]
        public bool echoModeEnabled;
        public EchoInputMode inputMode = EchoInputMode.Hold;
        public bool qUnlocked = true;
        [Min(0.01f)] public float transitionDuration = 0.25f;

        public bool IsEchoActive { get; private set; }
        public float EchoBlend { get; private set; }
        public event Action<bool> EchoActiveChanged;
        public event Action<float> EchoBlendChanged;

        private InputAction flash;
        public bool Held => flash?.IsPressed() == true;
        public bool Pressed => flash?.WasPressedThisFrame() == true;
        private float nextFlash;
        private float nextCooldownCue;
        private bool toggledOn;
        private bool forceActiveOverride;

        private void Awake()
        {
            if (controls != null)
                flash = controls.FindAction("Player/MemoryFlash", true).Clone();
        }

        private void OnEnable() => flash?.Enable();

        private void OnDisable()
        {
            flash?.Disable();
            toggledOn = false;
            forceActiveOverride = false;
            SetEchoActiveInternal(false);
            EchoBlend = 0f;
            EchoBlendChanged?.Invoke(0f);
        }

        private void OnDestroy() => flash?.Dispose();

        private void Update()
        {
            if (Time.timeScale <= 0f || flash == null)
                return;

            if (echoModeEnabled)
            {
                UpdateCanonicalEcho();
                return;
            }

            if (!flash.WasPressedThisFrame())
                return;

            var view = TryGetComponent<ThirdPersonMover>(out var mover) ? mover.CameraTransform : null;
            TriggerFlash(FindBest(transform.position, FindObjectsByType<MemoryAnchor>(),
                view ? view.forward : transform.forward));
        }

        public void SetEchoUnlocked(bool unlocked)
        {
            qUnlocked = unlocked;
            if (!unlocked)
            {
                toggledOn = false;
                forceActiveOverride = false;
                SetEchoActiveInternal(false);
            }
        }

        public void SetEchoInputMode(EchoInputMode mode)
        {
            if (inputMode == mode) return;
            inputMode = mode;
            toggledOn = IsEchoActive;
        }

        public void SetEchoActiveOverride(bool active)
        {
            forceActiveOverride = active && qUnlocked;
            toggledOn = forceActiveOverride;
            SetEchoActiveInternal(forceActiveOverride);
            EchoBlend = forceActiveOverride ? 1f : 0f;
            EchoBlendChanged?.Invoke(EchoBlend);
        }

        private bool waitForEchoRelease;

        private void UpdateCanonicalEcho()
        {
            bool overlayInput = UIOverlayGate.IsLocked(overlay) || UIOverlayGate.GetLastReleaseFrame(overlay) == Time.frameCount;
            if (overlayInput || waitForEchoRelease) waitForEchoRelease = flash.IsPressed();
            bool locked = !isActiveAndEnabled || !qUnlocked || overlayInput || waitForEchoRelease;
            if (locked)
            {
                toggledOn = false;
                forceActiveOverride = false;
                SetEchoActiveInternal(false);
            }
            else if (forceActiveOverride)
            {
                SetEchoActiveInternal(true);
            }
            else if (inputMode == EchoInputMode.Hold)
            {
                SetEchoActiveInternal(flash.IsPressed());
            }
            else
            {
                if (flash.WasPressedThisFrame())
                    toggledOn = !toggledOn;
                SetEchoActiveInternal(toggledOn);
            }

            float target = IsEchoActive ? 1f : 0f;
            float speed = transitionDuration > 0.001f ? (1f / transitionDuration) : 100f;
            float next = Mathf.MoveTowards(EchoBlend, target, Time.deltaTime * speed);
            if (!Mathf.Approximately(next, EchoBlend))
            {
                EchoBlend = next;
                EchoBlendChanged?.Invoke(EchoBlend);
            }
        }

        private void SetEchoActiveInternal(bool active)
        {
            if (IsEchoActive == active) return;
            IsEchoActive = active;
            EchoActiveChanged?.Invoke(active);
            if (active)
                onMemoryFlashTriggered?.Raise();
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
