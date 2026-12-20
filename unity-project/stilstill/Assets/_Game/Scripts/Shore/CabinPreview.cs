using System.Collections.Generic;
#if UNITY_EDITOR
using System.IO;
using UnityEditor;
#endif
using MistAndEcho.Core;
using MistAndEcho.Evidence;
using MistAndEcho.Interaction;
using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using MistAndEcho.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MistAndEcho.Shore
{
    // The same set is used for New Game and for the additive editor previews.
    public sealed partial class CabinPreview : MonoBehaviour
    {
        internal const string Location = "Assets/_Game/Scenes/Prologue_Cabin.unity";
        bool previousCursorVisible;
        CursorLockMode previousCursorLock;
        Vector2 glance;
        string glanceLine;
        bool inStory;
        BoolEventChannelSO overlay;
        internal void EnterStory(GameStateManager progress, BoolEventChannelSO gate)
        {
            inStory = true;
            overlay = gate;
            Build(progress, LocalizationService.CurrentLanguage);
        }
#if UNITY_EDITOR
        void Awake()
        {
            // The additive set includes solid scenery. Hide the whole set until the cut.
            if (gameObject.scene.path == Location && FindAnyObjectByType<ShipwreckPreview>())
                gameObject.SetActive(false);
        }

        void Start()
        {
            if (state != null || gameObject.scene.path != Location || FindAnyObjectByType<PrologueRun>()) return;
            var run = new GameStateManager { currentScene = SceneLoader.Shore };
            run.Solve(StoryFactIds.Rescued);
            standaloneReel = SceneManager.sceneCount == 1;
            Build(run, "ru");
        }

        const string Menu = "Tools/Mist & Echo/TASK-39/";
        static string Slot => Path.Combine(Application.temporaryCachePath, "Task39-Cabin.json");
        [MenuItem(Menu + "New RU")] static void Russian() => Launch("ru", false);
        [MenuItem(Menu + "New EN")] static void English() => Launch("en", false);
        [MenuItem(Menu + "Continue")] static void Resume() => Launch(null, true);

        static void Launch(string language, bool resume, bool evening = false)
        {
            if (!Application.isPlaying || SceneManager.sceneCount != 1 || SceneManager.GetActiveScene().rootCount != 0)
            {
                Debug.LogWarning("Prologue: File > New Scene > Empty, then Play.");
                return;
            }
            var progress = resume ? SaveSystem.Read(SceneLoader.Shore, Slot) :
                new GameStateManager { currentScene = SceneLoader.Shore };
            if (progress == null) { Debug.LogWarning("TASK-39: no preview checkpoint."); return; }
            if (!resume) progress.Solve(StoryFactIds.Rescued);
            SceneManager.sceneLoaded += OnLoaded;
            try
            {
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(Location,
                    new LoadSceneParameters(LoadSceneMode.Additive));
            }
            catch
            {
                SceneManager.sceneLoaded -= OnLoaded;
                throw;
            }
            void OnLoaded(Scene scene, LoadSceneMode mode)
            {
                if (scene.path != Location) return;
                SceneManager.sceneLoaded -= OnLoaded;
                SceneManager.SetActiveScene(scene);
                var preview = scene.GetRootGameObjects()[0].GetComponent<CabinPreview>();
                preview.Build(progress, language ?? SessionState.GetString(Menu, "ru"));
                // Both menu previews start in an empty scene without a fallback camera.
                preview.standaloneReel=true;
                if (evening)
                {
                    preview.StartEvening();
                    return;
                }
                SessionState.SetString(Menu, LocalizationService.CurrentLanguage);
                progress.ProgressChanged += preview.Save;
                preview.Save();
            }
        }

        public void LinkSceneAssets() => art.Link();
#endif
        [SerializeField, HideInInspector] CabinArt art = new();
        T Load<T>(string path) where T : Object => art.Get<T>(path);
        static string Text(string key) => LocalizationService.GetText("cabin." + key);
        readonly List<Object> owned = new();
        readonly List<CabinPoint> points = new();
        GameStateManager state;
        LocalizedStringTableSO oldStrings;
        LocalizedTextureTableSO oldTextures;
        string oldLanguage;
        ThirdPersonMover player;
        Camera eye;
        CabinSequence sequence;
        TMP_FontAsset paperFont;
        TMP_Text subtitle;
        Image panel, blink;
        Volume blur;
        DepthOfField lens;
        CabinPoint nearby;
        float pitch, yaw;
        readonly Vector3 bed = new(0, .88f, -2.45f);
        readonly Vector3 start = new(0, .04f, -1.05f);

#if UNITY_EDITOR
        void Save() => SaveSystem.Write(state, Slot);
#endif

        public void Build(GameStateManager progress, string language)
        {
            state = progress;
            previousCursorLock = Cursor.lockState;
            previousCursorVisible = Cursor.visible;
            oldStrings = LocalizationService.ActiveStringTable;
            oldTextures = LocalizationService.ActiveTextureTable;
            oldLanguage = LocalizationService.CurrentLanguage;
            LocalizationService.RegisterTables(Load<LocalizedStringTableSO>("ScriptableObjects/Localization/LocalizationStrings.asset"),
                Load<LocalizedTextureTableSO>("ScriptableObjects/Localization/LocalizationTextures.asset"));
            LocalizationService.SetLanguage(language, false);
            eye = Child("Bed camera", bed).AddComponent<Camera>();
            eye.nearClipPlane = .025f;
            eye.fieldOfView = 64;
            eye.clearFlags = CameraClearFlags.SolidColor;
            eye.backgroundColor = Palette.FogMist;
            eye.gameObject.AddComponent<AudioListener>();
            eye.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            blur = Child("Reading glasses", Vector3.zero).AddComponent<Volume>();
            blur.isGlobal = true;
            blur.weight = 0;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            owned.Add(profile);
            blur.sharedProfile = profile;
            var dof = profile.Add<DepthOfField>();
            lens=dof;
            owned.Add(dof);
            dof.mode.Override(DepthOfFieldMode.Gaussian);
            dof.gaussianStart.Override(.1f);
            dof.gaussianEnd.Override(.4f);
            dof.gaussianMaxRadius.Override(1.5f);

            look = new PrologueLook(eye,art);
            // The story keeps the pixel edges. The isolated art reel retains its close-up AA.
            var cameraData = eye.GetUniversalAdditionalCameraData();
            cameraData.antialiasing = inStory ? AntialiasingMode.None : AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            cameraData.antialiasingQuality = AntialiasingQuality.High;
            var actor = Child("Rye", start);
            var motor = actor.AddComponent<CharacterController>();
            motor.height = 1.65f;
            motor.center = Vector3.up * .825f;
            motor.radius = .23f;
            player = actor.AddComponent<ThirdPersonMover>();
            player.SetCameraTransform(eye.transform);
            pocket = actor.AddComponent<EvidenceInventory>();
            var letter = Load<EvidenceItemSO>("ScriptableObjects/Evidence/EV_BurnedLetter_Part1.asset");
            pocket.catalog = new[] { letter, Load<EvidenceItemSO>("ScriptableObjects/Evidence/EV_ColdLighter.asset"),
                Load<EvidenceItemSO>("ScriptableObjects/Evidence/EV_Key_ShoreGate.asset") };
            if (!pocket.ImportIds(progress.itemIds)) throw new System.InvalidOperationException("Not a cabin preview slot.");
            BuildUI();
            sequence = gameObject.AddComponent<CabinSequence>();
            if (inStory && progress.Solved(StoryFactIds.RoundStarted)) sequence.enabled = false;
            else sequence.Begin(progress, pocket, letter, player);
            Furnish();
            if (inStory && !sequence.enabled)
            {
                StartEvening();
                BeginWatch();
            }
        }

        void BuildUI()
        {
            var canvas = Child("Cabin UI", Vector3.zero).AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1024, 576);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            paperFont = Load<GameObject>("Prefabs/UI/PF_NoteReaderUI.prefab")
                .GetComponentInChildren<NoteReaderUI>(true).BodyText.font;

            Image Strip(string name, Transform parent, float from, float to)
            {
                var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                image.transform.SetParent(parent, false);
                image.rectTransform.anchorMin = new Vector2(0, from);
                image.rectTransform.anchorMax = new Vector2(1, to);
                image.rectTransform.sizeDelta = Vector2.zero;
                image.color = Palette.ShadowCool;
                return image;
            }
            panel = Strip("Caption", canvas.transform, 0, .34f);
            look.Caption(panel);
            subtitle = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            subtitle.transform.SetParent(panel.transform, false);
            subtitle.rectTransform.anchorMin = new(.062f, .025f);
            subtitle.rectTransform.anchorMax = new(.938f, .65f);
            subtitle.rectTransform.sizeDelta = new Vector2(-40, -8);
            subtitle.font = paperFont;
            subtitle.alignment = TextAlignmentOptions.Center;
            subtitle.fontSize = 26;
            subtitle.enableAutoSizing = true;
            subtitle.fontSizeMax = 26;
            subtitle.fontSizeMin = 18;
            subtitle.lineSpacing = 4;
            subtitle.raycastTarget = false;
            subtitle.color = Palette.HeroSecondary;
            blink = Strip("Blink", canvas.transform, 0, 1);
        }

        void CursorMode(bool lookAround)
        {
            if (Application.isBatchMode || !Application.isFocused) return;
            var target = lookAround ? CursorLockMode.Locked : previousCursorLock;
            if (target != Cursor.lockState) Cursor.lockState = target;
            Cursor.visible = !lookAround && previousCursorVisible;
        }

        void Glance(string line, bool allowed)
        {
            if (!allowed || line != glanceLine) glance = Vector2.zero;
            glanceLine = line;
            CursorMode(allowed || (eveningShot<0 && sequence.Phase==CabinPhase.Walking));
            if (!allowed || Mouse.current == null) return;
            Vector2 delta = Mouse.current.delta.ReadValue()*.098f;
            glance.x = Mathf.Clamp(glance.x+delta.x,-14,14);
            glance.y = Mathf.Clamp(glance.y-delta.y,-8,8);
            eye.transform.localRotation *= Quaternion.Euler(glance.y,glance.x,0);
        }

        bool Blocked => Time.timeScale <= 0 || UIOverlayGate.IsLocked(overlay) ||
            UIOverlayGate.GetLastReleaseFrame(overlay) == Time.frameCount;

        bool audioPaused;
        void Update()
        {
            bool paused=Blocked;
            if (audioPaused!=paused)
            {
                audioPaused=paused;
                if (paused) { radio.Pause(); weather.Pause(); }
                else { radio.UnPause(); weather.UnPause(); }
            }
            if (paused || inStory && SceneLoader.IsLoading) { focusTime=0; return; }
            var keys = Keyboard.current;
            if (keys == null) return;
#if UNITY_EDITOR
            if (keys.f12Key.wasPressedThisFrame) { SkipCurrentScene(); return; }
#endif
            bool next = keys.eKey.wasPressedThisFrame;
            if (watch != Watch.None) { WatchInput(keys,next); return; }
            if (eveningShot >= 0)
            {
                if (next) NextEveningShot();
                return;
            }
            if (sequence.Phase == CabinPhase.Choice)
            {
                if (keys.digit1Key.wasPressedThisFrame) sequence.Choose(false);
                else if (keys.digit2Key.wasPressedThisFrame) sequence.Choose(true);
            }
            else if (sequence.Phase == CabinPhase.Walking)
            {
                if (sequence.EveningReady && keys.fKey.wasPressedThisFrame) { StartEvening(); return; }
                float Axis(bool a, bool b) => (a ? 1 : 0) - (b ? 1 : 0);
                player.SetMoveInput(new Vector2(Axis(keys.dKey.isPressed, keys.aKey.isPressed),
                    Axis(keys.wKey.isPressed, keys.sKey.isPressed)));
                var mouse = Mouse.current;
                var look = mouse != null ? mouse.delta.ReadValue() * .125f : Vector2.zero;
                yaw += look.x + Axis(keys.rightArrowKey.isPressed, keys.leftArrowKey.isPressed) * 90 * Time.deltaTime;
                pitch = Mathf.Clamp(pitch - look.y + Axis(keys.downArrowKey.isPressed, keys.upArrowKey.isPressed) * 70 * Time.deltaTime, -65, 75);
                if (next && nearby) nearby.Interact(new PlayerContext(player.gameObject, eye.transform, null, player));
            }
            else if (next) sequence.Advance();
            else if (keys.escapeKey.wasPressedThisFrame && sequence.Phase == CabinPhase.Inspecting)
                sequence.CloseInspection();
        }

#if UNITY_EDITOR
        // Only advance the active cinematic. Walking, choices, inspections and puzzles stay manual.
        void SkipCurrentScene()
        {
            switch (watch)
            {
                case Watch.None:
                    if (eveningShot < 0) sequence.SkipConversation();
                    else
                    {
                        eveningShot = inStory ? supperLines.Length - 1 : supperLines.Length + 4;
                        NextEveningShot();
                    }
                    break;
                case Watch.Dinner: case Watch.Questions: case Watch.Tea:
                    FinishDinner();
                    break;
                case Watch.Windows:
                    FinishWindows();
                    break;
                case Watch.Dream:
                    FinishDream();
                    break;
                case Watch.Goodbye:
                    FinishGoodbye();
                    break;
                // These shots complete in LateUpdate; render their final pose and normal exit.
                case Watch.Lighting: case Watch.Signal: case Watch.Shoes when dressing:
                    phaseStart = Time.time - 12f;
                    break;
                case Watch.Title:
                    SceneLoader.Request(SceneLoader.Shore, true);
                    break;
            }
        }
#endif

        void LateUpdate()
        {
            if (Blocked) return;
            if (watch != Watch.None) { WatchView(); return; }
            if (eveningShot >= 0)
            {
                FrameEvening();
                Glance(eveningShot<supperLines.Length ? supperLines[eveningShot] : null,
                    eveningShot is 4 or 5 or 6 or 7 or 9 or 10 or 12 or 13 or 14 or 15);
                return;
            }
            var phase = sequence.Phase;
            eye.fieldOfView = 64;
            float t = sequence.Elapsed;
            float fade = phase is CabinPhase.Morning or CabinPhase.Noon ? Mathf.Clamp01((t - 3.55f) / .45f) : 0;
            if (phase is CabinPhase.Noon or CabinPhase.Rain) fade += Mathf.Clamp01(1 - t * 2);
            if (phase == CabinPhase.Morning) fade += 1-Mathf.SmoothStep(0,1,t/.82f);
            blink.color = new Color(0,0,0,fade);
            string caption = sequence.Line == null ? "" : Text(sequence.Line);
            var view = eye.transform;
            view.SetPositionAndRotation(bed, Quaternion.identity);
            blur.weight = 0;
            nearby = null;
            switch (phase)
            {
                case CabinPhase.Choice:
                    caption += "\n" + ActionText("[1] " + Text("alone") + "      [2] " + Text("waiting"));
                    break;
                case CabinPhase.Conversation:
                    caption += NextLine();
                    break;
                case CabinPhase.Sitting:
                    view.position = Vector3.Lerp(SeatedEye, start + Vector3.up * 1.53f, Mathf.SmoothStep(0, 1, t / 2));
                    view.rotation = Quaternion.Euler(28 * Mathf.Sin(Mathf.PI * t / 2), 0, 0);
                    break;
                case CabinPhase.Walking:
                    view.SetPositionAndRotation(player.transform.position + Vector3.up * 1.53f, Quaternion.Euler(pitch, yaw, 0));
                    float best = .73f;
                    foreach (var point in points)
                    {
                        if (view.position.z >= 2.93f) break; // Nothing on the porch is an indoor inspection.
                        Vector3 offset = point.transform.position - view.position;
                        float alignment = Vector3.Dot(view.forward, offset.normalized);
                        if (offset.magnitude > 2.15f || alignment <= best) continue;
                        nearby = point;
                        best = alignment;
                    }
                    caption = nearby ? "[E] " + nearby.GetPromptText() : "";
                    if (sequence.EveningReady) caption += "\n" + ActionText("[F] " + Text("help"));
                    else if (!nearby) caption = Text("walk");
                    break;
                case CabinPhase.Inspecting:
                    var focus = points.Find(p => p.target == sequence.Focus).transform;
                    float distance = sequence.Focus switch
                    {
                        CabinObject.Glasses => 1.28f,
                        CabinObject.Map => .97f,
                        CabinObject.Lighter => .4f,
                        _ => .63f
                    };
                    view.position = focus.position + focus.forward * distance;
                    view.LookAt(focus);
                    if (sequence.Focus == CabinObject.Glasses && sequence.Line == "april")
                        blur.weight = Mathf.Clamp01((1.5f - t) * 3);
                    caption += NextLine();
                    break;
            }
            panel.gameObject.SetActive(caption.Length > 0);
            subtitle.text = caption;
            Stage(phase, t);
            FrameBed(phase, t);
            Glance(sequence.Line, (phase is CabinPhase.Conversation or CabinPhase.Choice) &&
                sequence.Line is not ("bow" or "swallow" or "shelf" or "pocket" or "leg" or "sorry"));
        }

        static string ActionText(string value) =>
            $"<size=83%><color={Palette.AccentWarmHex}>{value}</color></size>";

        static string NextLine() => "\n" + ActionText(Text("next"));

        void OnDestroy()
        {
            if (state == null) return;
            if (!Application.isBatchMode)
            {
                Cursor.lockState = previousCursorLock;
                Cursor.visible = previousCursorVisible;
            }
            RestoreMist();
            look?.Dispose();
#if UNITY_EDITOR
            state.ProgressChanged -= Save;
#endif
            if (!inStory)
            {
                LocalizationService.RegisterTables(oldStrings, oldTextures);
                LocalizationService.SetLanguage(oldLanguage, false);
            }
            foreach (var resource in owned) if (resource) Destroy(resource);
        }
    }
}
