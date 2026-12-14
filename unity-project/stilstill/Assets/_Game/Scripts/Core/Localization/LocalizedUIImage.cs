using UnityEngine;
using UnityEngine.UI;

namespace MistAndEcho.Localization
{
    /// <summary>
    /// Swaps a uGUI <see cref="Image"/> sprite or <see cref="RawImage"/> texture when the active language changes.
    /// </summary>
    public sealed class LocalizedUIImage : MonoBehaviour
    {
        [SerializeField] private Image targetImage;
        [SerializeField] private RawImage targetRawImage;
        [SerializeField] private string textureKey;
        [SerializeField] private Sprite fallbackSprite;
        [SerializeField] private Texture2D fallbackTexture;

        private void Awake()
        {
            if (targetImage == null)
                targetImage = GetComponent<Image>();
            if (targetRawImage == null)
                targetRawImage = GetComponent<RawImage>();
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

        public void Configure(string key, Sprite spriteFallback = null, Texture2D textureFallback = null)
        {
            textureKey = key ?? string.Empty;
            if (spriteFallback != null)
                fallbackSprite = spriteFallback;
            if (textureFallback != null)
                fallbackTexture = textureFallback;
            Refresh();
        }

        public void Refresh()
        {
            if (targetImage != null)
            {
                Sprite spr = LocalizationService.GetSprite(textureKey, fallbackSprite);
                if (spr != null)
                    targetImage.sprite = spr;
            }

            if (targetRawImage != null)
            {
                Texture2D tex = LocalizationService.GetTexture(textureKey, fallbackTexture);
                if (tex != null)
                    targetRawImage.texture = tex;
            }
        }

        private void HandleLanguageChanged(string _)
        {
            Refresh();
        }
    }
}
