using System.Collections;
using MistAndEcho.Interaction;
using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using MistAndEcho.Player;
using MistAndEcho.Rendering;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using MistAndEcho.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace MistAndEcho.Core
{
    public sealed class EndingManager : MonoBehaviour, IInteractable
    {
        public QuestManager quests;
        public EndingAtmosphereController sky;
        public Volume volume;
        public Light beacon, flame;
        public Renderer tower;
        public Material darkGlass;
        public GameObject papers, lighter, choices, credits;
        public ParticleSystem sparks;
        public Button accept, burn, menu, replayChoice;
        public TMP_Text title, epilogue;
        public Transform view;
        public AudioSource piano;
        private bool deciding;
        private bool chosen;
        private int choiceOpenedFrame = -1;

        private void Awake()
        {
            accept.onClick.AddListener(() => Choose(true));
            burn.onClick.AddListener(() => Choose(false));
            menu.onClick.AddListener(() => SceneLoader.Request("MainMenu"));
            EnsureReplayChoiceButton();
            if (replayChoice != null)
                replayChoice.onClick.AddListener(ReplayChoice);
        }

        private void Update()
        {
            if (!deciding || chosen || Time.frameCount == choiceOpenedFrame)
                return;

            var keys = Keyboard.current;
            var pad = Gamepad.current;
            if ((keys != null && keys.escapeKey.wasPressedThisFrame) ||
                (pad != null && pad.buttonEast.wasPressedThisFrame))
                CancelChoice();
        }

        public string GetPromptText() => LocalizationService.GetText("pier.prompt");

        public bool CanInteract() => !deciding && quests.ActiveStep &&
            quests.ActiveStep.stepId == "tower.choice" && quests.pocket.HasItem("ColdLighter") &&
            quests.pocket.HasItem("BurnedLetter_Combined") && quests.pocket.HasItem("Photo_Ashwick_Full");

        public void Interact(PlayerContext context)
        {
            if (!CanInteract() || !UIOverlayGate.Acquire(quests.overlay, this)) return;
            deciding = true;
            choiceOpenedFrame = Time.frameCount;
            choices.SetActive(true);
            accept.Select();
        }

        public void CancelChoice()
        {
            if (!deciding || chosen) return;
            deciding = false;
            if (choices) choices.SetActive(false);
            if (quests) UIOverlayGate.Release(quests.overlay, this);
        }

        public void ReplayChoice()
        {
            if (quests) UIOverlayGate.Release(quests.overlay, this);
            SceneLoader.Request(SceneLoader.Tower);
        }

        private void Choose(bool truth)
        {
            if (!deciding || chosen) return;
            chosen = true;
            choices.SetActive(false);
            StartCoroutine(Play(truth));
        }

        private IEnumerator Play(bool truth)
        {
            const float duration = 6;
            var camera = Camera.main;
            camera.GetComponent<CinemachineBrain>().enabled = false;
            var origin = camera.transform.position;
            var rotation = camera.transform.rotation;
            var mover = quests.pocket.GetComponent<ThirdPersonMover>();
            var animator = mover.GetComponentInChildren<Animator>();
            animator.SetTrigger("Interact");
            sky.SetAtmosphereMood(truth ? AtmosphereMood.EndingARedemption : AtmosphereMood.EndingBEscape, duration);
            if (truth)
            {
                piano.volume = SettingsManager.Current.musicVolume;
                piano.Play();
            }
            else lighter.SetActive(true);
            float initialLight = beacon.intensity;
            if (!volume.profile.TryGet<Vignette>(out var vignette))
                vignette = volume.profile.Add<Vignette>(true);
            var edge = vignette.intensity.value;
            bool walked = false;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                float blend = Mathf.SmoothStep(0, 1, t / duration);
                float pan = Mathf.SmoothStep(0, 1, t / 1.85f);
                camera.transform.SetPositionAndRotation(Vector3.Lerp(origin, view.position, pan),
                    Quaternion.Slerp(rotation, view.rotation, pan));
                if (t > .55f && !walked && !papers.activeSelf)
                {
                    papers.SetActive(true);
                    if (!truth) sparks.Play();
                }
                if (!truth)
                {
                    flame.intensity = 13 * Mathf.Clamp01(1 - Mathf.Abs(t - 1.5f) / 1.2f);
                    beacon.intensity = initialLight * (1 - blend);
                    vignette.intensity.Override(Mathf.Lerp(edge, .62f, blend));
                    if (t > 1.45f)
                        papers.transform.localScale = Vector3.one * Mathf.Clamp01((2.6f - t) / 1.15f);
                    if (!walked && t > 2.6f)
                    {
                        walked = true;
                        papers.SetActive(false);
                        lighter.SetActive(false);
                        var materials = tower.sharedMaterials;
                        for (int i = 0; i < materials.Length; ++i)
                            if (materials[i].name.Contains("AccentWarm")) materials[i] = darkGlass;
                        tower.sharedMaterials = materials;
                        mover.SetSprintHeld(false);
                        mover.SetInputPaused(false);
                        Vector3 direction = (new Vector3(0, 5, 63) - mover.transform.position).normalized;
                        mover.SetMoveInput(new Vector2(Vector3.Dot(direction, camera.transform.right),
                            Vector3.Dot(direction, Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized)) * .62f);
                    }
                }
                yield return null;
            }
            mover.SetInputPaused(true);
            mover.ClearExternalMoveInput();
            mover.ClearExternalSprint();
            var id = truth ? "ending.a" : "ending.b";
            title.text = LocalizationService.GetText(id);
            epilogue.text = LocalizationService.GetText(id + ".text");
            UpdateReplayChoiceLabel();
            credits.SetActive(true);
            menu.Select();
        }

        private void EnsureReplayChoiceButton()
        {
            if (replayChoice != null || menu == null || menu.transform.parent == null)
                return;

            GameObject clone = Instantiate(menu.gameObject, menu.transform.parent);
            clone.name = "ReplayChoice";
            replayChoice = clone.GetComponent<Button>();
            foreach (var loc in clone.GetComponentsInChildren<LocalizedTMPText>(true))
                Destroy(loc);

            if (menu.TryGetComponent(out RectTransform menuRect) && clone.TryGetComponent(out RectTransform replayRect))
            {
                float y = menuRect.anchoredPosition.y;
                float h = menuRect.sizeDelta.y;
                float halfW = 250f;
                menuRect.sizeDelta = new Vector2(halfW, h);
                menuRect.anchoredPosition = new Vector2(135f, y);
                replayRect.sizeDelta = new Vector2(halfW, h);
                replayRect.anchoredPosition = new Vector2(-135f, y);
            }

            UpdateReplayChoiceLabel();
        }

        private void UpdateReplayChoiceLabel()
        {
            if (replayChoice == null)
                return;

            TMP_Text label = replayChoice.GetComponentInChildren<TMP_Text>(true);
            if (label == null)
                return;

            bool isRu = string.Equals(LocalizationService.CurrentLanguage, LocalizationService.DefaultLanguage, System.StringComparison.Ordinal);
            label.text = LocalizationService.GetText("ending.replay_choice", isRu ? "Переиграть выбор" : "Replay Choice");
        }

        private void OnDisable()
        {
            if (quests) UIOverlayGate.Release(quests.overlay, this);
        }
    }
}

