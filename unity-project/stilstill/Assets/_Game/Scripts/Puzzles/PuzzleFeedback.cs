using System.Collections;
using UnityEngine;

namespace MistAndEcho.Puzzles
{
    internal static class PuzzleFeedback
    {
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
            if (Application.isPlaying)
                MistAndEcho.Audio.AudioManager.PuzzleCue(cue);
        }

        internal static void Sound(float frequency, float duration, bool echo = false)
        {
            if (Application.isPlaying)
                MistAndEcho.Audio.AudioManager.PuzzleCue(frequency, echo);
        }
    }
}
