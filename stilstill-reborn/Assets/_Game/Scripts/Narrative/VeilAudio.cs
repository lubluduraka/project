using MistAndEcho.UI;
using UnityEngine;
using UnityEngine.Audio;

namespace MistAndEcho.Narrative
{
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    internal static partial class VeilAudio
    {
        static AudioMixer mixer;
        static float decay;
        public static void Route(AudioSource source, string bus)
        {
            if (!mixer)
            {
                mixer = Resources.Load<AudioMixer>("Veil");
                if (!mixer) return;
                SettingsManager.RegisterAudioMixer(mixer);
                decay = 0;
            }
            var groups = mixer.FindMatchingGroups("Master/"+bus);
            if (groups.Length > 0) source.outputAudioMixerGroup = groups[0];
        }

        public static void Space(float seconds)
        {
            if (mixer && seconds != decay && mixer.SetFloat("RoomDecay", seconds)) decay = seconds;
        }

        public static AudioClip Gear => Resources.Load<AudioClip>("Chapter01/Gear");

        public static float PushToTalk(AudioSource effects, bool release = false)
        {
            var click = release ? Resources.Load<AudioClip>("Chapter01/RadioRelease") : null;
            if (!click) click = Resources.Load<AudioClip>("Chapter01/RadioClick");
            if (!click) return 0;
            effects.PlayOneShot(click, SettingsManager.Current.sfxVolume * (release ? .25f : .38f));
            return click.length;
        }

        public static void Receiver(AudioSource source, bool on)
        {
            var owner = source.gameObject;
            if (!owner.TryGetComponent(out AudioHighPassFilter high))
                high = owner.AddComponent<AudioHighPassFilter>();
            if (!owner.TryGetComponent(out AudioLowPassFilter low))
                low = owner.AddComponent<AudioLowPassFilter>();
            if (!owner.TryGetComponent(out AudioDistortionFilter drive))
                drive = owner.AddComponent<AudioDistortionFilter>();
            high.cutoffFrequency = 380;
            low.cutoffFrequency = 3400;
            drive.distortionLevel = .065f;
            high.enabled = low.enabled = drive.enabled = on;
        }
    }
}
