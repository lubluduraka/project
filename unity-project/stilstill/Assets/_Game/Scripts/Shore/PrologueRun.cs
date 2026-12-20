using System.Collections;
using MistAndEcho.Core;
using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using MistAndEcho.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace MistAndEcho.Shore
{
    // Lives on the scene's quest owner. Only a new game or our own checkpoint enters here.
    public sealed class PrologueRun : MonoBehaviour
    {
        const string Step = "shore.prologue";
        GameStateManager state;
        QuestManager owner;
        PrologueShipwreckSequence wreck;
        AudioListener ears;
        bool entering;

        public static bool ShouldEnter(GameStateManager previous, bool fromMenu) => previous == null
            ? fromMenu : previous.questStepId == Step && !previous.Solved(StoryFactIds.TitleShown);

        public void Begin(QuestManager quests, GameStateManager progress, GameObject prefab)
        {
            owner = quests;
            state = progress;
            state.currentScene = SceneLoader.Shore;
            state.questStepId = Step;
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                if (root == gameObject || root.GetComponent<EventSystem>() ||
                    root.GetComponentInChildren<PauseMenuController>(true)) continue;
                root.SetActive(false);
            }
            var pause = FindAnyObjectByType<PauseMenuController>();
            if (pause) pause.SceneLoadOverride = target => SceneLoader.Request(target == "Prologue_Cabin" ? SceneLoader.Shore : target);
            state.ProgressChanged += Save;
            Save();
            if (state.Solved(StoryFactIds.Rescued)) StartCoroutine(EnterCabin());
            else StartCoroutine(BelowDeck(prefab));
        }

        IEnumerator BelowDeck(GameObject prefab)
        {
            ears = gameObject.AddComponent<AudioListener>();
            wreck = Instantiate(prefab)
                .GetComponent<PrologueShipwreckSequence>();
            wreck.RescuedInMemory += OnRescued;
            while (SceneLoader.IsLoading || UIOverlayGate.IsLocked(owner.overlay)) yield return null;
            if (!wreck.TryBegin(state,false)) throw new System.InvalidOperationException("Invalid shipwreck checkpoint");
        }

        void OnRescued()
        {
            if (wreck.Knocks > 0) state.Solve(StoryFactIds.KnockMarks);
            StartCoroutine(EnterCabin());
        }

        IEnumerator EnterCabin()
        {
            if (entering) yield break;
            entering = true;
            if (wreck) Destroy(wreck.gameObject);
            yield return SceneManager.LoadSceneAsync(CabinPreview.Location, LoadSceneMode.Additive);
            var room = SceneManager.GetSceneByPath(CabinPreview.Location);
            if (!room.isLoaded || !SceneManager.SetActiveScene(room)) yield break;
            if (ears) ears.enabled = false;
            var cabin = FindAnyObjectByType<CabinPreview>();
            cabin.EnterStory(state,owner.overlay);
        }

        void Save() => SaveSystem.Write(state);
        void OnDestroy()
        {
            if (state != null) state.ProgressChanged -= Save;
            if (wreck) wreck.RescuedInMemory -= OnRescued;
        }
    }
}
