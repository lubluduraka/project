using System.Collections.Generic;
using MistAndEcho.Core;
using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;

namespace MistAndEcho.UI
{
    /// <summary>
    /// Runtime UI Toolkit controller for the Main Menu, Pause Menu, and Settings panel.
    /// Drives live <see cref="SettingsManager"/> values and <see cref="SaveSystem"/> checkpoints.
    /// </summary>
    [RequireComponent(typeof(PanelRenderer))]
    public sealed class MainMenuController : MonoBehaviour
    {
        public BoolEventChannelSO overlay;
        public AudioClip hoverSound;
        public AudioClip clickSound;

        public VisualElement Root { get; private set; }
        public bool IsOpen { get; private set; }
        public bool IsPauseMode { get; private set; }
        public bool IsSettingsOpen { get; private set; }
        public bool IsConfirmOpen { get; private set; }
        public int ActiveSettingsTab { get; private set; }

        private PanelRenderer m_PanelRenderer;
        private AudioSource m_AudioSource;
        private ChapterOneController m_Chapter;
        private int m_UIVersion = -1;
        private bool m_SuppressControlEvents;
        private bool? m_OverrideHasSave;
        private List<Vector2Int> m_Resolutions = new List<Vector2Int>();
        private float m_StatusTimer;

        // Cached elements
        private VisualElement m_MenuRoot;
        private VisualElement m_HomeView;
        private VisualElement m_SettingsView;
        private VisualElement m_ConfirmModal;
        private VisualElement m_PanelAudio;
        private VisualElement m_PanelGraphics;
        private VisualElement m_PanelControls;

        private Label m_EyebrowLabel;
        private Label m_GameTitle;
        private Label m_SubtitleLabel;
        private Label m_FooterHint;
        private Label m_LblContinue;
        private Label m_ContinueMeta;
        private Label m_LblNewGame;
        private Label m_LblSettings;
        private Label m_LblMainMenu;
        private Label m_LblExit;

        private Button m_BtnContinue;
        private Button m_BtnNewGame;
        private VisualElement m_IconNewGame;
        private Button m_BtnSettings;
        private Button m_BtnMainMenu;
        private Button m_BtnExit;

        private readonly Dictionary<Slider, VisualElement> m_SliderFills = new Dictionary<Slider, VisualElement>();

        private Button m_BtnSettingsBack;
        private Button m_BtnSettingsDone;
        private Button m_BtnResetDefaults;
        private Button m_TabAudio;
        private Button m_TabGraphics;
        private Button m_TabControls;

        private Label m_SettingsTitle;
        private Label m_SettingsStatus;
        private Label m_LblBack;
        private Label m_LblTabAudio;
        private Label m_LblTabGraphics;
        private Label m_LblTabControls;
        private Label m_LblReset;
        private Label m_LblDone;

        private Label m_LblMaster;
        private Label m_LblMusic;
        private Label m_LblSfx;
        private Label m_ValMaster;
        private Label m_ValMusic;
        private Label m_ValSfx;
        private Slider m_SliderMaster;
        private Slider m_SliderMusic;
        private Slider m_SliderSfx;

        private Label m_LblFullscreen;
        private Label m_LblResolution;
        private Label m_LblQuality;
        private Label m_LblVsync;
        private Label m_LblPixelation;
        private DropdownField m_DropdownFullscreen;
        private DropdownField m_DropdownResolution;
        private DropdownField m_DropdownQuality;
        private Toggle m_ToggleVsync;
        private Toggle m_TogglePixelation;

        private Label m_LblSensitivity;
        private Label m_LblFov;
        private Label m_LblInvertY;
        private Label m_LblCameraBob;
        private Label m_LblLanguage;
        private Label m_ValSensitivity;
        private Label m_ValFov;
        private Slider m_SliderSensitivity;
        private Slider m_SliderFov;
        private Toggle m_ToggleInvertY;
        private Toggle m_ToggleCameraBob;
        private Toggle m_ToggleSubtitles, m_ToggleEcho;
        private DropdownField m_DropdownLanguage;

        private Label m_ConfirmTitle;
        private Label m_ConfirmBody;
        private Button m_BtnConfirmCancel;
        private Button m_BtnConfirmOk;

        private bool IsEnglish =>
            string.Equals(SettingsManager.Current.languageCode, LocalizationService.EnglishLanguage, System.StringComparison.Ordinal);

        private bool HasEffectiveSave =>
            m_OverrideHasSave ?? SaveSystem.HasSave(SceneManager.GetActiveScene().name);

        private void Awake()
        {
            m_PanelRenderer = GetComponent<PanelRenderer>();
            m_Chapter = FindAnyObjectByType<ChapterOneController>();
            if (!overlay && m_Chapter)
                overlay = m_Chapter.overlay;

            m_AudioSource = gameObject.AddComponent<AudioSource>();
            VeilAudio.Route(m_AudioSource, "SFX");
            m_AudioSource.playOnAwake = false;
            m_AudioSource.spatialBlend = 0f;
            m_AudioSource.ignoreListenerPause = true;
            if (!clickSound)
                clickSound = Resources.Load<AudioClip>("Notebook/Pencil");
            if (!hoverSound)
                hoverSound = Resources.Load<AudioClip>("Notebook/Paper");

            bool shouldOpenAtStart = !Application.isBatchMode && !MainMenuSession.SkipMenuOnNextLoad;
            MainMenuSession.SkipMenuOnNextLoad = false;

            if (shouldOpenAtStart && m_Chapter != null)
            {
                IsOpen = true;
                IsPauseMode = false;
                MainMenuSession.IsMenuBlockingGameplay = true;
                UIOverlayGate.Acquire(overlay, this);
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                Time.timeScale = 1f;
            }
        }

        private void OnEnable()
        {
            if (m_PanelRenderer != null)
                m_PanelRenderer.RegisterUIReloadCallback(OnUIReload);
        }

        private void OnDisable()
        {
            if (m_PanelRenderer != null)
                m_PanelRenderer.UnregisterUIReloadCallback(OnUIReload);

            if (IsOpen)
            {
                Time.timeScale = 1f;
                MainMenuSession.IsMenuBlockingGameplay = false;
                UIOverlayGate.Release(overlay, this);
            }
        }

        private void OnUIReload(PanelRenderer renderer, VisualElement root, int version)
        {
            if (m_UIVersion == version)
                return;

            m_UIVersion = version;
            Root = root;
            QueryElements(root);
            BindCallbacks();
            RefreshView();
            SyncControlsFromSettings();
        }

        private void QueryElements(VisualElement root)
        {
            m_MenuRoot = root.Q("menu-root");
            m_HomeView = root.Q("home-view");
            m_SettingsView = root.Q("settings-view");
            m_ConfirmModal = root.Q("confirm-modal");
            m_PanelAudio = root.Q("panel-audio");
            m_PanelGraphics = root.Q("panel-graphics");
            m_PanelControls = root.Q("panel-controls");

            m_EyebrowLabel = root.Q<Label>("eyebrow-label");
            m_GameTitle = root.Q<Label>("game-title");
            m_SubtitleLabel = root.Q<Label>("subtitle-label");
            m_FooterHint = root.Q<Label>("footer-hint");
            m_LblContinue = root.Q<Label>("lbl-continue");
            m_ContinueMeta = root.Q<Label>("continue-meta");
            m_LblNewGame = root.Q<Label>("lbl-new-game");
            m_LblSettings = root.Q<Label>("lbl-settings");
            m_LblMainMenu = root.Q<Label>("lbl-main-menu");
            m_LblExit = root.Q<Label>("lbl-exit");

            m_BtnContinue = root.Q<Button>("btn-continue");
            m_BtnNewGame = root.Q<Button>("btn-new-game");
            m_IconNewGame = root.Q("icon-new-game");
            m_BtnSettings = root.Q<Button>("btn-settings");
            m_BtnMainMenu = root.Q<Button>("btn-main-menu");
            m_BtnExit = root.Q<Button>("btn-exit");

            m_BtnSettingsBack = root.Q<Button>("btn-settings-back");
            m_BtnSettingsDone = root.Q<Button>("btn-settings-done");
            m_BtnResetDefaults = root.Q<Button>("btn-reset-defaults");
            m_TabAudio = root.Q<Button>("tab-audio");
            m_TabGraphics = root.Q<Button>("tab-graphics");
            m_TabControls = root.Q<Button>("tab-controls");

            m_SettingsTitle = root.Q<Label>("settings-title");
            m_SettingsStatus = root.Q<Label>("settings-status");
            m_LblBack = root.Q<Label>("lbl-back");
            m_LblTabAudio = root.Q<Label>("lbl-tab-audio");
            m_LblTabGraphics = root.Q<Label>("lbl-tab-graphics");
            m_LblTabControls = root.Q<Label>("lbl-tab-controls");
            m_LblReset = root.Q<Label>("lbl-reset");
            m_LblDone = root.Q<Label>("lbl-done");

            m_LblMaster = root.Q<Label>("lbl-master");
            m_LblMusic = root.Q<Label>("lbl-music");
            m_LblSfx = root.Q<Label>("lbl-sfx");
            m_ValMaster = root.Q<Label>("val-master");
            m_ValMusic = root.Q<Label>("val-music");
            m_ValSfx = root.Q<Label>("val-sfx");
            m_SliderMaster = root.Q<Slider>("slider-master");
            m_SliderMusic = root.Q<Slider>("slider-music");
            m_SliderSfx = root.Q<Slider>("slider-sfx");

            m_LblFullscreen = root.Q<Label>("lbl-fullscreen");
            m_LblResolution = root.Q<Label>("lbl-resolution");
            m_LblQuality = root.Q<Label>("lbl-quality");
            m_LblVsync = root.Q<Label>("lbl-vsync");
            m_LblPixelation = root.Q<Label>("lbl-pixelation");
            m_DropdownFullscreen = root.Q<DropdownField>("dropdown-fullscreen");
            m_DropdownResolution = root.Q<DropdownField>("dropdown-resolution");
            m_DropdownQuality = root.Q<DropdownField>("dropdown-quality");
            m_ToggleVsync = root.Q<Toggle>("toggle-vsync");
            m_TogglePixelation = root.Q<Toggle>("toggle-pixelation");

            m_LblSensitivity = root.Q<Label>("lbl-sensitivity");
            m_LblFov = root.Q<Label>("lbl-fov");
            m_LblInvertY = root.Q<Label>("lbl-invert-y");
            m_LblCameraBob = root.Q<Label>("lbl-camera-bob");
            m_LblLanguage = root.Q<Label>("lbl-language");
            m_ValSensitivity = root.Q<Label>("val-sensitivity");
            m_ValFov = root.Q<Label>("val-fov");
            m_SliderSensitivity = root.Q<Slider>("slider-sensitivity");
            m_SliderFov = root.Q<Slider>("slider-fov");
            m_ToggleInvertY = root.Q<Toggle>("toggle-invert-y");
            m_ToggleCameraBob = root.Q<Toggle>("toggle-camera-bob");
            m_ToggleEcho = root.Q<Toggle>("toggle-echo");
            m_ToggleSubtitles = root.Q<Toggle>("toggle-large-subtitles");
            m_DropdownLanguage = root.Q<DropdownField>("dropdown-language");

            m_ConfirmTitle = root.Q<Label>("confirm-title");
            m_ConfirmBody = root.Q<Label>("confirm-body");
            m_BtnConfirmCancel = root.Q<Button>("btn-confirm-cancel");
            m_BtnConfirmOk = root.Q<Button>("btn-confirm-ok");
        }

        private void BindCallbacks()
        {
            BindButton(m_BtnContinue, HandleContinueClicked);
            BindButton(m_BtnNewGame, HandleNewGameClicked);
            BindButton(m_BtnSettings, () => OpenSettings(ActiveSettingsTab));
            BindButton(m_BtnMainMenu, HandleReturnToMainMenuClicked);
            BindButton(m_BtnExit, HandleExitClicked);

            BindButton(m_BtnSettingsBack, CloseSettings);
            BindButton(m_BtnSettingsDone, CloseSettings);
            BindButton(m_BtnResetDefaults, HandleResetDefaultsClicked);
            BindButton(m_TabAudio, () => SelectSettingsTab(0));
            BindButton(m_TabGraphics, () => SelectSettingsTab(1));
            BindButton(m_TabControls, () => SelectSettingsTab(2));

            BindButton(m_BtnConfirmCancel, HideNewGameConfirm);
            BindButton(m_BtnConfirmOk, HandleConfirmNewGameClicked);

            AttachSliderFill(m_SliderMaster);
            AttachSliderFill(m_SliderMusic);
            AttachSliderFill(m_SliderSfx);
            AttachSliderFill(m_SliderSensitivity);
            AttachSliderFill(m_SliderFov);

            if (m_SliderMaster != null)
                m_SliderMaster.RegisterValueChangedCallback(evt =>
                {
                    if (m_SuppressControlEvents) return;
                    var data = SettingsManager.Current;
                    data.masterVolume = Mathf.Clamp01(evt.newValue / 100f);
                    SettingsManager.ApplySettings(data, saveToPrefs: true, applyGraphics: false);
                    UpdateValueLabels(data);
                });

            if (m_SliderMusic != null)
                m_SliderMusic.RegisterValueChangedCallback(evt =>
                {
                    if (m_SuppressControlEvents) return;
                    var data = SettingsManager.Current;
                    data.musicVolume = Mathf.Clamp01(evt.newValue / 100f);
                    SettingsManager.ApplySettings(data, saveToPrefs: true, applyGraphics: false);
                    UpdateValueLabels(data);
                });

            if (m_SliderSfx != null)
                m_SliderSfx.RegisterValueChangedCallback(evt =>
                {
                    if (m_SuppressControlEvents) return;
                    var data = SettingsManager.Current;
                    data.sfxVolume = Mathf.Clamp01(evt.newValue / 100f);
                    SettingsManager.ApplySettings(data, saveToPrefs: true, applyGraphics: false);
                    UpdateValueLabels(data);
                });

            if (m_DropdownFullscreen != null)
                m_DropdownFullscreen.RegisterValueChangedCallback(_ =>
                {
                    if (m_SuppressControlEvents) return;
                    var data = SettingsManager.Current;
                    data.fullscreenMode = (DisplayWindowMode)Mathf.Clamp(m_DropdownFullscreen.index, 0, 2);
                    SettingsManager.ApplySettings(data, saveToPrefs: true, applyGraphics: true);
                    ShowStatus(IsEnglish ? "Display mode updated" : "Режим экрана обновлён");
                });

            if (m_DropdownResolution != null)
                m_DropdownResolution.RegisterValueChangedCallback(_ =>
                {
                    if (m_SuppressControlEvents || m_Resolutions.Count == 0) return;
                    int idx = Mathf.Clamp(m_DropdownResolution.index, 0, m_Resolutions.Count - 1);
                    var data = SettingsManager.Current;
                    data.resolutionIndex = idx;
                    data.resolutionWidth = m_Resolutions[idx].x;
                    data.resolutionHeight = m_Resolutions[idx].y;
                    SettingsManager.ApplySettings(data, saveToPrefs: true, applyGraphics: true);
                    ShowStatus(IsEnglish ? "Resolution applied" : "Разрешение применено");
                });

            if (m_DropdownQuality != null)
                m_DropdownQuality.RegisterValueChangedCallback(_ =>
                {
                    if (m_SuppressControlEvents) return;
                    var data = SettingsManager.Current;
                    data.qualityLevel = Mathf.Clamp(m_DropdownQuality.index, GameSettingsData.MinQualityLevel, GameSettingsData.MaxQualityLevel);
                    SettingsManager.ApplySettings(data, saveToPrefs: true, applyGraphics: true);
                    ShowStatus(IsEnglish ? "Quality updated" : "Качество обновлено");
                });

            if (m_ToggleVsync != null)
                m_ToggleVsync.RegisterValueChangedCallback(evt =>
                {
                    if (m_SuppressControlEvents) return;
                    var data = SettingsManager.Current;
                    data.vSyncEnabled = evt.newValue;
                    SettingsManager.ApplySettings(data, saveToPrefs: true, applyGraphics: true);
                });

            if (m_TogglePixelation != null)
                m_TogglePixelation.RegisterValueChangedCallback(evt =>
                {
                    if (m_SuppressControlEvents) return;
                    var data = SettingsManager.Current;
                    data.pixelationEnabled = evt.newValue;
                    SettingsManager.ApplySettings(data, saveToPrefs: true, applyGraphics: true);
                });

            if (m_SliderSensitivity != null)
                m_SliderSensitivity.RegisterValueChangedCallback(evt =>
                {
                    if (m_SuppressControlEvents) return;
                    var data = SettingsManager.Current;
                    data.mouseSensitivity = evt.newValue;
                    SettingsManager.ApplySettings(data, saveToPrefs: true, applyGraphics: false);
                    UpdateValueLabels(data);
                });

            if (m_SliderFov != null)
                m_SliderFov.RegisterValueChangedCallback(evt =>
                {
                    if (m_SuppressControlEvents) return;
                    var data = SettingsManager.Current;
                    data.cameraFov = evt.newValue;
                    SettingsManager.ApplySettings(data, saveToPrefs: true, applyGraphics: false);
                    UpdateValueLabels(data);
                });

            if (m_ToggleInvertY != null)
                m_ToggleInvertY.RegisterValueChangedCallback(evt =>
                {
                    if (m_SuppressControlEvents) return;
                    var data = SettingsManager.Current;
                    data.invertY = evt.newValue;
                    SettingsManager.ApplySettings(data, saveToPrefs: true, applyGraphics: false);
                });

            if (m_ToggleCameraBob != null)
                m_ToggleCameraBob.RegisterValueChangedCallback(evt =>
                {
                    if (m_SuppressControlEvents) return;
                    var data = SettingsManager.Current;
                    data.cameraBobEnabled = evt.newValue;
                    SettingsManager.ApplySettings(data, saveToPrefs: true, applyGraphics: false);
                });

            m_ToggleSubtitles?.RegisterValueChangedCallback(evt =>
            {
                if (m_SuppressControlEvents) return;
                var data = SettingsManager.Current;
                data.largeSubtitles = evt.newValue;
                SettingsManager.ApplySettings(data, saveToPrefs: true, applyGraphics: false);
            });
            m_ToggleEcho?.RegisterValueChangedCallback(evt =>
            {
                if (m_SuppressControlEvents) return;
                var data = SettingsManager.Current;
                data.toggleEcho = evt.newValue;
                SettingsManager.ApplySettings(data, saveToPrefs: true, applyGraphics: false);
            });
            if (m_DropdownLanguage != null)
                m_DropdownLanguage.RegisterValueChangedCallback(_ =>
                {
                    if (m_SuppressControlEvents) return;
                    string code = m_DropdownLanguage.index == 1
                        ? LocalizationService.EnglishLanguage
                        : LocalizationService.DefaultLanguage;
                    SettingsManager.SetLanguage(code, saveToPrefs: true);
                    RefreshLocalization();
                    SyncControlsFromSettings();
                    ShowStatus(IsEnglish ? "Language: English" : "Язык: Русский");
                });
        }

        private void BindButton(Button btn, System.Action action)
        {
            if (btn == null) return;
            btn.clicked += () =>
            {
                PlayClick();
                action?.Invoke();
            };
            btn.RegisterCallback<PointerEnterEvent>(_ => PlayHover());
        }

        private void PlayClick()
        {
            if (!m_AudioSource || !clickSound || Application.isBatchMode) return;
            m_AudioSource.PlayOneShot(clickSound, 0.45f * SettingsManager.Current.sfxVolume);
        }

        private void PlayHover()
        {
            if (!m_AudioSource || !hoverSound || Application.isBatchMode) return;
            m_AudioSource.PlayOneShot(hoverSound, 0.12f * SettingsManager.Current.sfxVolume);
        }

        private void Update()
        {
            if (m_StatusTimer > 0f)
            {
                m_StatusTimer -= Time.unscaledDeltaTime;
                if (m_StatusTimer <= 0f && m_SettingsStatus != null)
                    m_SettingsStatus.text = string.Empty;
            }

            if (Application.isBatchMode)
                return;

            var kb = Keyboard.current;
            if (kb == null || !kb.escapeKey.wasPressedThisFrame)
                return;

            if (IsConfirmOpen)
            {
                HideNewGameConfirm();
            }
            else if (IsSettingsOpen)
            {
                CloseSettings();
            }
            else if (IsOpen && IsPauseMode)
            {
                HideMenu();
            }
            else if (!IsOpen)
            {
                if (m_Chapter != null && !m_Chapter.IsNoteOpen && !m_Chapter.IsNotebookOpen && !m_Chapter.IsTitleCardActive &&
                    !UIOverlayGate.IsLocked(overlay) && UIOverlayGate.GetLastReleaseFrame(overlay) != Time.frameCount)
                {
                    ShowPauseMenu();
                }
            }
        }

        // Public state API (used by UI and tests)
        public void ShowMainMenu(bool? overrideHasSave = null)
        {
            m_OverrideHasSave = overrideHasSave;
            IsOpen = true;
            IsPauseMode = false;
            IsSettingsOpen = false;
            IsConfirmOpen = false;
            MainMenuSession.IsMenuBlockingGameplay = true;
            UIOverlayGate.Acquire(overlay, this);
            Time.timeScale = 1f;
            if (!Application.isBatchMode)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            RefreshView();
        }

        public void ShowPauseMenu()
        {
            m_OverrideHasSave = null;
            IsOpen = true;
            IsPauseMode = true;
            IsSettingsOpen = false;
            IsConfirmOpen = false;
            MainMenuSession.IsMenuBlockingGameplay = true;
            UIOverlayGate.Acquire(overlay, this);
            Time.timeScale = 0f;
            AudioListener.pause = false;
            if (!Application.isBatchMode)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            RefreshView();
        }

        public void HideMenu()
        {
            IsOpen = false;
            IsPauseMode = false;
            IsSettingsOpen = false;
            IsConfirmOpen = false;
            Time.timeScale = 1f;
            MainMenuSession.IsMenuBlockingGameplay = false;
            UIOverlayGate.Release(overlay, this);
            if (!Application.isBatchMode)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            RefreshView();
        }

        public void OpenSettings(int tabIndex = 0)
        {
            IsOpen = true;
            IsSettingsOpen = true;
            IsConfirmOpen = false;
            ActiveSettingsTab = Mathf.Clamp(tabIndex, 0, 2);
            RefreshView();
            SyncControlsFromSettings();
        }

        public void CloseSettings()
        {
            IsSettingsOpen = false;
            m_StatusTimer = 0f;
            if (m_SettingsStatus != null) m_SettingsStatus.text = string.Empty;
            RefreshView();
        }

        public void SelectSettingsTab(int tabIndex)
        {
            ActiveSettingsTab = Mathf.Clamp(tabIndex, 0, 2);
            RefreshTabs();
        }

        public void ShowNewGameConfirm()
        {
            if (m_ConfirmTitle != null) m_ConfirmTitle.text = IsEnglish ? "Start a new game?" : "Начать новую игру?";
            IsConfirmOpen = true;
            RefreshView();
        }

        public void HideNewGameConfirm()
        {
            IsConfirmOpen = false;
            RefreshView();
        }

        public void ResetState()
        {
            m_OverrideHasSave = null;
            IsOpen = true;
            IsPauseMode = false;
            IsSettingsOpen = false;
            IsConfirmOpen = false;
            ActiveSettingsTab = 0;
            m_StatusTimer = 0f;
            if (m_SettingsStatus != null) m_SettingsStatus.text = string.Empty;
            RefreshView();
            SyncControlsFromSettings();
        }

        private void HandleContinueClicked()
        {
            HideMenu();
        }

        private void HandleNewGameClicked()
        {
            if (!IsPauseMode && !HasEffectiveSave)
                HideMenu();
            else
                ShowNewGameConfirm();
        }

        private void HandleConfirmNewGameClicked()
        {
            if (!SaveSystem.Delete())
            {
                if (m_ConfirmTitle != null) m_ConfirmTitle.text = IsEnglish ? "Could not clear the save" : "Не удалось удалить сохранение";
                return;
            }
            Time.timeScale = 1f;
            MainMenuSession.IsMenuBlockingGameplay = false;
            MainMenuSession.SkipMenuOnNextLoad = true;
            UIOverlayGate.Release(overlay, this);
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        private void HandleReturnToMainMenuClicked()
        {
            Time.timeScale = 1f;
            MainMenuSession.IsMenuBlockingGameplay = false;
            MainMenuSession.SkipMenuOnNextLoad = false;
            UIOverlayGate.Release(overlay, this);
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        private void HandleResetDefaultsClicked()
        {
            SettingsManager.ResetToDefaults(saveToPrefs: true, applyGraphics: true);
            RefreshLocalization();
            SyncControlsFromSettings();
            ShowStatus(IsEnglish ? "Defaults restored" : "Настройки сброшены");
        }

        private void HandleExitClicked()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void ShowStatus(string message)
        {
            if (m_SettingsStatus == null) return;
            m_SettingsStatus.text = message;
            m_StatusTimer = 2.4f;
        }

        private void RefreshView()
        {
            if (m_MenuRoot == null)
                return;

            SetHidden(m_MenuRoot, !IsOpen);
            if (!IsOpen)
                return;

            bool showHome = !IsSettingsOpen;
            SetHidden(m_HomeView, !showHome);
            SetHidden(m_SettingsView, !IsSettingsOpen);
            SetHidden(m_ConfirmModal, !IsConfirmOpen);

            bool hasSave = HasEffectiveSave;
            bool showContinue = IsPauseMode || hasSave;
            SetHidden(m_BtnContinue, !showContinue);
            SetHidden(m_BtnMainMenu, !IsPauseMode);

            if (m_BtnNewGame != null)
            {
                if (!showContinue)
                    m_BtnNewGame.AddToClassList("nav-btn-primary");
                else
                    m_BtnNewGame.RemoveFromClassList("nav-btn-primary");
            }
            if (m_IconNewGame != null)
            {
                m_IconNewGame.RemoveFromClassList("icon-play");
                m_IconNewGame.RemoveFromClassList("icon-restart");
                m_IconNewGame.AddToClassList(showContinue ? "icon-restart" : "icon-play");
            }

            if (m_ContinueMeta != null)
            {
                if (IsPauseMode)
                {
                    m_ContinueMeta.text = m_Chapter && !string.IsNullOrEmpty(m_Chapter.currentObjective)
                        ? IsEnglish ? ChapterOneController.EnglishHudText(m_Chapter.currentObjective) : m_Chapter.currentObjective
                        : IsEnglish ? "Resume exploration" : "Вернуться в игру";
                    SetHidden(m_ContinueMeta, false);
                }
                else if (hasSave)
                {
                    m_ContinueMeta.text = BuildSaveSummary();
                    SetHidden(m_ContinueMeta, string.IsNullOrEmpty(m_ContinueMeta.text));
                }
                else
                {
                    SetHidden(m_ContinueMeta, true);
                }
            }

            RefreshLocalization();
            RefreshTabs();
        }

        private void RefreshTabs()
        {
            SetHidden(m_PanelAudio, ActiveSettingsTab != 0);
            SetHidden(m_PanelGraphics, ActiveSettingsTab != 1);
            SetHidden(m_PanelControls, ActiveSettingsTab != 2);

            SetTabActive(m_TabAudio, ActiveSettingsTab == 0);
            SetTabActive(m_TabGraphics, ActiveSettingsTab == 1);
            SetTabActive(m_TabControls, ActiveSettingsTab == 2);
        }

        private void RefreshLocalization()
        {
            bool en = IsEnglish;
            bool showContinue = IsPauseMode || HasEffectiveSave;

            if (m_EyebrowLabel != null)
                m_EyebrowLabel.text = IsPauseMode
                    ? (en ? "PAUSED" : "ПАУЗА")
                    : (en ? "VEIL   /   ROUTE 07" : "ВЕЙЛ   /   МАРШРУТ 07");
            if (m_GameTitle != null)
                m_GameTitle.text = en ? "WHERE WE WERE FORGOTTEN" : "ТАМ, ГДЕ НАС ЗАБЫЛИ";
            if (m_SubtitleLabel != null)
                m_SubtitleLabel.text = en ? "The road to Veil" : "Дорога в Вейл";

            if (m_LblContinue != null)
                m_LblContinue.text = en ? "Continue" : "Продолжить";
            if (m_LblNewGame != null)
                m_LblNewGame.text = (!IsPauseMode && !showContinue)
                    ? (en ? "Start Game" : "Начать игру")
                    : (en ? "New Game" : "Новая игра");
            if (m_LblSettings != null)
                m_LblSettings.text = en ? "Settings" : "Настройки";
            if (m_LblMainMenu != null)
                m_LblMainMenu.text = en ? "Main Menu" : "В главное меню";
            if (m_LblExit != null)
                m_LblExit.text = en ? "Exit" : "Выход";

            if (m_FooterHint != null)
                m_FooterHint.text = en
                    ? "Esc  Pause     Tab  Notebook     F5  Save     F9  Load"
                    : "Esc  Пауза     Tab  Блокнот     F5  Сохранить     F9  Загрузить";

            if (m_SettingsTitle != null)
                m_SettingsTitle.text = en ? "SETTINGS" : "НАСТРОЙКИ";
            if (m_LblBack != null)
                m_LblBack.text = en ? "Back" : "Назад";
            if (m_LblTabAudio != null)
                m_LblTabAudio.text = en ? "Audio" : "Звук";
            if (m_LblTabGraphics != null)
                m_LblTabGraphics.text = en ? "Graphics" : "Графика";
            if (m_LblTabControls != null)
                m_LblTabControls.text = en ? "Controls & Language" : "Управление и язык";
            if (m_LblReset != null)
                m_LblReset.text = en ? "Reset Defaults" : "По умолчанию";
            if (m_LblDone != null)
                m_LblDone.text = en ? "Done" : "Готово";

            if (m_LblMaster != null) m_LblMaster.text = en ? "Master Volume" : "Общая громкость";
            if (m_LblMusic != null) m_LblMusic.text = en ? "Music" : "Музыка";
            if (m_LblSfx != null) m_LblSfx.text = en ? "Ambience, effects and voice" : "Окружение, эффекты и речь";

            if (m_LblFullscreen != null) m_LblFullscreen.text = en ? "Display Mode" : "Режим экрана";
            if (m_LblResolution != null) m_LblResolution.text = en ? "Resolution" : "Разрешение";
            if (m_LblQuality != null) m_LblQuality.text = en ? "Graphics Quality" : "Качество графики";
            if (m_LblVsync != null) m_LblVsync.text = en ? "Vertical Sync (VSync)" : "Вертикальная синхронизация (VSync)";
            if (m_LblPixelation != null) m_LblPixelation.text = en ? "VHS Film Filter" : "Эффект VHS-плёнки";

            if (m_LblSensitivity != null) m_LblSensitivity.text = en ? "Mouse Sensitivity" : "Чувствительность мыши";
            if (m_LblFov != null) m_LblFov.text = en ? "Field of View (FOV)" : "Угол обзора (FOV)";
            if (m_LblInvertY != null) m_LblInvertY.text = en ? "Invert Y Axis" : "Инверсия оси Y";
            if (m_LblCameraBob != null) m_LblCameraBob.text = en ? "Camera sway while walking" : "Покачивание при ходьбе";
            if (Root.Q<Label>("lbl-toggle-echo") is Label echo) echo.text = en ? "Toggle Echo instead of holding Q" : "Отголосок без удержания Q";
            if (Root.Q<Label>("lbl-large-subtitles") is Label captions) captions.text = en ? "Large subtitles" : "Крупные субтитры";
            if (m_LblLanguage != null) m_LblLanguage.text = en ? "Interface Language" : "Язык интерфейса";

            if (m_ConfirmTitle != null)
                m_ConfirmTitle.text = en ? "Start a new game?" : "Начать новую игру?";
            if (m_ConfirmBody != null)
                m_ConfirmBody.text = en
                    ? "Your current checkpoint will be removed and Chapter I will restart from the bus stop."
                    : "Текущее сохранение будет удалено, и вы начнёте Главу I с остановки.";
            if (m_BtnConfirmCancel != null)
                m_BtnConfirmCancel.text = en ? "Cancel" : "Отмена";
            if (m_BtnConfirmOk != null)
                m_BtnConfirmOk.text = en ? "Restart" : "Начать заново";
        }

        private void SyncControlsFromSettings()
        {
            var data = SettingsManager.Current;
            bool en = IsEnglish;
            m_SuppressControlEvents = true;
            try
            {
                if (m_SliderMaster != null) m_SliderMaster.SetValueWithoutNotify(Mathf.Round(data.masterVolume * 100f));
                if (m_SliderMusic != null) m_SliderMusic.SetValueWithoutNotify(Mathf.Round(data.musicVolume * 100f));
                if (m_SliderSfx != null) m_SliderSfx.SetValueWithoutNotify(Mathf.Round(data.sfxVolume * 100f));

                if (m_DropdownFullscreen != null)
                {
                    m_DropdownFullscreen.choices = en
                        ? new List<string> { "Fullscreen", "Borderless", "Windowed" }
                        : new List<string> { "Полный экран", "Без рамки", "В окне" };
                    m_DropdownFullscreen.SetValueWithoutNotify(
                        m_DropdownFullscreen.choices[Mathf.Clamp((int)data.fullscreenMode, 0, 2)]);
                }

                if (m_DropdownResolution != null)
                {
                    m_Resolutions = SettingsManager.GetUniqueResolutions();
                    var choices = new List<string>(m_Resolutions.Count);
                    for (int i = 0; i < m_Resolutions.Count; i++)
                        choices.Add($"{m_Resolutions[i].x} × {m_Resolutions[i].y}");
                    m_DropdownResolution.choices = choices;
                    int resIdx = SettingsManager.ResolveEffectiveResolutionIndex(data, m_Resolutions);
                    if (choices.Count > 0)
                        m_DropdownResolution.SetValueWithoutNotify(choices[resIdx]);
                }

                if (m_DropdownQuality != null)
                {
                    m_DropdownQuality.choices = en
                        ? new List<string> { "Low", "Medium", "High" }
                        : new List<string> { "Низкое", "Среднее", "Высокое" };
                    m_DropdownQuality.SetValueWithoutNotify(
                        m_DropdownQuality.choices[Mathf.Clamp(data.qualityLevel, 0, 2)]);
                }

                if (m_ToggleVsync != null) m_ToggleVsync.SetValueWithoutNotify(data.vSyncEnabled);
                if (m_TogglePixelation != null) m_TogglePixelation.SetValueWithoutNotify(data.pixelationEnabled);

                if (m_SliderSensitivity != null) m_SliderSensitivity.SetValueWithoutNotify(data.mouseSensitivity);
                if (m_SliderFov != null) m_SliderFov.SetValueWithoutNotify(Mathf.Round(data.cameraFov));
                if (m_ToggleInvertY != null) m_ToggleInvertY.SetValueWithoutNotify(data.invertY);
                if (m_ToggleCameraBob != null) m_ToggleCameraBob.SetValueWithoutNotify(data.cameraBobEnabled);
                m_ToggleEcho?.SetValueWithoutNotify(data.toggleEcho);
                m_ToggleSubtitles?.SetValueWithoutNotify(data.largeSubtitles);

                if (m_DropdownLanguage != null)
                {
                    var langChoices = new List<string> { "Русский", "English" };
                    m_DropdownLanguage.choices = langChoices;
                    m_DropdownLanguage.SetValueWithoutNotify(en ? langChoices[1] : langChoices[0]);
                }

                UpdateValueLabels(data);
            }
            finally
            {
                m_SuppressControlEvents = false;
            }
        }

        private void UpdateValueLabels(GameSettingsData data)
        {
            if (m_ValMaster != null) m_ValMaster.text = $"{Mathf.RoundToInt(data.masterVolume * 100f)}%";
            if (m_ValMusic != null) m_ValMusic.text = $"{Mathf.RoundToInt(data.musicVolume * 100f)}%";
            if (m_ValSfx != null) m_ValSfx.text = $"{Mathf.RoundToInt(data.sfxVolume * 100f)}%";
            if (m_ValSensitivity != null) m_ValSensitivity.text = $"{data.mouseSensitivity:0.0}x";
            if (m_ValFov != null) m_ValFov.text = $"{Mathf.RoundToInt(data.cameraFov)}°";
            UpdateSliderFill(m_SliderMaster);
            UpdateSliderFill(m_SliderMusic);
            UpdateSliderFill(m_SliderSfx);
            UpdateSliderFill(m_SliderSensitivity);
            UpdateSliderFill(m_SliderFov);
        }

        private void AttachSliderFill(Slider slider)
        {
            if (slider == null) return;
            var tracker = slider.Q("unity-tracker");
            if (tracker == null) return;

            var existing = tracker.Q("slider-fill-bar");
            if (existing != null)
            {
                m_SliderFills[slider] = existing;
                return;
            }

            var fill = new VisualElement { name = "slider-fill-bar", pickingMode = PickingMode.Ignore };
            fill.AddToClassList("slider-fill-bar");
            tracker.Add(fill);
            m_SliderFills[slider] = fill;
            UpdateSliderFill(slider);
        }

        private void UpdateSliderFill(Slider slider)
        {
            if (slider == null || !m_SliderFills.TryGetValue(slider, out var fill) || fill == null)
                return;
            float range = Mathf.Max(0.0001f, slider.highValue - slider.lowValue);
            float t = Mathf.Clamp01((slider.value - slider.lowValue) / range);
            fill.style.width = Length.Percent(t * 100f);
        }

        private string BuildSaveSummary()
        {
            bool en = IsEnglish;
            var saved = SaveSystem.Read(SceneManager.GetActiveScene().name);
            if (saved == null)
                return en ? "Chapter I · Checkpoint" : "Глава I · Сохранение";

            // Chapter V and VI keep the old camp fallback in the same slot. Match
            // RestoreIfAvailable's precedence, including the square on the way home.
            if (saved.HasStoryFlag("EndingComplete")) return en ? "Epilogue · After the rain" : "Эпилог · После дождя";
            if (saved.HasStoryFlag("ReturnWalk")) return en ? "Epilogue · Back in Veil" : "Эпилог · Возвращение в Вейл";
            switch (saved.stageCheckpoint)
            {
                case "post": return en ? "Old post office · Ch. II" : "Старая почта · Глава II";
                case "bridgeWest": return en ? "Bridge · Veil" : "Мост · Вейл";
                case "station": return en ? "Water station · Ch. V" : "Водная станция · Глава V";
                case "archive": return en ? "Archive · Ch. V" : "Архив · Глава V";
                case "corridor": return en ? "South channel · Ch. V" : "Южный канал · Глава V";
                case "quay": case "stones1": case "stones2": return en ? "Quay · Ch. VI" : "Набережная · Глава VI";
                case "cape": case "shelter": return en ? "South cape · Ch. VI" : "Южный мыс · Глава VI";
            }
            string place;
            if (saved.schoolCheckpoint == "camp" && saved.HasStoryFlag("Chapter4Active") && !string.IsNullOrEmpty(saved.campCheckpoint))
                place = MistAndEcho.Narrative.CampChapter.Place(saved.campCheckpoint, en);
            else if (saved.schoolCheckpoint == "camp")
                place = en ? "The camp · Ch. IV" : "Лагерь · Глава IV";
            else if (saved.schoolCheckpoint is "hall" or "yard" or "porch" or "staff" or "trail" or "classroom" or "gate")
                place = en ? "School · Ch. III" : "Школа · Глава III";
            else if (saved.schoolCheckpoint is "bank" or "west")
                place = en ? "Bridge · Veil" : "Мост · Вейл";
            else if (saved.HasStoryFlag("Chapter1Complete"))
                place = en ? "Veil Square · Ch. II" : "Площадь Вейла · Глава II";
            else if (saved.HasStoryFlag("RadioPowered"))
                place = en ? "Lind House · Radio" : "Дом Линд · Рация";
            else if (saved.HasStoryFlag("QUnlocked"))
                place = en ? "Lind House · Nursery" : "Дом Линд · Детская";
            else if (saved.HasStoryFlag("EnteredHouse"))
                place = en ? "Lind House" : "Дом Линд";
            else if (saved.HasStoryFlag("EnteredVillage"))
                place = en ? "Veil" : "Вейл";
            else if (saved.HasStoryFlag("LetterRead"))
                place = en ? "Bus Stop · Letter" : "Остановка · Письмо";
            else
                place = en ? "Bus Stop" : "Остановка";

            return place;
        }

        private static void SetHidden(VisualElement element, bool hidden)
        {
            if (element == null) return;
            if (hidden) element.AddToClassList("hidden");
            else element.RemoveFromClassList("hidden");
        }

        private static void SetTabActive(Button tab, bool active)
        {
            if (tab == null) return;
            if (active) tab.AddToClassList("tab-btn-active");
            else tab.RemoveFromClassList("tab-btn-active");
        }
    }
}
