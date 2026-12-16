using System;
using System.Collections.Generic;
using System.Globalization;
using MistAndEcho.Core;
using MistAndEcho.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace MistAndEcho.UI
{
    /// <summary>
    /// Reusable ShadowCool settings panel opened from either MainMenuUI or PauseMenuController.
    /// Applies audio, camera, language, and graphics settings live via <see cref="SettingsManager"/>
    /// and isolates Escape/Back handling so closing Settings never closes the underlying Pause menu.
    /// </summary>
    public sealed class SettingsMenuUI : MonoBehaviour
    {
        [Header("Root & Layout")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private RectTransform settingsCard;
        [SerializeField] private CanvasGroup canvasGroup;

        [Header("Audio Controls")]
        [SerializeField] private UnityEngine.UI.Slider masterVolumeSlider;
        [SerializeField] private TMP_Text masterVolumeValueText;
        [SerializeField] private UnityEngine.UI.Slider musicVolumeSlider;
        [SerializeField] private TMP_Text musicVolumeValueText;
        [SerializeField] private UnityEngine.UI.Slider sfxVolumeSlider;
        [SerializeField] private TMP_Text sfxVolumeValueText;

        [Header("Controls & Camera")]
        [SerializeField] private UnityEngine.UI.Slider mouseSensitivitySlider;
        [SerializeField] private TMP_Text mouseSensitivityValueText;
        [SerializeField] private UnityEngine.UI.Slider cameraFovSlider;
        [SerializeField] private TMP_Text cameraFovValueText;
        [SerializeField] private UnityEngine.UI.Toggle invertYToggle;
        [SerializeField] private TMP_Text invertYStateText;
        [SerializeField] private UnityEngine.UI.Toggle cameraBobToggle;
        [SerializeField] private TMP_Text cameraBobStateText;

        [Header("Language")]
        [SerializeField] private UnityEngine.UI.Button languagePrevButton;
        [SerializeField] private UnityEngine.UI.Button languageNextButton;
        [SerializeField] private TMP_Text languageValueText;

        [Header("Display & Graphics")]
        [SerializeField] private UnityEngine.UI.Button windowModePrevButton;
        [SerializeField] private UnityEngine.UI.Button windowModeNextButton;
        [SerializeField] private TMP_Text windowModeValueText;
        [SerializeField] private UnityEngine.UI.Button resolutionPrevButton;
        [SerializeField] private UnityEngine.UI.Button resolutionNextButton;
        [SerializeField] private TMP_Text resolutionValueText;
        [SerializeField] private UnityEngine.UI.Toggle vSyncToggle;
        [SerializeField] private TMP_Text vSyncStateText;
        [SerializeField] private UnityEngine.UI.Button qualityPrevButton;
        [SerializeField] private UnityEngine.UI.Button qualityNextButton;
        [SerializeField] private TMP_Text qualityValueText;
        [SerializeField] private TMP_Text qualityDetails;
        [SerializeField] private UnityEngine.UI.Toggle pixelationToggle;
        [SerializeField] private TMP_Text pixelationStateText;

        [Header("Actions")]
        [SerializeField] private UnityEngine.UI.Button resetDefaultsButton;
        [SerializeField] private UnityEngine.UI.Button applyBackButton;

        [Header("Audio Hook (Optional)")]
        [SerializeField] private AudioSource uiAudioSource;
        [SerializeField] private AudioClip clickClip;

        private readonly List<Vector2Int> _resolutions = new List<Vector2Int>();
        private GameSettingsData _workingData;
        private bool _isOpen;
        private bool _isRefreshingControls;
        private int _openedFrame = -1;
        private int _lastClosedFrame = -1;

        public event Action Closed;

        public bool IsOpen => _isOpen;
        public int LastClosedFrame => _lastClosedFrame;

        public UnityEngine.UI.Slider MasterVolumeSlider => masterVolumeSlider;
        public UnityEngine.UI.Slider MusicVolumeSlider => musicVolumeSlider;
        public UnityEngine.UI.Slider SfxVolumeSlider => sfxVolumeSlider;
        public UnityEngine.UI.Slider MouseSensitivitySlider => mouseSensitivitySlider;
        public UnityEngine.UI.Slider CameraFovSlider => cameraFovSlider;
        public UnityEngine.UI.Toggle InvertYToggle => invertYToggle;
        public UnityEngine.UI.Toggle CameraBobToggle => cameraBobToggle;
        public UnityEngine.UI.Button LanguagePrevButton => languagePrevButton;
        public UnityEngine.UI.Button LanguageNextButton => languageNextButton;
        public TMP_Text LanguageValueText => languageValueText;
        public UnityEngine.UI.Button WindowModePrevButton => windowModePrevButton;
        public UnityEngine.UI.Button WindowModeNextButton => windowModeNextButton;
        public TMP_Text WindowModeValueText => windowModeValueText;
        public UnityEngine.UI.Button ResolutionPrevButton => resolutionPrevButton;
        public UnityEngine.UI.Button ResolutionNextButton => resolutionNextButton;
        public TMP_Text ResolutionValueText => resolutionValueText;
        public UnityEngine.UI.Toggle VSyncToggle => vSyncToggle;
        public UnityEngine.UI.Button QualityPrevButton => qualityPrevButton;
        public UnityEngine.UI.Button QualityNextButton => qualityNextButton;
        public TMP_Text QualityValueText => qualityValueText;
        public UnityEngine.UI.Toggle PixelationToggle => pixelationToggle;
        public UnityEngine.UI.Button ResetDefaultsButton => resetDefaultsButton;
        public UnityEngine.UI.Button ApplyBackButton => applyBackButton;

        private void Awake()
        {
            if (panelRoot == null)
                panelRoot = gameObject;
            if (canvasGroup == null)
                canvasGroup = GetComponent<CanvasGroup>();

            EnsureCameraBobToggleRow();
            WireControlListeners();
            ConfigureAutomaticNavigation();
            SetPanelVisible(false);
        }

        private void OnEnable()
        {
            LocalizationService.LanguageChanged += HandleLanguageChanged;
        }

        private void OnDisable()
        {
            LocalizationService.LanguageChanged -= HandleLanguageChanged;
            if (_isOpen)
                CloseInternal(invokeEvent: false);
        }

        private void Update()
        {
            if (!_isOpen || Time.frameCount == _openedFrame)
                return;

            Keyboard keyboard = Keyboard.current;
            Gamepad gamepad = Gamepad.current;
            bool backPressed =
                (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) ||
                (gamepad != null && gamepad.buttonEast.wasPressedThisFrame);

            if (backPressed)
                Close();
        }

        public void Open()
        {
            _resolutions.Clear();
            _resolutions.AddRange(SettingsManager.GetUniqueResolutions());

            // Preserve resolutionIndex == -1 (default/native) until the player explicitly changes resolution.
            _workingData = SettingsManager.Current;

            _isOpen = true;
            _openedFrame = Time.frameCount;

            SetPanelVisible(true);
            FitCardToCanvas();
            RefreshLocalizedLabels();
            RefreshControlsFromWorkingData();
            SelectFirstControl();
        }

        private void OnRectTransformDimensionsChange()
        {
            if (_isOpen)
                FitCardToCanvas();
        }

        private void FitCardToCanvas()
        {
            if (settingsCard == null || !(transform is RectTransform root))
                return;

            Vector2 available = root.rect.size;
            Vector2 card = settingsCard.sizeDelta;
            float scale = Mathf.Min(1f, Mathf.Min(available.x / (card.x + 64f), available.y / (card.y + 64f)));
            settingsCard.localScale = Vector3.one * scale;
        }

        public void Close()
        {
            if (!_isOpen)
                return;

            PlayClick();
            SettingsManager.SaveToPrefs(_workingData);
            CloseInternal(invokeEvent: true);
        }

        public void ApplyAndClose()
        {
            if (!_isOpen)
                return;

            PlayClick();
            SettingsManager.ApplySettings(_workingData, saveToPrefs: true, applyGraphics: true);
            CloseInternal(invokeEvent: true);
        }

        public void ResetToDefaults()
        {
            PlayClick();
            _workingData = SettingsManager.ResetToDefaults(saveToPrefs: true, applyGraphics: true);
            RefreshLocalizedLabels();
            RefreshControlsFromWorkingData();
        }

        public void BindReferences(
            GameObject root,
            CanvasGroup group,
            UnityEngine.UI.Slider masterSlider,
            TMP_Text masterVal,
            UnityEngine.UI.Slider musicSlider,
            TMP_Text musicVal,
            UnityEngine.UI.Slider sfxSlider,
            TMP_Text sfxVal,
            UnityEngine.UI.Slider sensitivitySlider,
            TMP_Text sensitivityVal,
            UnityEngine.UI.Slider fovSlider,
            TMP_Text fovVal,
            UnityEngine.UI.Toggle invertToggle,
            TMP_Text invertState,
            UnityEngine.UI.Button langPrev,
            UnityEngine.UI.Button langNext,
            TMP_Text langVal,
            UnityEngine.UI.Button modePrev,
            UnityEngine.UI.Button modeNext,
            TMP_Text modeVal,
            UnityEngine.UI.Button resPrev,
            UnityEngine.UI.Button resNext,
            TMP_Text resVal,
            UnityEngine.UI.Toggle vsync,
            TMP_Text vsyncState,
            UnityEngine.UI.Button qualPrev,
            UnityEngine.UI.Button qualNext,
            TMP_Text qualVal,
            UnityEngine.UI.Toggle pixelToggle,
            TMP_Text pixelState,
            UnityEngine.UI.Button resetBtn,
            UnityEngine.UI.Button applyBackBtn)
        {
            panelRoot = root;
            canvasGroup = group;
            masterVolumeSlider = masterSlider;
            masterVolumeValueText = masterVal;
            musicVolumeSlider = musicSlider;
            musicVolumeValueText = musicVal;
            sfxVolumeSlider = sfxSlider;
            sfxVolumeValueText = sfxVal;
            mouseSensitivitySlider = sensitivitySlider;
            mouseSensitivityValueText = sensitivityVal;
            cameraFovSlider = fovSlider;
            cameraFovValueText = fovVal;
            invertYToggle = invertToggle;
            invertYStateText = invertState;
            languagePrevButton = langPrev;
            languageNextButton = langNext;
            languageValueText = langVal;
            windowModePrevButton = modePrev;
            windowModeNextButton = modeNext;
            windowModeValueText = modeVal;
            resolutionPrevButton = resPrev;
            resolutionNextButton = resNext;
            resolutionValueText = resVal;
            vSyncToggle = vsync;
            vSyncStateText = vsyncState;
            qualityPrevButton = qualPrev;
            qualityNextButton = qualNext;
            qualityValueText = qualVal;
            pixelationToggle = pixelToggle;
            pixelationStateText = pixelState;
            resetDefaultsButton = resetBtn;
            applyBackButton = applyBackBtn;

            WireControlListeners();
            ConfigureAutomaticNavigation();
        }

        private void WireControlListeners()
        {
            if (masterVolumeSlider != null)
            {
                masterVolumeSlider.minValue = 0f;
                masterVolumeSlider.maxValue = 1f;
                masterVolumeSlider.wholeNumbers = false;
                masterVolumeSlider.onValueChanged.RemoveListener(HandleMasterVolumeChanged);
                masterVolumeSlider.onValueChanged.AddListener(HandleMasterVolumeChanged);
            }

            if (musicVolumeSlider != null)
            {
                musicVolumeSlider.minValue = 0f;
                musicVolumeSlider.maxValue = 1f;
                musicVolumeSlider.wholeNumbers = false;
                musicVolumeSlider.onValueChanged.RemoveListener(HandleMusicVolumeChanged);
                musicVolumeSlider.onValueChanged.AddListener(HandleMusicVolumeChanged);
            }

            if (sfxVolumeSlider != null)
            {
                sfxVolumeSlider.minValue = 0f;
                sfxVolumeSlider.maxValue = 1f;
                sfxVolumeSlider.wholeNumbers = false;
                sfxVolumeSlider.onValueChanged.RemoveListener(HandleSfxVolumeChanged);
                sfxVolumeSlider.onValueChanged.AddListener(HandleSfxVolumeChanged);
            }

            if (mouseSensitivitySlider != null)
            {
                mouseSensitivitySlider.minValue = GameSettingsData.MinMouseSensitivity;
                mouseSensitivitySlider.maxValue = GameSettingsData.MaxMouseSensitivity;
                mouseSensitivitySlider.wholeNumbers = false;
                mouseSensitivitySlider.onValueChanged.RemoveListener(HandleSensitivityChanged);
                mouseSensitivitySlider.onValueChanged.AddListener(HandleSensitivityChanged);
            }

            if (cameraFovSlider != null)
            {
                cameraFovSlider.minValue = GameSettingsData.MinCameraFov;
                cameraFovSlider.maxValue = GameSettingsData.MaxCameraFov;
                cameraFovSlider.wholeNumbers = true;
                cameraFovSlider.onValueChanged.RemoveListener(HandleFovChanged);
                cameraFovSlider.onValueChanged.AddListener(HandleFovChanged);
            }

            if (invertYToggle != null)
            {
                invertYToggle.onValueChanged.RemoveListener(HandleInvertYChanged);
                invertYToggle.onValueChanged.AddListener(HandleInvertYChanged);
            }

            if (cameraBobToggle != null)
            {
                cameraBobToggle.onValueChanged.RemoveListener(HandleCameraBobChanged);
                cameraBobToggle.onValueChanged.AddListener(HandleCameraBobChanged);
            }

            if (languagePrevButton != null)
            {
                languagePrevButton.onClick.RemoveListener(CycleLanguage);
                languagePrevButton.onClick.AddListener(CycleLanguage);
            }

            if (languageNextButton != null)
            {
                languageNextButton.onClick.RemoveListener(CycleLanguage);
                languageNextButton.onClick.AddListener(CycleLanguage);
            }

            if (windowModePrevButton != null)
            {
                windowModePrevButton.onClick.RemoveListener(HandleWindowModePrev);
                windowModePrevButton.onClick.AddListener(HandleWindowModePrev);
            }

            if (windowModeNextButton != null)
            {
                windowModeNextButton.onClick.RemoveListener(HandleWindowModeNext);
                windowModeNextButton.onClick.AddListener(HandleWindowModeNext);
            }

            if (resolutionPrevButton != null)
            {
                resolutionPrevButton.onClick.RemoveListener(HandleResolutionPrev);
                resolutionPrevButton.onClick.AddListener(HandleResolutionPrev);
            }

            if (resolutionNextButton != null)
            {
                resolutionNextButton.onClick.RemoveListener(HandleResolutionNext);
                resolutionNextButton.onClick.AddListener(HandleResolutionNext);
            }

            if (vSyncToggle != null)
            {
                vSyncToggle.onValueChanged.RemoveListener(HandleVSyncChanged);
                vSyncToggle.onValueChanged.AddListener(HandleVSyncChanged);
            }

            if (qualityPrevButton != null)
            {
                qualityPrevButton.onClick.RemoveListener(HandleQualityPrev);
                qualityPrevButton.onClick.AddListener(HandleQualityPrev);
            }

            if (qualityNextButton != null)
            {
                qualityNextButton.onClick.RemoveListener(HandleQualityNext);
                qualityNextButton.onClick.AddListener(HandleQualityNext);
            }

            if (pixelationToggle != null)
            {
                pixelationToggle.onValueChanged.RemoveListener(HandlePixelationChanged);
                pixelationToggle.onValueChanged.AddListener(HandlePixelationChanged);
            }

            if (resetDefaultsButton != null)
            {
                resetDefaultsButton.onClick.RemoveListener(ResetToDefaults);
                resetDefaultsButton.onClick.AddListener(ResetToDefaults);
            }

            if (applyBackButton != null)
            {
                applyBackButton.onClick.RemoveListener(ApplyAndClose);
                applyBackButton.onClick.AddListener(ApplyAndClose);
            }
        }

        private void ConfigureAutomaticNavigation()
        {
            UnityEngine.UI.Selectable[] selectables = GetComponentsInChildren<UnityEngine.UI.Selectable>(true);
            for (int i = 0; i < selectables.Length; i++)
            {
                UnityEngine.UI.Navigation nav = selectables[i].navigation;
                nav.mode = UnityEngine.UI.Navigation.Mode.Automatic;
                selectables[i].navigation = nav;
            }
        }

        private void HandleMasterVolumeChanged(float value)
        {
            if (_isRefreshingControls)
                return;

            _workingData.masterVolume = Mathf.Clamp01(value);
            SettingsManager.ApplySettings(_workingData, saveToPrefs: true, applyGraphics: false);
            UpdateValueLabels();
        }

        private void HandleMusicVolumeChanged(float value)
        {
            if (_isRefreshingControls)
                return;

            _workingData.musicVolume = Mathf.Clamp01(value);
            SettingsManager.ApplySettings(_workingData, saveToPrefs: true, applyGraphics: false);
            UpdateValueLabels();
        }

        private void HandleSfxVolumeChanged(float value)
        {
            if (_isRefreshingControls)
                return;

            _workingData.sfxVolume = Mathf.Clamp01(value);
            SettingsManager.ApplySettings(_workingData, saveToPrefs: true, applyGraphics: false);
            UpdateValueLabels();
        }

        private void HandleSensitivityChanged(float value)
        {
            if (_isRefreshingControls)
                return;

            _workingData.mouseSensitivity = Mathf.Clamp(value, GameSettingsData.MinMouseSensitivity, GameSettingsData.MaxMouseSensitivity);
            SettingsManager.ApplySettings(_workingData, saveToPrefs: true, applyGraphics: false);
            UpdateValueLabels();
        }

        private void HandleFovChanged(float value)
        {
            if (_isRefreshingControls)
                return;

            _workingData.cameraFov = Mathf.Clamp(Mathf.Round(value), GameSettingsData.MinCameraFov, GameSettingsData.MaxCameraFov);
            SettingsManager.ApplySettings(_workingData, saveToPrefs: true, applyGraphics: false);
            UpdateValueLabels();
        }

        private void HandleInvertYChanged(bool value)
        {
            if (_isRefreshingControls)
                return;

            PlayClick();
            _workingData.invertY = value;
            SettingsManager.ApplySettings(_workingData, saveToPrefs: true, applyGraphics: false);
            UpdateValueLabels();
        }

        private void HandleCameraBobChanged(bool value)
        {
            if (_isRefreshingControls)
                return;

            PlayClick();
            _workingData.cameraBobEnabled = value;
            SettingsManager.ApplySettings(_workingData, saveToPrefs: true, applyGraphics: false);
            UpdateValueLabels();
        }

        private void CycleLanguage()
        {
            PlayClick();
            string next = string.Equals(_workingData.languageCode, LocalizationService.DefaultLanguage, StringComparison.Ordinal)
                ? LocalizationService.EnglishLanguage
                : LocalizationService.DefaultLanguage;
            _workingData.languageCode = next;
            SettingsManager.SetLanguage(next, saveToPrefs: true);
            UpdateValueLabels();
        }

        private void HandleWindowModePrev() => StepWindowMode(-1);
        private void HandleWindowModeNext() => StepWindowMode(1);

        private void StepWindowMode(int delta)
        {
            PlayClick();
            const int count = 3;
            int current = (int)_workingData.fullscreenMode;
            _workingData.fullscreenMode = (DisplayWindowMode)((current + delta + count) % count);
            SettingsManager.ApplySettings(_workingData, saveToPrefs: true, applyGraphics: true);
            UpdateValueLabels();
        }

        private void HandleResolutionPrev() => StepResolution(-1);
        private void HandleResolutionNext() => StepResolution(1);

        private void StepResolution(int delta)
        {
            PlayClick();
            if (_resolutions.Count == 0)
                _resolutions.AddRange(SettingsManager.GetUniqueResolutions());
            if (_resolutions.Count == 0)
                return;

            int current = SettingsManager.ResolveEffectiveResolutionIndex(_workingData, _resolutions);
            int next = (current + delta + _resolutions.Count) % _resolutions.Count;
            _workingData.resolutionIndex = next;
            _workingData.resolutionWidth = _resolutions[next].x;
            _workingData.resolutionHeight = _resolutions[next].y;
            SettingsManager.ApplySettings(_workingData, saveToPrefs: true, applyGraphics: true);
            UpdateValueLabels();
        }

        private void HandleVSyncChanged(bool value)
        {
            if (_isRefreshingControls)
                return;

            PlayClick();
            _workingData.vSyncEnabled = value;
            SettingsManager.ApplySettings(_workingData, saveToPrefs: true, applyGraphics: true);
            UpdateValueLabels();
        }

        private void HandleQualityPrev() => StepQuality(-1);
        private void HandleQualityNext() => StepQuality(1);

        private void StepQuality(int delta)
        {
            PlayClick();
            const int count = 3; // Low, Medium, High (0..2)
            _workingData.qualityLevel = (_workingData.qualityLevel + delta + count) % count;
            SettingsManager.ApplySettings(_workingData, saveToPrefs: true, applyGraphics: true);
            UpdateValueLabels();
        }

        private void HandlePixelationChanged(bool value)
        {
            if (_isRefreshingControls)
                return;

            PlayClick();
            _workingData.pixelationEnabled = value;
            SettingsManager.ApplySettings(_workingData, saveToPrefs: true, applyGraphics: true);
            UpdateValueLabels();
        }

        private void HandleLanguageChanged(string newLanguage)
        {
            _workingData.languageCode = GameSettingsData.NormalizeSupportedLanguage(newLanguage);
            if (_isOpen)
                UpdateValueLabels();
        }

        private void RefreshControlsFromWorkingData()
        {
            _isRefreshingControls = true;
            try
            {
                if (masterVolumeSlider != null)
                    masterVolumeSlider.SetValueWithoutNotify(_workingData.masterVolume);
                if (musicVolumeSlider != null)
                    musicVolumeSlider.SetValueWithoutNotify(_workingData.musicVolume);
                if (sfxVolumeSlider != null)
                    sfxVolumeSlider.SetValueWithoutNotify(_workingData.sfxVolume);
                if (mouseSensitivitySlider != null)
                    mouseSensitivitySlider.SetValueWithoutNotify(_workingData.mouseSensitivity);
                if (cameraFovSlider != null)
                    cameraFovSlider.SetValueWithoutNotify(_workingData.cameraFov);
                if (invertYToggle != null)
                    invertYToggle.SetIsOnWithoutNotify(_workingData.invertY);
                if (cameraBobToggle != null)
                    cameraBobToggle.SetIsOnWithoutNotify(_workingData.cameraBobEnabled);
                if (vSyncToggle != null)
                    vSyncToggle.SetIsOnWithoutNotify(_workingData.vSyncEnabled);
                if (pixelationToggle != null)
                    pixelationToggle.SetIsOnWithoutNotify(_workingData.pixelationEnabled);
            }
            finally
            {
                _isRefreshingControls = false;
            }

            UpdateValueLabels();
        }

        private void UpdateValueLabels()
        {
            if (masterVolumeValueText != null)
                masterVolumeValueText.text = $"{Mathf.RoundToInt(_workingData.masterVolume * 100f)}%";
            if (musicVolumeValueText != null)
                musicVolumeValueText.text = $"{Mathf.RoundToInt(_workingData.musicVolume * 100f)}%";
            if (sfxVolumeValueText != null)
                sfxVolumeValueText.text = $"{Mathf.RoundToInt(_workingData.sfxVolume * 100f)}%";
            if (mouseSensitivityValueText != null)
                mouseSensitivityValueText.text = string.Format(CultureInfo.InvariantCulture, "{0:0.0}x", _workingData.mouseSensitivity);
            if (cameraFovValueText != null)
                cameraFovValueText.text = $"{Mathf.RoundToInt(_workingData.cameraFov)}°";

            string onLabel = LocalizationService.GetText("settings.state.on", "Вкл");
            string offLabel = LocalizationService.GetText("settings.state.off", "Выкл");
            Color inactive = Color.Lerp(Palette.FogMist, Palette.HeroSecondary, 0.55f);

            if (invertYStateText != null)
            {
                invertYStateText.text = _workingData.invertY ? onLabel : offLabel;
                invertYStateText.color = _workingData.invertY ? Palette.AccentWarm : inactive;
            }

            if (cameraBobStateText != null)
            {
                cameraBobStateText.text = _workingData.cameraBobEnabled ? onLabel : offLabel;
                cameraBobStateText.color = _workingData.cameraBobEnabled ? Palette.AccentWarm : inactive;
            }

            if (vSyncStateText != null)
            {
                vSyncStateText.text = _workingData.vSyncEnabled ? onLabel : offLabel;
                vSyncStateText.color = _workingData.vSyncEnabled ? Palette.AccentWarm : inactive;
            }

            var profile = SettingsManager.GraphicsProfile(_workingData.qualityLevel);
            if (qualityDetails != null)
            {
                string format = LocalizationService.GetText("settings.graphics.details",
                    "Рендер {0}%    ·    Тени до {1} м");
                qualityDetails.text = string.Format(format, Mathf.RoundToInt(profile.scale * 100), profile.distance);
            }

            if (pixelationStateText != null)
            {
                pixelationStateText.text = _workingData.pixelationEnabled ? $"{(int)profile.retro}p" : offLabel;
                pixelationStateText.color = _workingData.pixelationEnabled ? Palette.AccentWarm : inactive;
            }

            if (languageValueText != null)
            {
                bool isRu = string.Equals(_workingData.languageCode, LocalizationService.DefaultLanguage, StringComparison.Ordinal);
                languageValueText.text = isRu
                    ? LocalizationService.GetText("settings.lang.ru", "Русский")
                    : LocalizationService.GetText("settings.lang.en", "English");
            }

            if (windowModeValueText != null)
            {
                switch (_workingData.fullscreenMode)
                {
                    case DisplayWindowMode.Fullscreen:
                        windowModeValueText.text = LocalizationService.GetText("settings.window.fullscreen", "Полноэкранный");
                        break;
                    case DisplayWindowMode.Windowed:
                        windowModeValueText.text = LocalizationService.GetText("settings.window.windowed", "В окне");
                        break;
                    default:
                        windowModeValueText.text = LocalizationService.GetText("settings.window.borderless", "Без рамки");
                        break;
                }
            }

            if (resolutionValueText != null)
            {
                if (_resolutions.Count == 0)
                    _resolutions.AddRange(SettingsManager.GetUniqueResolutions());

                int idx = SettingsManager.ResolveEffectiveResolutionIndex(_workingData, _resolutions);
                if (idx >= 0 && idx < _resolutions.Count)
                {
                    Vector2Int res = _resolutions[idx];
                    resolutionValueText.text = $"{res.x} × {res.y}";
                }
            }

            if (qualityValueText != null)
            {
                switch (Mathf.Clamp(_workingData.qualityLevel, 0, 2))
                {
                    case 0:
                        qualityValueText.text = LocalizationService.GetText("settings.quality.low", "Низкое");
                        break;
                    case 2:
                        qualityValueText.text = LocalizationService.GetText("settings.quality.high", "Высокое");
                        break;
                    default:
                        qualityValueText.text = LocalizationService.GetText("settings.quality.medium", "Среднее");
                        break;
                }
            }
        }

        private void CloseInternal(bool invokeEvent)
        {
            _isOpen = false;
            _lastClosedFrame = Time.frameCount;
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
            SetPanelVisible(false);

            if (invokeEvent)
                Closed?.Invoke();
        }

        private void RefreshLocalizedLabels()
        {
            LocalizedTMPText[] labels = GetComponentsInChildren<LocalizedTMPText>(true);
            for (int i = 0; i < labels.Length; i++)
                labels[i].Refresh();
        }

        private void EnsureCameraBobToggleRow()
        {
            if (cameraBobToggle != null || invertYToggle == null)
                return;

            Transform invertRow = invertYToggle.transform.parent;
            if (invertRow == null || invertRow.parent == null)
                return;

            GameObject rowClone = Instantiate(invertRow.gameObject, invertRow.parent);
            rowClone.name = "CameraBobRow";
            rowClone.transform.SetSiblingIndex(invertRow.GetSiblingIndex() + 1);

            cameraBobToggle = rowClone.GetComponentInChildren<UnityEngine.UI.Toggle>(true);
            cameraBobStateText = cameraBobToggle != null ? cameraBobToggle.GetComponentInChildren<TMP_Text>(true) : null;
            Transform labelTransform = rowClone.transform.Find("Label");
            if (labelTransform != null)
                labelTransform.GetComponent<LocalizedTMPText>()?.SetKey("settings.controls.camera_bob", "Покачивание камеры");
        }

        private void SetPanelVisible(bool visible)
        {
            if (panelRoot != null && panelRoot != gameObject)
                panelRoot.SetActive(visible);

            if (canvasGroup != null)
            {
                canvasGroup.alpha = visible ? 1f : 0f;
                canvasGroup.interactable = visible;
                canvasGroup.blocksRaycasts = visible;
            }
            else if (panelRoot == gameObject)
            {
                gameObject.SetActive(visible);
            }
        }

        private void SelectFirstControl()
        {
            if (EventSystem.current == null)
                return;

            GameObject target = null;
            if (masterVolumeSlider != null && masterVolumeSlider.IsActive() && masterVolumeSlider.IsInteractable())
                target = masterVolumeSlider.gameObject;
            else if (applyBackButton != null && applyBackButton.IsActive() && applyBackButton.IsInteractable())
                target = applyBackButton.gameObject;

            if (target != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
                EventSystem.current.SetSelectedGameObject(target);
            }
        }

        private void PlayClick()
        {
            if (uiAudioSource != null && clickClip != null)
                uiAudioSource.PlayOneShot(clickClip);
        }
    }
}
