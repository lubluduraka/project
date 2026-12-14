using System.Collections;
using MistAndEcho.Core;
using MistAndEcho.Player;
using NUnit.Framework;
using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace MistAndEcho.Tests.PlayMode
{
    public sealed class ThirdPersonControllerPlayModeTests
    {
        private const string SandboxScenePath = "Assets/_Game/Scenes/Sandbox_Test.unity";
        private const string OverlayEventPath = "Assets/_Game/ScriptableObjects/Events/OnUIOverlayToggled.asset";

        private InputTestFixture _inputFixture;
        private ThirdPersonMover _mover;
        private ThirdPersonCameraController _camController;
        private Camera _mainCamera;
        private BoolEventChannelSO _overlayChannel;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _inputFixture = new InputTestFixture();
            _inputFixture.Setup();

#if UNITY_EDITOR
            AsyncOperation loadOp = EditorSceneManager.LoadSceneAsyncInPlayMode(
                SandboxScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            while (!loadOp.isDone)
                yield return null;
            _overlayChannel = AssetDatabase.LoadAssetAtPath<BoolEventChannelSO>(OverlayEventPath);
#else
            yield return SceneManager.LoadSceneAsync("Sandbox_Test", LoadSceneMode.Single);
#endif
            yield return WaitSimulatedSeconds(0.15f);

            _mover = Object.FindAnyObjectByType<ThirdPersonMover>();
            _camController = Object.FindAnyObjectByType<ThirdPersonCameraController>();
            _mainCamera = Camera.main;

            Assert.IsNotNull(_mover, "ThirdPersonMover not found in Sandbox_Test scene.");
            Assert.IsNotNull(_camController, "ThirdPersonCameraController not found in Sandbox_Test scene.");
            Assert.IsNotNull(_mainCamera, "Main Camera not found in Sandbox_Test scene.");
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_mover != null)
            {
                _mover.ClearExternalMoveInput();
                _mover.ClearExternalSprint();
                _mover.SetInputPaused(false);
            }

            if (_overlayChannel != null)
                _overlayChannel.Raise(false);

            _inputFixture?.TearDown();
            yield return null;
        }

        private static IEnumerator WaitSimulatedSeconds(float seconds, int maxFrames = 25000)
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

        [UnityTest]
        public IEnumerator SandboxScene_HasArtBibleBaseline_AndProperCameraWiring()
        {
            Assert.IsTrue(RenderSettings.fog, "Fog must be enabled in Sandbox_Test.");
            Assert.AreEqual(FogMode.ExponentialSquared, RenderSettings.fogMode);
            Assert.AreEqual(Palette.FogMist, RenderSettings.fogColor);

            Assert.IsNotNull(_mainCamera.GetComponent<CinemachineBrain>(), "Main Camera must have CinemachineBrain.");
            Assert.AreEqual("Player", _mover.gameObject.tag, "Player root must have 'Player' tag.");
            Assert.AreEqual(0f, _mover.GetComponent<CharacterController>().minMoveDistance, 0.0001f,
                "CharacterController.minMoveDistance should be 0 for frame-rate independent movement.");

            // VisualRoot silhouette must have no colliders and no Default-Material.
            Transform visualRoot = _mover.transform.Find("VisualRoot");
            Assert.IsNotNull(visualRoot, "Player must contain VisualRoot child.");
            Assert.AreEqual(0, visualRoot.GetComponentsInChildren<Collider>(true).Length,
                "VisualRoot placeholder meshes must not have colliders.");

            foreach (MeshRenderer mr in Object.FindObjectsByType<MeshRenderer>())
            {
                Assert.IsNotNull(mr.sharedMaterial, $"Renderer '{mr.name}' has null material.");
                Assert.IsFalse(mr.sharedMaterial.name.Contains("Default-Material"),
                    $"Renderer '{mr.name}' uses forbidden Default-Material.");
            }

            // Verify Cinemachine components.
            CinemachineOrbitalFollow orbital = _camController.OrbitalFollow;
            CinemachineInputAxisController inputAxis = _camController.InputAxisController;
            CinemachineDeoccluder deoccluder = _camController.Deoccluder;

            Assert.IsNotNull(orbital, "CinemachineOrbitalFollow missing.");
            Assert.AreEqual(BindingMode.WorldSpace, orbital.TrackerSettings.BindingMode);
            Assert.IsNotNull(inputAxis, "CinemachineInputAxisController missing.");
            Assert.IsNotNull(deoccluder, "CinemachineDeoccluder missing.");
            Assert.IsTrue(deoccluder.AvoidObstacles.Enabled, "Deoccluder AvoidObstacles must be enabled.");
            Assert.AreEqual("Player", deoccluder.IgnoreTag);

            var lookX = inputAxis.GetController("Look Orbit X");
            var lookY = inputAxis.GetController("Look Orbit Y");
            Assert.IsNotNull(lookX?.Input?.InputAction, "Look Orbit X must reference Look InputAction.");
            Assert.IsNotNull(lookY?.Input?.InputAction, "Look Orbit Y must reference Look InputAction.");
            Assert.Greater(lookX.Input.Gain, 0f, "Look Orbit X gain should be positive.");
            Assert.Less(lookY.Input.Gain, 0f, "Look Orbit Y gain should be negative (up = look up).");

            yield return null;
        }

        [UnityTest]
        public IEnumerator Movement_WalkSprintAndDiagonalClamp_WorkSmoothly()
        {
            Assert.IsTrue(_mover.IsGrounded, "Player should start grounded.");

            Vector3 startPos = _mover.transform.position;
            _mover.SetMoveInput(new Vector2(0f, 1f));
            _mover.SetSprintHeld(false);

            yield return WaitSimulatedSeconds(0.5f);

            float walkSpeedMeasured = _mover.CurrentHorizontalSpeed;
            Assert.Greater(Vector3.Distance(startPos, _mover.transform.position), 0.8f, "Player should walk forward.");
            Assert.LessOrEqual(walkSpeedMeasured, _mover.WalkSpeed + 0.05f, "Walk speed exceeded configured WalkSpeed.");
            Assert.Greater(walkSpeedMeasured, _mover.WalkSpeed * 0.85f, "Walk speed should converge near WalkSpeed.");
            Assert.IsFalse(_mover.IsSprinting);

            // Diagonal input (1, 1) must be clamped and not exceed WalkSpeed.
            _mover.SetMoveInput(new Vector2(1f, 1f));
            yield return WaitSimulatedSeconds(0.4f);

            Assert.LessOrEqual(_mover.CurrentHorizontalSpeed, _mover.WalkSpeed + 0.05f,
                "Diagonal movement must not exceed WalkSpeed.");

            // Sprint must accelerate past WalkSpeed toward SprintSpeed and increase FOV.
            float fovBeforeSprint = _camController.CinemachineCam.Lens.FieldOfView;
            _mover.SetSprintHeld(true);
            yield return WaitSimulatedSeconds(0.55f);

            Assert.IsTrue(_mover.IsSprinting, "Player should be sprinting.");
            Assert.Greater(_mover.CurrentHorizontalSpeed, _mover.WalkSpeed + 1.0f,
                "Sprint speed should exceed walk speed.");
            Assert.LessOrEqual(_mover.CurrentHorizontalSpeed, _mover.SprintSpeed + 0.05f);
            Assert.Greater(_camController.CinemachineCam.Lens.FieldOfView, fovBeforeSprint + 1.5f,
                "Camera FOV should subtly widen while sprinting.");

            // Stopping should smoothly decelerate to rest.
            _mover.SetMoveInput(Vector2.zero);
            _mover.SetSprintHeld(false);
            yield return WaitSimulatedSeconds(0.55f);

            Assert.Less(_mover.CurrentHorizontalSpeed, 0.05f, "Player should decelerate to zero when input stops.");
        }

        [UnityTest]
        public IEnumerator Movement_RotatesAndMovesRelativeToCamera()
        {
            // Point a dedicated test camera transform due East (+X) and verify player rotates & moves East.
            GameObject camPivot = new GameObject("TestCameraPivot");
            try
            {
                camPivot.transform.rotation = Quaternion.Euler(15f, 90f, 0f);
                _mover.SetCameraTransform(camPivot.transform);

                Vector3 startPos = _mover.transform.position;
                _mover.SetMoveInput(new Vector2(0f, 1f));

                yield return WaitSimulatedSeconds(0.6f);

                Vector3 delta = _mover.transform.position - startPos;
                Assert.Greater(delta.x, 1.0f, $"Expected movement along +X (East), got delta={delta}.");
                Assert.Less(Mathf.Abs(delta.z), 0.35f, $"Expected minimal Z drift when moving East, got delta={delta}.");
                Assert.Greater(Vector3.Dot(_mover.transform.forward, Vector3.right), 0.95f,
                    $"Expected character to rotate toward +X, forward={_mover.transform.forward}.");

                // Edge case: camera pitched nearly straight down (89 deg) must still produce finite movement (no NaN).
                camPivot.transform.rotation = Quaternion.Euler(89f, 90f, 0f);
                yield return WaitSimulatedSeconds(0.2f);

                Assert.IsFalse(float.IsNaN(_mover.transform.position.x), "Position X became NaN under steep pitch.");
                Assert.IsFalse(float.IsNaN(_mover.transform.position.z), "Position Z became NaN under steep pitch.");
            }
            finally
            {
                Object.Destroy(camPivot);
            }
        }

        [UnityTest]
        public IEnumerator JumpAndGravity_JumpArcNoDoubleJumpAndLanding()
        {
            Assert.IsTrue(_mover.IsGrounded, "Player must be grounded before jump.");
            float groundY = _mover.transform.position.y;

            _mover.RequestJump();

            float peakY = groundY;
            bool testedMidAirNoDoubleJump = false;
            float elapsed = 0f;

            while (elapsed < 1.5f)
            {
                yield return null;
                elapsed += Time.deltaTime;
                float y = _mover.transform.position.y;
                if (y > peakY)
                    peakY = y;

                // Attempt a second jump while falling mid-air well above ground: must not relaunch.
                if (!testedMidAirNoDoubleJump && !_mover.IsGrounded && _mover.Velocity.y < -1f && y > groundY + 0.5f)
                {
                    float vyBefore = _mover.Velocity.y;
                    _mover.RequestJump();
                    yield return null;
                    elapsed += Time.deltaTime;
                    Assert.LessOrEqual(_mover.Velocity.y, vyBefore + 0.05f,
                        "Mid-air jump request must not trigger a double jump.");
                    testedMidAirNoDoubleJump = true;
                }

                if (elapsed > 0.35f && _mover.IsGrounded && y <= groundY + 0.1f)
                    break;
            }

            Assert.Greater(peakY - groundY, 1.0f, $"Expected jump height > 1.0m, achieved {peakY - groundY:F2}m.");
            Assert.IsTrue(_mover.IsGrounded, "Player should land back on ground.");
            Assert.IsTrue(testedMidAirNoDoubleJump, "Did not reach mid-air falling phase to verify no double-jump.");
        }

        [UnityTest]
        public IEnumerator JumpUnderCeilingOverhang_StopsUpwardVelocityWithoutClipping()
        {
            // CeilingOverhang in Sandbox_Test is at (-3.2, 2.35, 4.5), height 0.4 -> underside at y = 2.15m.
            // Player height is 1.8m -> head hits ceiling when root y reaches ~0.35m.
            CharacterController cc = _mover.GetComponent<CharacterController>();
            cc.enabled = false;
            _mover.transform.position = new Vector3(-3.2f, 0.05f, 4.5f);
            cc.enabled = true;

            yield return WaitSimulatedSeconds(0.15f);
            Assert.IsTrue(_mover.IsGrounded);

            _mover.RequestJump();
            float peakY = _mover.transform.position.y;
            float elapsed = 0f;
            while (elapsed < 0.8f)
            {
                yield return null;
                elapsed += Time.deltaTime;
                if (_mover.transform.position.y > peakY)
                    peakY = _mover.transform.position.y;
            }

            Assert.Less(peakY, 0.5f,
                $"Player jumped through CeilingOverhang (expected root peak < 0.5m, got {peakY:F2}m).");
            Assert.IsTrue(_mover.IsGrounded, "Player should land back on floor after bumping ceiling.");
        }

        [UnityTest]
        public IEnumerator CinemachineDeoccluder_PullsCameraForwardBeforeWall()
        {
            // Place player close to Wall_CameraTest_North (wall is at z=7, thickness 0.8 -> south face at z=6.6).
            CharacterController cc = _mover.GetComponent<CharacterController>();
            cc.enabled = false;
            _mover.transform.position = new Vector3(-1f, 0.05f, 5.2f);
            cc.enabled = true;

            // Aim orbital camera so it orbits toward +Z (behind the wall at z=7): HorizontalAxis = 180 places camera at +Z.
            CinemachineOrbitalFollow orbital = _camController.OrbitalFollow;
            CinemachineDeoccluder deoccluder = _camController.Deoccluder;
            CinemachineCamera cmCam = _camController.CinemachineCam;

            orbital.HorizontalAxis.Value = 180f;
            orbital.VerticalAxis.Value = 8f;

            yield return WaitSimulatedSeconds(0.45f);

            Transform target = _mover.transform.Find("CameraTarget");
            Vector3 targetPos = target.position;
            Vector3 camPos = _mainCamera.transform.position;
            float camDist = Vector3.Distance(targetPos, camPos);

            Assert.IsTrue(deoccluder.CameraWasDisplaced(cmCam),
                "CinemachineDeoccluder must displace camera when a wall sits between target and orbit radius.");
            Assert.Less(camDist, orbital.Radius - 1.5f,
                $"Camera should be pulled well inside unobstructed radius ({orbital.Radius}m), got {camDist:F2}m.");
            Assert.Less(camPos.z, 6.65f,
                $"Camera must not clip behind Wall_CameraTest_North (south face z=6.6), actual z={camPos.z:F2}.");
        }

        [UnityTest]
        public IEnumerator UIOverlayChannel_PausesAndResumesPlayerAndCamera()
        {
            Assert.IsNotNull(_overlayChannel, "OnUIOverlayToggled asset must exist.");

            int interactCount = 0;
            _mover.InteractPressed += () => interactCount++;

            _mover.TriggerInteract();
            Assert.AreEqual(1, interactCount, "Interact should fire while gameplay is active.");

            // Open UI overlay -> pauses movement, camera input, and interact.
            _overlayChannel.Raise(true);
            yield return null;

            Assert.IsTrue(_mover.IsInputPaused, "Mover input should be paused when UI overlay opens.");
            Assert.IsFalse(_camController.IsCameraInputEnabled, "Camera input should be disabled when UI overlay opens.");

            Vector3 posPaused = _mover.transform.position;
            _mover.SetMoveInput(new Vector2(0f, 1f));
            _mover.TriggerInteract();

            yield return WaitSimulatedSeconds(0.25f);

            Assert.AreEqual(1, interactCount, "Interact must not fire while UI overlay is open.");
            Assert.Less(Vector3.Distance(posPaused, _mover.transform.position), 0.05f,
                "Player must not move while UI overlay is open.");

            // Close UI overlay -> resumes gameplay.
            _overlayChannel.Raise(false);
            yield return null;

            Assert.IsFalse(_mover.IsInputPaused);
            Assert.IsTrue(_camController.IsCameraInputEnabled);

            _mover.TriggerInteract();
            Assert.AreEqual(2, interactCount, "Interact should fire again after UI overlay closes.");
        }

        [UnityTest]
        public IEnumerator NewInputSystem_KeyboardAndMouseDriveMoverAndCameraEndToEnd()
        {
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            Mouse mouse = InputSystem.AddDevice<Mouse>();
            Assert.IsNotNull(keyboard);
            Assert.IsNotNull(mouse);

            int interactCount = 0;
            _mover.InteractPressed += () => interactCount++;

            Vector3 startPos = _mover.transform.position;

            // Press E -> Interact action fires immediately (no Hold delay!).
            _inputFixture.PressAndRelease(keyboard.eKey);
            yield return null;
            Assert.AreEqual(1, interactCount, "Pressing E via New Input System must fire InteractPressed immediately.");

            // Hold W then LeftShift on separate frames so InputTestFixture delta events don't clobber bitfield state.
            _inputFixture.Press(keyboard.wKey);
            yield return null;
            _inputFixture.Press(keyboard.leftShiftKey);
            yield return WaitSimulatedSeconds(0.55f);

            Assert.IsTrue(_mover.IsSprinting, "Holding W + LeftShift must activate sprint via InputSystem.");
            Assert.Greater(Vector3.Distance(startPos, _mover.transform.position), 1.0f,
                "Holding W must move player via InputSystem.");

            // Press Space -> player jumps.
            float yBeforeJump = _mover.transform.position.y;
            _inputFixture.Press(keyboard.spaceKey);
            yield return null;
            _inputFixture.Release(keyboard.spaceKey);

            float peakY = yBeforeJump;
            float elapsed = 0f;
            while (elapsed < 0.6f)
            {
                yield return null;
                elapsed += Time.deltaTime;
                if (_mover.transform.position.y > peakY)
                    peakY = _mover.transform.position.y;
            }

            Assert.Greater(peakY - yBeforeJump, 0.8f, "Pressing Space via InputSystem must make player jump.");

            // Feed mouse delta -> CinemachineOrbitalFollow HorizontalAxis must orbit!
            float yawBefore = _camController.OrbitalFollow.HorizontalAxis.Value;
            for (int i = 0; i < 8; i++)
            {
                _inputFixture.Set(mouse.delta, new Vector2(40f, 0f));
                yield return null;
            }
            yield return WaitSimulatedSeconds(0.15f);

            float yawDelta = Mathf.Abs(Mathf.DeltaAngle(yawBefore, _camController.OrbitalFollow.HorizontalAxis.Value));
            Assert.Greater(yawDelta, 1.0f,
                $"Mouse delta via New Input System must orbit camera horizontally (delta={yawDelta:F2} deg).");

            _inputFixture.Release(keyboard.wKey);
            yield return null;
            _inputFixture.Release(keyboard.leftShiftKey);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Movement_SprintDownHillRamp_StaysGroundedWithoutHopping()
        {
            // Place player near top of Hill_Ramp facing South (-Z) and sprint downhill.
            CharacterController cc = _mover.GetComponent<CharacterController>();
            cc.enabled = false;
            _mover.transform.position = new Vector3(8f, 2.35f, 6.8f);
            cc.enabled = true;

            yield return WaitSimulatedSeconds(0.25f);
            Assert.IsTrue(_mover.IsGrounded, "Player should start grounded on upper Hill_Ramp.");

            GameObject camPivot = new GameObject("DownhillCamPivot");
            try
            {
                // Face South (-Z) so MoveInput(0, 1) sprints straight down Hill_Ramp.
                camPivot.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                _mover.SetCameraTransform(camPivot.transform);
                _mover.SetMoveInput(new Vector2(0f, 1f));
                _mover.SetSprintHeld(true);

                int airborneFramesOnSlope = 0;
                int totalFramesOnSlope = 0;
                float elapsed = 0f;

                while (elapsed < 1.1f && _mover.transform.position.z > 0.6f)
                {
                    yield return null;
                    elapsed += Time.deltaTime;

                    float z = _mover.transform.position.z;
                    if (z < 6.5f && z > 1.0f)
                    {
                        totalFramesOnSlope++;
                        if (!_mover.IsGrounded)
                            airborneFramesOnSlope++;
                    }
                }

                Assert.Greater(totalFramesOnSlope, 5, "Did not traverse Hill_Ramp.");
                Assert.Less(_mover.transform.position.y, 1.0f, "Player should have descended Hill_Ramp.");
                Assert.AreEqual(0, airborneFramesOnSlope,
                    $"Sprinting downhill on Hill_Ramp detached from slope for {airborneFramesOnSlope}/{totalFramesOnSlope} frames.");
            }
            finally
            {
                Object.Destroy(camPivot);
            }
        }

        [UnityTest]
        public IEnumerator Movement_WalkUpHillRampOntoPlateauAndBack_IsSmooth()
        {
            // Place player at the foot of Hill_Ramp (x=8, z=-0.8) and walk North (+Z) up onto Hill_Plateau.
            CharacterController cc = _mover.GetComponent<CharacterController>();
            cc.enabled = false;
            _mover.transform.position = new Vector3(8f, 0.05f, -0.8f);
            cc.enabled = true;

            yield return WaitSimulatedSeconds(0.15f);
            Assert.IsTrue(_mover.IsGrounded);

            GameObject camPivot = new GameObject("UphillCamPivot");
            try
            {
                camPivot.transform.rotation = Quaternion.identity; // +Z
                _mover.SetCameraTransform(camPivot.transform);
                _mover.SetMoveInput(new Vector2(0f, 1f));
                _mover.SetSprintHeld(true);

                yield return WaitSimulatedSeconds(2.0f);

                Assert.Greater(_mover.transform.position.z, 8.5f,
                    $"Player should reach Hill_Plateau (z > 8.5), got z={_mover.transform.position.z:F2}.");
                Assert.Greater(_mover.transform.position.y, 2.45f,
                    $"Player should be standing on Hill_Plateau (y ~ 2.6), got y={_mover.transform.position.y:F2}.");

                // Check ramp-to-plateau seam height difference via raycast right before and after z=7.7.
                bool hitRamp = Physics.Raycast(new Vector3(8f, 5f, 7.55f), Vector3.down, out RaycastHit rampHit, 10f);
                bool hitPlateau = Physics.Raycast(new Vector3(8f, 5f, 7.85f), Vector3.down, out RaycastHit plateauHit, 10f);
                Assert.IsTrue(hitRamp && hitPlateau, "Expected solid geometry on both sides of Hill_Ramp/Hill_Plateau seam.");
                float seamDiff = Mathf.Abs(rampHit.point.y - plateauHit.point.y);
                Assert.Less(seamDiff, 0.12f,
                    $"Hill_Ramp top ({rampHit.point.y:F2}m) and Hill_Plateau ({plateauHit.point.y:F2}m) have an abrupt seam lip ({seamDiff:F2}m).");
            }
            finally
            {
                Object.Destroy(camPivot);
            }
        }

        [UnityTest]
        public IEnumerator Jump_WithZeroCoyoteAndZeroJumpBuffer_StillJumpsWhenGrounded()
        {
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            typeof(ThirdPersonMover).GetField("coyoteTime", flags).SetValue(_mover, 0f);
            typeof(ThirdPersonMover).GetField("jumpBufferTime", flags).SetValue(_mover, 0f);

            yield return WaitSimulatedSeconds(0.1f);
            Assert.IsTrue(_mover.IsGrounded, "Player must start grounded.");

            float startY = _mover.transform.position.y;
            _mover.RequestJump();

            float peakY = startY;
            float elapsed = 0f;
            while (elapsed < 0.6f)
            {
                yield return null;
                elapsed += Time.deltaTime;
                if (_mover.transform.position.y > peakY)
                    peakY = _mover.transform.position.y;
            }

            Assert.Greater(peakY - startY, 0.8f,
                $"Player failed to jump when coyoteTime=0 and jumpBufferTime=0 (peak delta={peakY - startY:F3}m).");
        }

        [UnityTest]
        public IEnumerator Jump_AgainstSteepUnwalkableSlope_CannotWallJump()
        {
            // Create a 65-degree steep slope (> CharacterController.slopeLimit 48 deg).
            GameObject steepSlope = GameObject.CreatePrimitive(PrimitiveType.Cube);
            steepSlope.name = "TestSteepSlope65";
            steepSlope.transform.position = new Vector3(0f, 1.5f, 3.5f);
            steepSlope.transform.eulerAngles = new Vector3(-65f, 0f, 0f);
            steepSlope.transform.localScale = new Vector3(4f, 0.4f, 6f);

            try
            {
                CharacterController cc = _mover.GetComponent<CharacterController>();
                cc.enabled = false;
                // Place player mid-air pressed right up against the 65-degree face well above floor.
                _mover.transform.position = new Vector3(0f, 1.6f, 2.75f);
                cc.enabled = true;

                // Push slightly forward into the steep face while falling.
                _mover.SetMoveInput(new Vector2(0f, 1f));
                yield return WaitSimulatedSeconds(0.2f);

                Assert.IsFalse(_mover.IsGrounded,
                    "Player must NOT be considered grounded on a 65-degree unwalkable slope.");
            }
            finally
            {
                Object.Destroy(steepSlope);
            }
        }

        [UnityTest]
        public IEnumerator Movement_SprintingIntoWall_DoesNotWidenFovOrKeepPhantomVelocity()
        {
            // Place player directly south of Wall_CameraTest_North (south face z=6.6).
            CharacterController cc = _mover.GetComponent<CharacterController>();
            cc.enabled = false;
            _mover.transform.position = new Vector3(-1f, 0.05f, 6.2f);
            cc.enabled = true;

            yield return WaitSimulatedSeconds(0.15f);

            GameObject camPivot = new GameObject("WallCamPivot");
            try
            {
                camPivot.transform.rotation = Quaternion.identity; // +Z into wall
                _mover.SetCameraTransform(camPivot.transform);

                float baseFov = _camController.CinemachineCam.Lens.FieldOfView;
                _mover.SetMoveInput(new Vector2(0f, 1f));
                _mover.SetSprintHeld(true);

                yield return WaitSimulatedSeconds(0.6f);

                // Player is blocked against the wall -> should NOT be sprinting or kicking FOV out.
                Assert.IsFalse(_mover.IsSprinting,
                    "Player blocked stationary against a wall should not report IsSprinting=true.");
                Assert.Less(_camController.CinemachineCam.Lens.FieldOfView, baseFov + 1.0f,
                    $"Camera FOV should not kick out while running flat into a wall (fov={_camController.CinemachineCam.Lens.FieldOfView:F2}).");

                // Reversing input away from wall should immediately move player South (-Z).
                float zBeforeReverse = _mover.transform.position.z;
                _mover.SetMoveInput(new Vector2(0f, -1f));
                _mover.SetSprintHeld(false);
                yield return WaitSimulatedSeconds(0.2f);

                Assert.Less(_mover.transform.position.z, zBeforeReverse - 0.15f,
                    $"Player should back away from wall promptly without fighting phantom wall velocity (z delta={_mover.transform.position.z - zBeforeReverse:F3}).");
            }
            finally
            {
                Object.Destroy(camPivot);
            }
        }

        [UnityTest]
        public IEnumerator CinemachineDeoccluder_PreventsGroundHillAndCornerClipping()
        {
            CinemachineOrbitalFollow orbital = _camController.OrbitalFollow;
            CinemachineDeoccluder deoccluder = _camController.Deoccluder;
            CinemachineCamera cmCam = _camController.CinemachineCam;
            CharacterController cc = _mover.GetComponent<CharacterController>();

            // 1. Extreme low vertical pitch on flat ground (-25 deg) must not dip below ground y=0.
            orbital.HorizontalAxis.Value = 0f;
            orbital.VerticalAxis.Value = -25f;
            yield return WaitSimulatedSeconds(0.45f);

            Assert.Greater(_mainCamera.transform.position.y, _mainCamera.nearClipPlane + 0.04f,
                $"Camera clipped into or below Ground at VerticalAxis=-25 (camY={_mainCamera.transform.position.y:F2}).");

            // 2. Stand beside Hill_Plateau (x=8, scale 7 -> west face at x=4.5, y in [0, 2.6], z in [7.7, 14.7]).
            cc.enabled = false;
            _mover.transform.position = new Vector3(3.3f, 0.05f, 11.2f);
            cc.enabled = true;

            // Orbit camera toward +X (into Hill_Plateau): HorizontalAxis = -90 places camera at +X from target.
            orbital.HorizontalAxis.Value = -90f;
            orbital.VerticalAxis.Value = 4f;
            yield return WaitSimulatedSeconds(0.5f);

            Assert.IsTrue(deoccluder.CameraWasDisplaced(cmCam),
                "CinemachineDeoccluder must displace camera when orbiting into Hill_Plateau.");
            Assert.Less(_mainCamera.transform.position.x, 4.55f,
                $"Camera clipped inside Hill_Plateau (west face x=4.5, camX={_mainCamera.transform.position.x:F2}).");

            // 3. Tight L-wall + CeilingOverhang corner sweep: camera must never penetrate any solid collider.
            cc.enabled = false;
            _mover.transform.position = new Vector3(-4.0f, 0.05f, 5.4f);
            cc.enabled = true;

            float[] testYaws = { 0f, 45f, 90f, 135f, 180f, -135f, -90f, -45f };
            float[] testPitches = { -15f, 12f, 42f };

            foreach (float pitch in testPitches)
            {
                foreach (float yaw in testYaws)
                {
                    orbital.HorizontalAxis.Value = yaw;
                    orbital.VerticalAxis.Value = pitch;
                    yield return WaitSimulatedSeconds(0.18f);

                    Vector3 camPos = _mainCamera.transform.position;
                    Assert.Greater(camPos.y, 0.1f,
                        $"Camera dipped below floor in L-wall corner at yaw={yaw}, pitch={pitch}, pos={camPos}.");

                    Collider[] hits = Physics.OverlapSphere(camPos, 0.08f, ~((1 << 2) | (1 << 5)), QueryTriggerInteraction.Ignore);
                    foreach (Collider hit in hits)
                    {
                        if (hit.CompareTag("Player") || hit.transform.IsChildOf(_mover.transform))
                            continue;
                        Assert.Fail($"Camera penetrated '{hit.name}' at yaw={yaw}, pitch={pitch}, camPos={camPos}.");
                    }
                }
            }
        }

        [UnityTest]
        public IEnumerator CameraController_AutoBindsToPlayer_WhenDroppedIntoSceneUnwired()
        {
#if UNITY_EDITOR
            GameObject rigPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Player/PlayerCameraRig.prefab");
            Assert.IsNotNull(rigPrefab, "PlayerCameraRig.prefab not found.");

            // Disable existing rig and instantiate a fresh unwired PlayerCameraRig.prefab.
            _camController.gameObject.SetActive(false);
            GameObject freshRig = Object.Instantiate(rigPrefab);
            try
            {
                ThirdPersonCameraController freshController = freshRig.GetComponent<ThirdPersonCameraController>();
                Assert.IsNotNull(freshController);

                yield return WaitSimulatedSeconds(0.15f);

                Assert.IsNotNull(freshController.CinemachineCam.Target.TrackingTarget,
                    "Freshly instantiated PlayerCameraRig.prefab should auto-bind TrackingTarget to Player/CameraTarget.");
                Assert.AreEqual("CameraTarget", freshController.CinemachineCam.Target.TrackingTarget.name,
                    "Auto-bound TrackingTarget should prefer Player's CameraTarget child.");
            }
            finally
            {
                Object.Destroy(freshRig);
                _camController.gameObject.SetActive(true);
            }
#else
            yield return null;
#endif
        }

        [UnityTest]
        public IEnumerator NewInputSystem_GamepadDrivesMoveLookSprintJumpAndInteract()
        {
            Gamepad gamepad = InputSystem.AddDevice<Gamepad>();
            Assert.IsNotNull(gamepad);

            int interactCount = 0;
            _mover.InteractPressed += () => interactCount++;

            // Button North -> Interact fires immediately.
            _inputFixture.PressAndRelease(gamepad.buttonNorth);
            yield return null;
            Assert.AreEqual(1, interactCount, "Gamepad buttonNorth must trigger InteractPressed.");

            // Left stick + right shoulder -> Sprint forward.
            Vector3 startPos = _mover.transform.position;
            _inputFixture.Set(gamepad.leftStick, new Vector2(0f, 1f));
            yield return null;
            _inputFixture.Press(gamepad.rightShoulder);
            yield return WaitSimulatedSeconds(0.55f);

            Assert.IsTrue(_mover.IsSprinting, "Gamepad leftStick + rightShoulder must activate sprint.");
            Assert.Greater(Vector3.Distance(startPos, _mover.transform.position), 1.0f,
                "Gamepad leftStick must move player.");

            // Button South -> Jump.
            float yBeforeJump = _mover.transform.position.y;
            _inputFixture.Press(gamepad.buttonSouth);
            yield return null;
            _inputFixture.Release(gamepad.buttonSouth);

            float peakY = yBeforeJump;
            float elapsed = 0f;
            while (elapsed < 0.6f)
            {
                yield return null;
                elapsed += Time.deltaTime;
                if (_mover.transform.position.y > peakY)
                    peakY = _mover.transform.position.y;
            }
            Assert.Greater(peakY - yBeforeJump, 0.8f, "Gamepad buttonSouth must trigger jump.");

            // Right stick -> Camera horizontal orbit.
            float yawBefore = _camController.OrbitalFollow.HorizontalAxis.Value;
            _inputFixture.Set(gamepad.rightStick, new Vector2(1f, 0f));
            yield return WaitSimulatedSeconds(0.35f);
            _inputFixture.Set(gamepad.rightStick, Vector2.zero);

            float yawDelta = Mathf.Abs(Mathf.DeltaAngle(yawBefore, _camController.OrbitalFollow.HorizontalAxis.Value));
            Assert.Greater(yawDelta, 10f,
                $"Gamepad rightStick must orbit camera horizontally (delta={yawDelta:F2} deg).");

            _inputFixture.Set(gamepad.leftStick, Vector2.zero);
            _inputFixture.Release(gamepad.rightShoulder);
            yield return null;
        }

        [UnityTest]
        public IEnumerator CinemachineDeoccluder_StandingFlushAgainstWall_DoesNotClipBehindWall()
        {
            // Wall_CameraTest_North south face is at z=6.6; player radius+skinWidth = 0.36 -> flush at z=6.23.
            CharacterController cc = _mover.GetComponent<CharacterController>();
            cc.enabled = false;
            _mover.transform.position = new Vector3(-1f, 0.05f, 6.23f);
            cc.enabled = true;

            CinemachineOrbitalFollow orbital = _camController.OrbitalFollow;
            orbital.HorizontalAxis.Value = 180f;
            orbital.VerticalAxis.Value = 2f;

            yield return WaitSimulatedSeconds(0.35f);

            Vector3 camPos = _mainCamera.transform.position;
            Assert.Less(camPos.z, 6.52f,
                $"Camera clipped into/behind Wall_CameraTest_North while standing flush against it (south face z=6.6, camZ={camPos.z:F2}).");
        }

        [UnityTest]
        public IEnumerator CameraController_UIOverlayCancelsResidualOrbitVelocity()
        {
            Gamepad gamepad = InputSystem.AddDevice<Gamepad>();
            Assert.IsNotNull(gamepad);

            // Build up fast horizontal orbit velocity.
            _inputFixture.Set(gamepad.rightStick, new Vector2(1f, 0f));
            yield return WaitSimulatedSeconds(0.25f);

            // Open UI overlay while stick is active, then release stick and close overlay.
            _overlayChannel.Raise(true);
            yield return null;
            _inputFixture.Set(gamepad.rightStick, Vector2.zero);
            yield return null;

            float yawWhenResuming = _camController.OrbitalFollow.HorizontalAxis.Value;
            _overlayChannel.Raise(false);
            yield return WaitSimulatedSeconds(0.25f);

            float driftAfterResume = Mathf.Abs(Mathf.DeltaAngle(yawWhenResuming, _camController.OrbitalFollow.HorizontalAxis.Value));
            Assert.Less(driftAfterResume, 0.25f,
                $"Closing UI overlay should not replay stale camera orbit velocity (drift={driftAfterResume:F2} deg).");
        }

        [UnityTest]
        public IEnumerator Movement_WalkOffLedge_PreservesCoyoteTimeJump()
        {
            // JumpPlatform_Mid is at (6.5, 0.70, -3.0), scale (2.4, 1.4, 2.4) -> top y=1.40, north edge z=-1.8.
            CharacterController cc = _mover.GetComponent<CharacterController>();
            cc.enabled = false;
            _mover.transform.position = new Vector3(6.5f, 1.45f, -2.05f);
            cc.enabled = true;

            yield return WaitSimulatedSeconds(0.15f);
            Assert.IsTrue(_mover.IsGrounded, "Player should start grounded on JumpPlatform_Mid.");

            GameObject camPivot = new GameObject("LedgeCamPivot");
            try
            {
                camPivot.transform.rotation = Quaternion.identity; // +Z off north edge
                _mover.SetCameraTransform(camPivot.transform);
                _mover.SetMoveInput(new Vector2(0f, 1f));

                // Walk until the exact frame player leaves the ledge.
                float elapsed = 0f;
                while (elapsed < 1.0f && _mover.IsGrounded)
                {
                    yield return null;
                    elapsed += Time.deltaTime;
                }

                Assert.IsFalse(_mover.IsGrounded, "Player should step off JumpPlatform_Mid ledge and become airborne.");
                Assert.Greater(_mover.transform.position.y, 1.25f,
                    "Walking off a sharp ledge should not snap the player down to the floor below.");

                // Trigger coyote-time jump right after stepping off ledge.
                float yAtCoyoteJump = _mover.transform.position.y;
                _mover.RequestJump();
                yield return WaitSimulatedSeconds(0.25f);

                Assert.Greater(_mover.transform.position.y, yAtCoyoteJump + 0.5f,
                    "Coyote-time jump immediately after walking off a ledge must launch the player upward.");
            }
            finally
            {
                Object.Destroy(camPivot);
            }
        }
    }
}
