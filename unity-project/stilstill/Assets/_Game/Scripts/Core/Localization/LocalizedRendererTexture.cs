using UnityEngine;

namespace MistAndEcho.Localization
{
    /// <summary>
    /// Swaps a 3D <see cref="Renderer"/>'s texture per active language via
    /// <see cref="MaterialPropertyBlock"/> (never instantiating leaked Materials).
    /// Ideal for world-space letters, notes, photos, and signs.
    /// </summary>
    public sealed class LocalizedRendererTexture : MonoBehaviour
    {
        [SerializeField] private Renderer targetRenderer;
        [SerializeField] private string textureKey;
        [SerializeField] private string shaderPropertyName = "_BaseMap";
        [SerializeField, Min(0)] private int materialIndex;
        [SerializeField] private Texture2D fallbackTexture;

        private MaterialPropertyBlock _propertyBlock;
        private int _propertyId = -1;
        private string _cachedPropName;

        private void Awake()
        {
            if (targetRenderer == null)
                targetRenderer = GetComponent<Renderer>();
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

        public void Configure(
            Renderer rendererComponent,
            string key,
            Texture2D fallback = null,
            string propertyName = "_BaseMap",
            int matIndex = 0)
        {
            targetRenderer = rendererComponent;
            textureKey = key ?? string.Empty;
            fallbackTexture = fallback;
            shaderPropertyName = string.IsNullOrWhiteSpace(propertyName) ? "_BaseMap" : propertyName;
            materialIndex = Mathf.Max(0, matIndex);
            _propertyId = -1;
            Refresh();
        }

        public void Refresh()
        {
            if (targetRenderer == null)
                targetRenderer = GetComponent<Renderer>();
            if (targetRenderer == null)
                return;

            Texture2D tex = LocalizationService.GetTexture(textureKey, fallbackTexture);
            if (tex == null)
                return;

            if (_propertyBlock == null)
                _propertyBlock = new MaterialPropertyBlock();

            string prop = string.IsNullOrWhiteSpace(shaderPropertyName) ? "_BaseMap" : shaderPropertyName;
            if (_propertyId == -1 || !string.Equals(_cachedPropName, prop, System.StringComparison.Ordinal))
            {
                _cachedPropName = prop;
                _propertyId = Shader.PropertyToID(prop);
            }

            targetRenderer.GetPropertyBlock(_propertyBlock, materialIndex);
            _propertyBlock.SetTexture(_propertyId, tex);
            targetRenderer.SetPropertyBlock(_propertyBlock, materialIndex);
        }

        private void HandleLanguageChanged(string _)
        {
            Refresh();
        }
    }
}
