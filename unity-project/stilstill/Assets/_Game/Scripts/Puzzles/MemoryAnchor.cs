using System;
using System.Collections;
using MistAndEcho.Audio;
using MistAndEcho.Core;
using MistAndEcho.Localization;
using MistAndEcho.Player;
using UnityEngine;

namespace MistAndEcho.Puzzles
{
    public enum MemoryAnchorMode { Story = 0, Local = 1 }

    public sealed class MemoryAnchor : MonoBehaviour
    {
        public string anchorId;
        public MemoryAnchorMode mode = MemoryAnchorMode.Story;
        public bool isActiveAnchor = true;
        public int priority;
        public string whisperText, whisperKey;
        public float pulseDuration = 3;
        public Light pulseLight;
        public Transform glow;
        public bool triggerOnceOnEntry;
        internal bool EntryOnly { get; set; }

        [Header("Local memory")]
        [Min(0)] public float localRadius = 3f;
        [Tooltip("Optional. The local memory is available while this object is active in the hierarchy.")]
        public GameObject requiredActiveObject;
        [Tooltip("Horizontal field of view in degrees. 360 allows any direction.")]
        [Range(0, 360)] public float viewAngle = 360f;

        public bool IsPulsing { get; private set; }
        public event Action<MemoryAnchor> EchoStarted;
        public event Action<MemoryAnchor> EchoEnded;
        public bool SuppressDefaultEchoAudio =>
            SuppressDefaultEchoAudioProvider != null && SuppressDefaultEchoAudioProvider();

        internal Func<bool> SuppressDefaultEchoAudioProvider { get; set; }
        internal Func<string> SoundCaptionProvider { get; set; }

        public string Whisper
        {
            get
            {
                string baseWhisper = LocalizationService.GetText(whisperKey, whisperText);
                string caption = SoundCaptionProvider != null ? SoundCaptionProvider() : string.Empty;
                if (string.IsNullOrWhiteSpace(caption))
                    return baseWhisper;
                if (string.IsNullOrWhiteSpace(baseWhisper))
                    return caption;
                return $"{baseWhisper}\n{caption}";
            }
        }

        private bool entered;

        internal bool IsInLocalRange(Vector3 toAnchor, Vector3 viewForward)
        {
            if (localRadius <= 0 || toAnchor.sqrMagnitude > localRadius * localRadius ||
                (requiredActiveObject && !requiredActiveObject.activeInHierarchy))
                return false;
            if (viewAngle >= 360f)
                return true;

            toAnchor.y = viewForward.y = 0;
            return toAnchor == Vector3.zero ||
                (viewForward != Vector3.zero && Vector3.Angle(viewForward, toAnchor) <= viewAngle * .5f);
        }

        public void SetAnchorActive(bool active)
        {
            isActiveAnchor = active;
            if (!active)
                StopPulse();
        }

        private void OnTriggerStay(Collider other)
        {
            if (mode != MemoryAnchorMode.Story || !triggerOnceOnEntry || entered || !isActiveAnchor)
                return;
            var player = other.GetComponentInParent<MemoryFlashController>();
            if (player && player.TriggerFlash(this))
                entered = true;
        }

        public void TriggerEcho()
        {
            if (!isActiveAnchor || !isActiveAndEnabled)
                return;
            StopPulse();
            StartCoroutine(Pulse());
            if (!SuppressDefaultEchoAudio)
                PuzzleFeedback.Sound(PuzzleSoundCue.MemoryEcho);
            else if (Application.isPlaying)
                FindAnyObjectByType<MemoryFovPulse>()?.Trigger();
        }

        private IEnumerator Pulse()
        {
            IsPulsing = true;
            EchoStarted?.Invoke(this);
            if (pulseLight)
            {
                pulseLight.color = Palette.AccentMemory;
                pulseLight.enabled = true;
            }
            if (glow)
                glow.gameObject.SetActive(true);
            for (float t = 0; t < pulseDuration; t += Time.deltaTime)
            {
                float strength = Mathf.Sin(Mathf.PI * t / pulseDuration);
                if (pulseLight)
                    pulseLight.intensity = strength * 9;
                if (glow)
                    glow.localScale = Vector3.one * (.45f * strength);
                yield return null;
            }
            ClearPulse();
        }

        private void ClearPulse()
        {
            bool wasPulsing = IsPulsing;
            IsPulsing = false;
            if (pulseLight)
                pulseLight.enabled = false;
            if (glow)
                glow.gameObject.SetActive(false);
            if (wasPulsing)
                EchoEnded?.Invoke(this);
        }

        private void StopPulse()
        {
            StopAllCoroutines();
            ClearPulse();
        }

        private void OnDisable() => StopPulse();
    }
}
