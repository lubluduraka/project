using MistAndEcho.Evidence;
using MistAndEcho.Interaction;
using MistAndEcho.Narrative;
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

        private MemoryAnchor Anchor(string id, Vector3 position, MemoryAnchorMode mode)
        {
            var anchor = new GameObject(id).AddComponent<MemoryAnchor>();
            anchor.transform.SetParent(player.transform);
            anchor.transform.position = position;
            anchor.anchorId = id;
            anchor.mode = mode;
            return anchor;
        }

        [Test]
        public void OverlapUsesLocalThenPriorityDistanceAndOrdinalId()
        {
            var story = Anchor("story", Vector3.zero, MemoryAnchorMode.Story);
            story.priority = 100;
            var cart = Anchor("garden.turn.cart", Vector3.left * 2, MemoryAnchorMode.Local);
            var swing = Anchor("garden.turn.swing", Vector3.right, MemoryAnchorMode.Local);
            cart.localRadius = swing.localRadius = 2;
            var anchors = new[] { story, cart, swing };
            Assert.AreSame(swing, MemoryFlashController.FindBest(Vector3.zero, anchors));
            cart.priority = 1;
            Assert.AreSame(cart, MemoryFlashController.FindBest(Vector3.zero, anchors));
            cart.priority = 0;
            swing.transform.position = Vector3.right * 2;
            Assert.AreSame(cart, MemoryFlashController.FindBest(Vector3.zero, anchors));
            System.Array.Reverse(anchors);
            Assert.AreSame(cart, MemoryFlashController.FindBest(Vector3.zero, anchors));
        }

        [Test]
        public void OnlyAvailableLocalInRadiusAndViewCanReplaceStory()
        {
            var story = Anchor("story", Vector3.back * 20, MemoryAnchorMode.Story);
            var local = Anchor("cart", Vector3.forward * 2, MemoryAnchorMode.Local);
            local.localRadius = 2;
            local.viewAngle = 90;
            local.requiredActiveObject = new GameObject("Route open");
            local.requiredActiveObject.transform.SetParent(player.transform);
            var anchors = new[] { local, story };
            MemoryAnchor Pick(Vector3 view) => MemoryFlashController.FindBest(Vector3.zero, anchors, view);
            Assert.AreSame(local, Pick(Vector3.forward));
            Assert.AreSame(story, Pick(Vector3.right));
            local.requiredActiveObject.SetActive(false);
            Assert.AreSame(story, Pick(Vector3.forward));
            local.requiredActiveObject.SetActive(true);
            local.SetAnchorActive(false);
            Assert.AreSame(story, Pick(Vector3.forward));
            local.SetAnchorActive(true);
            local.transform.position = Vector3.forward * 2.01f;
            Assert.AreSame(story, Pick(Vector3.forward));
            story.enabled = false;
            Assert.IsNull(Pick(Vector3.forward));
        }

        [Test]
        public void ChangingStoryTargetLeavesLocalAvailabilityAlone()
        {
            var quest = player.AddComponent<QuestManager>();
            var first = Anchor("first", Vector3.zero, MemoryAnchorMode.Story);
            var next = Anchor("next", Vector3.right, MemoryAnchorMode.Story);
            var local = Anchor("swing", Vector3.forward, MemoryAnchorMode.Local);
            var locked = Anchor("next", Vector3.left, MemoryAnchorMode.Local);
            locked.SetAnchorActive(false);
            quest.anchors = new[] { first, next, local, locked };
            quest.SetStoryAnchor("first");
            Assert.IsFalse(next.isActiveAnchor);
            Assert.IsTrue(local.isActiveAnchor);
            quest.SetStoryAnchor("next");
            Assert.IsFalse(first.isActiveAnchor);
            Assert.IsTrue(next.isActiveAnchor);
            Assert.IsTrue(local.isActiveAnchor);
            Assert.IsFalse(locked.isActiveAnchor);
        }

        [Test]
        public void PriorityThenDistanceAmongActiveAnchors()
        {
            var near = player.AddComponent<MemoryAnchor>();
            Assert.AreEqual(MemoryAnchorMode.Story, near.mode);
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
