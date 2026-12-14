using System;
using MistAndEcho.Core;
using MistAndEcho.Evidence;
using MistAndEcho.Interaction;
using MistAndEcho.Narrative;
using MistAndEcho.Player;
using UnityEngine;

namespace MistAndEcho.PlayerVisuals
{
    /// <summary>
    /// Connects grounded locomotion, interaction pickups/inspection, memory flash pulses,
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
        private static readonly int MemoryFlashHash = Animator.StringToHash("MemoryFlash");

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
        private float _uiLookupCooldown;

        public Animator AnimatorComponent => animator;
        public bool IsInspecting { get; private set; }

        private void Awake()
        {
            CacheReferences();
            EnsureIKRelay();
        }

        private void OnEnable()
        {
            CacheReferences();
            EnsureIKRelay();

            if (_mover != null)
                _mover.InteractPressed += HandleFallbackInteractPressed;
            if (_sensor != null)
                _sensor.Interacted += HandleSensorInteracted;

            BindMemoryChannel();
        }

        private void OnDisable()
        {
            if (_mover != null)
                _mover.InteractPressed -= HandleFallbackInteractPressed;
            if (_sensor != null)
                _sensor.Interacted -= HandleSensorInteracted;
            if (_memoryChannel != null)
                _memoryChannel.Raised -= TriggerMemoryFlash;
        }

        public void SetInspecting(bool inspecting)
        {
            _manualInspectOverride = inspecting;
            ApplyInspectingFlag();
        }

        public void TriggerInteract()
        {
            if (animator != null && _mover != null && _mover.IsGrounded)
                animator.SetTrigger(InteractHash);
        }

        public void TriggerPickupLow()
        {
            if (animator != null && _mover != null && _mover.IsGrounded)
                animator.SetTrigger(PickupLowHash);
        }

        public void TriggerMemoryFlash()
        {
            if (animator != null)
                animator.SetTrigger(MemoryFlashHash);
        }

        internal void ApplyLookAtIK(int layerIndex)
        {
            if (animator == null || !animator.isHuman || layerIndex != 0)
                return;

            if (_lookWeight <= 0.01f || !_hasSmoothedLookTarget)
            {
                animator.SetLookAtWeight(0f);
                return;
            }

            animator.SetLookAtWeight(_lookWeight, 0.12f, 0.52f, 0.35f, 0.68f);
            animator.SetLookAtPosition(_smoothedLookTarget);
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

            bool shouldLook = !IsInspecting && _mover != null && !_mover.IsInputPaused;
            Vector3 desiredPoint = transform.position + transform.forward * 6f + Vector3.up * 1.48f;
            float desiredWeight = 0f;

            if (shouldLook)
            {
                if (_sensor != null && _sensor.TryGetCurrentTargetWorldPosition(out Vector3 targetPos))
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

        private void HandleSensorInteracted(IInteractable target, Transform targetTransform)
        {
            _lastSensorInteractFrame = Time.frameCount;

            if (animator == null || (_mover != null && !_mover.IsGrounded))
                return;

            bool isLowPickup = target is EvidencePickupInteractable ||
                (targetTransform != null &&
                 targetTransform.position.y < transform.position.y + 0.85f &&
                 !(target is DialogueInteractable) &&
                 !(target is ReadableNoteInteractable));

            if (isLowPickup)
            {
                animator.SetTrigger(PickupLowHash);
                _mover?.ApplyActionSlowdown(0.40f, 0.15f);
            }
            else
            {
                animator.SetTrigger(InteractHash);
                _mover?.ApplyActionSlowdown(0.25f, 0.35f);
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
