using System;
using System.Collections.Generic;
using MistAndEcho.Core;
using MistAndEcho.Narrative;
using MistAndEcho.Player;
using UnityEngine;

namespace MistAndEcho.Interaction
{
    /// <summary>
    /// Detects the best <see cref="IInteractable"/> in front of the player using a hybrid
    /// forward sphere-cast and proximity overlap sphere with angle and line-of-sight checks.
    /// Listens to <see cref="ThirdPersonMover.InteractPressed"/> and publishes prompt state
    /// via <see cref="InteractionPromptEventChannelSO"/>.
    /// </summary>
    public sealed class InteractionSensor : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private ThirdPersonMover playerMover;
        [SerializeField] private Transform sensorOrigin;
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private BoolEventChannelSO onUIOverlayToggled;
        [SerializeField] private InteractionPromptEventChannelSO onPromptChanged;

        [Header("Detection")]
        [SerializeField, Min(0.3f)] private float interactionRange = 2.6f;
        [SerializeField, Min(0.05f)] private float sphereCastRadius = 0.45f;
        [SerializeField, Range(5f, 180f)] private float maxViewAngle = 80f;
        [SerializeField] private float originHeightOffset = 1.15f;
        [SerializeField] private LayerMask interactableLayers = ~0;
        [SerializeField] private LayerMask occlusionLayers = ~((1 << 2) | (1 << 5));
        [SerializeField] private bool checkLineOfSight = true;

        [Header("Prompt")]
        [SerializeField] private string keyPromptLabel = "E";

        private readonly RaycastHit[] _sphereHits = new RaycastHit[16];
        private readonly Collider[] _overlapHits = new Collider[24];
        private readonly RaycastHit[] _losHits = new RaycastHit[12];
        private readonly HashSet<Collider> _seenColliders = new HashSet<Collider>();
        private readonly HashSet<IInteractable> _directRayHits = new HashSet<IInteractable>();

        private IInteractable _currentTarget;
        private InteractionPromptState _publishedState = InteractionPromptState.Hidden;
        private bool _isOverlayOpen;
        private int _overlayClosedFrame = -1;

        public event Action<InteractionPromptState> PromptStateChanged;
        public event Action<IInteractable, Transform> Interacted;
        public event Action<IInteractable, Transform, Vector3> InteractedWithPoint;

        public IInteractable CurrentTarget => IsAlive(_currentTarget) ? _currentTarget : null;
        public InteractionPromptState CurrentPromptState => _publishedState;
        public Vector3 LastInteractionContactPoint { get; private set; }
        public bool IsPausedByOverlay => _isOverlayOpen;
        public float InteractionRange => interactionRange;

        private void Awake()
        {
            if (playerMover == null)
                playerMover = GetComponent<ThirdPersonMover>();

            ResolveCameraIfNeeded();
        }

        private void OnEnable()
        {
            if (playerMover == null)
                playerMover = GetComponent<ThirdPersonMover>();

            if (playerMover != null)
                playerMover.InteractPressed += HandleInteractPressed;

            if (onUIOverlayToggled != null)
            {
                onUIOverlayToggled.Raised += HandleUIOverlayToggled;
                if (UIOverlayGate.IsLocked(onUIOverlayToggled))
                {
                    _isOverlayOpen = true;
                    ClearTargetAndPublishHidden();
                }
            }
        }

        private void OnDisable()
        {
            if (playerMover != null)
                playerMover.InteractPressed -= HandleInteractPressed;

            if (onUIOverlayToggled != null)
                onUIOverlayToggled.Raised -= HandleUIOverlayToggled;

            ClearTargetAndPublishHidden();
        }

        private void Update()
        {
            RefreshTargetNow();
        }

        public void RefreshTargetNow()
        {
            if (_isOverlayOpen)
            {
                ClearTargetAndPublishHidden();
                return;
            }

            ResolveCameraIfNeeded();
            IInteractable best = FindBestInteractable();
            _currentTarget = best;

            if (IsAlive(best) && best.CanInteract())
            {
                string prompt = best.GetPromptText() ?? string.Empty;
                string key = string.IsNullOrWhiteSpace(keyPromptLabel) ? "E" : keyPromptLabel;
                PublishState(new InteractionPromptState(true, key, prompt, best));
            }
            else
            {
                _currentTarget = null;
                PublishState(InteractionPromptState.Hidden);
            }
        }

        public bool TryInteract()
        {
            if (_isOverlayOpen)
                return false;

            if (!IsAlive(_currentTarget) || !_currentTarget.CanInteract())
            {
                RefreshTargetNow();
                if (!IsAlive(_currentTarget) || !_currentTarget.CanInteract())
                    return false;
            }

            IInteractable target = _currentTarget;
            Transform targetTransform = target is Component comp ? comp.transform : null;
            Vector3 contactPoint = ComputeHandContactPoint(target, targetTransform);
            LastInteractionContactPoint = contactPoint;

            if (playerMover != null && targetTransform != null)
                playerMover.FaceTowards(contactPoint, 0.25f);

            Interacted?.Invoke(target, targetTransform);
            InteractedWithPoint?.Invoke(target, targetTransform, contactPoint);

            ResolveCameraIfNeeded();
            var context = new PlayerContext(gameObject, cameraTransform, this, playerMover);
            target.Interact(context);

            // Re-evaluate immediately in case the target opened an overlay or became non-interactable.
            RefreshTargetNow();
            return true;
        }

        public void SetPlayerMover(ThirdPersonMover mover)
        {
            bool shouldRebind = Application.isPlaying && isActiveAndEnabled;
            if (shouldRebind && playerMover != null)
                playerMover.InteractPressed -= HandleInteractPressed;

            playerMover = mover;

            if (shouldRebind && playerMover != null)
                playerMover.InteractPressed += HandleInteractPressed;
        }

        public void SetCameraTransform(Transform targetCamera)
        {
            cameraTransform = targetCamera;
        }

        public void SetSensorOrigin(Transform origin)
        {
            sensorOrigin = origin;
        }

        public void SetDetectionParameters(
            float range,
            float castRadius = 0.45f,
            float viewAngle = 80f,
            bool requireLineOfSight = true)
        {
            interactionRange = Mathf.Max(0.3f, range);
            sphereCastRadius = Mathf.Max(0.05f, castRadius);
            maxViewAngle = Mathf.Clamp(viewAngle, 5f, 180f);
            checkLineOfSight = requireLineOfSight;
        }

        public void ConfigureChannels(
            BoolEventChannelSO overlayChannel,
            InteractionPromptEventChannelSO promptChannel)
        {
            bool shouldRebind = Application.isPlaying && isActiveAndEnabled;
            if (shouldRebind && onUIOverlayToggled != null)
                onUIOverlayToggled.Raised -= HandleUIOverlayToggled;

            onUIOverlayToggled = overlayChannel;
            onPromptChanged = promptChannel;

            if (shouldRebind && onUIOverlayToggled != null)
            {
                onUIOverlayToggled.Raised += HandleUIOverlayToggled;
                _isOverlayOpen = UIOverlayGate.IsLocked(onUIOverlayToggled);
                if (_isOverlayOpen)
                    ClearTargetAndPublishHidden();
            }
        }

        public bool TryGetCurrentTargetWorldPosition(out Vector3 worldPos)
        {
            if (IsAlive(_currentTarget) && _currentTarget is Component comp && comp != null)
            {
                worldPos = ComputeHandContactPoint(_currentTarget, comp.transform);
                return true;
            }

            worldPos = Vector3.zero;
            return false;
        }

        public Vector3 ComputeHandContactPoint(IInteractable target, Transform targetTransform)
        {
            Vector3 shoulderRef = transform.position + Vector3.up * 1.28f + transform.right * 0.16f;
            if (targetTransform == null)
                return transform.position + transform.forward * 0.55f + Vector3.up * 1.0f;

            Collider[] colliders = targetTransform.GetComponentsInChildren<Collider>(false);
            Vector3 bestPoint = targetTransform.position + Vector3.up * 0.85f;
            float bestDistSqr = float.PositiveInfinity;
            Collider bestCollider = null;

            for (int i = 0; i < colliders.Length; i++)
            {
                Collider col = colliders[i];
                if (col == null || !col.enabled || col.transform.IsChildOf(transform))
                    continue;

                Vector3 pt = SafeClosestPoint(col, shoulderRef);
                float distSqr = (pt - shoulderRef).sqrMagnitude;
                if (distSqr < bestDistSqr)
                {
                    bestDistSqr = distSqr;
                    bestPoint = pt;
                    bestCollider = col;
                }
            }

            // Clamp large structural colliders (e.g. gate leaves/doors) to comfortable lock/latch reach height.
            if (bestCollider != null && bestCollider.bounds.size.y > 1.35f)
            {
                float minY = transform.position.y + 0.88f;
                float maxY = transform.position.y + 1.25f;
                bestPoint.y = Mathf.Clamp(bestPoint.y, minY, maxY);
            }

            return bestPoint;
        }

        private IInteractable FindBestInteractable()
        {
            _seenColliders.Clear();
            _directRayHits.Clear();

            Vector3 origin = GetOriginPosition();
            Vector3 aimDirection = GetAimDirection();
            Vector3 playerForward = transform.forward;
            float cosMaxAngle = Mathf.Cos(maxViewAngle * Mathf.Deg2Rad);

            // 1. Forward SphereCast along aim direction so targeted objects directly ahead get priority.
            int sphereHitCount = Physics.SphereCastNonAlloc(
                origin,
                sphereCastRadius,
                aimDirection,
                _sphereHits,
                interactionRange,
                interactableLayers,
                QueryTriggerInteraction.Collide);

            IInteractable bestTarget = null;
            float bestScore = float.PositiveInfinity;

            for (int i = 0; i < sphereHitCount; i++)
            {
                Collider col = _sphereHits[i].collider;
                if (TryExtractInteractable(col, out IInteractable candidate, out Transform interactableRoot))
                    _directRayHits.Add(candidate);
            }

            // 2. OverlapSphere catches nearby waist/ground interactables even when camera looks slightly past them.
            int overlapCount = Physics.OverlapSphereNonAlloc(
                origin,
                interactionRange,
                _overlapHits,
                interactableLayers,
                QueryTriggerInteraction.Collide);

            for (int i = 0; i < sphereHitCount; i++)
            {
                EvaluateCollider(
                    _sphereHits[i].collider,
                    origin,
                    aimDirection,
                    playerForward,
                    cosMaxAngle,
                    ref bestTarget,
                    ref bestScore);
            }

            for (int i = 0; i < overlapCount; i++)
            {
                EvaluateCollider(
                    _overlapHits[i],
                    origin,
                    aimDirection,
                    playerForward,
                    cosMaxAngle,
                    ref bestTarget,
                    ref bestScore);
            }

            return bestTarget;
        }

        private void EvaluateCollider(
            Collider col,
            Vector3 origin,
            Vector3 aimDirection,
            Vector3 playerForward,
            float cosMaxAngle,
            ref IInteractable bestTarget,
            ref float bestScore)
        {
            if (col == null || !_seenColliders.Add(col))
                return;

            if (!TryExtractInteractable(col, out IInteractable candidate, out Transform interactableRoot))
                return;

            if (!candidate.CanInteract())
                return;

            Vector3 closestPoint = SafeClosestPoint(col, origin);
            Vector3 toTarget = closestPoint - origin;
            float distance = toTarget.magnitude;

            if (distance > interactionRange)
                return;

            float bestAlignment = 1f;
            if (distance > 0.001f)
            {
                Vector3 dir = toTarget / distance;
                float dotAim = Vector3.Dot(aimDirection, dir);
                float dotForward = Vector3.Dot(playerForward, dir);
                bestAlignment = Mathf.Max(dotAim, dotForward);

                bool isVeryClose = distance <= sphereCastRadius * 1.5f;
                if (!isVeryClose && bestAlignment < cosMaxAngle)
                    return;
            }

            if (checkLineOfSight && !HasLineOfSight(origin, col, interactableRoot, closestPoint))
                return;

            float directBonus = _directRayHits.Contains(candidate) ? -0.35f : 0f;
            float score = distance - 0.85f * bestAlignment + directBonus;

            if (score < bestScore)
            {
                bestScore = score;
                bestTarget = candidate;
            }
        }

        private bool TryExtractInteractable(
            Collider col,
            out IInteractable interactable,
            out Transform interactableRoot)
        {
            interactable = null;
            interactableRoot = null;

            if (col == null || col.transform.IsChildOf(transform))
                return false;

            interactable = col.GetComponent<IInteractable>();
            if (interactable == null)
                interactable = col.GetComponentInParent<IInteractable>();

            if (!IsAlive(interactable))
                return false;

            if (interactable is Behaviour behaviour)
            {
                if (!behaviour.isActiveAndEnabled)
                    return false;
                interactableRoot = behaviour.transform;
            }
            else if (interactable is Component comp)
            {
                interactableRoot = comp.transform;
            }
            else
            {
                interactableRoot = col.transform;
            }

            return true;
        }

        private bool HasLineOfSight(
            Vector3 origin,
            Collider targetCollider,
            Transform interactableRoot,
            Vector3 closestPoint)
        {
            Vector3 boundsCenter = targetCollider.bounds.center;
            if (IsRayClear(origin, boundsCenter, targetCollider, interactableRoot))
                return true;

            if ((closestPoint - boundsCenter).sqrMagnitude > 0.0004f &&
                IsRayClear(origin, closestPoint, targetCollider, interactableRoot))
            {
                return true;
            }

            return false;
        }

        private bool IsRayClear(
            Vector3 origin,
            Vector3 targetPoint,
            Collider targetCollider,
            Transform interactableRoot)
        {
            Vector3 delta = targetPoint - origin;
            float dist = delta.magnitude;
            if (dist <= 0.05f)
                return true;

            int hitCount = Physics.RaycastNonAlloc(
                origin,
                delta / dist,
                _losHits,
                dist,
                occlusionLayers,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = _losHits[i];
                if (hit.collider == null)
                    continue;

                if (hit.collider == targetCollider)
                    continue;

                if (hit.transform.IsChildOf(transform))
                    continue;

                if (interactableRoot != null && hit.transform.IsChildOf(interactableRoot))
                    continue;

                if (hit.distance < dist - 0.08f)
                    return false;
            }

            return true;
        }

        private void HandleInteractPressed()
        {
            // Prevent same-frame re-trigger when an overlay (Dialogue/Note) closed on the same E press.
            if (Time.frameCount == _overlayClosedFrame)
                return;

            TryInteract();
        }

        private void HandleUIOverlayToggled(bool isOverlayOpen)
        {
            bool wasOpen = _isOverlayOpen;
            _isOverlayOpen = isOverlayOpen;

            if (isOverlayOpen)
            {
                ClearTargetAndPublishHidden();
            }
            else if (wasOpen)
            {
                _overlayClosedFrame = Time.frameCount;
                RefreshTargetNow();
            }
        }

        private void ClearTargetAndPublishHidden()
        {
            _currentTarget = null;
            PublishState(InteractionPromptState.Hidden);
        }

        private void PublishState(InteractionPromptState nextState)
        {
            if (nextState == _publishedState)
                return;

            _publishedState = nextState;
            PromptStateChanged?.Invoke(nextState);
            if (onPromptChanged != null)
                onPromptChanged.Raise(nextState);
        }

        private Vector3 GetOriginPosition()
        {
            return sensorOrigin != null
                ? sensorOrigin.position
                : transform.position + Vector3.up * originHeightOffset;
        }

        private Vector3 GetAimDirection()
        {
            if (cameraTransform != null && cameraTransform.forward.sqrMagnitude > 0.0001f)
                return cameraTransform.forward.normalized;

            return transform.forward.sqrMagnitude > 0.0001f ? transform.forward.normalized : Vector3.forward;
        }

        private void ResolveCameraIfNeeded()
        {
            if (cameraTransform != null)
                return;

            if (playerMover != null && playerMover.CameraTransform != null)
                cameraTransform = playerMover.CameraTransform;
            else if (Camera.main != null)
                cameraTransform = Camera.main.transform;
        }

        private static Vector3 SafeClosestPoint(Collider col, Vector3 point)
        {
            if (col is BoxCollider ||
                col is SphereCollider ||
                col is CapsuleCollider ||
                (col is MeshCollider meshCol && meshCol.convex))
            {
                return col.ClosestPoint(point);
            }

            return col.bounds.ClosestPoint(point);
        }

        private static bool IsAlive(IInteractable interactable)
        {
            if (interactable == null)
                return false;

            if (interactable is UnityEngine.Object unityObj)
                return unityObj != null;

            return true;
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 origin = GetOriginPosition();
            Gizmos.color = Palette.AccentMemory;
            Gizmos.DrawWireSphere(origin, interactionRange);
            Gizmos.color = Palette.AccentWarm;
            Gizmos.DrawRay(origin, GetAimDirection() * interactionRange);
        }
    }
}
