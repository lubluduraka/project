using MistAndEcho.Player;
using UnityEngine;

namespace MistAndEcho.PlayerVisuals
{
    [RequireComponent(typeof(ThirdPersonMover))]
    [DisallowMultipleComponent]
    public sealed class PlayerAnimationBridge : MonoBehaviour
    {
        [SerializeField] Animator animator;
        ThirdPersonMover mover;
        bool rising;

        void OnEnable()
        {
            mover = GetComponent<ThirdPersonMover>();
            mover.InteractPressed += Interact;
            rising = false;
        }

        void OnDisable()
        {
            mover.InteractPressed -= Interact;
        }

        void Interact()
        {
            if (animator && mover.IsGrounded)
                animator.SetTrigger("Interact");
        }

        void Update()
        {
            if (!animator) return;
            animator.SetFloat("Speed", mover.CurrentHorizontalSpeed, .09f, Time.deltaTime);
            animator.SetBool("IsGrounded", mover.IsGrounded);
            bool ascending = mover.Velocity.y > .1f;
            if (ascending && !rising)
                animator.SetTrigger("Jump");
            rising = ascending;
        }
    }
}
