#if UNITY_EDITOR
using System;
using MistAndEcho.Audio;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MistAndEcho.Puzzles
{
    // The anchor owns the creak. Only the footprints and swing have their own voices.
    internal sealed class LivingPastAudio : IDisposable
    {
        private readonly AudioSource[] feet = new AudioSource[2];
        private readonly AudioSource swing;
        private readonly AudioClip laugh;
        private bool paused;
        private float gain = -1f;

        public LivingPastAudio(Transform parent)
        {
            var bank = AudioManager.Bank;
            if (!bank || !bank.sfx) return;

            var wood = bank.Steps(Surface.Wood);
            if (wood != null && wood.Length > 0)
            {
                for (int i = 0; i < feet.Length; ++i)
                {
                    feet[i] = CreateSource("LivingPastStep" + i, wood[i % wood.Length], 28f);
                    feet[i].gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency = 1450;
                }
            }

            // Generate once on enabling the study, never on Q or during playback.
            float[] pcm = Laughter();
            laugh = AudioClip.Create("LivingPastLaugh", pcm.Length, 1, Rate, false);
            laugh.hideFlags = HideFlags.DontSave;
            laugh.SetData(pcm, 0);
            swing = CreateSource("LivingPastLaugh", laugh, 42f);
            Tick();

            AudioSource CreateSource(string name, AudioClip clip, float range)
            {
                var go = new GameObject(name) { hideFlags = HideFlags.DontSave };
                go.transform.SetParent(parent, false);
                var source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.outputAudioMixerGroup = bank.sfx;
                source.clip = clip;
                source.spatialBlend = 1;
                source.dopplerLevel = 0;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.minDistance = 3;
                source.maxDistance = range;
                return source;
            }
        }

        public void Step(Vector3 worldPosition, int index)
        {
            var foot = feet[index & 1];
            if (!foot || !foot.clip || Time.timeScale <= 0) return;
            foot.transform.position = worldPosition;
            foot.pitch = 1.01f + .015f * ((index * 3) % 5);
            foot.Play();
        }

        public void Laugh(Vector3 worldPosition)
        {
            if (!swing || Time.timeScale <= 0) return;
            swing.transform.position = worldPosition;
            swing.Play();
        }

        public void Tick(float gain = 1f)
        {
            if (!swing) return;
            bool pause = Time.timeScale <= 0f;
            if (pause == paused && gain == this.gain) return;

            foreach (var foot in feet)
                if (foot) UpdateSource(foot, .28f);
            UpdateSource(swing, .26f);
            this.gain = gain;
            paused = pause;

            void UpdateSource(AudioSource source, float volume)
            {
                source.volume = volume * Mathf.Clamp01(gain);
                if (pause == paused) return;
                if (pause) source.Pause();
                else source.UnPause();
            }
        }

        public void Stop()
        {
            foreach (var foot in feet)
                if (foot) foot.Stop();
            if (swing) swing.Stop();
            Tick();
        }

        public void Dispose()
        {
            Stop();
            foreach (var foot in feet)
                if (foot) Object.Destroy(foot.gameObject);
            if (swing) Object.Destroy(swing.gameObject);
            if (laugh) Object.Destroy(laugh);
        }

        private const int Rate = 24000;

        // A little rush of breath, four quick laughs, a catch and a quieter pair.
        // Excite three vocal resonances with a jittered glottal pulse and aspirated noise.
        private static float[] Laughter()
        {
            var samples = new float[Rate * 23 / 10];
            var random = new System.Random(55);
            Burst(0, .217f, 392, 468, .72f, 917, 2110);
            Burst(.179f, .157f, 529, 405, 1, 1100, 1870);
            Burst(.334f, .137f, 477, 350, .71f, 950, 1980);
            Burst(.458f, .221f, 411, 301, .48f, 837, 2300);
            Burst(.639f, .318f, 0, 0, .19f, 935, 2140);
            Burst(.954f, .165f, 483, 454, .59f, 955, 2330);
            Burst(1.13f, .235f, 490, 320, .45f, 940, 2380);

            // Early reflections across the water and two diffuse returns from the house.
            float peak = 0;
            for (int i = 0; i < samples.Length; ++i)
            {
                if (i > 0) samples[i] = .68f * samples[i] + .32f * samples[i - 1];
                if (i >= 1039) samples[i] += .165f * samples[i - 1039];
                if (i >= 1753) samples[i] -= .145f * samples[i - 1753];
                if (i >= 3307) samples[i] += .151f * samples[i - 3307];
                if (i >= 4517) samples[i] += .101f * samples[i - 4517];
                peak = Math.Max(peak, Math.Abs(samples[i]));
            }
            for (int i = 0; i < samples.Length; ++i)
                samples[i] *= .68f / peak * Math.Min(1f, (samples.Length - 1 - i) / (Rate * .12f));
            return samples;

            void Burst(float onset, float length, float top, float end, float level, float first, float second)
            {
                var a = new Formant(first, 235);
                var b = new Formant(second, 312);
                var c = new Formant(3480, 414);
                float phase = 0, jitter = 1;
                int start = (int)(onset * Rate);
                int count = (int)(length * Rate);
                for (int i = 0; i < count; ++i)
                {
                    float t = (float)i / count;
                    float noise = (float)random.NextDouble() * 2 - 1;
                    float pitch = top + (end - top) * t * t - Math.Max(0, .32f - t) * 515
                        + 8 * MathF.Sin(t * 31);
                    phase += pitch * jitter / Rate;
                    if (phase >= 1)
                    {
                        phase -= 1;
                        jitter = 1 + .046f * noise;
                    }
                    float pulse = phase < .39f ? MathF.Sin(MathF.PI * phase / .39f) :
                        phase < .56f ? -2.28f * MathF.Sin(MathF.PI * (phase - .39f) / .17f) : 0;
                    float voice = top == 0 ? 0 : Mathf.Clamp01(Math.Min((t - .16f) * 11, (.9f - t) * 3));
                    float air = .84f - .61f * voice;
                    float source = pulse * voice + noise * air;
                    float sound = a.Filter(source) + .8f * b.Filter(source) + .32f * c.Filter(source);
                    samples[start + i] += level * MathF.Sin(MathF.PI * t) * sound;
                }
            }
        }

        private struct Formant
        {
            private readonly float gain, feedback, decay;
            private float previous, older;

            public Formant(float frequency, float bandwidth)
            {
                float r = MathF.Exp(-MathF.PI * bandwidth / Rate);
                float angle = 2 * MathF.PI * frequency / Rate;
                feedback = 2 * r * MathF.Cos(angle);
                decay = r * r;
                gain = (1 - decay) * MathF.Sin(angle);
                previous = older = 0;
            }

            public float Filter(float input)
            {
                float value = gain * input + feedback * previous - decay * older;
                older = previous;
                return previous = value;
            }
        }
    }
}
#endif
