using MistAndEcho.UI;
using UnityEngine;

namespace MistAndEcho.Narrative
{
    // Voices and the portable radio stay with the listener; wood and swing are local cues.
    public sealed class ChapterOneSound : MonoBehaviour
    {
        AudioSource weather, birds, swing, drone, voice, wood, effects;
        AudioLowPassFilter windFilter, outsideFilter;
        bool paused;
        static AudioClip Clip(string id) => Resources.Load<AudioClip>("Chapter01/" + id);

        static AudioSource Source(GameObject owner, string loop = null, float radius = 0)
        {
            var s = owner.AddComponent<AudioSource>();
            s.playOnAwake = false;
            if (radius > 0)
            {
                s.spatialBlend = 1;
                s.rolloffMode = AudioRolloffMode.Linear;
                s.minDistance = 3;
                s.maxDistance = radius;
            }
            if (loop != null)
            {
                s.clip = Clip(loop);
                s.volume = 0;
                s.loop = true;
                s.Play();
            }
            return s;
        }

        public void Setup(Transform cabinet, Transform garden)
        {
            var outside = new GameObject("Wind and birds");
            outside.transform.SetParent(transform, false);
            var wind = new GameObject("Wind");
            wind.transform.SetParent(outside.transform, false);
            weather = Source(wind, "Weather");
            birds = Source(outside, "Birds");
            windFilter = wind.AddComponent<AudioLowPassFilter>();
            outsideFilter = outside.AddComponent<AudioLowPassFilter>();
            swing = Source(garden.gameObject, "Swing", 21);
            wood = Source(cabinet.gameObject, radius: 16);
            voice = Source(gameObject);
            drone = Source(gameObject, "Echo");
            effects = Source(gameObject);
        }

        public void Mix(bool indoors, float echo, bool reading, bool calling)
        {
            float level = SettingsManager.Current.sfxVolume;
            float air = level * (indoors ? .21f : 1f) * (reading || calling ? .48f : 1f);
            weather.volume = air * .18f;
            birds.volume = air * .085f * (1 - echo);
            swing.volume = air * .35f;
            drone.volume = level * echo * (calling ? .017f : .07f);
            windFilter.cutoffFrequency = Mathf.Lerp(indoors ? 460 : 1200, 380, echo);
            outsideFilter.cutoffFrequency = Mathf.Lerp(indoors ? 1260 : 14500, 540, echo);
            if (paused == reading) return;
            paused = reading;
            if (paused) voice.Pause(); else voice.UnPause();
        }

        public void Cue(string id)
        {
            var source = id == "Wood" || id == "Drawer" ? wood : effects;
            source.PlayOneShot(Clip(id), SettingsManager.Current.sfxVolume * (id == "Bus" ? .64f : .94f));
        }

        public float Speak(string id)
        {
            voice.Stop();
            voice.clip = Clip(id);
            voice.volume = SettingsManager.Current.sfxVolume * (id == "Static" ? .36f : .96f);
            voice.Play();
            return voice.clip.length;
        }
    }
}
