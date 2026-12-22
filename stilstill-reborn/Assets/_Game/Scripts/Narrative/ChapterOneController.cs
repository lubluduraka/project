using System.Collections;
using static MistAndEcho.Narrative.NotebookSpread;
using MistAndEcho.Core;
using MistAndEcho.Evidence;
using MistAndEcho.Interaction;
using MistAndEcho.Player;
using MistAndEcho.Puzzles;
using MistAndEcho.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace MistAndEcho.Narrative
{
    /// <summary>
    /// Orchestrates Chapter 1 ("Возвращение") progression, HUD, notebook (Lore_L01..L06),
    /// Q Echo unlock/visual feedback, Nora radio dialogue, title card, and F5/F9 save/load.
    /// </summary>
    public sealed class ChapterOneController : MonoBehaviour
    {
        [Header("Core References")]
        public ThirdPersonMover mover;
        public InteractionSensor sensor;
        public EvidenceInventory inventory;
        public MemoryFlashController echoController;
        public DialogueManager dialogueManager;
        public BoolEventChannelSO overlay;
        public NoteEventChannelSO onNoteRequested;
        public InteractionPromptEventChannelSO onPromptChanged;

        [Header("Chapter 1 Scene Links")]
        public TriggerZone forestPathTrigger;
        public TriggerZone houseEntryTrigger;
        public TriggerZone nurseryTrigger;
        public TriggerZone exitToSquareTrigger;
        public EchoCabinetPuzzle echoCabinet;
        public RadioInteractable radio;
        public EvidenceItemSO batteryItem;
        public LoreInspectable[] loreItems = new LoreInspectable[0];

        [Header("Visual Atmosphere")]
        public Color baseFogColor = new Color(0.66f, 0.67f, 0.69f);
        public float baseFogDensity = 0.017f;
        public Color echoFogColor = new Color(0.39f, 0.42f, 0.38f);
        public float echoFogDensity = 0.028f;

        [Header("Runtime State")]
        public GameStateManager state = new GameStateManager();
        public string currentObjective = "Прочитать письмо на остановке";

        private bool noteOpen;
        private NoteData currentNote;
        private bool notebookOpen;
        private bool qHintVisible;
        private bool titleCardActive;
        private float titleCardTimer;
        private string transientBanner;
        private float bannerTimer;
        private InteractionPromptState promptState = InteractionPromptState.Hidden;
        private NotebookReader reader;
        private NotebookView notebookView;
        private VeilFilm film;
        private CursorLockMode previousCursor;
        private bool cursorWasVisible;
        private AudioSource notebookAudio;
        private AudioClip paper, pencil;
        private bool hadDrawing, hadBattery;
        private int lastOverlayToggleFrame = -1;

        private GUIStyle promptStyle;
        private GUIStyle objectiveStyle;
        private GUIStyle panelStyle;
        private GUIStyle titleStyle;
        private GUIStyle bodyStyle;
        private GUIStyle subStyle;
        private Texture2D darkTex;
        private Texture2D tintTex;
        private Texture2D echoVignetteTex;

        public bool IsNoteOpen => noteOpen;
        public bool IsNotebookOpen => notebookOpen;
        public bool IsTitleCardActive => titleCardActive;

        private void Awake()
        {
            state ??= new GameStateManager();
            state.currentScene = SceneManager.GetActiveScene().name;
            if (echoController)
            {
                echoController.echoModeEnabled = true;
                echoController.cooldown = 0f;
                echoController.SetEchoUnlocked(state.HasStoryFlag("QUnlocked"));
            }
            RestoreIfAvailable();
            reader = new NotebookReader(new NotebookContent(state, inventory));
            reader.Turned += Rustle;
            hadDrawing = reader.Book.Drawing;
            hadBattery = reader.Book.Battery;
            if (Camera.main) film = Camera.main.GetComponent<VeilFilm>();
            notebookAudio = gameObject.AddComponent<AudioSource>();
            notebookAudio.playOnAwake = false;
            paper = Resources.Load<AudioClip>("Notebook/Paper");
            pencil = Resources.Load<AudioClip>("Notebook/Pencil");
        }

        private void OnEnable()
        {
            if (inventory) inventory.InventoryChanged += OnInventoryChanged;
            if (onNoteRequested) onNoteRequested.Raised += HandleNoteRequested;
            if (onPromptChanged) onPromptChanged.Raised += HandlePromptChanged;
            if (echoController) echoController.EchoBlendChanged += HandleEchoBlendChanged;
            if (forestPathTrigger) forestPathTrigger.Entered += HandleZoneEntered;
            if (houseEntryTrigger) houseEntryTrigger.Entered += HandleZoneEntered;
            if (nurseryTrigger) nurseryTrigger.Entered += HandleZoneEntered;
            if (exitToSquareTrigger) exitToSquareTrigger.Entered += HandleZoneEntered;
            if (echoCabinet) echoCabinet.CabinetOpened += HandleCabinetOpened;
            if (radio)
            {
                radio.RadioPowered += HandleRadioPowered;
                radio.MissingBatteryAttempted += HandleRadioMissingBattery;
            }
            if (loreItems != null)
            {
                foreach (var lore in loreItems)
                {
                    if (lore) lore.Inspected += HandleLoreInspected;
                }
            }
        }

        private void OnDisable()
        {
            if (notebookOpen) CloseNotebook();
            if (noteOpen) CloseNote();
            if (inventory) inventory.InventoryChanged -= OnInventoryChanged;
            if (onNoteRequested) onNoteRequested.Raised -= HandleNoteRequested;
            if (onPromptChanged) onPromptChanged.Raised -= HandlePromptChanged;
            if (echoController) echoController.EchoBlendChanged -= HandleEchoBlendChanged;
            if (forestPathTrigger) forestPathTrigger.Entered -= HandleZoneEntered;
            if (houseEntryTrigger) houseEntryTrigger.Entered -= HandleZoneEntered;
            if (nurseryTrigger) nurseryTrigger.Entered -= HandleZoneEntered;
            if (exitToSquareTrigger) exitToSquareTrigger.Entered -= HandleZoneEntered;
            if (echoCabinet) echoCabinet.CabinetOpened -= HandleCabinetOpened;
            if (radio)
            {
                radio.RadioPowered -= HandleRadioPowered;
                radio.MissingBatteryAttempted -= HandleRadioMissingBattery;
            }
            if (loreItems != null)
            {
                foreach (var lore in loreItems)
                {
                    if (lore) lore.Inspected -= HandleLoreInspected;
                }
            }
        }

        private void Start()
        {
            ApplyAtmosphere(0f);
            if (reader.Book.Calling)
            {
                StartCoroutine(PlayNoraRadioCall());
                return;
            }
            if (state.SetStoryFlag("IntroSeen"))
            {
                Mark(Arrival);
                dialogueManager?.ShowTransientSubtitle(
                    "Даниэль: «Три дня с того письма. Автобус ушёл... Знакомая дорога, но я не помню, кто его писал.»",
                    duration: 5.5f);
            }
        }

        private void Update()
        {
            if (bannerTimer > 0f)
                bannerTimer = Mathf.Max(0f, bannerTimer - Time.unscaledDeltaTime);

            if (titleCardActive)
            {
                titleCardTimer -= Time.unscaledDeltaTime;
                if (titleCardTimer <= 0f)
                    titleCardActive = false;
            }

            var kb = Keyboard.current;
            if (kb == null) return;

            if (noteOpen)
            {
                if (Time.frameCount != lastOverlayToggleFrame &&
                    (kb.escapeKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
                {
                    CloseNote();
                }
                return;
            }

            if (notebookOpen)
            {
                if (Time.frameCount == lastOverlayToggleFrame || !UIOverlayGate.IsTopOwner(overlay, this)) return;
                if (!reader.HandleKeys(kb, echoController ? echoController.inputMode : EchoInputMode.Hold)) CloseNotebook();
                else notebookView.HandleClick();
                return;
            }

            if (kb.tabKey.wasPressedThisFrame || kb.iKey.wasPressedThisFrame)
            {
                if (!titleCardActive && !reader.Book.Calling && !UIOverlayGate.IsLocked(overlay) &&
                    UIOverlayGate.GetLastReleaseFrame(overlay) != Time.frameCount && (!sensor || !sensor.IsApproaching))
                    OpenNotebook();
                return;
            }

            if (kb.f5Key.wasPressedThisFrame)
            {
                SaveCheckpoint();
                ShowBanner("Сохранено");
            }
            else if (kb.f9Key.wasPressedThisFrame)
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }

            // Optional toggle for hold vs toggle Q mode (T key)
            if (kb.tKey.wasPressedThisFrame && echoController != null && echoController.qUnlocked)
            {
                var nextMode = echoController.inputMode == EchoInputMode.Hold ? EchoInputMode.Toggle : EchoInputMode.Hold;
                echoController.SetEchoInputMode(nextMode);
                ShowBanner(nextMode == EchoInputMode.Hold ? "Режим Q: удержание" : "Режим Q: переключатель");
            }
        }

        private void HandleEchoBlendChanged(float blend) => ApplyAtmosphere(blend);

        private void ApplyAtmosphere(float echoBlend)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Color.Lerp(baseFogColor, echoFogColor, echoBlend);
            RenderSettings.fogDensity = Mathf.Lerp(baseFogDensity, echoFogDensity, echoBlend);
        }

        private void HandlePromptChanged(InteractionPromptState next) => promptState = next;

        private void HandleNoteRequested(NoteData note)
        {
            if (notebookOpen) CloseNotebook();
            currentNote = note;
            noteOpen = true;
            lastOverlayToggleFrame = Time.frameCount;
            UIOverlayGate.Acquire(overlay, this);

            if (!string.IsNullOrEmpty(note.NoteId) && note.NoteId.ToLowerInvariant().Contains("envelope"))
            {
                if (state.SetStoryFlag("LetterRead")) Mark(Letter);
                if (!state.HasStoryFlag("EnteredVillage"))
                    currentObjective = "Идти по дороге в посёлок Вейл";
            }
        }

        private void CloseNote()
        {
            noteOpen = false;
            lastOverlayToggleFrame = Time.frameCount;
            UIOverlayGate.Release(overlay, this);
        }

        private void OpenNotebook()
        {
            notebookOpen = true;
            bannerTimer = 0;
            lastOverlayToggleFrame = Time.frameCount;
            UIOverlayGate.Acquire(overlay, this);
            previousCursor = Cursor.lockState;
            cursorWasVisible = Cursor.visible;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (film) film.Reading = true;
            notebookView ??= new NotebookView(reader);
            reader.Open();
            Rustle();
        }

        private void CloseNotebook()
        {
            notebookOpen = false;
            if (mover) mover.SuppressHeldPageKeys();
            reader.ResetEcho();
            if (film) film.Reading = false;
            Cursor.lockState = previousCursor;
            Cursor.visible = cursorWasVisible;
            lastOverlayToggleFrame = Time.frameCount;
            UIOverlayGate.Release(overlay, this);
        }

        private void Rustle()
        {
            if (paper) notebookAudio.PlayOneShot(paper, .55f * SettingsManager.Current.sfxVolume);
        }

        private void Mark(NotebookSpread spread)
        {
            reader.Mark(spread);
            if (pencil) notebookAudio.PlayOneShot(pencil, .5f * SettingsManager.Current.sfxVolume);
            ShowBanner(spread <= Radio ? "Запись в дневнике" : "Вложено в блокнот");
        }

        private void OnInventoryChanged()
        {
            if (!hadDrawing && reader.Book.Drawing)
            {
                hadDrawing = true;
                Mark(Letter);
            }
            if (!hadBattery && reader.Book.Battery)
            {
                hadBattery = true;
                Mark(Radio);
            }
        }

        private void HandleLoreInspected(LoreInspectable lore)
        {
            if (!lore || string.IsNullOrWhiteSpace(lore.loreId)) return;
            if (!reader.Book.Calling) dialogueManager?.ShowTransientSubtitle(lore.body, speaker: lore.title, duration: 4.5f);
            if (!state.SetLoreFlag("Lore_" + lore.loreId)) return;
            Mark(lore.loreId switch
            {
                "L01" or "L02" => Marks,
                "L03" or "L06" => Kitchen,
                _ => Garden
            });
            if (lore.loreId == "L06") lore.gameObject.SetActive(false);
        }

        private void HandleZoneEntered(TriggerZone zone)
        {
            if (!zone) return;
            switch (zone.zoneId)
            {
                case "forest_path":
                    if (!state.SetStoryFlag("EnteredVillage")) break;
                    Mark(Arrival);
                    if (reader.Book.Calling) break;
                    if (!state.HasStoryFlag("EnteredHouse"))
                        currentObjective = "Найти родительский дом через площадь";
                    dialogueManager?.ShowTransientSubtitle(
                        "Даниэль: «Вейл не разрушен... просто пустой. Дом должен быть за площадью.»",
                        duration: 4.5f);
                    break;

                case "house_entry":
                    if (!state.SetStoryFlag("EnteredHouse")) break;
                    Mark(Home);
                    if (reader.Book.Calling) break;
                    if (!state.HasStoryFlag("QUnlocked"))
                        currentObjective = "Осмотреть дом и зайти в детскую";
                    dialogueManager?.ShowTransientSubtitle(
                        "Даниэль: «Всё на своих местах. Почему тогда на стене два детских рисунка?..»",
                        duration: 4.8f);
                    break;

                case "nursery":
                    if (state.SetStoryFlag("QUnlocked"))
                    {
                        Mark(Home);
                        if (echoController) echoController.SetEchoUnlocked(true);
                        qHintVisible = true;
                        currentObjective = "Удерживать Q в детской, чтобы проявить отголосок";
                        dialogueManager?.ShowTransientSubtitle(
                            "Слышен тихий стук деревянного ящика. Удерживайте [Q] возле пустой стены.",
                            duration: 5.2f);
                    }
                    break;

                case "exit_to_square":
                    if (reader.Book.Calling) state.SetStoryFlag("SquareDuringCall");
                    else if (reader.Book.RadioComplete) CompleteChapter();
                    break;
            }
        }

        private void CompleteChapter()
        {
            if (!state.SetStoryFlag("Chapter1Complete")) return;
            Mark(Radio);
            titleCardActive = true;
            titleCardTimer = 5.5f;
            currentObjective = "Глава II: дойти до старой почты";
            SaveCheckpoint();
        }

        private void HandleCabinetOpened()
        {
            if (state.SetStoryFlag("EchoCabinetOpened")) Mark(Home);
            state.Solve("Q1_EchoCabinet");
            qHintVisible = false;
            currentObjective = "Взять батарейку и включить рацию в гостиной";
            dialogueManager?.ShowTransientSubtitle(
                "Даниэль: «На обрывке рисунка имя... Элис? У меня была сестра?»",
                duration: 5.5f);
            SaveCheckpoint();
        }

        private void HandleRadioMissingBattery()
        {
            dialogueManager?.ShowTransientSubtitle(
                "Даниэль: «Старая рация отца. Без батарейки не включится — нужно поискать в детской.»",
                duration: 4.2f);
        }

        private void HandleRadioPowered()
        {
            state.SetStoryFlag("RadioPowered");
            state.Solve("Ch1_RadioPowered");
            state.SetStoryFlag("NoraStarted");
            currentObjective = "Послушать Нору";
            StartCoroutine(PlayNoraRadioCall());
        }

        private IEnumerator PlayNoraRadioCall()
        {
            dialogueManager?.ShowTransientSubtitle("Рация: [шипение помех...]", duration: 2.2f);
            yield return new WaitForSeconds(2.3f);
            dialogueManager?.ShowTransientSubtitle("Нора (по рации): «Ты всё-таки приехал, Даниэль.»", duration: 3.6f);
            yield return new WaitForSeconds(3.7f);
            dialogueManager?.ShowTransientSubtitle("Нора: «Я работаю на выезде. Письмо прошло через старую почту — там схема эвакуации.»", duration: 4.6f);
            yield return new WaitForSeconds(4.7f);
            dialogueManager?.ShowTransientSubtitle("Даниэль: «Кто такая Элис?»  Нора: «...Я не уверена. Найди почту.»", duration: 4.8f);
            yield return new WaitForSeconds(4.8f);
            state.SetStoryFlag("NoraFinished");
            if (state.HasStoryFlag("SquareDuringCall")) CompleteChapter();
            else
            {
                Mark(Radio);
                currentObjective = "Выйти на площадь (цель: Почта)";
                SaveCheckpoint();
            }
        }

        public void SaveCheckpoint()
        {
            state.currentScene = SceneManager.GetActiveScene().name;
            if (inventory) state.Capture(inventory);
            SaveSystem.Write(state);
        }

        private void RestoreIfAvailable()
        {
            var saved = SaveSystem.Read(SceneManager.GetActiveScene().name);
            if (saved == null) return;
            state = saved;
            if (inventory) inventory.ImportIds(saved.itemIds);
            if (echoController) echoController.SetEchoUnlocked(state.HasStoryFlag("QUnlocked"));
            var savedBook = new NotebookContent(state, inventory);
            if (state.HasStoryFlag("EchoCabinetOpened") && echoCabinet)
            {
                echoCabinet.RestoreOpenedState(savedBook.Battery, savedBook.Drawing);
            }
            if (state.HasStoryFlag("RadioPowered") && radio) radio.isPowered = true;
            if (savedBook.Found("L06"))
                foreach (var lore in loreItems)
                    if (lore && lore.loreId == "L06") lore.gameObject.SetActive(false);

            if (state.HasStoryFlag("Chapter1Complete"))
                currentObjective = "Глава II: дойти до старой почты";
            else if (savedBook.Calling)
                currentObjective = "Послушать Нору";
            else if (state.HasStoryFlag("RadioPowered"))
                currentObjective = "Выйти на площадь (цель: Почта)";
            else if (state.HasStoryFlag("EchoCabinetOpened"))
                currentObjective = "Взять батарейку и включить рацию в гостиной";
            else if (state.HasStoryFlag("QUnlocked"))
            {
                qHintVisible = true;
                currentObjective = "Удерживать Q в детской, чтобы проявить отголосок";
            }
            else if (state.HasStoryFlag("EnteredHouse"))
                currentObjective = "Осмотреть дом и зайти в детскую";
            else if (state.HasStoryFlag("EnteredVillage"))
                currentObjective = "Найти родительский дом через площадь";
        }

        private void ShowBanner(string text)
        {
            transientBanner = text;
            bannerTimer = 2.6f;
        }

        private void EnsureStyles()
        {
            if (darkTex == null)
            {
                darkTex = new Texture2D(1, 1);
                darkTex.SetPixel(0, 0, new Color(0.08f, 0.09f, 0.08f, 0.86f));
                darkTex.Apply();
            }
            if (tintTex == null)
            {
                tintTex = new Texture2D(1, 1);
                tintTex.SetPixel(0, 0, new Color(0.45f, 0.48f, 0.42f, 0.16f));
                tintTex.Apply();
            }
            if (echoVignetteTex == null)
            {
                echoVignetteTex = new Texture2D(1, 1);
                echoVignetteTex.SetPixel(0, 0, new Color(0.28f, 0.31f, 0.27f, 0.22f));
                echoVignetteTex.Apply();
            }

            objectiveStyle ??= new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                normal = { textColor = new Color(0.84f, 0.83f, 0.78f, 0.92f) }
            };
            promptStyle ??= new GUIStyle(GUI.skin.box)
            {
                fontSize = 16,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.92f, 0.91f, 0.85f), background = darkTex }
            };
            panelStyle ??= new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(22, 22, 18, 18),
                normal = { background = darkTex, textColor = new Color(0.9f, 0.89f, 0.84f) }
            };
            titleStyle ??= new GUIStyle(GUI.skin.label)
            {
                fontSize = 22,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.92f, 0.90f, 0.84f) }
            };
            bodyStyle ??= new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                wordWrap = true,
                normal = { textColor = new Color(0.86f, 0.85f, 0.80f) }
            };
            subStyle ??= new GUIStyle(GUI.skin.box)
            {
                fontSize = 15,
                wordWrap = true,
                alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(14, 14, 8, 8),
                normal = { background = darkTex, textColor = new Color(0.94f, 0.92f, 0.86f) }
            };
        }

        private void OnGUI()
        {
            if (Application.isBatchMode) return;
            if (notebookOpen)
            {
                notebookView.Draw();
                return;
            }
            EnsureStyles();

            // Subtle olive-grey VHS wash while Q is active
            if (echoController != null && echoController.EchoBlend > 0.01f)
            {
                Color prev = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, echoController.EchoBlend);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), echoVignetteTex);
                GUI.color = prev;
            }

            // Minimal top-left objective & Q indicator
            GUI.Label(new Rect(18, 14, 520, 26), currentObjective, objectiveStyle);
            string qStatus = (echoController != null && echoController.qUnlocked)
                ? (echoController.IsEchoActive ? "[Q] Отголосок АКТИВЕН" : "[Q] Отголосок  |  [Tab] Блокнот  |  [F5/F9] Сохр./Загр.")
                : "[WASD] Движение  |  [E] Осмотр  |  [Tab] Блокнот";
            GUI.Label(new Rect(18, 38, 600, 22), qStatus, objectiveStyle);

            if (qHintVisible && (echoController == null || !echoController.IsEchoActive))
            {
                GUI.Box(new Rect(Screen.width * 0.5f - 175, Screen.height * 0.72f, 350, 36),
                    "Удерживайте [Q], чтобы увидеть отголосок", promptStyle);
            }

            // Interaction prompt
            if (!noteOpen && !notebookOpen && promptState.IsVisible)
            {
                string label = $"[{promptState.KeyLabel}] {promptState.PromptText}";
                GUI.Box(new Rect(Screen.width * 0.5f - 180, Screen.height * 0.78f, 360, 36), label, promptStyle);
            }

            // Subtitles
            if (dialogueManager != null && dialogueManager.IsDialogueActive && !string.IsNullOrEmpty(dialogueManager.Text))
            {
                string full = string.IsNullOrEmpty(dialogueManager.Speaker)
                    ? dialogueManager.Text
                    : $"{dialogueManager.Speaker}: {dialogueManager.Text}";
                GUI.Box(new Rect(Screen.width * 0.5f - 320, Screen.height - 96, 640, 56), full, subStyle);
            }

            // Transient banner
            if (bannerTimer > 0f && !string.IsNullOrEmpty(transientBanner))
            {
                GUI.Box(new Rect(Screen.width - 310, 18, 290, 34), transientBanner, promptStyle);
            }

            // One-time Title Card
            if (titleCardActive)
            {
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), darkTex);
                GUI.Label(new Rect(0, Screen.height * 0.42f, Screen.width, 48), "ТАМ, ГДЕ НАС ЗАБЫЛИ", titleStyle);
                GUI.Label(new Rect(0, Screen.height * 0.49f, Screen.width, 28), "Глава I завершена — путь к старой почте открыт", new GUIStyle(bodyStyle) { alignment = TextAnchor.MiddleCenter });
            }

            // Note reader overlay
            if (noteOpen)
            {
                float w = Mathf.Min(640, Screen.width - 80);
                float h = Mathf.Min(360, Screen.height - 100);
                Rect r = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
                GUI.Box(r, GUIContent.none, panelStyle);
                GUILayout.BeginArea(new Rect(r.x + 24, r.y + 20, r.width - 48, r.height - 40));
                GUILayout.Label(currentNote.Title, titleStyle);
                GUILayout.Space(12);
                GUILayout.Label(currentNote.Body, bodyStyle);
                GUILayout.FlexibleSpace();
                if (!string.IsNullOrEmpty(currentNote.Footer))
                    GUILayout.Label(currentNote.Footer, objectiveStyle);
                GUILayout.Label("[E / Esc] Закрыть", objectiveStyle);
                GUILayout.EndArea();
            }
        }
    }
}
