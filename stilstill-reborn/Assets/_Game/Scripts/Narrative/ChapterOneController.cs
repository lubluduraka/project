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
    public sealed partial class ChapterOneController : MonoBehaviour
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
        public SchoolChapter school;
        public CampChapter camp;
        public EvidenceItemSO batteryItem;
        public LoreInspectable[] loreItems = new LoreInspectable[0];

        [Header("Visual Atmosphere")]
        public Color baseFogColor = new Color(0.66f, 0.67f, 0.69f);
        public float baseFogDensity = 0.017f;
        public Color echoFogColor = new Color(0.39f, 0.42f, 0.38f);
        public float echoFogDensity = 0.028f;

        [Header("Runtime State")]
        public GameStateManager state = new GameStateManager();
        public string currentObjective = "Письмо на скамейке. Я знаю этот почерк";

        private bool noteOpen;
        private NoteData currentNote;
        private float turnNote;
        private bool backOfNote;
        private Texture2D envelopeArt;
        private bool notebookOpen;
        private ChapterOneSound sound;
        private ChapterOneAtmosphere atmosphere;
        private SimpleFollowCamera followCam;
        private GameObject radioIndicator;
        private Light radioLight;
        private Renderer radioLens;
        private MaterialPropertyBlock radioTint;
        private float dusk, campLight;
        private float busDist;
        private float busSpeed;
        private float wheelAngle;
        private float hornCooldown;
        private AudioSource busHorn;
        private Transform[] busWheels;
        private Material sky, busRimMat, busHubMat;
        private Color zenith;
        private Light sun;
        private float daylight;
        private float controlsHintTimer = 14f;
        private float promptAlpha;
        private float subAlpha;
        private float bannerAlpha;
        private const float BadgeFadeDuration = 1.15f;
        private float badgeFadeStart = -1f;
        private bool hadUpdatesOnOpen;
        private Font noteFont, diaryFont, childScriptFont;
        private Texture2D notePaperTex, hairlineTex;
        private GUIStyle noteTitleStyle, noteBodyStyle, noteFooterStyle, childBodyStyle;
        private bool Inside => StageInside || (camp && camp.Inside) || (school && SchoolChapter.Inside(mover.transform.position)) || mover.transform.position.z is > 44.35f and < 54.6f && mover.transform.position.x is > 0 and < 12;
        private bool UnderShelter => StageSheltered || (camp && camp.Sheltered) || (school && SchoolChapter.Sheltered(mover.transform.position)) || mover.transform.position.x is > -4.4f and < -0.4f && mover.transform.position.z is > -159.2f and < -154.0f;
        public bool IsCalling => state.HasStoryFlag("NoraStarted") && !state.HasStoryFlag("NoraFinished");
        private bool NeedsDrawer => state.HasStoryFlag("QUnlocked") && !state.HasStoryFlag("EchoCabinetOpened");
        private bool titleCardActive;
        private float titleCardTimer, titleFade;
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
        private bool gameplaySessionStarted;

        private GUIStyle objectiveStyle;
        private GUIStyle panelStyle;
        private GUIStyle titleStyle;
        private Texture2D darkTex;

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
            FindStages();
            RestoreIfAvailable();
            reader = new NotebookReader(new NotebookContent(state, inventory));
            reader.Turned += Rustle;
            hadDrawing = reader.Book.Drawing;
            hadBattery = reader.Book.Battery;
            SetReturnEchoes(state.HasStoryFlag("EchoCabinetOpened"));
            if (hadDrawing) state.SetStoryFlag("AliceNameKnown");
            if (state.HasStoryFlag("Chapter1Complete")) state.SetStoryFlag("Chapter2Active");
            UpdateObjective();
            if (Camera.main)
            {
                film = Camera.main.GetComponent<VeilFilm>();
                followCam = Camera.main.GetComponent<SimpleFollowCamera>();
                if (followCam) { followCam.school = school; followCam.chapter = this; }
            }
            if (mover && !mover.GetComponent<FootstepFoley>())
            {
                var foley = mover.gameObject.AddComponent<FootstepFoley>();
                foley.overlay = overlay;
            }
            notebookAudio = gameObject.AddComponent<AudioSource>();
            VeilAudio.Route(notebookAudio, "SFX");
            notebookAudio.playOnAwake = false;
            paper = Resources.Load<AudioClip>("Notebook/Paper");
            pencil = Resources.Load<AudioClip>("Notebook/Pencil");
        }

        void ApplyEchoMode(GameSettingsData settings)
        {
            if (echoController) echoController.SetEchoInputMode(settings.toggleEcho ? EchoInputMode.Toggle : EchoInputMode.Hold);
            if (state != null && mover) UpdateObjective();
        }

        private void OnEnable()
        {
            ApplyEchoMode(SettingsManager.Current);
            SettingsManager.SettingsChanged += ApplyEchoMode;
            if (sensor) sensor.ApproachBlocked += HandleApproachBlocked;
            if (inventory) inventory.InventoryChanged += OnInventoryChanged;
            if (onNoteRequested) onNoteRequested.Raised += HandleNoteRequested;
            if (onPromptChanged) onPromptChanged.Raised += HandlePromptChanged;
            if (echoController)
            {
                echoController.EchoBlendChanged += HandleEchoBlendChanged;
                echoController.EchoActiveChanged += HandleEchoActiveChanged;
            }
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
            SettingsManager.SettingsChanged -= ApplyEchoMode;
            if (notebookOpen) CloseNotebook();
            if (noteOpen) CloseNote();
            hud?.RemoveFromHierarchy();
            if (sensor) sensor.ApproachBlocked -= HandleApproachBlocked;
            if (inventory) inventory.InventoryChanged -= OnInventoryChanged;
            if (onNoteRequested) onNoteRequested.Raised -= HandleNoteRequested;
            if (onPromptChanged) onPromptChanged.Raised -= HandlePromptChanged;
            if (echoController)
            {
                echoController.EchoBlendChanged -= HandleEchoBlendChanged;
                echoController.EchoActiveChanged -= HandleEchoActiveChanged;
            }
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
            var dome = GameObject.Find("SkyDome").GetComponent<Renderer>();
            // Keep the sky outside the fog-limited Default layer. It has no collider.
            if (Camera.main && (Camera.main.cullingMask & (1 << 2)) != 0) dome.gameObject.layer = 2;
            var clouds = dome.sharedMaterial;
            sky = dome.material;
            zenith = sky.GetColor("_ZenithTint");
            if (RenderSettings.skybox == clouds) RenderSettings.skybox = sky;
            dusk = reader.Book.RadioComplete ? 1 : 0;
            SetupRadioIndicator();
            var swingLore = System.Array.Find(loreItems, l => l && l.loreId == "L05");
            gameObject.AddComponent<EchoResonance>().Setup(this);
            atmosphere = gameObject.AddComponent<ChapterOneAtmosphere>();
            atmosphere.Setup(mover ? mover.transform : null, departingBus, echoCabinet ? echoCabinet.transform : null, swingLore ? swingLore.transform : null);
            ApplyAtmosphere(echoController ? echoController.EchoBlend : 0f);
            air = gameObject.AddComponent<VeilMoodDirector>();
            air.Setup(this, sun);
            if (MainMenuSession.IsMenuBlockingGameplay)
            {
                if (departingBus) departingBus.gameObject.SetActive(false);
            }
            else
            {
                BeginGameplaySession();
            }
        }

        private void BeginGameplaySession()
        {
            if (gameplaySessionStarted) return;
            gameplaySessionStarted = true;
            bool arriving = state.SetStoryFlag("IntroSeen");
            if (departingBus) departingBus.gameObject.SetActive(arriving);
            if (reader.Book.Calling) StartCoroutine(PlayNoraRadioCall());
            else if (arriving)
            {
                SetupBus();
                PositionBus(0f);
                Mark(Arrival);
                sound.Cue("Bus");
                Say("Arrival", "Три дня назад пришло письмо. От кого? Я ведь знаю этот почерк.");
            }
        }

        private void SetupRadioIndicator()
        {
            if (!radio) return;
            var pilot = radio.transform.Find("PilotLight");
            if (pilot)
            {
                radioIndicator = pilot.gameObject;
                radioLens = pilot.GetComponentInChildren<Renderer>(true);
                radioTint = new MaterialPropertyBlock();
            }
            var lg = new GameObject("RadioIndicatorLight");
            lg.transform.SetParent(radio.transform, false);
            // Offset in world metres: the radio has non-uniform scale. Keep the light outside the fascia.
            var lens = pilot ? pilot.position : radio.transform.TransformPoint(.26f, .13f, -.62f);
            if (radioIndicator) radioIndicator.SetActive(radio.isPowered);
            lg.transform.position = lens - radio.transform.forward * .105f;
            radioLight = lg.AddComponent<Light>();
            radioLight.type = LightType.Point;
            radioLight.range = 1.35f;
            radioLight.intensity = .42f;
            radioLight.color = new Color(1f, .66f, .28f);
            radioLight.enabled = radio.isPowered;
        }

        private void OnDestroy()
        {
            notebookView?.Dispose();
            if (sky) Destroy(sky);
            if (busRimMat) Destroy(busRimMat);
            if (busHubMat) Destroy(busHubMat);
            if (darkTex) Destroy(darkTex);
            if (hairlineTex) Destroy(hairlineTex);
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
            // Clear the spawn capsule even if the player stands still to listen.
            float passing = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-180, -163, z));
            float lane = Mathf.Max(13f * bend, .46f * passing);
            return new Vector3(1.45f + lane, y, z);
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
            foreach (float side in new[] { -.87f, .87f })
            {
                var beam = new GameObject("LastBus headlight").AddComponent<Light>();
                beam.transform.SetParent(departingBus, false);
                beam.transform.localPosition = new Vector3(side, .81f, 3.71f);
                beam.transform.localRotation = Quaternion.Euler(8, 0, 0);
                beam.type = LightType.Spot;
                beam.color = new Color(1, .82f, .57f);
                beam.spotAngle = 48f;
                beam.range = 18f;
                beam.intensity = 3.2f;
                var tail = new GameObject("LastBus marker").AddComponent<Light>();
                tail.transform.SetParent(departingBus, false);
                tail.transform.localPosition = new Vector3(side, .9f, -3.76f);
                tail.type = LightType.Point;
                tail.color = new Color(1, .09f, .025f);
                tail.range = 1.15f;
                tail.intensity = .82f;
                atmosphere.RegisterLamp(beam);
                atmosphere.RegisterLamp(tail);
            }
            busHorn = departingBus.gameObject.AddComponent<AudioSource>();
            VeilAudio.Route(busHorn, "SFX");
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
            Vector3 ahead = ReverseBusPoint(z - 1.7f);
            Vector3 rear = ReverseBusPoint(z + 1.7f);
            pos.y = Mathf.Max(pos.y, (ahead.y + rear.y) * .5f);
            departingBus.SetPositionAndRotation(pos, Quaternion.LookRotation(ahead - rear));
        }

        private bool busReturning;
        /// <summary>The same bus on the same road, coming the other way. Distance is measured along its first departure.</summary>
        internal void ReturnBus(float dist, float step)
        {
            if (!busReturning && !busHorn) SetupBus();
            busReturning = true;
            departingBus.gameObject.SetActive(true);
            PositionBus(dist);
            departingBus.rotation *= Quaternion.Euler(0, 180, 0);
            if (busWheels == null) return;
            wheelAngle += step / .47f * Mathf.Rad2Deg;
            foreach (var wheel in busWheels) if (wheel) wheel.localRotation = Quaternion.Euler(wheelAngle, 0, 0);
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
            var stage = Stage;
            if (!stage && Has("Chapter1Complete") && !Has("BridgeCrossed")) stage = Find<PostStage>();
            string thought = stage ? stage.Goal() : null;
            if (thought != null) currentObjective = thought;
            else if (camp && camp.InCamp) currentObjective = camp.Goal();
            else if (school && Has("Chapter1Complete") && Has("BridgeCrossed")) currentObjective = school.Goal();
            else if (Has("Chapter1Complete")) currentObjective = school ? "Школа за ручьём. Мост я помню целым · Q" : "Глава II: дойти до старой почты";
            else if (IsCalling) currentObjective = "Слушать Нору по рации";
            else if (Has("RadioPowered")) currentObjective = school && (!Find<PostStage>() || Has("QMailRecovered")) ? "Через площадь, к мосту" : "Старая почта — за площадью";
            else if (school && Has("BridgeCrossed") && mover.transform.position.x > 32f)
                currentObjective = "Нора ждёт у рации. Назад, через мост";
            else if (school && Has("BridgeCrossed") && !Inside) currentObjective = "Рация осталась дома";
            else if (Has("EchoCabinetOpened"))
                currentObjective = hadBattery && hadDrawing ? "Рация в гостиной. Батарейка подойдёт" :
                    hadBattery ? "Обрывок рисунка остался в детской" :
                    hadDrawing ? "Батарейка осталась в детской" : "Батарейка и обрывок рисунка";
            else if (Has("QUnlocked")) currentObjective = "У пустой стены в детской что-то стояло";
            else if (Has("EnteredHouse")) currentObjective = "Детская — за кухней. Ноги помнят";
            else if (Has("EnteredVillage")) currentObjective = "Наш дом — за площадью, за часовней";
            else if (Has("LetterRead")) currentObjective = "В Вейл одна дорога. Через лес";
            else currentObjective = "Письмо на скамейке. Я знаю этот почерк";
        }

        private void UpdateRoute()
        {
            var p = mover.transform.position;
            if (!state.HasStoryFlag("LetterRead") && !state.HasStoryFlag("EnteredVillage") &&
                p.z >= envelope.transform.position.z + 6 && !sensor.IsApproaching)
            {
                // The envelope travelled with Daniel. Let a player who walked past read it here.
                envelope.Interact(null);
                return;
            }
            if (!IsCalling && !sound.Speaking && !(school && school.Speaking) && !dialogueManager.IsDialogueActive && !StageSpeaking && !(camp && camp.Speaking))
            {
                bool en = SettingsManager.Current.languageCode == "en";
                if (p.z is > -49 and < -41 && state.HasStoryFlag("LetterRead") &&
                    !state.HasStoryFlag("EnteredVillage") && state.SetStoryFlag("RoadMemory"))
                    dialogueManager.ShowTransientSubtitle(en ? "Dad always cut the engine here. We'd coast the rest of the way in silence." :
                        "Папа здесь всегда глушил мотор. Дальше мы катились молча.", en ? "Daniel" : "Даниэль", 4.5f);
                if (p.z > 73 && p.x is > 84 and < 94 && state.HasStoryFlag("SchoolGateOpen") && state.SetStoryFlag("RavineMemory"))
                {
                    sound.PlayAt("Wood", p + new Vector3(3, 0, 4));
                    dialogueManager.ShowTransientSubtitle(en ? "That creak. We used to count the boards." :
                        "Этот скрип… Мы же доски считали.", en ? "Daniel" : "Даниэль", 3.2f);
                }
            }
            if (p.z >= 9 && state.HasStoryFlag("LetterRead") && !state.HasStoryFlag("EnteredVillage"))
                HandleZoneEntered(forestPathTrigger);
            if (state.HasStoryFlag("LetterRead") && !state.HasStoryFlag("EnteredVillage") &&
                p.z is > -88f and < -72f && state.SetStoryFlag("LakeSeen"))
            {
                sound.PlayCrowAt(new Vector3(24f, 4f, -79f));
                if (!IsCalling && dialogueManager)
                    dialogueManager.ShowTransientSubtitle("Озеро… отсюда уже видна вода.", "Даниэль", 3.5f);
            }
            if (state.HasStoryFlag("EnteredVillage") && !state.HasStoryFlag("EnteredHouse") &&
                p.z is > 27 and < 39 && p.x is > -6 and < 13 && state.SetStoryFlag("RecognizedSquare"))
                Say("Square", "За часовней. Дом с открытой дверью.");
            if (Inside && !state.HasStoryFlag("QUnlocked") && p.z > 47 && p.x < 6.5f && state.SetStoryFlag("HeardDrawer"))
                sound.Cue("Wood");
        }

        private void Update()
        {
            if (MainMenuSession.IsMenuBlockingGameplay)
            {
                sound.Mix(Inside, 0f, true, false);
                if (atmosphere)
                    atmosphere.Tick(Inside, UnderShelter, 0f, false, SettingsManager.Current.sfxVolume);
                return;
            }
            if (!gameplaySessionStarted) BeginGameplaySession();

            if (departingBus.gameObject.activeSelf && !busReturning) DriveBus();
            if ((state.HasStoryFlag("RadioPowered") || state.HasStoryFlag("BridgeCrossed")) && dusk < 1)
            {
                dusk = Mathf.MoveTowards(dusk, 1, Time.deltaTime / 16);
                ApplyAtmosphere(echoController.EchoBlend);
            }
            VeilAudio.Space(StageInside ? 1.45f : camp && camp.Inside ? 1.15f : school && SchoolChapter.Inside(mover.transform.position) ? 1.8f : Inside ? .65f : .38f);
            sound.Mix(Inside, echoController.EchoBlend, RadioPaused,
                IsCalling || dialogueManager.IsDialogueActive || (school && school.Speaking) || (camp && camp.Speaking) || StageSpeaking);
            if (atmosphere)
                atmosphere.Tick(Inside, UnderShelter, echoController ? echoController.EchoBlend : 0f, busSpeed > 0.1f, SettingsManager.Current.sfxVolume);
            if (followCam && mover)
                followCam.fovOffset = (school ? -9f * school.Focus : 0) -2.8f * (echoController ? echoController.EchoBlend : 0f) + (mover.IsSprinting ? 1.8f : 0f);
            if (radioLight && radio)
            {
                bool on = radio.isPowered;
                if (radioIndicator && radioIndicator.activeSelf != on) radioIndicator.SetActive(on);
                float fade = on ? ChapterOneAtmosphere.LampFade(radioLight, mover.transform.position) : 0f;
                if (radioLight.enabled != (fade > 0f)) radioLight.enabled = fade > 0f;
                if (fade > 0f)
                {
                    float pulse = IsCalling ? 0.8f + Mathf.Sin(Time.time * 9f) * 0.25f : 0.72f + Mathf.Sin(Time.time * 2.1f) * 0.08f;
                    radioLight.intensity = .42f * pulse * fade;
                    if (radioLens)
                    {
                        radioLens.GetPropertyBlock(radioTint);
                        radioTint.SetColor("_Color", new Color(1f, .66f, .25f) * pulse);
                        radioTint.SetFloat("_Glow", .65f + .7f * pulse);
                        radioLens.SetPropertyBlock(radioTint);
                    }
                }
            }
            if (controlsHintTimer > 0f && !noteOpen && !notebookOpen)
                controlsHintTimer = Mathf.Max(0f, controlsHintTimer - Time.unscaledDeltaTime);
            float uiDt = Time.unscaledDeltaTime * 7.5f;
            promptAlpha = Mathf.MoveTowards(promptAlpha, (!noteOpen && !notebookOpen && promptState.IsVisible) ? 1f : 0f, uiDt);
            bool hasSub = !noteOpen && dialogueManager != null && dialogueManager.IsDialogueActive && !string.IsNullOrEmpty(dialogueManager.Text);
            subAlpha = Mathf.MoveTowards(subAlpha, hasSub ? 1f : 0f, uiDt);
            bannerAlpha = Mathf.MoveTowards(bannerAlpha, bannerTimer > 0f && !string.IsNullOrEmpty(transientBanner) ? 1f : 0f, uiDt);
            if (!UIOverlayGate.IsLocked(overlay))
            {
                UpdateRoute();
                UpdateObjective();
            }
            if (bannerTimer > 0f)
                bannerTimer = Mathf.Max(0f, bannerTimer - Time.unscaledDeltaTime);

            if (titleCardActive)
            {
                titleCardTimer -= Time.deltaTime;
                if (titleFade < 1f || (sensor && sensor.IsApproaching) || (school && school.Working) ||
                    (mover && mover.InteractDown) || (echoController && echoController.IsEchoActive))
                    titleFade = Mathf.MoveTowards(titleFade, 0f, Time.deltaTime / .35f);
                if (titleCardTimer <= 0f || titleFade <= 0f) titleCardActive = false;
            }

            var kb = Keyboard.current;
            if (noteOpen)
            {
                if (kb != null && kb.rKey.wasPressedThisFrame && Time.frameCount != lastOverlayToggleFrame &&
                    currentNote.NoteId?.IndexOf("envelope", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    backOfNote = !backOfNote;
                    Rustle();
                }
                turnNote = Mathf.MoveTowards(turnNote, backOfNote ? 1 : 0,
                    SettingsManager.Current.cameraBobEnabled ? Time.unscaledDeltaTime * 2.7f : 1f);
                if (Time.frameCount != lastOverlayToggleFrame &&
                    (mover.InteractDown || kb != null && (kb.escapeKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)))
                {
                    CloseNote();
                }
                return;
            }

            if (kb == null) return;
            if (notebookOpen)
            {
                if (Time.frameCount == lastOverlayToggleFrame || !UIOverlayGate.IsTopOwner(overlay, this)) return;
                if (!reader.HandleKeys(kb, echoController)) CloseNotebook();
                else if (!reader.NavigationPressed) notebookView.HandleClick();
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
                if (TrySaveCheckpoint()) ShowBanner("Сохранено");
            }
            else if (kb.f9Key.wasPressedThisFrame)
            {
                if (!SaveSystem.HasSave(SceneManager.GetActiveScene().name))
                {
                    ShowBanner(HudEnglish ? "No readable save. You're still here." : "Нет доступного сохранения. Игра продолжается.");
                    return;
                }
                MainMenuSession.SkipMenuOnNextLoad = true;
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }

            // Optional toggle for hold vs toggle Q mode (T key)
            if (kb.tKey.wasPressedThisFrame && echoController != null && echoController.qUnlocked &&
                !UIOverlayGate.IsLocked(overlay) && UIOverlayGate.GetLastReleaseFrame(overlay) != Time.frameCount)
            {
                var nextMode = echoController.inputMode == EchoInputMode.Hold ? EchoInputMode.Toggle : EchoInputMode.Hold;
                var settings = SettingsManager.Current;
                settings.toggleEcho = nextMode == EchoInputMode.Toggle;
                bool persist = true;
#if UNITY_EDITOR
                persist = string.IsNullOrEmpty(CheckpointSaveProbe.TestSavePath);
#endif
                SettingsManager.ApplySettings(settings, saveToPrefs: persist, applyGraphics: false);
                controlsHintTimer = 5f;
                ShowBanner(nextMode == EchoInputMode.Hold ? "Режим Q: удержание" : "Режим Q: переключатель");
            }
        }

        private void HandleEchoActiveChanged(bool active)
        {
            if (sound && echoController && echoController.qUnlocked)
                sound.PlayEchoToggle(active);
        }

        private void HandleEchoBlendChanged(float blend) => ApplyAtmosphere(blend);

        internal void SetCampLight(float amount)
        {
            if (campLight == amount) return;
            campLight = amount;
            ApplyAtmosphere(echoController ? echoController.EchoBlend : 0f);
        }

        private void ApplyAtmosphere(float echoBlend)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            Color horizon = Color.Lerp(baseFogColor * new Color(.92f, .997f, 1.05f), new Color(.35f,.415f,.492f), dusk);
            // Resolve the local dusk first. Camp and Q must never overwrite each other's fog.
            horizon = Color.Lerp(horizon, new Color(.205f, .218f, .255f), campLight);
            Color remembered = Color.Lerp(echoFogColor, new Color(.86f, .74f, .56f), .46f - campLight * .22f);
            RenderSettings.fogColor = Color.Lerp(horizon, remembered, echoBlend * .78f);
            float density = Mathf.Lerp(baseFogDensity, .019f, campLight);
            if (moodAmount > 0)
            {
                horizon = Color.Lerp(horizon, mood.fog, moodAmount);
                density = Mathf.Lerp(density, mood.density, moodAmount);
                // Q is candle-warm by night too, but it may not turn the shore to noon.
                RenderSettings.fogColor = Color.Lerp(horizon, Color.Lerp(echoFogColor, mood.fog * 1.25f + new Color(.05f, .035f, .0f), .72f * moodAmount), echoBlend);
            }
            if (sky) sky.SetColor("_HorizonColor", RenderSettings.fogColor);
            if (sky)
            {
                sky.SetColor("_ZenithTint", Color.Lerp(zenith, mood.clouds, moodAmount));
                sky.SetColor("_DawnColor", mood.dawn * moodAmount * (1 - .6f * echoBlend));
                sky.SetFloat("_Cover", mood.cover * moodAmount);
                Vector3 from = -(Quaternion.Euler(mood.sunAngles) * Vector3.forward);
                sky.SetVector("_DawnDir", from);
            }
            if (atmosphere) atmosphere.dry = mood.dry * moodAmount;
            float dim = Mathf.Lerp(dusk, mood.dusk, moodAmount);
            if (sun) sun.intensity = Mathf.Lerp(daylight * (1 - .32f * dusk), mood.sunPower, moodAmount);
            RenderSettings.fogDensity = Mathf.Lerp(density, Mathf.Lerp(echoFogDensity, density, .8f * moodAmount), echoBlend * .38f);
            if (film) film.SetEffects(echoBlend, dim);
        }

        private void HandlePromptChanged(InteractionPromptState next) => promptState = next;

        private void HandleNoteRequested(NoteData note)
        {
            if (IsCalling || titleCardActive) return;
            if (notebookOpen) CloseNotebook();
            currentNote = note;
            backOfNote = false;
            turnNote = 0;
            noteOpen = true;
            Rustle();
            if (film) film.Reading = true;
            lastOverlayToggleFrame = Time.frameCount;
            UIOverlayGate.Acquire(overlay, this);

            if (!string.IsNullOrEmpty(note.NoteId) && note.NoteId.ToLowerInvariant().Contains("envelope"))
            {
                if (state.SetStoryFlag("LetterRead"))
                {
                    Mark(Arrival);
                    Find<ReturnStage>()?.SyncLetter();
                    controlsHintTimer = 9;
                    SaveCheckpoint();
                }
                UpdateObjective();
            }
        }

        private void CloseNote()
        {
            noteOpen = false;
            if (film) film.Reading = notebookOpen;
            lastOverlayToggleFrame = Time.frameCount;
            UIOverlayGate.Release(overlay, this);
        }

        internal void OpenNotebook()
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
            hadUpdatesOnOpen = reader.HasUpdates;
            badgeFadeStart = -1f;
            reader.Open();
            notebookView.Open();
            Rustle();
        }

        private void CloseNotebook()
        {
            notebookOpen = false;
            if (mover) mover.SuppressHeldPageKeys();
            var saved = SaveSystem.Read(state.currentScene);
            if (saved != null && (saved.notebookPlace != state.notebookPlace ||
                saved.notebookUpdates == null || !System.Linq.Enumerable.SequenceEqual(saved.notebookUpdates, state.notebookUpdates)))
            {
                saved.notebookPlace = state.notebookPlace;
                saved.notebookUpdates = state.notebookUpdates;
                SaveSystem.Write(saved);
            }
            reader.ResetEcho();
            if (hadUpdatesOnOpen && !reader.HasUpdates)
                badgeFadeStart = Time.unscaledTime;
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

        internal void Mark(NotebookSpread spread)
        {
            badgeFadeStart = -1f;
            reader.Mark(spread);
            if (pencil) notebookAudio.PlayOneShot(pencil, .5f * SettingsManager.Current.sfxVolume);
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
                sound.PlayPickup();
                sound.PlayScore("Discovery");
                Say("Alice", "Элис?");
                Mark(Home);
                if (reader.Book.Linked(Arrival)) reader.Mark(Arrival);
            }
            if (battery)
            {
                hadBattery = true;
                sound.PlayPickup();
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

        public void ObserveDetail(string flag, string subtitle)
        {
            if (IsCalling || string.IsNullOrEmpty(subtitle)) return;
            dialogueManager.ShowTransientSubtitle(subtitle, "Даниэль", 3.6f);
            if (!string.IsNullOrEmpty(flag)) state.SetStoryFlag(flag);
        }

        private void HandleLoreInspected(LoreInspectable lore)
        {
            if (!lore || string.IsNullOrWhiteSpace(lore.loreId)) return;
            bool figure = lore.loreId == "L04" && echoController.IsEchoActive && state.HasStoryFlag("EchoCabinetOpened");
            if (figure && state.SetStoryFlag("PhotoOutline") && reader.Book.Found("L04")) Mark(Garden);
            if (!IsCalling)
            {
                string text = figure ? "У моего плеча проступает контур. Лица совсем не видно." : lore.body;
                dialogueManager.ShowTransientSubtitle(text, speaker: lore.title, duration: 4.5f);
            }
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
                    if (!state.HasStoryFlag("LetterRead")) { zone.ResetZone(); break; }
                    if (!state.SetStoryFlag("EnteredVillage")) break;
                    Mark(Arrival);
                    Say("Village", "Вейл. А я всё ещё помню дорогу домой.");
                    UpdateObjective();
                    break;
                case "house_entry":
                    if (!state.HasStoryFlag("EnteredVillage")) { zone.ResetZone(); break; }
                    if (!state.SetStoryFlag("EnteredHouse")) break;
                    Mark(Home);
                    Say("Home", "Как будто только что вышли.");
                    UpdateObjective();
                    break;
                case "nursery":
                    if (!state.HasStoryFlag("EnteredHouse")) { zone.ResetZone(); break; }
                    if (!state.SetStoryFlag("QUnlocked")) break;
                    Mark(Home);
                    if (reader.Book.Echo) reader.Mark(Garden);
                    sound.Cue("Wood");
                    if (atmosphere && echoCabinet)
                        atmosphere.BurstNurseryDust(echoCabinet.transform.position + Vector3.up * 0.6f);
                    controlsHintTimer = 7f;
                    echoController.SetEchoUnlocked(true);
                    UpdateObjective();
                    if (!IsCalling) dialogueManager.ShowTransientSubtitle("[У стены стукнул деревянный ящик]", duration: 3f);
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
            if (sound) sound.PlayScore("Transition");
            ShowTitle("Глава II · Здесь кто-то был", "Chapter II · Someone was here");
            UpdateObjective();
            SaveCheckpoint();
        }

        string titleRu, titleEn;
        internal void ShowTitle(string ru, string en)
        {
            titleRu = ru; titleEn = en;
            titleCardActive = true;
            titleCardTimer = 5.5f;
            titleFade = 1f;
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
            Invoke(nameof(PlayDelayedFloorThud), 0.28f);
            UpdateObjective();
            dialogueManager.ShowTransientSubtitle("Что-то выпало на пол. Сейчас…", "Даниэль", 2.4f);
            SaveCheckpoint();
        }

        private void PlayDelayedFloorThud()
        {
            if (sound) sound.PlayFloorThud();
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

        internal void Score(string beat) => sound.PlayScore(beat);
        private bool RadioPaused => Time.timeScale <= 0 || MainMenuSession.IsMenuBlockingGameplay ||
            notebookOpen || noteOpen || UIOverlayGate.IsLocked(overlay);

        private IEnumerator PlayNoraRadioCall()
        {
            IEnumerator WaitLine(float seconds)
            {
                while (seconds > 0 || RadioPaused)
                {
                    yield return null;
                    if (!RadioPaused) seconds -= Time.deltaTime;
                }
            }
            IEnumerator Line(string clip, string speaker, string words, float pause = .5f)
            {
                float seconds = sound.Speak(clip);
                dialogueManager.ShowTransientSubtitle(words, speaker, seconds);
                yield return WaitLine(seconds + pause);
                // The static is intentionally cut after three seconds; spoken takes finish in full.
                if (clip != "Static") while (sound.Speaking || RadioPaused) yield return null;
            }
            IEnumerator SchoolDirection(string cue, string text, float duration)
            {
                duration = school.SpeakSchool(cue, duration);
                dialogueManager.ShowTransientSubtitle(text, "Нора", duration);
                yield return WaitLine(duration + .4f);
                while (school.Speaking || RadioPaused) yield return null;
            }
            sound.PlayScore("Call");
            yield return Line("RadioClick", "Рация", "[Щелчок переключателя]", 0.08f);
            yield return Line("Static", "Рация", "[Шипение помех]", 0);
            sound.StopVoice();
            if (school) yield return SchoolDirection("NoraArrival", "Ты всё-таки приехал, Даниэль.", 2.35f);
            else yield return Line("Nora1", "Нора", "Ты всё-таки приехал, Даниэль.");
            if (school) yield return SchoolDirection("NoraIntro", "Это Нора. Я знала твою семью. Я сейчас на выезде, в соседнем районе.", 5.9f);
            else yield return Line("Nora2", "Нора", "Это Нора. Я знала твою семью. Я сейчас на выезде, в соседнем районе.");
            // The hill comes later, at the post office: first the letter.
            if (school && !Find<PostStage>()) yield return SchoolDirection("NoraHill", "Помнишь нашу школу на холме? За ручьём.", 3.7f);
            else yield return Line("Nora3", "Нора", "Найди старую почту. Письмо прошло через неё. Там осталась схема эвакуации.");
            yield return Line("Ask", "Даниэль", "Нора, кто такая Элис?", .9f);
            if (school && !Find<PostStage>()) yield return SchoolDirection("NoraRecords", "Я… не уверена. Посмотри классные журналы. Они хранились в учительской.", 5.2f);
            else yield return Line("Nora4", "Нора", "Я… не уверена. Найди почту.");
            if (sound) sound.PlayRadioClick(true);
            state.SetStoryFlag("NoraFinished");
            if (state.HasStoryFlag("SquareDuringCall")) CompleteChapter();
            else
            {
                Mark(Radio);
                UpdateObjective();
                SaveCheckpoint();
            }
        }

        public void SaveCheckpoint() => TrySaveCheckpoint();

        private bool TrySaveCheckpoint()
        {
            state.currentScene = SceneManager.GetActiveScene().name;
            if (school) state.schoolCheckpoint = school.Checkpoint();
            var stage = Stage;
            state.stageCheckpoint = stage ? stage.Checkpoint() : null;
            if (camp) state.campCheckpoint = state.schoolCheckpoint == "camp" ? camp.Checkpoint() : null;
            if (inventory) state.Capture(inventory);
            if (SaveSystem.Write(state)) return true;
            ShowBanner(HudEnglish ? "Could not save your progress." : "Не удалось сохранить игру.");
            return false;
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
            bool atRadio = !square && (savedBook.Calling || savedBook.RadioComplete);
            Vector3 point = square ? new(4, .14f, 38) : atRadio ? radio.transform.position - radio.transform.forward * 1.32f :
                state.HasStoryFlag("QUnlocked") ? new(4.5f, .24f, 51.65f) :
                state.HasStoryFlag("EnteredHouse") ? new(5.58f, .24f, 46.5f) : new(2, .14f, 11);
            if (atRadio) point.y = .24f;
            float yaw = square ? 135f : atRadio ? radio.transform.eulerAngles.y : 0f;
            if (school && state.HasStoryFlag("BridgeCrossed") && !string.IsNullOrEmpty(state.schoolCheckpoint))
                (point, yaw) = SchoolChapter.Restore(state.schoolCheckpoint);
            if (camp && saved.schoolCheckpoint == "camp" && saved.HasStoryFlag("Chapter4Active"))
                (point, yaw) = camp.Restore(saved.campCheckpoint);
            if (RestoreStage(saved.stageCheckpoint, out var at, out float facing)) (point, yaw) = (at, facing);
            spawn.SpawnPoint.SetPositionAndRotation(point, Quaternion.Euler(0, yaw, 0));
            spawn.RespawnPlayer();
        }

        private void HandleApproachBlocked() => ShowBanner("Не достать. Попробуйте подойти с другой стороны.");

        internal void ShowBanner(string text)
        {
            transientBanner = text;
            bannerTimer = 2.6f;
        }

        internal void ClearBanner(string text)
        {
            if (transientBanner == text) bannerTimer = 0f;
        }

        private void EnsureStyles()
        {
            if (darkTex == null)
            {
                darkTex = new Texture2D(1, 1);
                darkTex.SetPixel(0, 0, new Color(0.06f, 0.07f, 0.06f, 0.68f));
                darkTex.Apply();
            }
            if (hairlineTex == null)
            {
                hairlineTex = new Texture2D(1, 1);
                hairlineTex.SetPixel(0, 0, new Color(0.82f, 0.79f, 0.69f, 0.45f));
                hairlineTex.Apply();
            }
            if (!noteFont) noteFont = Resources.Load<Font>("Notebook/neucha");
            if (!diaryFont) diaryFont = Resources.Load<Font>("Notebook/caveat");
            if (!childScriptFont) childScriptFont = Resources.Load<Font>("Notebook/badscript");
            if (!notePaperTex) notePaperTex = Resources.Load<Texture2D>("Notebook/Note");

            objectiveStyle ??= new GUIStyle(GUI.skin.label)
            {
                font = InterfaceFonts.Regular,
                fontSize = 15,
                normal = { textColor = new Color(0.92f, 0.90f, 0.84f, 0.95f) }
            };
            panelStyle ??= new GUIStyle(GUI.skin.box)
            {
                font = InterfaceFonts.Regular,
                padding = new RectOffset(22, 22, 18, 18),
                normal = { background = darkTex, textColor = new Color(0.9f, 0.89f, 0.84f) }
            };
            titleStyle ??= new GUIStyle(GUI.skin.label)
            {
                font = InterfaceFonts.Regular,
                fontSize = 22,
                fontStyle = FontStyle.Normal,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.93f, 0.91f, 0.85f) }
            };
            noteTitleStyle ??= new GUIStyle(GUI.skin.label)
            {
                font = diaryFont,
                fontSize = 36,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = new Color(0.18f, 0.16f, 0.14f) }
            };
            noteBodyStyle ??= new GUIStyle(GUI.skin.label)
            {
                font = noteFont,
                fontSize = 26,
                wordWrap = true,
                richText = false,
                normal = { textColor = new Color(0.16f, 0.15f, 0.13f) }
            };
            noteFooterStyle ??= new GUIStyle(GUI.skin.label)
            {
                font = noteFont,
                fontSize = 20,
                wordWrap = true,
                normal = { textColor = new Color(0.32f, 0.28f, 0.24f) }
            };
            childBodyStyle ??= new GUIStyle(GUI.skin.label)
            {
                font = childScriptFont ? childScriptFont : noteFont,
                fontSize = 28,
                wordWrap = false,
                richText = false,
                alignment = TextAnchor.LowerLeft,
                normal = { textColor = new Color(0.21f, 0.25f, 0.36f) }
            };
            // The locked pointer sits mid-screen, and the default skin turns hovered ink white.
            foreach (var ink in new[] { titleStyle, noteTitleStyle, noteBodyStyle, noteFooterStyle, childBodyStyle })
                ink.hover.textColor = ink.normal.textColor;
        }

        private void DrawShadowLabel(Rect r, string text, GUIStyle style, float alpha)
        {
            var prev = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, alpha * 0.65f);
            GUI.Label(new Rect(r.x + 1, r.y + 1, r.width, r.height), text, style);
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.Label(r, text, style);
            GUI.color = prev;
        }

        private static System.Collections.Generic.List<string> WrapToLines(string text, GUIStyle style, float maxWidth)
        {
            var result = new System.Collections.Generic.List<string>();
            if (string.IsNullOrEmpty(text)) return result;
            foreach (string rawPara in text.Replace("\r", "").Split('\n'))
            {
                string para = rawPara.Trim();
                if (para.Length == 0) { result.Add(""); continue; }
                string[] words = para.Split(' ');
                string line = "";
                for (int i = 0; i < words.Length; i++)
                {
                    if (words[i].Length == 0) continue;
                    string candidate = line.Length == 0 ? words[i] : line + " " + words[i];
                    if (line.Length == 0 || style.CalcSize(new GUIContent(candidate)).x <= maxWidth)
                        line = candidate;
                    else
                    {
                        result.Add(line);
                        line = words[i];
                    }
                }
                if (line.Length > 0) result.Add(line);
            }
            return result;
        }

        private static string CleanEnvelopeBody(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            var cleanedLines = new System.Collections.Generic.List<string>();
            foreach (string rawLine in raw.Replace("\r", "").Split('\n'))
            {
                string trimmed = rawLine.Trim();
                if (trimmed.StartsWith("На обороте", System.StringComparison.OrdinalIgnoreCase)) continue;
                trimmed = trimmed.Replace("«", "").Replace("»", "").Trim();
                if (trimmed.Length > 0) cleanedLines.Add(trimmed);
            }
            string joined = string.Join("\n", cleanedLines);
            const string targetSplit = "найди дом. Я оставила";
            if (cleanedLines.Count == 1 && joined.Contains(targetSplit))
                joined = joined.Replace(targetSplit, "найди дом.\nЯ оставила");
            return joined;
        }

        private static float ChildHash01(int seed)
        {
            unchecked
            {
                uint h = (uint)seed * 747796405u + 2891336453u;
                h = ((h >> ((int)(h >> 28) + 4)) ^ h) * 277803737u;
                h = (h >> 22) ^ h;
                return (h & 0x00FFFFFFu) / 16777215f;
            }
        }

        private static void DrawChildHandLine(float x, float ruleY, float rowH, string line, GUIStyle style, int seed)
        {
            if (string.IsNullOrEmpty(line)) return;
            float spaceW = Mathf.Max(8f, style.CalcSize(new GUIContent(" ")).x * 1.25f);
            float cursorX = x;
            int len = line.Length;
            Color prevColor = GUI.color;
            Matrix4x4 prevMatrix = GUI.matrix;

            for (int i = 0; i < len; i++)
            {
                char ch = line[i];
                int h = seed * 997 + i * 31;
                if (ch == ' ')
                {
                    cursorX += spaceW * (0.85f + 0.40f * ChildHash01(h + 7));
                    continue;
                }

                string s = ch.ToString();
                float cw = Mathf.Max(2f, style.CalcSize(new GUIContent(s)).x);
                bool isPunct = ch == '.' || ch == ',' || ch == '-' || ch == '—';
                float jitterScale = isPunct ? 0.4f : 1f;

                float progress = len > 1 ? (float)i / (len - 1) : 0f;
                float drift = (progress - 0.35f) * rowH * (seed == 1 ? -0.045f : 0.035f);
                float dy = (ChildHash01(h + 1) * 2f - 1f) * (rowH * 0.075f) * jitterScale + drift;
                float angle = (ChildHash01(h + 2) * 2f - 1f) * 8.5f * jitterScale;
                float sx = 1f + (0.86f + ChildHash01(h + 3) * 0.30f - 1f) * jitterScale;
                float sy = 1f + (0.84f + ChildHash01(h + 4) * 0.34f - 1f) * jitterScale;
                float alpha = 0.68f + ChildHash01(h + 5) * 0.30f;

                Rect cr = new Rect(cursorX, ruleY - rowH + dy, cw + 10f, rowH);
                Vector2 pivot = new Vector2(cr.x + cw * 0.5f, cr.y + rowH * 0.72f);

                GUI.matrix = prevMatrix;
                GUIUtility.RotateAroundPivot(angle, pivot);
                GUIUtility.ScaleAroundPivot(new Vector2(sx, sy), pivot);

                GUI.color = new Color(1f, 1f, 1f, alpha * 0.26f);
                GUI.Label(new Rect(cr.x + 0.9f, cr.y + 0.6f, cr.width, cr.height), s, style);
                GUI.color = new Color(1f, 1f, 1f, alpha);
                GUI.Label(cr, s, style);

                cursorX += cw * (0.93f + ChildHash01(h + 6) * 0.16f);
            }

            GUI.matrix = prevMatrix;
            GUI.color = prevColor;
        }

        private static void DrawFadedAliceSignature(float rightX, float ruleY, float rowH, GUIStyle baseStyle)
        {
            string signature = HudEnglish ? "— Alice" : "— Элис";
            float[] alphas = { 0.30f, 0f, 0.42f, 0.23f, 0.13f, 0.06f };

            var sigStyle = new GUIStyle(baseStyle)
            {
                fontSize = Mathf.Max(14, Mathf.RoundToInt(rowH * 0.54f)),
                alignment = TextAnchor.LowerLeft,
                wordWrap = false,
                padding = new RectOffset(0, 0, 0, Mathf.RoundToInt(rowH * 0.09f)),
                normal = { textColor = new Color(0.24f, 0.28f, 0.39f) }
            };

            float[] widths = new float[signature.Length];
            float totalW = 0f;
            for (int i = 0; i < signature.Length; i++)
            {
                string ch = signature[i].ToString();
                float cw = sigStyle.CalcSize(new GUIContent(ch)).x;
                if (signature[i] == ' ') cw = Mathf.Max(5f, cw * 0.95f);
                widths[i] = cw;
                totalW += cw;
            }

            float startX = rightX - totalW;
            Color prevColor = GUI.color;
            Matrix4x4 prevMatrix = GUI.matrix;

            Vector2 linePivot = new Vector2(startX + totalW * 0.5f, ruleY - rowH * 0.25f);
            float cursorX = startX;
            for (int i = 0; i < signature.Length; i++)
            {
                float a = i < alphas.Length ? alphas[i] : 0.05f;
                if (a > 0f && signature[i] != ' ')
                {
                    int h = 4201 + i * 37;
                    bool isCapE = signature[i] is 'Э' or 'A';
                    float dy = (ChildHash01(h + 1) * 2f - 1f) * (rowH * 0.055f);
                    float angle = (ChildHash01(h + 2) * 2f - 1f) * 7f;
                    float sx = isCapE ? 1.12f : (0.88f + ChildHash01(h + 3) * 0.28f);
                    float sy = isCapE ? 1.16f : (0.88f + ChildHash01(h + 4) * 0.28f);

                    Rect cr = new Rect(cursorX, ruleY - rowH + dy, widths[i] + 10f, rowH);
                    Vector2 charPivot = new Vector2(cr.x + widths[i] * 0.5f, cr.y + rowH * 0.72f);

                    GUI.matrix = prevMatrix;
                    GUIUtility.RotateAroundPivot(-2.4f, linePivot);
                    GUIUtility.RotateAroundPivot(angle, charPivot);
                    GUIUtility.ScaleAroundPivot(new Vector2(sx, sy), charPivot);

                    string s = signature[i].ToString();
                    GUI.color = new Color(1f, 1f, 1f, a * 0.25f);
                    GUI.Label(new Rect(cr.x + 0.8f, cr.y + 0.5f, cr.width, cr.height), s, sigStyle);
                    GUI.color = new Color(1f, 1f, 1f, a);
                    GUI.Label(cr, s, sigStyle);
                }
                cursorX += widths[i];
            }

            GUI.matrix = prevMatrix;
            GUI.color = prevColor;
        }

        private void LateUpdate()
        {
            if (notebookOpen && !Application.isBatchMode) notebookView.PrepareFrame();
            RefreshHud();
        }

        private void OnGUI()
        {
            if (Application.isBatchMode || MainMenuSession.IsMenuBlockingGameplay) return;
            DrawWhiteout();
            if (notebookOpen)
            {
                notebookView.Draw();
                return;
            }
            EnsureStyles();

            if (titleCardActive)
            {
                var previous = GUI.color;
                float opacity = titleFade * Mathf.Clamp01(Mathf.Min(5.5f - titleCardTimer, titleCardTimer) * 1.45f);
                GUI.color = new Color(1, 1, 1, opacity * .62f);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), darkTex);
                GUI.color = new Color(1, 1, 1, opacity);
                var title = new GUIStyle(titleStyle) { fontSize = Mathf.Clamp(Screen.width / 32, 22, 62) };
                float ty = Screen.height * 0.41f;
                GUI.Label(new Rect(0, ty, Screen.width, title.fontSize * 1.5f), HudEnglish ? "W H E R E   W E   W E R E   F O R G O T T E N" : "Т А М,  Г Д Е  Н А С  З А Б Ы Л И", title);
                float lineW = Mathf.Min(420f, Screen.width * 0.42f);
                GUI.DrawTexture(new Rect((Screen.width - lineW) * 0.5f, ty + title.fontSize * 1.42f, lineW, 1f), hairlineTex);
                float subOp = titleFade * Mathf.Clamp01(Mathf.Min(4.6f - titleCardTimer, titleCardTimer - 0.7f) * 1.2f);
                if (subOp > 0.01f)
                {
                    GUI.color = new Color(1, 1, 1, subOp * 0.85f);
                    var chStyle = new GUIStyle(objectiveStyle) { font = diaryFont, fontSize = Mathf.Clamp(Screen.width / 46, 18, 30), alignment = TextAnchor.MiddleCenter };
                    GUI.Label(new Rect(0, ty + title.fontSize * 1.55f, Screen.width, 40f), HudEnglish ? titleEn : titleRu, chStyle);
                }
                GUI.color = previous;
                return;
            }

            if (school) school.DrawPage(diaryFont);

            // Aged paper envelope / note reader overlay
            if (noteOpen)
            {
                var prev = GUI.color;
                GUI.color = new Color(.83f, .94f, 1f, .65f);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), darkTex);
                GUI.color = prev;

                const float aspect = 616f / 550f;
                float h = Mathf.Min(780f, Screen.height * .76f);
                float w = Mathf.Min(h * aspect, Screen.width - 80f);
                h = w / aspect;
                Rect r = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.48f, w, h);
                var sheetMatrix = GUI.matrix;
                float angle = Mathf.SmoothStep(0, 1, turnNote) * Mathf.PI;
                GUIUtility.RotateAroundPivot(2.4f * Mathf.Sin(angle), r.center);
                GUIUtility.ScaleAroundPivot(new Vector2(Mathf.Max(.006f, Mathf.Abs(Mathf.Cos(angle))), 1), r.center);
                if (turnNote >= .5f)
                {
                    if (!envelopeArt) envelopeArt = Resources.Load<Texture2D>("Notebook/Envelope");
                    var face = new Rect(r.x, r.center.y - w * .342f, w, w * .684f);
                    // Envelope is authored at 1200 x 820, imported at power-of-two dimensions.
                    GUI.DrawTexture(face, envelopeArt, ScaleMode.StretchToFill);
                    GUI.matrix = sheetMatrix;
                    if (HudEnglish) DrawShadowLabel(new Rect(0, face.yMax + 2, Screen.width, 36), "To Daniel  ·  Veil",
                        new GUIStyle(objectiveStyle) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.Clamp(Screen.height / 46, 15, 25) }, .95f);
                    DrawNoteHint(r, true);
                    return;
                }
                if (notePaperTex) GUI.DrawTexture(r, notePaperTex, ScaleMode.StretchToFill);
                else GUI.Box(r, GUIContent.none, panelStyle);

                float rowH = h * 0.16f;
                float tx = r.x + w * 0.105f;
                float textW = w * 0.79f;

                // Line 1 (0.3327): Title seated directly on the first printed rule below the masking tape
                var tStyle = new GUIStyle(noteTitleStyle)
                {
                    fontSize = Mathf.Max(14, Mathf.RoundToInt(rowH * 0.54f)),
                    alignment = TextAnchor.LowerLeft,
                    wordWrap = false,
                    padding = new RectOffset(0, 0, 0, Mathf.RoundToInt(rowH * 0.08f))
                };
                bool isEnvelope = (!string.IsNullOrEmpty(currentNote.NoteId) &&
                                   currentNote.NoteId.ToLowerInvariant().Contains("envelope")) ||
                                  (!string.IsNullOrEmpty(currentNote.Body) &&
                                   currentNote.Body.Contains("На обороте"));

                string noteTitle = HudEnglish && isEnvelope ? "Envelope" : currentNote.Title;
                while (tStyle.fontSize > 14 && tStyle.CalcSize(new GUIContent(noteTitle)).x > textW) tStyle.fontSize--;
                GUI.Label(new Rect(tx, r.y + h * 0.3327f - rowH, textW, rowH), noteTitle, tStyle);
                if (isEnvelope)
                {
                    // Lines 2-3 (0.4927, 0.6527): Childlike handwritten message without narrator prefix/quotes
                    string cleanBody = CleanEnvelopeBody(currentNote.Body);
                    if (HudEnglish && cleanBody == NotebookContent.Envelope)
                        cleanBody = "If they forget me, find the house.\nI left something for you.";
                    int bodySize = Mathf.Max(14, Mathf.RoundToInt(rowH * 0.48f));
                    var cStyle = new GUIStyle(childBodyStyle)
                    {
                        fontSize = bodySize,
                        alignment = TextAnchor.LowerLeft,
                        wordWrap = false,
                        padding = new RectOffset(0, 0, 0, Mathf.RoundToInt(rowH * 0.09f))
                    };
                    float wrapW = textW * 0.88f;
                    var lines = WrapToLines(cleanBody, cStyle, wrapW);
                    while (lines.Count > 2 && bodySize > 12)
                    {
                        bodySize -= 2;
                        cStyle.fontSize = bodySize;
                        lines = WrapToLines(cleanBody, cStyle, wrapW);
                    }
                    float[] envelopeRuleYs = { 0.4927f, 0.6527f };
                    for (int i = 0; i < lines.Count && i < envelopeRuleYs.Length; i++)
                        DrawChildHandLine(tx, r.y + h * envelopeRuleYs[i], rowH, lines[i], cStyle, i + 1);

                    // Line 4 (0.8127): Progressively faded signature of Alice (canon-safe before Г01.04)
                    DrawFadedAliceSignature(tx + textW - w * 0.055f, r.y + h * 0.8127f, rowH, cStyle);
                }
                else
                {
                    // Lines 2-4 (0.4927, 0.6527, 0.8127): Wrapped body lines mapped 1-to-1 onto printed rules
                    int bodySize = Mathf.Max(14, Mathf.RoundToInt(rowH * 0.40f));
                    var bStyle = new GUIStyle(noteBodyStyle)
                    {
                        fontSize = bodySize,
                        alignment = TextAnchor.LowerLeft,
                        wordWrap = false,
                        padding = new RectOffset(0, 0, 0, Mathf.RoundToInt(rowH * 0.10f))
                    };
                    var lines = WrapToLines(currentNote.Body, bStyle, textW);
                    while (lines.Count > 3 && bodySize > 12)
                    {
                        bodySize -= 2;
                        bStyle.fontSize = bodySize;
                        lines = WrapToLines(currentNote.Body, bStyle, textW);
                    }
                    float[] ruleYs = { 0.4927f, 0.6527f, 0.8127f };
                    for (int i = 0; i < lines.Count && i < ruleYs.Length; i++)
                        GUI.Label(new Rect(tx, r.y + h * ruleYs[i] - rowH, textW, rowH), lines[i], bStyle);

                    if (!string.IsNullOrEmpty(currentNote.Footer))
                    {
                        var fStyle = new GUIStyle(noteFooterStyle)
                        {
                            fontSize = Mathf.Max(12, Mathf.RoundToInt(rowH * 0.28f)),
                            alignment = TextAnchor.MiddleLeft
                        };
                        GUI.Label(new Rect(tx, r.y + h * 0.825f, textW, rowH * 0.52f), currentNote.Footer, fStyle);
                    }
                }

                GUI.matrix = sheetMatrix;
                DrawNoteHint(r, isEnvelope);
            }
        }

        void DrawNoteHint(Rect rect, bool canTurn)
        {
            var style = new GUIStyle(objectiveStyle) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.Clamp(Screen.height / 46, 15, 25) };
            string turn = canTurn ? HudEnglish ? "[R]  Turn over      " : "[R]  Перевернуть      " : "";
            DrawShadowLabel(new Rect(0, rect.yMax + 6, Screen.width, 38), turn +
                (HudEnglish ? "[E / Esc]  Put away" : "[E / Esc]  Убрать письмо"), style, .95f);
        }
    }
}
