using MistAndEcho.Narrative;
using UnityEngine;

namespace MistAndEcho.Puzzles
{
    // Project the glow after the normal player camera has updated.
    [DefaultExecutionOrder(110)]
    public sealed class EchoBridge : MonoBehaviour
    {
        public GameObject span, barriers;
        public EchoBridgeAnchor[] anchors;
        private ChapterOneController chapter;
        private CharacterController player;
        private BridgeWater water;
        private bool fromEast, crossedSpan, wasEcho, ready;
        private float started;
        internal const float Duration = 8f;

        private void Start()
        {
            chapter = FindAnyObjectByType<ChapterOneController>();
            player = chapter.mover.GetComponent<CharacterController>();
            water = new BridgeWater(transform, span, barriers);
            if (chapter.state.HasStoryFlag("BridgeCrossed") && !chapter.state.HasStoryFlag("BridgeShortcutOpen") &&
                (!chapter.school || string.IsNullOrEmpty(chapter.state.schoolCheckpoint)))
            {
                MoveTo(new Vector3(5.15f, .32f, 0));
                chapter.currentObjective = "Найти обратный путь у ручья";
            }
            fromEast = player.transform.position.x > transform.position.x;
        }

        private void MoveTo(Vector3 local)
        {
            player.enabled = false;
            player.transform.position = transform.TransformPoint(local);
            chapter.mover.ResetVelocity();
            player.enabled = true;
        }

        private void LateUpdate()
        {
            if (!player || !chapter || Time.timeScale <= 0) return;
            var p = transform.InverseTransformPoint(player.transform.position);
            bool near = Mathf.Abs(p.z) < 1.65f && Mathf.Abs(p.x) < 6;
            bool echo = chapter.echoController.IsEchoActive && near;
            bool activate = echo && !wasEcho;
            wasEcho = echo;
            if (activate && !span.activeSelf && chapter.state.HasStoryFlag("EchoCabinetOpened"))
            {
                fromEast = p.x > 0;
                started = Time.time;
                foreach (var anchor in anchors) anchor.Secure();
                water.Begin(fromEast);
            }

            float age = Time.time - started;
            if (span.activeSelf)
            {
                if (!near || age >= BridgeWater.Landing + Duration)
                {
                    if (Mathf.Abs(p.x) < 2.45f && Mathf.Abs(p.z) < 1.8f)
                    {
                        MoveTo(new Vector3(fromEast ? 3.25f : -3.25f, .22f, 0));
                        crossedSpan = false;
                    }
                    water.End();
                    ready = false;
                }
                else
                {
                    water.Tick(age);
                    ready = age >= BridgeWater.Landing;
                }
            }

            if (!near) { crossedSpan = false; return; }
            if (ready && Mathf.Abs(p.x) < 1) crossedSpan = !fromEast;
            if (!player.isGrounded) return;
            if (p.x <= -2.45f) { fromEast = false; crossedSpan = false; }
            if (p.x >= 2.45f) fromEast = true;
            if (crossedSpan && p.x >= 4.65f)
            {
                crossedSpan = false;
                if (chapter.state.SetStoryFlag("BridgeCrossed"))
                {
                    chapter.currentObjective = "Найти обратный путь у ручья";
                    chapter.SaveCheckpoint();
                }
            }
        }

        private void OnDestroy() => water?.Dispose();
    }
}
