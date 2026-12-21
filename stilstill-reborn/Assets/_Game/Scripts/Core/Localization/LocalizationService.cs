using System;
using UnityEngine;

namespace MistAndEcho.Localization
{
    /// <summary>
    /// Lightweight, domain-reload-safe central localization service for both text strings and
    /// localized textures/sprites (letters, documents, signage).
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class LocalizationService
    {
        public const string DefaultLanguage = "ru";
        public const string EnglishLanguage = "en";
        public const string LanguagePrefKey = "MistAndEcho.Language";

        private static string _currentLanguage = DefaultLanguage;
        private static LocalizedStringTableSO _activeStringTable;
        private static LocalizedTextureTableSO _activeTextureTable;

        public static event Action<string> LanguageChanged;

        public static string CurrentLanguage => _currentLanguage;
        public static LocalizedStringTableSO ActiveStringTable => _activeStringTable;
        public static LocalizedTextureTableSO ActiveTextureTable => _activeTextureTable;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset()
        {
            _currentLanguage = DefaultLanguage;
            _activeStringTable = null;
            _activeTextureTable = null;
            LanguageChanged = null;
        }

        public static void RegisterTables(
            LocalizedStringTableSO stringTable,
            LocalizedTextureTableSO textureTable = null)
        {
            _activeStringTable = stringTable;
            _activeTextureTable = textureTable;
        }

        public static void SetLanguage(string languageCode, bool savePreference = true)
        {
            string normalized = NormalizeLanguageCode(languageCode);
            if (string.IsNullOrEmpty(normalized))
                normalized = DefaultLanguage;

            bool changed = !string.Equals(_currentLanguage, normalized, StringComparison.Ordinal);
            _currentLanguage = normalized;

            if (savePreference)
            {
                PlayerPrefs.SetString(LanguagePrefKey, _currentLanguage);
                PlayerPrefs.Save();
            }

            if (changed)
                LanguageChanged?.Invoke(_currentLanguage);
        }

        public static void LoadSavedLanguage(string fallbackLanguage = DefaultLanguage)
        {
            string fallback = NormalizeLanguageCode(fallbackLanguage);
            if (string.IsNullOrEmpty(fallback))
                fallback = DefaultLanguage;

            string saved = PlayerPrefs.GetString(LanguagePrefKey, fallback);
            SetLanguage(string.IsNullOrWhiteSpace(saved) ? fallback : saved, savePreference: false);
        }

        public static string GetText(string key, string fallback = "")
        {
            if (string.IsNullOrWhiteSpace(key) || _activeStringTable == null)
                return fallback ?? string.Empty;

            if (_activeStringTable.TryGet(key, _currentLanguage, out string value) && !string.IsNullOrEmpty(value))
                return value;

            return fallback ?? string.Empty;
        }

        public static Texture2D GetTexture(string key, Texture2D fallback = null)
        {
            if (string.IsNullOrWhiteSpace(key) || _activeTextureTable == null)
                return fallback;

            return _activeTextureTable.TryGetTexture(key, _currentLanguage, out Texture2D tex) && tex != null
                ? tex
                : fallback;
        }

        public static Sprite GetSprite(string key, Sprite fallback = null)
        {
            if (string.IsNullOrWhiteSpace(key) || _activeTextureTable == null)
                return fallback;

            return _activeTextureTable.TryGetSprite(key, _currentLanguage, out Sprite spr) && spr != null
                ? spr
                : fallback;
        }

        public static string NormalizeLanguageCode(string code)
        {
            return string.IsNullOrWhiteSpace(code) ? string.Empty : code.Trim().ToLowerInvariant();
        }
    }
}
