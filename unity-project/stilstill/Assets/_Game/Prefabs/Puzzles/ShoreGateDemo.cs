using System.Collections;
using MistAndEcho.Core;
using MistAndEcho.Evidence;
using MistAndEcho.Interaction;
using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MistAndEcho.Shore
{
    // Local to Zone_01_Shore. No persistent quest state.
    public sealed class ShoreGateDemo : MonoBehaviour, IInteractable
    {
        public Transform leaf, spawn;
        public CharacterController player;
        public DialogueManager dialogue;
        public BoolEventChannelSO overlay;
        public Light echo;
        public Collider exit;
        public GameObject ending;
        public Button restart;
        public bool HasKey => player && player.TryGetComponent<EvidenceInventory>(out var inventory) &&
                              inventory.HasItem("Key_ShoreGate");
        public bool Open { get; private set; }
        public bool AfterPrologue { get; set; }
        bool finished;

        static string Text(string id) => LocalizationService.GetText("shore." + id);

        IEnumerator Start()
        {
            restart.onClick.AddListener(Restart);
            if (AfterPrologue) yield break;
            yield return new WaitForSeconds(1.25f);
            if (!UIOverlayGate.IsLocked(overlay))
                dialogue.ShowTransientSubtitle(Text("wake"), duration: 6);
        }

        void Update()
        {
            if (player.transform.position.y < -3) ReturnToShore();
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (finished && keyboard.enterKey.wasPressedThisFrame) Restart();
        }

        public void ReturnToShore()
        {
            player.enabled = false;
            player.transform.SetPositionAndRotation(spawn.position, spawn.rotation);
            player.enabled = true;
            player.Move(Vector3.down * .15f);
        }

        public IEnumerator Remember()
        {
            dialogue.ShowTransientSubtitle(Text("echo"), duration: 4, isMemoryWhisper: true);
            for (float t = 0; t < 3; t += Time.deltaTime)
            {
                echo.intensity = 12 * Mathf.Sin(Mathf.PI * t / 3);
                yield return null;
            }
            echo.intensity = 0;
        }

        public string GetPromptText() => Text("gate");
        public bool CanInteract() => !Open;

        public void Interact(PlayerContext context)
        {
            if (Open) return;
            if (!HasKey)
            {
                dialogue.ShowTransientSubtitle(Text("locked"), duration: 4);
                return;
            }
            Open = true;
            StartCoroutine(Swing());
        }

        IEnumerator Swing()
        {
            for (float t = 0; t < 1; t += Time.deltaTime / 1.4f)
            {
                leaf.localRotation = Quaternion.Euler(0, Mathf.SmoothStep(0, -96, t), 0);
                yield return null;
            }
            leaf.localRotation = Quaternion.Euler(0, -96, 0);
            exit.enabled = true;
        }

        public void Finish()
        {
            if (finished || !Open || !exit.enabled) return;
            finished = true;
            if (Application.CanStreamedLevelBeLoaded("Zone_02_House"))
            {
                SceneManager.LoadScene("Zone_02_House");
                return;
            }
            UIOverlayGate.Acquire(overlay, this);
            ending.SetActive(true);
            restart.Select();
        }

        void Restart()
        {
            if (!finished) return;
            finished = false;
            UIOverlayGate.Release(overlay, this);
            SceneManager.LoadScene(gameObject.scene.name);
        }

        void OnDisable() => UIOverlayGate.Release(overlay, this);
    }
}