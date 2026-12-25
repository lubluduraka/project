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
        private float reading;
        private bool fromEast, crossedSpan, wasEcho, ready;
        private float started, fadeStart;
        private bool fading, guiding;
        private float escapeSide, fadeProgress, guideSeconds;
        internal const float FadeSeconds = 2.45f;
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
                chapter.currentObjective = chapter.state.HasStoryFlag("Chapter1Complete") ? "Вверх по тропе к школе" : "Вернуться к рации домой";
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
            if (activate && !guiding && (!span.activeSelf || fading) && chapter.state.HasStoryFlag("EchoCabinetOpened"))
            {
                fromEast = p.x > 0;
                fading = false;
                started = Time.time;
                reading = 0;
                foreach (var anchor in anchors) anchor.Secure();
                water.Begin(fromEast);
            }

            if (span.activeSelf && UIOverlayGate.IsLocked(chapter.overlay))
            {
                reading += Time.deltaTime;
                return;
            }
            float age = Time.time - started - reading;
            if (span.activeSelf)
            {
                if (!fading && (!near || age >= BridgeWater.Landing + Duration))
                {
                    fading = true;
                    fadeStart = Time.time - reading;
                    fadeProgress = guideSeconds = 0;
                    guiding = ready && Mathf.Abs(p.x) < 2.45f && Mathf.Abs(p.z) < 1.8f;
                    escapeSide = 0;
                    if (guiding)
                    {
                        // Favour the starting bank when the player is still in the middle.
                        escapeSide = Mathf.Abs(p.x) < .35f ? (fromEast ? 1 : -1) : Mathf.Sign(p.x);
                        crossedSpan = escapeSide > 0 && !fromEast && crossedSpan;
                    }
                    else water.ClosePassage();
                    ready = false;
                }
                if (fading)
                {
                    if (guiding && (chapter.mover.IsInputPaused || chapter.mover.IsSequenceLocked)) return;
                    fadeProgress += Time.deltaTime / FadeSeconds;
                    if (escapeSide != 0) guideSeconds += Time.deltaTime;
                    if (guiding)
                    {
                        float along = escapeSide * p.x;
                        // The disappearing edge stays at least two planks behind the heel.
                        float safeLimit = .16f + .42f * Mathf.Clamp01(.5f + (along-.72f)/3.375f);
                        fadeProgress = Mathf.Min(fadeProgress, safeLimit);
                        if (along >= 2.68f || guideSeconds >= 5f)
                        {
                            StopGuide();
                            // Fallback for an unexpected obstruction on the path.
                            if (along < 2.68f) MoveTo(new Vector3(escapeSide*3.25f,.22f,0));
                            water.ClosePassage();
                        }
                        else
                        {
                            var goal = transform.TransformPoint(escapeSide*3.22f,0,0);
                            chapter.mover.GuideInteraction(goal, guideSeconds < .38f ? 0 : 3.22f-along);
                        }
                    }
                    if (fadeProgress >= 1)
                    {
                        water.End();
                        fading = false;
                    }
                    else water.Tick(fadeStart-started, fadeProgress, escapeSide, p.x, guideSeconds);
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
                    chapter.currentObjective = chapter.state.HasStoryFlag("Chapter1Complete") ? "Вверх по тропе к школе" : "Вернуться к рации домой";
                    chapter.SaveCheckpoint();
                }
            }
        }

        private void StopGuide()
        {
            if (guiding && chapter && chapter.mover) chapter.mover.EndInteractionGuide();
            guiding = false;
        }

        private void OnDisable() => StopGuide();

        private void OnDestroy() => water?.Dispose();
    }
}
