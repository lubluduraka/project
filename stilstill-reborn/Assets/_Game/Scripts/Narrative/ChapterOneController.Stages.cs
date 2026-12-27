using MistAndEcho.Core;
using MistAndEcho.Player;
using MistAndEcho.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace MistAndEcho.Narrative
{
    // Everything after the lake, and the post office, lives in its own StoryStage.
    // The hub only knows which stage the player stands in.
    public sealed partial class ChapterOneController
    {
        StoryStage[] stages = System.Array.Empty<StoryStage>();
        VeilMoodDirector air;
        VeilMood mood;
        float moodAmount;

        public VeilMoodDirector Air => air;
        public StoryStage Stage
        {
            get
            {
                foreach (var stage in stages) if (stage && stage.isActiveAndEnabled && stage.Here) return stage;
                return null;
            }
        }
        public T Find<T>() where T : StoryStage
        {
            foreach (var stage in stages) if (stage is T found) return found;
            return null;
        }
        bool StageInside { get { var s = Stage; return s && s.Inside; } }
        bool StageSheltered { get { var s = Stage; return s && s.Sheltered; } }
        bool StageModal { get { foreach (var s in stages) if (s && s.Modal) return true; return false; } }
        // A radio conversation can outlive the area where it started.
        internal StoryStage ChoosingStage
        {
            get
            {
                foreach (var s in stages) if (s && s.isActiveAndEnabled && s.Choosing) return s;
                return null;
            }
        }
        bool StageSpeaking { get { foreach (var s in stages) if (s && s.Speaking) return true; return false; } }

        /// <summary>Somebody is in the middle of a sentence: small remarks wait.</summary>
        internal bool StageBusy => StageSpeaking || subAlpha > .05f || (camp && camp.Speaking) || noteOpen || notebookOpen || titleCardActive;

        public SimpleFollowCamera View => followCam;

        internal void Carry(Vector3 point, float yaw)
        {
            var spawn = GetComponent<OutOfBoundsRespawn>();
            spawn.SpawnPoint.SetPositionAndRotation(point, Quaternion.Euler(0, yaw, 0));
            spawn.RespawnPlayer();
        }

        // Morning fog on the lens itself: the only cut the last chapter allows.
        float veil, veilGoal, veilTime = 1;
        internal void Whiteout(float goal, float seconds) { veilGoal = goal; veilTime = Mathf.Max(.05f, seconds); }
        void DrawWhiteout()
        {
            if (Event.current.type != EventType.Repaint) return;
            veil = Mathf.MoveTowards(veil, veilGoal, Time.deltaTime / veilTime);
            if (veil <= 0) return;
            var before = GUI.color;
            GUI.color = new Color(.80f, .79f, .76f, Mathf.SmoothStep(0, 1, veil));
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = before;
        }

        void FindStages()
        {
            stages = FindObjectsByType<StoryStage>(FindObjectsInactive.Include);
            System.Array.Sort(stages, (a, b) => string.CompareOrdinal(a.name, b.name));
            foreach (var stage in stages) stage.chapter = this;
        }

        internal void SetMood(VeilMood next, float amount)
        {
            mood = next;
            moodAmount = amount;
            ApplyAtmosphere(echoController ? echoController.EchoBlend : 0);
        }

        bool RestoreStage(string key, out Vector3 point, out float yaw)
        {
            point = default; yaw = 0;
            if (string.IsNullOrEmpty(key)) return false;
            foreach (var stage in stages) if (stage.Restore(key, out point, out yaw)) return true;
            return false;
        }

        public bool StageHand(out Vector3 point)
        {
            foreach (var stage in stages)
                if (stage && stage.Reaching) { point = stage.Contact; return true; }
            point = default;
            return false;
        }
        public bool StageRadio { get { foreach (var s in stages) if (s && s.HandOnRadio) return true; return false; } }

        // ---- Her handwriting -----------------------------------------------------------------
        // She is never voiced. Her lines are written on a strip of the same ruled paper.
        VisualElement strip;
        Label written;
        string writing;
        float writtenAge, writtenFor;
        int writtenShown;
        AudioSource writingSound;

        internal void Write(string words, float seconds)
        {
            writing = words;
            writtenAge = 0;
            writtenFor = seconds;
            writtenShown = 0;
        }

        void CreateStrip()
        {
            strip = HudPart(hud, "written-strip");
            strip.style.position = Position.Absolute;
            strip.style.left = Length.Percent(24);
            strip.style.right = Length.Percent(24);
            strip.style.bottom = Length.Percent(13);
            strip.style.alignItems = Align.Center;
            written = new Label { name = "written", pickingMode = PickingMode.Ignore, enableRichText = true };
            written.style.unityFont = Resources.Load<Font>("Notebook/badscript");
            written.style.unityFontDefinition = StyleKeyword.None;
            written.style.fontSize = 27;
            written.style.color = new Color(.17f, .23f, .42f);
            written.style.backgroundColor = new Color(.86f, .82f, .72f, .95f);
            written.style.paddingLeft = written.style.paddingRight = 30;
            written.style.paddingTop = 9;
            written.style.paddingBottom = 13;
            written.style.whiteSpace = WhiteSpace.Normal;
            written.style.unityTextAlign = TextAnchor.MiddleCenter;
            written.style.rotate = new Rotate(-.7f);
            strip.Add(written);
        }

        void RefreshStrip()
        {
            if (strip == null || strip.parent != hud) CreateStrip();
            bool show = writing != null;
            strip.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            if (!show) return;
            if (Time.timeScale > 0) writtenAge += Time.deltaTime;
            if (writtenAge > writtenFor + .7f) { writing = null; if (writingSound) writingSound.Stop(); return; }
            float write = Mathf.Min(writtenFor * .62f, writing.Length * .055f);
            int count = Mathf.Clamp(Mathf.CeilToInt(writing.Length * writtenAge / Mathf.Max(.2f, write)), 0, writing.Length);
            if (count != writtenShown)
            {
                writtenShown = count;
                // Reserve the finished shape so the paper never grows under the pencil.
                written.text = writing.Substring(0, count) + "<alpha=#00>" + writing.Substring(count);
            }
            if (pencil)
            {
                if (!writingSound)
                {
                    writingSound = gameObject.AddComponent<AudioSource>();
                    VeilAudio.Route(writingSound, "SFX");
                    writingSound.clip = pencil;
                    writingSound.loop = true;
                    writingSound.playOnAwake = false;
                }
                bool scratch = count < writing.Length && Time.timeScale > 0;
                if (scratch && !writingSound.isPlaying) writingSound.Play();
                else if (!scratch && writingSound.isPlaying) writingSound.Stop();
                writingSound.volume = .30f * SettingsManager.Current.sfxVolume;
            }
            strip.style.opacity = Mathf.Clamp01(Mathf.Min(writtenAge * 5, (writtenFor + .7f - writtenAge) * 2));
        }

        // ---- The goal is a thought: it comes, and lets go. ------------------------------------
        string goalShown;
        float goalAge, stillFor;
        Vector3 stillAt;
        bool goalAfterBook;

        float GoalAlpha()
        {
            if (goalShown != currentObjective) { goalShown = currentObjective; goalAge = 0; }
            if (notebookOpen) goalAfterBook = true;
            else if (goalAfterBook) { goalAfterBook = false; goalAge = 0; }
            goalAge += Time.deltaTime;
            Vector3 at = mover.transform.position;
            if ((at - stillAt).sqrMagnitude > .09f || subAlpha > .01f || promptState.IsVisible) { stillAt = at; stillFor = 0; }
            stillFor += Time.deltaTime;
            if (stillFor > 11 && goalAge > 9) goalAge = 0;
            return Mathf.Clamp01(goalAge * 1.6f) * Mathf.Clamp01((8.5f - goalAge) * .8f);
        }
    }
}
