#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using MistAndEcho.Audio;
using MistAndEcho.Player;
using MistAndEcho.Puzzles;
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
    public sealed class Task55LivingPastPlayModeTests
    {
        private readonly InputTestFixture input = new();
        private Keyboard keyboard;
        private Scene garden;
        private Transform root;
        private LivingPastPreview preview;
        private Color fog;
        private float density, scale, step;

        [UnitySetUp]
        public IEnumerator LoadGarden()
        {
            input.Setup();
            keyboard = InputSystem.AddDevice<Keyboard>();
            scale = Time.timeScale;
            step = Time.captureDeltaTime;
            Time.timeScale = 1f;
            Time.captureDeltaTime = 1f / 30;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                MemoryLookPreview.Garden, new LoadSceneParameters(LoadSceneMode.Additive));
            garden = SceneManager.GetSceneByName("Dev_GardenTrial");
            SceneManager.SetActiveScene(garden);
            yield return null;
            root = GameObject.Find("PF_GardenTrial").transform;
            fog = RenderSettings.fogColor;
            density = RenderSettings.fogDensity;
            Assert.IsNull(root.GetComponent<LivingPastPreview>());
            Assert.IsTrue(EditorApplication.ExecuteMenuItem(LivingPastPreview.MenuPath));
            preview = root.GetComponent<LivingPastPreview>();
            Assert.IsTrue(preview.isActiveAndEnabled);
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            Time.timeScale = scale;
            Time.captureDeltaTime = step;
            if (garden.isLoaded) yield return SceneManager.UnloadSceneAsync(garden);
            input.TearDown();
        }

        private IEnumerator Tap(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        private static void MoveTo(float x, float z)
        {
            var mover = Object.FindAnyObjectByType<ThirdPersonMover>();
            var controller = mover.GetComponent<CharacterController>();
            controller.enabled = false;
            mover.transform.position = new Vector3(x, .15f, z);
            controller.enabled = true;
            mover.ResetVelocity();
            Physics.SyncTransforms();
        }

        private void AssertRestored()
        {
            Assert.IsFalse(preview.Playing);
            Assert.AreEqual(fog, RenderSettings.fogColor);
            Assert.AreEqual(density, RenderSettings.fogDensity, .00001f);
            Assert.IsFalse(root.Find("TwinSwing/Seat").GetComponent<Renderer>().forceRenderingOff);
            Assert.IsFalse(root.Find("Sightline/HouseFrame/Lower window").GetComponent<Renderer>().forceRenderingOff);
        }

        [UnityTest]
        public IEnumerator CartRepeatsOnlyAfterCooldownAndRestoresAfterTwentyGameSeconds()
        {
            MoveTo(0, 8.4f);
            yield return new WaitForSecondsRealtime(2.3f); // Allow the ambient field to finish fading in.
            var bank = Resources.Load<AudioBank>("MistAndEchoAudio");
            var field = Object.FindAnyObjectByType<AmbientZonePlayer>().GetComponents<AudioSource>()
                .Single(s => s.clip == bank.field);
            float volume = field.volume;
            var cart = root.Find("MemorySockets/garden.turn.cart").GetComponent<MemoryPastLayer>();
            var seat = root.Find("TwinSwing/Memory swing high/Seat");
            var windows = root.Find("Sightline/HouseFrame/Memory windows");
            var laugh = root.Find("LivingPastLaugh").GetComponent<AudioSource>();
            var foot = root.Find("LivingPastStep0").GetComponent<AudioSource>();
            var planks = root.Find("Memory boardwalk/Living planks");
            int echoes = 0;
            cart.anchor.EchoStarted += _ => echoes++;

            yield return Tap(Key.Q);
            Assert.IsTrue(cart.IsShowingPast && preview.Playing);
            Assert.IsTrue(root.Find("Living ripples").gameObject.activeInHierarchy);
            Assert.IsTrue(planks.gameObject.activeInHierarchy);
            yield return Tap(Key.Q);
            Assert.AreEqual(1, echoes);
            yield return new WaitForSeconds(1.45f);
            Assert.Greater(preview.Steps, 0);
            Assert.IsTrue(foot.isPlaying);
            Assert.AreSame(bank.sfx, foot.outputAudioMixerGroup);
            Assert.Less(field.volume, volume);
            Assert.AreNotEqual(fog, RenderSettings.fogColor);
            yield return new WaitForSeconds(3.1f);
            Assert.IsFalse(cart.IsShowingPast);
            Assert.IsTrue(laugh.isPlaying);
            Assert.AreSame(bank.sfx, laugh.outputAudioMixerGroup);
            Assert.IsTrue(windows.GetComponentsInChildren<Light>().Count(l => l.intensity > 0) >= 2);
            Assert.IsTrue(seat.gameObject.activeInHierarchy);
            var position = seat.position;
            int steps = preview.Steps;
            Time.timeScale = 0;
            yield return null;
            yield return null;
            Assert.AreEqual(position, seat.position);
            Assert.AreEqual(steps, preview.Steps);
            Assert.IsFalse(laugh.isPlaying);
            Time.timeScale = 1;
            yield return new WaitForSeconds(.62f);
            Assert.Greater(Vector3.Distance(position, seat.position), .05f);

            yield return Tap(Key.Q);
            Assert.AreEqual(2, echoes);
            Assert.AreEqual(0, preview.Steps);
            Assert.Greater(planks.parent.localPosition.y, .2f);
            yield return new WaitForSeconds(19.7f);
            Assert.IsTrue(preview.Playing);
            yield return new WaitForSeconds(.5f);
            AssertRestored();
            Assert.AreEqual(volume, field.volume, .001f);
            Assert.IsFalse(planks.gameObject.activeInHierarchy);
            Assert.IsFalse(windows.gameObject.activeInHierarchy);
            Assert.IsFalse(laugh.isPlaying);
        }

        [UnityTest]
        public IEnumerator AllLooksAtSwingAndDisableDuringPulse()
        {
            MoveTo(-8f, 10.45f);
            var swing = root.Find("MemorySockets/garden.turn.swing").GetComponent<MemoryPastLayer>();
            var slat = swing.pastObjects[0].GetComponentInChildren<MeshRenderer>(true);
            var boards = root.Find("Memory boardwalk/Living planks").GetComponent<MeshRenderer>();
            foreach (var key in new[] { Key.F7, Key.F8, Key.F6 })
            {
                yield return Tap(key);
                Assert.AreEqual((int)key - (int)Key.F6, (int)preview.Selected);
                AssertRestored();
                yield return Tap(Key.Q);
                Assert.IsTrue(swing.IsShowingPast && preview.Playing);
                Assert.IsTrue(slat.forceRenderingOff);
                Assert.AreEqual((float)preview.Selected, boards.sharedMaterial.GetFloat("_Style"));
                yield return new WaitForSeconds(1.8f);
                Assert.Greater(preview.Steps, 0);
                if (key != Key.F6) yield return new WaitForSeconds(3.4f);
            }
            Assert.IsTrue(EditorApplication.ExecuteMenuItem(LivingPastPreview.MenuPath));
            AssertRestored();
            Assert.IsFalse(slat.forceRenderingOff);
            yield return null;
            Assert.IsTrue(boards == null && root.Find("LivingPastLaugh") == null);
        }

        [UnityTest]
        public IEnumerator DistantQKeepsItsGuideAndPreviewsAreMutuallyExclusive()
        {
            yield return Tap(Key.Q);
            Assert.IsTrue(root.Find("MemorySockets/garden.exit").GetComponent<MemoryAnchor>().IsPulsing);
            AssertRestored();
            Assert.IsTrue(EditorApplication.ExecuteMenuItem(MemoryLookPreview.MenuPath));
            yield return null;
            yield return null;
            var comparison = root.GetComponent<MemoryLookPreview>();
            Assert.IsTrue(comparison.isActiveAndEnabled);
            Assert.IsFalse(preview.enabled);
            Assert.IsTrue(EditorApplication.ExecuteMenuItem(LivingPastPreview.MenuPath));
            Assert.IsFalse(preview.enabled);
            Assert.AreEqual(1, root.Cast<Transform>().Count(t => t.name == "Memory boardwalk"));
        }
    }
}
#endif
