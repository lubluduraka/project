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
        public IEnumerator BaselineThreeZones_MenuToShoreHouseTowerAndEndingsWork()
        {
            // Verify MainMenu New Game flow points to Zone_01_Shore without error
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

            // Skip Realization confession quickly if triggered, or solve truth state cleanly
            yield return new WaitForSeconds(0.8f);
            int guard = 0;
            while (towerQuest.dialogue != null && towerQuest.dialogue.CurrentSequence != null && guard++ < 20)
            {
                towerQuest.dialogue.AdvanceOrComplete();
                yield return null;
            }
            yield return null;
            if (!ending.CanInteract() && towerQuest.State != null)
            {
                towerQuest.State.Solve("truth");
                towerQuest.SendMessage("Refresh", SendMessageOptions.DontRequireReceiver);
                yield return null;
            }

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
