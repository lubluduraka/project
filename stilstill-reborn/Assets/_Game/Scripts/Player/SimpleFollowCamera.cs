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
        private float shelterBlend, lockerBlend;
        public float distance = 3.2f;
        public float pitch = 14f;
        public float yaw = 0f;
        public float mouseSensitivity = 0.14f;
        public float minPitch = -22f;
        public float maxPitch = 58f;
        public LayerMask collisionLayers = ~((1 << 2) | (1 << 5));
        public bool lockCursorInPlay = true;
        public float fovOffset = 0f;

        private readonly RaycastHit[] hits = new RaycastHit[16];
        private float currentLength = -1f;
        public SchoolChapter school;
        private Camera cam;
        private MistAndEcho.UI.MainMenuController titleMenu;
        private float baseFov;
        private ThirdPersonMover mover;
        private float bobPhase;
        private Vector3 bobOffset;
        private Vector3 bobVel;

        private void Start()
        {
            cam = GetComponent<Camera>();
            titleMenu = FindAnyObjectByType<MistAndEcho.UI.MainMenuController>();
            if (cam)
            {
                if (MistAndEcho.UI.SettingsManager.IsInitialized && !Application.isBatchMode)
                {
                    baseFov = MistAndEcho.UI.SettingsManager.Current.cameraFov;
                    cam.fieldOfView = baseFov;
                }
                else
                {
                    baseFov = cam.fieldOfView;
                }
            }
            if (target)
            {
                yaw = target.eulerAngles.y;
                mover = target.GetComponent<ThirdPersonMover>();
            }
            if (lockCursorInPlay && !Application.isBatchMode && !UIOverlayGate.IsLocked(overlay))
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private void LateUpdate()
        {
            if (!target)
                return;

            // The title shot is independent of the last checkpoint. Never move the player,
            // or replace the player's view when they pause in the middle of a scene.
            if (titleMenu && titleMenu.IsOpen && !titleMenu.IsPauseMode && school)
            {
                float drift = Mathf.SmoothStep(-.28f, .28f, Mathf.PingPong(Time.unscaledTime / 24f, 1f));
                Vector3 eye = new(3.55f + drift, 1.42f, -162.85f);
                Vector3 lookAt = new(-5.3f, 1.44f, -155.2f);
                transform.SetPositionAndRotation(eye, Quaternion.LookRotation(lookAt-eye));
                return;
            }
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
                    var settings = MistAndEcho.UI.SettingsManager.Current;
                    float effectiveSens = mouseSensitivity * settings.mouseSensitivity;
                    float ySign = settings.invertY ? -1f : 1f;
                    yaw += delta.x * effectiveSens;
                    pitch = Mathf.Clamp(pitch - delta.y * effectiveSens * ySign, minPitch, maxPitch);
                }
            }

            var pos = target.position;
            float shelter = Mathf.Clamp01(3.2f - Mathf.Abs(pos.x + 2.4f)) *
                Mathf.Clamp01(3.8f - Mathf.Abs(pos.z + 156.6f));
            shelterBlend = Mathf.Lerp(shelterBlend, shelter, 1f - Mathf.Exp(-6f * Time.deltaTime));
            // Step to Daniel's right at the locker; ease out as soon as the player looks away.
            var camp = school && school.chapter ? school.chapter.camp : null;
            float locker = 0;
            if (camp && camp.InCamp && camp.handle)
            {
                Vector3 toHandle = camp.handle.position - pos;
                toHandle.y = 0;
                locker = Mathf.Clamp01((2.55f - toHandle.magnitude) * 1.4f) *
                    Mathf.InverseLerp(.48f, .9f, Vector3.Dot(toHandle.normalized, Quaternion.Euler(0,yaw,0) * Vector3.forward));
            }
            lockerBlend = Mathf.Lerp(lockerBlend, locker, 1f - Mathf.Exp(-7f * Time.deltaTime));
            float shift = (school ? school.Shoulder : 0) + .98f * lockerBlend;
            float look = (school ? school.Tilt : 0) + 6f * lockerBlend;
            Quaternion rot = Quaternion.Euler(pitch + look * Mathf.Clamp01(1-pitch/45f), yaw, 0f);
            Vector3 desiredBob = Vector3.zero;
            if (Application.isPlaying && !Application.isBatchMode && !overlayLocked &&
                MistAndEcho.UI.SettingsManager.Current.cameraBobEnabled && Time.timeScale > 0f && mover)
            {
                float speed = mover.CurrentHorizontalSpeed;
                if (speed > 0.2f && mover.IsGrounded)
                {
                    float freq = mover.IsSprinting ? 10.2f : 6.4f;
                    bobPhase += Time.deltaTime * freq;
                    float ampY = mover.IsSprinting ? 0.020f : 0.011f;
                    float ampX = mover.IsSprinting ? 0.012f : 0.006f;
                    desiredBob = new Vector3(Mathf.Cos(bobPhase * 0.5f) * ampX, Mathf.Sin(bobPhase) * ampY, 0f);
                }
                else
                {
                    bobPhase += Time.deltaTime * 1.3f;
                    desiredBob = new Vector3(0f, Mathf.Sin(bobPhase) * 0.004f, 0f);
                }
            }
            bobOffset = Vector3.SmoothDamp(bobOffset, desiredBob, ref bobVel, 0.14f, Mathf.Infinity, Mathf.Max(0.0001f, Time.deltaTime));
            Vector3 pivot = target.position + Vector3.up * (targetOffset.y - .16f * shelterBlend) + rot * bobOffset;
            if (cam && !Application.isBatchMode && baseFov > 1f)
            {
                float effectiveBaseFov = MistAndEcho.UI.SettingsManager.IsInitialized
                    ? MistAndEcho.UI.SettingsManager.Current.cameraFov
                    : baseFov;
                float targetFov = Mathf.Clamp(effectiveBaseFov + fovOffset, 30f, 100f);
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, 1f - Mathf.Exp(-8f * Time.deltaTime));
            }
            // Keep the shoulder on the same side of the screen when the player turns.
            Vector3 arm = rot * new Vector3(targetOffset.x * (1f - .6f * shelterBlend) + shift, 0f, -distance * (1f - .24f * shelterBlend));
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

            transform.SetPositionAndRotation(pivot + arm.normalized * currentLength, Quaternion.Euler(0,-shift*19,0) * rot);
        }
    }
}
