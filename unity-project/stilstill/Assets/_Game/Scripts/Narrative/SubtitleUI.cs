using System;
using MistAndEcho.Core;
using MistAndEcho.Localization;
using TMPro;
using UnityEngine;

namespace MistAndEcho.Narrative
{
    /// <summary>
    /// Atmospheric foggy-slate ShadowCool dialogue card for NPC lines and memory whispers.
    /// Supports zero-allocation maxVisibleCharacters typewriter reveal, eased slide/fade transitions,
    /// multi-line progress counter, and optional audio hooks.
    /// </summary>
    public sealed class SubtitleUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private UnityEngine.UI.Image panelBackground;
        [SerializeField] private GameObject speakerHeaderRoot;
        [SerializeField] private UnityEngine.UI.Image speakerAccentBar;
        [SerializeField] private TMP_Text speakerText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private TMP_Text continueHintText;
        [SerializeField] private UnityEngine.UI.Button continueButton;

        [Header("Atmospheric Style References (Optional)")]
        [SerializeField] private GameObject dropShadowRoot;
        [SerializeField] private RectTransform dropShadowRect;
        [SerializeField] private UnityEngine.UI.Image borderFrameImage;
        [SerializeField] private UnityEngine.UI.Image topAccentLineImage;
        [SerializeField] private UnityEngine.UI.Image leftAccentStripImage;
        [SerializeField] private UnityEngine.UI.Image headerDividerImage;
        [SerializeField] private GameObject footerRowRoot;
        [SerializeField] private UnityEngine.UI.Image continueButtonBorder;
        [SerializeField] private TMP_Text lineProgressText;

        [Header("Presentation")]
        [SerializeField, Min(0f)] private float typewriterCharsPerSecond = 55f;
        [SerializeField, Min(0f)] private float fadeSpeed = 7.5f;
        [SerializeField] private string continueHintLabel = "[E] Далее";
        [SerializeField] private string finishHintLabel = "[E] Завершить";
        [SerializeField] private string continueHintKey = "ui.dialogue.continue";
        [SerializeField] private string finishHintKey = "ui.dialogue.finish";

        [Header("Audio Hook (Optional)")]
        [SerializeField] private AudioSource uiAudioSource;
        [SerializeField] private AudioClip advanceClip;

        private bool _isVisible;
        private bool _isRevealing;
        private string _currentSpeaker = string.Empty;
        private string _currentFullText = string.Empty;
        private int _totalCharacterCount;
        private float _revealProgress;
        private float _visibilityBlend;
        private int _lineNumber;
        private int _totalLines;
        private RectTransform _panelRect;

        public event Action ContinueClicked;

        public bool IsVisible => _isVisible;
        public bool IsRevealing => _isRevealing;
        public string CurrentSpeaker => _currentSpeaker;
        public string CurrentFullText => _currentFullText;
        public TMP_Text SpeakerText => speakerText;
        public TMP_Text BodyText => bodyText;
        public TMP_Text ContinueHintText => continueHintText;
        public UnityEngine.UI.Button ContinueButton => continueButton;
        public TMP_Text LineProgressText => lineProgressText;

        private void Awake()
        {
            CacheReferences();
            ApplyPaletteDefaults();
            ApplyImmediateHiddenState();
        }

        private void OnEnable()
        {
            if (continueButton != null)
            {
                continueButton.onClick.RemoveListener(HandleContinueButtonClicked);
                continueButton.onClick.AddListener(HandleContinueButtonClicked);
            }
        }

        private void OnDisable()
        {
            if (continueButton != null)
                continueButton.onClick.RemoveListener(HandleContinueButtonClicked);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f)
                return;

            UpdateTypewriter(dt);
            UpdateFade(dt);
            UpdateContinueHintPulse();
        }

        private void LateUpdate()
        {
            if (_isVisible || _visibilityBlend > 0.001f)
                SyncDropShadowGeometry();
        }

        public void SetLineProgress(int currentOneBased, int totalLines)
        {
            _lineNumber = Mathf.Max(0, currentOneBased);
            _totalLines = Mathf.Max(0, totalLines);
            RefreshLineProgressDisplay();
        }

        public void ShowLine(
            string speaker,
            string text,
            bool showContinueHint,
            bool isLastLine,
            bool isMemoryWhisper = false)
        {
            CacheReferences();
            _currentSpeaker = speaker ?? string.Empty;
            _currentFullText = text ?? string.Empty;
            _isVisible = true;

            if (dropShadowRoot != null && dropShadowRoot != gameObject && !dropShadowRoot.activeSelf)
                dropShadowRoot.SetActive(true);

            if (panelRoot != null && panelRoot != gameObject && !panelRoot.activeSelf)
                panelRoot.SetActive(true);

            Color accentColor = isMemoryWhisper ? Palette.AccentMemory : Palette.AccentWarm;
            bool hasSpeaker = !string.IsNullOrWhiteSpace(_currentSpeaker);

            if (speakerHeaderRoot != null)
                speakerHeaderRoot.SetActive(hasSpeaker);

            if (speakerText != null)
            {
                speakerText.gameObject.SetActive(hasSpeaker);
                speakerText.text = _currentSpeaker;
                speakerText.color = accentColor;
            }

            if (speakerAccentBar != null)
            {
                speakerAccentBar.gameObject.SetActive(hasSpeaker);
                speakerAccentBar.color = accentColor;
            }

            if (headerDividerImage != null)
            {
                headerDividerImage.gameObject.SetActive(hasSpeaker);
                headerDividerImage.color = WithAlpha(accentColor, 0.44f);
            }

            RefreshLineProgressDisplay();
            ApplyAccentTheme(accentColor, isMemoryWhisper);

            if (bodyText != null)
            {
                bodyText.fontStyle = isMemoryWhisper ? FontStyles.Italic : FontStyles.Normal;
                bodyText.color = isMemoryWhisper
                    ? Color.Lerp(Palette.HeroSecondary, Palette.AccentMemory, 0.14f)
                    : Color.Lerp(Palette.HeroSecondary, Color.white, 0.25f);
                bodyText.text = _currentFullText;

                int parsedLength = _currentFullText.Length;
                if (bodyText.font != null)
                {
                    bodyText.ForceMeshUpdate();
                    if (bodyText.textInfo != null && bodyText.textInfo.characterCount > 0)
                        parsedLength = bodyText.textInfo.characterCount;
                }

                _totalCharacterCount = parsedLength;

                if (typewriterCharsPerSecond > 0f && _totalCharacterCount > 0)
                {
                    _revealProgress = 0f;
                    _isRevealing = true;
                    bodyText.maxVisibleCharacters = 0;
                }
                else
                {
                    _revealProgress = _totalCharacterCount;
                    _isRevealing = false;
                    bodyText.maxVisibleCharacters = int.MaxValue;
                }
            }
            else
            {
                _totalCharacterCount = _currentFullText.Length;
                _isRevealing = false;
            }

            if (footerRowRoot != null)
                footerRowRoot.SetActive(showContinueHint);

            if (continueHintText != null)
            {
                continueHintText.gameObject.SetActive(showContinueHint);
                continueHintText.text = isLastLine
                    ? LocalizationService.GetText(finishHintKey, finishHintLabel)
                    : LocalizationService.GetText(continueHintKey, continueHintLabel);
                UpdateContinueHintPulse();
            }

            if (continueButton != null)
            {
                continueButton.gameObject.SetActive(showContinueHint);
                continueButton.interactable = showContinueHint;
            }

            if (canvasGroup != null)
            {
                canvasGroup.interactable = showContinueHint;
                canvasGroup.blocksRaycasts = showContinueHint;
            }

            if (fadeSpeed <= 0f)
            {
                _visibilityBlend = 1f;
                ApplyVisibilityVisuals(1f);
            }
            else
            {
                ApplyVisibilityVisuals(_visibilityBlend);
            }

            if (_panelRect != null)
                UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(_panelRect);

            SyncDropShadowGeometry();
            PlayClip(advanceClip);
        }

        public void CompleteRevealImmediate()
        {
            _isRevealing = false;
            _revealProgress = _totalCharacterCount;

            if (bodyText != null)
                bodyText.maxVisibleCharacters = int.MaxValue;

            UpdateContinueHintPulse();
        }

        public void Hide()
        {
            _isVisible = false;
            _isRevealing = false;

            if (continueButton != null)
                continueButton.interactable = false;

            if (canvasGroup != null)
            {
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
                if (fadeSpeed <= 0f)
                {
                    _visibilityBlend = 0f;
                    ApplyVisibilityVisuals(0f);
                    SetPanelsActive(false);
                }
            }
            else
            {
                SetPanelsActive(false);
            }
        }

        public void SetTypewriterSpeed(float charsPerSecond)
        {
            typewriterCharsPerSecond = Mathf.Max(0f, charsPerSecond);
        }

        public void SetFadeSpeed(float speed)
        {
            fadeSpeed = Mathf.Max(0f, speed);
        }

        public void BindReferences(
            CanvasGroup group,
            GameObject root,
            UnityEngine.UI.Image background,
            UnityEngine.UI.Image accentBar,
            TMP_Text speaker,
            TMP_Text body,
            TMP_Text continueHint,
            UnityEngine.UI.Button button,
            GameObject speakerHeader = null)
        {
            if (continueButton != null)
                continueButton.onClick.RemoveListener(HandleContinueButtonClicked);

            canvasGroup = group;
            panelRoot = root;
            panelBackground = background;
            speakerHeaderRoot = speakerHeader;
            speakerAccentBar = accentBar;
            speakerText = speaker;
            bodyText = body;
            continueHintText = continueHint;
            continueButton = button;
            _panelRect = panelRoot != null ? panelRoot.GetComponent<RectTransform>() : null;

            if (continueButton != null && Application.isPlaying && isActiveAndEnabled)
                continueButton.onClick.AddListener(HandleContinueButtonClicked);

            ApplyPaletteDefaults();
        }

        public void BindStyleReferences(
            GameObject shadowRoot,
            RectTransform shadowRect,
            UnityEngine.UI.Image borderFrame,
            UnityEngine.UI.Image topAccentLine,
            UnityEngine.UI.Image leftAccentStrip,
            UnityEngine.UI.Image headerDivider,
            GameObject footerRow,
            UnityEngine.UI.Image continueBorder,
            TMP_Text lineProgress)
        {
            dropShadowRoot = shadowRoot;
            dropShadowRect = shadowRect;
            borderFrameImage = borderFrame;
            topAccentLineImage = topAccentLine;
            leftAccentStripImage = leftAccentStrip;
            headerDividerImage = headerDivider;
            footerRowRoot = footerRow;
            continueButtonBorder = continueBorder;
            lineProgressText = lineProgress;

            ApplyPaletteDefaults();
        }

        private void UpdateTypewriter(float dt)
        {
            if (!_isVisible || !_isRevealing)
                return;

            _revealProgress += typewriterCharsPerSecond * dt;
            int visibleCount = Mathf.FloorToInt(_revealProgress);

            if (visibleCount >= _totalCharacterCount)
            {
                CompleteRevealImmediate();
            }
            else if (bodyText != null)
            {
                bodyText.maxVisibleCharacters = Mathf.Max(0, visibleCount);
            }
        }

        private void UpdateFade(float dt)
        {
            if (canvasGroup == null)
                return;

            float target = _isVisible ? 1f : 0f;
            if (fadeSpeed <= 0f)
            {
                _visibilityBlend = target;
                ApplyVisibilityVisuals(target);
            }
            else if (!Mathf.Approximately(_visibilityBlend, target))
            {
                _visibilityBlend = Mathf.MoveTowards(_visibilityBlend, target, fadeSpeed * dt);
                ApplyVisibilityVisuals(_visibilityBlend);
            }

            if (!_isVisible && _visibilityBlend <= 0.001f)
                SetPanelsActive(false);
        }

        private void ApplyVisibilityVisuals(float linearBlend)
        {
            float eased = linearBlend * linearBlend * (3f - 2f * linearBlend);

            if (canvasGroup != null)
                canvasGroup.alpha = eased;

            if (_panelRect != null && panelRoot != null && panelRoot != gameObject)
            {
                float yOffset = Mathf.Lerp(-10f, 0f, eased);
                _panelRect.anchoredPosition = new Vector2(0f, yOffset);
            }

            SyncDropShadowGeometry();
        }

        private void SyncDropShadowGeometry()
        {
            if (dropShadowRect == null || _panelRect == null)
                return;

            Vector2 cardSize = _panelRect.rect.size;
            if (cardSize.x > 0f && cardSize.y > 0f)
                dropShadowRect.sizeDelta = cardSize + new Vector2(36f, 36f);

            Vector2 panelPos = (panelRoot != null && panelRoot != gameObject) ? _panelRect.anchoredPosition : Vector2.zero;
            dropShadowRect.anchoredPosition = panelPos + new Vector2(0f, -4f);
        }

        private void UpdateContinueHintPulse()
        {
            if (continueHintText == null || !continueHintText.gameObject.activeSelf)
                return;

            float alpha = _isVisible && !_isRevealing
                ? 0.87f + 0.13f * Mathf.Sin(Time.unscaledTime * 2.8f)
                : 0.55f;
            continueHintText.color = WithAlpha(Palette.HeroSecondary, alpha);
        }

        private void RefreshLineProgressDisplay()
        {
            if (lineProgressText == null)
                return;

            bool showProgress = _totalLines > 1 && _lineNumber > 0;
            lineProgressText.gameObject.SetActive(showProgress);
            if (showProgress)
            {
                lineProgressText.text = $"{_lineNumber} / {_totalLines}";
                lineProgressText.color = WithAlpha(Palette.FogMist, 0.80f);
            }
        }

        private void ApplyAccentTheme(Color accentColor, bool isMemoryWhisper)
        {
            if (borderFrameImage != null)
            {
                borderFrameImage.color = isMemoryWhisper
                    ? WithAlpha(Palette.AccentMemory, 0.42f)
                    : WithAlpha(Palette.FogMist, 0.28f);
            }

            if (topAccentLineImage != null)
                topAccentLineImage.color = WithAlpha(accentColor, 0.65f);

            if (leftAccentStripImage != null)
                leftAccentStripImage.color = WithAlpha(accentColor, 0.85f);

            if (continueButtonBorder != null)
                continueButtonBorder.color = WithAlpha(accentColor, 0.56f);
        }

        private void ApplyImmediateHiddenState()
        {
            _isVisible = false;
            _isRevealing = false;
            _visibilityBlend = 0f;

            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
            }

            if (_panelRect != null && panelRoot != null && panelRoot != gameObject)
                _panelRect.anchoredPosition = new Vector2(0f, -10f);

            SetPanelsActive(false);
        }

        private void SetPanelsActive(bool active)
        {
            if (panelRoot != null && panelRoot != gameObject && panelRoot.activeSelf != active)
                panelRoot.SetActive(active);

            if (dropShadowRoot != null && dropShadowRoot != gameObject && dropShadowRoot.activeSelf != active)
                dropShadowRoot.SetActive(active);
        }

        private void ApplyPaletteDefaults()
        {
            if (panelBackground != null)
                panelBackground.color = WithAlpha(Palette.ShadowCool, 0.91f);

            if (bodyText != null)
                bodyText.color = Color.Lerp(Palette.HeroSecondary, Color.white, 0.25f);

            if (continueHintText != null)
                continueHintText.color = Palette.HeroSecondary;

            if (lineProgressText != null)
                lineProgressText.color = WithAlpha(Palette.FogMist, 0.80f);

            ApplyAccentTheme(Palette.AccentWarm, isMemoryWhisper: false);
        }

        private void CacheReferences()
        {
            if (canvasGroup == null)
                canvasGroup = GetComponent<CanvasGroup>();
            if (_panelRect == null && panelRoot != null)
                _panelRect = panelRoot.GetComponent<RectTransform>();
        }

        private void HandleContinueButtonClicked()
        {
            if (_isVisible)
                ContinueClicked?.Invoke();
        }

        private void PlayClip(AudioClip clip)
        {
            if (uiAudioSource != null && clip != null)
                uiAudioSource.PlayOneShot(clip);
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }
    }
}
