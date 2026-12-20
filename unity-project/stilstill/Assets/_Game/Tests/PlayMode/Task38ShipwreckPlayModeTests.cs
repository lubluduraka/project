#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using MistAndEcho.Core;
using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using MistAndEcho.Player;
using MistAndEcho.Shore;
using MistAndEcho.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using Beat = MistAndEcho.Shore.PrologueShipwreckSequence.Beat;

namespace MistAndEcho.Tests.PlayMode
{
    public sealed class Task38ShipwreckPlayModeTests
    {
        private const string Root = "Assets/_Game/";
        private readonly InputTestFixture input = new();
        private Keyboard keyboard;
        private GameObject host;
        private GameStateManager run;
        private PrologueShipwreckSequence sequence;
        private ShipwreckStage stage;
        private LocalizedStringTableSO oldTable;
        private LocalizedTextureTableSO oldTextures;
        private string language;
        private float scale, delta, volume;
        private bool audioPause;
        private int completions;

        private PrologueShipwreckSequence Create()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Props/PF_PrologueShipwreck.prefab");
            return Object.Instantiate(prefab, host.transform).GetComponent<PrologueShipwreckSequence>();
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            input.Setup();
            keyboard = InputSystem.AddDevice<Keyboard>();
            host = new GameObject("TASK-38");
            if (!Object.FindAnyObjectByType<AudioListener>()) host.AddComponent<AudioListener>();
            oldTable = LocalizationService.ActiveStringTable;
            oldTextures = LocalizationService.ActiveTextureTable;
            language = LocalizationService.CurrentLanguage;
            LocalizationService.RegisterTables(AssetDatabase.LoadAssetAtPath<LocalizedStringTableSO>(
                Root + "ScriptableObjects/Localization/LocalizationStrings.asset"), oldTextures);
            LocalizationService.SetLanguage("ru", false);
            scale = Time.timeScale;
            delta = Time.captureDeltaTime;
            volume = AudioListener.volume;
            audioPause = AudioListener.pause;
            Time.timeScale = 1;
            Time.captureDeltaTime = .2f;
            AudioListener.volume = 0;
            completions = 0;
            run = new GameStateManager();
            sequence = Create();
            stage = sequence.GetComponentInChildren<ShipwreckStage>(true);
            sequence.RescuedInMemory += () => completions++;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Object.DestroyImmediate(host);
            Time.timeScale = scale;
            Time.captureDeltaTime = delta;
            AudioListener.pause = audioPause;
            AudioListener.volume = volume;
            LocalizationService.RegisterTables(oldTable, oldTextures);
            LocalizationService.SetLanguage(language, false);
            input.TearDown();
            yield return null;
        }

        private IEnumerator Until(Beat beat, float after = 0)
        {
            for (int frame = 0; frame < 680; ++frame)
            {
                if (sequence.Current == beat && sequence.Elapsed >= after) yield break;
                yield return null;
            }
            Assert.Fail($"Expected {beat} ({after}s), got {sequence.Current} ({sequence.Elapsed}s)");
        }

        private IEnumerator Tap(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        private void Line(string part)
        {
            var ui = stage.dialogue.SubtitleUI;
            Assert.IsTrue(ui.IsVisible);
            StringAssert.Contains(part, ui.CurrentFullText);
            ui.BodyText.ForceMeshUpdate();
            Assert.IsFalse(ui.BodyText.isTextOverflowing);
        }

        private IEnumerator ReachHull(bool call = false)
        {
            Assert.IsTrue(sequence.TryBegin(run, false));
            yield return Until(Beat.Shingle, 3.2f);
            var lighter=stage.fist.GetComponentsInChildren<Renderer>(true).Single(m=>m.name=="Case");
            Assert.False(lighter.sharedMaterials.Any(m=>m.IsKeywordEnabled("_EMISSION")),
                "A wet lighter cannot emit light on the beach");
            yield return Tap(Key.Space);
            yield return Until(Beat.Approach);
            Line("левее");
            if (call)
            {
                yield return Tap(Key.R);
                Line("хрип");
                yield return Until(Beat.Call, 2);
                Line("мимо");
                yield return Until(Beat.Approach);
            }
            Assert.IsTrue(stage.lamp.gameObject.activeSelf);
            float z = stage.eye.transform.localPosition.z;
            yield return Tap(Key.W);
            yield return Until(Beat.Hull);
            Assert.That(stage.eye.transform.localPosition.z - z, Is.InRange(2f, 3f));
            StringAssert.Contains("[E]", stage.prompt.text);
        }

        [UnityTest]
        public IEnumerator RollAndLatch_StayOnDeckAndPressDownToTheRight()
        {
            Assert.True(sequence.TryBegin(run, false));
            Time.captureDeltaTime = 1f/60;
            var parts = stage.apple.GetComponentsInChildren<MeshFilter>();
            Assert.IsTrue(parts.Any(p => p.name == "Stalk"));
            Assert.IsTrue(parts.Any(p => p.name == "Curled leaf"));
            var samples = parts.Select(p => (part:p, vertices:p.sharedMesh.vertices)).ToArray();
            while (sequence.Elapsed < 7.5f)
            {
                foreach (var sample in samples)
                {
                    var toDeck = stage.cabin.transform.worldToLocalMatrix * sample.part.transform.localToWorldMatrix;
                    float lowest = float.PositiveInfinity;
                    foreach (var vertex in sample.vertices)
                        lowest = Mathf.Min(lowest, toDeck.MultiplyPoint3x4(vertex).y);
                    if (sample.part.name == "Bramley") Assert.That(lowest, Is.InRange(-.0001f,.0001f));
                    else Assert.Greater(lowest, .001f, sample.part.name);
                }
                yield return null;
            }
            Time.captureDeltaTime = .1f;
            yield return Until(Beat.Cabin,31);
            var end = stage.handle.Find("Porcelain");
            Vector3 Lever() => stage.door.InverseTransformVector(end.position-stage.handle.position);
            Assert.Greater(Lever().x,.1f);
            Assert.Less(Lever().y,-.05f);
            yield return Until(Beat.Cabin,33);
            Assert.That(Lever().y,Is.EqualTo(0).Within(.0001f));
            var face = stage.cabin.transform.Find("Deckhand/Sou'wester");
            Assert.True(face.gameObject.activeInHierarchy);
            var view = stage.eye.WorldToViewportPoint(face.position);
            Assert.Greater(view.z,stage.eye.nearClipPlane);
            Assert.That(view.x, Is.InRange(.12f,.88f));
            Assert.That(view.y, Is.InRange(.25f,.9f));
            Assert.False(stage.wave.gameObject.activeSelf);
            yield return Until(Beat.Cabin,34.4f);
            Assert.True(stage.wave.gameObject.activeSelf);
            yield return Until(Beat.Cabin,36);
            Assert.AreEqual(Color.black, stage.fade.color);
        }

        [UnityTest]
        public IEnumerator SearchAndApproach_LanternNeverTravelsAlone()
        {
            Assert.True(sequence.TryBegin(run,false));
            yield return Until(Beat.Shingle,3.2f);
            yield return Tap(Key.Space);
            var right = stage.fisherman.Find("Fisherman • pose/Fisherman • right hand");
            Assert.IsNotNull(right);
            for (int i=0; i<200; i++)
            {
                Assert.True(right.gameObject.activeInHierarchy && stage.lamp.gameObject.activeInHierarchy);
                var wire = stage.lamp.TransformPoint(new Vector3(0,.41f,-.029f));
                Assert.Less(Vector3.Distance(wire,right.position),.032f,sequence.Current.ToString());
                if (sequence.Current == Beat.Around && sequence.Elapsed>=9) break;
                yield return null;
            }
            Assert.AreEqual(Beat.Around,sequence.Current);
            yield return Until(Beat.Found,5.2f);
            Assert.IsTrue(stage.glove.IsChildOf(stage.fisherman));
            Assert.IsNotNull(stage.glove.GetComponent<MeshFilter>());
            var screen = stage.eye.WorldToViewportPoint(stage.glove.position);
            Assert.That(screen.x, Is.InRange(.25f,.75f));
            Assert.That(screen.y, Is.InRange(.25f,.83f));
            Assert.That(screen.z, Is.InRange(.23f,.58f));
        }

        private IEnumerator Finish()
        {
            yield return Until(Beat.Name);
            Line("Как зовут?");
            yield return Until(Beat.Name, 6.4f);
            Line("Rye");
            Assert.IsFalse(run.Solved(PrologueShipwreckSequence.Rescued));
            yield return Until(Beat.Finished);
            Assert.AreEqual(1, completions);
            Assert.IsTrue(run.Solved(PrologueShipwreckSequence.Rescued));
            Assert.IsEmpty(run.itemIds);
            Assert.IsEmpty(run.collectedIds);
            Assert.AreEqual(audioPause, AudioListener.pause);
            Assert.AreEqual(0, AudioListener.volume);
            Assert.IsFalse(stage.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator ActiveKnockPath_HoldsEightSecondsOfSurfAndSignalsRescue()
        {
            yield return ReachHull(call: true);
            yield return Tap(Key.E);
            yield return Until(Beat.Knocks, 4.4f);
            Assert.AreEqual(3, sequence.Knocks);
            Line("Эй! Есть кто?");
            yield return Until(Beat.Listen);
            float start = Time.time;
            yield return Tap(Key.E);
            yield return Until(Beat.Listen, 7.6f);
            Assert.IsFalse(stage.dialogue.IsDialogueActive);
            yield return Until(Beat.Reply);
            Assert.GreaterOrEqual(Time.time - start, 7.999f);
            Line("Я здесь. Я подожду.");
            yield return Until(Beat.Reply, 3.2f);
            yield return Tap(Key.E);
            Assert.IsTrue(sequence.Answered);
            Assert.AreEqual(4, sequence.Knocks);
            yield return Until(Beat.Found, 3);
            Assert.IsTrue(stage.glove.gameObject.activeSelf);
            Line("Вот ты где.");
            yield return Finish();
        }

        [UnityTest]
        public IEnumerator IdleNoInputPath_FishermanWalksAroundAndSignalsSameRescue()
        {
            Assert.IsTrue(sequence.TryBegin(run, false));
            yield return Until(Beat.Shingle, 23);
            yield return Until(Beat.Around, 4);
            Line("справа");
            Assert.Greater(stage.lamp.localPosition.x, 2);
            yield return Until(Beat.Found);
            Line("Хорошо, что ещё послушал");
            Assert.Less(stage.lamp.localPosition.y, .1f);
            Assert.AreEqual(0, sequence.Knocks);
            yield return Finish();
        }

        [UnityTest]
        public IEnumerator IdleAtHull_WithoutFirstKnock_AlsoGetsRescued()
        {
            yield return ReachHull();
            yield return Until(Beat.Around);
            Assert.AreEqual(0, sequence.Knocks);
            yield return Finish();
        }

        [UnityTest]
        public IEnumerator PauseDuringWait_DoesNotAdvanceIdleTimer()
        {
            var menu = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                Root + "Prefabs/UI/PF_PauseMenuUI.prefab"), host.transform).GetComponent<PauseMenuController>();
            yield return ReachHull();
            yield return Tap(Key.E);
            yield return Until(Beat.Listen, 6);
            Assert.IsTrue(menu.TryOpenPause());
            Assert.AreEqual(0, Time.timeScale);
            float elapsed = sequence.Elapsed;
            yield return Tap(Key.E);
            for (int i = 0; i < 70; ++i) yield return null;
            Assert.AreEqual(Beat.Listen, sequence.Current);
            Assert.AreEqual(elapsed, sequence.Elapsed);
            menu.Resume();
            yield return Until(Beat.Reply, 1);
            Line("Я здесь. Я подожду.");
            Assert.IsTrue(menu.TryOpenPause());
            menu.OpenSettings();
            Assert.IsTrue(menu.IsSettingsOpen);
            LocalizationService.SetLanguage("en", false);
            for (int i = 0; i < 80; ++i) yield return null;
            Line("I’ll wait.");
            menu.Resume();
            yield return Until(Beat.Reply, 14);
            Assert.AreEqual(3, sequence.Knocks);
            yield return Until(Beat.Around);
            Line("right side");
            LocalizationService.SetLanguage("ru", false);
            yield return Finish();
        }

        [UnityTest]
        public IEnumerator CabinPause_AndEarlyExit_RestoreControlsFogAndAudioWithoutRescue()
        {
            var channel = AssetDatabase.LoadAssetAtPath<BoolEventChannelSO>(
                Root + "ScriptableObjects/Events/OnUIOverlayToggled.asset");
            var mover = host.AddComponent<ThirdPersonMover>();
            bool fog = RenderSettings.fog;
            var color = RenderSettings.fogColor;
            Assert.IsTrue(sequence.TryBegin(run, false, mover));
            Assert.IsTrue(mover.IsSequenceLocked);
            yield return Until(Beat.Cabin, 21);
            Assert.IsTrue(stage.fish.activeInHierarchy);
            var sources = stage.GetComponents<AudioSource>();
            Assert.IsTrue(AudioListener.pause);
            Assert.IsTrue(sources.Any(source => source.isPlaying && source.ignoreListenerPause && source.volume > 0));
            float elapsed = sequence.Elapsed;
            Assert.IsTrue(UIOverlayGate.Acquire(channel, this));
            try
            {
                for (int i = 0; i < 20; i++) yield return null;
                Assert.AreEqual(elapsed, sequence.Elapsed);
                Assert.IsTrue(mover.IsSequenceLocked);
            }
            finally { UIOverlayGate.Release(channel, this); }
            yield return Until(Beat.Cabin, 37.1f);
            Assert.IsFalse(stage.dialogue.IsDialogueActive);
            Assert.IsFalse(sources.Any(source => source.isPlaying && source.volume > 0));
            yield return Until(Beat.Cabin, 39.8f);
            Assert.IsFalse(stage.dialogue.IsDialogueActive);
            Assert.IsFalse(sources.Any(source => source.isPlaying && source.volume > 0));
            yield return Until(Beat.Cabin, 40.1f);
            Line("восемь с четвертью");
            yield return Until(Beat.Shingle, 1);
            Assert.IsTrue(sources.Any(source => source.isPlaying && source.volume > 0 && source.clip &&
                source.clip.name == "Surf"));
            sequence.enabled = false;
            Assert.IsFalse(mover.IsSequenceLocked);
            Assert.AreEqual(fog, RenderSettings.fog);
            Assert.AreEqual(color, RenderSettings.fogColor);
            Assert.AreEqual(audioPause, AudioListener.pause);
            Assert.AreEqual(0, completions);
            Assert.IsFalse(run.Solved(PrologueShipwreckSequence.Rescued));
        }

        [UnityTest]
        public IEnumerator WreckLines_HaveBothLanguagesAndFitTheSubtitleCard()
        {
            Assert.IsTrue(sequence.TryBegin(run, false));
            yield return null;
            Canvas.ForceUpdateCanvases();
            var body = stage.dialogue.SubtitleUI.BodyText;
            var table = LocalizationService.ActiveStringTable;
            var keys = table.Entries.Where(e => e.key.StartsWith("prologue.wreck.")).ToArray();
            Assert.IsNotEmpty(keys);
            foreach (var entry in keys)
            {
                foreach (string code in new[] { "ru", "en" })
                {
                    var text = entry.translations.Single(item => item.languageCode == code).value;
                    Assert.IsNotEmpty(text, entry.key);
                    bool action = entry.key.StartsWith("prologue.wreck.prompt.");
                    var field = action ? stage.prompt : body;
                    if (entry.key.EndsWith(".crawl"))
                    {
                        Assert.IsTrue(table.TryGet("prologue.wreck.prompt.call", code, out string call));
                        text += "     " + call;
                    }
                    field.transform.parent.gameObject.SetActive(true);
                    Canvas.ForceUpdateCanvases();
                    var box = field.rectTransform.rect;
                    var size = field.GetPreferredValues(text, box.width, float.PositiveInfinity);
                    Assert.LessOrEqual(size.y, box.height, code + " " + entry.key);
                }
            }
        }

        [UnityTest]
        public IEnumerator RespawnAndRestoredState_DoNotStartAnotherSequence()
        {
            Assert.IsFalse(sequence.TryBegin(new GameStateManager(), restored: true));
            var prior = new GameStateManager();
            prior.Solve("shore.key");
            Assert.IsFalse(sequence.TryBegin(prior, false));
            Assert.IsTrue(sequence.TryBegin(run, false));
            yield return Finish();
            var cc = host.AddComponent<CharacterController>();
            var spawn = new GameObject("Safe ground").transform;
            spawn.SetParent(host.transform);
            spawn.position = Vector3.right * 5;
            var respawn = host.AddComponent<OutOfBoundsRespawn>();
            respawn.Configure(spawn, cc, enableYCheck: false);
            Assert.IsTrue(respawn.RespawnPlayer());
            Assert.AreEqual(1, respawn.RespawnCount);
            Assert.AreEqual(Beat.Finished, sequence.Current);
            Assert.IsFalse(sequence.TryBegin(run, false));
            Assert.IsFalse(Create().TryBegin(run, false));
            Assert.AreEqual(1, completions);
        }
    }
}
#endif
