using System;
using MistAndEcho.Core;
using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using UnityEngine;

namespace MistAndEcho.Puzzles
{
    // Attach to a fixed trigger, not to the deck that appears and retires under Q.
    // The independently animated child must have no colliders. Never move the player.
    [RequireComponent(typeof(BoxCollider))]
    public sealed class GardenLoosePlankTrigger : MonoBehaviour
    {
        public CharacterController player;
        public Transform visual;
        public DialogueManager dialogue;
        public BoolEventChannelSO overlay;
        public AudioSource splash, chuckle;
        public ParticleSystem drops;
        [Min(.5f)] public float warningDistance = 3.2f;
        public event Action Dipped;
        public bool Warned { get; private set; }
        public bool Tripped { get; private set; }
        private bool moving;
        private float time;
        private Vector3 origin;
        private Quaternion rest;

        private void Reset() => GetComponent<BoxCollider>().isTrigger = true;
        private bool Ready => player && visual && isActiveAndEnabled && Time.timeScale > 0
            && !UIOverlayGate.IsLocked(overlay) && GetComponent<BoxCollider>().isTrigger;
        private void OnTriggerEnter(Collider other) => TryDip(other);
        private void OnTriggerStay(Collider other)
        {
            if (!Tripped) TryDip(other);
        }

        public bool TryDip(Collider other)
        {
            if (Tripped || !Ready || other != player || visual == transform ||
                visual.GetComponentInChildren<Collider>(true)) return false;
            origin = visual.localPosition;
            rest = visual.localRotation;
            Tripped = Warned = moving = true;
            time = 0;
            if (splash && splash.clip) splash.Play();
            if (chuckle && chuckle.clip) chuckle.PlayDelayed(.22f);
            if (drops) drops.Play();
            if (dialogue) dialogue.ShowTransientSubtitle(LocalizationService.GetText("garden.plank.chuckle"),
                duration: 2, isMemoryWhisper: true);
            Dipped?.Invoke();
            return true;
        }

        private void Update()
        {
            if (!Ready) return;
            if (!Warned && (player.transform.position - transform.position).sqrMagnitude <= warningDistance * warningDistance
                && dialogue && !dialogue.IsDialogueActive)
                Warned = dialogue.ShowTransientSubtitle(LocalizationService.GetText("garden.plank.warn"),
                    duration: 1.7f, isMemoryWhisper: true);
            if (!moving) return;
            time += Time.deltaTime;
            float amount = time < .2f ? Mathf.SmoothStep(0, 1, time / .2f)
                : Mathf.SmoothStep(1, 0, (time - .2f) / .64f);
            visual.localRotation = rest * Quaternion.Euler(amount * 12, 0, 0);
            visual.localPosition = origin + Vector3.down * (.105f * amount);
            if (time >= .84f) Restore();
        }

        private void Restore()
        {
            if (!moving || !visual) return;
            visual.localPosition = origin;
            visual.localRotation = rest;
            moving = false;
        }
        private void OnDisable() => Restore();
    }
}
