using System;
using MistAndEcho.Narrative;
using MistAndEcho.Player;
using MistAndEcho.Puzzles;
using MistAndEcho.Shore;
using MistAndEcho.UI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MistAndEcho.Core
{
    /// <summary>
    /// TASK-14: Zone exit trigger placed beyond the locked gate/door.
    /// Remains disabled until unlocked (via <see cref="unlockSource"/>'s <c>onUnlocked</c> or <see cref="Unlock"/>),
    /// deduplicates multi-collider player entries, hands a single transition request to <see cref="SceneLoader"/>,
    /// releases its lock on failure so the player can retry, and displays a single localized
    /// <see cref="DemoCompleteUI"/> when the target scene is not in the build.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class ZoneTransitionTrigger : MonoBehaviour
    {
        // Preserved serialized fields for existing Zone_01_Shore / Zone_02_House bindings.
        public ShoreGateDemo gate;
        public string targetScene = SceneLoader.House;
        public QuestManager quests;

        [Header("TASK-14 Exit & Demo Fallback")]
        [SerializeField] private KeyLockInteractable unlockSource;
        [SerializeField] private bool startLocked = true;
        [SerializeField] private BoolEventChannelSO overlayChannel;
        [SerializeField] private DemoCompleteUI demoCompletePrefab;
        [SerializeField] private string playerTag = "Player";

        private BoxCollider _triggerCollider;
        private DemoCompleteUI _demoPanelInstance;
        private bool _transitionPending;
        private float _retryAvailableAt;
        private bool demo;

        public Func<string, bool, bool> TransitionRequestOverride { get; set; }
        public Func<string, bool> CanLoadSceneOverride { get; set; }
        public Action RestartOverride { get; set; }

        public int TransitionAttemptCount { get; private set; }
        public bool IsTransitionPending => _transitionPending;
        public bool IsDemoScreenOpen => demo || (_demoPanelInstance != null && _demoPanelInstance.IsOpen);
        public DemoCompleteUI ActiveDemoPanel => _demoPanelInstance;

        private void Awake()
        {
            _triggerCollider = GetComponent<BoxCollider>();
            if (_triggerCollider != null)
                _triggerCollider.isTrigger = true;

            if (gate == null && quests == null && startLocked && _triggerCollider != null)
            {
                bool alreadyUnlocked = unlockSource != null && unlockSource.IsUnlocked;
                _triggerCollider.enabled = alreadyUnlocked;
            }
        }

        private void OnEnable()
        {
            if (unlockSource != null)
            {
                unlockSource.onUnlocked.RemoveListener(Unlock);
                unlockSource.onUnlocked.AddListener(Unlock);
                if (unlockSource.IsUnlocked && _triggerCollider != null)
                    _triggerCollider.enabled = true;
            }
        }

        private void OnDisable()
        {
            if (unlockSource != null)
                unlockSource.onUnlocked.RemoveListener(Unlock);

            _transitionPending = false;
            _retryAvailableAt = 0f;
            if (demo && gate)
                UIOverlayGate.Release(gate.overlay, this);
        }

        public void Configure(
            string destinationScene,
            KeyLockInteractable lockSource = null,
            BoolEventChannelSO overlay = null,
            DemoCompleteUI demoPrefab = null,
            bool lockedAtStart = true)
        {
            if (unlockSource != null)
                unlockSource.onUnlocked.RemoveListener(Unlock);

            if (!string.IsNullOrEmpty(destinationScene))
                targetScene = destinationScene;

            unlockSource = lockSource;
            overlayChannel = overlay;
            if (demoPrefab != null)
                demoCompletePrefab = demoPrefab;
            startLocked = lockedAtStart;

            if (_triggerCollider == null)
                _triggerCollider = GetComponent<BoxCollider>();

            if (_triggerCollider != null)
            {
                _triggerCollider.isTrigger = true;
                bool unlocked = !startLocked || (unlockSource != null && unlockSource.IsUnlocked);
                _triggerCollider.enabled = unlocked;
            }

            if (isActiveAndEnabled && unlockSource != null)
                unlockSource.onUnlocked.AddListener(Unlock);
        }

        public void Unlock()
        {
            if (_triggerCollider == null)
                _triggerCollider = GetComponent<BoxCollider>();

            if (_triggerCollider != null)
                _triggerCollider.enabled = true;
        }

        public void SetExitEnabled(bool enabledState)
        {
            if (_triggerCollider == null)
                _triggerCollider = GetComponent<BoxCollider>();

            if (_triggerCollider != null)
                _triggerCollider.enabled = enabledState;
        }

        private void LateUpdate()
        {
            if (!quests || gate || !_triggerCollider.enabled || targetScene != SceneLoader.Tower)
                return;

            var player = quests.PlayerController;
            if (!player || !player.enabled || Time.timeScale <= 0) return;

            // A controller can cross the entire trigger between physics steps.
            // Keep the approach edge fixed and cover the road up to the trees.
            const float recoveryDistance = 4f;
            var road = new Bounds(_triggerCollider.center, _triggerCollider.size);
            road.max += Vector3.forward * recoveryDistance;
            if (road.Contains(transform.InverseTransformPoint(player.bounds.center)))
                TryHandleTrigger(player);
        }

        private void OnTriggerEnter(Collider other)
        {
            TryHandleTrigger(other);
        }

        private void OnTriggerStay(Collider other)
        {
            TryHandleTrigger(other);
        }

        private void OnTriggerExit(Collider other)
        {
            if (IsPlayerCollider(other))
                _retryAvailableAt = 0f;
        }

        private void TryHandleTrigger(Collider other)
        {
            if (other == null || SceneLoader.IsLoading || _transitionPending || IsDemoScreenOpen)
                return;

            if (Time.unscaledTime < _retryAvailableAt)
                return;

            // Legacy ShoreGateDemo branch (Zone_01_Shore).
            if (gate != null)
            {
                if (other != gate.player || !gate.Open || !gate.exit.enabled)
                    return;

                if (gameObject.scene != SceneManager.GetActiveScene())
                {
                    demo = true;
                    UIOverlayGate.Acquire(gate.overlay, this);
                    gate.ending.SetActive(true);
                    gate.restart.onClick.AddListener(RestartPreview);
                    gate.restart.Select();
                    return;
                }

                if (!CanLoadDestination(targetScene))
                {
                    gate.Finish();
                    return;
                }
            }
            else if (quests != null)
            {
                // Zone_02_House QuestManager exit branch.
                if (!quests.CanLeave(other))
                    return;
            }
            else
            {
                // Standalone TASK-14 exit trigger branch.
                if (_triggerCollider == null || !_triggerCollider.enabled)
                    return;

                if (!IsPlayerCollider(other))
                    return;

                if (unlockSource != null && !unlockSource.IsUnlocked)
                    return;
            }

            _transitionPending = true;
            TransitionAttemptCount++;

            if (!CanLoadDestination(targetScene))
            {
                ShowDemoCompleteScreen();
                return;
            }

            bool accepted = TransitionRequestOverride != null
                ? TransitionRequestOverride(targetScene, true)
                : SceneLoader.Request(targetScene, true);

            if (!accepted)
            {
                _transitionPending = false;
                _retryAvailableAt = Time.unscaledTime + 0.25f;
            }
        }

        private bool CanLoadDestination(string sceneName)
        {
            if (CanLoadSceneOverride != null)
                return CanLoadSceneOverride(sceneName);

            return !string.IsNullOrEmpty(sceneName) && Application.CanStreamedLevelBeLoaded(sceneName);
        }

        private bool IsPlayerCollider(Collider other)
        {
            if (!string.IsNullOrEmpty(playerTag) && other.CompareTag(playerTag))
                return true;

            if (other.GetComponentInParent<ThirdPersonMover>() != null)
                return true;

            var cc = other.GetComponentInParent<CharacterController>();
            return cc != null && (string.IsNullOrEmpty(playerTag) || cc.CompareTag(playerTag));
        }

        private void ShowDemoCompleteScreen()
        {
            if (_demoPanelInstance == null)
            {
                if (demoCompletePrefab != null)
                    _demoPanelInstance = Instantiate(demoCompletePrefab);
                else
                    _demoPanelInstance = FindAnyObjectByType<DemoCompleteUI>();

                if (_demoPanelInstance == null)
                    _demoPanelInstance = CreateFallbackDemoPanel();
            }

            _demoPanelInstance.Show(
                overlayChannel,
                RestartOverride,
                onClosed: () =>
                {
                    _transitionPending = false;
                    // Do not reopen on the next physics tick while the player stands in the exit.
                    // OnTriggerExit rearms this trigger for a later visit.
                    _retryAvailableAt = float.PositiveInfinity;
                });
        }

        private DemoCompleteUI CreateFallbackDemoPanel()
        {
            var canvasGo = new GameObject("DemoCompleteUI_RuntimeFallback",
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup), typeof(DemoCompleteUI));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 550;

            var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(canvasGo.transform, false);
            panel.GetComponent<Image>().color = Palette.ShadowCool;

            var title = CreateFallbackLabel(panel.transform, "Title", 32f);
            var subtitle = CreateFallbackLabel(panel.transform, "Subtitle", 18f);
            var body = CreateFallbackLabel(panel.transform, "Body", 20f);
            var hint = CreateFallbackLabel(panel.transform, "Hint", 15f);

            var btnGo = new GameObject("RestartButton", typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.transform.SetParent(panel.transform, false);
            var btn = btnGo.GetComponent<Button>();
            var btnLabel = CreateFallbackLabel(btnGo.transform, "Label", 20f);

            var ui = canvasGo.GetComponent<DemoCompleteUI>();
            ui.Configure(canvasGo.GetComponent<CanvasGroup>(), panel, title, subtitle, body, hint, btn, btnLabel, overlayChannel);
            return ui;
        }

        private static TMP_Text CreateFallbackLabel(Transform parent, string name, float fontSize)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.fontSize = fontSize;
            return tmp;
        }

        private void RestartPreview()
        {
            UIOverlayGate.Release(gate.overlay, this);
            string path = gameObject.scene.path;
            var unload = SceneManager.UnloadSceneAsync(gameObject.scene);
            if (unload != null)
                unload.completed += _ => SceneManager.LoadSceneAsync(path, LoadSceneMode.Additive);
        }
    }
}
