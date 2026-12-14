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
        public bool IsOpen => panel.activeSelf;
        public string Code => new string(digits);
        private CipherBoxPuzzle box;
        private char[] digits = System.Array.Empty<char>();
        private int current, openedFrame;
        private float errorUntil;

        private void Awake()
        {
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
            digits = new string('0', target.targetCode.Length).ToCharArray();
            current = 0;
            openedFrame = Time.frameCount;
            errorUntil = 0;
            frame.color = Palette.TimberDark;
            Translate(LocalizationService.CurrentLanguage);
            panel.SetActive(true);
            Refresh();
        }

        public void Close()
        {
            if (!panel || !IsOpen)
                return;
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
            digits[index] = (char)('0' + (digits[index] - '0' + delta + 10) % 10);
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
            errorUntil = Time.unscaledTime + .45f;
            PuzzleFeedback.Sound(235, .13f);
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
            frame.color = Color.Lerp(Palette.TimberDark, Palette.AccentWarm,
                (errorUntil - Time.unscaledTime) / .45f);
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
        }
    }
}