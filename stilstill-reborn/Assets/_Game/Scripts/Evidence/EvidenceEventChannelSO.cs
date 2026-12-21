using System;
using UnityEngine;

namespace MistAndEcho.Evidence
{
    [CreateAssetMenu(menuName = "Mist & Echo/Evidence/Combination Channel")]
    public sealed class EvidenceEventChannelSO : ScriptableObject
    {
        public event Action<EvidenceItemSO, EvidenceItemSO, EvidenceItemSO> Raised;

        public void Raise(EvidenceItemSO first, EvidenceItemSO second, EvidenceItemSO result)
        {
            Raised?.Invoke(first, second, result);
        }
    }
}