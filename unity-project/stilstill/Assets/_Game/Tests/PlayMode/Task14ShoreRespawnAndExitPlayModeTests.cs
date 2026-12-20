#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using MistAndEcho.Core;
using MistAndEcho.Evidence;
using MistAndEcho.Interaction;
using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using MistAndEcho.Player;
using MistAndEcho.Puzzles;
using MistAndEcho.Shore;
using MistAndEcho.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MistAndEcho.Tests.PlayMode
{
    public sealed class Task14ShoreRespawnAndExitPlayModeTests
    {
        private const string TransitionPrefabPath = "Assets/_Game/Prefabs/Puzzles/PF_ZoneTransitionTrigger.prefab";
        private const string DemoUiPrefabPath = "Assets/_Game/Prefabs/UI/PF_DemoCompleteUI.prefab";
        private const string OverlayAssetPath = "Assets/_Game/ScriptableObjects/Events/OnUIOverlayToggled.asset";
        private const string StringTablePath = "Assets/_Game/ScriptableObjects/Localization/LocalizationStrings.asset";

        private readonly InputTestFixture _inputFixture = new InputTestFixture();
        private readonly List<Object> _cleanupObjects = new List<Object>();
        private string _previousLanguage;
        private LocalizedStringTableSO _previousStrings;
        private LocalizedTextureTableSO _previousTextures;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _inputFixture.Setup();
            InputSystem.AddDevice<Keyboard>();
            UIOverlayGate.ResetAll();
            _previousLanguage = LocalizationService.CurrentLanguage;
            _previousStrings = LocalizationService.ActiveStringTable;
            _previousTextures = LocalizationService.ActiveTextureTable;

            var table = AssetDatabase.LoadAssetAtPath<LocalizedStringTableSO>(StringTablePath);
            LocalizationService.RegisterTables(table, _previousTextures);
            LocalizationService.SetLanguage("ru", savePreference: false);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            for (int i = _cleanupObjects.Count - 1; i >= 0; i--)
            {
                if (_cleanupObjects[i] != null)
                    Object.DestroyImmediate(_cleanupObjects[i]);
            }
            _cleanupObjects.Clear();

            if (SceneManager.GetSceneByName(SceneLoader.Shore).isLoaded)
                yield return SceneManager.UnloadSceneAsync(SceneLoader.Shore);

            _inputFixture.TearDown();
            UIOverlayGate.ResetAll();
            LocalizationService.RegisterTables(_previousStrings, _previousTextures);
            if (!string.IsNullOrEmpty(_previousLanguage))
                LocalizationService.SetLanguage(_previousLanguage, savePreference: false);
            yield return null;
        }

        private T Track<T>(T obj) where T : Object
        {
            _cleanupObjects.Add(obj);
            return obj;
        }

        private (GameObject root, GameObject playerGo, CharacterController cc, ThirdPersonMover mover, EvidenceInventory inv, Transform spawnPoint)
            CreateTempRig(bool addExtraChildColliders)
        {
            GameObject root = Track(new GameObject("TASK14_TestEnv"));

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Ground";
            ground.transform.SetParent(root.transform, false);
            ground.transform.position = new Vector3(0f, -0.5f, 0f);
            ground.transform.localScale = new Vector3(30f, 1f, 30f);

            GameObject spawnGo = new GameObject("PlayerSpawnPoint");
            spawnGo.transform.SetParent(root.transform, false);
            spawnGo.transform.position = new Vector3(0f, 0.05f, 0f);

            GameObject playerGo = new GameObject("Player");
            playerGo.tag = "Player";
            playerGo.transform.SetParent(root.transform, false);
            playerGo.transform.position = spawnGo.transform.position;

            CharacterController cc = playerGo.AddComponent<CharacterController>();
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.height = 1.8f;
            cc.radius = 0.32f;
            cc.minMoveDistance = 0f;

            ThirdPersonMover mover = playerGo.AddComponent<ThirdPersonMover>();
            EvidenceInventory inv = playerGo.AddComponent<EvidenceInventory>();

            if (addExtraChildColliders)
            {
                var c1 = new GameObject("PlayerHitbox_Torso");
                c1.transform.SetParent(playerGo.transform, false);
                c1.transform.localPosition = new Vector3(0f, 1.0f, 0f);
                c1.AddComponent<BoxCollider>().size = new Vector3(0.45f, 0.6f, 0.45f);

                var c2 = new GameObject("PlayerHitbox_Foot");
                c2.transform.SetParent(playerGo.transform, false);
                c2.transform.localPosition = new Vector3(0f, 0.3f, 0f);
                c2.AddComponent<SphereCollider>().radius = 0.25f;
            }

            Physics.SyncTransforms();
            return (root, playerGo, cc, mover, inv, spawnGo.transform);
        }

        [UnityTest]
        public IEnumerator OutOfBoundsRespawn_PreservesKeyInventoryAndDoorState_AndRestoresMovement()
        {
            var env = CreateTempRig(addExtraChildColliders: false);

            var keyItem = Track(ScriptableObject.CreateInstance<EvidenceItemSO>());
            keyItem.itemId = "Key_ShoreGate";
            keyItem.title = "Gate Key";
            env.inv.AddItem(keyItem);

            GameObject doorGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            doorGo.transform.SetParent(env.root.transform, false);
            doorGo.transform.position = new Vector3(3f, 1f, 3f);
            var keyLock = doorGo.AddComponent<KeyLockInteractable>();
            keyLock.requiredKey = keyItem;

            GameObject respawnGo = new GameObject("WaterRespawn");
            respawnGo.transform.SetParent(env.root.transform, false);
            respawnGo.transform.position = new Vector3(0f, 1f, -6f);
            var waterCol = respawnGo.AddComponent<BoxCollider>();
            waterCol.isTrigger = true;
            waterCol.size = new Vector3(8f, 3f, 3f);

            var respawn = respawnGo.AddComponent<OutOfBoundsRespawn>();
            respawn.Configure(env.spawnPoint, env.cc, minY: -3f, enableYCheck: true);

            GameObject prop = GameObject.CreatePrimitive(PrimitiveType.Cube);
            prop.transform.SetParent(env.root.transform, false);
            prop.transform.position = new Vector3(0f, 1f, -6f);
            prop.AddComponent<Rigidbody>().isKinematic = true;
            Vector3 propPosBefore = prop.transform.position;

            yield return WaitSimulatedSeconds(0.15f);

            // Only player may trigger respawn.
            Physics.SyncTransforms();
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(0, respawn.RespawnCount, "Non-player object must not trigger OutOfBoundsRespawn.");
            Assert.Less(Vector3.Distance(propPosBefore, prop.transform.position), 0.01f);

            // 1. Fall below Y threshold while holding key.
            env.cc.enabled = false;
            env.playerGo.transform.position = new Vector3(2f, -4.5f, 4f);
            env.cc.enabled = true;
            Physics.SyncTransforms();
            yield return WaitSimulatedSeconds(0.12f);

            Assert.AreEqual(1, respawn.RespawnCount, "Player falling below Y threshold should respawn once.");
            Assert.Less(Vector3.Distance(env.playerGo.transform.position, env.spawnPoint.position), 0.25f);
            Assert.IsTrue(env.inv.HasItem("Key_ShoreGate"), "Key must stay in inventory after fall respawn.");
            Assert.IsTrue(env.cc.enabled, "CharacterController must remain enabled after respawn.");

            // Verify movement resumes normally.
            Vector3 afterFallPos = env.playerGo.transform.position;
            env.mover.SetMoveInput(Vector2.up);
            yield return WaitSimulatedSeconds(0.45f);
            env.mover.SetMoveInput(Vector2.zero);
            Assert.Greater(Vector3.Distance(afterFallPos, env.playerGo.transform.position), 0.35f,
                "Player must be able to move immediately after OutOfBoundsRespawn.");

            // 2. Unlock door, then hit deep water trigger.
            keyLock.Interact(new PlayerContext(env.playerGo, null, null, env.mover));
            Assert.IsTrue(keyLock.IsUnlocked, "Door should unlock with Key_ShoreGate.");

            yield return WaitSimulatedSeconds(0.25f);
            env.cc.enabled = false;
            env.playerGo.transform.position = new Vector3(0f, 1f, -6f);
            env.cc.enabled = true;
            Physics.SyncTransforms();
            yield return new WaitForFixedUpdate();
            yield return null;

            Assert.AreEqual(2, respawn.RespawnCount, "Deep water trigger should respawn player.");
            Assert.Less(Vector3.Distance(env.playerGo.transform.position, env.spawnPoint.position), 0.25f);
            Assert.IsTrue(env.inv.HasItem("Key_ShoreGate"), "Key must stay in inventory after water respawn.");
            Assert.IsTrue(keyLock.IsUnlocked, "Unlocked door state must persist after respawn.");

            Vector3 afterWaterPos = env.playerGo.transform.position;
            env.mover.SetMoveInput(Vector2.up);
            yield return WaitSimulatedSeconds(0.45f);
            env.mover.SetMoveInput(Vector2.zero);
            Assert.Greater(Vector3.Distance(afterWaterPos, env.playerGo.transform.position), 0.35f,
                "Player movement must work after water trigger respawn.");
        }

        [UnityTest]
        public IEnumerator ZoneTransitionTrigger_DisabledUntilKeyLockUnlocked_AndMultiColliderPlayerFiresOnce()
        {
            var env = CreateTempRig(addExtraChildColliders: true);

            var keyItem = Track(ScriptableObject.CreateInstance<EvidenceItemSO>());
            keyItem.itemId = "Key_ShoreGate";
            env.inv.AddItem(keyItem);

            GameObject doorGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            doorGo.transform.SetParent(env.root.transform, false);
            doorGo.transform.position = new Vector3(0f, 1f, 4f);
            var keyLock = doorGo.AddComponent<KeyLockInteractable>();
            keyLock.requiredKey = keyItem;

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TransitionPrefabPath);
            Assert.IsNotNull(prefab, "PF_ZoneTransitionTrigger.prefab not found.");
            GameObject triggerGo = Object.Instantiate(prefab, env.root.transform);
            // Remove QuestManager on temp standalone test instance so standalone TASK-14 wiring is verified directly.
            var qm = triggerGo.GetComponent<QuestManager>();
            if (qm != null)
                Object.DestroyImmediate(qm);

            triggerGo.transform.position = new Vector3(0f, 1f, 8f);
            var trigger = triggerGo.GetComponent<ZoneTransitionTrigger>();
            var boxCol = triggerGo.GetComponent<BoxCollider>();
            Assert.IsNotNull(trigger);
            Assert.IsNotNull(boxCol);

            var overlay = AssetDatabase.LoadAssetAtPath<BoolEventChannelSO>(OverlayAssetPath);
            trigger.Configure(SceneLoader.House, keyLock, overlay, lockedAtStart: true);

            int transitionCalls = 0;
            bool capturedCarryProgress = false;
            string capturedScene = null;
            trigger.CanLoadSceneOverride = _ => true;
            trigger.TransitionRequestOverride = (scene, carry) =>
            {
                transitionCalls++;
                capturedScene = scene;
                capturedCarryProgress = carry;
                return true;
            };

            yield return null;
            Assert.IsFalse(boxCol.enabled, "Exit trigger collider must start disabled before gate unlocks.");

            // Multi-collider player enters exit zone while locked -> 0 requests.
            env.cc.enabled = false;
            env.playerGo.transform.position = triggerGo.transform.position;
            env.cc.enabled = true;
            Physics.SyncTransforms();
            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.AreEqual(0, transitionCalls, "Locked exit trigger must ignore player entry.");

            // Move player clear, unlock KeyLockInteractable -> trigger enables automatically via onUnlocked.
            env.cc.enabled = false;
            env.playerGo.transform.position = env.spawnPoint.position;
            env.cc.enabled = true;
            keyLock.Interact(new PlayerContext(env.playerGo, null, null, env.mover));
            Assert.IsTrue(keyLock.IsUnlocked);
            Assert.IsTrue(boxCol.enabled, "Exit trigger must enable via KeyLockInteractable.onUnlocked.");

            // Now multi-collider player (3 colliders) steps into exit -> exactly 1 request.
            env.cc.enabled = false;
            env.playerGo.transform.position = triggerGo.transform.position;
            env.cc.enabled = true;
            Physics.SyncTransforms();
            yield return new WaitForFixedUpdate();
            yield return WaitSimulatedSeconds(0.15f);

            Assert.AreEqual(1, transitionCalls, "Multi-collider player must fire exactly ONE transition request.");
            Assert.AreEqual(SceneLoader.House, capturedScene);
            Assert.IsTrue(capturedCarryProgress, "Transition request must pass carryProgress=true so loader preserves progress.");
        }

        [UnityTest]
        public IEnumerator ZoneTransitionTrigger_FailedSceneLoad_ReleasesLockForRetry()
        {
            var env = CreateTempRig(addExtraChildColliders: false);

            GameObject triggerGo = new GameObject("ExitTrigger", typeof(BoxCollider), typeof(ZoneTransitionTrigger));
            triggerGo.transform.SetParent(env.root.transform, false);
            triggerGo.transform.position = new Vector3(0f, 1f, 6f);
            triggerGo.GetComponent<BoxCollider>().size = new Vector3(4f, 3f, 4f);

            var trigger = triggerGo.GetComponent<ZoneTransitionTrigger>();
            trigger.Configure(SceneLoader.House, lockedAtStart: false);

            int attempts = 0;
            bool shouldSucceed = false;
            trigger.CanLoadSceneOverride = _ => true;
            trigger.TransitionRequestOverride = (_, __) =>
            {
                attempts++;
                return shouldSucceed;
            };

            yield return null;

            env.cc.enabled = false;
            env.playerGo.transform.position = triggerGo.transform.position;
            env.cc.enabled = true;
            Physics.SyncTransforms();
            yield return new WaitForFixedUpdate();
            yield return null;

            Assert.AreEqual(1, attempts);
            Assert.IsFalse(trigger.IsTransitionPending, "Failed transition request must release lock so player can retry.");

            // Allow brief retry cooldown (0.25s) to elapse, then re-try transition.
            shouldSucceed = true;
            yield return WaitSimulatedSeconds(0.32f);
            yield return new WaitForFixedUpdate();
            yield return null;

            Assert.AreEqual(2, attempts, "Subsequent trigger evaluation after failure should retry cleanly.");
            Assert.IsTrue(trigger.IsTransitionPending);
        }

        [UnityTest]
        public IEnumerator ZoneTransitionTrigger_UnavailableScene_ShowsSingleRuEnDemoPanel_LocksOverlay_AndRestartGrantsSingleStartingEvidence()
        {
            var env = CreateTempRig(addExtraChildColliders: true);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TransitionPrefabPath);
            var demoPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DemoUiPrefabPath).GetComponent<DemoCompleteUI>();
            var overlay = AssetDatabase.LoadAssetAtPath<BoolEventChannelSO>(OverlayAssetPath);
            Assert.IsNotNull(prefab);
            Assert.IsNotNull(demoPrefab);

            GameObject triggerGo = Object.Instantiate(prefab, env.root.transform);
            var qm = triggerGo.GetComponent<QuestManager>();
            if (qm != null)
                Object.DestroyImmediate(qm);
            triggerGo.transform.position = new Vector3(0f, 1f, 7f);

            var trigger = triggerGo.GetComponent<ZoneTransitionTrigger>();
            trigger.Configure(SceneLoader.House, null, overlay, demoPrefab, lockedAtStart: false);
            trigger.CanLoadSceneOverride = _ => false;

            yield return null;

            env.cc.enabled = false;
            env.playerGo.transform.position = triggerGo.transform.position;
            env.cc.enabled = true;
            Physics.SyncTransforms();
            yield return new WaitForFixedUpdate();
            yield return WaitSimulatedSeconds(0.15f);

            DemoCompleteUI[] panels = Object.FindObjectsByType<DemoCompleteUI>();
            Assert.AreEqual(1, panels.Length, "Must instantiate exactly one DemoCompleteUI panel.");
            DemoCompleteUI panel = panels[0];
            Assert.IsTrue(panel.IsOpen, "DemoCompleteUI must open when destination scene is unavailable.");
            Assert.IsTrue(UIOverlayGate.IsLocked(overlay), "Opening DemoCompleteUI must lock input via UIOverlayGate.");

            // Check RU strings.
            Assert.AreEqual("Берег позади", panel.TitleText.text);
            Assert.AreEqual("Начать заново", panel.RestartButtonLabel.text);

            // Switch to EN live and verify localized text updates.
            LocalizationService.SetLanguage("en", savePreference: false);
            yield return null;
            Assert.AreEqual("Beyond the Shore", panel.TitleText.text);
            Assert.AreEqual("Restart Demo", panel.RestartButtonLabel.text);

            // Closing panel releases UIOverlayGate lock.
            panel.Close();
            yield return null;
            Assert.IsFalse(panel.IsOpen);
            Assert.IsFalse(UIOverlayGate.IsLocked(overlay), "Closing DemoCompleteUI must release UIOverlayGate.");

            // Re-open with Zone_01_Shore restart callback and verify clean restart with single starting items.
            bool restarted = false;
            trigger.RestartOverride = () => restarted = true;
            panel.Show(overlay, () => restarted = true);
            Assert.IsTrue(UIOverlayGate.IsLocked(overlay));

            panel.TriggerRestart();
            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.IsTrue(restarted, "Restart button must invoke restart handler.");
            Assert.IsFalse(UIOverlayGate.IsLocked(overlay), "Restarting demo must release UIOverlayGate.");

            // Load Zone_01_Shore cleanly to confirm starting items are granted once (no duplicates).
            yield return SceneManager.LoadSceneAsync(SceneLoader.Shore, LoadSceneMode.Additive);
            yield return null;
            Object.FindAnyObjectByType<ShoreWakeUpSequence>()?.SkipWakeUp();
            var shoreGate = Object.FindAnyObjectByType<ShoreGateDemo>();
            Assert.IsNotNull(shoreGate);
            var shoreInv = shoreGate.player.GetComponent<EvidenceInventory>();
            var ids = shoreInv.ExportIds();
            Assert.AreEqual(1, ids.Count(id => id == "ColdLighter"), "ColdLighter must be granted once on shore restart.");
            Assert.AreEqual(1, ids.Count(id => id == "BurnedLetter_Part1"), "BurnedLetter_Part1 must be granted once on shore restart.");
        }

        private static IEnumerator WaitSimulatedSeconds(float seconds, int maxFrames = 5000)
        {
            float elapsed = 0f;
            int frames = 0;
            while (elapsed < seconds && frames < maxFrames)
            {
                yield return null;
                elapsed += Time.deltaTime;
                frames++;
            }
        }
    }
}
#endif
