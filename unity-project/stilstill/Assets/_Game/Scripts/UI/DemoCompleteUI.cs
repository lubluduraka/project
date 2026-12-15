using System;
using MistAndEcho.Core;
using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MistAndEcho.UI
{
    /// <summary>
    /// TASK-14: Localized (RU/EN) end-of-demo overlay shown by <see cref="ZoneTransitionTrigger"/>
    /// when the next zone is not included in the build. Locks input cleanly via <see cref="UIOverlayGate"/>
    /// and restarts the current shore run on button press or Enter.
    /// </summary>
    public sealed class DemoCompleteUI : MonoBehaviour
    {
        public const string TitleKey = "demo.complete.title";
        public const string SubtitleKey = "demo.complete.subtitle";
        public const string BodyKey = "demo.complete.body";
        public const string RestartKey = "demo.complete.restart";
        public const string HintKey = "demo.complete.hint";

        [Header("References")]
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text subtitleText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private TMP_Text hintText;
        [SerializeField] private Button restartButton;
        [SerializeField] private TMP_Text restartButtonLabel;
        [SerializeField] private BoolEventChannelSO overlayChannel;

        private BoolEventChannelSO _activeOverlay;
        private Action _restartOverride;
        private Action _onClosed;
        private bool _hasOverlayLock;
        private bool _restarting;

        public bool IsOpen { get; private set; }
        public Button RestartButton => restartButton;
        public TMP_Text TitleText => titleText;
        public TMP_Text SubtitleText => subtitleText;
        public TMP_Text BodyText => bodyText;
        public TMP_Text RestartButtonLabel => restartButtonLabel;
        public TMP_Text HintText => hintText;

        private void Awake()
        {
            if (canvasGroup == null)
                canvasGroup = GetComponent<CanvasGroup>();

            if (restartButton != null)
            {
                restartButton.onClick.RemoveListener(TriggerRestart);
                restartButton.onClick.AddListener(TriggerRestart);
            }

            SetVisible(false);
        }

        private void OnEnable()
        {
            LocalizationService.LanguageChanged += HandleLanguageChanged;
            RefreshLocalizedText();
        }

        private void OnDisable()
        {
            LocalizationService.LanguageChanged -= HandleLanguageChanged;
            ReleaseLock();
            IsOpen = false;
        }

        private void Update()
        {
            if (!IsOpen)
                return;

            var keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
                TriggerRestart();
        }

        public void Configure(
            CanvasGroup group,
            GameObject root,
            TMP_Text title,
            TMP_Text subtitle,
            TMP_Text body,
            TMP_Text hint,
            Button restart,
            TMP_Text restartLabel,
            BoolEventChannelSO overlay)
        {
            canvasGroup = group;
            panelRoot = root;
            titleText = title;
            subtitleText = subtitle;
            bodyText = body;
            hintText = hint;
            restartButton = restart;
            restartButtonLabel = restartLabel;
            overlayChannel = overlay;

            if (restartButton != null)
            {
                restartButton.onClick.RemoveListener(TriggerRestart);
                restartButton.onClick.AddListener(TriggerRestart);
            }

            RefreshLocalizedText();
        }

        public void Show(
            BoolEventChannelSO overlayOverride = null,
            Action restartOverride = null,
            Action onClosed = null)
        {
            if (IsOpen)
                return;

            _restartOverride = restartOverride;
            _onClosed = onClosed;
            _restarting = false;

            if (overlayOverride != null)
                overlayChannel = overlayOverride;

            AcquireLock();
            IsOpen = true;
            RefreshLocalizedText();
            SetVisible(true);

            if (restartButton != null)
                restartButton.Select();
        }

        public void Close()
        {
            if (!IsOpen)
                return;

            IsOpen = false;
            SetVisible(false);
            ReleaseLock();

            var callback = _onClosed;
            _onClosed = null;
            callback?.Invoke();
        }

        public void TriggerRestart()
        {
            if (!IsOpen || _restarting)
                return;

            _restarting = true;
            IsOpen = false;
            SetVisible(false);
            ReleaseLock();

            Action overrideAction = _restartOverride;
            _restartOverride = null;
            _onClosed = null;

            if (overrideAction != null)
            {
                overrideAction.Invoke();
                return;
            }

            SceneManager.LoadScene(gameObject.scene.name);
        }

        public void RefreshLocalizedText()
        {
            if (titleText != null)
                titleText.text = LocalizationService.GetText(TitleKey, "Берег позади");
            if (subtitleText != null)
                subtitleText.text = LocalizationService.GetText(SubtitleKey, "Конец демо · Зона 1");
            if (bodyText != null)
                bodyText.text = LocalizationService.GetText(
                    BodyKey,
                    "Ворота открыты, но дорога в посёлок ещё скрыта в тумане.\nВы можете начать прогулку по берегу заново.");
            if (restartButtonLabel != null)
                restartButtonLabel.text = LocalizationService.GetText(RestartKey, "Начать заново");
            if (hintText != null)
                hintText.text = LocalizationService.GetText(HintKey, "[ Enter ] Начать заново");
        }

        private void HandleLanguageChanged(string _)
        {
            RefreshLocalizedText();
        }

        private void SetVisible(bool visible)
        {
            if (panelRoot != null)
                panelRoot.SetActive(visible);

            if (canvasGroup != null)
            {
                canvasGroup.alpha = visible ? 1f : 0f;
                canvasGroup.interactable = visible;
                canvasGroup.blocksRaycasts = visible;
            }
        }

        private void AcquireLock()
        {
            BoolEventChannelSO targetOverlay = overlayChannel;
            if (targetOverlay == null || _hasOverlayLock)
                return;

            _activeOverlay = targetOverlay;
            _hasOverlayLock = UIOverlayGate.Acquire(_activeOverlay, this);
        }

        private void ReleaseLock()
        {
            if (_hasOverlayLock && _activeOverlay != null)
                UIOverlayGate.Release(_activeOverlay, this);

            _hasOverlayLock = false;
            _activeOverlay = null;
        }
    }
}
