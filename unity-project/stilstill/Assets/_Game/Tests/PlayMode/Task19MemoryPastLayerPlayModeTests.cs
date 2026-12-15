#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using MistAndEcho.Audio;
using MistAndEcho.Evidence;
using MistAndEcho.Narrative;
using MistAndEcho.Player;
using MistAndEcho.Puzzles;
using MistAndEcho.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MistAndEcho.Tests.PlayMode
{
    public sealed class Task19MemoryPastLayerPlayModeTests
    {
        private const string SandboxScenePath = "Assets/_Game/Scenes/Sandbox_Test.unity";
        private const string BaseAnchorPrefabPath = "Assets/_Game/Prefabs/Puzzles/PF_MemoryAnchor.prefab";

        private readonly InputTestFixture input = new();
        private Keyboard keyboard;
        private Scene sandbox;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.timeScale = 1f;
            input.Setup();
            keyboard = InputSystem.AddDevice<Keyboard>();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                SandboxScenePath,
                new LoadSceneParameters(LoadSceneMode.Additive));
            sandbox = SceneManager.GetSceneByName("Sandbox_Test");
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            if (sandbox.isLoaded)
                yield return SceneManager.UnloadSceneAsync(sandbox);
            input.TearDown();
        }

        private IEnumerator Tap(params Key[] keys)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        private static void MovePlayer(MemoryFlashController player, Vector3 position)
        {
            var controller = player.GetComponent<CharacterController>();
            controller.enabled = false;
            player.transform.position = position;
            controller.enabled = true;
            Physics.SyncTransforms();
        }

        [UnityTest]
        public IEnumerator LocalFlashShowsPastHidesPresentSanitizesPhysicsAndDoesNotTriggerNeighbor()
        {
            var flash = Object.FindAnyObjectByType<MemoryFlashController>();
            var subtitles = Object.FindAnyObjectByType<SubtitleUI>();
            var swing = Object.FindObjectsByType<MemoryAnchor>().Single(a => a.anchorId == "garden.turn.swing");
            var swingLayer = swing.GetComponent<MemoryPastLayer>();
            Assert.IsNotNull(swingLayer, "Task16_GardenSwing must have MemoryPastLayer wired.");
            Assert.IsNotNull(swingLayer.pastObjects);
            Assert.IsNotNull(swingLayer.presentObjectsToHide);

            GameObject pastBoards = swingLayer.pastObjects[0];
            GameObject presentReeds = swingLayer.presentObjectsToHide[0];
            Assert.IsFalse(pastBoards.activeSelf);
            Assert.IsTrue(presentReeds.activeSelf);

            // Neighboring anchor 8m away with its own past layer: must NOT fire on global event.
            var neighborGo = new GameObject("NeighborPastAnchor");
            SceneManager.MoveGameObjectToScene(neighborGo, sandbox);
            neighborGo.transform.position = swing.transform.position + new Vector3(8f, 0f, 0f);
            var neighborAnchor = neighborGo.AddComponent<MemoryAnchor>();
            neighborAnchor.anchorId = "garden.turn.neighbor";
            neighborAnchor.mode = MemoryAnchorMode.Local;
            neighborAnchor.localRadius = 2.5f;
            var neighborPastObj = new GameObject("NeighborPastObj");
            neighborPastObj.transform.SetParent(neighborGo.transform, false);
            neighborPastObj.SetActive(false);
            var neighborLayer = neighborGo.AddComponent<MemoryPastLayer>();
            neighborLayer.anchor = neighborAnchor;
            neighborLayer.pastObjects = new[] { neighborPastObj };
            neighborLayer.BindAnchor();

            // Scene object with collider, rigidbody, pickup interactable, nested anchor, and playOnAwake AudioSource.
            var hazardGo = new GameObject("TestHazardPast");
            SceneManager.MoveGameObjectToScene(hazardGo, sandbox);
            hazardGo.transform.position = swing.transform.position + Vector3.up * 0.5f;
            var boxCol = hazardGo.AddComponent<BoxCollider>();
            var rb = hazardGo.AddComponent<Rigidbody>();
            rb.isKinematic = false;
            rb.detectCollisions = true;
            var pickup = hazardGo.AddComponent<EvidencePickupInteractable>();
            var nestedAnchorGo = new GameObject("NestedAnchor");
            nestedAnchorGo.transform.SetParent(hazardGo.transform, false);
            var nestedAnchor = nestedAnchorGo.AddComponent<MemoryAnchor>();
            var childAudioGo = new GameObject("ChildPlayOnAwakeAudio");
            childAudioGo.transform.SetParent(hazardGo.transform, false);
            var childAudio = childAudioGo.AddComponent<AudioSource>();
            childAudio.playOnAwake = true;
            childAudio.clip = swingLayer.localSoundClip;
            hazardGo.SetActive(false);

            // Prefab asset entry to verify ghost cloning + stripping + cleanup.
            GameObject ghostSourcePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BaseAnchorPrefabPath);
            Assert.IsNotNull(ghostSourcePrefab);
            var originalPastObjects = swingLayer.pastObjects;
            swingLayer.pastObjects = new[] { pastBoards, hazardGo, ghostSourcePrefab };

            // Use a longer synthetic clip so audio remains playing smoothly during checks.
            AudioClip longClip = AudioClip.Create("LongTestClip", 44100 * 5, 1, 44100, false);
            AudioClip originalClip = swingLayer.localSoundClip;
            swingLayer.localSoundClip = longClip;
            swing.pulseDuration = 0.8f;

            MovePlayer(flash, swing.transform.position + Vector3.left + Vector3.up * 0.05f);
            int globalEvents = 0;
            void OnGlobal() => globalEvents++;
            flash.onMemoryFlashTriggered.Raised += OnGlobal;

            try
            {
                yield return Tap(Key.Q);

                Assert.AreEqual(1, globalEvents, "Global onMemoryFlashTriggered event must still fire once.");
                Assert.IsTrue(swing.IsPulsing);
                Assert.IsTrue(swingLayer.IsShowingPast);

                Assert.IsTrue(pastBoards.activeSelf);
                Assert.IsFalse(presentReeds.activeSelf);
                Assert.IsTrue(swingLayer.soundBeaconVisual.activeSelf);
                Assert.IsTrue(swingLayer.soundBeaconLight.enabled);
                Assert.AreEqual(1, swingLayer.SpawnedGhostCount);

                Assert.IsNotNull(swingLayer.LocalAudioSource);
                Assert.IsTrue(swingLayer.LocalAudioSource.isPlaying);
                Assert.AreEqual(1f, swingLayer.LocalAudioSource.spatialBlend, 0.001f);
                AudioBank bank = Resources.Load<AudioBank>("MistAndEchoAudio");
                if (bank != null && bank.sfx != null)
                    Assert.AreSame(bank.sfx, swingLayer.LocalAudioSource.outputAudioMixerGroup);

                Assert.IsTrue(hazardGo.activeSelf);
                Assert.IsFalse(boxCol.enabled);
                Assert.IsTrue(rb.isKinematic);
                Assert.IsFalse(rb.detectCollisions);
                Assert.IsFalse(pickup.enabled);
                Assert.IsFalse(nestedAnchor.enabled);
                Assert.IsFalse(childAudio.enabled);

                Assert.IsFalse(neighborLayer.IsShowingPast);
                Assert.IsFalse(neighborPastObj.activeSelf);

                Assert.AreEqual(swing.Whisper, subtitles.CurrentFullText);
                StringAssert.Contains(swingLayer.ResolvedSoundCaption, subtitles.CurrentFullText);

                yield return new WaitForSeconds(swing.pulseDuration + 0.25f);

                Assert.IsFalse(swing.IsPulsing);
                Assert.IsFalse(swingLayer.IsShowingPast);
                Assert.IsFalse(pastBoards.activeSelf);
                Assert.IsTrue(presentReeds.activeSelf);
                Assert.IsFalse(swingLayer.soundBeaconVisual.activeSelf);
                Assert.IsFalse(swingLayer.soundBeaconLight.enabled);
                Assert.IsFalse(swingLayer.LocalAudioSource.isPlaying);
                Assert.AreEqual(0, swingLayer.SpawnedGhostCount);

                Assert.IsFalse(hazardGo.activeSelf);
                Assert.IsTrue(boxCol.enabled);
                Assert.IsFalse(rb.isKinematic);
                Assert.IsTrue(rb.detectCollisions);
                Assert.IsTrue(pickup.enabled);
                Assert.IsTrue(nestedAnchor.enabled);
                Assert.IsTrue(childAudio.enabled);
            }
            finally
            {
                flash.onMemoryFlashTriggered.Raised -= OnGlobal;
                swingLayer.RestoreAll();
                swingLayer.pastObjects = originalPastObjects;
                swingLayer.localSoundClip = originalClip;
                Object.Destroy(longClip);
            }
        }

        [UnityTest]
        public IEnumerator ThreeRepeatsInterruptionPauseAnchorDisableStepChangeAndUnloadLeaveNoLeaks()
        {
            var flash = Object.FindAnyObjectByType<MemoryFlashController>();
            var swing = Object.FindObjectsByType<MemoryAnchor>().Single(a => a.anchorId == "garden.turn.swing");
            var swingLayer = swing.GetComponent<MemoryPastLayer>();
            GameObject pastBoards = swingLayer.pastObjects[0];
            GameObject presentReeds = swingLayer.presentObjectsToHide[0];

            AudioClip longClip = AudioClip.Create("LongRepeatClip", 44100 * 6, 1, 44100, false);
            AudioClip originalClip = swingLayer.localSoundClip;
            swingLayer.localSoundClip = longClip;
            swing.pulseDuration = 0.7f;
            flash.cooldown = 0.05f;

            var quest = flash.gameObject.AddComponent<QuestManager>();
            quest.anchors = Object.FindObjectsByType<MemoryAnchor>();
            var fisherman = quest.anchors.Single(a => a.anchorId == "fisherman");
            var storyPastObj = new GameObject("StoryPastTemp");
            SceneManager.MoveGameObjectToScene(storyPastObj, sandbox);
            storyPastObj.SetActive(false);
            var fishermanLayer = fisherman.gameObject.AddComponent<MemoryPastLayer>();
            fishermanLayer.anchor = fisherman;
            fishermanLayer.pastObjects = new[] { storyPastObj };
            fishermanLayer.playLocalSound = false;
            fishermanLayer.autoCreateBeaconIfMissing = true;
            fishermanLayer.BindAnchor();

            try
            {
                MovePlayer(flash, swing.transform.position + Vector3.left + Vector3.up * 0.05f);

                // Repeat 1: natural end
                yield return Tap(Key.Q);
                Assert.IsTrue(swingLayer.IsShowingPast);
                Assert.IsTrue(pastBoards.activeSelf);
                Assert.IsFalse(presentReeds.activeSelf);
                yield return new WaitForSeconds(swing.pulseDuration + 0.2f);
                Assert.IsFalse(swingLayer.IsShowingPast);
                Assert.IsFalse(pastBoards.activeSelf);
                Assert.IsTrue(presentReeds.activeSelf);

                // Repeat 2: pause (Time.timeScale == 0) + unpause + mid-pulse interruption (Repeat 3)
                yield return Tap(Key.Q);
                Assert.IsTrue(swingLayer.IsShowingPast);
                Assert.IsTrue(swingLayer.LocalAudioSource.isPlaying);

                Time.timeScale = 0f;
                yield return null;
                Assert.IsTrue(swingLayer.IsShowingPast);
                Assert.IsFalse(swingLayer.LocalAudioSource.isPlaying, "Audio must pause when Time.timeScale == 0.");

                Time.timeScale = 1f;
                yield return null;
                Assert.IsTrue(swingLayer.IsShowingPast);
                Assert.IsTrue(swingLayer.LocalAudioSource.isPlaying, "Audio must unpause when Time.timeScale resumes.");

                // Repeat 3: interrupt mid-pulse
                yield return new WaitForSeconds(0.1f);
                yield return Tap(Key.Q);
                Assert.IsTrue(swingLayer.IsShowingPast);
                Assert.IsTrue(pastBoards.activeSelf);
                Assert.IsFalse(presentReeds.activeSelf);
                Assert.IsTrue(swingLayer.LocalAudioSource.isPlaying);

                // Disable anchor mid-pulse -> immediate clean restore
                swing.SetAnchorActive(false);
                Assert.IsFalse(swing.IsPulsing);
                Assert.IsFalse(swingLayer.IsShowingPast);
                Assert.IsFalse(pastBoards.activeSelf);
                Assert.IsTrue(presentReeds.activeSelf);
                Assert.IsFalse(swingLayer.soundBeaconVisual.activeSelf);
                Assert.IsFalse(swingLayer.soundBeaconLight.enabled);
                Assert.IsFalse(swingLayer.LocalAudioSource.isPlaying);

                // Quest step change mid-pulse on Story anchor -> immediate clean restore
                swing.SetAnchorActive(true);
                quest.SetStoryAnchor("fisherman");
                MovePlayer(flash, Vector3.zero + Vector3.up * 0.05f);
                yield return new WaitForSeconds(flash.cooldown + 0.05f);
                yield return Tap(Key.Q);
                Assert.IsTrue(fisherman.IsPulsing);
                Assert.IsTrue(fishermanLayer.IsShowingPast);
                Assert.IsTrue(storyPastObj.activeSelf);
                Assert.IsNotNull(fishermanLayer.ActiveBeaconVisual);
                Assert.IsTrue(fishermanLayer.ActiveBeaconVisual.activeSelf);

                quest.SetStoryAnchor("fog");
                Assert.IsFalse(fisherman.IsPulsing);
                Assert.IsFalse(fishermanLayer.IsShowingPast);
                Assert.IsFalse(storyPastObj.activeSelf);
                Assert.IsFalse(fishermanLayer.ActiveBeaconVisual.activeSelf);
            }
            finally
            {
                Time.timeScale = 1f;
                swingLayer.RestoreAll();
                fishermanLayer.RestoreAll();
                swingLayer.localSoundClip = originalClip;
                Object.Destroy(longClip);
            }
        }

        [UnityTest]
        public IEnumerator SeparateLayerCannotHideItsOwnParent()
        {
            var swing = Object.FindObjectsByType<MemoryAnchor>().Single(a => a.anchorId == "garden.turn.swing");
            swing.GetComponent<MemoryPastLayer>().enabled = false;
            var parent = new GameObject("LayerParent");
            SceneManager.MoveGameObjectToScene(parent, sandbox);
            var child = new GameObject("Layer");
            child.transform.SetParent(parent.transform, false);
            var layer = child.AddComponent<MemoryPastLayer>();
            layer.anchor = swing;
            layer.presentObjectsToHide = new[] { parent, swing.gameObject };
            layer.BindAnchor();
            swing.TriggerEcho();
            Assert.IsTrue(parent.activeSelf && swing.isActiveAndEnabled && layer.IsShowingPast);
            swing.SetAnchorActive(false);
            Assert.IsFalse(layer.IsShowingPast);
            yield return null;
        }

        [UnityTest]
        public IEnumerator PlayerKeepsFootingWhenPastBoardsDisappear()
        {
            var flash = Object.FindAnyObjectByType<MemoryFlashController>();
            var swing = Object.FindObjectsByType<MemoryAnchor>().Single(a => a.anchorId == "garden.turn.swing");
            var boards = swing.GetComponent<MemoryPastLayer>().pastObjects[0];
            MovePlayer(flash, boards.transform.GetChild(0).position + Vector3.up * .05f);
            yield return new WaitForSeconds(.3f);
            float floor = flash.transform.position.y;
            swing.pulseDuration = .7f;
            yield return Tap(Key.Q);
            Assert.IsTrue(boards.activeInHierarchy);
            Assert.IsFalse(boards.GetComponentsInChildren<Collider>().Any(c => c.enabled));
            yield return new WaitForSeconds(swing.pulseDuration + .3f);
            Assert.IsFalse(boards.activeInHierarchy);
            Assert.AreEqual(floor, flash.transform.position.y, .05f);
            Assert.IsTrue(flash.GetComponent<CharacterController>().isGrounded);
        }

        [UnityTest]
        public IEnumerator GhostIsInertInSpawnFrameAndHiddenImmediatelyOnInterruption()
        {
            var swing = Object.FindObjectsByType<MemoryAnchor>().Single(a => a.anchorId == "garden.turn.swing");
            var layer = swing.GetComponent<MemoryPastLayer>();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BaseAnchorPrefabPath);
            layer.pastObjects = new[] { prefab };
            swing.TriggerEcho();
            var ghost = layer.transform.Find(prefab.name + "_Ghost");
            Assert.IsTrue(ghost && ghost.gameObject.activeInHierarchy);
            Assert.IsFalse(ghost.GetComponentsInChildren<Collider>(true).Any(c => c.enabled));
            Assert.IsFalse(ghost.GetComponentsInChildren<MemoryAnchor>(true).Any(a => a.enabled));

            swing.SetAnchorActive(false);
            Assert.IsFalse(ghost && ghost.gameObject.activeInHierarchy);
            yield return null;
            Assert.IsTrue(ghost == null);
        }

        [UnityTest]
        public IEnumerator UnloadingDuringEchoRemovesSourceBeaconAndGhost()
        {
            var swing = Object.FindObjectsByType<MemoryAnchor>().Single(a => a.anchorId == "garden.turn.swing");
            var layer = swing.GetComponent<MemoryPastLayer>();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BaseAnchorPrefabPath);
            layer.pastObjects = new[] { prefab };
            layer.soundBeaconVisual = null;
            layer.autoCreateBeaconIfMissing = true;
            swing.TriggerEcho();
            var beacon = layer.ActiveBeaconVisual;
            var audio = layer.LocalAudioSource;
            var ghost = layer.transform.Find(prefab.name + "_Ghost");
            Assert.IsTrue(beacon && audio && ghost && layer.IsShowingPast);
            Assert.IsFalse(beacon.GetComponentsInChildren<Collider>().Any(c => c.enabled));
            yield return SceneManager.UnloadSceneAsync(sandbox);
            yield return null;
            Assert.IsTrue(beacon == null && audio == null && ghost == null);
        }

        [UnityTest]
        public IEnumerator OrdinaryAnchorsWithoutPastLayerKeepDefaultEchoAndSound()
        {
            var flash = Object.FindAnyObjectByType<MemoryFlashController>();
            var anchors = Object.FindObjectsByType<MemoryAnchor>();
            var fog = anchors.Single(a => a.anchorId == "fog");
            var fisherman = anchors.Single(a => a.anchorId == "fisherman");

            Assert.IsNull(fog.GetComponent<MemoryPastLayer>());
            Assert.IsNull(fisherman.GetComponent<MemoryPastLayer>());
            Assert.IsFalse(fog.SuppressDefaultEchoAudio);
            Assert.IsFalse(fisherman.SuppressDefaultEchoAudio);

            var quest = flash.gameObject.AddComponent<QuestManager>();
            quest.anchors = anchors;
            quest.SetStoryAnchor("fog");
            MovePlayer(flash, Vector3.zero + Vector3.up * 0.05f);

            yield return Tap(Key.Q);
            Assert.IsTrue(fog.IsPulsing);
        }

        [UnityTest]
        public IEnumerator PlayOnAwakePastAudioAndBeaconScaleRestoreCleanlyAfterMidPulseInterrupts()
        {
            var flash = Object.FindAnyObjectByType<MemoryFlashController>();
            var swing = Object.FindObjectsByType<MemoryAnchor>().Single(a => a.anchorId == "garden.turn.swing");
            var swingLayer = swing.GetComponent<MemoryPastLayer>();
            GameObject[] originalPastObjects = swingLayer.pastObjects;

            AudioClip testClip = AudioClip.Create("PastAwakeClip", 44100 * 2, 1, 44100, false);
            var pastAwakeGo = new GameObject("PastAwakeAudioHazard");
            SceneManager.MoveGameObjectToScene(pastAwakeGo, sandbox);
            var awakeAudio = pastAwakeGo.AddComponent<AudioSource>();
            awakeAudio.clip = testClip;
            awakeAudio.playOnAwake = true;
            awakeAudio.enabled = true;
            pastAwakeGo.SetActive(false);

            GameObject beaconGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            SceneManager.MoveGameObjectToScene(beaconGo, sandbox);
            beaconGo.transform.position = swing.transform.position + Vector3.up * 0.5f;
            Vector3 initialBeaconScale = new(0.4f, 0.4f, 0.4f);
            beaconGo.transform.localScale = initialBeaconScale;
            var beaconLight = beaconGo.AddComponent<Light>();
            float initialLightIntensity = 1.75f;
            beaconLight.intensity = initialLightIntensity;

            GameObject[] combinedPast = originalPastObjects.Concat(new[] { pastAwakeGo }).ToArray();
            GameObject originalBeaconVisual = swingLayer.soundBeaconVisual;
            Light originalBeaconLight = swingLayer.soundBeaconLight;

            swingLayer.pastObjects = combinedPast;
            swingLayer.soundBeaconVisual = beaconGo;
            swingLayer.soundBeaconLight = beaconLight;
            swing.pulseDuration = 0.8f;
            flash.cooldown = 0.05f;

            try
            {
                MovePlayer(flash, swing.transform.position + Vector3.left + Vector3.up * 0.05f);

                for (int i = 0; i < 3; i++)
                {
                    yield return Tap(Key.Q);
                    Assert.IsTrue(swingLayer.IsShowingPast);
                    Assert.IsTrue(pastAwakeGo.activeSelf);
                    yield return null;
                    yield return new WaitForSeconds(0.1f);
                }

                swingLayer.RestoreAll();

                Assert.IsFalse(swingLayer.IsShowingPast);
                Assert.IsFalse(pastAwakeGo.activeSelf);
                Assert.IsFalse(awakeAudio.isPlaying, "playOnAwake audio on inactive past object must not keep playing after RestoreAll().");
                Assert.AreEqual(initialBeaconScale.x, beaconGo.transform.localScale.x, 0.001f);
                Assert.AreEqual(initialBeaconScale.y, beaconGo.transform.localScale.y, 0.001f);
                Assert.AreEqual(initialBeaconScale.z, beaconGo.transform.localScale.z, 0.001f);
                Assert.AreEqual(initialLightIntensity, beaconLight.intensity, 0.001f);
            }
            finally
            {
                swingLayer.RestoreAll();
                swingLayer.pastObjects = originalPastObjects;
                swingLayer.soundBeaconVisual = originalBeaconVisual;
                swingLayer.soundBeaconLight = originalBeaconLight;
                Object.Destroy(testClip);
            }
        }
    }
}
#endif
