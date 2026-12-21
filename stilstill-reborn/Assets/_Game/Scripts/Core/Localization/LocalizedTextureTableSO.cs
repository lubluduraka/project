using System;
using System.Collections.Generic;
using UnityEngine;

namespace MistAndEcho.Localization
{
    [Serializable]
    public struct LanguageTextureEntry
    {
        public string languageCode;
        public Texture2D texture;
        public Sprite sprite;

        public LanguageTextureEntry(string languageCode, Texture2D texture, Sprite sprite = null)
        {
            this.languageCode = languageCode;
            this.texture = texture;
            this.sprite = sprite;
        }
    }

    [Serializable]
    public sealed class LocalizedTextureEntry
    {
        public string key;
        public List<LanguageTextureEntry> variants = new List<LanguageTextureEntry>();
    }

    /// <summary>
    /// Inspector-editable ScriptableObject table mapping texture keys to per-language
    /// <see cref="Texture2D"/> and <see cref="Sprite"/> assets (letters, photos, signs).
    /// </summary>
    [CreateAssetMenu(fileName = "LocalizationTextures", menuName = "Mist & Echo/Localization/Texture Table")]
    public sealed class LocalizedTextureTableSO : ScriptableObject
    {
        [SerializeField] private string fallbackLanguage = LocalizationService.DefaultLanguage;
        [SerializeField] private List<LocalizedTextureEntry> entries = new List<LocalizedTextureEntry>();

        private Dictionary<string, Dictionary<string, LanguageTextureEntry>> _lookup;

        public IReadOnlyList<LocalizedTextureEntry> Entries => entries;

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

        public bool TryGetTexture(string key, string languageCode, out Texture2D texture)
        {
            texture = null;
            if (!TryGetVariant(key, languageCode, requireSprite: false, out LanguageTextureEntry entry))
                return false;

            texture = entry.texture != null ? entry.texture : (entry.sprite != null ? entry.sprite.texture : null);
            return texture != null;
        }

        public bool TryGetSprite(string key, string languageCode, out Sprite sprite)
        {
            sprite = null;
            if (!TryGetVariant(key, languageCode, requireSprite: true, out LanguageTextureEntry entry))
                return false;

            sprite = entry.sprite;
            return sprite != null;
        }

        public void SetEntry(string key, string languageCode, Texture2D texture, Sprite sprite = null)
        {
            if (string.IsNullOrWhiteSpace(key))
                return;

            string trimmedKey = key.Trim();
            string normLang = LocalizationService.NormalizeLanguageCode(languageCode);
            if (string.IsNullOrEmpty(normLang))
                normLang = LocalizationService.DefaultLanguage;

            LocalizedTextureEntry entry = null;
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
                entry = new LocalizedTextureEntry { key = trimmedKey };
                entries.Add(entry);
            }

            if (entry.variants == null)
                entry.variants = new List<LanguageTextureEntry>();

            for (int i = 0; i < entry.variants.Count; i++)
            {
                if (string.Equals(
                    LocalizationService.NormalizeLanguageCode(entry.variants[i].languageCode),
                    normLang,
                    StringComparison.Ordinal))
                {
                    entry.variants[i] = new LanguageTextureEntry(normLang, texture, sprite);
                    InvalidateCache();
                    return;
                }
            }

            entry.variants.Add(new LanguageTextureEntry(normLang, texture, sprite));
            InvalidateCache();
        }

        private bool TryGetVariant(
            string key,
            string languageCode,
            bool requireSprite,
            out LanguageTextureEntry result)
        {
            result = default;
            if (string.IsNullOrWhiteSpace(key))
                return false;

            EnsureCache();
            if (!_lookup.TryGetValue(key.Trim(), out Dictionary<string, LanguageTextureEntry> map) || map.Count == 0)
                return false;

            string normLang = LocalizationService.NormalizeLanguageCode(languageCode);
            if (!string.IsNullOrEmpty(normLang) && map.TryGetValue(normLang, out LanguageTextureEntry direct) && HasAsset(direct, requireSprite))
            {
                result = direct;
                return true;
            }

            string normFallback = LocalizationService.NormalizeLanguageCode(fallbackLanguage);
            if (!string.IsNullOrEmpty(normFallback) && map.TryGetValue(normFallback, out LanguageTextureEntry fb) && HasAsset(fb, requireSprite))
            {
                result = fb;
                return true;
            }

            foreach (KeyValuePair<string, LanguageTextureEntry> kv in map)
            {
                if (HasAsset(kv.Value, requireSprite))
                {
                    result = kv.Value;
                    return true;
                }
            }

            return false;
        }

        private static bool HasAsset(LanguageTextureEntry entry, bool requireSprite)
        {
            return requireSprite
                ? entry.sprite != null
                : (entry.texture != null || entry.sprite != null);
        }

        private void EnsureCache()
        {
            if (_lookup != null)
                return;

            _lookup = new Dictionary<string, Dictionary<string, LanguageTextureEntry>>(StringComparer.Ordinal);
            if (entries == null)
                return;

            for (int i = 0; i < entries.Count; i++)
            {
                LocalizedTextureEntry entry = entries[i];
                if (entry == null || string.IsNullOrWhiteSpace(entry.key))
                    continue;

                string trimmedKey = entry.key.Trim();
                if (!_lookup.TryGetValue(trimmedKey, out Dictionary<string, LanguageTextureEntry> map))
                {
                    map = new Dictionary<string, LanguageTextureEntry>(StringComparer.Ordinal);
                    _lookup[trimmedKey] = map;
                }

                if (entry.variants == null)
                    continue;

                for (int j = 0; j < entry.variants.Count; j++)
                {
                    string norm = LocalizationService.NormalizeLanguageCode(entry.variants[j].languageCode);
                    if (!string.IsNullOrEmpty(norm))
                        map[norm] = entry.variants[j];
                }
            }
        }
    }
}
