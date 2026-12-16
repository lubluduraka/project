using UnityEngine;

namespace MistAndEcho.Audio
{
    public sealed class AmbientZonePlayer : MonoBehaviour
    {
        private AudioSource surf, field, house, fire;
        private Vector3 mix;
        private float gain;
#if UNITY_EDITOR
        internal float MemoryPreviewGain { get; set; } = 1f;
#endif

        internal void Initialize(AudioBank bank)
        {
            surf = Loop(bank.surf);
            field = Loop(bank.field);
            house = Loop(bank.house);

            AudioSource Loop(AudioClip clip)
            {
                var source = gameObject.AddComponent<AudioSource>();
                source.outputAudioMixerGroup = bank.ambience;
                source.playOnAwake = false;
                source.volume = 0;
                source.clip = clip;
                source.loop = true;
                source.Play();
                return source;
            }
        }

        internal void BindCampfire(AudioBank bank)
        {
            // The shore's smoke emitter sits at the centre of the fisherman's fire.
            var smoke = GameObject.Find("Peat smoke");
            if (!smoke) return;
            if (!smoke.TryGetComponent(out fire))
                fire = smoke.AddComponent<AudioSource>();
            fire.outputAudioMixerGroup = bank.ambience;
            fire.clip = bank.embers;
            fire.spatialBlend = 1;
            fire.rolloffMode = AudioRolloffMode.Linear;
            fire.minDistance = 3;
            fire.maxDistance = 13;
            fire.dopplerLevel = 0;
            fire.volume = 0;
            fire.loop = true;
            fire.Play();
        }

        internal void Blend(Ambience zone, bool duck)
        {
            var target = zone switch
            {
                Ambience.Surf => Vector3.right,
                Ambience.House => Vector3.forward,
                _ => Vector3.up
            };
            float dt = Time.unscaledDeltaTime;
            mix = Vector3.MoveTowards(mix, target, dt * .65f);
            // -6 dB for reading and dialogue, including while timeScale is zero.
            gain = Mathf.MoveTowards(gain, duck ? .501187f : 1f, dt * 1.8f);
            float output = gain;
#if UNITY_EDITOR
            output *= MemoryPreviewGain;
#endif
            surf.volume = .25f * mix.x * output;
            field.volume = .23f * mix.y * output;
            house.volume = .29f * mix.z * output;
            if (fire) fire.volume = .47f * output;
        }
    }
}
