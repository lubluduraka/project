using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using MistAndEcho.Core;
using MistAndEcho.Narrative;
using MistAndEcho.Player;
using MistAndEcho.UI;
using Unity.Profiling;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>
/// Операторский риг: играет в настоящем Play Mode виртуальной клавиатурой по командам из
/// Logs/Director/in.txt, снимает Game View и ведёт журнал субтитров, целей, пауз и FPS.
/// Всегда работает в одноразовом слоте сохранения. mechanics.json не открывается.
/// </summary>
[InitializeOnLoad]
public static class DirectorRig
{
    const string Dir = "Logs/Director", SlotKey = "DirectorRig.Slot", ScenePath = "Assets/Scenes/Chapter01_Veil.unity";
    static string In => Dir + "/in.txt";
    static string Done => Dir + "/done.txt";
    static string LogPath => Dir + "/log.txt";
    static readonly Stack<IEnumerator> stack = new();
    static Keyboard keyboard;
    static InputSettings oldSettings;
    static int frame = -1;
    static double nextPoll;
    static string lastSub = "", lastGoal = "";
    static float subSince, silenceStart;
    static int fpsFrames; static double fpsStart;
    static bool rolling;
    static ProfilerRecorder drawCalls, batches, setPass, tris;

    static DirectorRig()
    {
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged += Mode;
        if (Slot.Length > 0) CheckpointSaveProbe.TestSavePath = Slot;
    }

    static string Slot => SessionState.GetString(SlotKey, "");

    static void Log(string text)
    {
        Directory.CreateDirectory(Dir);
        string at = EditorApplication.isPlaying ? $"{Time.timeSinceLevelLoad,7:F1}s " : "   edit  ";
        File.AppendAllText(LogPath, at + text + "\n");
    }

    static void Mode(PlayModeStateChange mode)
    {
        if (Slot.Length == 0) return;
        if (mode == PlayModeStateChange.EnteredPlayMode)
        {
            OpenInput();
            keyboard = InputSystem.AddDevice<Keyboard>("DirectorKeys");
            keyboard.MakeCurrent();
            Application.runInBackground = true;
            Application.logMessageReceived += Record;
            drawCalls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            setPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
        }
        if (mode == PlayModeStateChange.ExitingPlayMode)
        {
            Application.logMessageReceived -= Record;
            if (keyboard != null) InputSystem.RemoveDevice(keyboard);
            InputSystem.settings = oldSettings ? oldSettings : Fresh();
            drawCalls.Dispose(); batches.Dispose(); setPass.Dispose(); tris.Dispose();
            stack.Clear();
        }
        if (mode == PlayModeStateChange.EnteredEditMode)
        {
            if (File.Exists(Slot)) File.Delete(Slot);
            if (CheckpointSaveProbe.TestSavePath == Slot) CheckpointSaveProbe.TestSavePath = null;
            SessionState.EraseString(SlotKey);
            EditorSceneManager.playModeStartScene = null;
            EditorUtility.audioMasterMute = SessionState.GetBool("DirectorRig.Mute", false);
            Finish("STOPPED");
        }
    }

    internal static InputSettings Fresh()
    {
        var clean = ScriptableObject.CreateInstance<InputSettings>();
        clean.hideFlags = HideFlags.HideAndDontSave;
        return clean;
    }

    // Редактор может вернуть свои настройки ввода уже после входа в Play Mode.
    static void OpenInput()
    {
        Application.runInBackground = true;
        // Чужой прогон мог оставить ввод без настроек. Начинаем с чистых, а не падаем каждый кадр.
        if (!InputSystem.settings) InputSystem.settings = Fresh();
        if (InputSystem.settings.backgroundBehavior == InputSettings.BackgroundBehavior.IgnoreFocus) return;
        var settings = Object.Instantiate(InputSystem.settings);
        settings.hideFlags = HideFlags.HideAndDontSave;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        oldSettings = InputSystem.settings;
        InputSystem.settings = settings;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        if (Slot.Length == 0) return;
        CheckpointSaveProbe.TestSavePath = Slot;
        MainMenuSession.SkipMenuOnNextLoad = !SessionState.GetBool("DirectorRig.Menu", false);
    }

    static void Record(string message, string trace, LogType type)
    {
        if (type is LogType.Error or LogType.Exception or LogType.Assert)
            Log($"!! {type}: {message}\n{string.Join("\n", trace.Split('\n').Take(6))}");
        else if (type == LogType.Warning) Log("warn: " + message);
    }

    static void Finish(string how)
    {
        Directory.CreateDirectory(Dir);
        File.WriteAllText(Done, how);
    }

    static void Tick()
    {
        if (EditorApplication.isPlaying && Slot.Length > 0) Observe();
        if (stack.Count == 0)
        {
            if (EditorApplication.timeSinceStartup < nextPoll) return;
            nextPoll = EditorApplication.timeSinceStartup + .15;
            if (!File.Exists(In) || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            // Переход в Play Mode и загрузка сцены: команда ждёт в файле, ничего не теряется.
            if (EditorApplication.isPlayingOrWillChangePlaymode && (!EditorApplication.isPlaying || Time.timeSinceLevelLoad < .5f)) return;
            string text = File.ReadAllText(In);
            File.Delete(In);
            if (File.Exists(Done)) File.Delete(Done);
            if (!EditorApplication.isPlaying) { EditCommand(text); return; }
            stack.Push(Script(text));
        }
        if (!EditorApplication.isPlaying || Time.frameCount == frame) return;
        frame = Time.frameCount;
        try
        {
            while (stack.Count > 0)
            {
                var top = stack.Peek();
                if (!top.MoveNext()) { if (stack.Count > 0) stack.Pop(); continue; }
                if (!EditorApplication.isPlaying) return;
                if (top.Current is IEnumerator child) { stack.Push(child); continue; }
                return;
            }
            Keys();
            Finish("OK");
        }
        catch (Exception ex)
        {
            stack.Clear(); glued = Array.Empty<Key>(); Keys();
            Log("FAILED " + ex.Message + " @ " + Where());
            Finish("FAILED " + ex.Message);
        }
    }

    static void EditCommand(string text)
    {
        var words = text.Trim().Split(new[] { ' ', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0 || words[0] != "play") { Finish("FAILED: not playing"); return; }
        string mode = words.Length > 1 ? words[1] : "new";
        GameViewSize(1920, 1080);
        File.WriteAllText(LogPath, "");
        string slot = Path.Combine(Application.temporaryCachePath, $"director-{Guid.NewGuid():N}.json");
        SessionState.SetString(SlotKey, slot);
        SessionState.SetBool("DirectorRig.Menu", mode == "menu");
        SessionState.SetBool("DirectorRig.Mute", EditorUtility.audioMasterMute);
        EditorUtility.audioMasterMute = true;
        CheckpointSaveProbe.TestSavePath = slot;
        if (mode != "new" && mode != "menu") Seed(mode);
        string scene = words.Length > 2 ? words[2] : ScenePath;
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(scene);
        EditorApplication.EnterPlaymode();
        Finish("PLAY");
    }

    /// Пресет: число — как в VeilTour, иначе путь к json-сохранению.
    static void Seed(string preset)
    {
        if (int.TryParse(preset, out int n))
        {
            var make = typeof(VeilTour).GetMethod("Preset", BindingFlags.Static | BindingFlags.NonPublic);
            SaveSystem.Write((GameStateManager)make.Invoke(null, new object[] { n }), Slot);
        }
        else File.Copy(preset, Slot, true);
    }

    public static void GameViewSize(int w, int h)
    {
        var asm = typeof(EditorWindow).Assembly;
        var type = asm.GetType("UnityEditor.GameView");
        var sizes = asm.GetType("UnityEditor.GameViewSizes");
        var single = typeof(ScriptableSingleton<>).MakeGenericType(sizes);
        object instance = single.GetProperty("instance").GetValue(null);
        object group = sizes.GetProperty("currentGroup").GetValue(instance);
        var gt = group.GetType();
        int count = (int)gt.GetMethod("GetTotalCount").Invoke(group, null);
        int index = -1;
        for (int i = 0; i < count; i++)
        {
            object size = gt.GetMethod("GetGameViewSize").Invoke(group, new object[] { i });
            var st = size.GetType();
            if ((int)st.GetProperty("width").GetValue(size) == w && (int)st.GetProperty("height").GetValue(size) == h &&
                st.GetProperty("sizeType").GetValue(size).ToString() == "FixedResolution") index = i;
        }
        if (index < 0)
        {
            var sizeType = asm.GetType("UnityEditor.GameViewSizeType");
            var ctor = asm.GetType("UnityEditor.GameViewSize").GetConstructor(new[] { sizeType, typeof(int), typeof(int), typeof(string) });
            object made = ctor.Invoke(new[] { Enum.Parse(sizeType, "FixedResolution"), w, h, "Director" });
            gt.GetMethod("AddCustomSize").Invoke(group, new[] { made });
            index = count;
        }
        var view = EditorWindow.GetWindow(type, false, null, false);
        type.GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).SetValue(view, index);
        view.Repaint();
    }

    // ---- Живая телеметрия --------------------------------------------------------------
    static ChapterOneController chapter;
    static ChapterOneController C => chapter ? chapter : chapter = Object.FindAnyObjectByType<ChapterOneController>();
    static SimpleFollowCamera Cam => Camera.main ? Camera.main.GetComponent<SimpleFollowCamera>() : null;
    static Transform Hero => C && C.mover ? C.mover.transform : null;

    static string Where() => Hero ? $"pos {Hero.position:F2} goal «{C.currentObjective}»" : "no hero";

    static void Observe()
    {
        OpenInput();
        if (!C) return;
        var cam = Cam;
        if (cam && cam.lockCursorInPlay)
        {
            cam.lockCursorInPlay = false;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }
        string goal = C.currentObjective;
        if (goal != lastGoal) { Log("GOAL  " + goal); lastGoal = goal; }
        var d = C.dialogueManager;
        string sub = d && d.IsDialogueActive ? d.Text : "";
        if (sub != lastSub)
        {
            if (sub.Length > 0)
            {
                float quiet = Time.time - silenceStart;
                Log($"SAY   {(quiet > 8 ? $"(тишина {quiet:F0}с) " : "")}{sub}");
            }
            else silenceStart = Time.time;
            lastSub = sub;
        }
        fpsFrames++;
        if (rolling && Time.frameCount % 12 == 0) { }
    }

    static Key[] glued = Array.Empty<Key>();   // «down q» держится, пока не «up»
    static void Keys(params Key[] keys)
    {
        if (keyboard != null && keyboard.added) InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys.Union(glued).ToArray()));
    }

    static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);

    static Key ParseKey(string s) => s switch
    {
        "shift" => Key.LeftShift, "esc" => Key.Escape, "enter" => Key.Enter, "tab" => Key.Tab, "space" => Key.Space,
        "left" => Key.LeftArrow, "right" => Key.RightArrow, "up" => Key.UpArrow, "down" => Key.DownArrow,
        _ when s.Length == 1 && char.IsDigit(s[0]) => (Key)Enum.Parse(typeof(Key), "Digit" + s),
        _ => (Key)Enum.Parse(typeof(Key), s, true)
    };

    static IEnumerator Script(string text)
    {
        foreach (string raw in text.Split('\n', ';'))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line[0] == '#') continue;
            var w = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            yield return Command(w, line);
        }
    }

    static IEnumerator Wait(float seconds)
    {
        float end = Time.realtimeSinceStartup + seconds * 4 + 5;
        float until = Time.time + seconds;
        bool paused = Time.timeScale <= 0;
        double real = EditorApplication.timeSinceStartup + seconds;
        while (paused ? EditorApplication.timeSinceStartup < real : Time.time < until && Time.realtimeSinceStartup < end) yield return null;
    }

    static IEnumerator Command(string[] w, string line)
    {
        switch (w[0])
        {
            case "stop":
                EditorApplication.isPlaying = false;
                break;
            case "rate":
                Time.captureFramerate = int.Parse(w[1]);
                QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; // только на время прогона
                break;
            case "wait":
                yield return Wait(F(w[1]));
                break;
            case "look":
                Cam.yaw = F(w[1]);
                if (w.Length > 2) Cam.pitch = F(w[2]);
                yield return Wait(.45f);
                break;
            case "tap":
                Keys(ParseKey(w[1])); yield return Wait(.12f); Keys(); yield return Wait(w.Length > 2 ? F(w[2]) : .2f);
                break;
            case "hold": // hold q,e 2.5 [shot]
                Keys(w[1].Split(',').Select(ParseKey).ToArray());
                if (w.Length > 3) { yield return Wait(F(w[2]) * .7f); yield return Shot(w[3]); yield return Wait(F(w[2]) * .3f); }
                else yield return Wait(F(w[2]));
                Keys(); yield return Wait(.25f);
                break;
            case "down":
                glued = w[1].Split(',').Select(ParseKey).ToArray(); Keys(); yield return Wait(.05f);
                break;
            case "up":
                glued = Array.Empty<Key>(); Keys(); yield return Wait(.05f);
                break;
            case "use": // use yaw [seconds] [q] — встать лицом и нажать/удержать E
            {
                Cam.yaw = F(w[1]);
                float seconds = w.Length > 2 ? F(w[2]) : .13f;
                bool q = w.Contains("q");
                Keys(q ? new[] { Key.Q } : Array.Empty<Key>()); yield return Wait(.45f);
                Log($"USE   target={C.sensor.CurrentTarget?.GetType().Name} «{C.sensor.CurrentTarget?.GetPromptText()}» {Where()}");
                Keys(q ? new[] { Key.Q, Key.E } : new[] { Key.E }); yield return Wait(.15f);
                float limit = Time.time + 4;
                while (C.sensor.IsApproaching && Time.time < limit) yield return null;
                yield return Wait(seconds);
                Keys(); yield return Wait(.4f);
                break;
            }
            case "walk":
            case "run":
            {
                float began = Time.time; Vector3 from = Hero.position;
                for (int i = 1; i + 1 < w.Length; i += 2)
                    yield return Go(new Vector2(F(w[i]), F(w[i + 1])), w[0] == "run");
                Keys(); yield return Wait(.3f);
                Log($"{w[0].ToUpper()}  {Vector3.Distance(from, Hero.position):F0} м по прямой за {Time.time - began:F1}с → {Where()}");
                break;
            }
            case "shot":
                yield return Shot(w[1]);
                break;
            case "cam": // cam name px py pz lx ly lz [fov]
            {
                var cam = Cam; var lens = Camera.main; bool was = cam.enabled; float fov = lens.fieldOfView;
                var pose = new Pose(lens.transform.position, lens.transform.rotation);
                cam.enabled = false;
                lens.transform.position = new Vector3(F(w[2]), F(w[3]), F(w[4]));
                lens.transform.LookAt(new Vector3(F(w[5]), F(w[6]), F(w[7])));
                if (w.Length > 8) lens.fieldOfView = F(w[8]);
                yield return null; yield return null;
                yield return Shot(w[1]);
                lens.transform.SetPositionAndRotation(pose.position, pose.rotation); lens.fieldOfView = fov; cam.enabled = was;
                break;
            }
            case "hero": // hero name side front height target — портрет относительно героя
            {
                var p = Hero.position; var f = Hero.forward; var r = Hero.right;
                var at = p + r * F(w[2]) + f * F(w[3]) + Vector3.up * F(w[4]);
                var to = p + Vector3.up * F(w[5]);
                string N(float v) => v.ToString("F3", CultureInfo.InvariantCulture);
                yield return Command(new[] { "cam", w[1], N(at.x), N(at.y), N(at.z), N(to.x), N(to.y), N(to.z), w.Length > 6 ? w[6] : "40" }, line);
                break;
            }
            case "until": // until Flag seconds
            {
                float end = Time.time + F(w[2]);
                while (!C.state.HasStoryFlag(w[1]) && Time.time < end) yield return null;
                Log((C.state.HasStoryFlag(w[1]) ? "FLAG  " : "NOFLAG ") + w[1]);
                if (!C.state.HasStoryFlag(w[1])) throw new Exception("flag timeout " + w[1]);
                break;
            }
            case "tp":
            {
                var cc = Hero.GetComponent<CharacterController>(); cc.enabled = false;
                Hero.SetPositionAndRotation(new Vector3(F(w[1]), F(w[2]), F(w[3])), Quaternion.Euler(0, w.Length > 4 ? F(w[4]) : 0, 0));
                C.mover.ResetVelocity(); cc.enabled = true; Physics.SyncTransforms();
                if (w.Length > 4) Cam.yaw = F(w[4]);
                yield return Wait(.6f); Log("TP    " + Where());
                break;
            }
            case "preset":
                yield return Reload(() => Seed(w[1]));
                break;
            case "keep": // сохранить текущий слот как пресет
                C.SaveCheckpoint(); File.Copy(Slot, w[1], true); Log("KEEP  " + w[1]);
                break;
            case "stat":
            {
                int n = Time.frameCount; double t = EditorApplication.timeSinceStartup; int old = Time.captureFramerate; Time.captureFramerate = 0;
                while (EditorApplication.timeSinceStartup - t < 1.5) yield return null;
                double fps = (Time.frameCount - n) / (EditorApplication.timeSinceStartup - t); Time.captureFramerate = old;
                Log($"STAT  {(w.Length > 1 ? w[1] : "")} fps {fps:F0} draw {drawCalls.LastValue} batches {batches.LastValue} setpass {setPass.LastValue} tris {tris.LastValue / 1000}k · {Where()}");
                break;
            }
            case "flags":
                Log("FLAGS " + string.Join(",", C.state.storyFlags) + " | items " + string.Join(",", C.inventory.ExportIds()));
                break;
            case "near":
            {
                var at = new Vector3(F(w[1]), F(w[2]), F(w[3]));
                foreach (var r in Object.FindObjectsByType<Renderer>().Where(r => r.enabled && r.bounds.SqrDistance(at) < F(w[4]) * F(w[4]) && r.bounds.size.magnitude < 3))
                    Log($"NEAR  {r.transform.root.name}/{(r.transform.parent ? r.transform.parent.name : "")}/{r.name} {r.GetType().Name} {r.bounds.center:F2} {r.bounds.size:F2} {string.Join(",", r.sharedMaterials.Select(m => m ? m.name : "null"))}");
                break;
            }
            case "eval":
            {
                var bits = w[1].Split('.');
                var m = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(bits[0])).First(x => x != null)
                    .GetMethod(bits[1], BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                Log("EVAL  " + m.Invoke(null, m.GetParameters().Length == 0 ? null : new object[] { string.Join(" ", w.Skip(2)) }));
                break;
            }
            case "status":
                Log($"STAT  {Where()} target={C.sensor.CurrentTarget?.GetPromptText()} q={C.echoController.EchoBlend:F2}");
                break;
            default: throw new Exception("unknown command " + line);
        }
    }

    static IEnumerator Reload(Action seed)
    {
        seed();
        Time.timeScale = 1;
        MainMenuSession.SkipMenuOnNextLoad = true;
        MainMenuSession.IsMenuBlockingGameplay = false;
        var old = C;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        while (old) yield return null;
        while (!C || Time.timeSinceLevelLoad < .6f) yield return null;
        silenceStart = Time.time;
        Log("LOAD  " + Where());
    }

    static IEnumerator Go(Vector2 point, bool sprint)
    {
        Vector2 Delta() => point - new Vector2(Hero.position.x, Hero.position.z);
        float end = Time.time + Delta().magnitude / 1.4f + 3;
        while (Delta().magnitude > .22f)
        {
            if (Time.time > end) throw new Exception($"BLOCKED on way to {point}");
            Cam.yaw = Mathf.Atan2(Delta().x, Delta().y) * Mathf.Rad2Deg;
            if (sprint && Delta().magnitude > .9f) Keys(Key.W, Key.LeftShift); else Keys(Key.W);
            yield return null;
        }
    }

    static IEnumerator Shot(string name)
    {
        Directory.CreateDirectory(Dir + "/shots");
        string path = Path.GetFullPath($"{Dir}/shots/{name}.png");
        if (File.Exists(path)) File.Delete(path);
        ScreenCapture.CaptureScreenshot(path);
        double until = EditorApplication.timeSinceStartup + 6;
        while (!File.Exists(path) && EditorApplication.timeSinceStartup < until) yield return null;
        yield return null;
        Log($"SHOT  {name} · {Where()}");
    }
}
