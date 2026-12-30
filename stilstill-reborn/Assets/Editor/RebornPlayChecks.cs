using System;
using System.Collections;
using System.IO;
using MistAndEcho.Interaction;
using MistAndEcho.Narrative;
using MistAndEcho.Player;
using MistAndEcho.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

public static partial class RebornChecks
{
    const string Flag = "Reborn.PlayChecks";
    static IEnumerator run;
    static Keyboard keyboard;
    static double deadline;
    static InputSettings inputBefore;
    static bool error, story;
    public static void Play()
    {
        const string path = "Assets/Scenes/MechanicsLab.unity";
        Check(AssetDatabase.LoadAssetAtPath<SceneAsset>(path), "Missing MechanicsLab");
        EditorSceneManager.OpenScene(path);
        SessionState.SetBool(Flag, true);
        Enter();
    }

    // Batch mode: let startup indexing finish before play mode reloads the domain.
    // A live editor without focus never drains delayCall, so there the switch is asked for at once.
    static void Enter()
    {
        if (!Application.isBatchMode) { EditorApplication.isPlaying = true; return; }
        EditorApplication.delayCall += () => EditorApplication.delayCall += () => EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    static void Register()
    {
        EditorApplication.playModeStateChanged += mode =>
        {
            if (mode == PlayModeStateChange.EnteredEditMode && SessionState.GetBool("Reborn.Reopen", false))
            {
                SessionState.EraseBool("Reborn.Reopen");
                EditorSceneManager.OpenScene(Chapter01Builder.ScenePath);
                return;
            }
            if (mode != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Flag, false)) return;
            SessionState.EraseBool(Flag);
            CheckpointSaveProbe.TestSavePath = Path.Combine(Application.temporaryCachePath, Guid.NewGuid() + ".json");
            // The scripted route holds Q and checks Russian dialogue. Do not write user prefs.
            var prefs = SettingsManager.Current;
            prefs.toggleEcho = false;
            prefs.languageCode = "ru";
            SettingsManager.ApplySettings(prefs, saveToPrefs: false, applyGraphics: false);
            // Batch mode has no focused Game view. Route the virtual keyboard to the player loop.
            inputBefore = InputSystem.settings ? InputSystem.settings : DirectorRig.Fresh();
            inputBefore.hideFlags = HideFlags.HideAndDontSave;
            var settings = Object.Instantiate(inputBefore);
            settings.hideFlags = HideFlags.HideAndDontSave;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings = settings;
            Application.runInBackground = true; // time stands still in a live editor that lost focus
            Time.captureFramerate = 60;
            keyboard = InputSystem.AddDevice<Keyboard>();
            Application.logMessageReceived += Record;
            bool school = SessionState.GetBool("Reborn.School", false);
            SessionState.EraseBool("Reborn.School");
            bool camp = SessionState.GetBool("Reborn.Camp",false);
            SessionState.EraseBool("Reborn.Camp");
            run = camp ? CampRun() : school ? SchoolRun() : SessionState.GetBool("Reborn.Veil", false) ? ExerciseVillage() : Exercise();
            story = !SessionState.GetBool("Reborn.Route", false) && (camp || school || SessionState.GetBool("Reborn.Veil", false)); // the route checks the menu itself
            SessionState.EraseBool("Reborn.Veil");
            deadline = EditorApplication.timeSinceStartup + (school || camp ? 1700 : 90);
            EditorApplication.update += Tick;
        };
    }
    static void Record(string message, string trace, LogType type)
    {
        if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert) error = true;
    }
    static void Tick()
    {
        try
        {
            Check(!error && EditorApplication.timeSinceStartup < deadline, "Play check timed out or logged errors");
            // The menu exists only in a live editor. A reload inside a check must not open it.
            if (story) MistAndEcho.UI.MainMenuSession.SkipMenuOnNextLoad = true;
            if (run.MoveNext()) return;
            Debug.Log("REBORN PLAY PASS");
        }
        catch (Exception ex) { Debug.LogException(ex); error = true; }
        EditorApplication.update -= Tick;
        Application.logMessageReceived -= Record;
        InputSystem.RemoveDevice(keyboard);
        if (File.Exists(CheckpointSaveProbe.TestSavePath)) File.Delete(CheckpointSaveProbe.TestSavePath);
        CheckpointSaveProbe.TestSavePath = null;
        if (Application.isBatchMode) { EditorApplication.Exit(error ? 1 : 0); return; }
        // A live editor belongs to a person: leave Play Mode, never close it.
        Time.captureFramerate = 0;
        InputSystem.settings = inputBefore ? inputBefore : DirectorRig.Fresh();
        SessionState.SetBool("Reborn.Reopen", true);
        EditorApplication.isPlaying = false;
    }
    static void Keys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
    static IEnumerator Exercise()
    {
        while (Time.timeSinceLevelLoad < .25f) yield return null;
        var mover = Object.FindAnyObjectByType<ThirdPersonMover>();
        var sensor = Object.FindAnyObjectByType<InteractionSensor>();
        var lab = Object.FindAnyObjectByType<BenchController>();
        Check(Camera.main && mover && sensor && lab, "Missing scene wiring");
        var layer = lab.memory.GetComponent<MistAndEcho.Puzzles.MemoryPastLayer>();
        Check(layer && !layer.IsShowingPast && !layer.pastObjects[0].activeSelf, "Initial layer");
        var start = mover.transform.position;
        Keys(Key.W, Key.LeftShift);
        float until = Time.time + .4f;
        while (Time.time < until) yield return null;
        Check(mover.transform.position.z > start.z + .25f && mover.IsSprinting, $"W + Shift: {start} -> {mover.transform.position}, sprint={mover.IsSprinting}, grounded={mover.IsGrounded}, W={keyboard.wKey.isPressed}, frames={Time.frameCount}, paused={mover.IsInputPaused}");
        Keys(Key.W, Key.LeftShift, Key.Tab);
        while (!mover.IsInputPaused) yield return null;
        var pausedAt = mover.transform.position;
        Keys(Key.W, Key.LeftShift);
        until = Time.time + .75f;
        while (Time.time < until) yield return null;
        var drift = Vector3.ProjectOnPlane(mover.transform.position - pausedAt, Vector3.up).magnitude;
        Check(mover.IsInputPaused && drift < .001f, $"Inventory drift: {drift:F4} m");
        Keys(Key.W, Key.Escape);
        while (mover.IsInputPaused) yield return null;
        Keys(Key.W);
        until = Time.time + .3f;
        while (Time.time < until) yield return null;
        Check(mover.transform.position.z > pausedAt.z + .1f, "Movement did not resume");
        Keys();
        Debug.Log($"REBORN movement OK, inventory drift: {drift:F4} m");
        for (int i = 0; i < 4; i++)
        {
            var cc = mover.GetComponent<CharacterController>();
            cc.enabled = false;
            mover.transform.SetPositionAndRotation(new Vector3(i * 3, .04f, 1.2f), Quaternion.identity);
            cc.enabled = true;
            mover.ResetVelocity();
            Physics.SyncTransforms();
            until = Time.time + .25f;
            while (Time.time < until) yield return null;
            if (i != 0) Check(sensor.CurrentTarget != null, "No target at station " + i);
            Keys(i == 0 ? Key.Q : Key.E);
            until = Time.time + .1f;
            while (Time.time < until) yield return null;
            Keys();
            until = Time.time + 3;
            while (sensor.IsApproaching && Time.time < until) yield return null;
            if (i == 0)
            {
                Check(layer.IsShowingPast && layer.pastObjects[0].activeSelf && !layer.presentObjectsToHide[0].activeSelf, "Q reveal");
                Check(!layer.pastObjects[0].GetComponent<Collider>().enabled, "Past object must be non-interactive");
                until = Time.time + lab.memory.pulseDuration + .2f;
                while (Time.time < until) yield return null;
                Check(!layer.IsShowingPast && !layer.pastObjects[0].activeSelf && layer.presentObjectsToHide[0].activeSelf, "Q restore");
                Check(!mover.GetComponent<MemoryFlashController>().TriggerFlash(lab.memory), "Cooldown");
                until = Time.time + 2.1f;
                while (Time.time < until) yield return null;
                Keys(Key.Q);
                until = Time.time + .12f;
                while (Time.time < until) yield return null;
                Check(layer.IsShowingPast, "Q reuse");
                Keys();
            }
            if (i == 1) Check(lab.pocket.HasItem("part-a"), "Pickup");
            if (i == 2)
            {
                Check(mover.IsInputPaused, "Cipher lock");
                foreach (var key in new[]{Key.Digit4, Key.Digit1, Key.Digit7, Key.Enter})
                {
                    Keys(key);
                    until = Time.time + .08f;
                    while (Time.time < until) yield return null;
                    Keys();
                    until = Time.time + .08f;
                    while (Time.time < until) yield return null;
                }
                Check(!mover.IsInputPaused && lab.box.IsSolved && lab.pocket.HasItem("key"), "Cipher reward");
            }
            if (i == 3) Check(lab.door.IsUnlocked, "Key lock");
            Debug.Log("REBORN station OK " + i);
        }
        Keys(Key.Tab);
        until = Time.time + .2f;
        while (Time.time < until) yield return null;
        Check(mover.IsInputPaused && lab.pocket.Items.Count == 1 && lab.pocket.Items[0].Title.Length > 0, "Inventory");
        Keys(Key.Escape);
        until = Time.time + .2f;
        while (Time.time < until) yield return null;
        Check(!mover.IsInputPaused, "Inventory release");
        Debug.Log("REBORN inventory OK");
        Keys(Key.F5);
        until = Time.time + .2f;
        while (Time.time < until) yield return null;
        Check(File.Exists(CheckpointSaveProbe.TestSavePath), "Save");
        Keys(Key.F9);
        while (lab) yield return null;
        Keys();
        while (Time.timeSinceLevelLoad < .3f) yield return null;
        lab = Object.FindAnyObjectByType<BenchController>();
        Check(lab.pocket.HasItem("key") && !lab.pickup.gameObject.activeSelf && !lab.box.CanInteract() && lab.door.IsUnlocked, "Restore");
    }
}
