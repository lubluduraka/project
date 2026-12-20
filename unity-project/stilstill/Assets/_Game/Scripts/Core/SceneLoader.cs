using System.Collections;
using MistAndEcho.Narrative;
using MistAndEcho.Localization;
using MistAndEcho.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MistAndEcho.Core
{
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class SceneLoader : MonoBehaviour
    {
        public const string Shore = "Zone_01_Shore", House = "Zone_02_House", Tower = "Zone_03_Tower";
        internal const string Introduction = "Prologue_Cabin";
        private static SceneLoader instance;
        private CanvasGroup curtain;
        private QuestManager quests;
        private GameStateManager transfer;
        public static bool IsLoading { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap()
        {
            IsLoading = false;
            if (!instance)
            {
                instance = new GameObject(nameof(SceneLoader)).AddComponent<SceneLoader>();
                DontDestroyOnLoad(instance.gameObject);
                instance.CreateCurtain();
            }
            SceneManager.sceneLoaded -= Bind;
            SceneManager.sceneLoaded += Bind;
        }

        // Play from an open scene may report an editor-specific sceneLoaded mode.
        // Bind the initial story scene once, without treating later additive loads as travel.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void BindInitialStory()
        {
            var scene = SceneManager.GetActiveScene();
            if (instance && !instance.quests && scene.name is Shore or House or Tower)
                Bind(scene, LoadSceneMode.Single);
        }

        private void OnDestroy()
        {
            if (instance != this) return;
            SceneManager.sceneLoaded -= Bind;
            instance = null;
            IsLoading = false;
        }

        static void Bind(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            if (scene.name == "Bootstrap")
            {
                Request("MainMenu");
                return;
            }
            instance.quests = null;
            if (scene.name is not (Shore or House or Tower)) return;
            var pause = FindAnyObjectByType<PauseMenuController>();
            if (pause) pause.SceneLoadOverride = target => Request(target);
            var manager = FindAnyObjectByType<QuestManager>();
            if (!manager) return;
            instance.quests = manager;
            var state = instance.transfer ?? SaveSystem.Read(scene.name);
            instance.transfer = null;
            // The shore bootstrap reloads preferences in Awake. Preserve the active menu language.
            if (instance.menuLanguage != null) LocalizationService.SetLanguage(instance.menuLanguage, false);
            manager.Begin(state, instance.menuLanguage != null);
        }

        public static bool Request(string target, bool carryProgress = false)
        {
            if (!instance || IsLoading) return false;
            if (target is not (Shore or House or Tower or "MainMenu") ||
                !Application.CanStreamedLevelBeLoaded(target)) return false;
            instance.StartCoroutine(instance.ChangeScene(target, carryProgress));
            return true;
        }

        private string menuLanguage;

        private IEnumerator ChangeScene(string target, bool carryProgress)
        {
            IsLoading = true;
            menuLanguage = target == Shore && SceneManager.GetActiveScene().name == "MainMenu"
                ? LocalizationService.CurrentLanguage : null;
            Time.timeScale = 1;
            var overlay = quests ? quests.overlay : null;
            UIOverlayGate.Acquire(overlay, this);
            curtain.blocksRaycasts = true;
            yield return Fade(0, 1);
            if (carryProgress && quests) transfer = quests.State;
            AsyncOperation load = null;
            try
            {
                load = SceneManager.LoadSceneAsync(target);
            }
            catch (System.Exception error)
            {
                Debug.LogWarning($"Cannot load {target}: {error.Message}");
            }
            if (load != null) yield return load;
            menuLanguage = null;
            transfer = null;
            UIOverlayGate.Release(overlay, this);
            yield return Fade(1, 0);
            curtain.blocksRaycasts = false;
            IsLoading = false;
        }

        private void CreateCurtain()
        {
            var canvas = new GameObject("Mist", typeof(Canvas), typeof(GraphicRaycaster)).GetComponent<Canvas>();
            canvas.transform.SetParent(transform, false);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30000;
            curtain = canvas.gameObject.AddComponent<CanvasGroup>();
            curtain.alpha = 0;
            curtain.blocksRaycasts = false;
            var image = new GameObject("Fade", typeof(Image)).GetComponent<Image>();
            image.rectTransform.SetParent(canvas.transform, false);
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            image.rectTransform.sizeDelta = Vector2.zero;
            image.color = Palette.ShadowCool;
        }

        private IEnumerator Fade(float from, float to)
        {
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .48f)
            {
                curtain.alpha = Mathf.SmoothStep(from, to, t);
                yield return null;
            }
            curtain.alpha = to;
        }
    }
}
