using MistAndEcho.Core;
using MistAndEcho.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MistAndEcho.Narrative
{
    public sealed class QuestObjectiveUI : MonoBehaviour
    {
        public CanvasGroup card;
        public TMP_Text title;
        public BoolEventChannelSO overlay;
        private QuestStepSO step;
        private float remaining;

        public void Show(QuestStepSO current)
        {
            step = current;
            remaining = 4.8f;
            Refresh(null);
        }

        private void Refresh(string language)
        {
            if (step) title.text = LocalizationService.GetText(step.stepTitleKey);
        }

        private void OnEnable() => LocalizationService.LanguageChanged += Refresh;
        private void OnDisable() => LocalizationService.LanguageChanged -= Refresh;

        private void Update()
        {
            if (!step || UIOverlayGate.IsLocked(overlay))
            {
                card.alpha = 0;
                return;
            }
            if (Keyboard.current?.jKey.isPressed == true) remaining = 4.8f;
            remaining = Mathf.Max(0, remaining - Time.deltaTime);
            card.alpha = Mathf.MoveTowards(card.alpha, remaining > 0 ? 1 : 0, 4 * Time.deltaTime);
        }
    }
}
