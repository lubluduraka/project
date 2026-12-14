using MistAndEcho.Core;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MistAndEcho.Player
{
    /// <summary>
    /// Coordinates the Cinemachine 3rd-person camera rig: cursor locking,
    /// UI-overlay input pausing, and subtle sprint FOV response.
    /// </summary>
    [RequireComponent(typeof(CinemachineCamera))]
    public sealed class ThirdPersonCameraController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private CinemachineCamera cinemachineCamera;
        [SerializeField] private CinemachineOrbitalFollow orbitalFollow;
        [SerializeField] private CinemachineInputAxisController inputAxisController;
        [SerializeField] private CinemachineDeoccluder deoccluder;
        [SerializeField] private ThirdPersonMover playerMover;
        [SerializeField] private BoolEventChannelSO onUIOverlayToggled;

        [Header("Cursor")]
        [SerializeField] private bool lockCursorOnStart = true;
        [SerializeField] private bool allowEscapeUnlock = true;

        [Header("Sprint FOV")]
        [SerializeField, Range(30f, 90f)] private float baseFov = 55f;
        [SerializeField, Range(30f, 95f)] private float sprintFov = 60f;
        [SerializeField, Min(0.1f)] private float fovSmoothSpeed = 6f;

        private bool _isUiOverlayOpen;
        private bool _isCursorLocked;
        private bool _wasCursorObservedLocked;
        private int _overlayClosedFrame = -1;

        public CinemachineCamera CinemachineCam => cinemachineCamera;
        public CinemachineOrbitalFollow OrbitalFollow => orbitalFollow;
        public CinemachineInputAxisController InputAxisController => inputAxisController;
        public CinemachineDeoccluder Deoccluder => deoccluder;
        public bool IsCameraInputEnabled => inputAxisController != null && inputAxisController.enabled;

        private void Awake()
        {
            CacheComponents();
        }

        private void OnEnable()
        {
            CacheComponents();

            if (onUIOverlayToggled != null)
                onUIOverlayToggled.Raised += HandleUIOverlayToggled;
        }

        private void Start()
        {
            ResolvePlayerIfNeeded();

            if (cinemachineCamera != null)
            {
                LensSettings lens = cinemachineCamera.Lens;
                lens.FieldOfView = baseFov;
                cinemachineCamera.Lens = lens;
            }

            if (lockCursorOnStart && !_isUiOverlayOpen && !Application.isBatchMode)
                SetCursorLocked(true);
        }

        private void OnDisable()
        {
            if (onUIOverlayToggled != null)
                onUIOverlayToggled.Raised -= HandleUIOverlayToggled;

            if (_isCursorLocked && !Application.isBatchMode)
                SetCursorLocked(false);
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus && !_isUiOverlayOpen && !Application.isBatchMode && _isCursorLocked)
            {
                SetCursorLocked(false);
                SetCameraInputEnabled(false);
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
                return;

            ResolvePlayerIfNeeded();
            UpdateCursorState();
            UpdateSprintFov(dt);
        }

        public void BindPlayer(ThirdPersonMover mover, Transform cameraTarget)
        {
            playerMover = mover;
            CacheComponents();

            if (cinemachineCamera != null && cameraTarget != null)
            {
                cinemachineCamera.Target.TrackingTarget = cameraTarget;
                cinemachineCamera.Target.CustomLookAtTarget = false;
            }
        }

        public void SetUIOverlayChannel(BoolEventChannelSO channel)
        {
            if (isActiveAndEnabled && onUIOverlayToggled != null)
                onUIOverlayToggled.Raised -= HandleUIOverlayToggled;

            onUIOverlayToggled = channel;

            if (isActiveAndEnabled && onUIOverlayToggled != null)
                onUIOverlayToggled.Raised += HandleUIOverlayToggled;
        }

        public void SetCameraInputEnabled(bool enabledState)
        {
            CacheComponents();
            if (inputAxisController == null)
                return;

            if (!enabledState)
                CancelPendingAxisVelocity();

            inputAxisController.enabled = enabledState;
        }

        public void CacheComponentReferences()
        {
            CacheComponents();
        }

        private void HandleUIOverlayToggled(bool isOverlayOpen)
        {
            bool wasOpen = _isUiOverlayOpen;
            _isUiOverlayOpen = isOverlayOpen;
            if (wasOpen && !isOverlayOpen)
                _overlayClosedFrame = Time.frameCount;

            SetCameraInputEnabled(!isOverlayOpen);

            if (!Application.isBatchMode)
                SetCursorLocked(!isOverlayOpen && lockCursorOnStart);
        }

        private void UpdateCursorState()
        {
            if (!allowEscapeUnlock || _isUiOverlayOpen || Application.isBatchMode)
                return;

            // Prevent the Escape keypress that closed a UI overlay on this frame from immediately unlocking/disabling the camera.
            if (Time.frameCount == _overlayClosedFrame)
                return;

            Mouse mouse = Mouse.current;

            if (_isCursorLocked)
            {
                if (Cursor.lockState == CursorLockMode.Locked)
                {
                    _wasCursorObservedLocked = true;
                }
                else if (_wasCursorObservedLocked)
                {
                    // Synchronize if Unity Editor Escape or OS focus change unlocked the cursor externally.
                    SetCursorLocked(false);
                    SetCameraInputEnabled(false);
                    return;
                }
                else if (mouse != null && mouse.leftButton.wasPressedThisFrame)
                {
                    // In Unity Editor, clicking Play in the toolbar does not lock the cursor until Game view is clicked.
                    SetCursorLocked(true);
                    SetCameraInputEnabled(true);
                }
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame && _isCursorLocked)
            {
                SetCursorLocked(false);
                SetCameraInputEnabled(false);
                return;
            }

            if (!_isCursorLocked && lockCursorOnStart && mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                SetCursorLocked(true);
                SetCameraInputEnabled(true);
            }
        }

        private void ResolvePlayerIfNeeded()
        {
            CacheComponents();

            if (playerMover == null)
                playerMover = FindAnyObjectByType<ThirdPersonMover>();

            if (playerMover != null && cinemachineCamera != null && cinemachineCamera.Target.TrackingTarget == null)
            {
                Transform target = playerMover.transform.Find("CameraTarget");
                cinemachineCamera.Target.TrackingTarget = target != null ? target : playerMover.transform;
                cinemachineCamera.Target.CustomLookAtTarget = false;
            }
        }

        private void CancelPendingAxisVelocity()
        {
            if (inputAxisController == null || inputAxisController.Controllers == null)
                return;

            InputAxis dummyAxis = default;
            for (int i = 0; i < inputAxisController.Controllers.Count; i++)
            {
                var controller = inputAxisController.Controllers[i];
                if (controller == null)
                    continue;

                controller.InputValue = 0f;
                DefaultInputAxisDriver driver = controller.Driver;
                driver.ProcessInput(ref dummyAxis, 0f, -1f);
                controller.Driver = driver;
            }
        }

        private void UpdateSprintFov(float dt)
        {
            if (cinemachineCamera == null || playerMover == null)
                return;

            float targetFov = playerMover.IsSprinting ? sprintFov : baseFov;
            LensSettings lens = cinemachineCamera.Lens;
            if (Mathf.Abs(lens.FieldOfView - targetFov) > 0.01f)
            {
                lens.FieldOfView = Mathf.Lerp(lens.FieldOfView, targetFov, 1f - Mathf.Exp(-fovSmoothSpeed * dt));
                cinemachineCamera.Lens = lens;
            }
        }

        private void SetCursorLocked(bool locked)
        {
            _isCursorLocked = locked;
            _wasCursorObservedLocked = false;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private void CacheComponents()
        {
            if (cinemachineCamera == null)
                cinemachineCamera = GetComponent<CinemachineCamera>();
            if (orbitalFollow == null)
                orbitalFollow = GetComponent<CinemachineOrbitalFollow>();
            if (inputAxisController == null)
                inputAxisController = GetComponent<CinemachineInputAxisController>();
            if (deoccluder == null)
                deoccluder = GetComponent<CinemachineDeoccluder>();
        }
    }
}
