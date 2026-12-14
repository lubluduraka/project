using System;
using MistAndEcho.Core;
using MistAndEcho.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MistAndEcho.Narrative
{
    /// <summary>
    /// Isolated ShadowCool modal overlay for reading letters and world notes.
    /// Pauses player movement and camera via <see cref="BoolEventChannelSO"/> (<c>OnUIOverlayToggled</c>)
    /// and restores control cleanly on close or disable.
    /// </summary>
    public sealed class NoteReaderUI : MonoBehaviour
    {
        [Header("Event Channels")]
        [SerializeField] private NoteEventChannelSO onNoteRequested;
        [SerializeField] private BoolEventChannelSO onUIOverlayToggled;

        [Header("UI References")]
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private GameObject overlayRoot;
        [SerializeField] private UnityEngine.UI.Image backdropDimmer;
        [SerializeField] private UnityEngine.UI.Image cardBackground;
        [SerializeField] private UnityEngine.UI.Image accentDivider;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private TMP_Text footerText;
        [SerializeField] private TMP_Text closeHintText;
        [SerializeField] private UnityEngine.UI.Button closeButton;
        [SerializeField] private UnityEngine.UI.ScrollRect bodyScrollRect;

        [Header("Input & Presentation")]
        [SerializeField] private InputActionReference closeInteractAction;
        [SerializeField] private bool allowKeyboardAndGamepadClose = true;
        [SerializeField, Min(0f)] private float fadeSpeed = 14f;
        [SerializeField] private string closeHintLabel = "[E / Esc] Закрыть";
        [SerializeField] private string closeHintKey = "ui.note.close";

        [Header("Audio Hook (Optional)")]
        [SerializeField] private AudioSource uiAudioSource;
        [SerializeField] private AudioClip openClip;
        [SerializeField] private AudioClip closeClip;

        private bool _isOpen;
        private bool _holdsOverlayLock;
        private int _openedFrame = -1;
        private NoteData _currentNote;

        public event Action<NoteData> NoteOpened;
        public event Action NoteClosed;

        public bool IsOpen => _isOpen;
        public NoteData CurrentNote => _currentNote;
        public TMP_Text TitleText => titleText;
        public TMP_Text BodyText => bodyText;
        public TMP_Text FooterText => footerText;
        public UnityEngine.UI.Button CloseButton => closeButton;
        public UnityEngine.UI.ScrollRect BodyScrollRect => bodyScrollRect;

        private void Awake()
        {
            CacheReferences();
            ApplyPaletteDefaults();
            ApplyImmediateClosedState();
        }

        private void OnEnable()
        {
            if (onNoteRequested != null)
                onNoteRequested.Raised += HandleNoteRequested;

            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(HandleCloseButtonClicked);
                closeButton.onClick.AddListener(HandleCloseButtonClicked);
            }

            if (closeInteractAction != null && closeInteractAction.action != null)
            {
                closeInteractAction.action.Enable();
                closeInteractAction.action.performed += HandleCloseActionPerformed;
            }
        }

        private void OnDisable()
        {
            if (onNoteRequested != null)
                onNoteRequested.Raised -= HandleNoteRequested;

            if (closeButton != null)
                closeButton.onClick.RemoveListener(HandleCloseButtonClicked);

            if (closeInteractAction != null && closeInteractAction.action != null)
                closeInteractAction.action.performed -= HandleCloseActionPerformed;

            if (_isOpen || _holdsOverlayLock)
                CloseNoteInternal(playSound: false);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt > 0f)
                UpdateFade(dt);

            if (_isOpen)
                HandleFallbackCloseInput();
        }

        public bool OpenNote(NoteData note)
        {
            if (!note.IsValid)
                return false;

            CacheReferences();
            _currentNote = note;
            _isOpen = true;
            _openedFrame = Time.frameCount;

            if (overlayRoot != null && overlayRoot != gameObject && !overlayRoot.activeSelf)
                overlayRoot.SetActive(true);

            if (titleText != null)
            {
                bool hasTitle = !string.IsNullOrWhiteSpace(note.Title);
                titleText.gameObject.SetActive(hasTitle);
                titleText.text = note.Title;
                titleText.color = Palette.HeroSecondary;
            }

            if (bodyText != null)
            {
                bodyText.text = note.Body;
                bodyText.color = Palette.HeroSecondary;
            }

            if (bodyScrollRect != null)
            {
                if (bodyScrollRect.content != null)
                    UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(bodyScrollRect.content);
                bodyScrollRect.verticalNormalizedPosition = 1f;
            }

            if (footerText != null)
            {
                bool hasFooter = !string.IsNullOrWhiteSpace(note.Footer);
                footerText.gameObject.SetActive(hasFooter);
                footerText.text = note.Footer;
                footerText.color = Palette.FogMist;
            }

            if (closeHintText != null)
            {
                closeHintText.text = LocalizationService.GetText(closeHintKey, closeHintLabel);
                closeHintText.color = Palette.FogMist;
            }

            if (closeButton != null)
                closeButton.interactable = true;

            if (canvasGroup != null)
            {
                canvasGroup.interactable = true;
                canvasGroup.blocksRaycasts = true;
                if (fadeSpeed <= 0f)
                    canvasGroup.alpha = 1f;
            }

            if (!_holdsOverlayLock)
                _holdsOverlayLock = UIOverlayGate.Acquire(onUIOverlayToggled, this);

            PlayClip(openClip);
            NoteOpened?.Invoke(note);
            return true;
        }

        public void CloseNote()
        {
            if (!_isOpen)
                return;

            CloseNoteInternal(playSound: true);
        }

        public void SetFadeSpeed(float speed)
        {
            fadeSpeed = Mathf.Max(0f, speed);
        }

        public void Configure(
            NoteEventChannelSO noteChannel,
            BoolEventChannelSO overlayChannel,
            InputActionReference closeAction = null)
        {
            bool shouldRebind = Application.isPlaying && isActiveAndEnabled;
            if (shouldRebind)
                OnDisable();

            onNoteRequested = noteChannel;
            onUIOverlayToggled = overlayChannel;
            closeInteractAction = closeAction;

            if (shouldRebind)
                OnEnable();
        }

        public void BindReferences(
            CanvasGroup group,
            GameObject root,
            UnityEngine.UI.Image dimmer,
            UnityEngine.UI.Image card,
            UnityEngine.UI.Image divider,
            TMP_Text title,
            TMP_Text body,
            TMP_Text footer,
            TMP_Text closeHint,
            UnityEngine.UI.Button button,
            UnityEngine.UI.ScrollRect scrollRect = null)
        {
            if (closeButton != null)
                closeButton.onClick.RemoveListener(HandleCloseButtonClicked);

            canvasGroup = group;
            overlayRoot = root;
            backdropDimmer = dimmer;
            cardBackground = card;
            accentDivider = divider;
            titleText = title;
            bodyText = body;
            footerText = footer;
            closeHintText = closeHint;
            closeButton = button;
            bodyScrollRect = scrollRect;

            if (closeButton != null && Application.isPlaying && isActiveAndEnabled)
                closeButton.onClick.AddListener(HandleCloseButtonClicked);

            ApplyPaletteDefaults();
        }

        private void CloseNoteInternal(bool playSound)
        {
            bool wasOpen = _isOpen;
            _isOpen = false;
            _currentNote = default;

            if (closeButton != null)
                closeButton.interactable = false;

            if (canvasGroup != null)
            {
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
                if (fadeSpeed <= 0f)
                {
                    canvasGroup.alpha = 0f;
                    if (overlayRoot != null && overlayRoot != gameObject)
                        overlayRoot.SetActive(false);
                }
            }
            else if (overlayRoot != null && overlayRoot != gameObject)
            {
                overlayRoot.SetActive(false);
            }

            if (_holdsOverlayLock)
            {
                _holdsOverlayLock = false;
                UIOverlayGate.Release(onUIOverlayToggled, this);
            }

            if (playSound && wasOpen)
                PlayClip(closeClip);

            if (wasOpen)
                NoteClosed?.Invoke();
        }

        private void UpdateFade(float dt)
        {
            if (canvasGroup == null)
                return;

            float targetAlpha = _isOpen ? 1f : 0f;
            if (fadeSpeed <= 0f)
            {
                canvasGroup.alpha = targetAlpha;
            }
            else if (!Mathf.Approximately(canvasGroup.alpha, targetAlpha))
            {
                canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, targetAlpha, fadeSpeed * dt);
            }

            if (!_isOpen && canvasGroup.alpha <= 0.001f && overlayRoot != null && overlayRoot != gameObject && overlayRoot.activeSelf)
                overlayRoot.SetActive(false);
        }

        private void ApplyImmediateClosedState()
        {
            _isOpen = false;
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
            }

            if (overlayRoot != null && overlayRoot != gameObject)
                overlayRoot.SetActive(false);
        }

        private void ApplyPaletteDefaults()
        {
            if (backdropDimmer != null)
            {
                Color dim = Palette.ShadowCool;
                dim.a = 0.62f;
                backdropDimmer.color = dim;
            }

            if (cardBackground != null)
            {
                Color card = Palette.ShadowCool;
                card.a = 0.94f;
                cardBackground.color = card;
            }

            if (accentDivider != null)
                accentDivider.color = Palette.AccentWarm;

            if (titleText != null)
                titleText.color = Palette.HeroSecondary;

            if (bodyText != null)
                bodyText.color = Palette.HeroSecondary;

            if (footerText != null)
                footerText.color = Palette.FogMist;

            if (closeHintText != null)
                closeHintText.color = Palette.FogMist;
        }

        private void CacheReferences()
        {
            if (canvasGroup == null)
                canvasGroup = GetComponent<CanvasGroup>();
        }

        private void HandleNoteRequested(NoteData note)
        {
            OpenNote(note);
        }

        private bool CanHandleCloseInput(bool checkOpenedFrame = true)
        {
            int frame = Time.frameCount;
            if (!_isOpen || (checkOpenedFrame && frame == _openedFrame))
                return false;

            if (!UIOverlayGate.IsTopOwner(onUIOverlayToggled, this))
                return false;

            if (UIOverlayGate.GetLastReleaseFrame(onUIOverlayToggled) == frame)
                return false;

            return true;
        }

        private void HandleCloseButtonClicked()
        {
            if (CanHandleCloseInput(checkOpenedFrame: false))
                CloseNote();
        }

        private void HandleCloseActionPerformed(InputAction.CallbackContext _)
        {
            if (CanHandleCloseInput())
                CloseNote();
        }

        private void HandleFallbackCloseInput()
        {
            if (!allowKeyboardAndGamepadClose || !CanHandleCloseInput())
                return;

            bool hasActiveCloseAction = closeInteractAction != null && closeInteractAction.action != null;

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                bool pressed = keyboard.escapeKey.wasPressedThisFrame ||
                               keyboard.spaceKey.wasPressedThisFrame ||
                               (!hasActiveCloseAction && keyboard.eKey.wasPressedThisFrame);
                if (pressed)
                {
                    CloseNote();
                    return;
                }
            }

            Gamepad gamepad = Gamepad.current;
            if (gamepad != null &&
                (gamepad.buttonEast.wasPressedThisFrame ||
                 gamepad.buttonSouth.wasPressedThisFrame ||
                 (!hasActiveCloseAction && gamepad.buttonNorth.wasPressedThisFrame)))
            {
                CloseNote();
            }
        }

        private void PlayClip(AudioClip clip)
        {
            if (uiAudioSource != null && clip != null)
                uiAudioSource.PlayOneShot(clip);
        }
    }
}
