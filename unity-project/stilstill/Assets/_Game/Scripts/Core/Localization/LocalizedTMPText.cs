using TMPro;
using UnityEngine;

namespace MistAndEcho.Localization
{
    /// <summary>
    /// Automatically updates a <see cref="TMP_Text"/> component whenever the active language changes.
    /// Useful for UI labels or world-space TMP text rendered over blank document textures.
    /// </summary>
    public sealed class LocalizedTMPText : MonoBehaviour
    {
        [SerializeField] private TMP_Text targetText;
        [SerializeField] private string localizationKey;

        [TextArea(1, 5)]
        [SerializeField] private string fallbackText;

        private void Awake()
        {
            if (targetText == null)
                targetText = GetComponent<TMP_Text>();
        }

        private void OnEnable()
        {
            LocalizationService.LanguageChanged += HandleLanguageChanged;
            Refresh();
        }

        private void OnDisable()
        {
            LocalizationService.LanguageChanged -= HandleLanguageChanged;
        }

        public void SetKey(string key, string fallback = null)
        {
            localizationKey = key ?? string.Empty;
            if (fallback != null)
                fallbackText = fallback;

            Refresh();
        }

        public void Refresh()
        {
            if (targetText == null)
                targetText = GetComponent<TMP_Text>();
            if (targetText == null)
                return;

            string resolved = LocalizationService.GetText(
                localizationKey,
                string.IsNullOrEmpty(fallbackText) ? targetText.text : fallbackText);
            targetText.text = resolved;
        }

        private void HandleLanguageChanged(string _)
        {
            Refresh();
        }
    }
}
