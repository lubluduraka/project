using MistAndEcho.Core;
using MistAndEcho.Narrative;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MistAndEcho.Player
{
    /// <summary>
    /// Lightweight third-person over-the-shoulder follow camera with optional mouse orbit.
    /// Pauses orbit cleanly when UIOverlayGate is locked.
    /// </summary>
    public sealed class SimpleFollowCamera : MonoBehaviour
    {
        public Transform target;
        public BoolEventChannelSO overlay;
        public Vector3 targetOffset = new Vector3(0.45f, 1.48f, 0f);
        public float distance = 3.2f;
        public float pitch = 14f;
        public float yaw = 0f;
        public float mouseSensitivity = 0.14f;
        public float minPitch = -22f;
        public float maxPitch = 58f;
        public LayerMask collisionLayers = ~((1 << 2) | (1 << 5));
        public bool lockCursorInPlay = true;

        private void Start()
        {
            if (target)
                yaw = target.eulerAngles.y;
            if (lockCursorInPlay && !Application.isBatchMode)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private void LateUpdate()
        {
            if (!target)
                return;

            bool overlayLocked = UIOverlayGate.IsLocked(overlay);
            if (!overlayLocked && !Application.isBatchMode && Mouse.current != null)
            {
                if (Mouse.current.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }

                if (Cursor.lockState == CursorLockMode.Locked)
                {
                    Vector2 delta = Mouse.current.delta.ReadValue();
                    yaw += delta.x * mouseSensitivity;
                    pitch = Mathf.Clamp(pitch - delta.y * mouseSensitivity, minPitch, maxPitch);
                }
            }

            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 pivot = target.position + target.right * targetOffset.x + Vector3.up * targetOffset.y;
            Vector3 desired = pivot - rot * Vector3.forward * distance;

            float actualDist = distance;
            Vector3 dir = (desired - pivot).normalized;
            if (Physics.SphereCast(pivot, 0.18f, dir, out var hit, distance, collisionLayers, QueryTriggerInteraction.Ignore))
            {
                if (!hit.transform.IsChildOf(target))
                    actualDist = Mathf.Clamp(hit.distance - 0.12f, 0.65f, distance);
            }

            transform.position = pivot - rot * Vector3.forward * actualDist;
            transform.LookAt(pivot + rot * Vector3.forward * 1.5f);
        }
    }
}
