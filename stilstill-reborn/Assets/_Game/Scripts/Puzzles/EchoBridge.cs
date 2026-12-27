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
        readonly AnchoredSpan crossing = new();
        private bool fromEast, crossedSpan, wasEcho, ready;
        private float fadeStart;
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
            // The road to the school is Nora's, and she names it only after the post office.
            if (!chapter.state.HasStoryFlag("BridgeCrossed") && chapter.Find<PostStage>() is PostStage post &&
                (!chapter.state.HasStoryFlag("QMailRecovered") || post.CallPending))
            {
                if (activate) chapter.ShowBanner(post.CallPending ? "Сначала — договорить с Норой." : "Сначала — почта. Письмо прошло через неё.");
                activate = false;
            }
            if (activate && !guiding && (!span.activeSelf || fading) && chapter.state.HasStoryFlag("EchoCabinetOpened"))
            {
                fromEast = p.x > 0;
                fading = false;
                crossing.Begin();
                foreach (var anchor in anchors) anchor.Secure();
                water.Begin(fromEast);
            }

            if (span.activeSelf && !crossing.Advance(chapter,fading)) return;
            float age = crossing.Age;
            if (span.activeSelf)
            {
                if (!fading && (!near || age >= BridgeWater.Landing + Duration))
                {
                    fading = true;
                    fadeStart = age;
                    fadeProgress = guideSeconds = 0;
                    guiding = ready && Mathf.Abs(p.x) < 2.45f && Mathf.Abs(p.z) < 1.8f;
                    escapeSide = 0;
                    if (guiding)
                    {
                        // Favour the starting bank when the player is still in the middle.
                        crossing.Rescue(chapter.mover,p.x,fromEast,.35f);
                        escapeSide = crossing.Side;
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
                        if(crossing.Step(transform,p.x,2.68f,3.22f,.22f))
                        {
                            guiding=false;
                            water.ClosePassage();
                        }
                    }
                    if (fadeProgress >= 1)
                    {
                        water.End();
                        fading = false;
                    }
                    else water.Tick(fadeStart, fadeProgress, escapeSide, p.x, guideSeconds);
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
                    chapter.SaveCheckpoint();
                }
            }
        }

        private void StopGuide()
        {
            crossing.Stop();
            guiding = false;
        }

        private void OnDisable() => StopGuide();

        private void OnDestroy() => water?.Dispose();
    }
}
