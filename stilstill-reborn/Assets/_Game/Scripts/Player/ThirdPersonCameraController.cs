using System;
using MistAndEcho.Core;
using MistAndEcho.UI;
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

        [Header("Over-the-Shoulder Framing & Dynamics")]
        [SerializeField, Range(30f, 90f)] private float baseFov = 55f;
        [SerializeField, Range(30f, 95f)] private float sprintFov = 59f;
        [SerializeField, Min(0.1f)] private float fovSmoothSpeed = 3.8f;
        [SerializeField, Range(0f, 1f)] private float sprintRadiusPullback = 0.22f;
        [SerializeField, Min(0.1f)] private float radiusSmoothSpeed = 3.5f;
        [SerializeField] private CinemachineRotationComposer rotationComposer;

        private bool _isUiOverlayOpen;
        private bool _isCursorLocked;
        private bool _wasCursorObservedLocked;
        private int _overlayClosedFrame = -1;

        private float _sensitivityMultiplier = GameSettingsData.DefaultMouseSensitivity;
        private bool _invertY;
        private bool _cameraBobEnabled = GameSettingsData.DefaultCameraBobEnabled;
        private float _sprintFovDelta = 4f;
        private float _baseOrbitRadius = 2.15f;
        private bool _hasCapturedBaseRadius;
        private Vector3 _baseComposerOffset = new Vector3(0f, 0.04f, 0f);
        private bool _hasCapturedBaseOffset;
        private float _bobPhase;
        private Vector3 _currentBobOffset;
        private Vector3 _bobSmoothVelocity;
        private float[] _baseAxisGains;
        private bool[] _isYAxisController;
        private bool _hasCapturedBaseGains;

        public CinemachineCamera CinemachineCam => cinemachineCamera;
        public CinemachineOrbitalFollow OrbitalFollow => orbitalFollow;
        public CinemachineInputAxisController InputAxisController => inputAxisController;
        public CinemachineDeoccluder Deoccluder => deoccluder;
        public bool IsCameraInputEnabled => inputAxisController != null && inputAxisController.enabled;
        public float SensitivityMultiplier => _sensitivityMultiplier;
        public bool InvertY => _invertY;
        public float BaseFov => baseFov;
        public bool CameraBobEnabled => _cameraBobEnabled;

        private void Awake()
        {
            CacheComponents();
            _sprintFovDelta = Mathf.Max(0f, sprintFov - baseFov);
            CaptureBaseAxisGainsIfNeeded();
            CaptureBaseFramingIfNeeded();
        }

        private void OnEnable()
        {
            CacheComponents();
            CaptureBaseAxisGainsIfNeeded();

            if (onUIOverlayToggled != null)
                onUIOverlayToggled.Raised += HandleUIOverlayToggled;

            SettingsManager.SettingsChanged += HandleSettingsChanged;
            ApplySettingsSnapshot(SettingsManager.Current);
        }

        private void Start()
        {
            ResolvePlayerIfNeeded();
            CaptureBaseAxisGainsIfNeeded();
            CaptureBaseFramingIfNeeded();
            ApplySettingsSnapshot(SettingsManager.Current);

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
            SettingsManager.SettingsChanged -= HandleSettingsChanged;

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
            UpdateSprintFovAndRadius(dt);
            UpdateMotionBob(dt);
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
            CaptureBaseAxisGainsIfNeeded();
        }

        public void SetSensitivityMultiplier(float multiplier)
        {
            if (float.IsNaN(multiplier) || float.IsInfinity(multiplier))
                multiplier = GameSettingsData.DefaultMouseSensitivity;

            _sensitivityMultiplier = Mathf.Clamp(
                multiplier,
                GameSettingsData.MinMouseSensitivity,
                GameSettingsData.MaxMouseSensitivity);

            ApplyAxisGains();
        }

        public void SetInvertY(bool invert)
        {
            _invertY = invert;
            ApplyAxisGains();
        }

        public void SetCameraBobEnabled(bool enabledState)
        {
            _cameraBobEnabled = enabledState;
            if (!enabledState && rotationComposer != null && _hasCapturedBaseOffset)
            {
                _currentBobOffset = Vector3.zero;
                _bobSmoothVelocity = Vector3.zero;
                rotationComposer.TargetOffset = _baseComposerOffset;
            }
        }

        public void SetBaseFov(float fov)
        {
            if (float.IsNaN(fov) || float.IsInfinity(fov))
                fov = GameSettingsData.DefaultCameraFov;

            baseFov = Mathf.Clamp(fov, GameSettingsData.MinCameraFov, GameSettingsData.MaxCameraFov);
            sprintFov = Mathf.Clamp(baseFov + _sprintFovDelta, baseFov, 95f);

            CacheComponents();
            if (cinemachineCamera != null && (playerMover == null || !playerMover.IsSprinting))
            {
                LensSettings lens = cinemachineCamera.Lens;
                lens.FieldOfView = baseFov;
                cinemachineCamera.Lens = lens;
            }
        }

        private void HandleSettingsChanged(GameSettingsData settings)
        {
            ApplySettingsSnapshot(settings);
        }

        private void ApplySettingsSnapshot(GameSettingsData settings)
        {
            SetSensitivityMultiplier(settings.mouseSensitivity);
            SetInvertY(settings.invertY);
            SetBaseFov(settings.cameraFov);
            SetCameraBobEnabled(settings.cameraBobEnabled);
        }

        private void CaptureBaseAxisGainsIfNeeded()
        {
            if (_hasCapturedBaseGains)
                return;

            CacheComponents();
            if (inputAxisController == null || inputAxisController.Controllers == null || inputAxisController.Controllers.Count == 0)
                return;

            int count = inputAxisController.Controllers.Count;
            _baseAxisGains = new float[count];
            _isYAxisController = new bool[count];

            for (int i = 0; i < count; i++)
            {
                var controller = inputAxisController.Controllers[i];
                if (controller == null || controller.Input == null)
                    continue;

                _baseAxisGains[i] = controller.Input.Gain;
                string axisName = controller.Name ?? string.Empty;
                _isYAxisController[i] =
                    axisName.IndexOf("Orbit Y", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    axisName.EndsWith(" Y", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(axisName, "Y", StringComparison.OrdinalIgnoreCase) ||
                    (i == 1 && axisName.IndexOf("X", StringComparison.OrdinalIgnoreCase) < 0);
            }

            _hasCapturedBaseGains = true;
        }

        private void ApplyAxisGains()
        {
            CacheComponents();
            CaptureBaseAxisGainsIfNeeded();

            if (!_hasCapturedBaseGains || inputAxisController == null || inputAxisController.Controllers == null)
                return;

            int count = Mathf.Min(inputAxisController.Controllers.Count, _baseAxisGains.Length);
            for (int i = 0; i < count; i++)
            {
                var controller = inputAxisController.Controllers[i];
                if (controller == null || controller.Input == null)
                    continue;

                float sign = (_isYAxisController[i] && _invertY) ? -1f : 1f;
                controller.Input.Gain = _baseAxisGains[i] * _sensitivityMultiplier * sign;
            }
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

        private void CaptureBaseFramingIfNeeded()
        {
            if (!_hasCapturedBaseRadius && orbitalFollow != null)
            {
                _baseOrbitRadius = orbitalFollow.Radius;
                _hasCapturedBaseRadius = true;
            }

            if (!_hasCapturedBaseOffset && rotationComposer != null)
            {
                _baseComposerOffset = rotationComposer.TargetOffset;
                _hasCapturedBaseOffset = true;
            }
        }

        private void UpdateSprintFovAndRadius(float dt)
        {
            if (playerMover == null)
                return;

            float blend = 1f - Mathf.Exp(-fovSmoothSpeed * dt);
            bool sprinting = playerMover.IsSprinting;

            if (cinemachineCamera != null)
            {
                float targetFov = sprinting ? sprintFov : baseFov;
                LensSettings lens = cinemachineCamera.Lens;
                if (Mathf.Abs(lens.FieldOfView - targetFov) > 0.01f)
                {
                    lens.FieldOfView = Mathf.Lerp(lens.FieldOfView, targetFov, blend);
                    cinemachineCamera.Lens = lens;
                }
            }

            if (orbitalFollow != null && _hasCapturedBaseRadius)
            {
                float targetRadius = _baseOrbitRadius + (sprinting ? sprintRadiusPullback : 0f);
                float radiusBlend = 1f - Mathf.Exp(-radiusSmoothSpeed * dt);
                orbitalFollow.Radius = Mathf.Lerp(orbitalFollow.Radius, targetRadius, radiusBlend);
            }
        }

        private void UpdateMotionBob(float dt)
        {
            if (rotationComposer == null || !_hasCapturedBaseOffset)
                return;

            Vector3 desiredBob = Vector3.zero;
            if (_cameraBobEnabled && playerMover != null && !_isUiOverlayOpen && Time.timeScale > 0f)
            {
                float speed = playerMover.CurrentHorizontalSpeed;
                float walkRef = Mathf.Max(0.1f, playerMover.WalkSpeed);
                float sprintRef = Mathf.Max(walkRef + 0.1f, playerMover.SprintSpeed);

                if (speed < 0.08f)
                {
                    // Subtle alive chest breathing while standing still.
                    _bobPhase += dt * 1.45f;
                    desiredBob.y = Mathf.Sin(_bobPhase) * 0.007f;
                    desiredBob.x = Mathf.Cos(_bobPhase * 0.5f) * 0.003f;
                }
                else
                {
                    float strideFactor = Mathf.InverseLerp(0f, sprintRef, speed);
                    float freq = Mathf.Lerp(5.8f, 9.4f, strideFactor);
                    _bobPhase += dt * freq;
                    float ampY = Mathf.Lerp(0.016f, 0.032f, strideFactor);
                    float ampX = Mathf.Lerp(0.008f, 0.015f, strideFactor);
                    desiredBob.y = Mathf.Sin(_bobPhase * 2f) * ampY;
                    desiredBob.x = Mathf.Cos(_bobPhase) * ampX;
                }
            }

            _currentBobOffset = Vector3.SmoothDamp(_currentBobOffset, desiredBob, ref _bobSmoothVelocity, 0.14f, Mathf.Infinity, dt);
            rotationComposer.TargetOffset = _baseComposerOffset + _currentBobOffset;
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
            if (rotationComposer == null)
                rotationComposer = GetComponent<CinemachineRotationComposer>();
        }
    }
}
