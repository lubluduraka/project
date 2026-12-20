using MistAndEcho.Audio;
using UnityEngine;
using Beat = MistAndEcho.Shore.PrologueShipwreckSequence.Beat;

namespace MistAndEcho.Shore
{
    // Keep the existing mixer's user gains. Only the stage is audible over the paused score.
    internal sealed class ShipwreckSound
    {
        private readonly AudioBank bank;
        private readonly AudioSource effects, steps, sea;
        private readonly AudioSource[] sources;
        private readonly AmbientZonePlayer surf;
        private readonly bool previousPause;
        private bool paused, quiet;
        private int lastPlant;
        private int foot;

        public ShipwreckSound(GameObject root)
        {
            bank = AudioManager.Bank;
            previousPause = AudioListener.pause;
            effects = Source();
            steps = Source();
            sea = Source();
            sea.outputAudioMixerGroup = bank.ambience;
            sea.clip = bank.surf;
            sea.loop = true;
            sea.volume = .12f;
            sea.pitch = .68f;
            surf = root.AddComponent<AmbientZonePlayer>();
            surf.Initialize(bank);
            sources = root.GetComponents<AudioSource>();
            foreach (var source in sources) source.ignoreListenerPause = true;
            sea.Play();
            AudioListener.pause = true;

            AudioSource Source()
            {
                var source = root.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.outputAudioMixerGroup = bank.sfx;
                return source;
            }
        }

        public void Pause(bool value)
        {
            if (value == paused) return;
            paused = value;
            foreach (var source in sources)
                if (paused) source.Pause();
                else source.UnPause();
        }

        public void Close()
        {
            AudioListener.pause = previousPause;
        }

        public void Cabin(float t)
        {
            if (t < 37)
            {
                sea.volume = Mathf.Lerp(.09f, .88f, Mathf.InverseLerp(33, 35, t));
                sea.pitch = Mathf.Lerp(.67f, 1.3f, Mathf.InverseLerp(33, 36, t));
            }
            else if (!quiet)
            {
                quiet = true;
                sea.Stop();
                effects.Stop();
                steps.Stop();
            }
        }

        public void Beach(Beat beat, float phase, float x)
        {
            surf.Blend(Ambience.Surf, false);
            int plant = Mathf.FloorToInt(phase/Mathf.PI+.5f);
            if (plant == lastPlant) return;
            lastPlant = plant;
            steps.panStereo = Mathf.Clamp(x * .48f, -.9f, .9f);
            steps.pitch = (foot & 1) == 0 ? .89f : 1.04f;
            steps.PlayOneShot(bank.stone[foot++ % bank.stone.Length],
                beat is Beat.Around or Beat.Found ? .59f : .34f);
        }

        int plank = -1;
        public void Roll(float x, float time)
        {
            int seam = Mathf.FloorToInt((x+1.05f)/.26f);
            if (plank == seam) return;
            if (plank >= 0)
            {
                steps.panStereo = x*.77f;
                steps.pitch = .69f+.06f*(seam%3);
                steps.PlayOneShot(bank.wood[seam%2],time>6.5f ? .09f : .155f);
            }
            plank = seam;
        }

        public void Knock() => Play(bank.wood[0], .97f, 1.18f);

        private void Play(AudioClip clip, float gain, float pitch)
        {
            effects.pitch = pitch;
            effects.PlayOneShot(clip, gain);
        }

        public void Cue(string key)
        {
            switch (key)
            {
                case "cabin.apple": Play(bank.wood[1], .45f, .64f); break;
                case "cabin.tap": Play(bank.wood[0], .75f, .96f); break;
                case "cabin.crash": Play(bank.wood[1], 1f, .46f); break;
                case "cabin.door_sfx": Play(bank.unlock, .95f, .57f); break;
                case "count": case "count.rye": Play(bank.voiceRye, .28f, 1.38f); break;
                case "sfx.croak": Play(bank.voiceRye, .48f, .55f); break;
                case "sfx.breath": Play(bank.sand[1], .21f, .53f); break;
                case "cabin.0": case "rye.name": Play(bank.voiceRye, .23f, .9f); break;
                case "cabin.1": case "cabin.open": case "cabin.rescue": Play(bank.voiceKeeper, .26f, 1.06f); break;
                default:
                    if (key.StartsWith("fisherman.", System.StringComparison.Ordinal))
                        Play(bank.voiceFisherman, .24f, .94f);
                    break;
            }
        }
    }
}
