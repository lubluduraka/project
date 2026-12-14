using System.Collections;
using MistAndEcho.Core;
using MistAndEcho.Localization;
using MistAndEcho.Player;
using UnityEngine;

namespace MistAndEcho.Puzzles
{
    public sealed class MemoryAnchor : MonoBehaviour
    {
        public string anchorId;
        public bool isActiveAnchor = true;
        public int priority;
        public string whisperText, whisperKey;
        public float pulseDuration = 3;
        public Light pulseLight;
        public Transform glow;
        public bool triggerOnceOnEntry;
        public bool IsPulsing { get; private set; }
        public string Whisper => LocalizationService.GetText(whisperKey, whisperText);
        private bool entered;

        public void SetAnchorActive(bool active)
        {
            isActiveAnchor = active;
            if (!active)
                StopPulse();
        }

        private void OnTriggerStay(Collider other)
        {
            if (!triggerOnceOnEntry || entered || !isActiveAnchor)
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
            PuzzleFeedback.Sound(528, 1.8f, true);
        }

        private IEnumerator Pulse()
        {
            IsPulsing = true;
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
            IsPulsing = false;
            if (pulseLight)
                pulseLight.enabled = false;
            if (glow)
                glow.gameObject.SetActive(false);
        }

        private void StopPulse()
        {
            StopAllCoroutines();
            ClearPulse();
        }

        private void OnDisable() => StopPulse();
    }
}