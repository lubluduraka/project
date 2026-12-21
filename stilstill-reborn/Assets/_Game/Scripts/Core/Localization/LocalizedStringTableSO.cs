using System;
using System.Collections.Generic;
using UnityEngine;

namespace MistAndEcho.Localization
{
    [Serializable]
    public struct LanguageTextEntry
    {
        public string languageCode;

        [TextArea(1, 6)]
        public string value;

        public LanguageTextEntry(string languageCode, string value)
        {
            this.languageCode = languageCode;
            this.value = value;
        }
    }

    [Serializable]
    public sealed class LocalizedStringEntry
    {
        public string key;
        public List<LanguageTextEntry> translations = new List<LanguageTextEntry>();
    }

    /// <summary>
    /// Inspector-editable ScriptableObject table mapping localization keys to per-language strings.
    /// </summary>
    [CreateAssetMenu(fileName = "LocalizationStrings", menuName = "Mist & Echo/Localization/String Table")]
    public sealed class LocalizedStringTableSO : ScriptableObject
    {
        [SerializeField] private string fallbackLanguage = LocalizationService.DefaultLanguage;
        [SerializeField] private List<LocalizedStringEntry> entries = new List<LocalizedStringEntry>();

        private Dictionary<string, Dictionary<string, string>> _lookup;

        public IReadOnlyList<LocalizedStringEntry> Entries => entries;

        private void OnEnable()
        {
            InvalidateCache();
        }

        private void OnValidate()
        {
            InvalidateCache();
        }

        public void InvalidateCache()
        {
            _lookup = null;
        }

        public bool TryGet(string key, string languageCode, out string value)
        {
            value = string.Empty;
            if (string.IsNullOrWhiteSpace(key))
                return false;

            EnsureCache();
            if (!_lookup.TryGetValue(key.Trim(), out Dictionary<string, string> langMap) || langMap.Count == 0)
                return false;

            string normLang = LocalizationService.NormalizeLanguageCode(languageCode);
            if (!string.IsNullOrEmpty(normLang) && langMap.TryGetValue(normLang, out string direct) && !string.IsNullOrEmpty(direct))
            {
                value = direct;
                return true;
            }

            string normFallback = LocalizationService.NormalizeLanguageCode(fallbackLanguage);
            if (!string.IsNullOrEmpty(normFallback) && langMap.TryGetValue(normFallback, out string fb) && !string.IsNullOrEmpty(fb))
            {
                value = fb;
                return true;
            }

            foreach (KeyValuePair<string, string> kv in langMap)
            {
                if (!string.IsNullOrEmpty(kv.Value))
                {
                    value = kv.Value;
                    return true;
                }
            }

            return false;
        }

        public void SetEntry(string key, string languageCode, string value)
        {
            if (string.IsNullOrWhiteSpace(key))
                return;

            string trimmedKey = key.Trim();
            string normLang = LocalizationService.NormalizeLanguageCode(languageCode);
            if (string.IsNullOrEmpty(normLang))
                normLang = LocalizationService.DefaultLanguage;

            LocalizedStringEntry entry = null;
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i] != null && string.Equals(entries[i].key, trimmedKey, StringComparison.Ordinal))
                {
                    entry = entries[i];
                    break;
                }
            }

            if (entry == null)
            {
                entry = new LocalizedStringEntry { key = trimmedKey };
                entries.Add(entry);
            }

            if (entry.translations == null)
                entry.translations = new List<LanguageTextEntry>();

            for (int i = 0; i < entry.translations.Count; i++)
            {
                if (string.Equals(
                    LocalizationService.NormalizeLanguageCode(entry.translations[i].languageCode),
                    normLang,
                    StringComparison.Ordinal))
                {
                    entry.translations[i] = new LanguageTextEntry(normLang, value ?? string.Empty);
                    InvalidateCache();
                    return;
                }
            }

            entry.translations.Add(new LanguageTextEntry(normLang, value ?? string.Empty));
            InvalidateCache();
        }

        public List<string> GetSupportedLanguages()
        {
            var result = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < entries.Count; i++)
            {
                LocalizedStringEntry entry = entries[i];
                if (entry?.translations == null)
                    continue;

                for (int j = 0; j < entry.translations.Count; j++)
                {
                    string norm = LocalizationService.NormalizeLanguageCode(entry.translations[j].languageCode);
                    if (!string.IsNullOrEmpty(norm) && seen.Add(norm))
                        result.Add(norm);
                }
            }

            return result;
        }

        private void EnsureCache()
        {
            if (_lookup != null)
                return;

            _lookup = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
            if (entries == null)
                return;

            for (int i = 0; i < entries.Count; i++)
            {
                LocalizedStringEntry entry = entries[i];
                if (entry == null || string.IsNullOrWhiteSpace(entry.key))
                    continue;

                string trimmedKey = entry.key.Trim();
                if (!_lookup.TryGetValue(trimmedKey, out Dictionary<string, string> langMap))
                {
                    langMap = new Dictionary<string, string>(StringComparer.Ordinal);
                    _lookup[trimmedKey] = langMap;
                }

                if (entry.translations == null)
                    continue;

                for (int j = 0; j < entry.translations.Count; j++)
                {
                    string norm = LocalizationService.NormalizeLanguageCode(entry.translations[j].languageCode);
                    if (!string.IsNullOrEmpty(norm))
                        langMap[norm] = entry.translations[j].value ?? string.Empty;
                }
            }
        }
    }
}
