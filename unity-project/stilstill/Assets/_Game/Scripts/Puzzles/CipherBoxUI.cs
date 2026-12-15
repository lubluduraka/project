using System;
using MistAndEcho.Audio;
using MistAndEcho.Core;
using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MistAndEcho.Puzzles
{
    public sealed class CipherBoxUI : MonoBehaviour
    {
        public CipherBoxEventChannelSO requested;
        public BoolEventChannelSO overlay;
        public GameObject panel;
        public CipherDial[] dials;
        public Button confirm, close;
        public TMP_Text title, hint;
        public Image frame;
        private static readonly Color ErrorTint = new Color(0.71f, 0.28f, 0.26f, 1f);
        public event Action DialTurned;
        public bool IsOpen => panel.activeSelf;
        public string Code => new string(digits);
        private CipherBoxPuzzle box;
        private char[] digits = Array.Empty<char>();
        private int current, openedFrame;
        private float errorUntil;
        private Vector2 baseFramePos;
        private bool hasBaseFramePos;

        private void Awake()
        {
            if (frame != null)
            {
                baseFramePos = frame.rectTransform.anchoredPosition;
                hasBaseFramePos = true;
            }
            for (int i = 0; i < dials.Length; i++)
                dials[i].Bind(this, i);
            confirm.onClick.AddListener(Submit);
            close.onClick.AddListener(Close);
        }

        private void OnEnable()
        {
            requested.Raised += Open;
            LocalizationService.LanguageChanged += Translate;
        }

        private void OnDisable()
        {
            requested.Raised -= Open;
            LocalizationService.LanguageChanged -= Translate;
            Close();
        }

        private void Translate(string language)
        {
            title.text = LocalizationService.GetText("cipher.title", "Шкатулка");
            hint.text = LocalizationService.GetText("cipher.hint", "A / D   •   W / S");
            confirm.GetComponentInChildren<TMP_Text>(true).text =
                LocalizationService.GetText("cipher.confirm", "[E] Проверить");
            close.GetComponentInChildren<TMP_Text>(true).text =
                LocalizationService.GetText("cipher.close", "[Esc] Закрыть");
        }

        private void Open(CipherBoxPuzzle target)
        {
            if (!target || !target.CanInteract() || UIOverlayGate.IsLocked(overlay) ||
                UIOverlayGate.GetLastReleaseFrame(overlay) == Time.frameCount ||
                !UIOverlayGate.Acquire(overlay, this))
                return;
            box = target;
            string saved = target.LastEnteredCode;
            digits = !string.IsNullOrEmpty(saved) && saved.Length == target.targetCode.Length
                ? saved.ToCharArray()
                : new string('0', target.targetCode.Length).ToCharArray();
            current = 0;
            openedFrame = Time.frameCount;
            errorUntil = 0;
            frame.color = Palette.TimberDark;
            if (hasBaseFramePos)
                frame.rectTransform.anchoredPosition = baseFramePos;
            Translate(LocalizationService.CurrentLanguage);
            panel.SetActive(true);
            Refresh();
        }

        public void Close()
        {
            if (!panel || !IsOpen)
                return;
            if (box != null && !box.IsSolved && digits.Length == box.targetCode.Length)
                box.LastEnteredCode = new string(digits);
            if (hasBaseFramePos && frame != null)
                frame.rectTransform.anchoredPosition = baseFramePos;
            box = null;
            panel.SetActive(false);
            UIOverlayGate.Release(overlay, this);
        }

        private void Refresh()
        {
            for (int i = 0; i < dials.Length; i++)
            {
                var dial = dials[i];
                dial.gameObject.SetActive(i < digits.Length);
                if (i >= digits.Length)
                    continue;
                dial.digit.text = digits[i].ToString();
                dial.border.color = i == current ? Palette.AccentWarm : Palette.OvercastSky;
                dial.digit.color = i == current ? Palette.AccentWarm : Palette.HeroSecondary;
            }
        }

        public void Turn(int index, int delta)
        {
            if (!IsOpen || !UIOverlayGate.IsTopOwner(overlay, this))
                return;
            current = index;
            if (delta != 0)
            {
                digits[index] = (char)('0' + (digits[index] - '0' + delta + 10) % 10);
                DialTurned?.Invoke();
            }
            Refresh();
        }

        public void SetDigit(int value)
        {
            if (!IsOpen || !UIOverlayGate.IsTopOwner(overlay, this) || value < 0 || value > 9)
                return;
            digits[current] = (char)('0' + value);
            DialTurned?.Invoke();
            current = (current + 1) % digits.Length;
            Refresh();
        }

        private void Submit()
        {
            if (!box || !UIOverlayGate.IsTopOwner(overlay, this) || Time.frameCount == openedFrame)
                return;
            if (box.TrySubmitCode(Code))
            {
                Close();
                return;
            }
            errorUntil = Time.unscaledTime + .35f;
            PuzzleFeedback.Sound(PuzzleSoundCue.DialTick);
        }

        private void Update()
        {
            if (!IsOpen)
                return;
            if (!box || !box.CanInteract())
            {
                Close();
                return;
            }
            if (Time.frameCount == openedFrame || !UIOverlayGate.IsTopOwner(overlay, this))
                return;

            float remaining = errorUntil - Time.unscaledTime;
            float errRatio = Mathf.Clamp01(remaining / .35f);
            frame.color = Color.Lerp(Palette.TimberDark, ErrorTint, errRatio);
            if (hasBaseFramePos)
            {
                frame.rectTransform.anchoredPosition = remaining > 0f
                    ? baseFramePos + new Vector2(Mathf.Sin(remaining * 55f) * 8f * errRatio, 0f)
                    : baseFramePos;
            }

            var keys = Keyboard.current;
            var pad = Gamepad.current;
            if (keys?.escapeKey.wasPressedThisFrame == true || pad?.buttonEast.wasPressedThisFrame == true)
                Close();
            else if (keys?.eKey.wasPressedThisFrame == true || keys?.enterKey.wasPressedThisFrame == true ||
                pad?.buttonSouth.wasPressedThisFrame == true)
                Submit();
            else if (keys?.wKey.wasPressedThisFrame == true || keys?.upArrowKey.wasPressedThisFrame == true ||
                pad?.dpad.up.wasPressedThisFrame == true)
                Turn(current, 1);
            else if (keys?.sKey.wasPressedThisFrame == true || keys?.downArrowKey.wasPressedThisFrame == true ||
                pad?.dpad.down.wasPressedThisFrame == true)
                Turn(current, -1);
            else if (keys?.aKey.wasPressedThisFrame == true || keys?.leftArrowKey.wasPressedThisFrame == true ||
                pad?.dpad.left.wasPressedThisFrame == true)
                Turn((current + digits.Length - 1) % digits.Length, 0);
            else if (keys?.dKey.wasPressedThisFrame == true || keys?.rightArrowKey.wasPressedThisFrame == true ||
                pad?.dpad.right.wasPressedThisFrame == true)
                Turn((current + 1) % digits.Length, 0);
            else if (TryReadPressedDigit(keys, out int typedDigit))
                SetDigit(typedDigit);
        }

        private static readonly (Key key, int digit)[] DigitKeyMap =
        {
            (Key.Digit0, 0), (Key.Digit1, 1), (Key.Digit2, 2), (Key.Digit3, 3), (Key.Digit4, 4),
            (Key.Digit5, 5), (Key.Digit6, 6), (Key.Digit7, 7), (Key.Digit8, 8), (Key.Digit9, 9),
            (Key.Numpad0, 0), (Key.Numpad1, 1), (Key.Numpad2, 2), (Key.Numpad3, 3), (Key.Numpad4, 4),
            (Key.Numpad5, 5), (Key.Numpad6, 6), (Key.Numpad7, 7), (Key.Numpad8, 8), (Key.Numpad9, 9)
        };

        private static bool TryReadPressedDigit(Keyboard keys, out int digit)
        {
            digit = -1;
            if (keys == null)
                return false;
            for (int i = 0; i < DigitKeyMap.Length; i++)
            {
                if (keys[DigitKeyMap[i].key].wasPressedThisFrame)
                {
                    digit = DigitKeyMap[i].digit;
                    return true;
                }
            }
            return false;
        }
    }
}