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
            Assert.AreEqual(LivingPastPreview.Look.Fireflies, preview.Selected);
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
            var timings = new System.Collections.Generic.List<Vector4>();
            planks.GetComponent<MeshFilter>().sharedMesh.GetUVs(1, timings);
            var slats = timings.Distinct().OrderBy(p => p.w).ToArray();
            int nearest = System.Array.FindIndex(slats, p => p.x == 0f);
            Assert.That(nearest, Is.InRange(1, slats.Length - 2));
            Assert.AreEqual(slats[nearest - 1].x, slats[nearest + 1].x);
            for (int i = 0; i < slats.Length; i++)
                if (i != nearest)
                    Assert.Greater(slats[i].x, slats[i + (i < nearest ? 1 : -1)].x);
            Assert.Greater(slats.Max(p => p.x), 3f);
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
            var chains = root.GetComponentsInChildren<MeshRenderer>()
                .Where(r => r.name.StartsWith("Oxidised chain ")).ToArray();
            Assert.AreEqual(8, chains.Length);
            Assert.AreEqual(4, chains.Count(r => r.forceRenderingOff));
            foreach (var chain in chains.Where(r => !r.forceRenderingOff))
            {
                var board = chain.transform.parent.Find("Seat");
                Assert.IsNotNull(board);
                var end = board.InverseTransformPoint(chain.transform.TransformPoint(Vector3.up));
                Assert.Less(Mathf.Abs(end.y), .12f);
                Assert.Less(Mathf.Abs(end.z), .04f);
                Assert.That(Mathf.Abs(end.x), Is.InRange(.4f, .48f));
            }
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

            var beforeRefresh = seat.position;
            float mist = RenderSettings.fogDensity;
            yield return Tap(Key.Q);
            Assert.AreEqual(2, echoes);
            Assert.IsTrue(windows.gameObject.activeInHierarchy);
            Assert.IsTrue(seat.gameObject.activeInHierarchy);
            Assert.Less(Vector3.Distance(beforeRefresh, seat.position), .18f);
            Assert.AreEqual(mist, RenderSettings.fogDensity, .0001f);
            Assert.AreEqual(0, preview.Steps);
            Assert.Greater(planks.parent.localPosition.y, .2f);
            Assert.Greater(planks.GetComponent<Renderer>().sharedMaterial.GetVector("_Drop").x, 5f);
            yield return new WaitForSeconds(19.7f);
            Assert.IsTrue(preview.Playing);
            yield return new WaitForSeconds(.5f);
            AssertRestored();
            Assert.AreEqual(volume, field.volume, .001f);
            Assert.IsFalse(planks.gameObject.activeInHierarchy);
            Assert.IsFalse(windows.gameObject.activeInHierarchy);
            Assert.IsTrue(chains.All(r => !r.forceRenderingOff));
            Assert.IsFalse(laugh.isPlaying);
        }

        [UnityTest]
        public IEnumerator SimultaneousLookAndQKeepThePulseAwayFromRyeAndRestoreBothMarkers()
        {
            MoveTo(0, 10.45f);
            var anchor = root.Find("MemorySockets/garden.turn.cart").GetComponent<MemoryAnchor>();
            var glow = anchor.glow;
            var pulse = anchor.pulseLight.transform;
            var glowRenderer = glow.GetComponent<Renderer>();
            var originalGlow = glowRenderer.sharedMaterial;
            var beacon = anchor.GetComponent<MemoryPastLayer>().soundBeaconVisual.GetComponent<Renderer>();
            var originalBeacon = beacon.sharedMaterial;
            var glowPosition = glow.localPosition;
            var lightPosition = pulse.localPosition;
            var head = new Vector3(0, 1.7f, 10.45f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Q, Key.F8));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return new WaitForSeconds(1.3f);
            Assert.AreEqual(LivingPastPreview.Look.Fireflies, preview.Selected);
            Assert.IsTrue(preview.Playing);
            Assert.Greater(Vector3.Distance(glow.position, head), 1f);
            Assert.Greater(Vector3.Distance(pulse.position, head), 1f);
            // Sample the rendered state after LateUpdate, before the next pulse coroutine tick.
            yield return new WaitForFixedUpdate();
            Assert.Greater(glow.localScale.x, .03f);
            Assert.Less(glow.localScale.x, .16f);
            Assert.Less(anchor.pulseLight.intensity, 2f);
            yield return new WaitForSeconds(2f);
            Assert.AreEqual(glowPosition, glow.localPosition);
            Assert.AreEqual(lightPosition, pulse.localPosition);
            Assert.AreSame(originalGlow, glowRenderer.sharedMaterial);
            Assert.AreSame(originalBeacon, beacon.sharedMaterial);
            Assert.IsTrue(preview.Playing);
        }

        [UnityTest]
        public IEnumerator ReactivatedSocketStillWorksAndCanBeInterrupted()
        {
            MoveTo(0, 10.45f);
            var socket = root.Find("MemorySockets/garden.turn.cart");
            var anchor = socket.GetComponent<MemoryAnchor>();
            var previous = anchor.glow.localPosition;
            socket.gameObject.SetActive(false);
            socket.gameObject.SetActive(true);
            yield return Tap(Key.Q);
            Assert.IsTrue(preview.Playing);
            socket.gameObject.SetActive(false);
            yield return null;
            AssertRestored();
            Assert.AreEqual(previous, anchor.glow.localPosition);
            Assert.IsFalse(root.Find("Memory boardwalk").gameObject.activeInHierarchy);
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
        public IEnumerator ChangingActiveSceneLeavesBothScenesAndAudioClean()
        {
            MoveTo(0, 10.45f);
            var previous = SceneManager.GetSceneAt(0);
            Assert.AreNotEqual(garden, previous);
            Assert.IsTrue(SceneManager.SetActiveScene(previous));
            var otherFog = RenderSettings.fogColor;
            var otherDensity = RenderSettings.fogDensity;
            Assert.IsTrue(SceneManager.SetActiveScene(garden));
            yield return null;
            Assert.IsTrue(EditorApplication.ExecuteMenuItem(LivingPastPreview.MenuPath));
            yield return Tap(Key.Q);
            yield return new WaitForSeconds(5f);
            Assert.IsTrue(preview.Playing);
            Assert.AreNotEqual(fog, RenderSettings.fogColor);
            Assert.IsTrue(SceneManager.SetActiveScene(previous));
            yield return null;
            Assert.IsFalse(preview.enabled);
            Assert.IsNull(root.Find("LivingPastLaugh"));
            Assert.AreEqual(otherFog, RenderSettings.fogColor);
            Assert.AreEqual(otherDensity, RenderSettings.fogDensity, .00001f);
            Assert.IsTrue(SceneManager.SetActiveScene(garden));
            AssertRestored();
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
