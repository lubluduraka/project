using MistAndEcho.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MistAndEcho.UI
{
    /// <summary>
    /// Stylized Art Bible button feedback: translucent ShadowCool fill, left AccentWarm indicator bar,
    /// smooth +8px horizontal text shift on hover/select (using unscaledDeltaTime so it works while paused),
    /// and optional audio hooks for hover/click.
    /// </summary>
    public sealed class MenuButtonHighlight : MonoBehaviour,
        IPointerEnterHandler,
        IPointerExitHandler,
        ISelectHandler,
        IDeselectHandler,
        IPointerDownHandler,
        IPointerUpHandler
    {
        [Header("Visual References")]
        [SerializeField] private UnityEngine.UI.Button button;
        [SerializeField] private UnityEngine.UI.Image backgroundImage;
        [SerializeField] private UnityEngine.UI.Image accentBarImage;
        [SerializeField] private RectTransform labelTransform;
        [SerializeField] private TMP_Text labelText;

        [Header("Motion & Palette")]
        [SerializeField] private float hoverShiftX = 8f;
        [SerializeField, Min(1f)] private float transitionSpeed = 14f;
        [SerializeField, Range(0f, 1f)] private float normalBgAlpha = 0.72f;
        [SerializeField, Range(0f, 1f)] private float highlightedBgAlpha = 0.94f;
        [SerializeField, Range(0f, 1f)] private float pressedBgAlpha = 0.98f;

        [Header("Audio Hook (Optional)")]
        [SerializeField] private AudioSource uiAudioSource;
        [SerializeField] private AudioClip hoverClip;
        [SerializeField] private AudioClip clickClip;

        private bool _isHovered;
        private bool _isSelected;
        private bool _isPressed;
        private bool _lastInteractable = true;
        private float _blend;
        private Vector2 _baseLabelPos;
        private bool _hasCapturedBasePos;

        private void Awake()
        {
            CacheReferences();
            CaptureBasePosition();
            ApplyVisualStateImmediate(0f);
        }

        private void OnEnable()
        {
            CacheReferences();
            CaptureBasePosition();
            _isHovered = false;
            _isSelected = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;
            _isPressed = false;
            _blend = _isSelected ? 1f : 0f;
            ApplyVisualStateImmediate(_blend);

            if (button != null)
            {
                button.onClick.RemoveListener(HandleClickSound);
                button.onClick.AddListener(HandleClickSound);
            }
        }

        private void OnDisable()
        {
            if (button != null)
                button.onClick.RemoveListener(HandleClickSound);

            _isHovered = false;
            _isSelected = false;
            _isPressed = false;
            _blend = 0f;
            ApplyVisualStateImmediate(0f);
        }

        private void Update()
        {
            bool interactable = IsButtonInteractable();
            bool interactableChanged = interactable != _lastInteractable;
            if (!interactable)
            {
                _isHovered = false;
                _isPressed = false;
            }

            float target = interactable && (_isHovered || _isSelected || _isPressed) ? 1f : 0f;
            float dt = Time.unscaledDeltaTime;

            if (!Mathf.Approximately(_blend, target))
            {
                _blend = Mathf.MoveTowards(_blend, target, transitionSpeed * Mathf.Max(dt, 0.0001f));
                ApplyVisualStateImmediate(_blend);
            }
            else if (interactableChanged)
            {
                ApplyVisualStateImmediate(_blend);
            }
        }

        public bool IsVisuallyHighlighted => _isHovered || _isSelected || _isPressed;

        public void BindReferences(
            UnityEngine.UI.Button targetButton,
            UnityEngine.UI.Image background,
            UnityEngine.UI.Image accentBar,
            RectTransform labelRect,
            TMP_Text label)
        {
            button = targetButton;
            backgroundImage = background;
            accentBarImage = accentBar;
            labelTransform = labelRect;
            labelText = label;
            _hasCapturedBasePos = false;
            CaptureBasePosition();
            ApplyVisualStateImmediate(0f);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!IsButtonInteractable())
                return;

            bool wasActive = _isHovered || _isSelected;
            _isHovered = true;
            if (!wasActive)
                PlayClip(hoverClip);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _isHovered = false;
            _isPressed = false;
        }

        public void OnSelect(BaseEventData eventData)
        {
            if (!IsButtonInteractable())
                return;

            bool wasActive = _isHovered || _isSelected;
            _isSelected = true;
            if (!wasActive)
                PlayClip(hoverClip);
        }

        public void OnDeselect(BaseEventData eventData)
        {
            _isSelected = false;
            _isPressed = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!IsButtonInteractable())
                return;

            _isPressed = true;
            ApplyVisualStateImmediate(1f);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _isPressed = false;
        }

        private void HandleClickSound()
        {
            PlayClip(clickClip);
        }

        private void CacheReferences()
        {
            if (button == null)
                button = GetComponent<UnityEngine.UI.Button>();
            if (backgroundImage == null)
                backgroundImage = GetComponent<UnityEngine.UI.Image>();
            if (labelText == null)
                labelText = GetComponentInChildren<TMP_Text>(true);
            if (labelTransform == null && labelText != null)
                labelTransform = labelText.rectTransform;
        }

        private void CaptureBasePosition()
        {
            if (_hasCapturedBasePos || labelTransform == null)
                return;

            _baseLabelPos = labelTransform.anchoredPosition;
            _hasCapturedBasePos = true;
        }

        private bool IsButtonInteractable()
        {
            return button == null || button.IsInteractable();
        }

        private void ApplyVisualStateImmediate(float t)
        {
            bool interactable = IsButtonInteractable();
            _lastInteractable = interactable;

            if (backgroundImage != null)
            {
                Color restColor = Color.Lerp(Palette.ShadowCool, Palette.HeroPrimary, 0.55f);
                Color hoverColor = Color.Lerp(Palette.HeroPrimary, Palette.OvercastSky, 0.28f);
                Color bg = Color.Lerp(restColor, hoverColor, t);
                if (!interactable)
                    bg.a = normalBgAlpha * 0.45f;
                else if (_isPressed)
                    bg.a = pressedBgAlpha;
                else
                    bg.a = Mathf.Lerp(normalBgAlpha, highlightedBgAlpha, t);
                backgroundImage.color = bg;
            }

            if (accentBarImage != null)
            {
                Color bar = Palette.AccentWarm;
                bar.a = interactable ? t : 0f;
                accentBarImage.color = bar;
            }

            if (labelTransform != null && _hasCapturedBasePos)
            {
                float offsetX = interactable ? hoverShiftX * t : 0f;
                labelTransform.anchoredPosition = new Vector2(_baseLabelPos.x + offsetX, _baseLabelPos.y);
            }

            if (labelText != null)
            {
                if (!interactable)
                {
                    Color disabled = Palette.FogMist;
                    disabled.a = 0.45f;
                    labelText.color = disabled;
                }
                else
                {
                    labelText.color = Color.Lerp(Palette.HeroSecondary, Color.Lerp(Palette.HeroSecondary, Palette.AccentWarm, 0.28f), t);
                }
            }
        }

        private void PlayClip(AudioClip clip)
        {
            if (uiAudioSource != null && clip != null)
                uiAudioSource.PlayOneShot(clip);
        }
    }
}
