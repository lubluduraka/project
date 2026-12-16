using System;
using MistAndEcho.Core;
using MistAndEcho.Evidence;
using MistAndEcho.Interaction;
using MistAndEcho.Narrative;
using MistAndEcho.Player;
using MistAndEcho.Puzzles;
using MistAndEcho.Shore;
using UnityEngine;

namespace MistAndEcho.PlayerVisuals
{
    /// <summary>
    /// Connects grounded locomotion, opening shore wake-up, per-interactable base animations,
    /// Hand IK reaching accurately to the interacted surface point, memory flash pulses,
    /// stationary turn blending, and subtle head Look-At IK to Rye's Humanoid Animator.
    /// </summary>
    [RequireComponent(typeof(ThirdPersonMover))]
    [DisallowMultipleComponent]
    public sealed class PlayerAnimationBridge : MonoBehaviour
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int TurnHash = Animator.StringToHash("Turn");
        private static readonly int IsInspectingHash = Animator.StringToHash("IsInspecting");
        private static readonly int InteractHash = Animator.StringToHash("Interact");
        private static readonly int PickupLowHash = Animator.StringToHash("PickupLow");
        private static readonly int PickupMidHash = Animator.StringToHash("PickupMid");
        private static readonly int ReadNoteHash = Animator.StringToHash("ReadNote");
        private static readonly int TalkListenHash = Animator.StringToHash("TalkListen");
        private static readonly int UnlockDoorHash = Animator.StringToHash("UnlockDoor");
        private static readonly int OperatePuzzleHash = Animator.StringToHash("OperatePuzzle");
        private static readonly int MemoryFlashHash = Animator.StringToHash("MemoryFlash");
        private static readonly int WakeUpShoreHash = Animator.StringToHash("WakeUpShore");
        private static readonly int CancelWakeUpHash = Animator.StringToHash("CancelWakeUp");

        private const float MaxArmReachMeters = 0.72f;

        [SerializeField] private Animator animator;

        private ThirdPersonMover _mover;
        private InteractionSensor _sensor;
        private MemoryFlashController _memoryFlash;
        private VoidEventChannelSO _memoryChannel;
        private EvidenceViewerUI _evidenceViewer;
        private NoteReaderUI _noteReader;

        private bool _manualInspectOverride;
        private int _lastSensorInteractFrame = -1;
        private float _lookWeight;
        private Vector3 _smoothedLookTarget;
        private bool _hasSmoothedLookTarget;
        private float _dialogueLookTimer;
        private Vector3 _dialogueLookTarget;
        private float _uiLookupCooldown;

        // Hand IK contact window state
        private bool _handIKActive;
        private bool _handIKUseBothHands;
        private Vector3 _handIKWorldTarget;
        private float _handIKTimer;
        private float _handIKDuration = 1.1f;
        private float _handIKRampInEnd = 0.25f;
        private float _handIKHoldEnd = 0.58f;
        private float _handIKRampOutEnd = 0.85f;
        private float _currentRightHandWeight;
        private float _currentLeftHandWeight;

        public Animator AnimatorComponent => animator;
        public bool IsInspecting { get; private set; }
        public bool IsWakingUp { get; private set; }
        public float ActiveHandIKWeight => Mathf.Max(_currentRightHandWeight, _currentLeftHandWeight);
        public Vector3 ActiveHandIKTarget => _handIKWorldTarget;
        public string LastTriggeredInteractionState { get; private set; }

        private void Awake()
        {
            CacheReferences();
            EnsureIKRelay();
            BindGrip();
        }

        private void OnEnable()
        {
            CacheReferences();
            EnsureIKRelay();

            if (_mover != null)
                _mover.InteractPressed += HandleFallbackInteractPressed;
            if (_sensor != null)
            {
                _sensor.InteractedWithPoint += HandleSensorInteractedWithPoint;
                _sensor.ReachCancelled += CancelReach;
            }

            BindMemoryChannel();
        }

        private void OnDisable()
        {
            if (_mover != null)
                _mover.InteractPressed -= HandleFallbackInteractPressed;
            if (_sensor != null)
            {
                _sensor.InteractedWithPoint -= HandleSensorInteractedWithPoint;
                _sensor.ReachCancelled -= CancelReach;
            }
            if (_memoryChannel != null)
                _memoryChannel.Raised -= TriggerMemoryFlash;
        }

        public void SetInspecting(bool inspecting)
        {
            _manualInspectOverride = inspecting;
            ApplyInspectingFlag();
        }

        public void StartWakeUpShore()
        {
            CacheReferences();
            EnsureIKRelay();
            if (animator == null)
                return;

            _handIKActive = false;
            _currentRightHandWeight = 0f;
            _currentLeftHandWeight = 0f;
            IsWakingUp = true;
            LastTriggeredInteractionState = "WakeUpShore";
            animator.ResetTrigger(CancelWakeUpHash);
            animator.ResetTrigger(WakeUpShoreHash);
            animator.Play("WakeUpShore", 0, 0f);
            animator.Update(0f);
        }

        public void CancelWakeUpShore()
        {
            if (!IsWakingUp)
                return;

            IsWakingUp = false;
            if (animator != null)
            {
                animator.ResetTrigger(WakeUpShoreHash);
                animator.SetTrigger(CancelWakeUpHash);
            }
        }

        public void TriggerInteract(Vector3? contactPoint = null)
        {
            if (animator == null || (_mover != null && !_mover.IsGrounded))
                return;

            LastTriggeredInteractionState = "Interact";
            animator.SetTrigger(InteractHash);
            if (contactPoint.HasValue)
                BeginHandIK(contactPoint.Value, false, 1.05f, 0.22f, 0.58f, 0.85f);
        }

        public void TriggerPickupLow(Vector3? contactPoint = null)
        {
            if (animator == null || (_mover != null && !_mover.IsGrounded))
                return;

            LastTriggeredInteractionState = "PickupLow";
            animator.SetTrigger(PickupLowHash);
            if (contactPoint.HasValue)
                BeginHandIK(contactPoint.Value, false, 1.15f, 0.24f, 0.56f, 0.82f);
        }

        public void TriggerPickupMid(Vector3? contactPoint = null)
        {
            if (animator == null || (_mover != null && !_mover.IsGrounded))
                return;

            LastTriggeredInteractionState = "PickupMid";
            animator.SetTrigger(PickupMidHash);
            if (contactPoint.HasValue)
                BeginHandIK(contactPoint.Value, false, 1.10f, 0.20f, 0.56f, 0.84f);
        }

        public void TriggerReadNote(Vector3? contactPoint = null)
        {
            if (animator == null || (_mover != null && !_mover.IsGrounded))
                return;

            LastTriggeredInteractionState = "ReadNote";
            animator.SetTrigger(ReadNoteHash);
            if (contactPoint.HasValue)
                BeginHandIK(contactPoint.Value, false, 1.05f, 0.16f, 0.44f, 0.72f);
        }

        public void TriggerTalkListen()
        {
            if (animator == null || (_mover != null && !_mover.IsGrounded))
                return;

            _handIKActive = false;
            LastTriggeredInteractionState = "TalkListen";
            animator.SetTrigger(TalkListenHash);
        }

        public void TriggerUnlockDoor(Vector3? contactPoint = null)
        {
            if (animator == null || (_mover != null && !_mover.IsGrounded))
                return;

            LastTriggeredInteractionState = "UnlockDoor";
            animator.SetTrigger(UnlockDoorHash);
            if (contactPoint.HasValue)
                BeginHandIK(contactPoint.Value, false, 1.30f, 0.18f, 0.68f, 0.88f);
        }

        public void TriggerOperatePuzzle(Vector3? contactPoint = null)
        {
            if (animator == null || (_mover != null && !_mover.IsGrounded))
                return;

            LastTriggeredInteractionState = "OperatePuzzle";
            animator.SetTrigger(OperatePuzzleHash);
            if (contactPoint.HasValue)
                BeginHandIK(contactPoint.Value, true, 1.50f, 0.18f, 0.72f, 0.90f);
        }

        public void TriggerMemoryFlash()
        {
            if (animator != null)
            {
                _handIKActive = false;
                LastTriggeredInteractionState = "MemoryFlash";
                animator.SetTrigger(MemoryFlashHash);
            }
        }

        internal void ApplyLookAtIK(int layerIndex)
        {
            if (animator == null || !animator.isHuman || layerIndex != 0)
                return;

            if (IsWakingUp || _lookWeight <= 0.01f || !_hasSmoothedLookTarget)
            {
                animator.SetLookAtWeight(0f);
            }
            else
            {
                animator.SetLookAtWeight(_lookWeight, 0.12f, 0.52f, 0.35f, 0.68f);
                animator.SetLookAtPosition(_smoothedLookTarget);
            }

            ApplyHandIKWeights();
        }

        private void ApplyHandIKWeights()
        {
            if (IsWakingUp || !_handIKActive)
            {
                ZeroHandIK();
                return;
            }

            float u = _handIKDuration > 0.01f ? Mathf.Clamp01(_handIKTimer / _handIKDuration) : 1f;
            float w = EvaluateBellCurveWeight(u, _handIKRampInEnd, _handIKHoldEnd, _handIKRampOutEnd);

            // Fade IK gracefully if Rye begins moving away mid-reach.
            if (_mover != null && _mover.CurrentHorizontalSpeed > 0.85f)
                w *= Mathf.InverseLerp(2.2f, 0.85f, _mover.CurrentHorizontalSpeed);

            if (w <= 0.005f)
            {
                ZeroHandIK();
                return;
            }

            Transform rightShoulder = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            Vector3 rightOrigin = rightShoulder != null
                ? rightShoulder.position
                : transform.position + Vector3.up * 1.36f + transform.right * 0.16f;

            Vector3 rightTargetRaw = _handIKUseBothHands
                ? _handIKWorldTarget + transform.right * 0.08f
                : _handIKWorldTarget;
            // IK controls the wrist, not the fingertips. Leave space for the palm.
            Vector3 rightTarget = ClampToAnatomicalReach(rightOrigin,
                Vector3.MoveTowards(rightTargetRaw, rightOrigin, 0.078f));

            animator.SetIKPositionWeight(AvatarIKGoal.RightHand, w);
            animator.SetIKPosition(AvatarIKGoal.RightHand, rightTarget);

            Vector3 rightElbowHint = Vector3.Lerp(rightOrigin, rightTarget, 0.5f)
                                     + transform.right * 0.22f
                                     - transform.forward * 0.14f
                                     - Vector3.up * 0.12f;
            animator.SetIKHintPositionWeight(AvatarIKHint.RightElbow, w * 0.72f);
            animator.SetIKHintPosition(AvatarIKHint.RightElbow, rightElbowHint);
            _currentRightHandWeight = w;

            if (_handIKUseBothHands)
            {
                Transform leftShoulder = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                Vector3 leftOrigin = leftShoulder != null
                    ? leftShoulder.position
                    : transform.position + Vector3.up * 1.36f - transform.right * 0.16f;

                Vector3 leftTarget = ClampToAnatomicalReach(leftOrigin, Vector3.MoveTowards(_handIKWorldTarget - transform.right * 0.08f, leftOrigin, 0.078f));
                animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, w);
                animator.SetIKPosition(AvatarIKGoal.LeftHand, leftTarget);

                Vector3 leftElbowHint = Vector3.Lerp(leftOrigin, leftTarget, 0.5f)
                                        - transform.right * 0.22f
                                        - transform.forward * 0.14f
                                        - Vector3.up * 0.12f;
                animator.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, w * 0.72f);
                animator.SetIKHintPosition(AvatarIKHint.LeftElbow, leftElbowHint);
                _currentLeftHandWeight = w;
            }
            else
            {
                animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, 0f);
                animator.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, 0f);
                _currentLeftHandWeight = 0f;
            }
        }

        private void ZeroHandIK()
        {
            animator.SetIKPositionWeight(AvatarIKGoal.RightHand, 0f);
            animator.SetIKHintPositionWeight(AvatarIKHint.RightElbow, 0f);
            animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, 0f);
            animator.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, 0f);
            _currentRightHandWeight = 0f;
            _currentLeftHandWeight = 0f;
        }

        // Humanoid imports only the mapped arm and wrist. Drive the extra phalanges
        // after retargeting, so the fingers close with the actual IK contact window.
        private readonly Transform[] _joints = new Transform[30];
        private readonly Quaternion[] _rest = new Quaternion[30];
        private readonly Quaternion[] _closed = new Quaternion[30];

        private void BindGrip()
        {
            if (!animator || !animator.isHuman) return;
            for (int hand = 0; hand < 2; ++hand)
            {
                string side = hand == 0 ? "Right" : "Left";
                var wrist = animator.GetBoneTransform(hand == 0 ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
                for (int finger = 0; finger < 5; ++finger)
                {
                    var joint = wrist;
                    for (int j = 0; j < 3 && joint; ++j)
                    {
                        joint = joint.Find($"Grip_{side}_{finger}_{j}");
                        if (!joint) break;
                        int index = hand * 15 + finger * 3 + j;
                        float curl = finger == 4 ? (j == 1 ? 13f : 9f)
                            : (j == 0 ? 19f : j == 1 ? 30f : 15f) * (1f + .045f * finger);
                        _joints[index] = joint;
                        _rest[index] = joint.localRotation;
                        _closed[index] = joint.localRotation * Quaternion.AngleAxis(-curl, Vector3.right);
                    }
                }
            }
        }

        private void LateUpdate()
        {
            if (!animator || !_joints[0]) return;
            float relaxed = Mathf.Lerp(.05f, .4f, Mathf.InverseLerp(1.5f, 3.6f, _mover ? _mover.CurrentHorizontalSpeed : 0f));
            float close = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.16f, .36f, _handIKTimer));
            float right = Mathf.Lerp(relaxed, .96f, close * _currentRightHandWeight);
            float left = Mathf.Lerp(relaxed, .96f, close * _currentLeftHandWeight);
            for (int i = 0; i < _joints.Length; ++i)
                if (_joints[i]) _joints[i].localRotation = Quaternion.Slerp(_rest[i], _closed[i], i < 15 ? right : left);
        }

        private void Update()
        {
            if (animator == null)
                return;

            if (_memoryChannel == null)
                BindMemoryChannel();

            float dt = Time.deltaTime;
            float speed = _mover != null ? _mover.CurrentHorizontalSpeed : 0f;
            float turn = _mover != null ? Mathf.Clamp(_mover.SignedTurnRate / 180f, -1f, 1f) : 0f;

            animator.SetFloat(SpeedHash, speed, 0.14f, dt);
            animator.SetFloat(TurnHash, turn, 0.14f, dt);

            if (_handIKActive)
            {
                _handIKTimer += dt;
                if (_handIKTimer >= _handIKDuration)
                    _handIKActive = false;
            }

            if (_dialogueLookTimer > 0f)
                _dialogueLookTimer = Mathf.Max(0f, _dialogueLookTimer - dt);

            if (IsWakingUp)
            {
                var st = animator.GetCurrentAnimatorStateInfo(0);
                var nextSt = animator.GetNextAnimatorStateInfo(0);
                if (st.IsName("Locomotion") && !animator.IsInTransition(0) && !nextSt.IsName("WakeUpShore"))
                    IsWakingUp = false;
            }

            ApplyInspectingFlag();
            UpdateLookAtTarget(dt);
        }

        private void ApplyInspectingFlag()
        {
            if ((_evidenceViewer == null || _noteReader == null) && _uiLookupCooldown <= 0f)
            {
                if (_evidenceViewer == null)
                    _evidenceViewer = FindAnyObjectByType<EvidenceViewerUI>();
                if (_noteReader == null)
                    _noteReader = FindAnyObjectByType<NoteReaderUI>();
                _uiLookupCooldown = 0.5f;
            }
            else if (_uiLookupCooldown > 0f)
            {
                _uiLookupCooldown -= Time.unscaledDeltaTime;
            }

            bool uiInspecting = (_evidenceViewer != null && _evidenceViewer.IsOpen) ||
                                (_noteReader != null && _noteReader.IsOpen);

            IsInspecting = _manualInspectOverride || uiInspecting;
            if (animator != null)
                animator.SetBool(IsInspectingHash, IsInspecting);
        }

        private void UpdateLookAtTarget(float dt)
        {
            if (dt <= 0f)
                return;

            bool shouldLook = !IsWakingUp && !IsInspecting && _mover != null && (!_mover.IsInputPaused || _dialogueLookTimer > 0f);
            Vector3 desiredPoint = transform.position + transform.forward * 6f + Vector3.up * 1.48f;
            float desiredWeight = 0f;

            if (shouldLook)
            {
                if (_dialogueLookTimer > 0f)
                {
                    desiredPoint = _dialogueLookTarget;
                    desiredWeight = 0.72f;
                }
                else if (_sensor != null && _sensor.TryGetCurrentTargetWorldPosition(out Vector3 targetPos))
                {
                    Vector3 toTarget = targetPos - (transform.position + Vector3.up * 1.4f);
                    Vector3 flat = new Vector3(toTarget.x, 0f, toTarget.z);
                    if (flat.sqrMagnitude > 0.01f && Vector3.Angle(transform.forward, flat) <= 75f)
                    {
                        desiredPoint = targetPos;
                        desiredWeight = 0.58f;
                    }
                }
                else if (Camera.main != null)
                {
                    Vector3 camFwd = Camera.main.transform.forward;
                    Vector3 camFlat = new Vector3(camFwd.x, 0f, camFwd.z);
                    if (camFlat.sqrMagnitude > 0.001f && Vector3.Angle(transform.forward, camFlat) <= 55f)
                    {
                        desiredPoint = transform.position + Vector3.up * 1.50f + camFwd.normalized * 6f;
                        desiredWeight = _mover.IsSprinting ? 0.16f : 0.34f;
                    }
                }
            }

            _lookWeight = Mathf.MoveTowards(_lookWeight, desiredWeight, dt * 2.4f);
            if (!_hasSmoothedLookTarget)
            {
                _smoothedLookTarget = desiredPoint;
                _hasSmoothedLookTarget = true;
            }
            else
            {
                _smoothedLookTarget = Vector3.Lerp(_smoothedLookTarget, desiredPoint, 1f - Mathf.Exp(-7f * dt));
            }
        }

        private void HandleSensorInteractedWithPoint(IInteractable target, Transform targetTransform, Vector3 contactPoint)
        {
            _lastSensorInteractFrame = Time.frameCount;

            if (animator == null || (_mover != null && !_mover.IsGrounded) || IsWakingUp)
                return;

            if (target is EvidencePickupInteractable)
            {
                float relY = contactPoint.y - transform.position.y;
                if (relY < 0.72f)
                {
                    TriggerPickupLow(contactPoint);
                    _mover?.ApplyActionSlowdown(0.42f, 0.12f);
                }
                else
                {
                    TriggerPickupMid(contactPoint);
                    _mover?.ApplyActionSlowdown(0.32f, 0.20f);
                }
                return;
            }

            if (target is ReadableNoteInteractable)
            {
                TriggerReadNote(contactPoint);
                _mover?.ApplyActionSlowdown(0.28f, 0.25f);
                return;
            }

            if (target is DialogueInteractable)
            {
                if (targetTransform != null)
                {
                    _dialogueLookTarget = targetTransform.position + Vector3.up * 1.56f;
                    _dialogueLookTimer = 2.0f;
                }
                TriggerTalkListen();
                _mover?.ApplyActionSlowdown(0.25f, 0.35f);
                return;
            }

            if (target is KeyLockInteractable || target is ShoreGateDemo)
            {
                TriggerUnlockDoor(contactPoint);
                _mover?.ApplyActionSlowdown(0.35f, 0.20f);
                return;
            }

            if (target is CipherBoxPuzzle box)
            {
                if (box.GetComponentInChildren<ChestKeyReveal>())
                    TriggerOperatePuzzle();
                else
                    TriggerOperatePuzzle(contactPoint);
                _mover?.ApplyActionSlowdown(0.38f, 0.15f);
                return;
            }

            // Fallback (including EndingManager and low generic pickups)
            bool isLow = targetTransform != null && targetTransform.position.y < transform.position.y + 0.65f;
            if (isLow)
            {
                TriggerPickupLow(contactPoint);
                _mover?.ApplyActionSlowdown(0.40f, 0.15f);
            }
            else
            {
                TriggerInteract(contactPoint);
                _mover?.ApplyActionSlowdown(0.25f, 0.30f);
            }
        }

        private void HandleFallbackInteractPressed()
        {
            if (Time.frameCount == _lastSensorInteractFrame)
                return;

            if (_sensor != null && _sensor.CurrentTarget != null)
                return;

            TriggerInteract();
        }

        private void CancelReach()
        {
            _handIKActive = false;
            _currentLeftHandWeight = _currentRightHandWeight = 0f;
        }

        private void BeginHandIK(
            Vector3 worldTarget,
            bool bothHands,
            float duration,
            float rampInEnd,
            float holdEnd,
            float rampOutEnd)
        {
            _handIKWorldTarget = worldTarget;
            _handIKUseBothHands = bothHands;
            _handIKTimer = 0f;
            _handIKDuration = Mathf.Max(0.25f, duration);
            _handIKRampInEnd = Mathf.Clamp(rampInEnd, 0.05f, 0.45f);
            _handIKHoldEnd = Mathf.Clamp(holdEnd, _handIKRampInEnd, 0.85f);
            _handIKRampOutEnd = Mathf.Clamp(rampOutEnd, _handIKHoldEnd, 0.99f);
            _handIKActive = true;
        }

        private static float EvaluateBellCurveWeight(float u, float rampInEnd, float holdEnd, float rampOutEnd)
        {
            if (u <= 0f || u >= rampOutEnd)
                return 0f;
            if (u < rampInEnd)
                return Mathf.SmoothStep(0f, 1f, u / rampInEnd);
            if (u <= holdEnd)
                return 1f;
            return Mathf.SmoothStep(1f, 0f, (u - holdEnd) / Mathf.Max(0.01f, rampOutEnd - holdEnd));
        }

        private static Vector3 ClampToAnatomicalReach(Vector3 shoulderOrigin, Vector3 desiredTarget)
        {
            Vector3 offset = desiredTarget - shoulderOrigin;
            float dist = offset.magnitude;
            if (dist <= MaxArmReachMeters || dist < 0.0001f)
                return desiredTarget;

            return shoulderOrigin + (offset / dist) * MaxArmReachMeters;
        }

        private void BindMemoryChannel()
        {
            if (_memoryFlash == null)
                _memoryFlash = GetComponent<MemoryFlashController>();

            VoidEventChannelSO next = _memoryFlash != null ? _memoryFlash.onMemoryFlashTriggered : null;
            if (next == _memoryChannel)
                return;

            if (_memoryChannel != null)
                _memoryChannel.Raised -= TriggerMemoryFlash;

            _memoryChannel = next;
            if (_memoryChannel != null)
                _memoryChannel.Raised += TriggerMemoryFlash;
        }

        private void CacheReferences()
        {
            if (_mover == null)
                _mover = GetComponent<ThirdPersonMover>();
            if (_sensor == null)
                _sensor = GetComponent<InteractionSensor>();
            if (_memoryFlash == null)
                _memoryFlash = GetComponent<MemoryFlashController>();
            if (animator == null)
                animator = GetComponentInChildren<Animator>(true);
        }

        private void EnsureIKRelay()
        {
            if (animator == null)
                return;

            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            RyeLookIKRelay relay = animator.GetComponent<RyeLookIKRelay>();
            if (relay == null)
                relay = animator.gameObject.AddComponent<RyeLookIKRelay>();
            relay.Initialize(this);
        }
    }

    [DisallowMultipleComponent]
    public sealed class RyeLookIKRelay : MonoBehaviour
    {
        private PlayerAnimationBridge _bridge;

        public void Initialize(PlayerAnimationBridge bridge)
        {
            _bridge = bridge;
        }

        private void OnAnimatorIK(int layerIndex)
        {
            if (_bridge != null)
                _bridge.ApplyLookAtIK(layerIndex);
        }
    }
}
