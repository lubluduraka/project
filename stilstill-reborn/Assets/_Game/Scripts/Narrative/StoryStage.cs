using System.Collections;
using System.Collections.Generic;
using MistAndEcho.Core;
using MistAndEcho.UI;
using UnityEngine;

namespace MistAndEcho.Narrative
{
    /// <summary>
    /// One place of the story: its points, its held gestures and its conversations.
    /// A stage never touches fog, HUD or the save file directly, it asks the chapter hub.
    /// </summary>
    public abstract class StoryStage : MonoBehaviour
    {
        public ChapterOneController chapter;
        public Light[] lamps = new Light[0];
        float[] lampPower;

        protected GameStateManager S => chapter.state;
        protected Vector3 P => chapter.mover.transform.position;
        protected Vector3 Local => transform.InverseTransformPoint(P);
        public bool Echo => chapter.echoController.IsEchoActive;
        protected bool Has(string key) => S.HasStoryFlag(key);
        protected bool Set(string key) => S.SetStoryFlag(key);
        protected static bool En => SettingsManager.Current.languageCode == "en";
        protected static string T(string ru, string en) => En ? en : ru;

        /// <summary>The player is inside this stage and the story has reached it.</summary>
        public abstract bool Here { get; }
        /// <summary>A full-screen page of this stage is open. The HUD steps aside.</summary>
        public virtual bool Modal => false;
        public virtual bool Inside => false;
        public virtual bool Sheltered => Inside;
        public virtual string Goal() => null;
        public virtual string Checkpoint() => null;
        public virtual bool Restore(string key, out Vector3 point, out float yaw)
        {
            point = default; yaw = 0;
            return false;
        }
        protected virtual bool Open(StoryPoint point) => true;
        protected virtual string Words(StoryPoint point) => T(point.prompt, point.promptEn);
        protected virtual void Begin(StoryPoint point) { }
        protected virtual void Hold(StoryPoint point, float progress) { }
        protected virtual void Released(StoryPoint point, float progress) { }
        protected abstract void Done(StoryPoint point);
        protected virtual void Tick() { }

        protected virtual void Start()
        {
            lampPower = new float[lamps.Length];
            for (int i = 0; i < lamps.Length; i++) if (lamps[i]) lampPower[i] = lamps[i].intensity;
            PrepareSound();
        }

        protected virtual void Update()
        {
            if (!chapter || !chapter.mover) return;
            FadeLamps();
            bool paused = Paused;
            PauseSound(paused);
            if (paused) { Drop(); return; }
            TickHold();
            Tick();
        }

        protected virtual void OnDisable() => Drop();

        public bool Paused => Time.timeScale <= 0 || MainMenuSession.IsMenuBlockingGameplay ||
                              UIOverlayGate.IsLocked(chapter.overlay);

        // ---- Lamps ---------------------------------------------------------------------------
        protected virtual float LampLevel(int index) => 1;
        void FadeLamps()
        {
            for (int i = 0; i < lamps.Length; i++)
            {
                var lamp = lamps[i];
                if (!lamp) continue;
                float level = ChapterOneAtmosphere.LampFade(lamp, P) * LampLevel(i);
                if (lamp.enabled != level > .002f) lamp.enabled = level > .002f;
                if (level > .002f) lamp.intensity = lampPower[i] * level;
            }
        }

        // ---- Held gestures -------------------------------------------------------------------
        StoryPoint active;
        readonly Dictionary<string, float> progress = new();
        public StoryPoint Active => active;
        public bool Reaching => active;
        public Vector3 Contact => active.Contact;
        public float ActionProgress => active && active.hold > 0 ? Mathf.Clamp01(progress.GetValueOrDefault(active.id)) :
            chapter.sensor.CurrentTarget is StoryPoint point && point.stage == this ? chapter.sensor.ContactProgress : 0;

        public bool Offers(StoryPoint point) => Here && !active && !Paused && !chapter.ChoosingStage && Open(point);

        public string PromptFor(StoryPoint point)
        {
            string words = Words(point);
            if (point.needsEcho && !Echo) return "Q + E · " + words;
            return point.hold > 0 ? T("Держать E · ", "Hold E · ") + words : words;
        }

        public void Use(StoryPoint point)
        {
            if (!chapter.mover.IsGrounded) return;
            if (point.needsEcho && !Echo)
            {
                Hint(T("Сначала — вслушаться. [Q]", "Listen first. [Q]"));
                return;
            }
            if (point.hold <= 0)
            {
                Done(point);
                return;
            }
            if (!chapter.mover.InteractHeld) return;
            active = point;
            chapter.sensor.SuppressInteractionMove();
            Begin(point);
        }

        void TickHold()
        {
            // A half-turned key does not jump back when the hand lets go: it settles.
            if (progress.Count > 0)
            {
                foreach (var point in settling)
                {
                    if (point == active || !progress.TryGetValue(point.id, out float value) || value <= 0) continue;
                    value = Mathf.Max(0, value - Time.deltaTime * .42f / Mathf.Max(.4f, point.hold));
                    progress[point.id] = value;
                    Released(point, value);
                }
            }
            if (!active) return;
            if (!active.isActiveAndEnabled || active.needsEcho && !Echo || !chapter.mover.InteractHeld ||
                !chapter.sensor.CanContinueAction(active))
            {
                Drop();
                return;
            }
            chapter.sensor.SuppressInteractionMove();
            if (!chapter.sensor.CanAdvanceAction) return;
            if (!settling.Contains(active)) settling.Add(active);
            float now = progress.GetValueOrDefault(active.id) + Time.deltaTime / active.hold;
            progress[active.id] = now;
            Hold(active, Mathf.Clamp01(now));
            if (now < 1) return;
            var finished = active;
            active = null;
            settling.Remove(finished);
            progress.Remove(finished.id);
            Done(finished);
        }
        readonly List<StoryPoint> settling = new();
        void Drop() => active = null;

        // ---- Sound ---------------------------------------------------------------------------
        AudioSource voice, bed, effects;
        readonly List<AudioSource> loops = new();
        bool silent;
        void PrepareSound()
        {
            voice = Channel("Voice", "Voice", 0);
            bed = Channel("Static", "SFX", 0);
            effects = Channel("Hands", "SFX", 0);
            bed.loop = true;
        }

        protected AudioSource Channel(string title, string bus, float spatial, Vector3? at = null, float near = 2, float far = 22)
        {
            var owner = new GameObject(name + " · " + title);
            owner.transform.SetParent(transform, false);
            owner.transform.position = at ?? transform.position;
            var source = owner.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.dopplerLevel = 0;
            source.spatialBlend = spatial;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = near;
            source.maxDistance = far;
            VeilAudio.Route(source, bus);
            return source;
        }

        protected AudioSource Loop(string clip, Vector3 at, float volume, float near, float far, float pitch = 1, float lowpass = 0)
        {
            var source = Channel(clip, "Ambience", 1, at, near, far);
            source.clip = Resources.Load<AudioClip>(clip);
            source.loop = true;
            source.pitch = pitch;
            source.volume = volume;
            if (lowpass > 0) source.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency = lowpass;
            if (source.clip)
            {
                source.time = Mathf.Repeat(at.x * 1.7f + at.z, source.clip.length);
                source.Play();
            }
            loops.Add(source);
            return source;
        }

        void PauseSound(bool pause)
        {
            if (silent == pause) return;
            silent = pause;
            foreach (var source in new[] { voice, bed, effects })
                if (pause) source.Pause(); else source.UnPause();
        }

        protected void Fx(string clip, float gain = .5f)
        {
            var sound = Resources.Load<AudioClip>(clip.Contains("/") ? clip : "Chapter01/" + clip);
            if (sound) effects.PlayOneShot(sound, SettingsManager.Current.sfxVolume * gain);
        }

        protected void FxAt(string clip, Vector3 at, float gain = .7f, float pitch = 1, float far = 26)
        {
            var sound = Resources.Load<AudioClip>(clip.Contains("/") ? clip : "Chapter01/" + clip);
            if (!sound) return;
            var source = Channel("Cue", "SFX", 1, at, 2.2f, far);
            source.pitch = pitch;
            source.PlayOneShot(sound, SettingsManager.Current.sfxVolume * gain);
            Destroy(source.gameObject, sound.length / Mathf.Max(.1f, pitch) + .3f);
        }

        // ---- Conversations -------------------------------------------------------------------
        protected enum Tone { Voice, Radio, Tape, Written }
        Coroutine scene;
        bool speaking;
        public bool Speaking => speaking;
        public bool HandOnRadio { get; private set; }
        protected bool Busy => speaking;

        protected void Play(IEnumerator lines)
        {
            if (scene != null)
            {
                StopCoroutine(scene);
                options = null;
                voice.Stop();
                bed.Stop();
                HandOnRadio = false;
            }
            scene = StartCoroutine(Run(lines));
        }

        IEnumerator Run(IEnumerator lines)
        {
            while (chapter.IsCalling || Paused) yield return null;
            speaking = true;
            yield return lines;
            speaking = HandOnRadio = false;
            if (bed) bed.Stop();
            scene = null;
        }

        protected IEnumerator Wait(float seconds)
        {
            while (seconds > 0)
            {
                yield return null;
                if (!Paused) seconds -= Time.deltaTime;
            }
        }

        protected void Radio(bool on)
        {
            if (HandOnRadio == on) return;
            HandOnRadio = on;
            VeilAudio.PushToTalk(effects, !on);
            if (on)
            {
                bed.clip = Resources.Load<AudioClip>("Chapter01/Static");
                bed.volume = SettingsManager.Current.sfxVolume * .035f;
                bed.Play();
            }
            else bed.Stop();
        }

        protected IEnumerator Say(string who, string ru, string en, Tone tone = Tone.Voice, string clip = null, float pause = .55f)
        {
            string words = T(ru, en);
            float seconds = Mathf.Clamp(1.05f + words.Length * .058f, 2f, 8.5f);
            var recording = clip != null && !En ? Resources.Load<AudioClip>(clip) : null;
            if (tone == Tone.Radio) VeilAudio.PushToTalk(effects);
            if (recording)
            {
                VeilAudio.Receiver(voice, tone != Tone.Voice);
                voice.clip = recording;
                voice.volume = SettingsManager.Current.sfxVolume * .92f;
                voice.Play();
                seconds = recording.length + .1f;
            }
            else if (tone is Tone.Radio or Tone.Tape)
            {
                // The words are written, the line itself is heard: its breath rises with the sentence.
                bed.volume = SettingsManager.Current.sfxVolume * .085f;
            }
            if (tone == Tone.Written) chapter.Write(words, seconds);
            else chapter.dialogueManager.ShowTransientSubtitle(words, Who(who), seconds);
            yield return Wait(seconds);
            // Audio and game time can diverge (pause, delayed playback, capture).
            // A take belongs to this line, never to the next scene.
            while (recording && (voice.isPlaying || Paused)) yield return null;
            if (bed.isPlaying) bed.volume = SettingsManager.Current.sfxVolume * .035f;
            yield return Wait(pause);
        }

        static string Who(string who) => !En ? who : who switch
        {
            "Даниэль" => "Daniel", "Нора" => "Nora", "Элис" => "Alice", "Дежурный" => "Attendant", _ => who
        };

        protected void Thought(string ru, string en, float seconds = 0)
        {
            string words = T(ru, en);
            chapter.dialogueManager.ShowTransientSubtitle(words, T("Даниэль", "Daniel"),
                seconds > 0 ? seconds : Mathf.Clamp(1.05f + words.Length * .058f, 2.2f, 7f));
        }
        protected void Hint(string words) => chapter.dialogueManager.ShowTransientSubtitle(words, "", 1.9f);

        // ---- Spoken choices ------------------------------------------------------------------
        string[] options;
        int picked = -1;
        public bool Choosing => options != null;
        public string ReplyHint
        {
            get
            {
                if (options == null) return null;
                var text = new System.Text.StringBuilder();
                for (int i = 0; i < options.Length; i++)
                    if (options[i] != null) text.Append(text.Length > 0 ? "\n" : "").Append('[').Append(i + 1).Append("]  ").Append(options[i]);
                return text.ToString();
            }
        }

        protected IEnumerator Choose(params string[] lines)
        {
            options = lines;
            picked = -1;
            while (picked < 0)
            {
                yield return null;
                var keyboard = UnityEngine.InputSystem.Keyboard.current;
                if (Paused || keyboard == null) continue;
                for (int i = 0; i < lines.Length; i++)
                    if (lines[i] != null && (keyboard[UnityEngine.InputSystem.Key.Digit1 + i].wasPressedThisFrame ||
                                             keyboard[UnityEngine.InputSystem.Key.Numpad1 + i].wasPressedThisFrame)) picked = i;
            }
            options = null;
        }
        protected int Picked => picked;

        protected void Save(NotebookSpread? page = null)
        {
            if (page.HasValue) chapter.Mark(page.Value);
            chapter.SaveCheckpoint();
        }
    }
}
