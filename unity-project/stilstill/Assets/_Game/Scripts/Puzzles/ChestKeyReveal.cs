using MistAndEcho.Core;
using MistAndEcho.Narrative;
using MistAndEcho.Player;
using Unity.Cinemachine;
using MistAndEcho.PlayerVisuals;
using UnityEngine;

namespace MistAndEcho.Puzzles
{
    // The puzzle owns the inventory transaction. This is only the visible key and camera insert.
    public sealed class ChestKeyReveal : MonoBehaviour
    {
        public CipherBoxPuzzle puzzle;
        public Material brass;
        private Transform key;

        private void Start()
        {
            if (!puzzle) return;
            // The tray stays with the box, including when loading an already opened box.
            transform.SetParent(puzzle.transform, true);
            transform.SetPositionAndRotation(puzzle.transform.position, puzzle.transform.rotation);
            if (!puzzle.enabled || puzzle.IsSolved || !puzzle.rewardEvidence ||
                !puzzle.rewardEvidence.inspectPrefab) return;

            key = new GameObject("Gate key").transform;
            key.SetParent(transform, false);
            var model = Instantiate(puzzle.rewardEvidence.inspectPrefab, key, false);
            foreach (var hitbox in model.GetComponentsInChildren<Collider>(true)) hitbox.enabled = false;

            // The root mesh only contains the collars. Fit the complete key, including its teeth.
            var parts = model.GetComponentsInChildren<MeshRenderer>();
            if (parts.Length == 0)
            {
                Destroy(key.gameObject);
                return;
            }
            var bounds = parts[0].bounds;
            foreach (var part in parts)
            {
                bounds.Encapsulate(part.bounds);
                if (!brass || part.transform == model.transform) continue;
                var slots = part.sharedMaterials;
                for (int i = 0; i < slots.Length; i++) slots[i] = brass;
                part.sharedMaterials = slots;
            }
            float scale = .34f / Mathf.Max(.001f, bounds.size.y);
            var center = key.InverseTransformPoint(bounds.center);
            model.transform.localScale *= scale;
            model.transform.localPosition -= center * scale;
            key.localPosition = new Vector3(.078f, .228f, -.018f);
            key.localRotation = Quaternion.Euler(90, -18, 0) * Quaternion.Euler(0, 0, 90);
            puzzle.onSolved.AddListener(Reveal);
        }

        private void OnDestroy()
        {
            if (puzzle) puzzle.onSolved.RemoveListener(Reveal);
        }

        private BoolEventChannelSO overlay;
        private Camera view;
        private float started;
        private bool playing, gestureStarted;

        private void Reveal()
        {
            if (!key || !isActiveAndEnabled) return;
            started = Time.time;
            playing = true;
            var actor = puzzle.Operator;
            if (actor && actor.TryGetComponent(out MemoryFlashController memory))
                overlay = memory.overlay;
            UIOverlayGate.Acquire(overlay, this);
            view = Camera.main;
            CinemachineCore.CameraUpdatedEvent.AddListener(FrameTray);
        }

        private static float Ease(float time, float from, float to) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, time));

        // Blend against the live orbit so the original framing and user FOV return intact.
        private void FrameTray(CinemachineBrain brain)
        {
            if (!view || brain.OutputCamera != view) return;
            float t = Time.time - started;
            float mix = Ease(t, 0, .8f) * (1 - Ease(t, 1.26f, 2.12f));
            var camera = view.transform;
            var eye = transform.TransformPoint(.34f, 1.19f, -.79f);
            var focus = transform.TransformPoint(.02f, .24f, 0);
            var arc = transform.TransformVector(.35f, .68f, 0) * (4 * mix * (1 - mix));
            camera.SetPositionAndRotation(Vector3.Lerp(camera.position, eye, mix) + arc,
                Quaternion.Slerp(camera.rotation, Quaternion.LookRotation(focus - eye), mix));
            view.fieldOfView = Mathf.Lerp(view.fieldOfView, 32, mix);
        }

        private void Update()
        {
            if (!playing) return;
            float t = Time.time - started;
            // Return over the shoulder for the actual pickup. The key stays on
            // the paper until the grip beat of the authored animation.
            if (!gestureStarted && t >= 1.52f)
            {
                gestureStarted = true;
                if (puzzle.Operator && puzzle.Operator.TryGetComponent(out PlayerAnimationBridge bridge))
                    bridge.TriggerPickupMid();
            }
            if (key && t >= 2.08f) Destroy(key.gameObject);
            if (t >= 2.55f) Finish();
        }

        private void OnDisable()
        {
            if (playing) Finish();
        }

        private void Finish()
        {
            playing = false;
            CinemachineCore.CameraUpdatedEvent.RemoveListener(FrameTray);
            UIOverlayGate.Release(overlay, this);
            if (key) Destroy(key.gameObject);
        }
    }
}
