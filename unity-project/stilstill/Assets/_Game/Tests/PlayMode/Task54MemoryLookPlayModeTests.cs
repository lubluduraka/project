#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using MistAndEcho.Audio;
using MistAndEcho.Narrative;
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
using Object = UnityEngine.Object;

namespace MistAndEcho.Tests.PlayMode
{
    public sealed class Task54MemoryLookPlayModeTests
    {
        private readonly InputTestFixture input = new();
        private Keyboard keyboard;
        private Scene garden;
        private MemoryLookPreview preview;
        private MemoryPastLayer cart, swing;
        private Color fog;
        private float density, step, scale;
        private AudioSource field;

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
            // AmbientZonePlayer fades in using unscaled time, independently of the fixed capture step.
            yield return new WaitForSecondsRealtime(2.3f);
            var root = GameObject.Find("PF_GardenTrial");
            Assert.IsNull(root.GetComponent<MemoryLookPreview>());
            Assert.IsTrue(EditorApplication.ExecuteMenuItem(MemoryLookPreview.MenuPath));
            preview = root.GetComponent<MemoryLookPreview>();
            Assert.IsTrue(preview.isActiveAndEnabled);
            var layers = root.GetComponentsInChildren<MemoryPastLayer>();
            cart = layers.Single(x => x.anchor.anchorId == "garden.turn.cart");
            swing = layers.Single(x => x.anchor.anchorId == "garden.turn.swing");
            fog = RenderSettings.fogColor;
            density = RenderSettings.fogDensity;
            var bank = Resources.Load<AudioBank>("MistAndEchoAudio");
            field = Object.FindAnyObjectByType<AmbientZonePlayer>().GetComponents<AudioSource>()
                .Single(s => s.clip == bank.field);
            Assert.Greater(field.volume, 0f);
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

        [UnityTest]
        public IEnumerator FrostFrontStaysJustAheadOfSprintInBothDirections()
        {
            var mover = Object.FindAnyObjectByType<ThirdPersonMover>();
            var controller = mover.GetComponent<CharacterController>();
            mover.SetCameraTransform(preview.transform);
            var deck = preview.transform.Find("Memory boardwalk");
            var slats = deck.GetComponentsInChildren<MeshRenderer>(true);
            foreach (bool fromGate in new[] { true, false })
            {
                controller.enabled = false;
                mover.transform.position = fromGate ? new Vector3(-9.5f, .15f, 24.8f) : new Vector3(0f, .77f, 1.95f);
                controller.enabled = true;
                mover.ResetVelocity();
                Physics.SyncTransforms();
                if (!fromGate) System.Array.Reverse(slats);
                mover.SetSprintHeld(true);
                var straight = fromGate ? Vector2.down : Vector2.up;
                mover.SetMoveInput(straight);
                float start = Time.time;
                yield return Tap(Key.Q);
                Assert.IsTrue(deck.gameObject.activeSelf);
                int leg = 0, minAhead = int.MaxValue, maxAhead = 0;
                float completed = 0f, peak = 0f;
                while (Time.time - start < 13f)
                {
                    yield return null;
                    float age = Time.time - start;
                    Vector3 p = mover.transform.position;
                    if (leg == 0 && (fromGate ? p.z < 10.97f : p.z > 9.93f))
                    {
                        mover.SetMoveInput(fromGate ? Vector2.right : Vector2.left);
                        leg++;
                    }
                    else if (leg == 1 && (fromGate ? p.x > -.52f : p.x < -8.98f))
                    {
                        mover.SetMoveInput(straight);
                        leg++;
                    }
                    else if (leg == 2 && (fromGate ? p.z < 2.2f : p.z > 24.6f))
                        break;

                    peak = Mathf.Max(peak, mover.CurrentHorizontalSpeed);
                    if (age < .75f) continue;
                    int nearest = 0;
                    float best = float.PositiveInfinity;
                    for (int i = 0; i < slats.Length; i++)
                    {
                        var d = slats[i].transform.position - p;
                        d.y = 0;
                        if (d.sqrMagnitude >= best) continue;
                        nearest = i;
                        best = d.sqrMagnitude;
                    }
                    int edge = System.Array.FindLastIndex(slats, r => r.enabled);
                    Assert.IsTrue(slats[nearest].enabled, $"Missing board under sprint at {p}");
                    Assert.IsFalse(slats[nearest].HasPropertyBlock(), $"Still descending at Rye's feet: {p}");
                    if (edge == slats.Length - 1)
                    {
                        if (completed == 0f) completed = age;
                        continue;
                    }
                    int ahead = edge - nearest;
                    minAhead = Mathf.Min(minAhead, ahead);
                    maxAhead = Mathf.Max(maxAhead, ahead);
                    Assert.That(ahead, Is.InRange(1, 9), $"Front at {p}, t={age:F2}");
                }
                mover.SetMoveInput(Vector2.zero);
                mover.SetSprintHeld(false);
                Assert.AreEqual(2, leg);
                Assert.Less(Time.time - start, 13f);
                Assert.AreEqual(mover.SprintSpeed, peak, .05f);
                Assert.That(completed, Is.InRange(7.5f, 9.5f), "The deck must keep forming beyond the 3s echo.");
                TestContext.WriteLine($"From gate={fromGate}: sprint {peak:F2} m/s, lead {minAhead}–{maxAhead} boards, last pair at {completed:F2}s.");
                yield return Tap(Key.F7);
                yield return Tap(Key.F6);
                Assert.IsFalse(deck.gameObject.activeSelf);
            }
        }

        [UnityTest]
        public IEnumerator FrostDropsPairsFromAboveAndRefreshDoesNotReplayThem()
        {
            Assert.AreEqual(MemoryLookPreview.Look.Frost, preview.Selected);
            var deck = preview.transform.Find("Memory boardwalk");
            var slats = deck.GetComponentsInChildren<MeshRenderer>(true);
            var seats = slats.ToDictionary(r => r, r => r.transform.localPosition);
            Assert.IsTrue(slats.All(r => !r.GetComponent<Collider>()));

            yield return Tap(Key.Q);
            Assert.IsTrue(deck.gameObject.activeSelf);
            var first = slats.Where(r => r.enabled).ToArray();
            Assert.That(first.Length, Is.InRange(1, 2), "No all-at-once flash on Q.");
            var lead = first[0];
            float startY = lead.transform.position.y;
            var alpha = new MaterialPropertyBlock();
            lead.GetPropertyBlock(alpha);
            Assert.That(alpha.GetFloat("_Reveal"), Is.InRange(0f, .5f));
            Time.timeScale = 0f;
            yield return null;
            yield return null;
            Assert.AreEqual(startY, lead.transform.position.y, .0001f);
            Assert.AreEqual(first.Length, slats.Count(r => r.enabled));
            Time.timeScale = 1f;

            int shown = first.Length;
            float until = Time.time + 5.2f;
            while (Time.time < until)
            {
                yield return null;
                int now = slats.Count(r => r.enabled);
                Assert.That(now - shown, Is.InRange(0, 2), "At most one pair per 30 Hz frame.");
                shown = now;
            }
            Assert.That(shown, Is.InRange(2, slats.Length - 1), "The front outlives the 3s fog.");
            Assert.AreEqual(0f, preview.Strength);
            yield return Tap(Key.Q);
            yield return new WaitForSeconds(.1f);
            Assert.Greater(preview.Strength, 0f, "A second valid Q must refresh the echo.");
            Assert.That(slats.Count(r => r.enabled), Is.InRange(shown, shown + 2),
                "The advancing edge must neither restart nor jump on refresh.");
            yield return new WaitForSeconds(4f);
            Assert.AreEqual(slats.Length, slats.Count(r => r.enabled));
            Assert.Less(lead.transform.position.y, startY - .2f);
            foreach (var r in slats)
            {
                Assert.AreEqual(seats[r], r.transform.localPosition);
                Assert.IsFalse(r.HasPropertyBlock(), "Landed slats share the normal fade.");
            }
        }

        [UnityTest]
        public IEnumerator CompareOriginalAndThreeLooksAtBothTurns()
        {
            float volume = field.volume;
            var mover = Object.FindAnyObjectByType<ThirdPersonMover>();
            var controller = mover.GetComponent<CharacterController>();
            var flash = mover.GetComponent<MemoryFlashController>();
            flash.cooldown = 0f;
            var captions = Object.FindAnyObjectByType<SubtitleUI>(FindObjectsInactive.Include);
            foreach (var layer in new[] { cart, swing })
            {
                controller.enabled = false;
                mover.transform.position = layer == cart ? new Vector3(0, .15f, 8.4f) : new Vector3(-8, .15f, 10.45f);
                controller.enabled = true;
                mover.ResetVelocity();
                Physics.SyncTransforms();
                var slat = layer.pastObjects[0].GetComponentInChildren<MeshRenderer>(true);
                var original = slat.sharedMaterial;
                var marker = layer.soundBeaconVisual.GetComponent<MeshRenderer>();
                var glow = layer.anchor.glow.GetComponent<MeshRenderer>();
                var markerMaterial = marker.sharedMaterial;
                var glowMaterial = glow.sharedMaterial;
                var lightColor = layer.soundBeaconLight.color;
                var lightIntensity = layer.soundBeaconLight.intensity;
                foreach (var key in new[] { Key.F5, Key.F6, Key.F7, Key.F8 })
                {
                    yield return Tap(key);
                    Assert.AreEqual((int)key - (int)Key.F5, (int)preview.Selected);
                    yield return Tap(Key.Q);
                    Assert.IsTrue(layer.IsShowingPast);
                    Assert.IsFalse((layer == cart ? swing : cart).IsShowingPast);
                    Assert.IsTrue(layer.LocalAudioSource.isPlaying);
                    StringAssert.Contains(layer.ResolvedSoundCaption, captions.CurrentFullText);
                    yield return new WaitForSeconds(.30f);
                    if (key != Key.F5) Assert.That(preview.Strength, Is.InRange(.1f, .9f));
                    yield return new WaitForSeconds(1f);
                    if (key == Key.F5)
                    {
                        Assert.AreEqual(fog, RenderSettings.fogColor);
                        Assert.AreEqual(volume, field.volume, .001f);
                    }
                    else
                    {
                        Assert.AreEqual(1f, preview.Strength);
                        Assert.Greater(RenderSettings.fogDensity, density);
                        Assert.AreNotEqual(fog, RenderSettings.fogColor);
                        Assert.Less(field.volume, volume * .6f);
                        Assert.AreEqual(layer.localSoundVolume, layer.LocalAudioSource.volume, .001f);
                        Assert.IsTrue(slat.forceRenderingOff);
                        var boardwalk = preview.transform.Find("Memory boardwalk");
                        Assert.IsTrue(boardwalk.gameObject.activeInHierarchy);
                        Assert.AreEqual("Hidden/MistAndEcho/MemoryBoardsPreview",
                            boardwalk.GetComponentInChildren<MeshRenderer>().sharedMaterial.shader.name);
                    }
                    yield return new WaitForSeconds(1.15f);
                    if (key != Key.F5) Assert.That(preview.Strength, Is.InRange(.05f, .95f));
                    yield return new WaitForSeconds(.6f);
                    Assert.IsFalse(layer.IsShowingPast);
                    Assert.IsFalse(slat.forceRenderingOff);
                    Assert.AreSame(original, slat.sharedMaterial);
                    Assert.AreSame(markerMaterial, marker.sharedMaterial);
                    Assert.AreSame(glowMaterial, glow.sharedMaterial);
                    Assert.AreEqual(lightColor, layer.soundBeaconLight.color);
                    Assert.AreEqual(lightIntensity, layer.soundBeaconLight.intensity);
                    Assert.IsFalse(layer.soundBeaconLight.enabled);
                    Assert.AreEqual(fog, RenderSettings.fogColor);
                    Assert.AreEqual(density, RenderSettings.fogDensity, .00001f);
                    Assert.AreEqual(volume, field.volume, .001f);
                }
            }
        }

        [UnityTest]
        public IEnumerator TideGuidesWhileWalkingAndRespectsTheNormalCooldown()
        {
            var mover = Object.FindAnyObjectByType<ThirdPersonMover>();
            var controller = mover.GetComponent<CharacterController>();
            controller.enabled = false;
            mover.transform.position = new Vector3(0f, .15f, 10.45f);
            controller.enabled = true;
            mover.ResetVelocity();
            Physics.SyncTransforms();
            // Keep movement aligned with the garden axes even if the review camera is turned.
            mover.SetCameraTransform(preview.transform);
            var slat = preview.transform.Find("Memory boardwalk").GetComponentInChildren<MeshRenderer>(true);
            int echoes = 0;
            cart.anchor.EchoStarted += _ => echoes++;
            yield return Tap(Key.F7);
            yield return Tap(Key.Q);
            mover.SetMoveInput(Vector2.left);
            yield return new WaitForSeconds(1.05f);
            Assert.AreEqual(1, echoes);
            Assert.AreEqual(1f, preview.Strength);
            float first = slat.sharedMaterial.GetFloat("_Glint");
            yield return Tap(Key.Q);
            yield return new WaitForSeconds(.7f);
            float second = slat.sharedMaterial.GetFloat("_Glint");
            Assert.Greater(second, first + .45f);
            Assert.AreEqual(1, echoes, "Q during cooldown must not restart the wave.");
            Assert.IsFalse(swing.IsShowingPast);
            Assert.Less(mover.transform.position.x, -1f);
            mover.SetMoveInput(Vector2.zero);
            yield return new WaitForSeconds(1.5f);
            Assert.IsFalse(cart.IsShowingPast);
            Assert.AreEqual(fog, RenderSettings.fogColor);
            Assert.Greater(mover.transform.position.y, -.25f);
        }

        [UnityTest]
        public IEnumerator WalkFromBankToWicketAndBackOntoTheRamp()
        {
            var mover = Object.FindAnyObjectByType<ThirdPersonMover>();
            mover.SetCameraTransform(preview.transform);
            var deck = preview.transform.Find("Memory boardwalk");
            yield return Tap(Key.F5);
            yield return Tap(Key.Q);
            Assert.IsFalse(deck.gameObject.activeSelf);
            Assert.IsTrue(preview.transform.Find("MemorySockets/garden.exit").GetComponent<MemoryAnchor>().IsPulsing);
            yield return new WaitForSeconds(5.1f);
            yield return Tap(Key.F7);
            yield return Tap(Key.Q);
            Assert.IsTrue(deck.gameObject.activeSelf);

            IEnumerator Walk(Vector2 dir, float destination)
            {
                mover.SetMoveInput(dir);
                float limit = Time.time + 12f;
                float Coordinate() => dir.x == 0 ? mover.transform.position.z : mover.transform.position.x;
                while ((destination - Coordinate()) * (dir.x + dir.y) > .16f && Time.time < limit)
                    yield return null;
                Assert.AreEqual(destination, Coordinate(), .36f);
                Assert.IsTrue(deck.gameObject.activeSelf);
                Assert.Greater(mover.transform.position.y, .17f);
            }

            yield return Walk(Vector2.up, 10.45f);
            yield return Walk(Vector2.left, -9.5f);
            yield return Tap(Key.Q);
            yield return Walk(Vector2.up, 25f);
            mover.SetMoveInput(Vector2.zero);
            yield return Tap(Key.Q);
            yield return Walk(Vector2.down, 10.45f);
            yield return Walk(Vector2.right, 0f);
            yield return Tap(Key.Q);
            yield return Walk(Vector2.down, 1f);
            Assert.Greater(mover.transform.position.y, .8f);
        }

        [UnityTest]
        public IEnumerator WalkFromGateRefreshAndSettleOnPermanentGround()
        {
            var mover = Object.FindAnyObjectByType<ThirdPersonMover>();
            var controller = mover.GetComponent<CharacterController>();
            controller.enabled = false;
            mover.transform.position = new Vector3(-9.5f, .12f, 25f);
            controller.enabled = true;
            mover.ResetVelocity();
            mover.SetCameraTransform(preview.transform);
            Physics.SyncTransforms();
            var deck = preview.transform.Find("Memory boardwalk");
            var gate = preview.transform.Find("Boardwalk echoes/garden.trail.gate").GetComponent<MemoryAnchor>();
            var exit = preview.transform.Find("MemorySockets/garden.exit").GetComponent<MemoryAnchor>();
            float volume = field.volume;
            Assert.IsFalse(deck.gameObject.activeSelf);
            yield return Tap(Key.Q);
            Assert.IsTrue(gate.IsPulsing);
            Assert.IsFalse(exit.IsPulsing);
            Assert.IsTrue(deck.gameObject.activeSelf);
            Assert.AreEqual(4, deck.GetComponentsInChildren<BoxCollider>().Length);
            Assert.IsTrue(gate.GetComponent<MemoryPastLayer>().LocalAudioSource.isPlaying);
            Assert.IsFalse(string.IsNullOrWhiteSpace(gate.Whisper));
            Assert.AreEqual(3f, gate.pulseDuration);
            yield return new WaitForSeconds(.9f);
            Assert.Greater(mover.transform.position.y, .18f, "Rye must stand on the slats at the wicket.");
            Assert.AreEqual(Surface.Wood, mover.GetComponent<FootstepController>().CurrentSurface);
            mover.SetMoveInput(Vector2.down);
            yield return new WaitForSeconds(3f);
            Assert.IsFalse(gate.IsPulsing);
            Assert.AreEqual(fog, RenderSettings.fogColor);
            Assert.AreEqual(volume, field.volume, .001f);
            Assert.IsTrue(deck.gameObject.activeSelf);
            float deadline = Time.time + 9f;
            while (mover.transform.position.z > 10.65f && Time.time < deadline)
                yield return null;
            Assert.AreEqual(10.45f, mover.transform.position.z, .35f);
            Assert.Greater(mover.transform.position.y, .18f);
            yield return Tap(Key.Q);
            Assert.IsTrue(swing.IsShowingPast);
            Assert.Greater(deck.localPosition.y, .2f, "A refresh must not drop the support.");
            float refreshed = Time.time;
            mover.SetMoveInput(Vector2.right);
            deadline = Time.time + 8f;
            while (mover.transform.position.x < -.16f && Time.time < deadline)
                yield return null;
            Assert.AreEqual(0f, mover.transform.position.x, .35f);
            Assert.Greater(mover.transform.position.y, .18f);
            mover.SetMoveInput(Vector2.down);
            yield return new WaitForSeconds(1.45f);
            mover.SetMoveInput(Vector2.zero);
            Assert.That(mover.transform.position.z, Is.InRange(7f, 9f));
            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(.15f);
            Time.timeScale = 1f;
            while (Time.time < refreshed + 18.8f) yield return null;
            Assert.IsTrue(deck.gameObject.activeSelf);
            Assert.Greater(mover.transform.position.y, .18f);
            yield return new WaitForSeconds(1.6f);
            Assert.IsFalse(deck.gameObject.activeSelf);
            Assert.IsTrue(mover.IsGrounded);
            Assert.That(mover.transform.position.y, Is.InRange(-.06f, .14f));
            Assert.AreNotEqual(Surface.Wood, mover.GetComponent<FootstepController>().CurrentSurface);
            yield return Tap(Key.Q);
            Assert.IsTrue(deck.gameObject.activeSelf);
            Assert.IsTrue(EditorApplication.ExecuteMenuItem(MemoryLookPreview.MenuPath));
            Assert.IsFalse(deck.gameObject.activeInHierarchy);
            yield return null;
            Assert.IsTrue(deck == null);
        }

        [UnityTest]
        public IEnumerator PauseInterruptExitAndUnloadRestoreTheMix()
        {
            var exit = Object.FindObjectsByType<MemoryAnchor>().Single(a => a.anchorId == "garden.exit");
            exit.TriggerEcho();
            yield return new WaitForSeconds(.4f);
            Assert.AreEqual(0f, preview.Strength);
            Assert.AreEqual(fog, RenderSettings.fogColor);
            exit.SetAnchorActive(false);
            cart.anchor.TriggerEcho();
            yield return new WaitForSeconds(.3f);
            float paused = preview.Strength;
            Assert.That(paused, Is.InRange(.1f, .9f));
            Time.timeScale = 0f;
            yield return null;
            yield return null;
            Assert.AreEqual(paused, preview.Strength);
            Time.timeScale = 1f;
            yield return new WaitForSeconds(.25f);
            Assert.Greater(preview.Strength, paused);
            cart.anchor.enabled = false;
            var deck = preview.transform.Find("Memory boardwalk");
            Assert.IsFalse(deck.gameObject.activeSelf);
            Assert.IsTrue(deck.GetComponentsInChildren<MeshRenderer>(true).All(r => r.enabled && !r.HasPropertyBlock()),
                "An interrupted drop must not leave invisible boards or stale opacity.");
            Assert.AreEqual(fog, RenderSettings.fogColor);
            Assert.AreEqual(0f, preview.Strength);
            swing.anchor.TriggerEcho();
            yield return new WaitForSeconds(.8f);
            Assert.IsTrue(EditorApplication.ExecuteMenuItem(MemoryLookPreview.MenuPath));
            Assert.IsFalse(preview.enabled);
            Assert.AreEqual(fog, RenderSettings.fogColor);
            Assert.AreEqual(density, RenderSettings.fogDensity, .00001f);
            swing.anchor.SetAnchorActive(false);
            yield return new WaitForSecondsRealtime(.4f);
            float restored = field.volume;
            Assert.IsTrue(EditorApplication.ExecuteMenuItem(MemoryLookPreview.MenuPath));
            swing.anchor.SetAnchorActive(true);
            swing.anchor.TriggerEcho();
            yield return new WaitForSeconds(.8f);
            Assert.Less(field.volume, restored);
            yield return SceneManager.UnloadSceneAsync(garden);
            yield return null;
            Assert.AreEqual(restored, field.volume, .001f);
        }
    }
}
#endif
