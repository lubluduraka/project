using System;
using System.IO;
using MistAndEcho.Core;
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
    public sealed partial class MainMenuUI : MonoBehaviour
    {
        [Header("Scene Flow")]
        [SerializeField] private string newGameSceneName = CheckpointSaveProbe.DefaultStartSceneName;
        [SerializeField] private string versionString = "0.2.0 BETA";

        [Header("Panels")]
        [SerializeField] private GameObject menuContentRoot;
        [SerializeField] private CanvasGroup menuCanvasGroup;
        [SerializeField] private SettingsMenuUI settingsMenuUI;
        [SerializeField] private GameObject newGameConfirmRoot;
        [SerializeField] private UnityEngine.UI.RawImage backdropShade;
        private Texture2D _shade;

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
            _shade = CreateMenuShade(backdropShade);
            WireListeners();
            ConfigureAutomaticNavigation();

            if (newGameConfirmRoot != null)
                newGameConfirmRoot.SetActive(false);
        }

        // One small alpha ramp replaces the stepped stack of translucent panels.
        internal static Texture2D CreateMenuShade(UnityEngine.UI.RawImage backdrop)
        {
            if (backdrop == null)
                return null;

            const int width = 256;
            var texture = new Texture2D(width, 1, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            for (int i = 0; i < width; i++)
            {
                float t = Mathf.InverseLerp(0.18f, 1f, i / (width - 1f));
                texture.SetPixel(i, 0, new Color(1, 1, 1, Mathf.SmoothStep(1, 0, t)));
            }
            texture.Apply(false, true);
            backdrop.texture = texture;
            return texture;
        }

        private void OnDestroy()
        {
            if (_shade != null)
                Destroy(_shade);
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

            if (!IsConfirmDialogOpen && ArchiveInput()) return;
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
            // Only advertise scenes that SceneLoader can resume. SaveSystem owns validation
            // of the live slot, while path overrides are isolated checkpoint previews.
            _hasValidCheckpoint = CheckpointSaveProbe.TryReadValidCheckpoint(out _cachedCheckpoint, _customSaveFilePath)
                && _cachedCheckpoint.SceneName is SceneLoader.Shore or SceneLoader.House or SceneLoader.Tower
                && (!string.IsNullOrWhiteSpace(_customSaveFilePath) || SaveSystem.Read(_cachedCheckpoint.SceneName) != null);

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

            if (CheckpointFileExists() && newGameConfirmRoot != null)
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

        private bool CheckpointFileExists()
        {
            return File.Exists(string.IsNullOrWhiteSpace(_customSaveFilePath)
                ? CheckpointSaveProbe.GetDefaultSavePath() : _customSaveFilePath);
        }

        private void StartNewGameConfirmed()
        {
            if (SceneLoader.IsLoading) return;
            string start = string.IsNullOrWhiteSpace(newGameSceneName)
                ? CheckpointSaveProbe.DefaultStartSceneName
                : newGameSceneName;
            // Never replace a checkpoint if the active editor profile omits a required scene.
            if (SceneLoadOverride == null && start == SceneLoader.Shore &&
                (!Application.CanStreamedLevelBeLoaded(start) || !Application.CanStreamedLevelBeLoaded(SceneLoader.Introduction)))
            {
                Debug.LogError("New Game requires Prologue_Cabin and Zone_01_Shore in the active scene list.");
                SetMenuInteractable(true);
                SelectPrimaryButton();
                return;
            }
            if (!CheckpointSaveProbe.TryDeleteCheckpoint(_customSaveFilePath) && CheckpointFileExists())
            {
                SetMenuInteractable(true);
                SelectPrimaryButton();
                return;
            }
            _hasValidCheckpoint = false;
            _cachedCheckpoint = default;
            LoadTargetScene(start);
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

            // Also use the story loader when MainMenu was already open before Play.
            if (resolvedScene is SceneLoader.Shore or SceneLoader.House or SceneLoader.Tower)
            {
                SceneLoader.Request(resolvedScene);
                return;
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
                menuCanvasGroup.alpha = interactable ? 1f : 0f;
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
