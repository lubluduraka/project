using MistAndEcho.Evidence;
using MistAndEcho.Interaction;
using UnityEngine;

namespace MistAndEcho.Player
{
    [RequireComponent(typeof(Animator))]
    public sealed class AshfallAnimation : MonoBehaviour
    {
        // In-place cycles: Walk 1.10 m / 1.25 s; Jogging.fbx F26-51: 1.658 m / (25/30 s).
        const float WalkStrideSpeed = 0.88f;
        const float JogStrideSpeed = 1.99f;
        Animator animator;
        ThirdPersonMover mover;
        InteractionSensor sensor;
        bool reaching;
        Vector3 visualOrigin;
        float groundGap;
        float groundAdjustment;

        void Awake() => visualOrigin = transform.localPosition;

        void OnEnable()
        {
            animator = GetComponent<Animator>();
            mover = GetComponentInParent<ThirdPersonMover>();
            // The controller runs one skin width above the road. Move the child only.
            if (mover && mover.transform == transform.parent && mover.TryGetComponent(out CharacterController capsule))
            {
                groundGap = capsule.skinWidth;
                transform.localPosition = visualOrigin - Vector3.up * groundGap;
            }
            sensor = GetComponentInParent<InteractionSensor>();
            if (!sensor) return;
            sensor.InteractedWithPoint += Reach;
            sensor.ReachCancelled += Cancel;
            sensor.Interacted += Complete;
        }

        void OnDisable()
        {
            reaching = false;
            groundAdjustment = 0f;
            transform.localPosition = visualOrigin;
            if (!sensor) return;
            sensor.InteractedWithPoint -= Reach;
            sensor.ReachCancelled -= Cancel;
            sensor.Interacted -= Complete;
        }

        void Update()
        {
            if (!mover) return;
            float speed = mover.CurrentHorizontalSpeed;
            bool moving = !reaching && speed > 0.08f;
            animator.SetBool("Moving", moving);
            animator.SetFloat("WalkRate", Mathf.Clamp(speed / WalkStrideSpeed, 0.35f, 2.25f));
            animator.SetFloat("JogRate", Mathf.Max(0.35f, speed / JogStrideSpeed));

            if (!moving || animator.IsInTransition(0)) return;

            // Walk starts on the left foot, Jog on the right, half a cycle apart.
            const float jogStride = 25f / 30f;
            var state = animator.GetCurrentAnimatorStateInfo(0);
            float phase = Mathf.Repeat(state.normalizedTime, 1f);
            if (mover.IsSprinting && state.IsName("Base Layer.Walk"))
                animator.CrossFadeInFixedTime("Base Layer.Jog", 0.15f, 0, Mathf.Repeat(phase + 0.5f, 1f) * jogStride);
            else if (!mover.IsSprinting && state.IsName("Base Layer.Jog"))
            {
                float walkPhase = Mathf.Repeat(phase + 0.5f, 1f);
                animator.CrossFadeInFixedTime("Base Layer.Walk", 0.15f, 0, walkPhase * 1.25f);
            }
        }

        void LateUpdate()
        {
            if (!mover || groundGap <= 0f) return;

            // Correct small road ruts under the planted boot, not the airborne foot.
            // All distances are local to the in-place clip; never move the controller.
            var state = animator.GetCurrentAnimatorStateInfo(0);
            float correction = 0f;
            if (mover.IsGrounded && !animator.IsInTransition(0) && state.IsName("Base Layer.Jog"))
            {
                float frame = Mathf.Repeat(state.normalizedTime, 1f) * 25f;
                bool left = frame >= 12.5f;
                if (left) frame -= 12.5f;
                if (frame > 10.75f) return; // Hold the last ground offset through flight.

                // Heel to toe pivot after frame 2, measured on the Ashfall soles.
                bool heel = frame < 2f;
                float lateral = heel ? 0.0462f : 0.0702f;
                float forward = (left ? 0.138f : 0.132f) - frame * JogStrideSpeed / 30f;
                var foot = new Vector3(left ? -lateral : lateral, -groundGap, forward + (heel ? -0.0785f : 0.2105f));
                Vector3 sole = mover.transform.TransformPoint(visualOrigin + foot);
                if (Physics.Raycast(sole + Vector3.up * 0.05f, Vector3.down, out var hit, 0.10f,
                                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                    !hit.transform.IsChildOf(mover.transform) && hit.normal.y > 0.8f)
                    correction = Mathf.Clamp(hit.point.y - sole.y, -0.02f, 0.02f);
            }
            groundAdjustment = Mathf.MoveTowards(groundAdjustment, correction, 0.65f * Time.deltaTime);
            transform.localPosition = visualOrigin + Vector3.up * (groundAdjustment - groundGap);
        }

        void Reach(IInteractable target, Transform targetRoot, Vector3 contact)
        {
            if (target is not EvidencePickupInteractable && target is not Narrative.SchoolPoint { clue: Narrative.SchoolClue.FallenToken }) return;
            reaching = true;
            animator.SetBool("Moving", false);
            animator.CrossFadeInFixedTime("Base Layer.Pickup", 0.15f, 0, 0f);
        }

        void Cancel()
        {
            if (!reaching) return;
            reaching = false;
            animator.CrossFadeInFixedTime("Base Layer.Idle", 0.18f, 0, 0f);
        }

        void Complete(IInteractable target, Transform targetRoot)
        {
            reaching = false;
        }
    }
}
