using MistAndEcho.Core;
using TMPro;
using UnityEngine;

namespace MistAndEcho.Interaction
{
    /// <summary>
    /// Minimalist "[E] ..." interaction prompt in the Art Bible ShadowCool / AccentWarm palette.
    /// Listens to <see cref="InteractionPromptEventChannelSO"/> and smoothly fades in/out.
    /// </summary>
    public sealed class InteractionPromptUI : MonoBehaviour
    {
        [Header("Event Channel")]
        [SerializeField] private InteractionPromptEventChannelSO onPromptChanged;

        [Header("UI References")]
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private GameObject contentRoot;
        [SerializeField] private RectTransform layoutRoot;
        [SerializeField] private UnityEngine.UI.Image backgroundImage;
        [SerializeField] private UnityEngine.UI.Image keyBadgeImage;
        [SerializeField] private TMP_Text keyLabelText;
        [SerializeField] private TMP_Text promptActionText;
        [SerializeField] private UnityEngine.UI.LayoutElement promptActionLayoutElement;

        [Header("Presentation")]
        [SerializeField, Min(0f)] private float fadeSpeed = 14f;
        [SerializeField, Min(80f)] private float maxPromptTextWidth = 480f;

        [Header("Audio Hook (Optional)")]
        [SerializeField] private AudioSource uiAudioSource;
        [SerializeField] private AudioClip promptAppearClip;

        private bool _isVisible;
        private string _currentKeyLabel = string.Empty;
        private string _currentPromptText = string.Empty;

        public bool IsVisible => _isVisible;
        public string CurrentKeyLabel => _currentKeyLabel;
        public string CurrentPromptText => _currentPromptText;
        public TMP_Text KeyLabelText => keyLabelText;
        public TMP_Text PromptActionText => promptActionText;

        private void Awake()
        {
            CacheReferences();
            ApplyPaletteDefaults();
            ApplyImmediateHiddenState();
        }

        private void OnEnable()
        {
            if (onPromptChanged != null)
            {
                onPromptChanged.Raised += ApplyState;
                ApplyState(onPromptChanged.LastState);
            }
        }

        private void OnDisable()
        {
            if (onPromptChanged != null)
                onPromptChanged.Raised -= ApplyState;
        }

        private void Update()
        {
            if (canvasGroup == null)
                return;

            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f)
                return;

            float targetAlpha = _isVisible ? 1f : 0f;
            if (fadeSpeed <= 0f)
            {
                canvasGroup.alpha = targetAlpha;
            }
            else if (!Mathf.Approximately(canvasGroup.alpha, targetAlpha))
            {
                canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, targetAlpha, fadeSpeed * dt);
            }

            if (!_isVisible && canvasGroup.alpha <= 0.001f && contentRoot != null && contentRoot != gameObject && contentRoot.activeSelf)
                contentRoot.SetActive(false);
        }

        public void ApplyState(InteractionPromptState state)
        {
            CacheReferences();
            bool becameVisible = !_isVisible && state.IsVisible;

            _isVisible = state.IsVisible;
            _currentKeyLabel = state.KeyLabel ?? string.Empty;
            _currentPromptText = state.PromptText ?? string.Empty;

            if (_isVisible)
            {
                if (contentRoot != null && contentRoot != gameObject && !contentRoot.activeSelf)
                    contentRoot.SetActive(true);

                if (keyLabelText != null)
                    keyLabelText.text = string.IsNullOrWhiteSpace(_currentKeyLabel) ? "E" : _currentKeyLabel;

                if (promptActionText != null)
                {
                    promptActionText.text = _currentPromptText;
                    if (promptActionLayoutElement != null && maxPromptTextWidth > 0f)
                    {
                        float naturalWidth = promptActionText.GetPreferredValues(_currentPromptText).x;
                        promptActionLayoutElement.preferredWidth = naturalWidth > maxPromptTextWidth
                            ? maxPromptTextWidth
                            : -1f;
                    }
                }

                if (layoutRoot != null)
                    UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(layoutRoot);

                if (canvasGroup != null && fadeSpeed <= 0f)
                    canvasGroup.alpha = 1f;

                if (becameVisible && uiAudioSource != null && promptAppearClip != null)
                    uiAudioSource.PlayOneShot(promptAppearClip);
            }
            else if (canvasGroup != null && fadeSpeed <= 0f)
            {
                canvasGroup.alpha = 0f;
                if (contentRoot != null && contentRoot != gameObject)
                    contentRoot.SetActive(false);
            }
            else if (canvasGroup == null && contentRoot != null && contentRoot != gameObject)
            {
                contentRoot.SetActive(false);
            }
        }

        public void SetFadeSpeed(float speed)
        {
            fadeSpeed = Mathf.Max(0f, speed);
        }

        public void ConfigureChannel(InteractionPromptEventChannelSO promptChannel)
        {
            bool shouldRebind = Application.isPlaying && isActiveAndEnabled;
            if (shouldRebind && onPromptChanged != null)
                onPromptChanged.Raised -= ApplyState;

            onPromptChanged = promptChannel;

            if (shouldRebind && onPromptChanged != null)
            {
                onPromptChanged.Raised += ApplyState;
                ApplyState(onPromptChanged.LastState);
            }
        }

        public void BindReferences(
            CanvasGroup group,
            GameObject root,
            RectTransform layout,
            UnityEngine.UI.Image background,
            UnityEngine.UI.Image keyBadge,
            TMP_Text keyLabel,
            TMP_Text actionLabel,
            UnityEngine.UI.LayoutElement actionLayoutElement = null)
        {
            canvasGroup = group;
            contentRoot = root;
            layoutRoot = layout;
            backgroundImage = background;
            keyBadgeImage = keyBadge;
            keyLabelText = keyLabel;
            promptActionText = actionLabel;
            promptActionLayoutElement = actionLayoutElement;

            ApplyPaletteDefaults();
        }

        private void ApplyImmediateHiddenState()
        {
            _isVisible = false;
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
            }

            if (contentRoot != null && contentRoot != gameObject)
                contentRoot.SetActive(false);
        }

        private void ApplyPaletteDefaults()
        {
            if (backgroundImage != null)
            {
                Color bg = Palette.ShadowCool;
                bg.a = 0.86f;
                backgroundImage.color = bg;
            }

            if (keyBadgeImage != null)
                keyBadgeImage.color = Palette.HeroPrimary;

            if (keyLabelText != null)
                keyLabelText.color = Palette.AccentWarm;

            if (promptActionText != null)
                promptActionText.color = Palette.HeroSecondary;
        }

        private void CacheReferences()
        {
            if (canvasGroup == null)
                canvasGroup = GetComponent<CanvasGroup>();
            if (layoutRoot == null && contentRoot != null)
                layoutRoot = contentRoot.GetComponent<RectTransform>();
        }
    }
}
