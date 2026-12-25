using MistAndEcho.Evidence;
using MistAndEcho.Interaction;
using MistAndEcho.Narrative;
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
        int frontState;
        Vector3 gripTarget, clipGrip;
        Transform upperArm, elbow, wrist;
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
            frontState = 0;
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
            if (frontState != 0 && !animator.IsInTransition(0))
            {
                var pickup = animator.GetCurrentAnimatorStateInfo(0);
                if (pickup.fullPathHash == frontState) FitReach(pickup.normalizedTime * 48f);
                else if (!reaching) frontState = 0;
            }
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
            if (target is SchoolPoint point && point.school.IsPickup(point.clue))
            {
                // The Q triggers cover the whole desk/book. Reach for the near edge, not the top of the trigger.
                if (point.clue == SchoolClue.Desk) contact = point.school.RevealToken(contact);
                else
                {
                    contact.y = point.transform.position.y;
                    contact += transform.forward * .10f;
                }
            }
            else if (target is not EvidencePickupInteractable) return;

            reaching = true;
            animator.SetBool("Moving", false);
            float height = contact.y - transform.position.y;
            if (height < .65f)
            {
                frontState = 0;
                animator.CrossFadeInFixedTime("Base Layer.Pickup", .15f, 0, 0f);
                return;
            }

            string state = height < .83f ? "Base Layer.Pickup_Front_Low" :
                           height > 1.13f ? "Base Layer.Pickup_Front_High" : "Base Layer.Pickup_Front";
            frontState = Animator.StringToHash(state);
            clipGrip = height < .83f ? new Vector3(.149f, .759f, .544f) :
                       height > 1.13f ? new Vector3(.106f, 1.281f, .582f) : new Vector3(.148f, .902f, .623f);
            gripTarget = contact;
            sensor.WaitForGrip();
            // A microsecond avoids rounding the exact 60 Hz grip tick down to F21.99999.
            animator.CrossFadeInFixedTime(frontState, .11f, 0, .000001f);
        }

        // AnimationEvent on all three one-shots. Ignore outgoing clips after cancellation or retargeting.
        void OnFrontGrip(AnimationEvent key)
        {
            if (reaching && sensor && frontState != 0 && key.animatorStateInfo.fullPathHash == frontState &&
                !animator.IsInTransition(0)) sensor.GripReached();
        }

        // Generic rigs have no Humanoid IK pass. Preserve the keyed elbow plane and wrist rotation.
        void FitReach(float frame)
        {
            if (frame <= 4f || frame >= 41f) return;
            if (!upperArm)
            {
                upperArm = transform.Find("root/hips/spine/spine.001/spine.002/shoulder.R/upper_arm.R");
                elbow = upperArm.Find("forearm.R");
                wrist = elbow.Find("hand.R");
            }
            float weight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(7, 19, frame)) *
                           Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(25, 33, frame));
            Vector3 offset = Vector3.ClampMagnitude(gripTarget - transform.TransformPoint(clipGrip), .26f);
            // The authored table is farther away than the sensor's closest stop. Gather
            // on the near side of the lip and lift before advancing over the surface.
            float gather = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4, 11, frame)) *
                           Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(12, 19, frame));
            float lift = Mathf.Lerp(.065f, .155f, Mathf.InverseLerp(.75f, .96f, clipGrip.y));
            float clearance = lift + Mathf.Max(0, offset.y) * .74f;
            Vector3 arc = (Vector3.up * clearance - transform.forward * .08f) * gather;
            float cushion = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(12, 19, frame)) *
                            Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(20, 22, frame));
            arc.y += cushion * .018f;
            if (clipGrip.y < .8f || clipGrip.y > 1.2f) arc.y += .008f * weight;
            else arc.y += .005f * weight;
            if (clipGrip.y > 1.2f)
            {
                // Clear a shelf before lowering the hand; keep the folded elbow outside the coat.
                float withdraw = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(24, 31, frame)) *
                                 Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(34, 41, frame));
                arc += (-transform.forward * .105f + transform.right * .065f + Vector3.up * .055f) * withdraw;
            }
            Vector3 shoulder = upperArm.position;
            Vector3 reach = wrist.position + offset * weight + arc - shoulder;
            Vector3 axis = reach.normalized;
            Vector3 originalAxis = (wrist.position - shoulder).normalized;
            Vector3 pole = Quaternion.FromToRotation(originalAxis, axis) *
                           Vector3.ProjectOnPlane(elbow.position - shoulder, originalAxis);
            if (pole.sqrMagnitude < .000001f) return;
            float a = Vector3.Distance(elbow.position, shoulder), b = Vector3.Distance(wrist.position, elbow.position);
            float length = Mathf.Clamp(reach.magnitude, Mathf.Abs(a - b) + .001f, a + b - .008f);
            float along = (a * a - b * b + length * length) / (2 * length);
            Vector3 bend = axis * along + pole.normalized * Mathf.Sqrt(Mathf.Max(0, a * a - along * along));
            Quaternion rotation = wrist.rotation;
            upperArm.rotation = Quaternion.FromToRotation(elbow.position - shoulder, bend) * upperArm.rotation;
            elbow.rotation = Quaternion.FromToRotation(wrist.position - elbow.position, axis * length - bend) * elbow.rotation;
            wrist.rotation = rotation;
        }

        void Cancel()
        {
            if (!reaching) return;
            reaching = false;
            frontState = 0;
            animator.CrossFadeInFixedTime("Base Layer.Idle", 0.18f, 0, 0f);
        }

        void Complete(IInteractable target, Transform targetRoot)
        {
            reaching = false;
        }
    }
}
