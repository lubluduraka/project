using MistAndEcho.UI;
using UnityEngine;

namespace MistAndEcho.Narrative
{
    // Voices and the portable radio stay with the listener; wood, swing, clock, and stream are spatial 3D cues.
    public sealed partial class ChapterOneSound : MonoBehaviour
    {
        AudioSource weather, birds, swing, drone, voice, wood, effects, clock, lakeStream, eastStream;
        AudioLowPassFilter windFilter, outsideFilter;
        AudioSource score;
        float scoreGain, duck = 1, voiceGain;
        bool paused;
        static AudioClip Clip(string id) => Resources.Load<AudioClip>("Chapter01/" + id);

        static AudioSource Source(GameObject owner, string loop = null, float radius = 0, float minDist = 3f, string bus = null)
        {
            var s = owner.AddComponent<AudioSource>();
            s.playOnAwake = false;
            VeilAudio.Route(s, bus ?? (loop != null ? "Ambience" : "SFX"));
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
            var receiver = new GameObject("Receiver");
            receiver.transform.SetParent(transform,false);
            voice = Source(receiver, bus: "Voice");
            score = Source(gameObject, bus: "Music");
            drone = Source(gameObject, "Echo");
            effects = Source(gameObject);

            var clockGo = new GameObject("WallClockAudio");
            var dial = GameObject.Find("WallClock");
            clockGo.transform.SetParent(dial ? dial.transform : transform, false);
            if (!dial) clockGo.transform.position = new Vector3(4.35f, 2.05f, 49.68f);
            clock = Source(clockGo, "ClockTick", 12f, 1.8f);

            var lakeGo = new GameObject("LakeStreamAudio");
            lakeGo.transform.SetParent(transform, false);
            lakeGo.transform.position = new Vector3(21f, 0.2f, -79f);
            lakeStream = Source(lakeGo, "Stream", 34f, 6f);

            var eastGo = new GameObject("EastStreamAudio");
            eastGo.transform.SetParent(transform, false);
            eastGo.transform.position = new Vector3(28f, 0.2f, 29f);
            eastStream = Source(eastGo, "Stream", 28f, 5f);
            if (eastStream.clip) eastStream.time = eastStream.clip.length * .43f;
        }

        public void Mix(bool indoors, float echo, bool reading, bool calling)
        {
            float sfx = SettingsManager.Current.sfxVolume;
            float music = SettingsManager.Current.musicVolume;
            duck = Mathf.MoveTowards(duck, calling || voice.isPlaying ? .32f : 1f, Time.unscaledDeltaTime * 2.8f);
            score.volume = music * scoreGain * duck;
            voice.volume = sfx * voiceGain;
            float dt = Time.unscaledDeltaTime;
            float dry = air ? air.dry : 0;
            float rain = air ? air.Rain : 1;
            shelter = Mathf.MoveTowards(shelter, indoors ? 1 : air && air.UnderRoof ? .54f : 0, dt * 1.65f);
            hush = Mathf.MoveTowards(hush, station && station.PumpsStopped ? 0 : 1, dt * 2.4f);
            seep = Mathf.MoveTowards(seep, reading || calling ? .43f : 1, dt * 2.25f);
            float airSfx = sfx * Mathf.Lerp(1,.24f,shelter) * seep * hush;
            RainOnSurfaces(indoors, reading, sfx * seep, rain);
            if (weather) weather.volume = airSfx * .18f * rain;
            if (birds) birds.volume = airSfx * Mathf.Lerp(.085f,.155f,dry) * (1 - echo);
            if (swing) swing.volume = airSfx * .35f * (1 - echo);
            if (drone) drone.volume = sfx * echo * hush * (calling ? .017f : .07f);
            if (lakeStream) lakeStream.volume = airSfx * .16f * (1 - echo * 0.5f);
            if (eastStream) eastStream.volume = airSfx * .20f * (1 - echo * 0.4f);
            if (clock)
            {
                // Time stalls quietly while holding Q.
                float tickGate = echo > 0.35f ? 0f : (1f - echo / 0.35f);
                clock.volume = sfx * (indoors ? .36f : .05f) * (calling || reading ? .45f : 1f) * tickGate;
            }
            if (windFilter) windFilter.cutoffFrequency = Mathf.Lerp(Mathf.Lerp(2200,475,shelter),380,echo);
            if (outsideFilter) outsideFilter.cutoffFrequency = Mathf.Lerp(Mathf.Lerp(14500,1260,shelter),540,echo);
            if (paused == reading) return;
            paused = reading;
            if (paused) { voice.Pause(); score.Pause(); }
            else { voice.UnPause(); score.UnPause(); }
        }

        public void Cue(string id)
        {
            var clip = Clip(id);
            if (!clip) return;
            var source = id == "Wood" || id == "Drawer" ? wood : effects;
            float mult = id == "Bus" ? .64f : .94f;
            source.PlayOneShot(clip, SettingsManager.Current.sfxVolume * mult);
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

        public float PlayRadioClick(bool release = false) => VeilAudio.PushToTalk(effects, release);

        public void PlayFloorThud()
        {
            var clip = Clip("FloorThud");
            if (clip && wood) wood.PlayOneShot(clip, SettingsManager.Current.sfxVolume * .62f);
        }

        public void PlayScore(string beat)
        {
            // Optional original stems; until supplied use the existing single accent.
            var clip = Resources.Load<AudioClip>("Music/" + beat) ?? Clip("TitleChord");
            if (!clip || (score.isPlaying && score.clip == clip)) return;
            scoreGain = beat switch { "Discovery" => .38f, "Call" => .27f, "Transition" => .60f, _ => .4f };
            score.clip = clip;
            score.volume = SettingsManager.Current.musicVolume * scoreGain * duck;
            score.Play();
        }

        public void PlayCrowAt(Vector3 worldPos) => PlayAt("Crow", worldPos);

        public void PlayAt(string id, Vector3 worldPos)
        {
            var clip = Clip(id);
            if (!clip) return;
            var go = new GameObject(id + "Cue");
            go.transform.position = worldPos;
            var src = go.AddComponent<AudioSource>();
            VeilAudio.Route(src,"SFX");
            src.spatialBlend = 1f;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.minDistance = 8f;
            src.maxDistance = 68f;
            src.PlayOneShot(clip, SettingsManager.Current.sfxVolume * .55f);
            Destroy(go, clip.length + 0.5f);
        }

        public bool Speaking => voice && voice.isPlaying;
        public void StopVoice() => voice.Stop();

        public float Speak(string id)
        {
            voice.Stop();
            if (id == "RadioClick") return PlayRadioClick();
            // Keep the original three-second receiver search on arrival and checkpoint resume.
            var clip = Clip(id);
            if (!clip) return 2.4f;
            VeilAudio.Receiver(voice,id.StartsWith("Nora"));
            voice.clip = clip;
            voiceGain = id == "Static" ? .36f : .96f;
            voice.volume = SettingsManager.Current.sfxVolume * voiceGain;
            voice.Play();
            return id == "Static" ? Mathf.Min(3f, clip.length) : clip.length;
        }
    }
}
