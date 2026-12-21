using System.Collections;
using UnityEngine;

namespace MistAndEcho.Puzzles
{
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class PuzzleFeedback
    {
        public static event System.Action<MistAndEcho.Audio.PuzzleSoundCue> Cue;
        public static event System.Action<float, float, bool> Tone;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { Cue = null; Tone = null; }

        internal static IEnumerator Rotate(Transform pivot, Vector3 angles)
        {
            var start = pivot.localRotation;
            var end = start * Quaternion.Euler(angles);
            for (float t = 0; t < 1; t += Time.deltaTime / .65f)
            {
                pivot.localRotation = Quaternion.Slerp(start, end, Mathf.SmoothStep(0, 1, t));
                yield return null;
            }
            pivot.localRotation = end;
        }

        internal static void Sound(MistAndEcho.Audio.PuzzleSoundCue cue)
        {
            Cue?.Invoke(cue);
        }

        internal static void Sound(float frequency, float duration, bool echo = false)
        {
            Tone?.Invoke(frequency, duration, echo);
        }
    }
}
