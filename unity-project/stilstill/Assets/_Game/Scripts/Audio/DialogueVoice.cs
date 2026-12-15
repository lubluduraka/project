using MistAndEcho.Narrative;
using UnityEngine;

namespace MistAndEcho.Audio
{
    // Follow the actual TMP reveal, including localization, skipped lines and rich text.
    internal sealed class DialogueVoice
    {
        private readonly AudioSource source;
        private readonly AudioBank bank;
        private DialogueSequenceSO sequence;
        private int line, visible;
        private float nextSound;

        internal DialogueVoice(AudioSource source, AudioBank bank)
        {
            this.bank = bank;
            this.source = source;
            source.playOnAwake = false;
            source.outputAudioMixerGroup = bank.sfx;
        }

        internal void Update(DialogueManager dialogue)
        {
            var ui = dialogue ? dialogue.SubtitleUI : null;
            if (!ui || !ui.IsVisible || !ui.IsRevealing || !ui.BodyText)
            {
                if (sequence && source.isPlaying) source.Stop();
                sequence = null;
                return;
            }

            int count = ui.BodyText.maxVisibleCharacters;
            if (sequence != dialogue.CurrentSequence || line != dialogue.CurrentLineIndex || count < visible)
            {
                source.Stop();
                sequence = dialogue.CurrentSequence;
                line = dialogue.CurrentLineIndex;
                visible = 0;
                nextSound = 0;
                var data = sequence.Lines[line];
                source.volume = data.isMemoryWhisper ? .12f : .18f;
                source.clip = data.voiceClip ? null : data.speakerKey switch
                {
                    "speaker.fisherman" => bank.voiceFisherman,
                    "story.Keeper" => bank.voiceKeeper,
                    "story.Neighbour" => bank.voiceNeighbour,
                    _ => bank.voiceRye
                };
            }

            if (!source.clip || count == visible) return;
            var text = ui.BodyText.textInfo;
            float now = Time.unscaledTime;
            // One chirp at most per frame. Never queue a burst when the frame rate drops.
            bool speak = false;
            for (int i = visible; i < count && i < text.characterCount; ++i)
            {
                char c = text.characterInfo[i].character;
                if (char.IsLetterOrDigit(c)) speak = true;
                else if (c is ',' or '.' or '!' or '?' or '…' or '—' or ':' or ';')
                    nextSound = now + .095f;
            }
            visible = count;
            if (!speak || now < nextSound) return;

            source.pitch = Random.Range(.93f, 1.08f);
            source.Play();
            nextSound = now + Random.Range(.055f, .073f);
        }
    }
}
