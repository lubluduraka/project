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

        // Short damped harmonics for the stand until TASK-12 supplies recorded effects.
        internal static void Sound(float frequency, float duration, bool echo = false)
        {
            if (!Application.isPlaying)
                return;
            const int rate = 22050;
            var samples = new float[(int)(rate * duration)];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / rate;
                float phase = 2 * Mathf.PI * frequency * t;
                float tone = Mathf.Sin(phase) + .42f * Mathf.Sin(phase * 2.71f);
                float envelope = Mathf.Exp(-7 * t / duration) * Mathf.Min(1, t * (echo ? 18 : 800));
                samples[i] = tone * envelope * .28f;
            }
            var clip = AudioClip.Create("Puzzle cue", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            AudioSource.PlayClipAtPoint(clip, Camera.main ? Camera.main.transform.position : Vector3.zero);
            Object.Destroy(clip, duration + .2f);
        }
    }
}