#if UNITY_EDITOR
using System.Globalization;
using MistAndEcho.Player;
using UnityEditor;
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

        private static EditorCoordsOverlay _instance;

        private Transform _target;
        private string _targetLabel = "Player";
        private float _nextResolveTime;

        private Texture2D _bgTex;
        private GUIStyle _boxStyle;
        private GUIStyle _textStyle;

        private static bool IsVisible
        {
            get => EditorPrefs.GetBool(PrefKey, true);
            set => EditorPrefs.SetBool(PrefKey, value);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (Application.isBatchMode || _instance != null)
                return;

            var host = new GameObject(nameof(EditorCoordsOverlay))
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            DontDestroyOnLoad(host);
            _instance = host.AddComponent<EditorCoordsOverlay>();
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

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (_instance == this)
                _instance = null;

            if (_bgTex != null)
            {
                Destroy(_bgTex);
                _bgTex = null;
            }
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f3Key.wasPressedThisFrame)
                IsVisible = !IsVisible;

            if (!IsVisible)
                return;

            if (_target == null && Time.unscaledTime >= _nextResolveTime)
            {
                _nextResolveTime = Time.unscaledTime + ResolveIntervalSeconds;
                ResolveTarget();
            }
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

        private void EnsureStyles()
        {
            if (_bgTex == null)
            {
                _bgTex = new Texture2D(1, 1, TextureFormat.RGBA32, false)
                {
                    hideFlags = HideFlags.HideAndDontSave
                };
                _bgTex.SetPixel(0, 0, new Color(0.06f, 0.08f, 0.11f, 0.78f));
                _bgTex.Apply();
            }

            if (_boxStyle == null)
            {
                _boxStyle = new GUIStyle(GUI.skin.box)
                {
                    padding = new RectOffset(10, 10, 6, 6)
                };
                _boxStyle.normal.background = _bgTex;
            }

            if (_textStyle == null)
            {
                _textStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 12,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.UpperLeft,
                    wordWrap = false
                };
                _textStyle.normal.textColor = new Color(0.92f, 0.96f, 1f, 1f);
            }
        }

        private void OnGUI()
        {
            if (!IsVisible)
                return;

            EnsureStyles();

            const float width = 270f;
            const float height = 44f;
            var rect = new Rect(Screen.width - width - 12f, 12f, width, height);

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

            GUI.Box(rect, GUIContent.none, _boxStyle);
            var textRect = new Rect(rect.x + 8f, rect.y + 4f, rect.width - 16f, rect.height - 8f);
            GUI.Label(textRect, line1 + "\n" + line2, _textStyle);
        }
    }
}
#endif
