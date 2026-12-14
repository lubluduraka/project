using MistAndEcho.Evidence;
using MistAndEcho.Interaction;
using MistAndEcho.Player;
using MistAndEcho.Puzzles;
using NUnit.Framework;
using UnityEngine;

namespace MistAndEcho.Tests.EditMode
{
    public sealed class Task08PuzzlesEditModeTests
    {
        private GameObject player;
        private EvidenceInventory inventory;
        private EvidenceItemSO key;
        private PlayerContext context;

        [SetUp]
        public void SetUp()
        {
            player = new GameObject("Test player");
            inventory = player.AddComponent<EvidenceInventory>();
            key = ScriptableObject.CreateInstance<EvidenceItemSO>();
            key.itemId = "Key_ShoreGate";
            context = new PlayerContext(player, null, null);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(player);
            Object.DestroyImmediate(key);
        }

        [TestCase("417")]
        [TestCase("0417")]
        public void RequiresExactCodeAndRewardsOnce(string code)
        {
            var box = player.AddComponent<CipherBoxPuzzle>();
            box.targetCode = code;
            box.rewardEvidence = key;
            int events = 0;
            box.onSolved.AddListener(() => events++);
            box.Interact(context);
            Assert.IsFalse(box.TrySubmitCode("4170"));
            Assert.IsFalse(box.TrySubmitCode(code.Substring(1)));
            Assert.IsFalse(inventory.HasItem(key));
            Assert.IsTrue(box.TrySubmitCode(code));
            Assert.IsTrue(inventory.HasItem(key));
            Assert.IsFalse(box.CanInteract());
            Assert.IsFalse(box.TrySubmitCode(code));
            Assert.AreEqual(1, events);
        }

        [TestCase("00")]
        [TestCase("12345")]
        [TestCase("abc")]
        public void RejectsInvalidConfiguration(string code)
        {
            var box = player.AddComponent<CipherBoxPuzzle>();
            box.targetCode = code;
            Assert.IsFalse(box.TrySubmitCode(code));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void DoorRequiresKeyAndFiresOnce(bool consume)
        {
            var door = player.AddComponent<KeyLockInteractable>();
            door.requiredKey = key;
            door.consumeKeyOnUnlock = consume;
            int opened = 0;
            door.onUnlocked.AddListener(() => opened++);
            door.Interact(context);
            Assert.IsFalse(door.IsUnlocked);
            inventory.AddItem(key);
            door.Interact(context);
            door.Interact(context);
            Assert.IsTrue(door.IsUnlocked);
            Assert.AreEqual(!consume, inventory.HasItem(key));
            Assert.AreEqual(1, opened);
        }

        [Test]
        public void PriorityThenDistanceAmongActiveAnchors()
        {
            var near = player.AddComponent<MemoryAnchor>();
            var far = new GameObject("Far").AddComponent<MemoryAnchor>();
            far.transform.SetParent(player.transform);
            far.transform.position = Vector3.forward * 30;
            var anchors = new[] { far, near };
            Assert.AreSame(near, MemoryFlashController.FindBest(Vector3.zero, anchors));
            far.priority = 1;
            Assert.AreSame(far, MemoryFlashController.FindBest(Vector3.zero, anchors));
            far.SetAnchorActive(false);
            Assert.AreSame(near, MemoryFlashController.FindBest(Vector3.zero, anchors));
            near.enabled = false;
            Assert.IsNull(MemoryFlashController.FindBest(Vector3.zero, anchors));
        }
    }
}