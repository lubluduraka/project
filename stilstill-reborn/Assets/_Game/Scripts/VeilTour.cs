#if UNITY_EDITOR
using System.IO;
using MistAndEcho.Core;
using MistAndEcho.Narrative;
using MistAndEcho.Player;
using MistAndEcho.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

// A play-only component: never stored in the scene or included in a player.
[DefaultExecutionOrder(-200)]
public sealed class VeilTour : MonoBehaviour
{
    const string Menu = "Tools/Veil/Запустить осмотр (F1–F8)";
    const string ScenePath = "Assets/Scenes/Chapter01_Veil.unity";
    const string SlotKey = "VeilTour.Slot", Previous = "VeilTour.PreviousScene";
    static string Slot => SessionState.GetString(SlotKey, "");

    [MenuItem(Menu, true)]
    static bool Available() => !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling;

    [MenuItem(Menu)]
    static void Launch()
    {
        var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
        if (!scene || !Available()) return;
        SessionState.SetString(Previous, AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene) ?? "");
        SessionState.SetString(SlotKey, Path.Combine(Application.temporaryCachePath, $"veil-tour-{System.Guid.NewGuid():N}.json"));
        EditorSceneManager.playModeStartScene = scene;
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    static void Register()
    {
        // Reinstall the override on script reload, including while already playing.
        if (Slot.Length > 0) CheckpointSaveProbe.TestSavePath = Slot;
        EditorApplication.playModeStateChanged += ChangeMode;
    }

    static void ChangeMode(PlayModeStateChange mode)
    {
        var path = Slot;
        if (path.Length == 0) return;
        if (mode == PlayModeStateChange.EnteredPlayMode || mode == PlayModeStateChange.EnteredEditMode)
        {
            var previous = SessionState.GetString(Previous, "");
            EditorSceneManager.playModeStartScene = previous.Length == 0 ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
        }
        if (mode != PlayModeStateChange.EnteredEditMode) return;
        if (CheckpointSaveProbe.TestSavePath == path) CheckpointSaveProbe.TestSavePath = null;
        SessionState.EraseString(SlotKey);
        SessionState.EraseString(Previous);
        SaveSystem.Delete(path);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        if (Slot.Length == 0) return;
        CheckpointSaveProbe.TestSavePath = Slot;
        MainMenuSession.SkipMenuOnNextLoad = true;
        var host = new GameObject("Veil · Осмотр");
        DontDestroyOnLoad(host);
        host.AddComponent<VeilTour>();
    }

    static GameStateManager Preset(int n)
    {
        var s = new GameStateManager { currentScene = "Chapter01_Veil" };
        void Flags(params string[] flags) { foreach (var f in flags) s.SetStoryFlag(f); }
        if (n == 1) return s;
        Flags("IntroSeen", "LetterRead", "EnteredVillage");
        if (n == 2) return s;
        Flags("EnteredHouse");
        if (n == 3) return s;
        Flags("QUnlocked", "EchoCabinetOpened", "RadioPowered", "NoraStarted", "NoraFinished",
            "Chapter1Complete", "Chapter2Active", "BridgeCrossed");
        s.Solve("Q1_EchoCabinet");
        s.Solve("Ch1_RadioPowered");
        s.itemIds.Add("alice_drawing");
        s.schoolCheckpoint = "yard";
        if (n == 4) return s;
        Flags("SchoolYard", "SchoolEntered", "SchoolTokenRecovered", "SchoolDrawerOpened", "SchoolSurname",
            "SchoolClass", "SchoolSignature", "AliceConfirmed", "SchoolSwallow", "SchoolGateOpen", "SchoolClarity",
            "CampDestinationKnown", "SchoolTrail", "Chapter3Complete", "Chapter4Active", "CampEntered");
        s.Solve("Q4_SchoolRegister");
        s.Solve("Q5_SchoolGate");
        s.itemIds.AddRange(new[] { "school_token", "school_register" });
        s.schoolCheckpoint = "camp";
        s.campTrailSeconds = 38;
        s.campCheckpoint = "camp_board";
        if (n == 6) return s;
        Flags("CampBoardRead", "CampDiningSeen", "CampPierSeen", "CampFireSeen", "MikkelWhistleExposed",
            "MikkelWhistleRecovered", "CampSequenceSolved", "CampNotAbandonedHeard", "DockUnlocked");
        s.itemIds.Add("mikkel_whistle");
        s.campSeenOrder = s.campBoardSlots = "ACB";
        s.campBoardLinks = "KU";
        s.Solve("Q6_CampSequence");
        if (n == 8) Flags("BoathouseReached");
        s.campCheckpoint = n == 8 ? "boathouse" : "pier";
        return s;
    }

    ChapterOneController chapter;
    SimpleFollowCamera follow;
    Label hint;
    bool flying, hidden, pausedAudio;
    float scale;
    Pose original;
    int pending;

    void Update()
    {
        if (!chapter)
        {
            chapter = FindAnyObjectByType<ChapterOneController>();
            if (!chapter) return;
            follow = Camera.main.GetComponent<SimpleFollowCamera>();
            hint = null;
            // The ordinary village checkpoint is before the square, not at the arch.
            if (pending == 2)
            {
                var cc = chapter.mover.GetComponent<CharacterController>();
                cc.enabled = false;
                cc.transform.SetPositionAndRotation(new Vector3(1, .14f, 29), Quaternion.identity);
                chapter.mover.ResetVelocity();
                cc.enabled = true;
                follow.yaw = 0;
            }
            if (pending == 8)
            {
                chapter.mover.transform.rotation = Quaternion.Euler(0, 65, 0);
                follow.yaw = 65;
            }
            pending = 0;
        }
        if (pending != 0) return;
        if (hint == null) AddHint();
        var k = Keyboard.current;
        if (k == null || k.altKey.isPressed) return;
        if (k.f11Key.wasPressedThisFrame) { hidden = !hidden; RefreshHint(); }
        if (k.f10Key.wasPressedThisFrame)
        {
            if (flying) Land();
            else if (follow && follow.enabled && Time.timeScale > 0 && !MainMenuSession.IsMenuBlockingGameplay && !UIOverlayGate.IsLocked(chapter.overlay))
            {
                original = new Pose(follow.transform.position, follow.transform.rotation);
                pausedAudio = AudioListener.pause;
                scale = Time.timeScale;
                UIOverlayGate.Acquire(chapter.overlay, this);
                MainMenuSession.IsMenuBlockingGameplay = true;
                follow.enabled = false;
                AudioListener.pause = true;
                Time.timeScale = 0;
                flying = true;
                RefreshHint();
            }
        }
        if (flying) Fly(k);
    }

    // Seed after gameplay updates so the old scene can't autosave over the destination.
    void LateUpdate()
    {
        var k = Keyboard.current;
        if (!chapter || pending != 0 || k == null || k.altKey.isPressed || k.f9Key.wasPressedThisFrame) return;
        int n = k.f1Key.wasPressedThisFrame ? 1 : k.f2Key.wasPressedThisFrame ? 2 : k.f3Key.wasPressedThisFrame ? 3 :
            k.f4Key.wasPressedThisFrame ? 4 : k.f6Key.wasPressedThisFrame ? 6 : k.f7Key.wasPressedThisFrame ? 7 : k.f8Key.wasPressedThisFrame ? 8 : 0;
        if (n == 0 || Slot.Length == 0 || CheckpointSaveProbe.TestSavePath != Slot) return;
        Land();
        SaveSystem.Write(Preset(n), Slot);
        pending = n;
        Time.timeScale = 1;
        MainMenuSession.IsMenuBlockingGameplay = false;
        MainMenuSession.SkipMenuOnNextLoad = true;
        SceneManager.LoadScene(ScenePath);
    }

    void Fly(Keyboard k)
    {
        var eye = follow.transform;
        if (k.fKey.wasPressedThisFrame)
        {
            var player = chapter.mover.transform;
            var face = player.position + Vector3.up * 1.49f;
            eye.position = face + player.forward * .76f + Vector3.up * .05f;
            eye.LookAt(face);
            return;
        }
        var mouse = Mouse.current?.delta.ReadValue() ?? Vector2.zero;
        var angles = eye.eulerAngles;
        float pitch = Mathf.Clamp(Mathf.DeltaAngle(0, angles.x) - mouse.y * .12f, -89, 89);
        eye.rotation = Quaternion.Euler(pitch, angles.y + mouse.x * .12f, 0);
        var move = eye.forward * (k.wKey.ReadValue() - k.sKey.ReadValue()) + eye.right * (k.dKey.ReadValue() - k.aKey.ReadValue())
            + Vector3.up * (k.spaceKey.ReadValue() - k.ctrlKey.ReadValue());
        float speed = k.shiftKey.isPressed ? 12 : k.cKey.isPressed ? .35f : 3;
        eye.position += Vector3.ClampMagnitude(move, 1) * (speed * Mathf.Min(.1f, Time.unscaledDeltaTime));
    }

    void OnDisable() => Land();
    void Land()
    {
        if (!flying) return;
        flying = false;
        if (follow)
        {
            follow.transform.SetPositionAndRotation(original.position, original.rotation);
            follow.enabled = true;
        }
        if (chapter) UIOverlayGate.Release(chapter.overlay, this);
        MainMenuSession.IsMenuBlockingGameplay = false;
        AudioListener.pause = pausedAudio;
        Time.timeScale = scale;
        RefreshHint();
    }

    void AddHint()
    {
        var host = FindAnyObjectByType<MainMenuController>();
        if (!host || host.Root == null) return;
        hint = new Label { name = "veil-tour", pickingMode = PickingMode.Ignore };
        var style = hint.style;
        style.position = Position.Absolute;
        style.right = 30; style.top = 112;
        style.paddingTop = style.paddingBottom = 9;
        style.paddingLeft = style.paddingRight = 14;
        style.fontSize = 17;
        style.color = new Color(.96f, .86f, .68f);
        style.backgroundColor = new Color(.04f, .055f, .06f, .8f);
        host.Root.Add(hint);
        RefreshHint();
    }

    void RefreshHint()
    {
        if (hint == null) return;
        hint.style.display = hidden ? DisplayStyle.None : DisplayStyle.Flex;
        hint.text = flying ? "КАМЕРА   ·   F10 назад   ·   F11 скрыть\nWASD + мышь   ·   Пробел / Ctrl высота\nShift быстрее   ·   C медленнее\nF   ·   Лицо Даниэля" :
            "ОСМОТР   ·   Тестовый слот\nF1 Остановка    F2 Площадь\nF3 Дом Линд     F4 Школа\nF6 Лагерь          F7 Причал\nF8 Лодочный сарай\nF10 Камера       F11 Скрыть";
    }
}
#endif
