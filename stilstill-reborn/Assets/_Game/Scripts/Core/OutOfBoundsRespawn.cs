using System;
using MistAndEcho.Player;
using UnityEngine;

namespace MistAndEcho.Core
{
    /// <summary>
    /// TASK-14: Safely returns only the player to the Inspector-assigned spawn point
    /// (<c>PlayerSpawnPoint</c>) when entering a water/abyss trigger or falling below <see cref="fallThresholdY"/>.
    /// Clears fall velocity and re-enables <see cref="CharacterController"/> without resetting inventory or door state.
    /// </summary>
    public sealed class OutOfBoundsRespawn : MonoBehaviour
    {
        [Header("Spawn & Target")]
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private CharacterController playerController;
        [SerializeField] private string playerTag = "Player";

        [Header("Fall Protection")]
        [SerializeField] private bool monitorFallThreshold = true;
        [SerializeField] private float fallThresholdY = -3f;
        [SerializeField, Min(0f)] private float respawnCooldown = 0.2f;

        private float _lastRespawnTime = float.NegativeInfinity;

        public event Action<CharacterController> PlayerRespawned;

        public Transform SpawnPoint => spawnPoint;
        public CharacterController PlayerController => playerController;
        public bool MonitorFallThreshold => monitorFallThreshold;
        public float FallThresholdY => fallThresholdY;
        public int RespawnCount { get; private set; }

        public void Configure(
            Transform targetSpawnPoint,
            CharacterController targetPlayer = null,
            float minY = -3f,
            bool enableYCheck = true)
        {
            spawnPoint = targetSpawnPoint;
            if (targetPlayer != null)
                playerController = targetPlayer;
            fallThresholdY = minY;
            monitorFallThreshold = enableYCheck;
        }

        private void Awake()
        {
            ResolvePlayerIfNeeded();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other != null)
                TryRespawn(other.gameObject);
        }

        private void LateUpdate()
        {
            if (!monitorFallThreshold || spawnPoint == null)
                return;

            ResolvePlayerIfNeeded();
            if (playerController != null && playerController.transform.position.y < fallThresholdY)
                RespawnInternal(playerController);
        }

        public bool TryRespawn(GameObject candidate)
        {
            if (candidate == null || spawnPoint == null)
                return false;

            if (!IsPlayerCandidate(candidate, out CharacterController cc))
                return false;

            return RespawnInternal(cc);
        }

        public bool RespawnPlayer()
        {
            if (spawnPoint == null)
                return false;

            ResolvePlayerIfNeeded();
            return playerController != null && RespawnInternal(playerController);
        }

        private bool RespawnInternal(CharacterController cc)
        {
            if (cc == null || spawnPoint == null)
                return false;

            if (Time.unscaledTime - _lastRespawnTime < respawnCooldown)
                return false;

            _lastRespawnTime = Time.unscaledTime;

            bool wasEnabled = cc.enabled;
            if (wasEnabled)
                cc.enabled = false;

            cc.transform.SetPositionAndRotation(spawnPoint.position, spawnPoint.rotation);

            if (cc.TryGetComponent(out ThirdPersonMover mover))
                mover.ResetVelocity();

            if (cc.TryGetComponent(out Rigidbody rb) && !rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            Physics.SyncTransforms();

            cc.enabled = true;
            cc.Move(Vector3.down * 0.05f);

            RespawnCount++;
            PlayerRespawned?.Invoke(cc);
            return true;
        }

        private bool IsPlayerCandidate(GameObject candidate, out CharacterController matchedController)
        {
            matchedController = null;

            if (playerController != null)
            {
                Transform candidateRoot = candidate.transform;
                Transform playerRoot = playerController.transform;
                if (candidateRoot == playerRoot || candidateRoot.IsChildOf(playerRoot))
                {
                    matchedController = playerController;
                    return true;
                }
                return false;
            }

            ThirdPersonMover mover = candidate.GetComponentInParent<ThirdPersonMover>();
            if (mover != null && mover.TryGetComponent(out CharacterController moverCc))
            {
                matchedController = moverCc;
                playerController = moverCc;
                return true;
            }

            CharacterController cc = candidate.GetComponentInParent<CharacterController>();
            if (cc != null && (string.IsNullOrEmpty(playerTag) || cc.CompareTag(playerTag)))
            {
                matchedController = cc;
                playerController = cc;
                return true;
            }

            return false;
        }

        private void ResolvePlayerIfNeeded()
        {
            if (playerController != null)
                return;

            ThirdPersonMover mover = FindAnyObjectByType<ThirdPersonMover>();
            if (mover != null && mover.TryGetComponent(out CharacterController moverCc))
            {
                playerController = moverCc;
                return;
            }

            if (!string.IsNullOrEmpty(playerTag))
            {
                GameObject tagged = GameObject.FindWithTag(playerTag);
                if (tagged != null && tagged.TryGetComponent(out CharacterController taggedCc))
                    playerController = taggedCc;
            }
        }
    }
}
