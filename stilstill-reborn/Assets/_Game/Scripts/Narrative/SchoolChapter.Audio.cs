using UnityEngine;
using MistAndEcho.UI;

namespace MistAndEcho.Narrative
{
    // One foreground channel keeps the receiver and the desk memory from talking
    // over one another. The outdoor cue can be heard before the first radio call.
    public sealed partial class SchoolChapter
    {
        AudioSource speechSource, yardSource;
        AudioLowPassFilter yardDistance;
        AudioClip yardLaugh;
        float presence;
        bool audioPaused, transmitting;
        public bool Speaking => speechSource && speechSource.isPlaying;
        public AudioSource VoiceSource => speechSource;
        public AudioSource ApproachSource => yardSource;

        AudioSource Channel(string title, Vector3 location)
        {
            var owner = new GameObject(title);
            owner.transform.SetParent(transform,false);
            owner.transform.position = location;
            var source = owner.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.dopplerLevel = 0;
            source.priority = 24;
            source.rolloffMode = AudioRolloffMode.Linear;
            return source;
        }

        void PrepareSchoolSound()
        {
            speechSource = Channel("School · receiver and whisper", desk.transform.position + Vector3.up);
            VeilAudio.Route(speechSource, "Voice");
            speechSource.minDistance = 4;
            speechSource.maxDistance = 14;
            yardSource = Channel("School · voices beyond the fence", swing.position + Vector3.up * 1.25f);
            VeilAudio.Route(yardSource, "Ambience");
            yardSource.minDistance = 6;
            yardSource.maxDistance = 34;
            yardSource.spatialBlend = 1;
            yardDistance = yardSource.gameObject.AddComponent<AudioLowPassFilter>();
            yardDistance.cutoffFrequency = 1450;
            yardLaugh = Resources.Load<AudioClip>("SchoolAudio/YardLaugh");
            yardSource.clip = yardLaugh;
        }

        // All cues are pre-cut mono recordings. No line timing is based on character count.
        internal float SpeakSchool(string cue, float minimum)
        {
            if (!speechSource || string.IsNullOrEmpty(cue)) return minimum;
            var clip = Resources.Load<AudioClip>("SchoolAudio/" + cue);
            if (!clip) return minimum;
            bool whisper = cue == "AliceWhisper";
            speechSource.Stop();
            bool radio = cue.StartsWith("Nora");
            VeilAudio.Receiver(speechSource, radio);
            transmitting = radio && !chapter.IsCalling;
            if (transmitting)
            {
                VeilAudio.PushToTalk(effects);
                if (cue is "NoraYard" or "NoraFlood" or "NoraYes") chapter.Score("Call");
            }
            speechSource.clip = clip;
            speechSource.spatialBlend = whisper ? .48f : 0;
            speechSource.pitch = whisper ? 1.065f : 1;
            speechSource.volume = VoiceLevel();
            speechSource.Play();
            return radio ? clip.length + (chapter.IsCalling ? 0 : .55f) : Mathf.Max(minimum, clip.length / speechSource.pitch + .1f);
        }

        float VoiceLevel() => SettingsManager.Current.sfxVolume * (speechSource.spatialBlend > 0 ? .85f : .91f);

        void MixSchoolSound()
        {
            bool pause = Time.timeScale <= 0 || MainMenuSession.IsMenuBlockingGameplay ||
                         UIOverlayGate.IsLocked(chapter.overlay) || chapter.IsNotebookOpen || chapter.IsNoteOpen;
            if (pause != audioPaused)
            {
                audioPaused = pause;
                if (pause) { speechSource.Pause(); yardSource.Pause(); chains.Pause(); effects.Pause(); }
                else { speechSource.UnPause(); yardSource.UnPause(); chains.UnPause(); effects.UnPause(); }
            }
            if (pause) return;
            if (transmitting && !speechSource.isPlaying)
            {
                transmitting = false;
                VeilAudio.PushToTalk(effects, true);
            }
            speechSource.volume = VoiceLevel();
            if (!Has("BridgeCrossed") || !Has("Chapter1Complete")) return;
            var p = Position;
            bool onPath = p.x is > 43 and < 55 && Mathf.Abs(p.z - 29) < 6 && !Has("SchoolYard");
            float target = onPath && Echo ? 1 : 0;
            presence = Mathf.MoveTowards(presence, target, Time.deltaTime * 2.8f);
            yardDistance.cutoffFrequency = Mathf.Lerp(1450, 6700, presence);
            yardSource.spatialBlend = Mathf.Lerp(1,.54f,presence);
            yardSource.volume = SettingsManager.Current.sfxVolume * Mathf.Lerp(.32f,.49f,presence)
                              * (Speaking ? .25f : 1);
            if (onPath && yardLaugh && Set("SchoolLaughHeard"))
            {
                yardSource.Play();
                // Do not change the player's checkpoint just to save an ambient cue.
            }
        }
    }
}
