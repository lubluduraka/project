using MistAndEcho.Evidence;
using MistAndEcho.Interaction;
using UnityEngine;

namespace MistAndEcho.Player
{
    [RequireComponent(typeof(Animator))]
    public sealed class AshfallAnimation : MonoBehaviour
    {
        // Authored stride: 1.10 m over 30 frames at 24 fps.
        const float StrideSpeed = 0.88f;
        Animator animator;
        ThirdPersonMover mover;
        InteractionSensor sensor;
        bool reaching;

        void OnEnable()
        {
            animator = GetComponent<Animator>();
            mover = GetComponentInParent<ThirdPersonMover>();
            sensor = GetComponentInParent<InteractionSensor>();
            if (!sensor) return;
            sensor.InteractedWithPoint += Reach;
            sensor.ReachCancelled += Cancel;
            sensor.Interacted += Complete;
        }

        void OnDisable()
        {
            reaching = false;
            if (!sensor) return;
            sensor.InteractedWithPoint -= Reach;
            sensor.ReachCancelled -= Cancel;
            sensor.Interacted -= Complete;
        }

        void Update()
        {
            if (!mover) return;
            float speed = mover.CurrentHorizontalSpeed;
            animator.SetBool("Moving", !reaching && speed > 0.08f);
            animator.SetFloat("WalkRate", Mathf.Clamp(speed / StrideSpeed, 0.35f, 2.25f));
        }

        void Reach(IInteractable target, Transform targetRoot, Vector3 contact)
        {
            if (!(target is EvidencePickupInteractable)) return;
            reaching = true;
            animator.SetBool("Moving", false);
            animator.CrossFadeInFixedTime("Base Layer.Pickup", 0.08f, 0, 0f);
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
