using System;
using MistAndEcho.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MistAndEcho.Player
{
    /// <summary>
    /// Smooth 3rd-person CharacterController mover with walk/sprint inertia,
    /// camera-relative orientation, coyote-time jumping, and UI-overlay pause support.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class ThirdPersonMover : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private BoolEventChannelSO onUIOverlayToggled;

        [Header("Input Actions")]
        [SerializeField] private InputActionReference moveAction;
        [SerializeField] private InputActionReference sprintAction;
        [SerializeField] private InputActionReference jumpAction;
        [SerializeField] private InputActionReference interactAction;

        [Header("Movement")]
        [SerializeField, Min(0.1f)] private float walkSpeed = 3.2f;
        [SerializeField, Min(0.1f)] private float sprintSpeed = 6.2f;
        [SerializeField, Min(0.1f)] private float acceleration = 14f;
        [SerializeField, Min(0.1f)] private float deceleration = 18f;
        [SerializeField, Range(0f, 1f)] private float airControlFactor = 0.45f;
        [SerializeField, Min(0.01f)] private float rotationSmoothTime = 0.11f;

        [Header("Jump & Gravity")]
        [SerializeField, Min(0.1f)] private float jumpHeight = 1.35f;
        [SerializeField] private float gravity = -22f;
        [SerializeField] private float groundedStickVelocity = -2f;
        [SerializeField] private float terminalFallSpeed = -35f;
        [SerializeField, Min(0f)] private float coyoteTime = 0.12f;
        [SerializeField, Min(0f)] private float jumpBufferTime = 0.12f;

        [Header("Ground Check")]
        [SerializeField] private LayerMask groundLayers = ~((1 << 2) | (1 << 5));
        [SerializeField, Min(0.01f)] private float groundCheckDistance = 0.08f;
        [SerializeField, Range(0.5f, 1f)] private float groundCheckRadiusScale = 0.9f;

        private const float InputDeadzoneSqr = 0.0025f;

        private CharacterController _controller;
        private readonly RaycastHit[] _groundCastBuffer = new RaycastHit[8];
        private readonly RaycastHit[] _slopeProbeBuffer = new RaycastHit[4];

        private Vector3 _planarVelocity;
        private float _verticalVelocity;
        private float _yawVelocity;
        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private bool _jumpQueued;
        private bool _isGrounded;
        private bool _hadWalkableContactLastMove;
        private bool _isInputPaused;

        // Optional programmatic input overrides (used by cutscenes/tests without interfering with live devices).
        private bool _hasExternalMoveInput;
        private Vector2 _externalMoveInput;
        private bool _hasExternalSprint;
        private bool _externalSprintHeld;

        public event Action InteractPressed;

        public bool IsGrounded => _isGrounded;
        public bool IsSprinting { get; private set; }
        public bool IsInputPaused => _isInputPaused;
        public float CurrentHorizontalSpeed => _planarVelocity.magnitude;
        public Vector3 Velocity => _planarVelocity + Vector3.up * _verticalVelocity;
        public float WalkSpeed => walkSpeed;
        public float SprintSpeed => sprintSpeed;
        public Transform CameraTransform => cameraTransform;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            ResolveCameraIfNeeded();
        }

        private void OnValidate()
        {
            if (sprintSpeed < walkSpeed)
                sprintSpeed = walkSpeed;
            if (gravity > -0.1f)
                gravity = -0.1f;
            if (terminalFallSpeed > -1f)
                terminalFallSpeed = -1f;
        }

        private void OnEnable()
        {
            EnableAction(moveAction);
            EnableAction(sprintAction);

            if (jumpAction != null && jumpAction.action != null)
            {
                jumpAction.action.Enable();
                jumpAction.action.performed += HandleJumpPerformed;
            }

            if (interactAction != null && interactAction.action != null)
            {
                interactAction.action.Enable();
                interactAction.action.performed += HandleInteractPerformed;
            }

            if (onUIOverlayToggled != null)
                onUIOverlayToggled.Raised += HandleUIOverlayToggled;
        }

        private void OnDisable()
        {
            if (jumpAction != null && jumpAction.action != null)
                jumpAction.action.performed -= HandleJumpPerformed;

            if (interactAction != null && interactAction.action != null)
                interactAction.action.performed -= HandleInteractPerformed;

            if (onUIOverlayToggled != null)
                onUIOverlayToggled.Raised -= HandleUIOverlayToggled;

            IsSprinting = false;
            _jumpBufferTimer = 0f;
            _jumpQueued = false;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
                return;

            ResolveCameraIfNeeded();
            SimulateStep(dt);
        }

        public void SetCameraTransform(Transform targetCamera)
        {
            cameraTransform = targetCamera;
        }

        public void SetInputPaused(bool paused)
        {
            _isInputPaused = paused;
            if (paused)
            {
                _jumpBufferTimer = 0f;
                _jumpQueued = false;
                IsSprinting = false;
            }
        }

        public void SetMoveInput(Vector2 move)
        {
            _hasExternalMoveInput = true;
            _externalMoveInput = move;
        }

        public void ClearExternalMoveInput()
        {
            _hasExternalMoveInput = false;
            _externalMoveInput = Vector2.zero;
        }

        public void SetSprintHeld(bool held)
        {
            _hasExternalSprint = true;
            _externalSprintHeld = held;
        }

        public void ClearExternalSprint()
        {
            _hasExternalSprint = false;
            _externalSprintHeld = false;
        }

        public void RequestJump()
        {
            if (!_isInputPaused)
            {
                _jumpQueued = true;
                _jumpBufferTimer = jumpBufferTime;
            }
        }

        public void TriggerInteract()
        {
            if (!_isInputPaused)
                InteractPressed?.Invoke();
        }

        public void ConfigureInputActions(
            InputActionReference move,
            InputActionReference sprint,
            InputActionReference jump,
            InputActionReference interact)
        {
            bool wasEnabled = isActiveAndEnabled;
            if (wasEnabled)
                OnDisable();

            moveAction = move;
            sprintAction = sprint;
            jumpAction = jump;
            interactAction = interact;

            if (wasEnabled)
                OnEnable();
        }

        public void SetUIOverlayChannel(BoolEventChannelSO channel)
        {
            if (isActiveAndEnabled && onUIOverlayToggled != null)
                onUIOverlayToggled.Raised -= HandleUIOverlayToggled;

            onUIOverlayToggled = channel;

            if (isActiveAndEnabled && onUIOverlayToggled != null)
                onUIOverlayToggled.Raised += HandleUIOverlayToggled;
        }

        private void SimulateStep(float dt)
        {
            _isGrounded = EvaluateGrounded();

            if (_isGrounded)
                _coyoteTimer = coyoteTime;
            else
                _coyoteTimer = Mathf.Max(0f, _coyoteTimer - dt);

            Vector2 moveInput = _isInputPaused ? Vector2.zero : ReadMoveInput();
            bool sprintHeld = !_isInputPaused && ReadSprintHeld();

            Vector3 desiredDirection = ComputeCameraRelativeDirection(moveInput);
            float inputMagnitude = Mathf.Clamp01(moveInput.magnitude);
            bool hasMoveInput = inputMagnitude * inputMagnitude > InputDeadzoneSqr;

            bool wantsSprint = hasMoveInput && sprintHeld;

            float targetSpeed = hasMoveInput
                ? (wantsSprint ? sprintSpeed : walkSpeed) * inputMagnitude
                : 0f;

            Vector3 targetPlanarVelocity = desiredDirection * targetSpeed;
            float baseRate = hasMoveInput ? acceleration : deceleration;
            float effectiveRate = _isGrounded ? baseRate : baseRate * airControlFactor;

            _planarVelocity = Vector3.MoveTowards(_planarVelocity, targetPlanarVelocity, effectiveRate * dt);

            if (hasMoveInput && desiredDirection.sqrMagnitude > InputDeadzoneSqr)
            {
                float targetYaw = Mathf.Atan2(desiredDirection.x, desiredDirection.z) * Mathf.Rad2Deg;
                float smoothedYaw = Mathf.SmoothDampAngle(
                    transform.eulerAngles.y,
                    targetYaw,
                    ref _yawVelocity,
                    rotationSmoothTime,
                    Mathf.Infinity,
                    dt);
                transform.rotation = Quaternion.Euler(0f, smoothedYaw, 0f);
            }

            bool wantsJump = _jumpQueued || _jumpBufferTimer > 0f;
            bool canJump = _isGrounded || _coyoteTimer > 0f;
            bool jumpedThisFrame = false;

            if (wantsJump && canJump && !_isInputPaused)
            {
                _verticalVelocity = Mathf.Sqrt(2f * jumpHeight * -gravity);
                _jumpQueued = false;
                _jumpBufferTimer = 0f;
                _coyoteTimer = 0f;
                _isGrounded = false;
                jumpedThisFrame = true;
            }
            else
            {
                _jumpQueued = false;
                if (_jumpBufferTimer > 0f)
                    _jumpBufferTimer = Mathf.Max(0f, _jumpBufferTimer - dt);

                if (_isGrounded && _verticalVelocity <= 0f)
                {
                    _verticalVelocity = groundedStickVelocity;
                }
                else
                {
                    _verticalVelocity = Mathf.Max(terminalFallSpeed, _verticalVelocity + gravity * dt);
                }
            }

            float stepVerticalVelocity = _verticalVelocity;
            if (!jumpedThisFrame && _isGrounded && _planarVelocity.sqrMagnitude > 0.0001f)
            {
                float slopeStickSpeed = ComputeDownhillStickVelocity(dt);
                if (slopeStickSpeed < stepVerticalVelocity)
                    stepVerticalVelocity = slopeStickSpeed;
            }

            Vector3 posBeforeMove = transform.position;
            _hadWalkableContactLastMove = false;

            Vector3 displacement = (_planarVelocity + Vector3.up * stepVerticalVelocity) * dt;
            CollisionFlags flags = _controller.Move(displacement);

            if ((flags & CollisionFlags.Above) != 0 && _verticalVelocity > 0f)
                _verticalVelocity = 0f;

            if ((flags & CollisionFlags.Sides) != 0)
            {
                Vector3 actualPlanar = transform.position - posBeforeMove;
                actualPlanar.y = 0f;
                if (actualPlanar.magnitude / dt < 0.05f)
                    _planarVelocity = Vector3.zero;
            }

            if ((flags & CollisionFlags.Below) != 0 && _verticalVelocity <= 0f && _hadWalkableContactLastMove)
                _isGrounded = true;

            IsSprinting = wantsSprint && _planarVelocity.magnitude > walkSpeed * 0.65f;
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (hit.collider == null || hit.collider == _controller || hit.transform.IsChildOf(transform))
                return;

            float surfaceAngle = Vector3.Angle(hit.normal, Vector3.up);
            if (surfaceAngle <= _controller.slopeLimit)
            {
                _hadWalkableContactLastMove = true;
                return;
            }

            // Strip inward velocity component when pressing into a wall so we never build phantom speed.
            if (hit.normal.y < 0.5f)
            {
                Vector3 wallNormal = new Vector3(hit.normal.x, 0f, hit.normal.z);
                if (wallNormal.sqrMagnitude > 0.0001f)
                {
                    wallNormal.Normalize();
                    float intoWall = Vector3.Dot(_planarVelocity, wallNormal);
                    if (intoWall < 0f)
                        _planarVelocity -= wallNormal * intoWall;
                }
            }
        }

        private float ComputeDownhillStickVelocity(float dt)
        {
            float planarSpeed = _planarVelocity.magnitude;
            float maxSlopeTan = Mathf.Tan(_controller.slopeLimit * Mathf.Deg2Rad);
            float maxSnapDrop = planarSpeed * dt * maxSlopeTan + _controller.stepOffset;
            float castOriginYOffset = Mathf.Max(0.15f, _controller.radius);

            Vector3 nextFootPos = transform.position + _planarVelocity * dt;
            Vector3 probeOrigin = nextFootPos + Vector3.up * castOriginYOffset;
            float probeDistance = castOriginYOffset + maxSnapDrop;

            int hitCount = Physics.RaycastNonAlloc(
                probeOrigin,
                Vector3.down,
                _slopeProbeBuffer,
                probeDistance,
                groundLayers,
                QueryTriggerInteraction.Ignore);

            float closestDist = float.PositiveInfinity;
            bool foundDownhillSlope = false;

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = _slopeProbeBuffer[i];
                if (hit.collider == null || hit.collider == _controller || hit.transform.IsChildOf(transform))
                    continue;

                if (hit.distance < closestDist)
                {
                    closestDist = hit.distance;
                    float angle = Vector3.Angle(hit.normal, Vector3.up);
                    foundDownhillSlope = angle <= _controller.slopeLimit && hit.point.y < transform.position.y - 0.0005f;
                }
            }

            if (!foundDownhillSlope)
                return groundedStickVelocity;

            return -Mathf.Max(Mathf.Abs(groundedStickVelocity), planarSpeed * maxSlopeTan + 2f);
        }

        private Vector2 ReadMoveInput()
        {
            if (_hasExternalMoveInput)
                return Vector2.ClampMagnitude(_externalMoveInput, 1f);

            if (moveAction != null && moveAction.action != null)
                return Vector2.ClampMagnitude(moveAction.action.ReadValue<Vector2>(), 1f);

            return Vector2.zero;
        }

        private bool ReadSprintHeld()
        {
            if (_hasExternalSprint)
                return _externalSprintHeld;

            return sprintAction != null && sprintAction.action != null && sprintAction.action.IsPressed();
        }

        private Vector3 ComputeCameraRelativeDirection(Vector2 moveInput)
        {
            if (moveInput.sqrMagnitude <= InputDeadzoneSqr)
                return Vector3.zero;

            Vector3 forward;
            Vector3 right;

            if (cameraTransform != null)
            {
                forward = cameraTransform.forward;
                forward.y = 0f;
                if (forward.sqrMagnitude < 0.0001f)
                {
                    forward = cameraTransform.forward.y > 0f ? -cameraTransform.up : cameraTransform.up;
                    forward.y = 0f;
                }

                forward = forward.sqrMagnitude > 0.0001f ? forward.normalized : transform.forward;
                right = Vector3.Cross(Vector3.up, forward).normalized;
            }
            else
            {
                forward = Vector3.forward;
                right = Vector3.right;
            }

            Vector3 direction = forward * moveInput.y + right * moveInput.x;
            return direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.zero;
        }

        private bool EvaluateGrounded()
        {
            if (_verticalVelocity > 0.1f)
                return false;

            if (_controller.isGrounded && _hadWalkableContactLastMove)
                return true;

            float controllerRadius = _controller.radius;
            float castRadius = Mathf.Max(0.05f, controllerRadius * groundCheckRadiusScale);
            float halfHeight = Mathf.Max(_controller.height * 0.5f, controllerRadius);
            Vector3 worldCenter = transform.TransformPoint(_controller.center);

            const float startLift = 0.06f;
            Vector3 bottomSphereCenter = worldCenter + Vector3.down * (halfHeight - controllerRadius);
            Vector3 castOrigin = bottomSphereCenter + Vector3.up * startLift;
            float castDistance = startLift + (controllerRadius - castRadius) + _controller.skinWidth + groundCheckDistance;

            int hitCount = Physics.SphereCastNonAlloc(
                castOrigin,
                castRadius,
                Vector3.down,
                _groundCastBuffer,
                castDistance,
                groundLayers,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = _groundCastBuffer[i];
                if (hit.collider == null || hit.collider == _controller || hit.transform.IsChildOf(transform))
                    continue;

                if (hit.distance <= 0f && hit.point == Vector3.zero)
                    continue;

                if (Vector3.Angle(hit.normal, Vector3.up) <= _controller.slopeLimit)
                    return true;
            }

            return false;
        }

        private void ResolveCameraIfNeeded()
        {
            if (cameraTransform == null && Camera.main != null)
                cameraTransform = Camera.main.transform;
        }

        private void HandleJumpPerformed(InputAction.CallbackContext _)
        {
            RequestJump();
        }

        private void HandleInteractPerformed(InputAction.CallbackContext _)
        {
            TriggerInteract();
        }

        private void HandleUIOverlayToggled(bool isOverlayOpen)
        {
            SetInputPaused(isOverlayOpen);
        }

        private static void EnableAction(InputActionReference actionRef)
        {
            if (actionRef != null && actionRef.action != null)
                actionRef.action.Enable();
        }
    }
}
