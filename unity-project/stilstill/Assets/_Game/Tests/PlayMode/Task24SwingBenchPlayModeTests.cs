#if UNITY_EDITOR
using System.Collections;
using MistAndEcho.Core;
using MistAndEcho.Narrative;
using MistAndEcho.Puzzles;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MistAndEcho.Tests.PlayMode
{
    public sealed class Task24SwingBenchPlayModeTests
    {
        private const string Path = "Assets/_Game/Dev/SwingBench/TASK24_SwingBench.unity";
        private static IEnumerator Drain(DialogueManager d)
        {
            var script = d.CurrentSequence;
            Assert.IsNotNull(script);
            int cap = script.Lines.Count * 3;
            while (d.CurrentSequence == script && cap-- > 0) { d.AdvanceOrComplete(); yield return null; }
            Assert.AreNotSame(script, d.CurrentSequence);
        }

        readonly UnityEngine.InputSystem.InputTestFixture devices = new();
        [SetUp]
        public void SetUpInput() => devices.Setup();

        [UnityTearDown]
        public IEnumerator UnloadRehearsal()
        {
            var scene = SceneManager.GetSceneByName("TASK24_SwingBench");
            if (scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
            devices.TearDown();
        }

        [UnityTest]
        public IEnumerator Bench_RunWithExistingPlayerAndHud_NoPermanentSlot()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(Path, new LoadSceneParameters(LoadSceneMode.Additive));
            yield return null; yield return null;
            var b = Object.FindAnyObjectByType<SwingBench>();
            Assert.NotNull(b);
            Assert.IsFalse(b.Session.swingPhotoRecorded);
            b.player.TriggerInteract(); yield return null;
            yield return Drain(b.dialogue);
            Assert.IsTrue(b.Session.swingJarMemory);
            yield return Drain(b.dialogue);
            Assert.IsTrue(b.swing.ChooseFirst(true));
            yield return Drain(b.dialogue);
            yield return null;
            b.player.TriggerInteract(); yield return null;
            Assert.AreEqual(SwingMemorySequence.Beat.Running, b.swing.Current);
            var target = b.swing.secondSeat.position;
            float until = Time.realtimeSinceStartup + 15;
            while ((b.player.transform.position - target).sqrMagnitude > .45f && Time.realtimeSinceStartup < until)
            {
                var dif = target - b.player.transform.position;
                var forward = b.cameraRig.transform.forward; forward.y = 0; forward.Normalize();
                var right = b.cameraRig.transform.right; right.y = 0; right.Normalize();
                b.player.SetMoveInput(new Vector2(Vector3.Dot(dif, right), Vector3.Dot(dif, forward)).normalized);
                yield return null;
            }
            b.player.SetMoveInput(Vector2.zero);
            Assert.Less((b.player.transform.position - target).sqrMagnitude, 1f);
            while (!b.Session.swingPhotoRecorded && Time.realtimeSinceStartup < until) yield return null;
            Assert.AreEqual(SwingPhotoStates.Together, b.Session.swingPhotoState);
            yield return Drain(b.dialogue);
            Assert.AreEqual(SwingMemorySequence.Beat.Done, b.swing.Current);
            Assert.IsFalse(UIOverlayGate.IsLocked(b.overlay));
            Assert.IsEmpty(b.Session.itemIds);
            b.Restart();
            Assert.IsFalse(b.Session.swingPhotoRecorded || b.Session.swingJarMemory);
        }
    }
}
#endif
