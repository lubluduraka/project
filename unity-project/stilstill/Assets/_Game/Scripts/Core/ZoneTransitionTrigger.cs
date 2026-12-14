using MistAndEcho.Narrative;
using MistAndEcho.Shore;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MistAndEcho.Core
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class ZoneTransitionTrigger : MonoBehaviour
    {
        // The original shore scene already overrides this serialized prefab field.
        public ShoreGateDemo gate;
        public string targetScene = SceneLoader.House;
        public QuestManager quests;
        private bool demo;

        private void OnTriggerStay(Collider other)
        {
            if (SceneLoader.IsLoading || demo) return;
            if (gate)
            {
                if (other != gate.player || !gate.Open || !gate.exit.enabled) return;
                // In an additive preview the host owns its scene. Keep the standalone demo local.
                if (gameObject.scene != SceneManager.GetActiveScene())
                {
                    demo = true;
                    UIOverlayGate.Acquire(gate.overlay, this);
                    gate.ending.SetActive(true);
                    gate.restart.onClick.AddListener(RestartPreview);
                    gate.restart.Select();
                    return;
                }
                if (!Application.CanStreamedLevelBeLoaded(targetScene))
                {
                    gate.Finish();
                    return;
                }
            }
            else if (!quests || !quests.CanLeave(other)) return;
            SceneLoader.Request(targetScene, true);
        }

        private void RestartPreview()
        {
            UIOverlayGate.Release(gate.overlay, this);
            string path = gameObject.scene.path;
            var unload = SceneManager.UnloadSceneAsync(gameObject.scene);
            if (unload != null)
                unload.completed += _ => SceneManager.LoadSceneAsync(path, LoadSceneMode.Additive);
        }

        private void OnDisable()
        {
            if (demo && gate) UIOverlayGate.Release(gate.overlay, this);
        }
    }
}
