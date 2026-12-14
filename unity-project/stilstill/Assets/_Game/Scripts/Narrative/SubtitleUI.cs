using System;
using MistAndEcho.Core;
using MistAndEcho.Localization;
using TMPro;
using UnityEngine;

namespace MistAndEcho.Narrative
{
    /// <summary>
    /// Minimalist ShadowCool subtitle bar for NPC dialogue lines and memory whispers.
    /// Supports zero-allocation maxVisibleCharacters typewriter reveal and optional audio hooks.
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

        [Header("Presentation")]
        [SerializeField, Min(0f)] private float typewriterCharsPerSecond = 55f;
        [SerializeField, Min(0f)] private float fadeSpeed = 12f;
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

        public event Action ContinueClicked;

        public bool IsVisible => _isVisible;
        public bool IsRevealing => _isRevealing;
        public string CurrentSpeaker => _currentSpeaker;
        public string CurrentFullText => _currentFullText;
        public TMP_Text SpeakerText => speakerText;
        public TMP_Text BodyText => bodyText;
        public TMP_Text ContinueHintText => continueHintText;
        public UnityEngine.UI.Button ContinueButton => continueButton;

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

            if (bodyText != null)
            {
                bodyText.color = Palette.HeroSecondary;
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

            if (continueHintText != null)
            {
                continueHintText.gameObject.SetActive(showContinueHint);
                continueHintText.text = isLastLine
                    ? LocalizationService.GetText(finishHintKey, finishHintLabel)
                    : LocalizationService.GetText(continueHintKey, continueHintLabel);
                continueHintText.color = Palette.FogMist;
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
                if (fadeSpeed <= 0f)
                    canvasGroup.alpha = 1f;
            }

            if (panelRoot != null)
            {
                RectTransform panelRect = panelRoot.GetComponent<RectTransform>();
                if (panelRect != null)
                    UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(panelRect);
            }

            PlayClip(advanceClip);
        }

        public void CompleteRevealImmediate()
        {
            _isRevealing = false;
            _revealProgress = _totalCharacterCount;

            if (bodyText != null)
                bodyText.maxVisibleCharacters = int.MaxValue;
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
                    canvasGroup.alpha = 0f;
                    if (panelRoot != null && panelRoot != gameObject)
                        panelRoot.SetActive(false);
                }
            }
            else if (panelRoot != null && panelRoot != gameObject)
            {
                panelRoot.SetActive(false);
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

            if (continueButton != null && Application.isPlaying && isActiveAndEnabled)
                continueButton.onClick.AddListener(HandleContinueButtonClicked);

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

            float targetAlpha = _isVisible ? 1f : 0f;
            if (fadeSpeed <= 0f)
            {
                canvasGroup.alpha = targetAlpha;
            }
            else if (!Mathf.Approximately(canvasGroup.alpha, targetAlpha))
            {
                canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, targetAlpha, fadeSpeed * dt);
            }

            if (!_isVisible && canvasGroup.alpha <= 0.001f && panelRoot != null && panelRoot != gameObject && panelRoot.activeSelf)
                panelRoot.SetActive(false);
        }

        private void ApplyImmediateHiddenState()
        {
            _isVisible = false;
            _isRevealing = false;

            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
            }

            if (panelRoot != null && panelRoot != gameObject)
                panelRoot.SetActive(false);
        }

        private void ApplyPaletteDefaults()
        {
            if (panelBackground != null)
            {
                Color bg = Palette.ShadowCool;
                bg.a = 0.88f;
                panelBackground.color = bg;
            }

            if (bodyText != null)
                bodyText.color = Palette.HeroSecondary;

            if (continueHintText != null)
                continueHintText.color = Palette.FogMist;
        }

        private void CacheReferences()
        {
            if (canvasGroup == null)
                canvasGroup = GetComponent<CanvasGroup>();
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
    }
}
