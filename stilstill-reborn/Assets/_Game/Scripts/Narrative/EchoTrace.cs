using UnityEngine;

namespace MistAndEcho.Narrative
{
    /// <summary>
    /// One remembered moment somewhere in Vale. Pressing Q near it brings it out,
    /// pressing Q far from it makes the ash lean in its direction.
    /// </summary>
    public sealed class EchoTrace : MonoBehaviour
    {
        public string id;
        public MemoryForm[] forms = new MemoryForm[0];
        public float radius = 15, near = 6;
        [TextArea] public string thought, thoughtEn;
        public string clip;
        public float gain = .5f, pitch = 1;
        [Tooltip("The story flag that must exist (or, with '!', must not exist) for this trace to live.")]
        public string requires;
        [Tooltip("A false echo: cold, torn, gone when someone comes close.")]
        public bool unstable;
        public float vanish = 4.2f;
        [Header("Motion")]
        public Transform moving;
        public Vector3[] path = new Vector3[0];
        public float speed = 1.4f;
        public bool swing;

        float along, broken;
        bool wasOn;
        public bool Seen { get; set; }
        public bool Pulling { get; private set; }

        internal bool Allowed(ChapterOneController chapter)
        {
            if (string.IsNullOrEmpty(requires)) return true;
            foreach (var part in requires.Split(','))
            {
                bool not = part[0] == '!';
                if (chapter.state.HasStoryFlag(not ? part.Substring(1) : part) == not) return false;
            }
            return true;
        }

        internal bool Tick(ChapterOneController chapter, bool echo, Vector3 player, float wave)
        {
            Vector3 at = moving ? moving.position : transform.position;
            float distance = Vector3.Distance(player, at);
            bool allowed = Allowed(chapter);
            Pulling = allowed && !Seen;
            bool on = echo && allowed && distance < radius;
            if (unstable)
            {
                if (on && distance < vanish) broken = Mathf.Min(1, broken + Time.deltaTime * 1.7f);
                if (!echo) broken = 0;
                on &= broken < 1;
            }
            foreach (var form in forms)
            {
                form.wanted = on;
                if (unstable) form.cold = .55f + .45f * broken;
            }
            if (on && !wasOn) along = 0;
            bool reached = on && wave > distance;
            if (reached && moving) Move();
            bool arrived = on && !wasOn;
            wasOn = on;
            return arrived;
        }

        void Move()
        {
            along += Time.deltaTime * speed;
            if (swing)
            {
                moving.localRotation = Quaternion.Euler(Mathf.Sin(along * 1.9f) * 17, moving.localEulerAngles.y, 0);
                return;
            }
            if (path.Length < 2) return;
            float left = along;
            for (int i = 1; i < path.Length; i++)
            {
                Vector3 step = path[i] - path[i - 1];
                float length = step.magnitude;
                if (left > length && i < path.Length - 1) { left -= length; continue; }
                float t = Mathf.Clamp01(left / Mathf.Max(.01f, length));
                float bounce = t < 1 && id != "square_race" ? .012f * Mathf.Pow(Mathf.Sin(along * 5), 2) * Mathf.Clamp01((length - left) * 4) : 0;
                moving.position = Vector3.Lerp(path[i - 1], path[i], t) + Vector3.up * bounce;
                step.y = 0;
                if (step.sqrMagnitude > .01f && t < 1)
                    moving.rotation = Quaternion.Slerp(moving.rotation, Quaternion.LookRotation(step), 1 - Mathf.Exp(-6 * Time.deltaTime));
                if (i == path.Length - 1 && t >= 1 && left > length + speed * 2.5f) along = 0;
                return;
            }
        }
    }
}
