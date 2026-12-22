using MistAndEcho.Narrative;
using UnityEngine;

namespace MistAndEcho.Puzzles
{
    public sealed class EchoBridge : MonoBehaviour
    {
        public GameObject span, barriers;
        public EchoBridgeAnchor[] anchors;
        private ChapterOneController chapter;
        private CharacterController player;
        private bool fromEast, crossedSpan, expired;
        private float deadline;
        private const float Duration = 8f;

        private void Start()
        {
            chapter = FindAnyObjectByType<ChapterOneController>();
            player = chapter.mover.GetComponent<CharacterController>();
            if (chapter.state.HasStoryFlag("BridgeCrossed"))
            {
                foreach (var anchor in anchors) anchor.Secure();
                if (!chapter.state.HasStoryFlag("BridgeShortcutOpen"))
                {
                    MoveTo(new Vector3(5.15f, .32f, 0));
                    chapter.currentObjective = "Найти обратный путь у ручья";
                }
            }
            fromEast = player.transform.position.x > transform.position.x;
        }

        private void MoveTo(Vector3 local)
        {
            player.enabled = false;
            player.transform.position = transform.position + local;
            chapter.mover.ResetVelocity();
            player.enabled = true;
        }

        private void LateUpdate()
        {
            if (!player || !chapter) return;
            var p = player.transform.position - transform.position;
            bool near = Mathf.Abs(p.z) < 1.65f && Mathf.Abs(p.x) < 6;
            bool echo = near && chapter.echoController.IsEchoActive &&
                chapter.state.HasStoryFlag("QMailRecovered") && chapter.state.HasStoryFlag("MailReviewed");
            if (!echo) expired = false;
            foreach (var anchor in anchors)
                if (anchor.gameObject.activeSelf != echo) anchor.gameObject.SetActive(echo);

            if (span.activeSelf && Time.time >= deadline) expired = true;
            bool open = echo && !expired && anchors[0].secured && anchors[1].secured;
            if (open && !span.activeSelf) deadline = Time.time + Duration;
            if (span.activeSelf && !open && Mathf.Abs(p.x) < 2.45f && Mathf.Abs(p.z) < 1.8f)
            {
                // Возвращаем на настил до включения заграждения, не оставляя капсулу в воде.
                MoveTo(new Vector3(fromEast ? 3.25f : -3.25f, .22f, 0));
                crossedSpan = false;
            }
            if (open != span.activeSelf)
            {
                barriers.SetActive(!open);
                span.SetActive(open);
            }
            if (!near) { crossedSpan = false; return; }
            if (open && Mathf.Abs(p.x) < 1) crossedSpan = !fromEast;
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
    }
}
