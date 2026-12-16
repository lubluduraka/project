#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using MistAndEcho.Core;
using MistAndEcho.Evidence;
using MistAndEcho.Interaction;
using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using MistAndEcho.Player;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MistAndEcho.Shore
{
    // Temporary stage, only in an empty Play Mode scene. No startup hooks or player slot writes.
    public sealed partial class CabinPreview : MonoBehaviour
    {
        const string Menu = "Tools/Mist & Echo/TASK-39/";
        static string Slot => Path.Combine(Application.temporaryCachePath, "Task39-Cabin.json");
        [MenuItem(Menu + "New RU")] static void Russian() => Launch("ru", false);
        [MenuItem(Menu + "New EN")] static void English() => Launch("en", false);
        [MenuItem(Menu + "Continue")] static void Resume() => Launch(null, true);

        static void Launch(string language, bool resume)
        {
            if (!Application.isPlaying || SceneManager.sceneCount != 1 || SceneManager.GetActiveScene().rootCount != 0)
            {
                Debug.LogWarning("TASK-39: File > New Scene > Empty, then Play.");
                return;
            }
            var progress = resume ? SaveSystem.Read(SceneLoader.Shore, Slot) :
                new GameStateManager { currentScene = SceneLoader.Shore };
            if (progress == null) { Debug.LogWarning("TASK-39: no preview checkpoint."); return; }
            if (!resume) progress.Solve(StoryFactIds.Rescued);
            var preview = new GameObject("Cabin • TASK-39").AddComponent<CabinPreview>();
            preview.Build(progress, language ?? SessionState.GetString(Menu, "ru"));
            SessionState.SetString(Menu, LocalizationService.CurrentLanguage);
            progress.ProgressChanged += preview.Save;
            preview.Save();
        }

        static T Load<T>(string path) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>("Assets/_Game/" + path);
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
        NoteReaderUI reader;
        TMP_Text subtitle;
        Image panel, blink;
        Volume blur;
        CabinPoint nearby;
        float pitch, yaw;
        int closedFrame = -1;
        readonly Vector3 bed = new(0, .88f, -2.45f);
        readonly Vector3 start = new(0, .04f, -1.05f);

        void Save() => SaveSystem.Write(state, Slot);

        public void Build(GameStateManager progress, string language)
        {
            state = progress;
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
            owned.Add(dof);
            dof.mode.Override(DepthOfFieldMode.Gaussian);
            dof.gaussianStart.Override(.1f);
            dof.gaussianEnd.Override(.4f);
            dof.gaussianMaxRadius.Override(1.5f);

            var actor = Child("Rye", start);
            var motor = actor.AddComponent<CharacterController>();
            motor.height = 1.65f;
            motor.center = Vector3.up * .825f;
            motor.radius = .23f;
            player = actor.AddComponent<ThirdPersonMover>();
            player.SetCameraTransform(eye.transform);
            var pocket = actor.AddComponent<EvidenceInventory>();
            var letter = Load<EvidenceItemSO>("ScriptableObjects/Evidence/EV_BurnedLetter_Part1.asset");
            pocket.catalog = new[] { letter };
            if (!pocket.ImportIds(progress.itemIds)) throw new System.InvalidOperationException("Not a cabin preview slot.");
            var channel = ScriptableObject.CreateInstance<BoolEventChannelSO>();
            owned.Add(channel);
            player.SetUIOverlayChannel(channel);
            BuildUI(channel);
            sequence = gameObject.AddComponent<CabinSequence>();
            sequence.Begin(progress, pocket, letter, player, reader,
                Load<ReadableNoteSO>("ScriptableObjects/Dialogue/Note_BurnedLetter_Part1.asset"));
            Furnish();
        }

        void BuildUI(BoolEventChannelSO channel)
        {
            var canvas = Child("Cabin UI", Vector3.zero).AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1024, 576);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            // Configure before OnEnable so this preview never enables Player's shared Interact action.
            canvas.gameObject.SetActive(false);
            var card = Instantiate(Load<GameObject>("Prefabs/UI/PF_NoteReaderUI.prefab"), canvas.transform);
            reader = card.GetComponentInChildren<NoteReaderUI>(true);
            reader.Configure(null, channel);
            canvas.gameObject.SetActive(true);
            reader.BodyText.fontSize = 26;
            reader.FooterText.fontSize = 20;
            reader.NoteClosed += () => closedFrame = Time.frameCount;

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
            panel = Strip("Caption", canvas.transform, .025f, .245f);
            panel.color = Palette.ShadowCool * new Color(1, 1, 1, .92f);
            subtitle = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            subtitle.transform.SetParent(panel.transform, false);
            subtitle.rectTransform.anchorMin = Vector2.zero;
            subtitle.rectTransform.anchorMax = Vector2.one;
            subtitle.rectTransform.sizeDelta = new Vector2(-40, -8);
            subtitle.font = reader.BodyText.font;
            subtitle.alignment = TextAlignmentOptions.Center;
            subtitle.fontSize = 26;
            subtitle.color = Palette.HeroSecondary;
            blink = Strip("Blink", canvas.transform, 0, 1);
        }

        void Update()
        {
            var keys = Keyboard.current;
            if (keys == null || reader.IsOpen || closedFrame == Time.frameCount) return;
            bool next = keys.eKey.wasPressedThisFrame;
            if (sequence.Phase == CabinPhase.Choice)
            {
                if (keys.digit1Key.wasPressedThisFrame) sequence.Choose(false);
                else if (keys.digit2Key.wasPressedThisFrame) sequence.Choose(true);
            }
            else if (sequence.Phase == CabinPhase.Walking)
            {
                float Axis(bool a, bool b) => (a ? 1 : 0) - (b ? 1 : 0);
                player.SetMoveInput(new Vector2(Axis(keys.dKey.isPressed, keys.aKey.isPressed),
                    Axis(keys.wKey.isPressed, keys.sKey.isPressed)));
                var mouse = Mouse.current;
                var look = mouse != null && mouse.rightButton.isPressed ? mouse.delta.ReadValue() * .15f : Vector2.zero;
                yaw += look.x + Axis(keys.rightArrowKey.isPressed, keys.leftArrowKey.isPressed) * 90 * Time.deltaTime;
                pitch = Mathf.Clamp(pitch - look.y + Axis(keys.downArrowKey.isPressed, keys.upArrowKey.isPressed) * 70 * Time.deltaTime, -65, 75);
                if (next && nearby) nearby.Interact(new PlayerContext(player.gameObject, eye.transform, null, player));
            }
            else if (next) sequence.Advance();
            else if (keys.escapeKey.wasPressedThisFrame && sequence.Phase == CabinPhase.Inspecting)
                sequence.CloseInspection();
        }

        void LateUpdate()
        {
            var phase = sequence.Phase;
            float t = sequence.Elapsed;
            float fade = phase is CabinPhase.Morning or CabinPhase.Noon ? Mathf.Clamp01((t - 3.55f) / .45f) : 0;
            if (phase is CabinPhase.Noon or CabinPhase.Rain) fade += Mathf.Clamp01(1 - t * 2);
            blink.color = Palette.ShadowCool * new Color(1, 1, 1, fade);
            string caption = sequence.Line == null ? "" : Text(sequence.Line);
            var view = eye.transform;
            view.SetPositionAndRotation(bed, Quaternion.identity);
            blur.weight = 0;
            nearby = null;
            switch (phase)
            {
                case CabinPhase.Choice:
                    caption += "\n[1] " + Text("alone") + "      [2] " + Text("waiting");
                    break;
                case CabinPhase.Conversation:
                    if (sequence.Line is "shelf" or "leg") view.LookAt(points.Find(p => p.target == CabinObject.Letter).transform);
                    caption += "\n" + Text("next");
                    break;
                case CabinPhase.Sitting:
                    view.position = Vector3.Lerp(bed, start + Vector3.up * 1.53f, Mathf.SmoothStep(0, 1, t / 2));
                    view.rotation = Quaternion.Euler(28 * Mathf.Sin(Mathf.PI * t / 2), 0, 0);
                    break;
                case CabinPhase.Walking:
                    view.SetPositionAndRotation(player.transform.position + Vector3.up * 1.53f, Quaternion.Euler(pitch, yaw, 0));
                    float best = .73f;
                    foreach (var point in points)
                    {
                        Vector3 offset = point.transform.position - view.position;
                        float alignment = Vector3.Dot(view.forward, offset.normalized);
                        if (offset.magnitude > 2.15f || alignment <= best) continue;
                        nearby = point;
                        best = alignment;
                    }
                    caption = nearby ? "[E] " + nearby.GetPromptText() : Text(sequence.EveningReady ? "help" : "walk");
                    break;
                case CabinPhase.Inspecting:
                case CabinPhase.Reading:
                    var focus = points.Find(p => p.target == sequence.Focus).transform;
                    float distance = sequence.Focus switch
                    {
                        CabinObject.Glasses => 1.28f,
                        CabinObject.Map => .88f,
                        CabinObject.Lighter => .4f,
                        _ => .63f
                    };
                    view.position = focus.position + focus.forward * distance;
                    view.LookAt(focus);
                    if (sequence.Focus == CabinObject.Glasses && sequence.Line == "april")
                        blur.weight = Mathf.Clamp01((1.5f - t) * 3);
                    caption += "\n" + Text("next");
                    break;
            }
            panel.gameObject.SetActive(!reader.IsOpen && caption.Length > 0);
            subtitle.text = caption;
            Stage(phase, t);
        }

        void OnDestroy()
        {
            if (state == null) return;
            state.ProgressChanged -= Save;
            LocalizationService.RegisterTables(oldStrings, oldTextures);
            LocalizationService.SetLanguage(oldLanguage, false);
            foreach (var resource in owned) if (resource) Destroy(resource);
        }
    }
}
#endif
