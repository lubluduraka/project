using MistAndEcho.Core;
using MistAndEcho.Narrative;
using MistAndEcho.PlayerVisuals;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MistAndEcho.Player
{
    /// <summary>
    /// Plays Rye's opening washed-up-on-the-shore wake-up animation at the start of Zone_01_Shore,
    /// easing the OTS camera from a low beach angle up to normal standing height and smoothly
    /// releasing player control once Rye stands. Automatically cancels cleanly if UI overlays open
    /// or a test teleports the player away from the shoreline.
    /// </summary>
    public sealed class ShoreWakeUpSequence : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private ThirdPersonMover playerMover;
        [SerializeField] private PlayerAnimationBridge animationBridge;
        [SerializeField] private ThirdPersonCameraController cameraController;
        [SerializeField] private BoolEventChannelSO overlayChannel;

        [Header("Timing")]
        [SerializeField] private bool playOnStart = true;
        [SerializeField, Min(1.0f)] private float duration = 5.0f;
        [SerializeField] private float startPitch = 2.0f;
        [SerializeField, Min(0f)] private float minSkipDelay = 1.0f;

        private bool _hasStarted;
        private bool _isPlaying;
        private float _elapsed;
        private Vector3 _startPos;
        private float _targetPitch = 7f;
        private bool _capturedPitch;

        public bool IsPlaying => _isPlaying;
        public float Progress => duration > 0.01f ? Mathf.Clamp01(_elapsed / duration) : 1f;

        private void OnEnable()
        {
            if (overlayChannel != null)
                overlayChannel.Raised += HandleOverlayToggled;
        }

        private void Start()
        {
            if (!playOnStart || _hasStarted)
                return;

            if (ShouldSkipForRestoredProgress())
            {
                _hasStarted = true;
                return;
            }

            BeginSequence();
        }

        private void Update()
        {
            if (!_isPlaying)
                return;

            if (playerMover != null && (playerMover.transform.position - _startPos).sqrMagnitude > 0.25f)
            {
                SkipWakeUp();
                return;
            }

            _elapsed += Time.deltaTime;
            if (_elapsed >= minSkipDelay && IsSkipPressedThisFrame())
            {
                SkipWakeUp();
                return;
            }

            float t = Mathf.Clamp01(_elapsed / Mathf.Max(0.1f, duration));
            float ease = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.18f, 0.96f, t));

            ApplyCameraPitch(Mathf.Lerp(startPitch, _targetPitch, ease));

            if (_elapsed >= duration)
                CompleteSequence();
        }

        private void OnDisable()
        {
            if (overlayChannel != null)
                overlayChannel.Raised -= HandleOverlayToggled;

            if (_isPlaying)
                SkipWakeUp();
        }

        private void HandleOverlayToggled(bool isOpen)
        {
            if (isOpen && _isPlaying)
                SkipWakeUp();
        }

        public void BeginSequence()
        {
            ResolveReferences();
            if (playerMover == null || animationBridge == null)
                return;

            _hasStarted = true;
            _isPlaying = true;
            _elapsed = 0f;
            _startPos = playerMover.transform.position;

            playerMover.SetSequenceLocked(true);
            animationBridge.StartWakeUpShore();

            if (cameraController != null)
            {
                CinemachineOrbitalFollow orbital = cameraController.OrbitalFollow;
                if (orbital != null)
                {
                    if (!_capturedPitch)
                    {
                        _targetPitch = orbital.VerticalAxis.Center;
                        _capturedPitch = true;
                    }

                    ApplyCameraPitch(startPitch);
                }

                cameraController.SetCameraInputEnabled(false);
            }
        }

        public void SkipWakeUp()
        {
            if (!_isPlaying)
                return;

            _isPlaying = false;
            _hasStarted = true;

            if (_capturedPitch)
                ApplyCameraPitch(_targetPitch);

            if (playerMover != null)
                playerMover.SetSequenceLocked(false);

            if (animationBridge != null)
                animationBridge.CancelWakeUpShore();

            if (cameraController != null && (overlayChannel == null || !UIOverlayGate.IsLocked(overlayChannel)))
                cameraController.SetCameraInputEnabled(true);
        }

        private void CompleteSequence()
        {
            _isPlaying = false;

            if (_capturedPitch)
                ApplyCameraPitch(_targetPitch);

            if (playerMover != null)
                playerMover.SetSequenceLocked(false);

            if (cameraController != null && (overlayChannel == null || !UIOverlayGate.IsLocked(overlayChannel)))
                cameraController.SetCameraInputEnabled(true);
        }

        private void ApplyCameraPitch(float pitchValue)
        {
            if (cameraController == null || cameraController.OrbitalFollow == null)
                return;

            var orbital = cameraController.OrbitalFollow;
            var axis = orbital.VerticalAxis;
            axis.Value = pitchValue;
            orbital.VerticalAxis = axis;
        }

        private void ResolveReferences()
        {
            if (playerMover == null)
                playerMover = GetComponent<ThirdPersonMover>();
            if (playerMover == null)
                playerMover = FindAnyObjectByType<ThirdPersonMover>();

            if (animationBridge == null && playerMover != null)
                animationBridge = playerMover.GetComponent<PlayerAnimationBridge>();
            if (animationBridge == null)
                animationBridge = FindAnyObjectByType<PlayerAnimationBridge>();

            if (cameraController == null)
                cameraController = FindAnyObjectByType<ThirdPersonCameraController>();
        }

        private static bool ShouldSkipForRestoredProgress()
        {
            QuestManager qm = FindAnyObjectByType<QuestManager>();
            if (qm == null || qm.State == null)
                return false;

            if (qm.State.solvedIds != null && qm.State.solvedIds.Count > 0)
                return true;

            return qm.steps != null && qm.steps.Length > 0 && qm.ActiveStep != null && qm.ActiveStep != qm.steps[0];
        }

        private static bool IsSkipPressedThisFrame()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame ||
                keyboard.eKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame))
                return true;

            Gamepad gamepad = Gamepad.current;
            return gamepad != null && gamepad.buttonSouth.wasPressedThisFrame;
        }
    }
}
