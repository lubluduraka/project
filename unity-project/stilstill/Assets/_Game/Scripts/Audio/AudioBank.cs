using UnityEngine;
using UnityEngine.Audio;

namespace MistAndEcho.Audio
{
    public sealed class AudioBank : ScriptableObject
    {
        public AudioMixerGroup music, ambience, sfx;
        public AudioClip mistTheme;
        public AudioClip[] phrases;
        public AudioClip surf, field, house, embers;
        public AudioClip voiceFisherman, voiceKeeper, voiceNeighbour, voiceRye;
        public AudioClip click, paper, fold, lighter, dial, unlock, locked, memory;
        public AudioClip[] sand, grass, wood, stone;

        public AudioClip[] Steps(Surface surface) => surface switch
        {
            Surface.Sand => sand,
            Surface.Wood => wood,
            Surface.Stone => stone,
            _ => grass
        };
    }
}
