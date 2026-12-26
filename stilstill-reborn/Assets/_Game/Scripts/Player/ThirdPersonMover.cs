using System;
using MistAndEcho.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MistAndEcho.Player
{
    /// <summary>
    /// Grounded, deliberate 3rd-person CharacterController mover tuned for Silent Hill f
    /// survival-horror pacing: smooth damped acceleration/turning, camera-relative direction,
    /// slope sticking, no jumping, and smooth interaction facing/slowdown helpers.
    /// </summary>
    [DefaultExecutionOrder(-90)]
    [RequireComponent(typeof(CharacterController))]
    public sealed class ThirdPersonMover : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private BoolEventChannelSO onUIOverlayToggled;

        [Header("Input Actions")]
        [SerializeField] private InputActionReference moveAction;
        [SerializeField] private InputActionReference sprintAction;
        [HideInInspector, SerializeField] private InputActionReference jumpAction;
        [SerializeField] private InputActionReference interactAction;

        [Header("Movement (Grounded Horror Pacing)")]
        [SerializeField, Min(0.1f)] private float walkSpeed = 1.65f;
        [SerializeField, Min(0.1f)] private float sprintSpeed = 3.3f;
        [SerializeField, Min(0.02f)] private float moveSmoothTime = 0.16f;
        [SerializeField, Min(0.02f)] private float stopSmoothTime = 0.14f;
        [SerializeField, Range(0f, 1f)] private float airControlFactor = 0.45f;
        [SerializeField, Min(0.02f)] private float rotationSmoothTime = 0.18f;

        [Header("Gravity & Grounding (Jump Disabled)")]
        [SerializeField] private float gravity = -22f;
        [SerializeField] private float groundedStickVelocity = -2f;
        [SerializeField] private float terminalFallSpeed = -35f;

        [Header("Ground Check")]
        [SerializeField] private LayerMask groundLayers = ~((1 << 2) | (1 << 5));
        [SerializeField, Min(0.01f)] private float groundCheckDistance = 0.08f;
        [SerializeField, Range(0.5f, 1f)] private float groundCheckRadiusScale = 0.9f;

        private const float InputDeadzoneSqr = 0.0025f;

        private CharacterController _controller;
        private readonly RaycastHit[] _groundCastBuffer = new RaycastHit[8];
        private readonly RaycastHit[] _slopeProbeBuffer = new RaycastHit[4];

        private Vector3 _planarVelocity;
        private Vector3 _planarVelocitySmoothing;
        private float _verticalVelocity;
        private float _yawVelocity;
        private float _signedTurnRate;
        private float _turnRateSmoothing;
        private float _lastYaw;
        private bool _isGrounded;
        private bool _hadWalkableContactLastMove;
        private bool _isInputPaused;
        private bool _isSequenceLocked;

        private bool _hasFaceTarget;
        private float _faceTargetYaw;
        private float _faceTimer;
        private float _actionSlowdownTimer;
        private float _actionSlowdownMultiplier = 1f;

        // Optional programmatic input overrides (used by cutscenes/tests without interfering with live devices).
        private bool _hasExternalMoveInput;
        private Vector2 _externalMoveInput;
        private bool _hasExternalSprint;
        private bool _externalSprintHeld;

        public event Action InteractPressed;

        public bool IsGrounded => _isGrounded;
        public bool InteractDown => interactAction && interactAction.action?.WasPressedThisFrame() == true;
        public bool InteractHeld => interactAction && interactAction.action?.IsPressed() == true;
        public bool IsSprinting { get; private set; }
        public bool IsInputPaused => _isInputPaused;
        public bool IsSequenceLocked => _isSequenceLocked;
        public float CurrentHorizontalSpeed => _planarVelocity.magnitude;
        public float NormalizedSpeed => sprintSpeed > 0.01f ? Mathf.Clamp01(_planarVelocity.magnitude / sprintSpeed) : 0f;
        public float SignedTurnRate => _signedTurnRate;
        public bool IsTurningInPlace => _planarVelocity.magnitude < 0.15f && Mathf.Abs(_signedTurnRate) > 25f;
        public Vector3 Velocity => _planarVelocity + Vector3.up * _verticalVelocity;
        public float WalkSpeed => walkSpeed;
        public float SprintSpeed => sprintSpeed;
        public Transform CameraTransform => cameraTransform;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _lastYaw = transform.eulerAngles.y;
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
            _lastYaw = transform.eulerAngles.y;
            EnableAction(moveAction);
            EnableAction(sprintAction);
            EnableAction(interactAction);

            if (onUIOverlayToggled != null)
                onUIOverlayToggled.Raised += HandleUIOverlayToggled;
        }

        private void OnDisable()
        {
            EndInteractionGuide();
            if (onUIOverlayToggled != null)
                onUIOverlayToggled.Raised -= HandleUIOverlayToggled;

            IsSprinting = false;
            _signedTurnRate = 0f;
            _hasFaceTarget = false;
            _actionSlowdownTimer = 0f;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
                return;

            ResolveCameraIfNeeded();
            SimulateStep(dt);
            // Resolve simultaneous Q + E after Echo and this frame's ground contact.
            if (InteractDown) TriggerInteract();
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
                _planarVelocity = Vector3.zero;
                _planarVelocitySmoothing = Vector3.zero;
                IsSprinting = false;
                _signedTurnRate = 0f;
            }
        }

        public void SetSequenceLocked(bool locked)
        {
            _isSequenceLocked = locked;
            if (locked)
            {
                IsSprinting = false;
                _signedTurnRate = 0f;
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

        /// <summary>
        /// Immediately zeroes planar and vertical momentum (e.g. upon out-of-bounds respawn)
        /// while leaving input bindings and grounded control intact.
        /// </summary>
        public void ResetVelocity()
        {
            _planarVelocity = Vector3.zero;
            _planarVelocitySmoothing = Vector3.zero;
            _verticalVelocity = groundedStickVelocity;
            _yawVelocity = 0f;
            _signedTurnRate = 0f;
            _turnRateSmoothing = 0f;
            _hasFaceTarget = false;
            _actionSlowdownTimer = 0f;
            _isGrounded = false;
            IsSprinting = false;
        }

        /// <summary>
        /// Jump is intentionally disabled in TASK-03 rework; retained as a harmless no-op for compatibility.
        /// </summary>
        public void RequestJump()
        {
        }

        public void TriggerInteract()
        {
            if (!_isInputPaused && !_isSequenceLocked)
                InteractPressed?.Invoke();
        }

        public void FaceTowards(Vector3 worldPosition, float duration = 0.25f)
        {
            Vector3 toTarget = worldPosition - transform.position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude < 0.0025f)
                return;

            _faceTargetYaw = Mathf.Atan2(toTarget.x, toTarget.z) * Mathf.Rad2Deg;
            _faceTimer = Mathf.Max(0.05f, duration);
            _hasFaceTarget = true;
        }

        public void ApplyActionSlowdown(float duration, float speedMultiplier = 0.25f)
        {
            _actionSlowdownTimer = Mathf.Max(_actionSlowdownTimer, duration);
            _actionSlowdownMultiplier = Mathf.Clamp(speedMultiplier, 0f, 1f);
        }

        public void ConfigureInputActions(
            InputActionReference move,
            InputActionReference sprint,
            InputActionReference interact)
        {
            ConfigureInputActions(move, sprint, null, interact);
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

        // Keep approach movement on the same collision, slope and animation path as WASD.
        internal Vector2 InteractionMoveInput => ReadMoveInput();
        private bool _approaching;
        private int _suppressMoveThroughFrame = -1;
        private Vector2 _suppressedDirection;

        // Renewed only by an ongoing gesture. Cancellation needs no explicit unlock.
        internal void SuppressInteractionMove(Vector2 direction)
        {
            _suppressedDirection = direction.normalized;
            _suppressMoveThroughFrame = Time.frameCount + 1;
        }
        private Vector3 _approachVelocity;

        internal void GuideInteraction(Vector3 point, float remaining)
        {
            _approaching = true;
            FaceTowards(point);
            Vector3 direction = Vector3.ProjectOnPlane(point - transform.position, Vector3.up).normalized;
            float speed = Mathf.Min(walkSpeed, Mathf.Max(0f, remaining) * 5f);
            _approachVelocity = Vector3.Dot(transform.forward, direction) > 0.96f
                ? direction * speed : Vector3.zero;
        }

        internal void EndInteractionGuide()
        {
            if (!_approaching) return;
            _approaching = false;
            _hasFaceTarget = false;
            _yawVelocity = 0f;
            _approachVelocity = Vector3.zero;
        }

        private void SimulateStep(float dt)
        {
            bool effectivelyPaused = _isInputPaused || _isSequenceLocked || _approaching;
            Vector2 moveInput = effectivelyPaused ? Vector2.zero : ReadMoveInput();
            if (Time.frameCount <= _suppressMoveThroughFrame &&
                Vector2.Dot(moveInput.normalized, _suppressedDirection) >= .6f)
                moveInput = Vector2.zero;
            bool sprintHeld = !effectivelyPaused && ReadSprintHeld();

            Vector3 desiredDirection = ComputeCameraRelativeDirection(moveInput);
            float inputMagnitude = Mathf.Clamp01(moveInput.magnitude);
            bool hasMoveInput = inputMagnitude * inputMagnitude > InputDeadzoneSqr;

            if (hasMoveInput)
                _hasFaceTarget = false;

            float slowdown = 1f;
            if (_actionSlowdownTimer > 0f)
            {
                _actionSlowdownTimer = Mathf.Max(0f, _actionSlowdownTimer - dt);
                slowdown = _actionSlowdownMultiplier;
            }

            bool wantsSprint = hasMoveInput && sprintHeld && _actionSlowdownTimer <= 0f;

            float targetSpeed = hasMoveInput
                ? (wantsSprint ? sprintSpeed : walkSpeed) * inputMagnitude * slowdown
                : 0f;

            Vector3 targetPlanarVelocity = desiredDirection * targetSpeed;
            if (_approaching && !_isInputPaused && !_isSequenceLocked)
                targetPlanarVelocity = _approachVelocity;
            float baseSmoothTime = _approaching ? 0.065f : (hasMoveInput ? moveSmoothTime : stopSmoothTime);
            float effectiveSmoothTime = _isGrounded
                ? baseSmoothTime
                : baseSmoothTime / Mathf.Max(0.15f, airControlFactor);

            _planarVelocity = Vector3.SmoothDamp(
                _planarVelocity,
                targetPlanarVelocity,
                ref _planarVelocitySmoothing,
                effectiveSmoothTime,
                Mathf.Infinity,
                dt);

            if (targetPlanarVelocity == Vector3.zero && _planarVelocity.sqrMagnitude < 0.0001f)
            {
                _planarVelocity = Vector3.zero;
                _planarVelocitySmoothing = Vector3.zero;
            }

            float prevYaw = transform.eulerAngles.y;

            if (hasMoveInput && desiredDirection.sqrMagnitude > InputDeadzoneSqr)
            {
                float targetYaw = Mathf.Atan2(desiredDirection.x, desiredDirection.z) * Mathf.Rad2Deg;
                float smoothedYaw = Mathf.SmoothDampAngle(
                    prevYaw,
                    targetYaw,
                    ref _yawVelocity,
                    rotationSmoothTime,
                    Mathf.Infinity,
                    dt);
                transform.rotation = Quaternion.Euler(0f, smoothedYaw, 0f);
            }
            else if (_hasFaceTarget)
            {
                float smoothedYaw = Mathf.SmoothDampAngle(
                    prevYaw,
                    _faceTargetYaw,
                    ref _yawVelocity,
                    0.09f,
                    Mathf.Infinity,
                    dt);
                transform.rotation = Quaternion.Euler(0f, smoothedYaw, 0f);
                _faceTimer -= dt;
                if (_faceTimer <= 0f || Mathf.Abs(Mathf.DeltaAngle(smoothedYaw, _faceTargetYaw)) < 1.5f)
                    _hasFaceTarget = false;
            }

            float instantYawRate = Mathf.DeltaAngle(prevYaw, transform.eulerAngles.y) / dt;
            _signedTurnRate = Mathf.SmoothDamp(_signedTurnRate, instantYawRate, ref _turnRateSmoothing, 0.08f, Mathf.Infinity, dt);
            _lastYaw = transform.eulerAngles.y;

            if (_isGrounded && _verticalVelocity <= 0f)
            {
                _verticalVelocity = groundedStickVelocity;
            }
            else
            {
                _verticalVelocity = Mathf.Max(terminalFallSpeed, _verticalVelocity + gravity * dt);
            }

            float stepVerticalVelocity = _verticalVelocity;
            if (_isGrounded && _planarVelocity.sqrMagnitude > 0.0001f)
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
                {
                    _planarVelocity = Vector3.zero;
                    _planarVelocitySmoothing = Vector3.zero;
                }
            }

            _isGrounded = EvaluateGrounded(flags);

            IsSprinting = wantsSprint && _planarVelocity.magnitude > walkSpeed * 0.85f;
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (hit.collider == null || hit.collider == _controller || hit.transform.IsChildOf(transform))
                return;

            float surfaceAngle = Vector3.Angle(hit.normal, Vector3.up);
            if (surfaceAngle <= _controller.slopeLimit || HasWalkableRim(hit))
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

        private bool _ignoreHeldA, _ignoreHeldD;

        public void SuppressHeldPageKeys()
        {
            var kb = Keyboard.current;
            _ignoreHeldA = kb != null && kb.aKey.isPressed;
            _ignoreHeldD = kb != null && kb.dKey.isPressed;
        }

        private Vector2 ReadMoveInput()
        {
            var kb = Keyboard.current;
            if (_ignoreHeldA) _ignoreHeldA = kb != null && kb.aKey.isPressed;
            if (_ignoreHeldD) _ignoreHeldD = kb != null && kb.dKey.isPressed;

            if (_hasExternalMoveInput)
                return Vector2.ClampMagnitude(_externalMoveInput, 1f);
            if (moveAction == null || moveAction.action == null) return Vector2.zero;

            var move = moveAction.action.ReadValue<Vector2>();
            // Ignore only the lingering page turn, not a new walk command or the gamepad.
            if ((_ignoreHeldA || _ignoreHeldD) && moveAction.action.activeControl?.device == kb)
            {
                if ((_ignoreHeldA && move.x < 0) || (_ignoreHeldD && move.x > 0))
                    move = new Vector2(0, move.y).normalized;
            }
            return Vector2.ClampMagnitude(move, 1f);
        }

        private bool ReadSprintHeld()
        {
            if (_hasExternalSprint)
                return _externalSprintHeld;

            if (sprintAction != null && sprintAction.action != null && sprintAction.action.IsPressed())
                return true;

            var kb = Keyboard.current;
            return kb != null && (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed);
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

        // At a box edge the capsule can report a diagonal contact normal. Check the actual
        // surface just inside the rim; a wall with no walkable top must not count as ground.
        private bool HasWalkableRim(ControllerColliderHit hit)
        {
            if (hit.normal.y <= 0f || hit.point.y > _controller.bounds.min.y + _controller.radius)
                return false;
            Vector3 inset = Vector3.ProjectOnPlane(hit.normal, Vector3.up).normalized * .01f;
            var ray = new Ray(hit.point - inset + Vector3.up * .03f, Vector3.down);
            return hit.collider.Raycast(ray, out var surface, .06f) &&
                Vector3.Angle(surface.normal, Vector3.up) <= _controller.slopeLimit;
        }

        private bool EvaluateGrounded(CollisionFlags flags)
        {
            if (_verticalVelocity > 0.1f)
                return false;

            bool below = (flags & CollisionFlags.Below) != 0;
            if (below && _hadWalkableContactLastMove)
                return true;
            if (!below && _verticalVelocity < groundedStickVelocity)
                return false;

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
