using System;
using MistAndEcho.Core;
using MistAndEcho.Localization;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MistAndEcho.Narrative
{
    /// <summary>
    /// Orchestrates <see cref="DialogueSequenceSO"/> playback and transient subtitle lines,
    /// coordinating <see cref="SubtitleUI"/> and pausing player/camera controls via
    /// <see cref="BoolEventChannelSO"/> (<c>OnUIOverlayToggled</c>).
    /// </summary>
    public sealed class DialogueManager : MonoBehaviour
    {
        [Header("Event Channels")]
        [SerializeField] private DialogueEventChannelSO onDialogueRequested;
        [SerializeField] private StringEventChannelSO onSubtitleLineRequested;
        [SerializeField] private BoolEventChannelSO onUIOverlayToggled;

        [Header("UI & Input")]
        [SerializeField] private SubtitleUI subtitleUI;
        [SerializeField] private InputActionReference advanceAction;
        [SerializeField] private bool allowKeyboardAndGamepadFallback = true;

        [Header("Timing")]
        [SerializeField, Min(0.5f)] private float defaultAutoAdvanceDuration = 3.5f;

        [Header("Audio Hook (Optional)")]
        [SerializeField] private AudioSource voiceAudioSource;

        private DialogueSequenceSO _currentSequence;
        private int _currentLineIndex = -1;
        private bool _isDialogueActive;
        private bool _isTransientSubtitle;
        private bool _holdsOverlayLock;
        private float _autoAdvanceTimer;
        private int _openedFrame = -1;
        private int _lastHandledInputFrame = -1;

        public event Action<DialogueSequenceSO> DialogueStarted;
        public event Action<DialogueSequenceSO> DialogueCompleted;

        public bool IsDialogueActive => _isDialogueActive;
        public bool IsBlockingMovement => _holdsOverlayLock;
        public DialogueSequenceSO CurrentSequence => _currentSequence;
        public int CurrentLineIndex => _currentLineIndex;
        public SubtitleUI SubtitleUI => subtitleUI;

        private void Awake()
        {
            if (subtitleUI == null)
                subtitleUI = GetComponentInChildren<SubtitleUI>(true);
        }

        private void OnEnable()
        {
            if (onDialogueRequested != null)
                onDialogueRequested.Raised += HandleDialogueRequested;

            if (onSubtitleLineRequested != null)
                onSubtitleLineRequested.Raised += HandleSubtitleLineRequested;

            if (subtitleUI != null)
                subtitleUI.ContinueClicked += HandleContinueClicked;

            if (advanceAction != null && advanceAction.action != null)
            {
                advanceAction.action.Enable();
                advanceAction.action.performed += HandleAdvanceActionPerformed;
            }

            LocalizationService.LanguageChanged += HandleLanguageChanged;
        }

        private void OnDisable()
        {
            LocalizationService.LanguageChanged -= HandleLanguageChanged;

            if (onDialogueRequested != null)
                onDialogueRequested.Raised -= HandleDialogueRequested;

            if (onSubtitleLineRequested != null)
                onSubtitleLineRequested.Raised -= HandleSubtitleLineRequested;

            if (subtitleUI != null)
                subtitleUI.ContinueClicked -= HandleContinueClicked;

            if (advanceAction != null && advanceAction.action != null)
                advanceAction.action.performed -= HandleAdvanceActionPerformed;

            ForceStopAndRelease();
        }

        private void Update()
        {
            if (!_isDialogueActive)
                return;

            HandleFallbackInput();

            if (!_isDialogueActive)
                return;

            bool shouldAutoAdvance = _isTransientSubtitle ||
                                     (_currentSequence != null &&
                                      (!_currentSequence.LockPlayerMovement || !_currentSequence.AllowManualAdvance));

            if (!shouldAutoAdvance)
                return;

            // Wait for typewriter reveal to finish before ticking the reading duration so lines are never flashed for 1 frame.
            if (subtitleUI != null && subtitleUI.IsRevealing)
                return;

            _autoAdvanceTimer -= Time.unscaledDeltaTime;
            if (_autoAdvanceTimer <= 0f)
                AdvanceLineOrFinishInternal();
        }

        public bool StartDialogue(DialogueSequenceSO sequence)
        {
            if (sequence == null || !sequence.HasLines)
                return false;

            if (_isDialogueActive)
                EndCurrentDialogueInternal(notifyCompletion: false, releaseOverlayIfNotNeeded: !sequence.LockPlayerMovement);

            _currentSequence = sequence;
            _currentLineIndex = 0;
            _isDialogueActive = true;
            _isTransientSubtitle = false;
            _openedFrame = Time.frameCount;

            if (sequence.LockPlayerMovement && !_holdsOverlayLock)
                _holdsOverlayLock = UIOverlayGate.Acquire(onUIOverlayToggled, this);

            DialogueStarted?.Invoke(sequence);
            DisplayCurrentLine();
            return true;
        }

        public bool ShowTransientSubtitle(
            string text,
            string speaker = "",
            float duration = 0f,
            bool isMemoryWhisper = false)
        {
            if (string.IsNullOrWhiteSpace(text))
                return false;

            // Do not interrupt a blocking NPC conversation with an ambient bark.
            if (_isDialogueActive && !_isTransientSubtitle && _holdsOverlayLock)
                return false;

            if (voiceAudioSource != null && voiceAudioSource.isPlaying)
                voiceAudioSource.Stop();

            _currentSequence = null;
            _currentLineIndex = 0;
            _isDialogueActive = true;
            _isTransientSubtitle = true;
            _openedFrame = Time.frameCount;
            _autoAdvanceTimer = duration > 0f ? duration : defaultAutoAdvanceDuration;

            if (subtitleUI != null)
            {
                subtitleUI.SetLineProgress(0, 0);
                subtitleUI.ShowLine(speaker, text, showContinueHint: false, isLastLine: true, isMemoryWhisper: isMemoryWhisper);
            }

            return true;
        }

        public void AdvanceOrComplete()
        {
            if (!_isDialogueActive)
                return;

            if (_isTransientSubtitle)
            {
                EndCurrentDialogueInternal(notifyCompletion: false, releaseOverlayIfNotNeeded: true);
                return;
            }

            if (subtitleUI != null && subtitleUI.IsRevealing)
            {
                subtitleUI.CompleteRevealImmediate();
                return;
            }

            AdvanceLineOrFinishInternal();
        }

        private void AdvanceLineOrFinishInternal()
        {
            if (!_isDialogueActive)
                return;

            if (_isTransientSubtitle || _currentSequence == null)
            {
                EndCurrentDialogueInternal(notifyCompletion: false, releaseOverlayIfNotNeeded: true);
                return;
            }

            _currentLineIndex++;
            if (_currentLineIndex >= _currentSequence.Lines.Count)
            {
                EndCurrentDialogueInternal(notifyCompletion: true, releaseOverlayIfNotNeeded: true);
                return;
            }

            DisplayCurrentLine();
        }

        public void SkipDialogue()
        {
            if (!_isDialogueActive)
                return;

            if (!_isTransientSubtitle && _currentSequence != null && !_currentSequence.AllowSkip)
                return;

            EndCurrentDialogueInternal(notifyCompletion: !_isTransientSubtitle, releaseOverlayIfNotNeeded: true);
        }

        public void Configure(
            DialogueEventChannelSO dialogueChannel,
            BoolEventChannelSO overlayChannel,
            SubtitleUI ui,
            InputActionReference advanceInput = null,
            StringEventChannelSO subtitleLineChannel = null)
        {
            bool shouldRebind = Application.isPlaying && isActiveAndEnabled;
            if (shouldRebind)
                OnDisable();

            onDialogueRequested = dialogueChannel;
            onUIOverlayToggled = overlayChannel;
            subtitleUI = ui;
            advanceAction = advanceInput;
            onSubtitleLineRequested = subtitleLineChannel;

            if (shouldRebind)
                OnEnable();
        }

        private void DisplayCurrentLine()
        {
            if (_currentSequence == null || _currentLineIndex < 0 || _currentLineIndex >= _currentSequence.Lines.Count)
            {
                EndCurrentDialogueInternal(notifyCompletion: false, releaseOverlayIfNotNeeded: true);
                return;
            }

            DialogueLine line = _currentSequence.Lines[_currentLineIndex];
            bool isLastLine = _currentLineIndex == _currentSequence.Lines.Count - 1;
            bool showContinueHint = _currentSequence.LockPlayerMovement && _currentSequence.AllowManualAdvance;
            _autoAdvanceTimer = line.displayDuration > 0f ? line.displayDuration : defaultAutoAdvanceDuration;

            if (subtitleUI != null)
            {
                string speaker = LocalizationService.GetText(line.speakerKey, line.speakerName);
                string text = LocalizationService.GetText(line.textKey, line.text);
                subtitleUI.SetLineProgress(_currentLineIndex + 1, _currentSequence.Lines.Count);
                subtitleUI.ShowLine(
                    speaker,
                    text,
                    showContinueHint: showContinueHint,
                    isLastLine: isLastLine,
                    isMemoryWhisper: line.isMemoryWhisper);
            }

            if (voiceAudioSource != null && line.voiceClip != null)
            {
                voiceAudioSource.Stop();
                voiceAudioSource.PlayOneShot(line.voiceClip);
            }
        }

        private void HandleLanguageChanged(string _)
        {
            if (_isDialogueActive && !_isTransientSubtitle && _currentSequence != null)
                DisplayCurrentLine();
        }

        private void EndCurrentDialogueInternal(bool notifyCompletion, bool releaseOverlayIfNotNeeded)
        {
            DialogueSequenceSO completedSequence = _currentSequence;

            _isDialogueActive = false;
            _isTransientSubtitle = false;
            _currentSequence = null;
            _currentLineIndex = -1;
            _autoAdvanceTimer = 0f;

            if (voiceAudioSource != null && voiceAudioSource.isPlaying)
                voiceAudioSource.Stop();

            if (subtitleUI != null)
                subtitleUI.Hide();

            if (releaseOverlayIfNotNeeded && _holdsOverlayLock)
            {
                _holdsOverlayLock = false;
                UIOverlayGate.Release(onUIOverlayToggled, this);
            }

            if (notifyCompletion && completedSequence != null)
                DialogueCompleted?.Invoke(completedSequence);
        }

        private void ForceStopAndRelease()
        {
            if (_isDialogueActive || _holdsOverlayLock)
                EndCurrentDialogueInternal(notifyCompletion: false, releaseOverlayIfNotNeeded: true);
        }

        private void HandleDialogueRequested(DialogueSequenceSO sequence)
        {
            StartDialogue(sequence);
        }

        private void HandleSubtitleLineRequested(string text)
        {
            ShowTransientSubtitle(text);
        }

        private bool CanHandleOverlayInput(bool checkOpenedFrame = true)
        {
            int frame = Time.frameCount;
            if ((checkOpenedFrame && frame == _openedFrame) || frame == _lastHandledInputFrame)
                return false;

            if (!UIOverlayGate.IsTopOwner(onUIOverlayToggled, this))
                return false;

            if (UIOverlayGate.GetLastReleaseFrame(onUIOverlayToggled) == frame)
                return false;

            return true;
        }

        private void HandleContinueClicked()
        {
            if (!CanHandleOverlayInput(checkOpenedFrame: false))
                return;

            if (_isDialogueActive && !_isTransientSubtitle && _currentSequence != null && _currentSequence.AllowManualAdvance)
            {
                _lastHandledInputFrame = Time.frameCount;
                AdvanceOrComplete();
            }
        }

        private void HandleAdvanceActionPerformed(InputAction.CallbackContext _)
        {
            if (!_isDialogueActive || _isTransientSubtitle || !CanHandleOverlayInput())
                return;

            if (_currentSequence != null && _currentSequence.LockPlayerMovement && _currentSequence.AllowManualAdvance)
            {
                _lastHandledInputFrame = Time.frameCount;
                AdvanceOrComplete();
            }
        }

        private void HandleFallbackInput()
        {
            if (!allowKeyboardAndGamepadFallback || _isTransientSubtitle || !CanHandleOverlayInput())
                return;

            if (_currentSequence == null || !_currentSequence.LockPlayerMovement)
                return;

            bool hasActiveAdvanceAction = advanceAction != null && advanceAction.action != null;

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (_currentSequence.AllowSkip && keyboard.escapeKey.wasPressedThisFrame)
                {
                    _lastHandledInputFrame = Time.frameCount;
                    SkipDialogue();
                    return;
                }

                if (_currentSequence.AllowManualAdvance)
                {
                    bool manualKey = keyboard.spaceKey.wasPressedThisFrame ||
                                     keyboard.enterKey.wasPressedThisFrame ||
                                     keyboard.numpadEnterKey.wasPressedThisFrame ||
                                     (!hasActiveAdvanceAction && keyboard.eKey.wasPressedThisFrame);
                    if (manualKey)
                    {
                        _lastHandledInputFrame = Time.frameCount;
                        AdvanceOrComplete();
                        return;
                    }
                }
            }

            Gamepad gamepad = Gamepad.current;
            if (gamepad != null)
            {
                if (_currentSequence.AllowSkip && gamepad.buttonEast.wasPressedThisFrame)
                {
                    _lastHandledInputFrame = Time.frameCount;
                    SkipDialogue();
                    return;
                }

                if (_currentSequence.AllowManualAdvance &&
                    (gamepad.buttonSouth.wasPressedThisFrame || (!hasActiveAdvanceAction && gamepad.buttonNorth.wasPressedThisFrame)))
                {
                    _lastHandledInputFrame = Time.frameCount;
                    AdvanceOrComplete();
                }
            }
        }
    }
}
