using MistAndEcho.UI;
using UnityEngine;

namespace MistAndEcho.Narrative
{
    // Voices and the portable radio stay with the listener; wood, swing, clock, and stream are spatial 3D cues.
    public sealed class ChapterOneSound : MonoBehaviour
    {
        AudioSource weather, birds, swing, drone, voice, wood, effects, clock, lakeStream, eastStream;
        AudioLowPassFilter windFilter, outsideFilter;
        bool paused;
        static AudioClip Clip(string id) => Resources.Load<AudioClip>("Chapter01/" + id);

        static AudioSource Source(GameObject owner, string loop = null, float radius = 0, float minDist = 3f)
        {
            var s = owner.AddComponent<AudioSource>();
            s.playOnAwake = false;
            if (radius > 0)
            {
                s.spatialBlend = 1;
                s.rolloffMode = AudioRolloffMode.Linear;
                s.minDistance = minDist;
                s.maxDistance = radius;
            }
            if (loop != null)
            {
                var c = Clip(loop);
                if (c)
                {
                    s.clip = c;
                    s.volume = 0;
                    s.loop = true;
                    s.Play();
                }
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

            var clockGo = new GameObject("WallClockAudio");
            clockGo.transform.SetParent(transform, false);
            clockGo.transform.position = new Vector3(4.35f, 2.05f, 49.68f);
            clock = Source(clockGo, "ClockTick", 12f, 1.8f);

            var lakeGo = new GameObject("LakeStreamAudio");
            lakeGo.transform.SetParent(transform, false);
            lakeGo.transform.position = new Vector3(21f, 0.2f, -79f);
            lakeStream = Source(lakeGo, "Stream", 34f, 6f);

            var eastGo = new GameObject("EastStreamAudio");
            eastGo.transform.SetParent(transform, false);
            eastGo.transform.position = new Vector3(28f, 0.2f, 29f);
            eastStream = Source(eastGo, "Stream", 28f, 5f);
        }

        public void Mix(bool indoors, float echo, bool reading, bool calling)
        {
            float sfx = SettingsManager.Current.sfxVolume;
            float music = SettingsManager.Current.musicVolume;
            float airMusic = music * (indoors ? .21f : 1f) * (reading || calling ? .48f : 1f);
            float airSfx = sfx * (indoors ? .21f : 1f) * (reading || calling ? .48f : 1f);
            if (weather) weather.volume = airMusic * .18f;
            if (birds) birds.volume = airMusic * .085f * (1 - echo);
            if (swing) swing.volume = airSfx * .35f;
            if (drone) drone.volume = music * echo * (calling ? .017f : .07f);
            if (lakeStream) lakeStream.volume = airMusic * .16f * (1 - echo * 0.5f);
            if (eastStream) eastStream.volume = airMusic * .20f * (1 - echo * 0.4f);
            if (clock)
            {
                // Time stalls quietly while holding Q.
                float tickGate = echo > 0.35f ? 0f : (1f - echo / 0.35f);
                clock.volume = sfx * (indoors ? .36f : .05f) * (calling || reading ? .45f : 1f) * tickGate;
            }
            if (windFilter) windFilter.cutoffFrequency = Mathf.Lerp(indoors ? 460 : 1200, 380, echo);
            if (outsideFilter) outsideFilter.cutoffFrequency = Mathf.Lerp(indoors ? 1260 : 14500, 540, echo);
            if (paused == reading) return;
            paused = reading;
            if (paused) voice.Pause(); else voice.UnPause();
        }

        public void Cue(string id)
        {
            var clip = Clip(id);
            if (!clip) return;
            var source = id == "Wood" || id == "Drawer" ? wood : effects;
            float mult = id == "Bus" ? .64f : id == "TitleChord" ? .58f : .94f;
            float level = id == "TitleChord" ? SettingsManager.Current.musicVolume : SettingsManager.Current.sfxVolume;
            source.PlayOneShot(clip, level * mult);
        }

        public void PlayEchoToggle(bool entering)
        {
            var clip = Clip(entering ? "EchoEnter" : "EchoExit");
            if (clip) effects.PlayOneShot(clip, SettingsManager.Current.sfxVolume * .34f);
        }

        public void PlayPickup()
        {
            var clip = Clip("Pickup");
            if (clip) effects.PlayOneShot(clip, SettingsManager.Current.sfxVolume * .52f);
        }

        public void PlayRadioClick()
        {
            var clip = Clip("RadioClick");
            if (clip) effects.PlayOneShot(clip, SettingsManager.Current.sfxVolume * .55f);
        }

        public void PlayFloorThud()
        {
            var clip = Clip("FloorThud");
            if (clip && wood) wood.PlayOneShot(clip, SettingsManager.Current.sfxVolume * .62f);
        }

        public void PlayTitleChord()
        {
            var clip = Clip("TitleChord");
            if (clip) effects.PlayOneShot(clip, SettingsManager.Current.musicVolume * .60f);
        }

        public void PlayCrowAt(Vector3 worldPos)
        {
            var clip = Clip("Crow");
            if (!clip) return;
            var go = new GameObject("CrowCue");
            go.transform.position = worldPos;
            var src = go.AddComponent<AudioSource>();
            src.spatialBlend = 1f;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.minDistance = 8f;
            src.maxDistance = 68f;
            src.PlayOneShot(clip, SettingsManager.Current.sfxVolume * .55f);
            Destroy(go, clip.length + 0.5f);
        }

        public float Speak(string id)
        {
            var clip = Clip(id);
            if (!clip) return 2.4f;
            voice.Stop();
            voice.clip = clip;
            voice.volume = SettingsManager.Current.sfxVolume * (id == "Static" ? .36f : .96f);
            voice.Play();
            return clip.length;
        }
    }
}
