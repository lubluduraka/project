using UnityEngine;
using UnityEngine.UIElements;

namespace MistAndEcho.UI
{
    /// <summary>
    /// Drop-in runtime HUD controller replacing legacy OnGUI overlays in ChapterOneController,
    /// SchoolChapter, and CampChapter. Uses GameHUD.uxml / GameHUD.uss matching MainMenu.uss.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class GameHUDController : MonoBehaviour
    {
        private UIDocument _document;
        private VisualElement _root;
        private VisualElement _echoVignette;
        private VisualElement _objectiveCard;
        private Label _chapterLabel;
        private Label _goalLabel;
        private VisualElement _unreadDot;
        private VisualElement _echoBadge;
        private VisualElement _promptContainer;
        private Label _promptKey;
        private Label _promptText;
        private VisualElement _holdTrack;
        private VisualElement _holdFill;
        private VisualElement _subtitleCard;
        private Label _subtitleSpeaker;
        private Label _subtitleText;
        private VisualElement _saveToast;
        private Label _saveToastText;

        private float _subtitleTimer;
        private float _saveToastTimer;
        private float _targetEchoBlend;
        private float _currentEchoBlend;
        private bool _unreadActive;
        private float _pulseTime;

        private void OnEnable()
        {
            _document = GetComponent<UIDocument>();
            if (!_document || _document.rootVisualElement == null) return;

            var top = _document.rootVisualElement;
            _root = top.Q<VisualElement>("hud-root");
            _echoVignette = top.Q<VisualElement>("echo-vignette");
            _objectiveCard = top.Q<VisualElement>("objective-card");
            _chapterLabel = top.Q<Label>("chapter-label");
            _goalLabel = top.Q<Label>("goal-label");
            _unreadDot = top.Q<VisualElement>("unread-dot");
            _echoBadge = top.Q<VisualElement>("echo-badge");
            _promptContainer = top.Q<VisualElement>("prompt-container");
            _promptKey = top.Q<Label>("prompt-key");
            _promptText = top.Q<Label>("prompt-text");
            _holdTrack = top.Q<VisualElement>("hold-track");
            _holdFill = top.Q<VisualElement>("hold-fill");
            _subtitleCard = top.Q<VisualElement>("subtitle-card");
            _subtitleSpeaker = top.Q<Label>("subtitle-speaker");
            _subtitleText = top.Q<Label>("subtitle-text");
            _saveToast = top.Q<VisualElement>("save-toast");
            _saveToastText = top.Q<Label>("save-toast-text");
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (_subtitleTimer > 0f)
            {
                _subtitleTimer -= dt;
                if (_subtitleTimer <= 0f) HideSubtitle();
            }

            if (_saveToastTimer > 0f)
            {
                _saveToastTimer -= dt;
                if (_saveToastTimer <= 0f && _saveToast != null)
                    _saveToast.AddToClassList("hidden");
            }

            _currentEchoBlend = Mathf.MoveTowards(_currentEchoBlend, _targetEchoBlend, dt * 4.5f);
            if (_echoVignette != null)
                _echoVignette.style.opacity = _currentEchoBlend;

            if (_unreadActive && _unreadDot != null)
            {
                _pulseTime += dt * 3.2f;
                _unreadDot.style.opacity = 0.45f + 0.55f * (0.5f + 0.5f * Mathf.Sin(_pulseTime));
            }
        }

        public void SetHudVisible(bool visible)
        {
            if (_root == null) return;
            _root.EnableInClassList("hidden", !visible);
        }

        public void SetObjective(string chapterTitle, string objectiveText)
        {
            if (_chapterLabel != null) _chapterLabel.text = (chapterTitle ?? string.Empty).ToUpperInvariant();
            if (_goalLabel != null) _goalLabel.text = objectiveText ?? string.Empty;
            if (_objectiveCard != null)
                _objectiveCard.EnableInClassList("hidden", string.IsNullOrWhiteSpace(objectiveText));
        }

        public void SetNotebookUnread(bool hasUnread)
        {
            _unreadActive = hasUnread;
            if (_unreadDot == null) return;
            _unreadDot.EnableInClassList("hidden", !hasUnread);
            if (!hasUnread) _unreadDot.style.opacity = 1f;
        }

        public void SetEchoUnlocked(bool unlocked)
        {
            if (_echoBadge != null)
                _echoBadge.EnableInClassList("hidden", !unlocked);
        }

        public void SetEchoBlend(float blend, bool active)
        {
            _targetEchoBlend = Mathf.Clamp01(blend);
            if (_echoBadge != null)
                _echoBadge.EnableInClassList("echo-active", active);
        }

        /// <summary>
        /// Displays an interaction prompt. Pass clean action text WITHOUT "[E]" / "E ·" prefixes.
        /// Set holdProgress in [0..1] when showing a hold-to-interact bar, or &lt; 0 to hide the bar.
        /// </summary>
        public void SetPrompt(string keyGlyph, string actionText, float holdProgress = -1f)
        {
            if (_promptContainer == null) return;
            if (_promptKey != null) _promptKey.text = string.IsNullOrWhiteSpace(keyGlyph) ? "E" : keyGlyph.Trim();
            if (_promptText != null) _promptText.text = actionText ?? string.Empty;
            _promptContainer.RemoveFromClassList("hidden");

            bool showHold = holdProgress >= 0f;
            if (_holdTrack != null) _holdTrack.EnableInClassList("hidden", !showHold);
            if (showHold && _holdFill != null)
                _holdFill.style.width = Length.Percent(Mathf.Clamp01(holdProgress) * 100f);
        }

        public void HidePrompt()
        {
            if (_promptContainer != null) _promptContainer.AddToClassList("hidden");
            if (_holdTrack != null) _holdTrack.AddToClassList("hidden");
        }

        public void ShowSubtitle(string speaker, string text, float durationSeconds = 4f)
        {
            if (_subtitleCard == null || string.IsNullOrWhiteSpace(text)) return;
            bool hasSpeaker = !string.IsNullOrWhiteSpace(speaker);
            if (_subtitleSpeaker != null)
            {
                _subtitleSpeaker.text = hasSpeaker ? speaker.ToUpperInvariant() : string.Empty;
                _subtitleSpeaker.EnableInClassList("hidden", !hasSpeaker);
            }
            if (_subtitleText != null) _subtitleText.text = text;
            _subtitleCard.RemoveFromClassList("hidden");
            _subtitleTimer = Mathf.Max(0.5f, durationSeconds);
        }

        public void HideSubtitle()
        {
            if (_subtitleCard != null) _subtitleCard.AddToClassList("hidden");
            _subtitleTimer = 0f;
        }

        public void ShowSaveToast(string message = "СОХРАНЕНО", float durationSeconds = 2.4f)
        {
            if (_saveToast == null) return;
            if (_saveToastText != null) _saveToastText.text = (message ?? "СОХРАНЕНО").ToUpperInvariant();
            _saveToast.RemoveFromClassList("hidden");
            _saveToastTimer = Mathf.Max(0.5f, durationSeconds);
        }
    }
}
