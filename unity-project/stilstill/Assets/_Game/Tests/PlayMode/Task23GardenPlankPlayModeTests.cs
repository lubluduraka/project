using System.Collections;
using MistAndEcho.Core;
using MistAndEcho.Narrative;
using MistAndEcho.Puzzles;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace MistAndEcho.Tests.PlayMode
{
    public sealed class Task23GardenPlankPlayModeTests
    {
        [UnityTest]
        public IEnumerator OnlyTheVisualDipsOnce_NoColliderOrControlChange()
        {
            var root = new GameObject("Third plank");
            var player = new GameObject("Tester");
            var channel = ScriptableObject.CreateInstance<BoolEventChannelSO>();
            try
            {
                root.transform.position = Vector3.right * 90;
                player.transform.position = Vector3.right * 95;
                var trigger = root.AddComponent<BoxCollider>();
                trigger.isTrigger = true;
                var p = root.AddComponent<GardenLoosePlankTrigger>();
                p.overlay = channel;
                p.player = player.AddComponent<CharacterController>();
                p.visual = new GameObject("Board").transform;
                p.visual.SetParent(root.transform, false);
                int hits = 0;
                p.Dipped += () => hits++;
                Assert.IsFalse(p.TryDip(trigger));
                var menu = new object(); UIOverlayGate.Acquire(channel, menu);
                Assert.IsFalse(p.TryDip(p.player));
                UIOverlayGate.Release(channel, menu);
                Assert.IsTrue(p.TryDip(p.player));
                Assert.IsFalse(p.TryDip(p.player));
                yield return new WaitForSeconds(.19f);
                Assert.Less(p.visual.localPosition.y, 0);
                Assert.AreEqual(0, Quaternion.Angle(Quaternion.identity, trigger.transform.rotation));
                yield return new WaitForSeconds(.9f);
                Assert.AreEqual(Vector3.zero, p.visual.localPosition);
                Assert.AreEqual(1, hits);
                Assert.IsTrue(trigger.enabled && trigger.isTrigger && p.player.enabled);
                Assert.IsFalse(UIOverlayGate.IsLocked(channel));
                Assert.IsFalse(p.TryDip(p.player));
            }
            finally
            {
                Object.DestroyImmediate(root); Object.DestroyImmediate(player);
                Object.DestroyImmediate(channel);
            }
        }
    }
}
