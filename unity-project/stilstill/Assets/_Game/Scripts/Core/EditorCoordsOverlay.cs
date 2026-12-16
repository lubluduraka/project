#if UNITY_EDITOR
using System.Globalization;
using MistAndEcho.Player;
using TMPro;
using UnityEditor;
using UnityEngine.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace MistAndEcho.Core
{
    /// <summary>
    /// Editor-only Play Mode overlay showing live player/camera coordinates and yaw in the top-right corner.
    /// Excluded from player builds via #if UNITY_EDITOR and spawns automatically without editing scenes.
    /// </summary>
    public sealed class EditorCoordsOverlay : MonoBehaviour
    {
        private const string PrefKey = "MistAndEcho.Debug.ShowCoordsOverlay";
        private const string MenuPath = "Tools/Mist & Echo/Debug/Show Coordinates Overlay (F3)";
        private const float ResolveIntervalSeconds = 0.5f;

        private Transform _target;
        private string _targetLabel = "Player";
        private float _nextResolveTime;

        private TextMeshProUGUI _label;
        private GameObject _panel;

        private static bool IsVisible
        {
            get => EditorPrefs.GetBool(PrefKey, true);
            set => EditorPrefs.SetBool(PrefKey, value);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            var host = new GameObject("EditorDebugOverlay", typeof(RectTransform), typeof(Canvas));
            DontDestroyOnLoad(host);
            var canvas = host.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 31000;

            // Both rows share the same pixel space. Inactive rows consume no space.
            var stack = host.AddComponent<VerticalLayoutGroup>();
            stack.childAlignment = TextAnchor.UpperRight;
            stack.padding = new RectOffset(0, 12, 12, 0);
            stack.spacing = 4f;
            stack.childControlWidth = stack.childControlHeight = false;
            stack.childForceExpandWidth = stack.childForceExpandHeight = false;

            host.AddComponent<FrameRateOverlay>();
            host.AddComponent<EditorCoordsOverlay>();
        }

        internal static TextMeshProUGUI AddRow(Transform parent, string name, Vector2 size, float fontSize)
        {
            var panel = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            panel.transform.SetParent(parent, false);
            panel.rectTransform.sizeDelta = size;
            panel.raycastTarget = false;
            var color = Palette.ShadowCool;
            color.a = 0.88f;
            panel.color = color;

            var label = new GameObject("Label", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            label.rectTransform.SetParent(panel.transform, false);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(8f, 0f);
            label.rectTransform.offsetMax = new Vector2(-8f, 0f);
            label.raycastTarget = false;
            label.fontSize = fontSize;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.color = Palette.HeroSecondary;
            panel.gameObject.SetActive(false);
            return label;
        }

        private void Awake()
        {
            _label = AddRow(transform, "Coordinates", new Vector2(270f, 44f), 13f);
            _label.alignment = TextAlignmentOptions.Left;
            _panel = _label.transform.parent.gameObject;
        }

        [MenuItem(MenuPath)]
        private static void ToggleMenu()
        {
            IsVisible = !IsVisible;
        }

        [MenuItem(MenuPath, true)]
        private static bool ValidateToggleMenu()
        {
            Menu.SetChecked(MenuPath, IsVisible);
            return true;
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            ResolveTarget();
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void Update()
        {
            bool visible = Application.isBatchMode ? _panel.activeSelf : IsVisible;
            if (Keyboard.current?.f3Key.wasPressedThisFrame == true)
            {
                visible = !visible;
                if (!Application.isBatchMode)
                    IsVisible = visible;
            }

            if (_panel.activeSelf != visible)
                _panel.SetActive(visible);
            if (!visible)
                return;

            if (_target == null && Time.unscaledTime >= _nextResolveTime)
            {
                _nextResolveTime = Time.unscaledTime + ResolveIntervalSeconds;
                ResolveTarget();
            }
            UpdateLabel();
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _target = null;
            _nextResolveTime = 0f;
            ResolveTarget();
        }

        private void ResolveTarget()
        {
            var mover = FindFirstObjectByType<ThirdPersonMover>();
            if (mover != null)
            {
                _target = mover.transform;
                _targetLabel = "Player";
                return;
            }

            var taggedPlayer = GameObject.FindWithTag("Player");
            if (taggedPlayer != null)
            {
                _target = taggedPlayer.transform;
                _targetLabel = "Player";
                return;
            }

            var mainCam = Camera.main;
            if (mainCam != null)
            {
                _target = mainCam.transform;
                _targetLabel = "Cam";
                return;
            }

            _target = null;
            _targetLabel = "None";
        }

        private void UpdateLabel()
        {
            string sceneName = SceneManager.GetActiveScene().name;
            string line1;
            string line2;

            if (_target != null)
            {
                Vector3 p = _target.position;
                float yaw = _target.eulerAngles.y;
                line1 = string.Format(
                    CultureInfo.InvariantCulture,
                    "{0}: X {1:F2}  Y {2:F2}  Z {3:F2}",
                    _targetLabel, p.x, p.y, p.z);
                line2 = string.Format(
                    CultureInfo.InvariantCulture,
                    "Yaw: {0:F0}°  |  {1}  [F3]",
                    yaw, sceneName);
            }
            else
            {
                line1 = "No target found";
                line2 = string.Format(
                    CultureInfo.InvariantCulture,
                    "{0}  [F3]",
                    sceneName);
            }

            _label.text = line1 + "\n" + line2;
        }
    }
}
#endif
