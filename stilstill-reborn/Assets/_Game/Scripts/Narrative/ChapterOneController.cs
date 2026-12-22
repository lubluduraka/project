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
        public ReadableNoteInteractable envelope;
        public EchoObject photoEcho, measureEcho;
        public Transform departingBus;
        public Vector3[] busPath;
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
        private ChapterOneSound sound;
        private float dusk;
        private float busDist;
        private float busSpeed;
        private float wheelAngle;
        private float hornCooldown;
        private AudioSource busHorn;
        private Transform[] busWheels;
        private Material sky, busRimMat, busHubMat;
        private Light sun;
        private float daylight;
        private bool Inside => mover.transform.position.z is > 44.35f and < 54.6f && mover.transform.position.x is > 0 and < 12;
        public bool IsCalling => state.HasStoryFlag("NoraStarted") && !state.HasStoryFlag("NoraFinished");
        private bool NeedsDrawer => state.HasStoryFlag("QUnlocked") && !state.HasStoryFlag("EchoCabinetOpened");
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
        private float inspectionStarted;
        private bool inspectingLetter;
        private Texture2D envelopeArt, letterArt;
        private GUIStyle titleStyle;
        private GUIStyle bodyStyle;
        private GUIStyle subStyle;
        private Texture2D darkTex;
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
            sound = gameObject.AddComponent<ChapterOneSound>();
            sound.Setup(echoCabinet.echoObject.transform, System.Array.Find(loreItems, l => l.loreId == "L05").transform);
            RestoreIfAvailable();
            reader = new NotebookReader(new NotebookContent(state, inventory));
            reader.Turned += Rustle;
            HideBenchEnvelope();
            hadDrawing = reader.Book.Drawing;
            hadBattery = reader.Book.Battery;
            SetReturnEchoes(state.HasStoryFlag("EchoCabinetOpened"));
            if (hadDrawing) state.SetStoryFlag("AliceNameKnown");
            if (state.HasStoryFlag("Chapter1Complete")) state.SetStoryFlag("Chapter2Active");
            UpdateObjective();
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
            sun = GameObject.Find("Overcast Sun").GetComponent<Light>();
            daylight = sun.intensity;
            sky = GameObject.Find("SkyDome").GetComponent<Renderer>().material;
            dusk = reader.Book.RadioComplete ? 1 : 0;
            ApplyAtmosphere(0f);
            bool arriving = state.SetStoryFlag("IntroSeen");
            departingBus.gameObject.SetActive(arriving);
            if (reader.Book.Calling) StartCoroutine(PlayNoraRadioCall());
            else if (arriving)
            {
                SetupBus();
                PositionBus(0f);
                sound.Cue("Bus");
                Say("JournalStart", "Опять этот конверт… Почему мне так знаком этот почерк?");
            }
        }

        private void OnDestroy()
        {
            notebookView?.Dispose();
            foreach (var instance in stopDrawRanges) Destroy(instance);
            if (sky) Destroy(sky);
            if (busRimMat) Destroy(busRimMat);
            if (busHubMat) Destroy(busHubMat);
        }

        private static Vector3 ReverseBusPoint(float z)
        {
            float t1 = Mathf.Clamp01((z + 151f) / 41f);
            float bend = t1 * t1 * (3f - 2f * t1);
            // Smooth hill climb from z=-168 up to crest z=-183 (y=5.0), then dip behind crest to hide cleanly
            float tUp = Mathf.Clamp01((-168f - z) / 15f);
            float hillUp = tUp * tUp * (3f - 2f * tUp);
            float tDown = Mathf.Clamp01((-183f - z) / 13f);
            float hillDown = tDown * tDown * (3f - 2f * tDown);
            float y = 3.25f * bend + 5f * hillUp - 2.8f * hillDown - 0.02f;
            return new Vector3(13f * bend + 1.45f, y, z);
        }

        private void SetupBus()
        {
            if (!departingBus.GetComponent<BoxCollider>())
            {
                var box = departingBus.gameObject.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, 1.55f, 0f);
                box.size = new Vector3(2.32f, 2.8f, 7.35f);
            }
            if (!departingBus.GetComponent<Rigidbody>())
            {
                var rb = departingBus.gameObject.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                rb.useGravity = false;
            }
            busHorn = departingBus.gameObject.AddComponent<AudioSource>();
            busHorn.playOnAwake = false;
            busHorn.spatialBlend = 1f;
            busHorn.rolloffMode = AudioRolloffMode.Linear;
            busHorn.minDistance = 5f;
            busHorn.maxDistance = 48f;
            busHorn.clip = Resources.Load<AudioClip>("Chapter01/Horn");

            var wheelPrefab = Resources.Load<GameObject>("Chapter01/BusWheel");
            if (wheelPrefab)
            {
                var bodyRenderer = departingBus.GetComponentInChildren<MeshRenderer>();
                var bodyMats = bodyRenderer ? bodyRenderer.sharedMaterials : System.Array.Empty<Material>();
                Material FindMat(string key) => System.Array.Find(bodyMats, m => m && m.name.Contains(key));
                var matTyre = FindMat("Crow");
                var matMetal = FindMat("Metal");
                if (matMetal)
                {
                    busRimMat = new Material(matMetal) { color = new Color(0.62f, 0.64f, 0.66f) };
                    busRimMat.SetFloat("_Sheen", 0.58f);
                    busRimMat.SetFloat("_Relief", 0.004f);
                    busHubMat = new Material(matMetal) { color = new Color(0.24f, 0.25f, 0.27f) };
                    busHubMat.SetFloat("_Sheen", 0.42f);
                    busHubMat.SetFloat("_Relief", 0.004f);
                }

                var positions = new Vector3[]
                {
                    new(-1.09f, 0.475f,  2.27f),
                    new( 1.09f, 0.475f,  2.27f),
                    new(-1.09f, 0.475f, -2.27f),
                    new( 1.09f, 0.475f, -2.27f),
                };
                busWheels = new Transform[positions.Length];
                for (int i = 0; i < positions.Length; i++)
                {
                    var pivot = new GameObject($"BusWheel_{i}").transform;
                    pivot.SetParent(departingBus, false);
                    pivot.localPosition = positions[i];
                    var visual = Instantiate(wheelPrefab, pivot);
                    visual.transform.localPosition = Vector3.zero;
                    visual.transform.localRotation = positions[i].x < 0f ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
                    var r = visual.GetComponentInChildren<MeshRenderer>();
                    if (r)
                    {
                        var mats = r.sharedMaterials;
                        for (int m = 0; m < mats.Length; m++)
                        {
                            string mn = mats[m] ? mats[m].name : "";
                            if (mn.Contains("Tyre") && matTyre) mats[m] = matTyre;
                            else if (mn.Contains("Trim") && busRimMat) mats[m] = busRimMat;
                            else if (mn.Contains("Dark") && busHubMat) mats[m] = busHubMat;
                        }
                        r.sharedMaterials = mats;
                    }
                    busWheels[i] = pivot;
                }
            }
        }

        private void PositionBus(float dist)
        {
            const float startZ = -143f;
            float z = startZ - dist;
            Vector3 pos = ReverseBusPoint(z);
            Vector3 ahead = ReverseBusPoint(z - 0.6f);
            departingBus.position = pos;
            departingBus.rotation = Quaternion.LookRotation(ahead - pos);
        }

        private void DriveBus()
        {
            const float accel = 1.55f;
            const float brake = 9.5f;
            const float maxSpeed = 6.2f;
            const float totalDist = 53f; // z: -143 -> -168 (stop) -> -183 (hill crest) -> -196 (hidden behind hill)
            float dt = Time.deltaTime;
            hornCooldown = Mathf.Max(0f, hornCooldown - dt);

            bool blocked = false;
            if (mover)
            {
                Vector3 local = departingBus.InverseTransformPoint(mover.transform.position);
                if (local.z is > 3.2f and < 9.5f && Mathf.Abs(local.x) < 1.75f && Mathf.Abs(local.y) < 2.6f)
                {
                    blocked = true;
                    busSpeed = local.z < 5.0f ? 0f : Mathf.MoveTowards(busSpeed, 0f, brake * dt);
                    if (hornCooldown <= 0f && busHorn && busHorn.clip)
                    {
                        busHorn.PlayOneShot(busHorn.clip, SettingsManager.Current.sfxVolume * 0.52f);
                        hornCooldown = 2.15f;
                    }
                }
            }
            if (!blocked)
                busSpeed = Mathf.MoveTowards(busSpeed, maxSpeed, accel * dt);

            float stepDist = busSpeed * dt;
            busDist += stepDist;
            if (busDist >= totalDist) { departingBus.gameObject.SetActive(false); return; }
            PositionBus(busDist);
            if (busWheels != null)
            {
                wheelAngle += (stepDist / 0.47f) * Mathf.Rad2Deg;
                var wheelRot = Quaternion.Euler(wheelAngle, 0f, 0f);
                for (int i = 0; i < busWheels.Length; i++)
                    if (busWheels[i]) busWheels[i].localRotation = wheelRot;
            }
        }

        private void Say(string clip, string text)
        {
            if (IsCalling) return;
            dialogueManager.ShowTransientSubtitle(text, "Даниэль", Mathf.Max(2.4f, sound.Speak(clip)));
        }

        private void UpdateObjective()
        {
            bool Has(string key) => state.HasStoryFlag(key);
            if (Has("Chapter1Complete")) currentObjective = "Глава II: дойти до старой почты";
            else if (IsCalling) currentObjective = "Слушать Нору по рации";
            else if (Has("RadioPowered")) currentObjective = "Выйти на площадь к старой почте";
            else if (Has("EchoCabinetOpened"))
                currentObjective = hadBattery && hadDrawing ? "Вставить батарейку в рацию в гостиной" :
                    hadBattery ? "Подобрать обрывок рисунка в детской" :
                    hadDrawing ? "Подобрать батарейку в детской" : "Подобрать батарейку и обрывок рисунка";
            else if (Has("QUnlocked")) currentObjective = "Исследовать пустую стену в детской";
            else if (Has("EnteredHouse")) currentObjective = "Осмотреть дом и зайти в детскую за кухней";
            else if (Has("EnteredVillage")) currentObjective = "Найти родительский дом за площадью";
            else if (Has("LetterRead")) currentObjective = "Идти по лесной дороге в Вейл";
            else currentObjective = "[Tab]  Открыть блокнот      [E]  Осмотреть конверт";
        }

        private void UpdateRoute()
        {
            var p = mover.transform.position;
            // Daniel already carries the letter. Give nearby world interactions priority.
            if (!state.HasStoryFlag("LetterRead") && !state.HasStoryFlag("EnteredVillage"))
            {
                if (!sensor.IsApproaching && sensor.CurrentTarget == null &&
                    Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame &&
                    UIOverlayGate.GetLastReleaseFrame(overlay) != Time.frameCount)
                    HandleNoteRequested(envelope.BuildNoteData());
                return;
            }
            if (p.z >= 9 && state.HasStoryFlag("LetterRead") && !state.HasStoryFlag("EnteredVillage"))
                HandleZoneEntered(forestPathTrigger);
            if (state.HasStoryFlag("EnteredVillage") && !state.HasStoryFlag("EnteredHouse") &&
                p.z is > 27 and < 39 && p.x is > -6 and < 13 && !dialogueManager.IsDialogueActive && state.SetStoryFlag("RecognizedSquare"))
                Say("Square", "За часовней. Дом с открытой дверью.");
            if (Inside && !state.HasStoryFlag("QUnlocked") && p.z > 47 && p.x < 6.5f && state.SetStoryFlag("HeardDrawer"))
                sound.Cue("Wood");
        }

        private void Update()
        {
            if (departingBus.gameObject.activeSelf) DriveBus();
            if (state.HasStoryFlag("RadioPowered") && dusk < 1)
            {
                dusk = Mathf.MoveTowards(dusk, 1, Time.deltaTime / 16);
                ApplyAtmosphere(echoController.EchoBlend);
            }
            sound.Mix(Inside, echoController.EchoBlend, notebookOpen || noteOpen, IsCalling);
            if (!UIOverlayGate.IsLocked(overlay)) UpdateRoute();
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
                else if (!kb.aKey.wasPressedThisFrame && !kb.dKey.wasPressedThisFrame) notebookView.HandleClick();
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
            Color horizon = Color.Lerp(baseFogColor, new Color(.37f,.40f,.48f), dusk);
            RenderSettings.fogColor = Color.Lerp(horizon, echoFogColor, echoBlend);
            if (sky) sky.SetColor("_HorizonColor", RenderSettings.fogColor);
            if (sun) sun.intensity = daylight * (1 - .32f * dusk);
            RenderSettings.fogDensity = Mathf.Lerp(baseFogDensity, echoFogDensity, echoBlend);
        }

        private void HandlePromptChanged(InteractionPromptState next) => promptState = next;

        readonly System.Collections.Generic.List<Mesh> stopDrawRanges = new();

        private void HideBenchEnvelope()
        {
            envelope.gameObject.SetActive(false);
            // ShapeStop batches the fold last, by material. Shorten only the per-instance
            // draw ranges; the original assets, route pins, bench and roof stay intact.
            var trim = envelope.transform.parent.Find("StopJoinery");
            if (!trim) return;
            foreach (var filter in trim.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.name is not ("StopJoinery_Veil_Paper" or "StopJoinery_StopIron" or "StopJoinery_Veil_Oxide")) continue;
                var original = filter.sharedMesh;
                var range = original.GetSubMesh(0);
                var vertices = original.vertices;
                var indices = original.GetTriangles(0);
                var center = filter.transform.InverseTransformPoint(envelope.transform.position);
                bool InLetter(int n) => (vertices[indices[n]] - center).sqrMagnitude < .04f;
                int count = indices.Length;
                while (count >= 3 && InLetter(count-1) && InLetter(count-2) && InLetter(count-3)) count -= 3;
                if (count == indices.Length) continue;
                if (count == 0) { filter.GetComponent<Renderer>().enabled = false; continue; }
                var instance = filter.mesh;
                stopDrawRanges.Add(instance);
                range.indexCount = count;
                instance.SetSubMesh(0, range);
            }
        }

        private void HandleNoteRequested(NoteData note)
        {
            if (IsCalling || titleCardActive) return;
            if (notebookOpen) CloseNotebook();
            currentNote = note;
            noteOpen = true;
            lastOverlayToggleFrame = Time.frameCount;
            UIOverlayGate.Acquire(overlay, this);

            inspectionStarted = Time.unscaledTime;
            inspectingLetter = note.NoteId == envelope.gameObject.name;
            if (!inspectingLetter) return;
            state.SetStoryFlag("LetterRead");
            UpdateObjective();
            Rustle();
        }

        private void CloseNote()
        {
            noteOpen = false;
            lastOverlayToggleFrame = Time.frameCount;
            UIOverlayGate.Release(overlay, this);
            if (!inspectingLetter || !isActiveAndEnabled) return;
            // E can come after the one-shot route volumes. Catch up without talking over the letter.
            var position = mover.transform.position;
            if (position.z >= 9) EnterZone(forestPathTrigger, false);
            if (Inside)
            {
                EnterZone(houseEntryTrigger, false);
                if (nurseryTrigger.GetComponent<Collider>().bounds.Contains(position + Vector3.up))
                    EnterZone(nurseryTrigger, false);
            }
            Mark(Arrival);
            Say("JournalLetter", "Найди дом… Она знала, что я забуду дорогу?");
            SaveCheckpoint();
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
            notebookView.Open();
            Rustle();
        }

        private void CloseNotebook()
        {
            notebookOpen = false;
            if (mover) mover.SuppressHeldPageKeys();
            // Do not advance story progress just because the player looked at a page.
            if (isActiveAndEnabled)
            {
                var saved = SaveSystem.Read(state.currentScene);
                if (saved != null && (saved.notebookPlace != state.notebookPlace ||
                    saved.notebookUpdates == null || !System.Linq.Enumerable.SequenceEqual(saved.notebookUpdates, state.notebookUpdates)))
                {
                    saved.notebookPlace = state.notebookPlace;
                    saved.notebookUpdates = state.notebookUpdates;
                    SaveSystem.Write(saved);
                }
            }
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
            ShowBanner("Новая запись  ·  Tab");
        }

        private void OnInventoryChanged()
        {
            bool drawing = !hadDrawing && reader.Book.Drawing;
            bool battery = !hadBattery && reader.Book.Battery;
            if (!drawing && !battery) return;
            if (drawing)
            {
                hadDrawing = true;
                state.SetStoryFlag("AliceNameKnown");
                Say("Alice", "Элис?");
                Mark(Home);
                if (reader.Book.Linked(Arrival)) reader.Mark(Arrival);
            }
            if (battery)
            {
                hadBattery = true;
                Mark(Radio);
            }
            UpdateObjective();
            SaveCheckpoint();
        }

        public void ObserveHome(bool drawing)
        {
            if (drawing) Say("Wall", "Я не помню, кто это рисовал.");
            else Say("Coat", "Моя куртка. Мама сама зашила рукав.");
            if (state.SetStoryFlag(drawing ? "WallDrawingSeen" : "CoatSeen")) Mark(Home);
        }

        private void HandleLoreInspected(LoreInspectable lore)
        {
            if (!lore || string.IsNullOrWhiteSpace(lore.loreId)) return;
            bool figure = lore.loreId == "L04" && echoController.IsEchoActive && state.HasStoryFlag("EchoCabinetOpened");
            bool newFigure = figure && state.SetStoryFlag("PhotoOutline");
            if (!IsCalling)
            {
                string id = figure ? "Outline" : lore.loreId;
                string thought = id switch
                {
                    "L01" => "Две царапины. Зачем я делал две метки?",
                    "L02" => "Э… Десять лет. Эта отметка ниже моей.",
                    "L03" => "Моя кружка — большая. А маленькая, с ласточкой, — чья?",
                    "L04" => "Будто кто-то стоял у меня за плечом.",
                    "L05" => "Две дорожки. А качели одни. Где вторые?",
                    "L06" => "Два детских сока?.. Но я ведь рос один.",
                    "Outline" => "У моего плеча проступает контур. Лица совсем не видно.",
                    _ => null
                };
                if (thought != null) Say("Journal" + id, thought);
                else dialogueManager.ShowTransientSubtitle(lore.body, duration: 4.5f);
            }
            if (!state.SetLoreFlag("Lore_" + lore.loreId) && !newFigure) return;
            Mark(lore.loreId switch
            {
                "L01" or "L02" => Marks,
                "L03" or "L06" => Kitchen,
                _ => Garden
            });
            if (lore.loreId == "L06") lore.gameObject.SetActive(false);
            SaveCheckpoint();
        }

        private void HandleZoneEntered(TriggerZone zone) => EnterZone(zone, true);

        private void EnterZone(TriggerZone zone, bool announce)
        {
            if (!zone) return;
            switch (zone.zoneId)
            {
                case "forest_path":
                    if (!state.HasStoryFlag("LetterRead")) { zone.ResetZone(); break; }
                    if (!state.SetStoryFlag("EnteredVillage")) break;
                    Mark(Arrival);
                    if (announce) Say("Village", "Вейл. А я всё ещё помню дорогу домой.");
                    UpdateObjective();
                    break;
                case "house_entry":
                    if (!state.HasStoryFlag("EnteredVillage")) { zone.ResetZone(); break; }
                    if (!state.SetStoryFlag("EnteredHouse")) break;
                    Mark(Home);
                    if (announce) Say("Home", "Как будто только что вышли.");
                    UpdateObjective();
                    break;
                case "nursery":
                    if (!state.HasStoryFlag("EnteredHouse")) { zone.ResetZone(); break; }
                    if (!state.SetStoryFlag("QUnlocked")) break;
                    Mark(Home);
                    if (reader.Book.Echo) reader.Mark(Garden);
                    sound.Cue("Wood");
                    echoController.SetEchoUnlocked(true);
                    UpdateObjective();
                    if (announce && !IsCalling) dialogueManager.ShowTransientSubtitle("[У стены стукнул деревянный ящик]", duration: 3f);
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
            state.SetStoryFlag("Chapter2Active");
            Mark(Radio);
            titleCardActive = true;
            titleCardTimer = 5.5f;
            UpdateObjective();
            SaveCheckpoint();
        }

        private void SetReturnEchoes(bool available)
        {
            photoEcho.enabled = measureEcho.enabled = available;
            foreach (var item in loreItems)
                if (item.loreId == "L02") item.enabled = available;
        }

        private void HandleCabinetOpened()
        {
            SetReturnEchoes(true);
            if (state.SetStoryFlag("EchoCabinetOpened")) Mark(Home);
            state.Solve("Q1_EchoCabinet");
            sound.Cue("Drawer");
            UpdateObjective();
            dialogueManager.ShowTransientSubtitle("Что-то выпало на пол. Сейчас…", "Даниэль", 2.4f);
            SaveCheckpoint();
        }

        private void HandleRadioMissingBattery()
        {
            dialogueManager.ShowTransientSubtitle(hadBattery
                ? "В детской остался кусочек рисунка. Надо взглянуть."
                : "Папина рация. Нужна батарейка. Проверю детскую.", "Даниэль", 4.2f);
        }

        private void HandleRadioPowered()
        {
            state.SetStoryFlag("RadioPowered");
            state.Solve("Ch1_RadioPowered");
            state.SetStoryFlag("NoraStarted");
            UpdateObjective();
            SaveCheckpoint();
            StartCoroutine(PlayNoraRadioCall());
        }

        private IEnumerator PlayNoraRadioCall()
        {
            WaitForSeconds Line(string clip, string speaker, string words, float pause = .12f)
            {
                float seconds = sound.Speak(clip);
                dialogueManager.ShowTransientSubtitle(words, speaker, seconds);
                return new WaitForSeconds(seconds + pause);
            }
            yield return Line("Static", "Рация", "[Шипение помех]", 0);
            yield return Line("Nora1", "Нора", "Ты всё-таки приехал, Даниэль.");
            yield return Line("Nora2", "Нора", "Это Нора. Я знала твою семью. Я сейчас на выезде, в соседнем районе.");
            yield return Line("Nora3", "Нора", "Найди старую почту. Письмо прошло через неё. Там осталась схема эвакуации.");
            yield return Line("Ask", "Даниэль", "Нора, кто такая Элис?", 1.65f);
            yield return Line("Nora4", "Нора", "Я… не уверена. Найди почту.");
            state.SetStoryFlag("NoraFinished");
            if (state.HasStoryFlag("SquareDuringCall")) CompleteChapter();
            else
            {
                Mark(Radio);
                UpdateObjective();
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

            // Restore to a clear patch of floor, not the original bus stop or inside a pickup.
            if (!state.HasStoryFlag("EnteredVillage")) return;
            var spawn = GetComponent<OutOfBoundsRespawn>();
            bool square = state.HasStoryFlag("Chapter1Complete") || state.HasStoryFlag("SquareDuringCall");
            Vector3 point = square ? new(4, .14f, 38) : savedBook.Calling || savedBook.RadioComplete ? new(9.6f, .24f, 49.12f) :
                state.HasStoryFlag("QUnlocked") ? new(4.5f, .24f, 51.65f) :
                state.HasStoryFlag("EnteredHouse") ? new(5.58f, .24f, 46.5f) : new(2, .14f, 11);
            spawn.SpawnPoint.SetPositionAndRotation(point, Quaternion.Euler(0, square ? 135 : 0, 0));
            spawn.RespawnPlayer();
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
            titleStyle ??= new GUIStyle(GUI.skin.label)
            {
                fontSize = 22,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.92f, 0.90f, 0.84f) }
            };
            bodyStyle ??= new GUIStyle { font = Resources.Load<Font>("Notebook/neucha"), wordWrap = true,
                alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(.21f,.17f,.13f) } };
            subStyle ??= new GUIStyle(GUI.skin.label) { wordWrap = true, alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(), richText = false };
        }

        void Caption(Rect bounds, string text, Color color, float alpha)
        {
            var shadow = bounds;
            shadow.y += 2;
            subStyle.normal.textColor = new Color(0,0,0,alpha * .69f);
            GUI.Label(shadow,text,subStyle);
            subStyle.normal.textColor = new Color(.06f,.045f,.03f,alpha * .85f);
            for (int i = 0; i < 4; i++)
            {
                var edge = bounds;
                edge.x += i == 0 ? -1 : i == 1 ? 1 : 0;
                edge.y += i == 2 ? -1 : i == 3 ? 1 : 0;
                GUI.Label(edge,text,subStyle);
            }
            color.a = alpha;
            subStyle.normal.textColor = color;
            GUI.Label(bounds,text,subStyle);
        }

        void Dialogue()
        {
            var d = dialogueManager;
            if (!d || !d.IsDialogueActive || string.IsNullOrEmpty(d.Text)) return;
            int size = Mathf.Clamp(Mathf.RoundToInt(Screen.height / 46f),18,32);
            subStyle.fontSize = size;
            float w = Mathf.Min(Screen.width*.88f, size*41);
            float h = subStyle.CalcHeight(new GUIContent(d.Text),w) + 4;
            var line = new Rect((Screen.width-w)/2,Screen.height*.93f-h,w,h);
            Caption(line,d.Text,new Color(1,.97f,.9f),d.Opacity);
            if (string.IsNullOrEmpty(d.Speaker) || d.Speaker == "Даниэль") return;
            subStyle.fontSize = Mathf.RoundToInt(size*.85f);
            Caption(new Rect(line.x,line.y-size*1.35f,w,size*1.3f),d.Speaker,new Color(.99f,.82f,.55f),d.Opacity);
        }

        void InspectLetter()
        {
            envelopeArt ??= Resources.Load<Texture2D>("Notebook/Envelope");
            letterArt ??= Resources.Load<Texture2D>("Notebook/Ivory");
            float t = Time.unscaledTime - inspectionStarted;
            float lift = Mathf.SmoothStep(0,1,t/.42f);
            float reveal = Mathf.SmoothStep(0,1,(t-.36f)/.46f);
            float s = Mathf.Min(Screen.width/880f,Screen.height/810f);
            Vector2 centre = new(Screen.width*.5f,Screen.height*(1.38f-.89f*lift));
            var mat = GUI.matrix;
            var original = GUI.color;
            GUI.color = new Color(.03f,.025f,.02f,.42f*lift);
            GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
            GUI.color = original;
            GUIUtility.RotateAroundPivot(-5+reveal*12,centre);
            GUI.DrawTexture(new Rect(centre.x-365*s,centre.y+(-245+97*reveal)*s,730*s,500*s),envelopeArt);
            GUI.matrix = mat;
            if (reveal > 0)
            {
                GUIUtility.RotateAroundPivot(-3,centre);
                var card = new Rect(centre.x-317*s,centre.y-(140+170*reveal)*s,634*s,416*s);
                GUI.color = new Color(0,0,0,.32f*reveal);
                GUI.DrawTexture(new Rect(card.x+4*s,card.y+7*s,card.width,card.height),Texture2D.whiteTexture);
                GUI.color = new Color(1,1,1,reveal);
                GUI.DrawTextureWithTexCoords(card,letterArt,new Rect(0,.35f,1,.65f));
                bodyStyle.fontSize = Mathf.RoundToInt(39*s);
                GUI.Label(new Rect(card.x+50*s,card.y+36*s,534*s,315*s),inspectingLetter ? "«" + NotebookContent.Envelope + "»" : currentNote.Body,bodyStyle);
                bodyStyle.fontSize = Mathf.RoundToInt(25*s);
                GUI.Label(new Rect(card.x+35*s,card.y+334*s,560*s,55*s),currentNote.Footer,bodyStyle);
                GUI.matrix = mat;
                GUI.color = original;
            }
            subStyle.fontSize = Mathf.Clamp((int)(19*s),14,28);
            Caption(new Rect(0,Screen.height*.92f,Screen.width,Screen.height*.065f),
                inspectingLetter ? "[E]  Вложить в блокнот" : "[E]  Закрыть",Color.white,lift);
        }

        // Render into our own targets outside IMGUI's clipped repaint pass.
        private void LateUpdate()
        {
            if (notebookOpen && !Application.isBatchMode) notebookView.PrepareFrame();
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

            if (titleCardActive)
            {
                var previous = GUI.color;
                float opacity = Mathf.Clamp01(Mathf.Min(5.5f - titleCardTimer, titleCardTimer) * 1.55f);
                GUI.color = new Color(1,1,1,opacity * .43f);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), darkTex);
                GUI.color = new Color(1,1,1,opacity);
                var title = new GUIStyle(titleStyle) {fontSize = Mathf.Clamp(Screen.width / 33, 22, 65)};
                GUI.Label(new Rect(0, Screen.height * .43f, Screen.width, title.fontSize * 1.5f), "Т А М,  Г Д Е  Н А С  З А Б Ы Л И", title);
                GUI.color = previous;
                return;
            }

            if (noteOpen) { InspectLetter(); return; }
            if (!state.HasStoryFlag("LetterRead"))
            {
                subStyle.fontSize = Mathf.Clamp(Screen.height/51,16,24);
                Caption(new Rect(10,Screen.height*.08f,Screen.width-20,72),currentObjective,Color.white,1);
                Dialogue();
                return;
            }
            // Minimal top-left objective & Q indicator
            GUI.Label(new Rect(18, 14, 520, 26), currentObjective, objectiveStyle);
            string qStatus = (echoController != null && echoController.qUnlocked)
                ? (echoController.IsEchoActive ? "[Q] Отголосок АКТИВЕН" : "[Q] Отголосок  |  [Tab] Блокнот  |  [F5/F9] Сохр./Загр.")
                : "[WASD] Движение  |  [E] Осмотр  |  [Tab] Блокнот";
            GUI.Label(new Rect(18, 38, 600, 22), qStatus, objectiveStyle);

            if (NeedsDrawer && !echoController.IsEchoActive &&
                Vector3.Distance(mover.transform.position, echoCabinet.transform.position) < 3.8f)
            {
                GUI.Box(new Rect(Screen.width * 0.5f - 175, Screen.height * 0.72f, 350, 36),
                    echoController.inputMode == EchoInputMode.Hold ? "Удерживайте [Q] у пустой стены" : "Нажмите [Q] у пустой стены", promptStyle);
            }

            // Interaction prompt
            if (!noteOpen && !notebookOpen && promptState.IsVisible)
            {
                string label = $"[{promptState.KeyLabel}] {promptState.PromptText}";
                GUI.Box(new Rect(Screen.width * 0.5f - 180, Mathf.Min(Screen.height * .78f, Screen.height - 142), 360, 36), label, promptStyle);
            }

            Dialogue();

            // Transient banner
            if (bannerTimer > 0f && !string.IsNullOrEmpty(transientBanner))
            {
                GUI.Box(new Rect(Screen.width - 310, 18, 290, 34), transientBanner, promptStyle);
            }
        }
    }
}
