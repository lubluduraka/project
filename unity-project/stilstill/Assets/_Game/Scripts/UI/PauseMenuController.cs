using System;
using MistAndEcho.Core;
using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace MistAndEcho.UI
{
    /// <summary>
    /// Gameplay pause menu coordinated safely with <see cref="UIOverlayGate"/>.
    /// Runs after narrative/inventory/puzzle overlays so Escape closes the topmost overlay first
    /// and only opens Pause on a subsequent press when the overlay stack is empty.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public sealed class PauseMenuController : MonoBehaviour
    {
        public const string DefaultMainMenuSceneName = "MainMenu";

        [Header("Event Channels")]
        [SerializeField] private BoolEventChannelSO onUIOverlayToggled;

        [Header("Scene Flow")]
        [SerializeField] private string mainMenuSceneName = DefaultMainMenuSceneName;

        [Header("Panels")]
        [SerializeField] private GameObject pauseOverlayRoot;
        [SerializeField] private CanvasGroup pauseCanvasGroup;
        [SerializeField] private GameObject pauseCardRoot;
        [SerializeField] private UnityEngine.UI.RawImage backdropShade;
        private Texture2D _shade;
        [SerializeField] private SettingsMenuUI settingsMenuUI;
        [SerializeField] private GameObject mainMenuConfirmRoot;

        [Header("Pause Buttons")]
        [SerializeField] private UnityEngine.UI.Button resumeButton;
        [SerializeField] private UnityEngine.UI.Button settingsButton;
        [SerializeField] private UnityEngine.UI.Button restartZoneButton;
        [SerializeField] private UnityEngine.UI.Button mainMenuButton;
        [SerializeField] private UnityEngine.UI.Button quitButton;

        [Header("Main Menu Confirmation")]
        [SerializeField] private UnityEngine.UI.Button confirmMainMenuYesButton;
        [SerializeField] private UnityEngine.UI.Button confirmMainMenuCancelButton;

        [Header("Audio Hook (Optional)")]
        [SerializeField] private AudioSource uiAudioSource;
        [SerializeField] private AudioClip openClip;
        [SerializeField] private AudioClip closeClip;

        private bool _isPaused;
        private bool _holdsOverlayLock;
        private float _savedTimeScale = 1f;
        private int _openedFrame = -1;
        private int _confirmOpenedFrame = -1;
        private bool _confirmingRestartZone;
        private string _customSaveFilePath;

        public event Action Paused;
        public event Action Resumed;

        public Action<string> SceneLoadOverride { get; set; }
        public bool LastQuitRequested { get; private set; }

        public bool IsPaused => _isPaused;
        public bool IsSettingsOpen => settingsMenuUI != null && settingsMenuUI.IsOpen;
        public bool IsMainMenuConfirmOpen => mainMenuConfirmRoot != null && mainMenuConfirmRoot.activeSelf;
        public bool IsConfirmingRestartZone => _confirmingRestartZone;

        public SettingsMenuUI SettingsPanel => settingsMenuUI;
        public UnityEngine.UI.Button ResumeButton => resumeButton;
        public UnityEngine.UI.Button SettingsButton => settingsButton;
        public UnityEngine.UI.Button RestartZoneButton => restartZoneButton;
        public UnityEngine.UI.Button MainMenuButton => mainMenuButton;
        public UnityEngine.UI.Button QuitButton => quitButton;
        public UnityEngine.UI.Button ConfirmMainMenuYesButton => confirmMainMenuYesButton;
        public UnityEngine.UI.Button ConfirmMainMenuCancelButton => confirmMainMenuCancelButton;

        private void Awake()
        {
            _shade = MainMenuUI.CreateMenuShade(backdropShade);
            if (pauseOverlayRoot == null)
                pauseOverlayRoot = gameObject;
            if (pauseCanvasGroup == null)
                pauseCanvasGroup = GetComponent<CanvasGroup>();

            WireListeners();
            ConfigureAutomaticNavigation();
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);

            ApplyClosedVisualStateImmediate();
        }

        private void OnEnable()
        {
            if (settingsMenuUI != null)
                settingsMenuUI.Closed += HandleSettingsClosed;
        }

        private void OnDisable()
        {
            if (settingsMenuUI != null)
                settingsMenuUI.Closed -= HandleSettingsClosed;

            if (_isPaused || _holdsOverlayLock)
                ResumeInternal(playSound: false, invokeEvent: false);
        }

        private void OnDestroy()
        {
            if (_shade != null)
                Destroy(_shade);
            if (_isPaused || _holdsOverlayLock)
                ResumeInternal(playSound: false, invokeEvent: false);
        }

        private void Update()
        {
            bool togglePressed = IsPauseTogglePressedThisFrame();
            bool backPressed = IsPauseBackPressedThisFrame();

            if (!_isPaused)
            {
                if (togglePressed)
                    TryOpenPause();
                return;
            }

            if (!togglePressed && !backPressed)
                return;

            if (Time.frameCount == _openedFrame)
                return;

            if (IsMainMenuConfirmOpen)
            {
                if (Time.frameCount != _confirmOpenedFrame)
                    CancelMainMenuConfirmation();
                return;
            }

            // If SettingsMenuUI is open, SettingsMenuUI handles Escape/Back itself.
            if (IsSettingsOpen)
                return;

            // Do not close Pause on the exact same frame SettingsMenuUI just closed via Escape/Back.
            if (settingsMenuUI != null && settingsMenuUI.LastClosedFrame == Time.frameCount)
                return;

            Resume();
        }

        public bool TryOpenPause()
        {
            if (_isPaused)
                return false;

            // Never open Pause if another UI overlay is active or just closed on this same frame.
            if (UIOverlayGate.IsLocked(onUIOverlayToggled))
                return false;

            if (UIOverlayGate.GetLastReleaseFrame(onUIOverlayToggled) == Time.frameCount)
                return false;

            if (settingsMenuUI != null && settingsMenuUI.LastClosedFrame == Time.frameCount)
                return false;

            if (onUIOverlayToggled != null && !_holdsOverlayLock)
            {
                if (!UIOverlayGate.Acquire(onUIOverlayToggled, this))
                    return false;
                _holdsOverlayLock = true;
            }

            _savedTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;

            _isPaused = true;
            _openedFrame = Time.frameCount;

            if (!Application.isBatchMode)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            SetOverlayVisible(true);
            if (pauseCardRoot != null)
                pauseCardRoot.SetActive(true);
            if (mainMenuConfirmRoot != null)
                mainMenuConfirmRoot.SetActive(false);

            RefreshLocalizedLabels();
            SelectResumeButton();
            PlayClip(openClip);
            Paused?.Invoke();
            return true;
        }

        public void Resume()
        {
            if (!_isPaused)
                return;

            ResumeInternal(playSound: true, invokeEvent: true);
        }

        public void OpenSettings()
        {
            if (!_isPaused || settingsMenuUI == null)
                return;

            if (mainMenuConfirmRoot != null)
                mainMenuConfirmRoot.SetActive(false);
            if (pauseCardRoot != null)
                pauseCardRoot.SetActive(false);

            settingsMenuUI.Open();
        }

        public void RequestRestartZone()
        {
            if (!_isPaused)
                return;

            if (mainMenuConfirmRoot != null)
            {
                _confirmingRestartZone = true;
                OpenConfirmDialog(
                    "pause.confirm_restart.title", "Перезапустить зону?", "Restart current zone?",
                    "pause.confirm_restart.body", "Несохранённый прогресс в текущей зоне будет сброшен.", "Unsaved progress in the current zone will be reset.");
                return;
            }

            RestartZoneOrLoadCheckpoint();
        }

        public void RestartZoneOrLoadCheckpoint()
        {
            string activeScene = SceneManager.GetActiveScene().name;
            string targetScene = activeScene;
            if (CheckpointSaveProbe.TryReadValidCheckpoint(out CheckpointSaveProbe.CheckpointInfo info, _customSaveFilePath) &&
                info.IsValid &&
                string.Equals(info.SceneName, activeScene, StringComparison.Ordinal))
            {
                targetScene = info.SceneName;
            }

            _confirmingRestartZone = false;
            ResumeInternal(playSound: false, invokeEvent: false);
            LoadTargetScene(targetScene);
        }

        public void RequestReturnToMainMenu()
        {
            if (!_isPaused)
                return;

            if (mainMenuConfirmRoot != null)
            {
                _confirmingRestartZone = false;
                OpenConfirmDialog(
                    "pause.confirm_menu.title", "Выйти в главное меню?", "Return to Main Menu?",
                    "pause.confirm_menu.body", "Несохранённый прогресс в текущей зоне может быть потерян.", "Unsaved progress in the current zone may be lost.");
                return;
            }

            ConfirmReturnToMainMenu();
        }

        private void ConfirmPendingDialog()
        {
            if (_confirmingRestartZone)
            {
                RestartZoneOrLoadCheckpoint();
                return;
            }

            ConfirmReturnToMainMenu();
        }

        private void OpenConfirmDialog(string titleKey, string titleRu, string titleEn, string bodyKey, string bodyRu, string bodyEn)
        {
            _confirmOpenedFrame = Time.frameCount;
            if (pauseCardRoot != null)
                pauseCardRoot.SetActive(false);

            bool isRu = string.Equals(LocalizationService.CurrentLanguage, LocalizationService.DefaultLanguage, StringComparison.Ordinal);
            LocalizedTMPText[] localized = mainMenuConfirmRoot.GetComponentsInChildren<LocalizedTMPText>(true);
            for (int i = 0; i < localized.Length; i++)
            {
                if (localized[i].name == "Title")
                    localized[i].SetKey(titleKey, isRu ? titleRu : titleEn);
                else if (localized[i].name == "Body")
                    localized[i].SetKey(bodyKey, isRu ? bodyRu : bodyEn);
            }

            mainMenuConfirmRoot.SetActive(true);

            if (EventSystem.current != null && confirmMainMenuCancelButton != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
                EventSystem.current.SetSelectedGameObject(confirmMainMenuCancelButton.gameObject);
            }
        }

        public void ConfirmReturnToMainMenu()
        {
            ResumeInternal(playSound: false, invokeEvent: false);
            string target = string.IsNullOrWhiteSpace(mainMenuSceneName) ? DefaultMainMenuSceneName : mainMenuSceneName;
            LoadTargetScene(target);
        }

        public void CancelMainMenuConfirmation()
        {
            bool wasRestartConfirm = _confirmingRestartZone;
            _confirmingRestartZone = false;
            if (mainMenuConfirmRoot != null)
                mainMenuConfirmRoot.SetActive(false);
            if (pauseCardRoot != null)
                pauseCardRoot.SetActive(true);

            UnityEngine.UI.Button restoreBtn = wasRestartConfirm && restartZoneButton != null ? restartZoneButton : mainMenuButton;
            if (EventSystem.current != null && restoreBtn != null && restoreBtn.IsActive())
            {
                EventSystem.current.SetSelectedGameObject(null);
                EventSystem.current.SetSelectedGameObject(restoreBtn.gameObject);
            }
            else
            {
                SelectResumeButton();
            }
        }

        public void QuitGame()
        {
            LastQuitRequested = true;
#if UNITY_EDITOR
            Debug.Log("[PauseMenuController] Quit requested in Unity Editor.");
#else
            ResumeInternal(playSound: false, invokeEvent: false);
            Application.Quit();
#endif
        }

        public void Configure(BoolEventChannelSO overlayChannel, string mainMenuScene = DefaultMainMenuSceneName)
        {
            onUIOverlayToggled = overlayChannel;
            mainMenuSceneName = string.IsNullOrWhiteSpace(mainMenuScene) ? DefaultMainMenuSceneName : mainMenuScene;
        }

        public void SetSaveFilePathOverride(string customPath)
        {
            _customSaveFilePath = customPath;
        }

        public void BindReferences(
            BoolEventChannelSO overlayChannel,
            GameObject overlayRoot,
            CanvasGroup group,
            GameObject cardRoot,
            SettingsMenuUI settings,
            GameObject confirmRoot,
            UnityEngine.UI.Button resumeBtn,
            UnityEngine.UI.Button settingsBtn,
            UnityEngine.UI.Button restartBtn,
            UnityEngine.UI.Button mainMenuBtn,
            UnityEngine.UI.Button quitBtn,
            UnityEngine.UI.Button confirmYesBtn,
            UnityEngine.UI.Button confirmCancelBtn)
        {
            if (settingsMenuUI != null && Application.isPlaying && isActiveAndEnabled)
                settingsMenuUI.Closed -= HandleSettingsClosed;

            onUIOverlayToggled = overlayChannel;
            pauseOverlayRoot = overlayRoot;
            pauseCanvasGroup = group;
            pauseCardRoot = cardRoot;
            settingsMenuUI = settings;
            mainMenuConfirmRoot = confirmRoot;
            resumeButton = resumeBtn;
            settingsButton = settingsBtn;
            restartZoneButton = restartBtn;
            mainMenuButton = mainMenuBtn;
            quitButton = quitBtn;
            confirmMainMenuYesButton = confirmYesBtn;
            confirmMainMenuCancelButton = confirmCancelBtn;

            if (settingsMenuUI != null && Application.isPlaying && isActiveAndEnabled)
                settingsMenuUI.Closed += HandleSettingsClosed;

            WireListeners();
            ConfigureAutomaticNavigation();
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);

            ApplyClosedVisualStateImmediate();
        }

        private void ResumeInternal(bool playSound, bool invokeEvent)
        {
            bool wasPaused = _isPaused;
            _isPaused = false;

            if (settingsMenuUI != null && settingsMenuUI.IsOpen)
                settingsMenuUI.Close();

            if (mainMenuConfirmRoot != null)
                mainMenuConfirmRoot.SetActive(false);

            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);

            ApplyClosedVisualStateImmediate();

            Time.timeScale = _savedTimeScale > 0f ? _savedTimeScale : 1f;

            if (_holdsOverlayLock)
            {
                _holdsOverlayLock = false;
                UIOverlayGate.Release(onUIOverlayToggled, this);
            }

            if (playSound && wasPaused)
                PlayClip(closeClip);

            if (invokeEvent && wasPaused)
                Resumed?.Invoke();
        }

        private void HandleSettingsClosed()
        {
            if (!_isPaused)
                return;

            if (pauseCardRoot != null)
                pauseCardRoot.SetActive(true);

            RefreshLocalizedLabels();

            if (EventSystem.current != null && settingsButton != null && settingsButton.IsActive())
            {
                EventSystem.current.SetSelectedGameObject(null);
                EventSystem.current.SetSelectedGameObject(settingsButton.gameObject);
            }
            else
            {
                SelectResumeButton();
            }
        }

        private bool IsPauseTogglePressedThisFrame()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                return true;

            Gamepad gamepad = Gamepad.current;
            if (gamepad != null && gamepad.startButton.wasPressedThisFrame)
                return true;

            return false;
        }

        private bool IsPauseBackPressedThisFrame()
        {
            Gamepad gamepad = Gamepad.current;
            return gamepad != null && gamepad.buttonEast.wasPressedThisFrame;
        }

        private void RefreshLocalizedLabels()
        {
            LocalizedTMPText[] labels = GetComponentsInChildren<LocalizedTMPText>(true);
            for (int i = 0; i < labels.Length; i++)
                labels[i].Refresh();
        }

        private void WireListeners()
        {
            if (resumeButton != null)
            {
                resumeButton.onClick.RemoveListener(Resume);
                resumeButton.onClick.AddListener(Resume);
            }

            if (settingsButton != null)
            {
                settingsButton.onClick.RemoveListener(OpenSettings);
                settingsButton.onClick.AddListener(OpenSettings);
            }

            if (restartZoneButton != null)
            {
                restartZoneButton.onClick.RemoveListener(RestartZoneOrLoadCheckpoint);
                restartZoneButton.onClick.RemoveListener(RequestRestartZone);
                restartZoneButton.onClick.AddListener(RequestRestartZone);
            }

            if (mainMenuButton != null)
            {
                mainMenuButton.onClick.RemoveListener(RequestReturnToMainMenu);
                mainMenuButton.onClick.AddListener(RequestReturnToMainMenu);
            }

            if (quitButton != null)
            {
                quitButton.onClick.RemoveListener(QuitGame);
                quitButton.onClick.AddListener(QuitGame);
            }

            if (confirmMainMenuYesButton != null)
            {
                confirmMainMenuYesButton.onClick.RemoveListener(ConfirmReturnToMainMenu);
                confirmMainMenuYesButton.onClick.RemoveListener(ConfirmPendingDialog);
                confirmMainMenuYesButton.onClick.AddListener(ConfirmPendingDialog);
            }

            if (confirmMainMenuCancelButton != null)
            {
                confirmMainMenuCancelButton.onClick.RemoveListener(CancelMainMenuConfirmation);
                confirmMainMenuCancelButton.onClick.AddListener(CancelMainMenuConfirmation);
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

        private void ApplyClosedVisualStateImmediate()
        {
            SetOverlayVisible(false);
            if (mainMenuConfirmRoot != null)
                mainMenuConfirmRoot.SetActive(false);
        }

        private void SetOverlayVisible(bool visible)
        {
            if (visible && pauseCanvasGroup != null)
            {
                pauseCanvasGroup.alpha = 1f;
                pauseCanvasGroup.interactable = true;
                pauseCanvasGroup.blocksRaycasts = true;
            }

            if (pauseOverlayRoot != null && pauseOverlayRoot != gameObject)
                pauseOverlayRoot.SetActive(visible);

            if (!visible && pauseCanvasGroup != null)
            {
                pauseCanvasGroup.alpha = 0f;
                pauseCanvasGroup.interactable = false;
                pauseCanvasGroup.blocksRaycasts = false;
            }
        }

        private void SelectResumeButton()
        {
            if (EventSystem.current != null && resumeButton != null && resumeButton.IsActive() && resumeButton.IsInteractable())
            {
                EventSystem.current.SetSelectedGameObject(null);
                EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);
            }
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
                string activeName = SceneManager.GetActiveScene().name;
                Debug.LogWarning($"[PauseMenuController] Scene '{resolvedScene}' is not in Build Settings; falling back to '{activeName}'.");
                resolvedScene = activeName;
                if (!Application.CanStreamedLevelBeLoaded(resolvedScene))
                {
                    Debug.LogError($"[PauseMenuController] Fallback scene '{resolvedScene}' is also not in Build Settings.");
                    return;
                }
            }

            Time.timeScale = 1f;
            SceneManager.LoadScene(resolvedScene, LoadSceneMode.Single);
        }

        private void PlayClip(AudioClip clip)
        {
            if (uiAudioSource != null && clip != null)
                uiAudioSource.PlayOneShot(clip);
        }
    }
}
