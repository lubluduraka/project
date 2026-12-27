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
        private float shelterBlend, lockerBlend, squeeze;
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

        // ---- Directed frames -------------------------------------------------------------------
        // A place may ask for its own shot every frame. The follow camera leans toward it and
        // comes back by itself as soon as nobody asks.
        Vector3 frameEye;
        Quaternion frameRotation = Quaternion.identity;
        float frameFov, frameWeight, frameShown;
        int frameAsked = -9;
        public float FrameShown => frameShown;
        public void Frame(Vector3 eye, Vector3 lookAt, float fov, float weight = 1)
        {
            if (frameShown < .01f)
            {
                frameEye = eye;
                frameRotation = Quaternion.LookRotation(lookAt - eye);
                frameFov = fov;
            }
            float ease = 1 - Mathf.Exp(-3.2f * Time.deltaTime);
            frameEye = Vector3.Lerp(frameEye, eye, ease);
            frameRotation = Quaternion.Slerp(frameRotation, Quaternion.LookRotation(lookAt - eye), ease);
            frameFov = Mathf.Lerp(frameFov, fov, ease);
            frameWeight = weight;
            frameAsked = Time.frameCount;
        }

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

            Vector3 followEye = pivot + arm.normalized * currentLength;
            // With a wall at his back the lens would end up inside his collar. Step past the shoulder instead.
            squeeze = Mathf.Lerp(squeeze, Mathf.InverseLerp(1.35f, .55f, limit), 1f - Mathf.Exp(-9f * Time.deltaTime));
            if (squeeze > .01f)
            {
                Vector3 aside = rot * new Vector3(.52f, .14f, 0);
                float room = aside.magnitude * squeeze;
                count = Physics.SphereCastNonAlloc(followEye, .12f, aside.normalized, hits, room, collisionLayers, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < count; i++)
                    if (!hits[i].transform.IsChildOf(target)) room = Mathf.Min(room, Mathf.Max(0, hits[i].distance - .03f));
                followEye += aside.normalized * room;
            }
            Quaternion followRotation = Quaternion.Euler(0,-shift*19,0) * rot;
            float asked = Time.frameCount - frameAsked <= 1 ? frameWeight : 0;
            frameShown = Mathf.MoveTowards(frameShown, asked, Time.deltaTime * .85f);
            if (frameShown > 0)
            {
                float w = Mathf.SmoothStep(0, 1, frameShown);
                followEye = Vector3.Lerp(followEye, frameEye, w);
                followRotation = Quaternion.Slerp(followRotation, frameRotation, w);
                if (cam) cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, frameFov, w);
            }
            transform.SetPositionAndRotation(followEye, followRotation);
            Yield(target.position + Vector3.up * 1.52f);
        }

        Renderer[] body;
        bool bodyHidden;
        // Pressed against a wall there is no distance left to see him from. Look past him, not into his cheek:
        // he keeps his shadow and comes back as soon as the lens has room.
        void Yield(Vector3 head)
        {
            float gap = Vector3.Distance(transform.position, head);
            bool hide = gap < (bodyHidden ? .86f : .74f);
            if (hide == bodyHidden) return;
            bodyHidden = hide;
            body ??= target.GetComponentsInChildren<Renderer>(true);
            foreach (var part in body)
                if (part) part.shadowCastingMode = hide ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On;
        }
    }
}
