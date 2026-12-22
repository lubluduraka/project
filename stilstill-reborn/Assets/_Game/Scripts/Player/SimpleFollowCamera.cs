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

        private readonly RaycastHit[] hits = new RaycastHit[16];
        private float currentLength = -1f;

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
            Vector3 pivot = target.position + Vector3.up * targetOffset.y;
            // Keep the shoulder on the same side of the screen when the player turns.
            Vector3 arm = rot * new Vector3(targetOffset.x, 0f, -distance);
            float length = arm.magnitude;
            float limit = length;
            int count = Physics.SphereCastNonAlloc(pivot, 0.18f, arm.normalized, hits,
                length, collisionLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (!hits[i].transform.IsChildOf(target))
                    limit = Mathf.Min(limit, Mathf.Max(0f, hits[i].distance - 0.04f));
            }

            // Retract immediately at walls, ease back out when the view clears.
            if (!Application.isPlaying || currentLength < 0f || currentLength >= limit)
                currentLength = limit;
            else
                currentLength = Mathf.Lerp(currentLength, limit, 1f - Mathf.Exp(-10f * Time.deltaTime));

            transform.SetPositionAndRotation(pivot + arm.normalized * currentLength, rot);
        }
    }
}
