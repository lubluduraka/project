#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using MistAndEcho.Audio;
using MistAndEcho.Core;
using MistAndEcho.Evidence;
using MistAndEcho.Interaction;
using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using MistAndEcho.Player;
using MistAndEcho.Puzzles;
using MistAndEcho.Rendering;
using MistAndEcho.Shore;
using MistAndEcho.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace MistAndEcho.Tests.PlayMode
{
    public sealed class Task20GardenPlaytestPlayModeTests
    {
        private const string GardenScenePath = "Assets/_Game/Scenes/Dev_GardenTrial.unity";
        private const string GardenPrefabPath = "Assets/_Game/Prefabs/Expansion/Gardens/PF_GardenTrial.prefab";

        private readonly InputTestFixture input = new();
        private Keyboard keyboard;
        private Scene loadedScene;
        private string defaultSavePath;
        private bool hadDefaultSave;
        private string defaultSaveBackup;
        private string originalLanguage;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.timeScale = 1f;
            UIOverlayGate.ResetAll();
            LocalizationService.Reset();
            originalLanguage = LocalizationService.CurrentLanguage;
            defaultSavePath = CheckpointSaveProbe.GetDefaultSavePath();
            hadDefaultSave = File.Exists(defaultSavePath);
            defaultSaveBackup = hadDefaultSave ? File.ReadAllText(defaultSavePath) : null;
            input.Setup();
            keyboard = InputSystem.AddDevice<Keyboard>();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            UIOverlayGate.ResetAll();
            if (!string.IsNullOrEmpty(originalLanguage))
                LocalizationService.SetLanguage(originalLanguage, savePreference: false);

            if (loadedScene.IsValid() && loadedScene.isLoaded)
                yield return SceneManager.UnloadSceneAsync(loadedScene);

            Scene activeScene = SceneManager.GetActiveScene();
            if (activeScene.IsValid() &&
                (activeScene.name == "MainMenu" ||
                 activeScene.name == "Dev_GardenTrial" ||
                 activeScene.name == SceneLoader.Shore ||
                 activeScene.name == SceneLoader.House ||
                 activeScene.name == SceneLoader.Tower))
            {
                Scene cleanup = SceneManager.CreateScene("Task20_TearDownCleanup_" + Guid.NewGuid().ToString("N"));
                SceneManager.SetActiveScene(cleanup);
                yield return SceneManager.UnloadSceneAsync(activeScene);
            }

            input.TearDown();

            if (!string.IsNullOrEmpty(defaultSavePath))
            {
                if (hadDefaultSave)
                    File.WriteAllText(defaultSavePath, defaultSaveBackup);
                else if (File.Exists(defaultSavePath))
                    File.Delete(defaultSavePath);
            }
        }

        [UnityTest]
        public IEnumerator Task56MaterialPastRequiresLocalQAndPersistsTheWicket() => CrossGarden(false);

        [UnityTest]
        public IEnumerator Task56MaterialPastShoreTransferAndFastCrossing() => CrossGarden(true);

        private IEnumerator CrossGarden(bool fromShore)
        {
            if (File.Exists(defaultSavePath)) File.Delete(defaultSavePath);
            const string house = "Assets/_Game/Scenes/Zone_02_House.unity";
            var single = new LoadSceneParameters(LoadSceneMode.Single);
            if (fromShore)
            {
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Game/Scenes/Zone_01_Shore.unity", single);
                yield return null;
                var shore = Object.FindAnyObjectByType<QuestManager>();
                shore.State.Solve("shore.test");
                Assert.IsTrue(SceneLoader.Request(SceneLoader.House, true));
                while (SceneLoader.IsLoading) yield return null;
                Assert.IsTrue(Object.FindAnyObjectByType<QuestManager>().State.Solved("shore.test"));
            }
            else
            {
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(house, single);
                yield return null;
                Assert.AreEqual(GardenPassage.StepId, SaveSystem.Read(SceneLoader.House)?.questStepId);
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(house, single);
            }
            yield return null;
            var garden = Object.FindAnyObjectByType<GardenPassage>();
            var root = garden.Orchard;
            Assert.IsNotNull(root);
            var memory = root.GetComponent<LivingPastPreview>();
            Assert.AreEqual(LivingPastPreview.Look.Fireflies, memory.Selected);
            var mover = Object.FindAnyObjectByType<ThirdPersonMover>();
            var cam = Object.FindAnyObjectByType<ThirdPersonCameraController>();
            if (cam) cam.enabled = false;
            mover.SetCameraTransform(root);
            mover.SetSprintHeld(true);
            Vector3 Position() => root.InverseTransformPoint(mover.transform.position);
            float dt = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 30;
            try
            {
                yield return Tap(Key.Q);
                Assert.IsFalse(memory.Playing, "A distant hint cannot build the bridge.");
                mover.SetMoveInput(Vector2.up);
                float until = Time.time + 6;
                while (Position().z < 10.2f && Time.time < until) yield return null;
                Assert.Greater(Position().z, 10f);
                mover.SetMoveInput(Vector2.left);
                yield return new WaitForSeconds(3);
                Assert.That(Position().x, Is.InRange(-2.8f, -2f), "No crossing without local Q");
                Assert.IsFalse(garden.Crossed);
                yield return Tap(Key.Q);
                Assert.IsTrue(memory.Playing);
                until = Time.time + 6;
                while (Position().x > -4.3f && Time.time < until) yield return null;
                mover.SetMoveInput(Vector2.zero);
                Assert.That(Position().x, Is.InRange(-6f, -4f));
                if (!fromShore)
                {
                    yield return new WaitForSeconds(20.2f);
                    Assert.IsFalse(memory.Playing);
                    Assert.Greater(Position().y, -.2f);
                    Assert.IsTrue(root.Find("Last foothold").gameObject.activeSelf);
                }
                mover.SetMoveInput(Vector2.left);
                until = Time.time + 5;
                while (Position().x > -9.25f && Time.time < until) yield return null;
                Assert.IsTrue(garden.Crossed);
                mover.SetMoveInput(Vector2.up);
                until = Time.time + 7;
                while (Position().z < 22.7f && Time.time < until) yield return null;
                mover.SetMoveInput(Vector2.zero);
                Assert.Greater(Position().z, 22.5f);
                Assert.AreEqual(fromShore, memory.Playing);
                Assert.AreEqual("goal.garden.open", garden.Step.stepTitleKey);
                yield return Tap(Key.E);
                yield return new WaitForSeconds(1);
                var save = SaveSystem.Read(SceneLoader.House);
                Assert.IsTrue(save.Solved(GardenPassage.Completed));
                Assert.AreEqual("house.talk", save.questStepId);
                Assert.IsTrue(root == null);
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(house, single);
                yield return null;
                Assert.IsNull(Object.FindAnyObjectByType<LivingPastPreview>());
                Assert.AreEqual("house.talk", Object.FindAnyObjectByType<QuestManager>().ActiveStep.stepId);
            }
            finally { Time.captureDeltaTime = dt; }
        }

        private IEnumerator LoadGardenAdditive()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                GardenScenePath,
                new LoadSceneParameters(LoadSceneMode.Additive));
            loadedScene = SceneManager.GetSceneByName("Dev_GardenTrial");
            SceneManager.SetActiveScene(loadedScene);
            yield return null;
            yield return null;
        }

        private IEnumerator Tap(params Key[] keys)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        private static void MovePlayer(ThirdPersonMover mover, Vector3 position)
        {
            var cc = mover.GetComponent<CharacterController>();
            cc.enabled = false;
            mover.transform.position = position;
            cc.enabled = true;
            mover.ResetVelocity();
            Physics.SyncTransforms();
        }

        [UnityTest]
        public IEnumerator GardenPrefabAndScene_IsolateJunctionsExcludeFromBuildAndWireHud()
        {
            Assert.IsFalse(
                EditorBuildSettings.scenes.Any(s => string.Equals(s.path, GardenScenePath, StringComparison.OrdinalIgnoreCase)),
                "Dev_GardenTrial.unity must NOT be included in EditorBuildSettings.");

            yield return LoadGardenAdditive();

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GardenPrefabPath);
            Assert.IsNotNull(prefab);

            var gardenRoot = GameObject.Find("PF_GardenTrial");
            Assert.IsNotNull(gardenRoot);

            Transform cartLeft = gardenRoot.transform.Find("PastBoards/Cart_Left");
            Transform swingRight = gardenRoot.transform.Find("PastBoards/Swing_Right");
            Assert.IsNotNull(cartLeft);
            Assert.IsNotNull(swingRight);
            Assert.AreEqual(14, cartLeft.childCount);
            Assert.AreEqual(14, swingRight.childCount);
            Assert.IsFalse(cartLeft.gameObject.activeSelf);
            Assert.IsFalse(swingRight.gameObject.activeSelf);
            Assert.AreEqual(0, cartLeft.GetComponentsInChildren<Collider>(true).Length);
            Assert.AreEqual(0, swingRight.GetComponentsInChildren<Collider>(true).Length);

            var anchors = Object.FindObjectsByType<MemoryAnchor>();
            var cartAnchor = anchors.Single(a => a.anchorId == "garden.turn.cart");
            var swingAnchor = anchors.Single(a => a.anchorId == "garden.turn.swing");
            var exitAnchor = anchors.Single(a => a.anchorId == "garden.exit");

            Assert.AreEqual(MemoryAnchorMode.Local, cartAnchor.mode);
            Assert.AreEqual(MemoryAnchorMode.Local, swingAnchor.mode);
            Assert.AreEqual(MemoryAnchorMode.Story, exitAnchor.mode);

            var cartLayer = cartAnchor.GetComponent<MemoryPastLayer>();
            var swingLayer = swingAnchor.GetComponent<MemoryPastLayer>();
            Assert.IsNotNull(cartLayer);
            Assert.IsNotNull(swingLayer);
            Assert.IsNull(exitAnchor.GetComponent<MemoryPastLayer>());

            CollectionAssert.AreEqual(new[] { cartLeft.gameObject }, cartLayer.pastObjects);
            CollectionAssert.AreEqual(new[] { swingRight.gameObject }, swingLayer.pastObjects);

            Assert.IsNotNull(Object.FindAnyObjectByType<DialogueManager>(FindObjectsInactive.Include));
            Assert.IsNotNull(Object.FindAnyObjectByType<EvidenceViewerUI>(FindObjectsInactive.Include));
        }

        [UnityTest]
        public IEnumerator GardenPlaytest_QRevealsOnlyNearestStretch_BoundaryCooldownAndInventoryWork()
        {
            yield return LoadGardenAdditive();

            var mover = Object.FindAnyObjectByType<ThirdPersonMover>();
            var flash = mover.GetComponent<MemoryFlashController>();
            var subtitles = Object.FindAnyObjectByType<SubtitleUI>(FindObjectsInactive.Include);
            var viewer = Object.FindAnyObjectByType<EvidenceViewerUI>(FindObjectsInactive.Include);
            Assert.IsNotNull(mover);
            Assert.IsNotNull(flash);
            Assert.IsNotNull(subtitles);
            Assert.IsNotNull(viewer);

            var anchors = Object.FindObjectsByType<MemoryAnchor>();
            var cartAnchor = anchors.Single(a => a.anchorId == "garden.turn.cart");
            var swingAnchor = anchors.Single(a => a.anchorId == "garden.turn.swing");
            var exitAnchor = anchors.Single(a => a.anchorId == "garden.exit");
            var cartLayer = cartAnchor.GetComponent<MemoryPastLayer>();
            var swingLayer = swingAnchor.GetComponent<MemoryPastLayer>();
            GameObject cartLeft = cartLayer.pastObjects[0];
            GameObject swingRight = swingLayer.pastObjects[0];

            cartAnchor.pulseDuration = 0.75f;
            swingAnchor.pulseDuration = 0.75f;
            exitAnchor.pulseDuration = 0.75f;
            flash.cooldown = 0.4f;

            // 1. At start embankment -> distant exit Story anchor
            MovePlayer(mover, new Vector3(0f, 0.885f, 0f));
            yield return Tap(Key.Q);
            Assert.IsTrue(exitAnchor.IsPulsing);
            Assert.IsFalse(cartLeft.activeSelf);
            Assert.IsFalse(swingRight.activeSelf);

            yield return new WaitForSeconds(0.85f);
            Assert.IsFalse(exitAnchor.IsPulsing);

            // 2. Tight 3D boundary check on cart localRadius (3.5m): just outside (~3.62m) vs just inside (~3.38m)
            float dy = Mathf.Abs(cartAnchor.transform.position.y - 0.1f); // ~1.0m
            float maxXz = Mathf.Sqrt(Mathf.Max(0.1f, cartAnchor.localRadius * cartAnchor.localRadius - dy * dy));
            Vector3 outsideCartPos = cartAnchor.transform.position + Vector3.back * (maxXz + 0.18f);
            outsideCartPos.y = 0.1f;
            MovePlayer(mover, outsideCartPos);
            yield return Tap(Key.Q);
            Assert.IsTrue(exitAnchor.IsPulsing);
            Assert.IsFalse(cartLayer.IsShowingPast);

            yield return new WaitForSeconds(0.85f);

            // 3. Inside cart localRadius (near boundary) -> reveals ONLY Cart_Left, spatial audio, beacon, RU/EN caption
            LocalizationService.SetLanguage("en", false);
            Vector3 insideCartPos = cartAnchor.transform.position + Vector3.back * (maxXz - 0.18f);
            insideCartPos.y = 0.1f;
            MovePlayer(mover, insideCartPos);
            yield return Tap(Key.Q);

            Assert.IsTrue(cartAnchor.IsPulsing);
            Assert.IsTrue(cartLayer.IsShowingPast);
            Assert.IsTrue(cartLeft.activeSelf);
            Assert.IsFalse(swingRight.activeSelf);
            Assert.IsTrue(cartLayer.ActiveBeaconVisual != null && cartLayer.ActiveBeaconVisual.activeSelf);
            Assert.IsTrue(cartLayer.LocalAudioSource != null && cartLayer.LocalAudioSource.isPlaying);
            StringAssert.Contains("[Creak of old boards over the water]", subtitles.CurrentFullText);

            // Rapid Q press during cooldown does nothing
            yield return Tap(Key.Q);
            Assert.IsTrue(cartLayer.IsShowingPast);

            // 4. Open Inventory during flash -> locks input/Q cleanly, close restores control, past boards restore on timer
            yield return Tap(Key.Tab);
            Assert.IsTrue(viewer.IsOpen);
            Assert.IsTrue(mover.IsInputPaused);
            yield return Tap(Key.Q);
            yield return Tap(Key.Escape);
            Assert.IsFalse(viewer.IsOpen);
            Assert.IsFalse(mover.IsInputPaused);

            yield return new WaitForSeconds(0.95f);
            Assert.IsFalse(cartLayer.IsShowingPast);
            Assert.IsFalse(cartLeft.activeSelf);

            // 5. At swing junction -> reveals ONLY Swing_Right, Cart_Left remains hidden
            LocalizationService.SetLanguage("ru", false);
            MovePlayer(mover, swingAnchor.transform.position + Vector3.right * 1.2f + Vector3.down * 0.9f);
            yield return Tap(Key.Q);
            Assert.IsTrue(swingAnchor.IsPulsing);
            Assert.IsTrue(swingLayer.IsShowingPast);
            Assert.IsTrue(swingRight.activeSelf);
            Assert.IsFalse(cartLeft.activeSelf);
            StringAssert.Contains("[Скрип старых досок над водой]", subtitles.CurrentFullText);

            yield return new WaitForSeconds(0.95f);
            Assert.IsFalse(swingLayer.IsShowingPast);
            Assert.IsFalse(swingRight.activeSelf);

            // 6. Walk unobstructed without Q: first wrong-turn straight to flooded fence, then back to cart, swing turn, and past gate to exit
            MovePlayer(mover, new Vector3(0f, 0.885f, 0f));
            var cam = Object.FindAnyObjectByType<ThirdPersonCameraController>();
            mover.SetCameraTransform(null); // use world-space +Z / -X for deterministic walk test
            if (cam != null) cam.enabled = false;
            mover.SetSprintHeld(true);

            // Travel forward to cart junction (z = 10.45), then continue straight toward flooded fence (z ~ 15.4)
            mover.SetMoveInput(Vector2.up);
            float walkDeadline = Time.time + 7f;
            while (Time.time < walkDeadline && mover.transform.position.z < 13.8f)
                yield return null;
            Assert.Greater(mover.transform.position.z, 13.0f, "Player should be able to walk straight past cart toward flooded fence.");

            // Walk back south to cart junction (z = 10.45)
            mover.SetMoveInput(Vector2.down);
            walkDeadline = Time.time + 5f;
            while (Time.time < walkDeadline && mover.transform.position.z > 10.6f)
                yield return null;
            Assert.Less(mover.transform.position.z, 11.2f, "Player should return smoothly from wrong turn to cart junction.");

            // Travel left to swing junction (x = -9.5)
            mover.SetMoveInput(Vector2.left);
            walkDeadline = Time.time + 6f;
            while (Time.time < walkDeadline && mover.transform.position.x > -9.2f)
                yield return null;
            Assert.Less(mover.transform.position.x, -8.5f, "Player should walk unobstructed from cart to swings.");

            // Travel forward through gate (z = 25.5)
            mover.SetMoveInput(Vector2.up);
            walkDeadline = Time.time + 7f;
            while (Time.time < walkDeadline && mover.transform.position.z < 24.5f)
                yield return null;
            mover.ClearExternalMoveInput();
            mover.ClearExternalSprint();
            Assert.Greater(mover.transform.position.z, 23.5f, "Player should walk unobstructed through the garden exit gate.");

            // At exit beyond swing radius -> Q triggers distant story goal
            yield return new WaitForSeconds(flash.cooldown);
            yield return Tap(Key.Q);
            Assert.IsTrue(exitAnchor.IsPulsing);
            Assert.IsFalse(swingRight.activeSelf);
        }

        [UnityTest]
        public IEnumerator GardenSceneSingleLaunch_WiresAudioFovPulseLocalizationAndPauseMenuCleanly()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                GardenScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            loadedScene = SceneManager.GetActiveScene();
            yield return null;
            yield return null;

            Assert.IsNotNull(LocalizationService.ActiveStringTable, "PF_NarrativeHUD LocalizationBootstrap must register LocalizationStrings on Single launch.");
            Assert.IsNotNull(Object.FindAnyObjectByType<MemoryFovPulse>(), "AudioManager must bind MemoryFovPulse on Single launch.");

            var mover = Object.FindAnyObjectByType<ThirdPersonMover>();
            var pause = Object.FindAnyObjectByType<PauseMenuController>(FindObjectsInactive.Include);
            var cartAnchor = Object.FindObjectsByType<MemoryAnchor>().Single(a => a.anchorId == "garden.turn.cart");
            var cartLayer = cartAnchor.GetComponent<MemoryPastLayer>();
            Assert.IsNotNull(mover);
            Assert.IsNotNull(pause);

            cartAnchor.pulseDuration = 0.8f;
            MovePlayer(mover, cartAnchor.transform.position + Vector3.back * 1.2f + Vector3.down * 0.9f);

            // Trigger Q on Single launch, then pause mid-flash via Escape, verify Q blocked & unpauses cleanly
            yield return Tap(Key.Q);
            Assert.IsTrue(cartLayer.IsShowingPast);

            yield return Tap(Key.Escape);
            Assert.IsTrue(pause.IsPaused);
            Assert.AreEqual(0f, Time.timeScale, 0.001f);
            yield return Tap(Key.Q);

            // Resume via Escape (and ensure no stray Q triggers on release frame)
            yield return Tap(Key.Escape, Key.Q);
            Assert.IsFalse(pause.IsPaused);
            Assert.AreEqual(1f, Time.timeScale, 0.001f);

            yield return new WaitForSeconds(cartAnchor.pulseDuration + 0.25f);
            Assert.IsFalse(cartLayer.IsShowingPast);
            Assert.IsFalse(cartLayer.pastObjects[0].activeSelf);

            var cleanup = SceneManager.CreateScene("Task20_SingleCleanup");
            SceneManager.SetActiveScene(cleanup);
            loadedScene = cleanup;
        }

        [UnityTest]
        public IEnumerator HouseChestRevealsOneKeyThenStaysEmptyAfterReload()
        {
            var state = new GameStateManager { currentScene = SceneLoader.House, questStepId = "house.box" };
            state.itemIds.AddRange(new[] { "ColdLighter", "BurnedLetter_Part1", "Photo_Ashwick_Full" });
            state.solvedIds.AddRange(new[] { GardenPassage.Completed, "Zone_02_House.witness" });
            SaveSystem.Write(state);
            const string path = "Assets/_Game/Scenes/Zone_02_House.unity";
            var single = new LoadSceneParameters(LoadSceneMode.Single);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(path, single);
            yield return null;
            var quest = Object.FindAnyObjectByType<QuestManager>();
            var tray = Object.FindAnyObjectByType<ChestKeyReveal>();
            Assert.AreSame(quest.box, tray.puzzle);
            var key = tray.transform.Find("Gate key");
            Assert.IsTrue(key && key.GetComponentsInChildren<MeshRenderer>().Length > 1);
            Assert.IsFalse(key.GetComponentsInChildren<Collider>().Any(c => c.enabled));
            MovePlayer(quest.pocket.GetComponent<ThirdPersonMover>(), new Vector3(0, .1f, 26.96f));
            quest.box.Interact(new PlayerContext(quest.pocket.gameObject, null, null));
            Assert.IsFalse(quest.box.TrySubmitCode("000"));
            Assert.IsFalse(quest.pocket.HasItem("Key_TowerPath"));
            float initialHeight = key.position.y;
            Assert.IsTrue(quest.box.TrySubmitCode("417"));
            Object.FindAnyObjectByType<CipherBoxUI>().Close();
            Assert.IsFalse(quest.box.TrySubmitCode("417"));
            yield return new WaitForSeconds(1.2f);
            Assert.AreEqual(initialHeight, key.position.y, .001f, "Key stays on the note while the lid opens");
            Assert.IsTrue(UIOverlayGate.IsLocked(quest.overlay));
            yield return new WaitForSeconds(1.45f);
            Assert.IsTrue(key == null);
            Assert.IsFalse(UIOverlayGate.IsLocked(quest.overlay));
            Assert.AreEqual("house.gate", quest.ActiveStep.stepId);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(path, single);
            yield return null;
            quest = Object.FindAnyObjectByType<QuestManager>();
            Assert.AreEqual(1, quest.pocket.ExportIds().Count(id => id == "Key_TowerPath"));
            Assert.IsTrue(quest.pocket.HasItem("Farewell"));
            Assert.IsNull(GameObject.Find("Gate key"));
        }

        [UnityTest]
        public IEnumerator HouseGateKeepsEarlyKeyAndLoadsTowerOnFoot() => WalkToTower(false);

        [UnityTest]
        public IEnumerator HouseGateRecoversEarlyUnlockFromOldSave() => WalkToTower(true);

        [UnityTest]
        public IEnumerator HouseGateLoadsTowerAfterSkippingTrigger() => WalkToTower(false, true);

        private IEnumerator WalkToTower(bool alreadySpent, bool skipTrigger = false)
        {
            // Start on the street after guessing 417, before speaking to the neighbour.
            var state = new GameStateManager { currentScene = SceneLoader.House, questStepId = "house.talk" };
            state.itemIds.AddRange(new[] { "ColdLighter", "BurnedLetter_Part1", "Farewell" });
            state.solvedIds.AddRange(new[] { GardenPassage.Completed, "Zone_02_House.box" });
            if (alreadySpent) state.solvedIds.Add("Zone_02_House.gate");
            else state.itemIds.Add("Key_TowerPath");
            SaveSystem.Write(state);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/_Game/Scenes/Zone_02_House.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var quest = Object.FindAnyObjectByType<QuestManager>();
            var mover = quest.pocket.GetComponent<ThirdPersonMover>();
            var sensor = mover.GetComponent<InteractionSensor>();
            var ctx = new PlayerContext(mover.gameObject, null, sensor);
            var dialogue = Object.FindAnyObjectByType<DialogueManager>();
            mover.SetCameraTransform(quest.transform);
            sensor.SetCameraTransform(mover.transform);
            MovePlayer(mover, quest.gate.transform.position + new Vector3(-.37f, .1f, -1.25f));
            mover.transform.rotation = Quaternion.identity;
            yield return Tap(Key.E);
            yield return InteractionAndDialoguePlayModeTests.WaitForContact(sensor);
            Assert.IsFalse(quest.gate.IsUnlocked);
            Assert.IsFalse(quest.exit.enabled);
            Assert.AreEqual(!alreadySpent, quest.pocket.HasItem("Key_TowerPath"));
            Assert.AreEqual(LocalizationService.GetText("goal.house.talk"), dialogue.SubtitleUI.CurrentFullText);

            quest.witness.Interact(ctx);
            for (int i = 0; i < 40 && dialogue.CurrentSequence; i++)
            {
                dialogue.AdvanceOrComplete();
                yield return null;
            }
            yield return null;
            Assert.AreEqual("house.cellar", quest.ActiveStep.stepId);
            quest.gate.Interact(ctx);
            Assert.AreEqual(LocalizationService.GetText("goal.house.cellar"), dialogue.SubtitleUI.CurrentFullText);
            foreach (var pickup in quest.pickups) pickup.Interact(ctx);
            yield return null;
            Assert.IsTrue(quest.pocket.HasItem("Photo_Ashwick_Full"));
            if (!alreadySpent)
            {
                Assert.AreEqual("house.gate", quest.ActiveStep.stepId);
                yield return Tap(Key.E);
                yield return InteractionAndDialoguePlayModeTests.WaitForContact(sensor);
                yield return new WaitForSeconds(.8f);
            }
            Assert.IsTrue(quest.gate.IsUnlocked && quest.exit.enabled);
            Assert.IsFalse(quest.pocket.HasItem("Key_TowerPath"));
            if (skipTrigger)
            {
                MovePlayer(mover, new Vector3(8.77f, .04f, 45.74f));
                yield return null;
                Assert.IsFalse(SceneLoader.IsLoading);
                MovePlayer(mover, new Vector3(8.55f, .04f, 51.26f));
            }
            else mover.SetMoveInput(Vector2.up);
            float deadline = Time.realtimeSinceStartup + 12;
            while (SceneManager.GetActiveScene().name == SceneLoader.House && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.AreEqual(SceneLoader.Tower, SceneManager.GetActiveScene().name);
            while (SceneLoader.IsLoading && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsFalse(SceneLoader.IsLoading);
            Assert.IsTrue(Object.FindAnyObjectByType<QuestManager>().pocket.HasItem("Photo_Ashwick_Full"));
        }

        [UnityTest]
        public IEnumerator TowerChestLetterHasOnePickupAndStaysGoneAfterConfession()
        {
            var state = new GameStateManager { currentScene = SceneLoader.Tower, questStepId = "tower.box" };
            state.itemIds.AddRange(new[] { "ColdLighter", "BurnedLetter_Part1", "Photo_Ashwick_Full" });
            state.solvedIds.Add("Zone_03_Tower.witness");
            SaveSystem.Write(state);
            const string path = "Assets/_Game/Scenes/Zone_03_Tower.unity";
            var single = new LoadSceneParameters(LoadSceneMode.Single);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(path, single);
            yield return null;
            var quest = Object.FindAnyObjectByType<QuestManager>();
            var mover = quest.pocket.GetComponent<ThirdPersonMover>();
            var sensor = mover.GetComponent<InteractionSensor>();
            sensor.SetCameraTransform(mover.transform);
            MovePlayer(mover, new Vector3(.75f, 5.1f, 45));
            mover.transform.rotation = Quaternion.LookRotation(Vector3.left);
            yield return Tap(Key.E);
            yield return InteractionAndDialoguePlayModeTests.WaitForContact(sensor);
            var ui = Object.FindAnyObjectByType<CipherBoxUI>();
            Assert.IsTrue(ui.IsOpen);
            Assert.IsTrue(quest.box.TrySubmitCode("071"));
            ui.Close();
            yield return new WaitForSeconds(.75f);
            var letter = quest.pickups.Single();
            Assert.IsTrue(letter.gameObject.activeInHierarchy);
            var paper = letter.GetComponentInChildren<MeshRenderer>().bounds;
            Assert.IsTrue(GameObject.Find("Tower tray").GetComponent<MeshRenderer>().bounds.Contains(paper.center));
            yield return Tap(Key.E);
            yield return InteractionAndDialoguePlayModeTests.WaitForContact(sensor);
            Assert.IsTrue(quest.pocket.HasItem("BurnedLetter_Combined"));
            Assert.IsFalse(letter.gameObject.activeSelf);
            yield return new WaitForSeconds(1);
            for (int i = 0; i < 40 && quest.dialogue.CurrentSequence; i++)
            {
                quest.dialogue.AdvanceOrComplete();
                yield return null;
            }
            yield return null;
            Assert.IsTrue(quest.State.Solved("truth"));
            Assert.IsNull(GameObject.Find("PF_BurnedLetter_Part2"));
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(path, single);
            yield return null;
            quest = Object.FindAnyObjectByType<QuestManager>();
            Assert.IsTrue(quest.pocket.HasItem("BurnedLetter_Combined"));
            Assert.IsFalse(quest.pickups.Single().gameObject.activeSelf);
            Assert.IsNull(GameObject.Find("PF_BurnedLetter_Part2"));
        }

        [UnityTest]
        public IEnumerator BaselineThreeZones_MenuToShoreHouseTowerAndEndingsWork()
        {
            // Shore hosts the shipwreck and loads the cabin additively.
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/_Game/Scenes/MainMenu.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var menu = Object.FindAnyObjectByType<MainMenuUI>();
            Assert.IsNotNull(menu);
            string requestedFromMenu = null;
            menu.SceneLoadOverride = s => requestedFromMenu = s;
            menu.OnNewGameClicked();
            if (menu.IsConfirmDialogOpen)
                menu.ConfirmNewGameOverwrite();
            Assert.AreEqual(SceneLoader.Shore, requestedFromMenu);

            // Verify Zone_01_Shore loads and key + gate transition targets Zone_02_House
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/_Game/Scenes/Zone_01_Shore.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var shoreQuest = Object.FindAnyObjectByType<QuestManager>();
            var shoreGate = Object.FindAnyObjectByType<ShoreGateDemo>();
            var shoreTransition = Object.FindAnyObjectByType<ZoneTransitionTrigger>();
            Assert.IsNotNull(shoreQuest);
            Assert.IsNotNull(shoreGate);
            Assert.IsNotNull(shoreTransition);
            Assert.AreEqual(SceneLoader.House, shoreTransition.targetScene);

            // Verify Zone_02_House quest chain reaches house.exit (code 417 + photo A/B)
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/_Game/Scenes/Zone_02_House.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var houseQuest = Object.FindAnyObjectByType<QuestManager>();
            Assert.IsNotNull(houseQuest);
            Assert.AreEqual("417", houseQuest.box.targetCode);

            // Verify Zone_03_Tower quest chain reaches tower.choice (code 071) and EndingManager A/B moods work
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/_Game/Scenes/Zone_03_Tower.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var towerQuest = Object.FindAnyObjectByType<QuestManager>();
            var ending = Object.FindAnyObjectByType<EndingManager>();
            Assert.IsNotNull(towerQuest);
            Assert.IsNotNull(ending);
            Assert.AreEqual("071", towerQuest.box.targetCode);
            var ctx = new PlayerContext(towerQuest.pocket.gameObject, null, null);
            towerQuest.box.Interact(ctx);
            Assert.IsTrue(towerQuest.box.TrySubmitCode("071"));
            yield return null;
            Assert.IsTrue(towerQuest.pocket.HasItem("Photo_Lamp"));

            var towerPickup = towerQuest.pickups.FirstOrDefault();
            Assert.IsNotNull(towerPickup);
            Assert.IsTrue(towerPickup.gameObject.activeSelf, "Solving 071 must reveal Zone_03_Tower letter pickup.");
            towerPickup.Interact(ctx);
            Assert.IsTrue(towerQuest.pocket.HasItem("BurnedLetter_Combined"));

            // Early 071 still plays the keeper and the confession. Never set truth in the test.
            float deadline = Time.realtimeSinceStartup + 10;
            while (!ending.CanInteract() && Time.realtimeSinceStartup < deadline)
            {
                if (towerQuest.dialogue.CurrentSequence) towerQuest.dialogue.AdvanceOrComplete();
                yield return null;
            }
            Assert.IsTrue(towerQuest.State.Solved(StoryFactIds.TowerWitness));
            Assert.IsTrue(towerQuest.State.CanInspectTicket);
            Assert.IsFalse(towerQuest.State.CanRevealTicket);

            Assert.IsTrue(ending.CanInteract(), "Zone_03_Tower should reach tower.choice so EndingManager can open A/B choice.");
            ending.Interact(ctx);
            Assert.IsTrue(ending.choices.activeSelf);
            Assert.IsTrue(ending.accept.interactable);
            Assert.IsTrue(ending.burn.interactable);
            ending.CancelChoice();
            Assert.IsFalse(ending.choices.activeSelf);

            Assert.IsNotNull(ending.sky);
            ending.sky.SetAtmosphereMood(AtmosphereMood.EndingARedemption, 0f);
            float endingAFog = RenderSettings.fogDensity;
            ending.sky.SetAtmosphereMood(AtmosphereMood.EndingBEscape, 0f);
            float endingBFog = RenderSettings.fogDensity;
            Assert.Less(endingAFog, endingBFog, "Ending A dawn fog must be lighter than Ending B deep mist.");

            // Cleanup back to an empty temp scene before TearDown
            var tempScene = SceneManager.CreateScene("Task20_CleanupScene");
            SceneManager.SetActiveScene(tempScene);
            loadedScene = tempScene;
        }
    }
}
#endif
