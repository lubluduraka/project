using UnityEngine;

namespace MistAndEcho.Narrative
{
    [CreateAssetMenu(menuName = "Mist & Echo/Quests/Step")]
    public sealed class QuestStepSO : ScriptableObject
    {
        public string stepId;
        public string stepTitleKey;
        public string anchorId;
        public string completedBy;
    }
}
