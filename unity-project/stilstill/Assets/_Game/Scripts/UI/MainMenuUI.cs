using System;
using MistAndEcho.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace MistAndEcho.UI
{
    /// <summary>
    /// Stylized asymmetric Main Menu controller (MIST &amp; ECHO) rendered over the live foggy
    /// coastal diorama in MainMenu.unity. Handles Continue (only when a valid checkpoint exists),
    /// New Game with overwrite confirmation, Settings overlay, Quit, and corner RU/EN quick toggle.
    /// </summary>
    public sealed class MainMenuUI : MonoBehaviour
    {
        [Header("Scene Flow")]
        [SerializeField] private string newGameSceneName = CheckpointSaveProbe.DefaultStartSceneName;
        [SerializeField] private string versionString = "v0.1 MVP";

        [Header("Panels")]
        [SerializeField] private GameObject menuContentRoot;
        [SerializeField] private CanvasGroup menuCanvasGroup;
        [SerializeField] private SettingsMenuUI settingsMenuUI;
        [SerializeField] private GameObject newGameConfirmRoot;

        [Header("Primary Buttons")]
        [SerializeField] private UnityEngine.UI.Button continueButton;
        [SerializeField] private UnityEngine.UI.Button newGameButton;
        [SerializeField] private UnityEngine.UI.Button settingsButton;
        [SerializeField] private UnityEngine.UI.Button quitButton;

        [Header("New Game Confirmation")]
        [SerializeField] private UnityEngine.UI.Button confirmNewGameYesButton;
        [SerializeField] private UnityEngine.UI.Button confirmNewGameCancelButton;

        [Header("Corner Status & Quick Language")]
        [SerializeField] private TMP_Text versionText;
        [SerializeField] private UnityEngine.UI.Button quickLanguageButton;
        [SerializeField] private TMP_Text quickLanguageLabel;

        [Header("Audio Hook (Optional)")]
        [SerializeField] private AudioSource uiAudioSource;
        [SerializeField] private AudioClip clickClip;

        private bool _hasValidCheckpoint;
        private CheckpointSaveProbe.CheckpointInfo _cachedCheckpoint;
        private string _customSaveFilePath;
        private int _confirmOpenedFrame = -1;

        public Action<string> SceneLoadOverride { get; set; }
        public bool LastQuitRequested { get; private set; }

        public bool HasValidCheckpoint => _hasValidCheckpoint;
        public bool IsConfirmDialogOpen => newGameConfirmRoot != null && newGameConfirmRoot.activeSelf;
        public bool IsSettingsOpen => settingsMenuUI != null && settingsMenuUI.IsOpen;

        public UnityEngine.UI.Button ContinueButton => continueButton;
        public UnityEngine.UI.Button NewGameButton => newGameButton;
        public UnityEngine.UI.Button SettingsButton => settingsButton;
        public UnityEngine.UI.Button QuitButton => quitButton;
        public UnityEngine.UI.Button ConfirmNewGameYesButton => confirmNewGameYesButton;
        public UnityEngine.UI.Button ConfirmNewGameCancelButton => confirmNewGameCancelButton;
        public UnityEngine.UI.Button QuickLanguageButton => quickLanguageButton;
        public TMP_Text QuickLanguageLabel => quickLanguageLabel;
        public SettingsMenuUI SettingsPanel => settingsMenuUI;

        private void Awake()
        {
            WireListeners();
            ConfigureAutomaticNavigation();

            if (newGameConfirmRoot != null)
                newGameConfirmRoot.SetActive(false);
        }

        private void OnEnable()
        {
            LocalizationService.LanguageChanged += HandleLanguageChanged;
            if (settingsMenuUI != null)
                settingsMenuUI.Closed += HandleSettingsClosed;
        }

        private void Start()
        {
            Time.timeScale = 1f;
            if (!Application.isBatchMode)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            if (!SettingsManager.IsInitialized)
                SettingsManager.LoadAndApplyAll(applyGraphics: false);

            if (versionText != null)
                versionText.text = versionString;

            RefreshSaveState();
            RefreshLocalizedLabels();
            RefreshQuickLanguageLabel();
            SelectPrimaryButton();
        }

        private void OnDisable()
        {
            LocalizationService.LanguageChanged -= HandleLanguageChanged;
            if (settingsMenuUI != null)
                settingsMenuUI.Closed -= HandleSettingsClosed;
        }

        private void Update()
        {
            if (IsSettingsOpen)
                return;

            if (IsConfirmDialogOpen && Time.frameCount != _confirmOpenedFrame)
            {
                Keyboard keyboard = Keyboard.current;
                Gamepad gamepad = Gamepad.current;
                if ((keyboard != null && keyboard.escapeKey.wasPressedThisFrame) ||
                    (gamepad != null && gamepad.buttonEast.wasPressedThisFrame))
                {
                    CancelNewGameConfirmation();
                }
            }
        }

        public void SetSaveFilePathOverride(string customPath)
        {
            _customSaveFilePath = customPath;
            RefreshSaveState();
        }

        public void RefreshSaveState()
        {
            _hasValidCheckpoint = CheckpointSaveProbe.TryReadValidCheckpoint(out _cachedCheckpoint, _customSaveFilePath);

            if (continueButton != null)
            {
                continueButton.gameObject.SetActive(_hasValidCheckpoint);
                continueButton.interactable = _hasValidCheckpoint;
            }
        }

        public void OnContinueClicked()
        {
            RefreshSaveState();
            if (!_hasValidCheckpoint || !_cachedCheckpoint.IsValid)
                return;

            PlayClick();
            LoadTargetScene(_cachedCheckpoint.SceneName);
        }

        public void OnNewGameClicked()
        {
            PlayClick();
            RefreshSaveState();

            if (_hasValidCheckpoint && newGameConfirmRoot != null)
            {
                ShowNewGameConfirmation();
                return;
            }

            StartNewGameConfirmed();
        }

        public void ConfirmNewGameOverwrite()
        {
            PlayClick();
            if (newGameConfirmRoot != null)
                newGameConfirmRoot.SetActive(false);

            StartNewGameConfirmed();
        }

        public void CancelNewGameConfirmation()
        {
            PlayClick();
            if (newGameConfirmRoot != null)
                newGameConfirmRoot.SetActive(false);

            SetMenuInteractable(true);
            SelectPrimaryButton();
        }

        public void OpenSettings()
        {
            if (settingsMenuUI == null)
                return;

            PlayClick();
            if (newGameConfirmRoot != null)
                newGameConfirmRoot.SetActive(false);

            SetMenuInteractable(false);
            settingsMenuUI.Open();
        }

        public void OnQuitClicked()
        {
            PlayClick();
            LastQuitRequested = true;
#if UNITY_EDITOR
            Debug.Log("[MainMenuUI] Quit requested in Unity Editor.");
#else
            Application.Quit();
#endif
        }

        public void ToggleLanguageQuick()
        {
            PlayClick();
            string next = string.Equals(LocalizationService.CurrentLanguage, LocalizationService.DefaultLanguage, StringComparison.Ordinal)
                ? LocalizationService.EnglishLanguage
                : LocalizationService.DefaultLanguage;
            SettingsManager.SetLanguage(next, saveToPrefs: true);
            RefreshQuickLanguageLabel();
        }

        public void BindReferences(
            GameObject contentRoot,
            CanvasGroup contentGroup,
            SettingsMenuUI settings,
            GameObject confirmRoot,
            UnityEngine.UI.Button continueBtn,
            UnityEngine.UI.Button newGameBtn,
            UnityEngine.UI.Button settingsBtn,
            UnityEngine.UI.Button quitBtn,
            UnityEngine.UI.Button confirmYesBtn,
            UnityEngine.UI.Button confirmCancelBtn,
            TMP_Text versionLbl,
            UnityEngine.UI.Button langBtn,
            TMP_Text langLbl)
        {
            menuContentRoot = contentRoot;
            menuCanvasGroup = contentGroup;
            settingsMenuUI = settings;
            newGameConfirmRoot = confirmRoot;
            continueButton = continueBtn;
            newGameButton = newGameBtn;
            settingsButton = settingsBtn;
            quitButton = quitBtn;
            confirmNewGameYesButton = confirmYesBtn;
            confirmNewGameCancelButton = confirmCancelBtn;
            versionText = versionLbl;
            quickLanguageButton = langBtn;
            quickLanguageLabel = langLbl;

            WireListeners();
            ConfigureAutomaticNavigation();
        }

        private void WireListeners()
        {
            if (continueButton != null)
            {
                continueButton.onClick.RemoveListener(OnContinueClicked);
                continueButton.onClick.AddListener(OnContinueClicked);
            }

            if (newGameButton != null)
            {
                newGameButton.onClick.RemoveListener(OnNewGameClicked);
                newGameButton.onClick.AddListener(OnNewGameClicked);
            }

            if (settingsButton != null)
            {
                settingsButton.onClick.RemoveListener(OpenSettings);
                settingsButton.onClick.AddListener(OpenSettings);
            }

            if (quitButton != null)
            {
                quitButton.onClick.RemoveListener(OnQuitClicked);
                quitButton.onClick.AddListener(OnQuitClicked);
            }

            if (confirmNewGameYesButton != null)
            {
                confirmNewGameYesButton.onClick.RemoveListener(ConfirmNewGameOverwrite);
                confirmNewGameYesButton.onClick.AddListener(ConfirmNewGameOverwrite);
            }

            if (confirmNewGameCancelButton != null)
            {
                confirmNewGameCancelButton.onClick.RemoveListener(CancelNewGameConfirmation);
                confirmNewGameCancelButton.onClick.AddListener(CancelNewGameConfirmation);
            }

            if (quickLanguageButton != null)
            {
                quickLanguageButton.onClick.RemoveListener(ToggleLanguageQuick);
                quickLanguageButton.onClick.AddListener(ToggleLanguageQuick);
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

        private void ShowNewGameConfirmation()
        {
            _confirmOpenedFrame = Time.frameCount;
            SetMenuInteractable(false);
            newGameConfirmRoot.SetActive(true);

            if (EventSystem.current != null && confirmNewGameCancelButton != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
                EventSystem.current.SetSelectedGameObject(confirmNewGameCancelButton.gameObject);
            }
        }

        private void StartNewGameConfirmed()
        {
            CheckpointSaveProbe.TryDeleteCheckpoint(_customSaveFilePath);
            _hasValidCheckpoint = false;
            _cachedCheckpoint = default;
            LoadTargetScene(string.IsNullOrWhiteSpace(newGameSceneName)
                ? CheckpointSaveProbe.DefaultStartSceneName
                : newGameSceneName);
        }

        private void LoadTargetScene(string sceneName)
        {
            if (SceneLoadOverride != null)
            {
                SceneLoadOverride.Invoke(sceneName);
                return;
            }

            string resolvedScene = sceneName;
            if (!Application.CanStreamedLevelBeLoaded(resolvedScene))
            {
                Debug.LogWarning($"[MainMenuUI] Scene '{resolvedScene}' is not in Build Settings; falling back to '{CheckpointSaveProbe.DefaultStartSceneName}'.");
                resolvedScene = CheckpointSaveProbe.DefaultStartSceneName;
                if (!Application.CanStreamedLevelBeLoaded(resolvedScene))
                {
                    Debug.LogError($"[MainMenuUI] Fallback scene '{resolvedScene}' is also not in Build Settings.");
                    return;
                }
            }

            Time.timeScale = 1f;
            SceneManager.LoadScene(resolvedScene, LoadSceneMode.Single);
        }

        private void HandleSettingsClosed()
        {
            SetMenuInteractable(true);
            RefreshLocalizedLabels();
            RefreshQuickLanguageLabel();

            if (EventSystem.current != null && settingsButton != null && settingsButton.IsActive())
            {
                EventSystem.current.SetSelectedGameObject(null);
                EventSystem.current.SetSelectedGameObject(settingsButton.gameObject);
            }
            else
            {
                SelectPrimaryButton();
            }
        }

        private void RefreshLocalizedLabels()
        {
            LocalizedTMPText[] labels = GetComponentsInChildren<LocalizedTMPText>(true);
            for (int i = 0; i < labels.Length; i++)
                labels[i].Refresh();
        }

        private void HandleLanguageChanged(string _)
        {
            RefreshQuickLanguageLabel();
        }

        private void RefreshQuickLanguageLabel()
        {
            if (quickLanguageLabel == null)
                return;

            bool isRu = string.Equals(LocalizationService.CurrentLanguage, LocalizationService.DefaultLanguage, StringComparison.Ordinal);
            quickLanguageLabel.text = isRu ? "RU" : "EN";
        }

        private void SetMenuInteractable(bool interactable)
        {
            if (menuCanvasGroup != null)
            {
                menuCanvasGroup.interactable = interactable;
                menuCanvasGroup.blocksRaycasts = interactable;
                menuCanvasGroup.alpha = interactable ? 1f : 0.25f;
            }
            else if (menuContentRoot != null && menuContentRoot != gameObject)
            {
                menuContentRoot.SetActive(interactable);
            }
        }

        private void SelectPrimaryButton()
        {
            if (EventSystem.current == null)
                return;

            UnityEngine.UI.Button target = (_hasValidCheckpoint && continueButton != null && continueButton.IsActive())
                ? continueButton
                : newGameButton;

            if (target != null && target.IsActive() && target.IsInteractable())
            {
                EventSystem.current.SetSelectedGameObject(null);
                EventSystem.current.SetSelectedGameObject(target.gameObject);
            }
        }

        private void PlayClick()
        {
            if (uiAudioSource != null && clickClip != null)
                uiAudioSource.PlayOneShot(clickClip);
        }
    }
}
