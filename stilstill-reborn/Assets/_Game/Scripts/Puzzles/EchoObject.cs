using System;
using MistAndEcho.Interaction;
using MistAndEcho.Player;
using UnityEngine;

namespace MistAndEcho.Puzzles
{
    /// <summary>
    /// Canonical object states for the Q "Echo" mechanic from the story bible:
    /// Ordinary     - always visible in the real world.
    /// EchoHidden   - visible only while Q is active; never has collision.
    /// EchoAnchored - visible, collidable, and interactable while Q is active.
    /// Persistent   - stays permanently visible/physical once anchored/solved.
    /// UnstableEcho - ambient lore fragment; visible while Q is active, never collidable/interactive.
    /// </summary>
    public enum EchoObjectState
    {
        Ordinary = 0,
        EchoHidden = 1,
        EchoAnchored = 2,
        Persistent = 3,
        UnstableEcho = 4
    }

    public sealed class EchoObject : MonoBehaviour
    {
        public EchoObjectState state = EchoObjectState.EchoAnchored;
        public MemoryFlashController controller;

        [Tooltip("Visual objects shown according to state.")]
        public GameObject[] echoVisuals = Array.Empty<GameObject>();

        [Tooltip("Optional present-day visuals hidden while Q is active (only when not Persistent/Ordinary).")]
        public GameObject[] presentVisualsToHide = Array.Empty<GameObject>();

        [Tooltip("Colliders enabled only when EchoAnchored is active (or when Persistent/Ordinary).")]
        public Collider[] stateColliders = Array.Empty<Collider>();

        [Tooltip("Optional subtle phase jitter applied to echoVisuals while active.")]
        public float echoJitterAmplitude = 0.008f;

        private Vector3[] baseLocalPositions = Array.Empty<Vector3>();
        private bool subscribed;
        private bool currentEchoVisible;

        public bool IsEchoVisible => currentEchoVisible;

        private void Awake()
        {
            CacheBasePositions();
            if (!controller)
                controller = FindAnyObjectByType<MemoryFlashController>();
            ApplyState(controller != null && controller.IsEchoActive);
        }

        private void OnEnable()
        {
            TrySubscribe();
            ApplyState(controller != null && controller.IsEchoActive);
        }

        private void OnDisable()
        {
            if (subscribed && controller != null)
            {
                controller.EchoActiveChanged -= HandleEchoActiveChanged;
                subscribed = false;
            }
            RestoreJitterPositions();
        }

        private void Update()
        {
            if (!subscribed)
                TrySubscribe();

            if (echoJitterAmplitude <= 0f || !currentEchoVisible || state == EchoObjectState.Ordinary || state == EchoObjectState.Persistent)
                return;

            float t = Time.time * 24f;
            float j = state == EchoObjectState.UnstableEcho ? echoJitterAmplitude * 2.2f : echoJitterAmplitude;
            for (int i = 0; i < echoVisuals.Length && i < baseLocalPositions.Length; i++)
            {
                var go = echoVisuals[i];
                if (!go) continue;
                float ox = Mathf.Sin(t + i * 1.7f) * j;
                float oy = Mathf.Cos(t * 1.3f + i * 2.3f) * (j * 0.5f);
                go.transform.localPosition = baseLocalPositions[i] + new Vector3(ox, oy, 0f);
            }
        }

        public void SetState(EchoObjectState nextState)
        {
            state = nextState;
            ApplyState(controller != null && controller.IsEchoActive);
        }

        public void PromoteToPersistent()
        {
            state = EchoObjectState.Persistent;
            RestoreJitterPositions();
            ApplyState(true);
        }

        private void TrySubscribe()
        {
            if (subscribed) return;
            if (!controller)
                controller = FindAnyObjectByType<MemoryFlashController>();
            if (!controller) return;
            controller.EchoActiveChanged += HandleEchoActiveChanged;
            subscribed = true;
        }

        private void HandleEchoActiveChanged(bool active) => ApplyState(active);

        public void ApplyState(bool echoActive)
        {
            bool showEcho;
            bool enableCollision;
            bool enableInteract;
            bool hidePresent;

            switch (state)
            {
                case EchoObjectState.Ordinary:
                case EchoObjectState.Persistent:
                    showEcho = true;
                    enableCollision = true;
                    enableInteract = true;
                    hidePresent = false;
                    break;
                case EchoObjectState.EchoAnchored:
                    showEcho = echoActive;
                    enableCollision = echoActive;
                    enableInteract = echoActive;
                    hidePresent = echoActive;
                    break;
                case EchoObjectState.EchoHidden:
                case EchoObjectState.UnstableEcho:
                default:
                    showEcho = echoActive;
                    enableCollision = false;
                    enableInteract = false;
                    hidePresent = echoActive;
                    break;
            }

            currentEchoVisible = showEcho;

            if (echoVisuals != null)
            {
                for (int i = 0; i < echoVisuals.Length; i++)
                {
                    if (echoVisuals[i])
                        echoVisuals[i].SetActive(showEcho);
                }
            }

            if (!showEcho)
                RestoreJitterPositions();

            if (presentVisualsToHide != null)
            {
                for (int i = 0; i < presentVisualsToHide.Length; i++)
                {
                    if (presentVisualsToHide[i])
                        presentVisualsToHide[i].SetActive(!hidePresent);
                }
            }

            if (stateColliders != null)
            {
                for (int i = 0; i < stateColliders.Length; i++)
                {
                    if (stateColliders[i])
                        stateColliders[i].enabled = enableCollision;
                }
            }

            foreach (var mb in GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb is IInteractable)
                    mb.enabled = enableInteract;
            }
        }

        private void CacheBasePositions()
        {
            if (echoVisuals == null)
            {
                baseLocalPositions = Array.Empty<Vector3>();
                return;
            }
            baseLocalPositions = new Vector3[echoVisuals.Length];
            for (int i = 0; i < echoVisuals.Length; i++)
            {
                if (echoVisuals[i])
                    baseLocalPositions[i] = echoVisuals[i].transform.localPosition;
            }
        }

        private void RestoreJitterPositions()
        {
            if (echoVisuals == null) return;
            for (int i = 0; i < echoVisuals.Length && i < baseLocalPositions.Length; i++)
            {
                if (echoVisuals[i])
                    echoVisuals[i].transform.localPosition = baseLocalPositions[i];
            }
        }
    }
}
