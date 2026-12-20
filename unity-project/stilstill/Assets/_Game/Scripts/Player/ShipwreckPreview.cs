#if UNITY_EDITOR
using MistAndEcho.Core;
using MistAndEcho.Localization;
using MistAndEcho.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MistAndEcho.Shore
{
    // Use an empty, unsaved scene. Loading Shore would run the current QuestManager and write a slot.
    public sealed class ShipwreckPreview : MonoBehaviour
    {
        private const string Menu = "Tools/Mist & Echo/TASK-38/Play shipwreck ";
        private const string Reel = "Tools/Mist & Echo/Prologue/Play 38-40 ";
        private const string Root = "Assets/_Game/";
        private LocalizedStringTableSO previousStrings;
        private LocalizedTextureTableSO previousTextures;
        private string previousLanguage;

        [MenuItem(Menu + "RU", true)]
        [MenuItem(Menu + "EN", true)]
        [MenuItem(Reel + "RU", true)]
        [MenuItem(Reel + "EN", true)]
        private static bool CanShow() => Application.isPlaying && SceneManager.GetActiveScene().path == "" &&
            !FindAnyObjectByType<Camera>() && !FindAnyObjectByType<ShipwreckPreview>();

        [MenuItem(Menu + "RU")]
        private static void Russian() => Show("ru");

        [MenuItem(Menu + "EN")]
        private static void English() => Show("en");

        [MenuItem(Reel + "RU")]
        private static void AllRussian() => Show("ru", true);

        [MenuItem(Reel + "EN")]
        private static void AllEnglish() => Show("en", true);

        private static void Show(string language, bool continueToCabin = false)
        {
            if (!CanShow()) return;
            var preview = new GameObject(nameof(ShipwreckPreview)).AddComponent<ShipwreckPreview>();
            preview.Run(language, continueToCabin);
        }

        private void Run(string language, bool continueToCabin)
        {
            if (continueToCabin)
                EditorSceneManager.LoadSceneAsyncInPlayMode(CabinPreview.Location,
                    new LoadSceneParameters(LoadSceneMode.Additive));
            previousStrings = LocalizationService.ActiveStringTable;
            previousTextures = LocalizationService.ActiveTextureTable;
            previousLanguage = LocalizationService.CurrentLanguage;
            LocalizationService.RegisterTables(AssetDatabase.LoadAssetAtPath<LocalizedStringTableSO>(
                Root + "ScriptableObjects/Localization/LocalizationStrings.asset"), previousTextures);
            LocalizationService.SetLanguage(language, false);
            if (!FindAnyObjectByType<AudioListener>()) gameObject.AddComponent<AudioListener>();
            if (!EventSystem.current)
                new GameObject("Input", typeof(EventSystem), typeof(InputSystemUIInputModule)).transform.SetParent(transform);

            var canvas = new GameObject("Pause", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.transform.SetParent(transform, false);
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.GetComponent<Canvas>().sortingOrder = 500;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = .5f;
            var menu = Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                Root + "Prefabs/UI/PF_PauseMenuUI.prefab"), canvas.transform).GetComponent<PauseMenuController>();
            menu.RestartZoneButton.gameObject.SetActive(false);
            menu.MainMenuButton.gameObject.SetActive(false);
            menu.QuitButton.gameObject.SetActive(false);

            var sequence = Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                Root + "Prefabs/Props/PF_PrologueShipwreck.prefab"), transform).GetComponent<PrologueShipwreckSequence>();
            var progress = new GameStateManager { currentScene = SceneLoader.Shore };
            sequence.RescuedInMemory += () =>
            {
                if (continueToCabin) EnterCabin(progress, LocalizationService.CurrentLanguage);
                else Destroy(gameObject);
            };
            if (!sequence.TryBegin(progress, restored: false)) Destroy(gameObject);
        }

        private void EnterCabin(GameStateManager progress, string language)
        {
            // Replace the camera under the fade, in the same frame as the rescue.
            foreach (Transform child in transform) child.gameObject.SetActive(false);
            var listener = GetComponent<AudioListener>();
            if (listener) listener.enabled = false;
            var location = SceneManager.GetSceneByPath(CabinPreview.Location);
            if (!location.isLoaded) throw new System.InvalidOperationException("Prologue cabin didn't load during the wreck");
            SceneManager.SetActiveScene(location);
            var cabin = location.GetRootGameObjects()[0].GetComponent<CabinPreview>();
            RestoreLanguage();
            cabin.gameObject.SetActive(true);
            cabin.Build(progress, language);
            cabin.enabled = true;
            Destroy(gameObject);
        }

        bool restored;
        private void OnDestroy() => RestoreLanguage();

        private void RestoreLanguage()
        {
            if (restored) return;
            restored = true;
            LocalizationService.RegisterTables(previousStrings, previousTextures);
            LocalizationService.SetLanguage(previousLanguage, false);
        }
    }
}
#endif
