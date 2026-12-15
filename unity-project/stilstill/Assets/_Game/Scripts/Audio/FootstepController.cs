using MistAndEcho.Player;
using UnityEngine;

namespace MistAndEcho.Audio
{
    [DisallowMultipleComponent, RequireComponent(typeof(ThirdPersonMover), typeof(AudioSource))]
    public sealed class FootstepController : MonoBehaviour
    {
        [SerializeField] private AudioSource source;
        private ThirdPersonMover mover;
        private CharacterController body;
        private Collider floor;
        private Vector3 lastPoint;
        private bool eventPending, walkEvents, runEvents, pausedOnTimeScale;
        private Animator animator;
        private static readonly int Locomotion = Animator.StringToHash("Locomotion");
        private bool hasLocomotion;
        private int lastContact;
        private float airborne, stride, lastStep;
        private int variation;
        public Surface CurrentSurface { get; private set; }
        public Ambience CurrentZone { get; private set; }

        private void Awake()
        {
            mover = GetComponent<ThirdPersonMover>();
            body = GetComponent<CharacterController>();
            if (!source) source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            animator = GetComponentInChildren<Animator>();
            if (!animator || !animator.runtimeAnimatorController) return;
            hasLocomotion = animator.HasState(0, Locomotion);
            if (animator.gameObject != gameObject)
                animator.gameObject.AddComponent<FootstepEventRelay>().owner = this;

            foreach (var clip in animator.runtimeAnimatorController.animationClips)
            {
                foreach (var marker in clip.events)
                {
                    if (marker.functionName != nameof(OnFootstep)) continue;
                    if (clip.name.EndsWith("Walk")) walkEvents = true;
                    if (clip.name.EndsWith("Run")) runEvents = true;
                }
            }
        }

        private void OnEnable()
        {
            lastStep = float.NegativeInfinity;
            lastContact = int.MinValue;
            airborne = stride = 0;
            eventPending = false;
            pausedOnTimeScale = false;
        }

        private void OnDisable()
        {
            if (source) source.Stop();
        }

        public void OnFootstep() => eventPending = true;

        private bool StepDue(bool contact, bool running, float speed)
        {
            if (animator && animator.isActiveAndEnabled && animator.runtimeAnimatorController)
            {
                if (running ? runEvents : walkEvents) return contact;
                if (hasLocomotion)
                {
                    var state = animator.GetCurrentAnimatorStateInfo(0);
                    if (state.shortNameHash != Locomotion) return false;

                    // Rye's planted foot is just ahead of the hips at frames 7/27 (Walk, 40)
                    // and 4/16 (Run, 24). Both use the same normalized blend-tree clock.
                    const float plantPhase = .17f;
                    int index = Mathf.FloorToInt((state.normalizedTime - plantPhase) * 2);
                    bool planted = lastContact != int.MinValue && index > lastContact;
                    lastContact = index;
                    return planted;
                }
            }
            stride += speed * Time.deltaTime / (running ? 1.14f : .82f);
            return stride >= 1;
        }

        private void LateUpdate()
        {
            bool contact = eventPending;
            eventPending = false;
            float speed = mover.CurrentHorizontalSpeed;
            bool running = mover.IsSprinting;
            // Keep the phase current even while movement is muted, so resuming cannot replay a step.
            bool due = StepDue(contact, running, speed);
            if (Time.timeScale == 0)
            {
                if (source && source.isPlaying)
                {
                    source.Pause();
                    pausedOnTimeScale = true;
                }
                return;
            }

            if (pausedOnTimeScale)
            {
                pausedOnTimeScale = false;
                if (source && mover.isActiveAndEnabled && body.enabled &&
                    !mover.IsInputPaused && !mover.IsSequenceLocked && mover.IsGrounded)
                    source.UnPause();
                else if (source)
                    source.Stop();
            }

            if (!mover.isActiveAndEnabled || !body.enabled ||
                mover.IsInputPaused || mover.IsSequenceLocked)
            {
                stride = airborne = 0;
                if (source.isPlaying) source.Stop();
                return;
            }

            if (!mover.IsGrounded || !ProbeFloor())
            {
                airborne += Time.deltaTime;
                stride = 0;
                if (source.isPlaying) source.Stop();
                return;
            }

            bool landed = airborne >= .12f;
            airborne = 0;
            if (landed)
            {
                Play(.72f);
                return;
            }

            if (speed < .15f)
            {
                stride = 0;
                return;
            }

            // Coalesce contacts from blended clips and suppress a second hit after landing.
            if (due && Time.time - lastStep >= .19f)
                Play(running ? .53f : .39f);
        }

        private bool ProbeFloor()
        {
            var bounds = body.bounds;
            var origin = new Vector3(bounds.center.x, bounds.min.y + .36f, bounds.center.z);
            if (!Physics.Raycast(origin, Vector3.down, out var hit, .65f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return false;

            if (floor != hit.collider || (hit.point - lastPoint).sqrMagnitude > .0625f)
            {
                floor = hit.collider;
                lastPoint = hit.point;
                (CurrentSurface, CurrentZone) = SurfaceTag.Resolve(floor, lastPoint);
            }
            return true;
        }

        private void Play(float gain)
        {
            stride = 0;
            lastStep = Time.time;
            var bank = AudioManager.Bank;
            if (!bank) return;
            var clips = bank.Steps(CurrentSurface);
            source.outputAudioMixerGroup = bank.sfx;
            source.pitch = Random.Range(.92f, 1.08f);
            source.volume = gain * Random.Range(.9f, 1.05f);
            source.clip = clips[variation++ % clips.Length];
            source.Play();
        }
    }
}
