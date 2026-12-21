using UnityEngine;

namespace MistAndEcho.Localization
{
    /// <summary>
    /// Registers the active string and texture tables into <see cref="LocalizationService"/>
    /// on scene load and initializes the saved or default language.
    /// </summary>
    public sealed class LocalizationBootstrap : MonoBehaviour
    {
        [SerializeField] private LocalizedStringTableSO stringTable;
        [SerializeField] private LocalizedTextureTableSO textureTable;
        [SerializeField] private string defaultLanguage = LocalizationService.DefaultLanguage;
        [SerializeField] private bool loadFromPlayerPrefs = true;

        public LocalizedStringTableSO StringTable => stringTable;
        public LocalizedTextureTableSO TextureTable => textureTable;

        private void Awake()
        {
            RegisterAndInitialize();
        }

        private void OnEnable()
        {
            if (LocalizationService.ActiveStringTable == null && stringTable != null)
                LocalizationService.RegisterTables(stringTable, textureTable);
        }

        public void Configure(
            LocalizedStringTableSO strings,
            LocalizedTextureTableSO textures,
            string fallbackLang = LocalizationService.DefaultLanguage,
            bool useSavedLanguage = true)
        {
            stringTable = strings;
            textureTable = textures;
            defaultLanguage = string.IsNullOrWhiteSpace(fallbackLang) ? LocalizationService.DefaultLanguage : fallbackLang;
            loadFromPlayerPrefs = useSavedLanguage;

            if (Application.isPlaying)
                RegisterAndInitialize();
        }

        private void RegisterAndInitialize()
        {
            LocalizationService.RegisterTables(stringTable, textureTable);
            if (loadFromPlayerPrefs)
                LocalizationService.LoadSavedLanguage(defaultLanguage);
            else
                LocalizationService.SetLanguage(defaultLanguage, savePreference: false);
        }
    }
}
