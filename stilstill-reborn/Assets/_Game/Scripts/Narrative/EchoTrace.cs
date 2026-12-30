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
        bool wasOn, finished;
        string condition;
        (string key, bool absent)[] rules;
        public bool Seen { get; set; }
        public bool Pulling { get; private set; }
        internal bool Playing => wasOn;
        internal bool NeedsReset => wasOn || finished || broken > 0;
        internal Vector3 At => moving && wasOn && !swing ? moving.position : path.Length > 0 ? path[0] : transform.position;

        internal bool Allowed(ChapterOneController chapter)
        {
            if (string.IsNullOrEmpty(requires)) return true;
            if (condition != requires)
            {
                condition = requires;
                string[] keys = requires.Split(',', System.StringSplitOptions.RemoveEmptyEntries);
                rules = new (string, bool)[keys.Length];
                for (int i = 0; i < keys.Length; i++)
                {
                    bool absent = keys[i][0] == '!';
                    rules[i] = (absent ? keys[i].Substring(1) : keys[i], absent);
                }
            }
            foreach (var rule in rules)
                if (chapter.state.HasStoryFlag(rule.key) == rule.absent) return false;
            return true;
        }

        internal bool Tick(ChapterOneController chapter, bool echo, float distance, bool reached)
        {
            bool allowed = Allowed(chapter);
            Pulling = allowed && !Seen;
            if (!echo) finished = false;
            bool on = echo && allowed && reached && !finished && distance < radius;
            // One journey per breath. Never warp a rider or runner back into frame.
            if (wasOn && !on && path.Length > 1 && echo) finished = true;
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
            if (on && moving && !swing) Move();
            bool arrived = on && !wasOn;
            wasOn = on;
            return arrived;
        }

        void Move()
        {
            along += Time.deltaTime * speed;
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
                if (i == path.Length - 1 && left > length + speed * 1.6f) finished = true;
                return;
            }
        }
    }
}
