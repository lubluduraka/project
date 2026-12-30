using MistAndEcho.Player;
using MistAndEcho.UI;
using UnityEngine;

namespace MistAndEcho.Narrative
{
    /// <summary>
    /// Q is not a switch, it is listening. The past comes out in a wave from the one who remembers,
    /// the rain holds its breath, and the ash leans toward the nearest thing nobody wrote down.
    /// </summary>
    [DefaultExecutionOrder(-50), Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public sealed partial class EchoResonance : MonoBehaviour
    {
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
        AudioSource pull;
        readonly AudioSource[] moments = new AudioSource[3];
        readonly EchoTrace[] sounding = new EchoTrace[3];
        int nextMoment;
        EchoTrace garden, chalk;
        internal EchoTrace Garden => garden;
        internal bool ChalkVisible => chalk && (chalk.Playing || Time.time < chalkUntil);
        float chalkUntil;
        GroundImprints marks;
        Material ashMaterial;
        Texture2D ashTexture;

        public bool Active => echo && echo.IsEchoActive;
        public float Blend => echo ? echo.EchoBlend : 0;
        public Vector3 Origin => origin;
        public float Radius => radius;
        public float Front(Vector3 at) => radius - Vector3.Distance(at, origin);
        public EchoTrace Nearest => nearest;
        /// <summary>A stage may name what matters most right now: the ash goes there first.</summary>
        public Vector3? Focus { get; set; }

        internal void Setup(ChapterOneController owner)
        {
            Current = this;
            chapter = owner;
            echo = owner.echoController;
            // An optional sound, attached to the existing roadside bicycle. No UI or item.
            foreach (var cue in FindObjectsByType<HomeObservation>())
                if (cue.observationFlag == "SawBicycle" && !cue.TryGetComponent<EchoTrace>(out _))
                {
                    var bell = cue.gameObject.AddComponent<EchoTrace>();
                    bell.id = "road_bell";
                    bell.requires = "SawBicycle,ReturnWalk,PhotoHung";
                    bell.clip = "Post/Bell";
                    bell.gain = .3f;
                    bell.pitch = 1.32f;
                    bell.radius = 13;
                    bell.near = 9;
                }
            traces = FindObjectsByType<EchoTrace>();
            foreach (var trace in traces)
            {
                trace.Seen = owner.state.HasStoryFlag("Trace_" + trace.id);
                if (trace.swing) garden = trace;
                if (trace.id == "bank_chalk") chalk = trace;
            }
            Shader.SetGlobalVector(Wave, new Vector4(0, 0, 0, 9999));
            pull = Source("Resonance", 1);
            pull.clip = Resources.Load<AudioClip>("Chapter01/Echo");
            pull.loop = true;
            pull.rolloffMode = AudioRolloffMode.Linear;
            pull.minDistance = 3;
            pull.maxDistance = 46;
            pull.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency = 1500;
            pull.volume = 0;
            for (int i = 0; i < moments.Length; ++i)
            {
                var voice = moments[i] = Source("Remembered sound", 1);
                voice.rolloffMode = AudioRolloffMode.Linear;
                voice.minDistance = 2.5f;
                voice.maxDistance = 26;
                voice.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency = 3100;
            }
            marks = new GroundImprints();
            var boots = owner.mover.GetComponent<FootstepFoley>();
            if (boots) boots.GroundContact += marks.Step;
            CreateAsh();
            BindSwallow();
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
            if (paperStock) Destroy(paperStock);
            if (ashMaterial) Destroy(ashMaterial);
            if (ashTexture) Destroy(ashTexture);
            if (marks != null && chapter && chapter.mover && chapter.mover.TryGetComponent<FootstepFoley>(out var boots))
                boots.GroundContact -= marks.Step;
            marks?.Dispose();
            Shader.SetGlobalVector(Wave, new Vector4(0, 0, 0, 9999));
        }

        void Update()
        {
            if (!chapter || !chapter.mover || MainMenuSession.IsMenuBlockingGameplay) return;
            Vector3 player = chapter.mover.transform.position;
            marks.Draw(player);
            if (Time.timeScale <= 0) return;
            if (Active)
            {
                if (since <= 0) { origin = player + Vector3.up * 1.2f; radius = 0; }
                since += Time.deltaTime;
                // The first metres are slow enough to see, the horizon comes quickly after.
                radius = Mathf.Min(600, radius + Time.deltaTime * (7 + since * since * 30));
            }
            else since = 0;
            // Keep the last front while dissolving: a short tap must not reveal every
            // unreached form for one frame when the screen blend returns to zero.
            Shader.SetGlobalVector(Wave, new Vector4(origin.x, origin.y, origin.z, radius));
            EchoTrace best = null;
            float bestDistance = 70;
            bool free = !UIOverlayGate.IsLocked(chapter.overlay) && !chapter.IsCalling;
            foreach (var trace in traces)
            {
                if (!trace || !trace.isActiveAndEnabled) continue;
                Vector3 at = trace.At;
                float distance = Vector3.Distance(player, at);
                if (distance > 90 && trace != nearest && !trace.NeedsReset) continue;
                bool reached = (at - origin).sqrMagnitude <= radius * radius;
                bool arrived = trace.Tick(chapter, Active, distance, reached);
                if (arrived && !string.IsNullOrEmpty(trace.clip)) Sound(trace, at);
                if (arrived && trace == chalk && trace.forms.Length > 0) marks.DrawFish(trace.forms[0].transform);
                if (trace == chalk && trace.Playing) chalkUntil = Time.time + 4;
                if (trace.Playing && trace.Pulling && distance < trace.near && since > .8f && free) Notice(trace);
                if (trace.Pulling && !trace.unstable && distance < bestDistance) { best = trace; bestDistance = distance; }
            }
            if (garden && garden.Playing && since > 1.3f && (garden.At-player).sqrMagnitude < 49) gardenHeld = true;
            if (!Active && gardenHeld)
            {
                if (free && (garden.At-player).sqrMagnitude < 64) marks.LeaveSwing(garden.At);
                gardenHeld = false;
            }
            nearest = best;
            Paper(player);
            Lean(player);
            for (int i = 0; i < moments.Length; i++)
            {
                var trace = sounding[i];
                if (!trace || !moments[i].isPlaying) continue;
                if (trace.Playing) moments[i].transform.position = trace.At + Vector3.up;
                float volume = trace.Playing ? trace.gain * SettingsManager.Current.sfxVolume * (chapter.StageBusy ? .5f : 1) : 0;
                moments[i].volume = Mathf.MoveTowards(moments[i].volume, volume, Time.deltaTime * 1.2f);
                if (moments[i].volume == 0) moments[i].Stop();
            }
        }

        bool gardenHeld;
        void Sound(EchoTrace trace, Vector3 at)
        {
            var clip = Resources.Load<AudioClip>(trace.clip);
            if (!clip) return;
            // A second nearby trace must never move or repitch the first voice.
            int index = nextMoment++ % moments.Length;
            var moment = moments[index];
            sounding[index] = trace;
            moment.transform.position = at + Vector3.up;
            moment.pitch = trace.pitch;
            moment.clip = clip;
            moment.volume = trace.gain * SettingsManager.Current.sfxVolume;
            moment.Play();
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
            ashTexture = Flake();
            ashMaterial = new Material(Shader.Find("Legacy Shaders/Particles/Alpha Blended")) { mainTexture = ashTexture };
            view.sharedMaterial = ashMaterial;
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
            Vector3? goal = Focus ?? (nearest ? nearest.At + Vector3.up * 1.1f : (Vector3?)null);
            Focus = null;
            float volume = 0;
            if (goal.HasValue && (Active || ash.particleCount > 0))
            {
                float distance = Vector3.Distance(goal.Value, player);
                bool reached = (goal.Value - origin).sqrMagnitude <= radius * radius;
                volume = Active && reached ? .34f * Mathf.Clamp01(1.15f - distance / 46) : 0;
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
