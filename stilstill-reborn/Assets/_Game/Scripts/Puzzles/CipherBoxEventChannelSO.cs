using System;
using UnityEngine;

namespace MistAndEcho.Puzzles
{
    [CreateAssetMenu(menuName = "Mist & Echo/Puzzles/Cipher Box Request")]
    public sealed class CipherBoxEventChannelSO : ScriptableObject
    {
        public event Action<CipherBoxPuzzle> Raised;
        public void Raise(CipherBoxPuzzle box) => Raised?.Invoke(box);
    }
}