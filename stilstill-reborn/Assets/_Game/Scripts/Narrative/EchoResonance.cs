using MistAndEcho.Player;
using MistAndEcho.UI;
using UnityEngine;

namespace MistAndEcho.Narrative
{
    /// <summary>
    /// Q is not a switch, it is listening. The past comes out in a wave from the one who remembers,
    /// the rain holds its breath, and the ash leans toward the nearest thing nobody wrote down.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed partial class EchoResonance : MonoBehaviour
    {
        [field: Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
        public static EchoResonance Current { get; private set; }
        static readonly int Wave = Shader.PropertyToID("_EchoWave");

        ChapterOneController chapter;
        MemoryFlashController echo;
        EchoTrace[] traces;
        Vector3 origin;
        float radius = 9999, since;
        EchoTrace nearest;
        ParticleSystem ash;
        ParticleSystem.Particle[] flakes;
        AudioSource pull, moment;

        public bool Active => echo && echo.IsEchoActive;
        public float Blend => echo ? echo.EchoBlend : 0;
        public float Radius => radius;
        public EchoTrace Nearest => nearest;
        /// <summary>A stage may name what matters most right now: the ash goes there first.</summary>
        public Vector3? Focus { get; set; }

        internal void Setup(ChapterOneController owner)
        {
            Current = this;
            chapter = owner;
            echo = owner.echoController;
            traces = FindObjectsByType<EchoTrace>();
            foreach (var trace in traces) trace.Seen = owner.state.HasStoryFlag("Trace_" + trace.id);
            Shader.SetGlobalVector(Wave, new Vector4(0, 0, 0, 9999));
            pull = Source("Resonance", 1);
            pull.clip = Resources.Load<AudioClip>("Chapter01/Echo");
            pull.loop = true;
            pull.rolloffMode = AudioRolloffMode.Linear;
            pull.minDistance = 3;
            pull.maxDistance = 46;
            pull.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency = 1500;
            moment = Source("Remembered sound", 1);
            moment.rolloffMode = AudioRolloffMode.Linear;
            moment.minDistance = 2.5f;
            moment.maxDistance = 26;
            moment.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency = 3100;
            moment.gameObject.AddComponent<AudioReverbFilter>().reverbPreset = AudioReverbPreset.Hallway;
            CreateAsh();
        }

        AudioSource Source(string title, float spatial)
        {
            var source = new GameObject(title).AddComponent<AudioSource>();
            source.transform.SetParent(transform, false);
            source.playOnAwake = false;
            source.spatialBlend = spatial;
            source.dopplerLevel = 0;
            VeilAudio.Route(source, "SFX");
            return source;
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
            Shader.SetGlobalVector(Wave, new Vector4(0, 0, 0, 9999));
        }

        void Update()
        {
            if (!chapter || !chapter.mover || Time.timeScale <= 0) return;
            Vector3 player = chapter.mover.transform.position;
            if (Active)
            {
                if (since <= 0) { origin = player + Vector3.up * 1.2f; radius = 0; }
                since += Time.deltaTime;
                // The first metres are slow enough to see, the horizon comes quickly after.
                radius = Mathf.Min(600, radius + Time.deltaTime * (7 + since * since * 30));
            }
            else since = 0;
            Shader.SetGlobalVector(Wave, new Vector4(origin.x, origin.y, origin.z, Active || Blend > 0 ? radius : 9999));

            EchoTrace best = null;
            float bestDistance = 70;
            bool free = !UIOverlayGate.IsLocked(chapter.overlay) && !chapter.IsCalling;
            foreach (var trace in traces)
            {
                if (!trace || !trace.isActiveAndEnabled) continue;
                Vector3 at = trace.moving ? trace.moving.position : trace.transform.position;
                float distance = Vector3.Distance(player, at);
                if (distance > 90 && trace != nearest) continue;
                if (trace.Tick(chapter, Active, player, radius) && !string.IsNullOrEmpty(trace.clip)) Sound(trace, at);
                if (Active && !trace.Seen && trace.Pulling && distance < trace.near && radius > distance && since > .8f && free) Notice(trace);
                if (trace.Pulling && !trace.unstable && distance < bestDistance) { best = trace; bestDistance = distance; }
            }
            nearest = best;
            Lean(player);
        }

        void Sound(EchoTrace trace, Vector3 at)
        {
            var clip = Resources.Load<AudioClip>(trace.clip);
            if (!clip) return;
            moment.transform.position = at + Vector3.up;
            moment.pitch = trace.pitch;
            moment.PlayOneShot(clip, trace.gain * SettingsManager.Current.sfxVolume);
        }

        void Notice(EchoTrace trace)
        {
            if (chapter.dialogueManager.IsDialogueActive || chapter.StageBusy) return;
            trace.Seen = true;
            chapter.state.SetStoryFlag("Trace_" + trace.id);
            string words = SettingsManager.Current.languageCode == "en" ? trace.thoughtEn : trace.thought;
            if (!string.IsNullOrEmpty(words))
                chapter.dialogueManager.ShowTransientSubtitle(words, SettingsManager.Current.languageCode == "en" ? "Daniel" : "Даниэль",
                    Mathf.Clamp(1.1f + words.Length * .058f, 2.4f, 7));
        }

        // ---- Ash that knows the way ------------------------------------------------------------
        void CreateAsh()
        {
            var owner = new GameObject("Resonant ash");
            owner.transform.SetParent(transform, false);
            ash = owner.AddComponent<ParticleSystem>();
            ash.Stop();
            var main = ash.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 4.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0, .12f);
            main.startSize = new ParticleSystem.MinMaxCurve(.010f, .032f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1, .74f, .42f, .85f), new Color(.72f, .70f, .66f, .6f));
            main.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
            main.maxParticles = 160;
            var emission = ash.emission;
            emission.rateOverTime = 0;
            var shape = ash.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 3.4f;
            var fade = ash.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .22f), new GradientAlphaKey(1, .7f), new GradientAlphaKey(0, 1) });
            fade.color = gradient;
            var noise = ash.noise;
            noise.enabled = true;
            noise.strength = .16f;
            noise.frequency = .5f;
            var view = owner.GetComponent<ParticleSystemRenderer>();
            view.material = new Material(Shader.Find("Legacy Shaders/Particles/Alpha Blended")) { mainTexture = Flake() };
            view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            flakes = new ParticleSystem.Particle[160];
            ash.Play();
        }

        float owed;
        /// <summary>A few flakes come loose from whatever the hand is on.</summary>
        internal void Shed(Vector3 at, Vector3 spread, float perSecond)
        {
            owed += perSecond * Time.deltaTime;
            for (; owed >= 1; owed--)
            {
                var from = Random.insideUnitSphere;
                ash.Emit(new ParticleSystem.EmitParams
                {
                    position = at + Vector3.Scale(from, spread), velocity = from * .12f + Vector3.up * .09f,
                    startSize = Random.Range(.008f, .022f), startLifetime = Random.Range(.9f, 1.8f), rotation = Random.Range(0, 360f)
                }, 1);
            }
        }

        static Texture2D Flake()
        {
            // A torn, soft speck, not a disc.
            const int n = 32;
            var texture = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "Ash" };
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float u = (x - 15.5f) / 15.5f, v = (y - 15.5f) / 15.5f, angle = Mathf.Atan2(v, u);
                float edge = .62f + .22f * Mathf.Sin(angle * 3 + .7f) + .12f * Mathf.Sin(angle * 7);
                float alpha = Mathf.Clamp01((edge - Mathf.Sqrt(u * u + v * v)) * 3.2f);
                texture.SetPixel(x, y, new Color(1, 1, 1, alpha));
            }
            texture.Apply();
            return texture;
        }

        void Lean(Vector3 player)
        {
            var emission = ash.emission;
            emission.rateOverTime = Active ? 30 : 0;
            ash.transform.position = player + Vector3.up * 1.15f;
            Vector3? goal = Focus ?? (nearest ? nearest.transform.position + Vector3.up * 1.1f : (Vector3?)null);
            Focus = null;
            float volume = 0;
            if (goal.HasValue)
            {
                float distance = Vector3.Distance(goal.Value, player);
                volume = Active ? .34f * Mathf.Clamp01(1.15f - distance / 46) : 0;
                pull.transform.position = goal.Value;
                int count = ash.GetParticles(flakes);
                float step = 1 - Mathf.Exp(-1.6f * Time.deltaTime);
                for (int i = 0; i < count; i++)
                {
                    Vector3 way = goal.Value - flakes[i].position;
                    float reach = Mathf.Clamp(way.magnitude, .1f, 3);
                    flakes[i].velocity = Vector3.Lerp(flakes[i].velocity, way.normalized * (.35f + reach * .42f), step);
                }
                ash.SetParticles(flakes, count);
            }
            float wanted = volume * SettingsManager.Current.sfxVolume;
            pull.volume = Mathf.MoveTowards(pull.volume, wanted, Time.deltaTime * .5f);
            if (pull.volume > .001f && !pull.isPlaying) pull.Play();
            else if (pull.volume <= .001f && pull.isPlaying) pull.Pause();
        }
    }
}
