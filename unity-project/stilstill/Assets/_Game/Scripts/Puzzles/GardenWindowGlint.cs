using MistAndEcho.Core;
using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using UnityEngine;

namespace MistAndEcho.Puzzles
{
    // The route trigger is optional and cannot become a quest gate or a Q target.
    public sealed class GardenWindowGlint : MonoBehaviour
    {
        public CharacterController player;
        public Transform sillLeft, sillRight;
        public Light reflection;
        public DialogueManager dialogue;
        public BoolEventChannelSO overlay;
        [Min(0)] public float peakIntensity = 3f;
        public bool Seen { get; private set; }
        private float t;
        private bool pending;
        private void Awake() { if (reflection) reflection.enabled = false; }

        private void OnTriggerEnter(Collider other)
        {
            if (player && other == player && !Seen) pending = true;
        }
        private void Update()
        {
            if (!reflection || !sillLeft || !sillRight || Time.timeScale <= 0 || UIOverlayGate.IsLocked(overlay)) return;
            if (pending && (!dialogue || !dialogue.IsDialogueActive))
            {
                pending = false;
                Seen = true;
                reflection.color = new Color32(0xE8, 0x9B, 0x4C, 0xFF);
                reflection.enabled = true;
                if (dialogue) dialogue.ShowTransientSubtitle(LocalizationService.GetText("garden.window_glint"),
                    duration: 2.4f);
            }
            if (!Seen || !reflection.enabled) return;
            t = Mathf.Clamp01(t + Time.deltaTime / 2.2f);
            reflection.transform.position = Vector3.Lerp(sillLeft.position, sillRight.position, t);
            reflection.intensity = peakIntensity * Mathf.Sin(Mathf.PI * t);
            if (t >= 1) reflection.enabled = false;
        }
        private void OnDisable() { if (reflection) reflection.enabled = false; }
    }
}
