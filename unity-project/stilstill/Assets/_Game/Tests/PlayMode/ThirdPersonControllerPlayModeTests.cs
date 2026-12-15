using System.Collections;
using MistAndEcho.Core;
using MistAndEcho.Evidence;
using MistAndEcho.Interaction;
using MistAndEcho.Narrative;
using MistAndEcho.Player;
using MistAndEcho.PlayerVisuals;
using MistAndEcho.Puzzles;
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
            UIOverlayGate.ResetAll();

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
            _overlayChannel?.Raise(false);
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
                var bridge = _mover.GetComponent<PlayerAnimationBridge>();
                if (bridge != null)
                    bridge.SetInspecting(false);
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
        public IEnumerator Movement_WalkSprintAndDiagonalClamp_WorkSmoothlyAtHorrorPacing()
        {
            Assert.IsTrue(_mover.IsGrounded, "Player should start grounded.");
            Assert.LessOrEqual(_mover.WalkSpeed, 2.0f, "WalkSpeed should be reduced for survival-horror pacing.");
            Assert.LessOrEqual(_mover.SprintSpeed, 4.2f, "SprintSpeed should be reduced for survival-horror pacing.");

            Vector3 startPos = _mover.transform.position;
            _mover.SetMoveInput(new Vector2(0f, 1f));
            _mover.SetSprintHeld(false);

            yield return WaitSimulatedSeconds(0.75f);

            float walkSpeedMeasured = _mover.CurrentHorizontalSpeed;
            Assert.Greater(Vector3.Distance(startPos, _mover.transform.position), 0.7f, "Player should walk forward.");
            Assert.LessOrEqual(walkSpeedMeasured, _mover.WalkSpeed + 0.05f, "Walk speed exceeded configured WalkSpeed.");
            Assert.Greater(walkSpeedMeasured, _mover.WalkSpeed * 0.85f, "Walk speed should converge smoothly near WalkSpeed.");
            Assert.IsFalse(_mover.IsSprinting);

            _mover.SetMoveInput(new Vector2(1f, 1f));
            yield return WaitSimulatedSeconds(0.55f);

            Assert.LessOrEqual(_mover.CurrentHorizontalSpeed, _mover.WalkSpeed + 0.05f,
                "Diagonal movement must not exceed WalkSpeed.");

            float fovBeforeSprint = _camController.CinemachineCam.Lens.FieldOfView;
            _mover.SetSprintHeld(true);
            yield return WaitSimulatedSeconds(0.85f);

            Assert.IsTrue(_mover.IsSprinting, "Player should be sprinting.");
            Assert.Greater(_mover.CurrentHorizontalSpeed, _mover.WalkSpeed + 1.0f,
                "Sprint speed should exceed walk speed.");
            Assert.LessOrEqual(_mover.CurrentHorizontalSpeed, _mover.SprintSpeed + 0.05f);
            Assert.Greater(_camController.CinemachineCam.Lens.FieldOfView, fovBeforeSprint + 1.2f,
                "Camera FOV should smoothly widen while sprinting.");

            _mover.SetMoveInput(Vector2.zero);
            _mover.SetSprintHeld(false);
            yield return WaitSimulatedSeconds(0.95f);

            Assert.Less(_mover.CurrentHorizontalSpeed, 0.08f, "Player should smoothly decelerate to rest when input stops.");
        }

        [UnityTest]
        public IEnumerator Movement_RotatesAndMovesRelativeToCamera()
        {
            GameObject camPivot = new GameObject("TestCameraPivot");
            try
            {
                camPivot.transform.rotation = Quaternion.Euler(15f, 90f, 0f);
                _mover.SetCameraTransform(camPivot.transform);

                Vector3 startPos = _mover.transform.position;
                _mover.SetMoveInput(new Vector2(0f, 1f));

                yield return WaitSimulatedSeconds(1.1f);

                Vector3 delta = _mover.transform.position - startPos;
                Assert.Greater(delta.x, 1.0f, $"Expected movement along +X (East), got delta={delta}.");
                Assert.Less(Mathf.Abs(delta.z), 0.4f, $"Expected minimal Z drift when moving East, got delta={delta}.");
                Assert.Greater(Vector3.Dot(_mover.transform.forward, Vector3.right), 0.95f,
                    $"Expected character to rotate toward +X, forward={_mover.transform.forward}.");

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
        public IEnumerator JumpIsDisabled_SpaceGamepadAndRequestJumpDoNotLaunchPlayer()
        {
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            Gamepad gamepad = InputSystem.AddDevice<Gamepad>();
            Assert.IsTrue(_mover.IsGrounded, "Player must start grounded.");

            float startY = _mover.transform.position.y;
            float peakY = startY;

            _mover.RequestJump();
            _inputFixture.Press(keyboard.spaceKey);
            yield return null;
            _inputFixture.Release(keyboard.spaceKey);
            _inputFixture.Press(gamepad.buttonSouth);
            yield return null;
            _inputFixture.Release(gamepad.buttonSouth);

            float elapsed = 0f;
            while (elapsed < 0.45f)
            {
                yield return null;
                elapsed += Time.deltaTime;
                if (_mover.transform.position.y > peakY)
                    peakY = _mover.transform.position.y;
            }

            Assert.Less(peakY - startY, 0.05f, $"Jumping must be disabled (achieved delta={peakY - startY:F3}m).");
            Assert.IsTrue(_mover.IsGrounded, "Player must remain grounded when jump inputs are pressed.");
        }

        [UnityTest]
        public IEnumerator CameraFraming_MatchesOverTheShoulderReferenceAndSmoothDamping()
        {
            CinemachineOrbitalFollow orbital = _camController.OrbitalFollow;
            var composer = _camController.GetComponent<CinemachineRotationComposer>();
            Assert.IsNotNull(orbital);
            Assert.IsNotNull(composer);

            Assert.That(orbital.Radius, Is.InRange(1.6f, 2.3f),
                $"Silent Hill f OTS camera should stay close (1.6-2.3m), got {orbital.Radius:F2}m.");
            Assert.LessOrEqual(composer.Composition.ScreenPosition.x, -0.12f,
                "Hero should be framed in the left third for over-the-shoulder composition.");
            Assert.GreaterOrEqual(orbital.TrackerSettings.PositionDamping.x, 0.25f,
                "Tracker PositionDamping should be smooth (>= 0.25).");

            // Frame down the Ashwick field vista to capture live OTS reference view
            CharacterController cc = _mover.GetComponent<CharacterController>();
            cc.enabled = false;
            _mover.transform.SetPositionAndRotation(new Vector3(-22.4f, 0.05f, 9.8f), Quaternion.Euler(0f, 10f, 0f));
            cc.enabled = true;
            orbital.HorizontalAxis.Value = 10f;
            orbital.VerticalAxis.Value = 7f;
            yield return WaitSimulatedSeconds(0.35f);

            var rt = RenderTexture.GetTemporary(960, 540, 24);
            _mainCamera.targetTexture = rt;
            _mainCamera.Render();
            _mainCamera.Render();
            RenderTexture.active = rt;
            var shot = new Texture2D(960, 540, TextureFormat.RGB24, false);
            shot.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
            shot.Apply();
            System.IO.File.WriteAllBytes("Logs/Task03_OTS_Sandbox_Live.png", shot.EncodeToPNG());
            _mainCamera.targetTexture = null;
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(rt);
            Object.Destroy(shot);

            float baseRadius = orbital.Radius;
            _mover.SetMoveInput(new Vector2(0f, 1f));
            _mover.SetSprintHeld(true);
            yield return WaitSimulatedSeconds(0.85f);

            Assert.Greater(orbital.Radius, baseRadius + 0.08f,
                "Camera radius should ease back subtly while sprinting.");
        }

        [UnityTest]
        public IEnumerator BaseAnimations_LocomotionPickupLowInspectAndMemoryFlashPlayCleanly()
        {
            var bridge = _mover.GetComponent<PlayerAnimationBridge>();
            Assert.IsNotNull(bridge, "Player must have PlayerAnimationBridge.");
            Animator anim = bridge.AnimatorComponent;
            Assert.IsNotNull(anim, "Animator missing on Rye rig.");

            yield return WaitSimulatedSeconds(0.25f);
            Assert.IsTrue(anim.GetCurrentAnimatorStateInfo(0).IsName("Locomotion"));

            bridge.TriggerPickupLow();
            yield return WaitSimulatedSeconds(0.28f);
            var pickupState = anim.GetCurrentAnimatorStateInfo(0);
            var nextPickupState = anim.GetNextAnimatorStateInfo(0);
            Assert.IsTrue(pickupState.IsName("PickupLow") || nextPickupState.IsName("PickupLow"),
                "TriggerPickupLow should transition Animator to PickupLow state.");

            yield return WaitSimulatedSeconds(1.3f);

            bridge.SetInspecting(true);
            yield return WaitSimulatedSeconds(0.32f);
            var inspectState = anim.GetCurrentAnimatorStateInfo(0);
            var nextInspectState = anim.GetNextAnimatorStateInfo(0);
            Assert.IsTrue(inspectState.IsName("Inspect") || nextInspectState.IsName("Inspect"),
                "SetInspecting(true) should transition Animator to Inspect loop.");

            bridge.SetInspecting(false);
            yield return WaitSimulatedSeconds(0.35f);

            bridge.TriggerMemoryFlash();
            yield return WaitSimulatedSeconds(0.28f);
            var memState = anim.GetCurrentAnimatorStateInfo(0);
            var nextMemState = anim.GetNextAnimatorStateInfo(0);
            Assert.IsTrue(memState.IsName("MemoryFlash") || nextMemState.IsName("MemoryFlash"),
                "TriggerMemoryFlash should transition Animator to MemoryFlash state.");
        }

        [UnityTest]
        public IEnumerator CinemachineDeoccluder_PullsCameraForwardBeforeWall()
        {
            CharacterController cc = _mover.GetComponent<CharacterController>();
            cc.enabled = false;
            _mover.transform.position = new Vector3(-1f, 0.05f, 5.2f);
            cc.enabled = true;

            CinemachineOrbitalFollow orbital = _camController.OrbitalFollow;
            CinemachineDeoccluder deoccluder = _camController.Deoccluder;
            CinemachineCamera cmCam = _camController.CinemachineCam;

            orbital.HorizontalAxis.Value = 180f;
            orbital.VerticalAxis.Value = 8f;

            yield return WaitSimulatedSeconds(0.55f);

            Transform target = _mover.transform.Find("CameraTarget");
            Vector3 targetPos = target.position;
            Vector3 camPos = _mainCamera.transform.position;
            float camDist = Vector3.Distance(targetPos, camPos);

            Assert.IsTrue(deoccluder.CameraWasDisplaced(cmCam),
                "CinemachineDeoccluder must displace camera when a wall sits between target and orbit radius.");
            Assert.Less(camDist, orbital.Radius - 0.35f,
                $"Camera should be pulled inside unobstructed radius ({orbital.Radius:F2}m), got {camDist:F2}m.");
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

            _inputFixture.PressAndRelease(keyboard.eKey);
            yield return null;
            Assert.AreEqual(1, interactCount, "Pressing E via New Input System must fire InteractPressed immediately.");

            _inputFixture.Press(keyboard.wKey);
            yield return null;
            _inputFixture.Press(keyboard.leftShiftKey);
            yield return WaitSimulatedSeconds(0.85f);

            Assert.IsTrue(_mover.IsSprinting, "Holding W + LeftShift must activate sprint via InputSystem.");
            Assert.Greater(Vector3.Distance(startPos, _mover.transform.position), 1.0f,
                "Holding W must move player via InputSystem.");

            float yawBefore = _camController.OrbitalFollow.HorizontalAxis.Value;
            for (int i = 0; i < 8; i++)
            {
                _inputFixture.Set(mouse.delta, new Vector2(40f, 0f));
                yield return null;
            }
            yield return WaitSimulatedSeconds(0.20f);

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
            CharacterController cc = _mover.GetComponent<CharacterController>();
            cc.enabled = false;
            _mover.transform.position = new Vector3(8f, 2.35f, 6.8f);
            cc.enabled = true;

            yield return WaitSimulatedSeconds(0.25f);
            Assert.IsTrue(_mover.IsGrounded, "Player should start grounded on upper Hill_Ramp.");

            GameObject camPivot = new GameObject("DownhillCamPivot");
            try
            {
                camPivot.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                _mover.SetCameraTransform(camPivot.transform);
                _mover.SetMoveInput(new Vector2(0f, 1f));
                _mover.SetSprintHeld(true);

                int airborneFramesOnSlope = 0;
                int totalFramesOnSlope = 0;
                float elapsed = 0f;

                while (elapsed < 1.8f && _mover.transform.position.z > 0.6f)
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
            CharacterController cc = _mover.GetComponent<CharacterController>();
            cc.enabled = false;
            _mover.transform.position = new Vector3(8f, 0.05f, -0.8f);
            cc.enabled = true;

            yield return WaitSimulatedSeconds(0.15f);
            Assert.IsTrue(_mover.IsGrounded);

            GameObject camPivot = new GameObject("UphillCamPivot");
            try
            {
                camPivot.transform.rotation = Quaternion.identity;
                _mover.SetCameraTransform(camPivot.transform);
                _mover.SetMoveInput(new Vector2(0f, 1f));
                _mover.SetSprintHeld(true);

                yield return WaitSimulatedSeconds(3.5f);

                Assert.Greater(_mover.transform.position.z, 8.5f,
                    $"Player should reach Hill_Plateau (z > 8.5), got z={_mover.transform.position.z:F2}.");
                Assert.Greater(_mover.transform.position.y, 2.45f,
                    $"Player should be standing on Hill_Plateau (y ~ 2.6), got y={_mover.transform.position.y:F2}.");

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
        public IEnumerator Slope_AgainstSteepUnwalkableSlope_DoesNotReportGrounded()
        {
            GameObject steepSlope = GameObject.CreatePrimitive(PrimitiveType.Cube);
            steepSlope.name = "TestSteepSlope65";
            steepSlope.transform.position = new Vector3(0f, 1.5f, 3.5f);
            steepSlope.transform.eulerAngles = new Vector3(-65f, 0f, 0f);
            steepSlope.transform.localScale = new Vector3(4f, 0.4f, 6f);

            try
            {
                CharacterController cc = _mover.GetComponent<CharacterController>();
                cc.enabled = false;
                _mover.transform.position = new Vector3(0f, 1.6f, 2.75f);
                cc.enabled = true;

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
            CharacterController cc = _mover.GetComponent<CharacterController>();
            cc.enabled = false;
            _mover.transform.position = new Vector3(-1f, 0.05f, 6.2f);
            cc.enabled = true;

            yield return WaitSimulatedSeconds(0.15f);

            GameObject camPivot = new GameObject("WallCamPivot");
            try
            {
                camPivot.transform.rotation = Quaternion.identity;
                _mover.SetCameraTransform(camPivot.transform);

                float baseFov = _camController.CinemachineCam.Lens.FieldOfView;
                _mover.SetMoveInput(new Vector2(0f, 1f));
                _mover.SetSprintHeld(true);

                yield return WaitSimulatedSeconds(0.6f);

                Assert.IsFalse(_mover.IsSprinting,
                    "Player blocked stationary against a wall should not report IsSprinting=true.");
                Assert.Less(_camController.CinemachineCam.Lens.FieldOfView, baseFov + 1.0f,
                    $"Camera FOV should not kick out while running flat into a wall (fov={_camController.CinemachineCam.Lens.FieldOfView:F2}).");

                float zBeforeReverse = _mover.transform.position.z;
                _mover.SetMoveInput(new Vector2(0f, -1f));
                _mover.SetSprintHeld(false);
                yield return WaitSimulatedSeconds(0.35f);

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

            orbital.HorizontalAxis.Value = 0f;
            orbital.VerticalAxis.Value = -18f;
            yield return WaitSimulatedSeconds(0.55f);

            Assert.Greater(_mainCamera.transform.position.y, _mainCamera.nearClipPlane + 0.04f,
                $"Camera clipped into or below Ground at low pitch (camY={_mainCamera.transform.position.y:F2}).");

            cc.enabled = false;
            _mover.transform.position = new Vector3(3.3f, 0.05f, 11.2f);
            cc.enabled = true;

            orbital.HorizontalAxis.Value = -90f;
            orbital.VerticalAxis.Value = 4f;
            yield return WaitSimulatedSeconds(0.55f);

            Assert.IsTrue(deoccluder.CameraWasDisplaced(cmCam),
                "CinemachineDeoccluder must displace camera when orbiting into Hill_Plateau.");
            Assert.Less(_mainCamera.transform.position.x, 4.55f,
                $"Camera clipped inside Hill_Plateau (west face x=4.5, camX={_mainCamera.transform.position.x:F2}).");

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
                    yield return WaitSimulatedSeconds(0.20f);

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
        public IEnumerator NewInputSystem_GamepadDrivesMoveLookSprintAndInteract()
        {
            Gamepad gamepad = InputSystem.AddDevice<Gamepad>();
            Assert.IsNotNull(gamepad);

            int interactCount = 0;
            _mover.InteractPressed += () => interactCount++;

            _inputFixture.PressAndRelease(gamepad.buttonNorth);
            yield return null;
            Assert.AreEqual(1, interactCount, "Gamepad buttonNorth must trigger InteractPressed.");

            Vector3 startPos = _mover.transform.position;
            _inputFixture.Set(gamepad.leftStick, new Vector2(0f, 1f));
            yield return null;
            _inputFixture.Press(gamepad.rightShoulder);
            yield return WaitSimulatedSeconds(0.85f);

            Assert.IsTrue(_mover.IsSprinting, "Gamepad leftStick + rightShoulder must activate sprint.");
            Assert.Greater(Vector3.Distance(startPos, _mover.transform.position), 1.0f,
                "Gamepad leftStick must move player.");

            float yawBefore = _camController.OrbitalFollow.HorizontalAxis.Value;
            _inputFixture.Set(gamepad.rightStick, new Vector2(1f, 0f));
            yield return WaitSimulatedSeconds(0.40f);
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
            CharacterController cc = _mover.GetComponent<CharacterController>();
            cc.enabled = false;
            _mover.transform.position = new Vector3(-1f, 0.05f, 6.23f);
            cc.enabled = true;

            CinemachineOrbitalFollow orbital = _camController.OrbitalFollow;
            orbital.HorizontalAxis.Value = 180f;
            orbital.VerticalAxis.Value = 2f;

            yield return WaitSimulatedSeconds(0.45f);

            Vector3 camPos = _mainCamera.transform.position;
            Assert.Less(camPos.z, 6.52f,
                $"Camera clipped into/behind Wall_CameraTest_North while standing flush against it (south face z=6.6, camZ={camPos.z:F2}).");
        }

        [UnityTest]
        public IEnumerator CameraController_UIOverlayCancelsResidualOrbitVelocity()
        {
            Gamepad gamepad = InputSystem.AddDevice<Gamepad>();
            Assert.IsNotNull(gamepad);

            _inputFixture.Set(gamepad.rightStick, new Vector2(1f, 0f));
            yield return WaitSimulatedSeconds(0.25f);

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
        public IEnumerator Movement_WalkOffLedge_FallsNaturallyWithGravityWithoutHopping()
        {
            CharacterController cc = _mover.GetComponent<CharacterController>();
            cc.enabled = false;
            _mover.transform.position = new Vector3(6.5f, 1.45f, -2.05f);
            cc.enabled = true;

            yield return WaitSimulatedSeconds(0.15f);
            Assert.IsTrue(_mover.IsGrounded, "Player should start grounded on JumpPlatform_Mid.");

            GameObject camPivot = new GameObject("LedgeCamPivot");
            try
            {
                camPivot.transform.rotation = Quaternion.identity;
                _mover.SetCameraTransform(camPivot.transform);
                _mover.SetMoveInput(new Vector2(0f, 1f));

                float elapsed = 0f;
                while (elapsed < 1.5f && _mover.IsGrounded)
                {
                    yield return null;
                    elapsed += Time.deltaTime;
                }

                Assert.IsFalse(_mover.IsGrounded, "Player should step off JumpPlatform_Mid ledge naturally.");
                Assert.Greater(_mover.transform.position.y, 1.25f,
                    "Walking off a sharp ledge should not snap the player instantly to the floor.");

                yield return WaitSimulatedSeconds(0.65f);
                Assert.IsTrue(_mover.IsGrounded, "Player should land on floor under gravity after stepping off ledge.");
                Assert.Less(_mover.transform.position.y, 0.25f);
            }
            finally
            {
                Object.Destroy(camPivot);
            }
        }

        [UnityTest]
        public IEnumerator Interactions_DispatchDedicatedAnimationPerTypeAndReachContactPointWithHandIK()
        {
            var bridge = _mover.GetComponent<PlayerAnimationBridge>();
            var sensor = _mover.GetComponent<InteractionSensor>();
            Assert.IsNotNull(bridge);
            Assert.IsNotNull(sensor);
            Animator anim = bridge.AnimatorComponent;
            Assert.IsNotNull(anim);
            Transform rightHand = anim.GetBoneTransform(HumanBodyBones.RightHand);
            Assert.IsNotNull(rightHand);

            // Stand on flat open floor and clear input.
            CharacterController cc = _mover.GetComponent<CharacterController>();
            cc.enabled = false;
            _mover.transform.SetPositionAndRotation(new Vector3(0f, 0.05f, 0f), Quaternion.identity);
            cc.enabled = true;
            _mover.SetMoveInput(Vector2.zero);
            yield return WaitSimulatedSeconds(0.25f);

            GameObject tempRoot = new GameObject("TestInteractables");
            EvidenceItemSO itemMid = ScriptableObject.CreateInstance<EvidenceItemSO>();
            itemMid.itemId = "TestMidPickup";
            itemMid.title = "Test Mid";
            EvidenceItemSO itemLow = ScriptableObject.CreateInstance<EvidenceItemSO>();
            itemLow.itemId = "TestLowPickup";
            itemLow.title = "Test Low";
            try
            {
                Vector3 fwd = _mover.transform.forward;
                Vector3 basePos = _mover.transform.position;

                // 1. Mid-height Pickup (e.g. key on table) -> PickupMid + Hand IK contact
                GameObject midObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                midObj.transform.SetParent(tempRoot.transform);
                midObj.transform.localScale = new Vector3(0.2f, 0.2f, 0.2f);
                midObj.transform.position = basePos + fwd * 0.50f + _mover.transform.right * 0.10f + Vector3.up * 0.92f;
                var midPickup = midObj.AddComponent<EvidencePickupInteractable>();
                midPickup.evidenceItem = itemMid;

                Physics.SyncTransforms();
                sensor.RefreshTargetNow();
                Assert.AreSame(midPickup, sensor.CurrentTarget, "Sensor should detect mid-height pickup.");
                Vector3 expectedMidPoint = sensor.ComputeHandContactPoint(midPickup, midObj.transform);
                var finger = rightHand.Find("Grip_Right_1_0/Grip_Right_1_1");
                Assert.IsNotNull(finger);
                var relaxedFinger = finger.localRotation;
                Assert.IsTrue(sensor.TryInteract());
                Assert.AreEqual("PickupMid", bridge.LastTriggeredInteractionState);

                yield return WaitSimulatedSeconds(0.45f);
                Assert.Greater(Quaternion.Angle(relaxedFinger, finger.localRotation), 18f, "Finger closes on contact.");
                var stMid = anim.GetCurrentAnimatorStateInfo(0);
                var nextMid = anim.GetNextAnimatorStateInfo(0);
                Assert.IsTrue(stMid.IsName("PickupMid") || nextMid.IsName("PickupMid"), "Expected PickupMid state.");
                Assert.Greater(bridge.ActiveHandIKWeight, 0.70f, "Hand IK must engage during PickupMid reach.");
                Assert.Less(Vector3.Distance(rightHand.position, expectedMidPoint), 0.22f,
                    "RightHand must reach the exact mid-height contact point.");

                midObj.SetActive(false);
                yield return WaitSimulatedSeconds(0.95f);

                Assert.Less(Quaternion.Angle(relaxedFinger, finger.localRotation), 5f, "Grip releases after pickup.");

                // 2. Low-height Pickup -> PickupLow
                GameObject lowObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                lowObj.transform.SetParent(tempRoot.transform);
                lowObj.transform.localScale = new Vector3(0.2f, 0.2f, 0.2f);
                lowObj.transform.position = basePos + fwd * 0.45f + Vector3.up * 0.18f;
                var lowPickup = lowObj.AddComponent<EvidencePickupInteractable>();
                lowPickup.evidenceItem = itemLow;

                Physics.SyncTransforms();
                sensor.RefreshTargetNow();
                Assert.AreSame(lowPickup, sensor.CurrentTarget);
                Assert.IsTrue(sensor.TryInteract());
                Assert.AreEqual("PickupLow", bridge.LastTriggeredInteractionState);
                lowObj.SetActive(false);
                yield return WaitSimulatedSeconds(1.20f);

                // 3. ReadableNoteInteractable -> ReadNote
                GameObject noteObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                noteObj.transform.SetParent(tempRoot.transform);
                noteObj.transform.localScale = new Vector3(0.22f, 0.04f, 0.28f);
                noteObj.transform.position = basePos + fwd * 0.50f + Vector3.up * 0.90f;
                var noteComp = noteObj.AddComponent<ReadableNoteInteractable>();
                NoteEventChannelSO noteCh = ScriptableObject.CreateInstance<NoteEventChannelSO>();
                noteComp.ConfigureInline("Read", "Note", "Text", noteCh);

                Physics.SyncTransforms();
                sensor.RefreshTargetNow();
                Assert.AreSame(noteComp, sensor.CurrentTarget);
                Assert.IsTrue(sensor.TryInteract());
                Assert.AreEqual("ReadNote", bridge.LastTriggeredInteractionState);
                noteObj.SetActive(false);
                Object.Destroy(noteCh);
                yield return WaitSimulatedSeconds(1.10f);

                // 4. DialogueInteractable -> TalkListen (no Hand IK)
                GameObject npcObj = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                npcObj.transform.SetParent(tempRoot.transform);
                npcObj.transform.position = basePos + fwd * 1.15f + Vector3.up * 0.90f;
                var dlgComp = npcObj.AddComponent<DialogueInteractable>();
                DialogueSequenceSO seq = ScriptableObject.CreateInstance<DialogueSequenceSO>();
                seq.Configure("test_dlg", new System.Collections.Generic.List<DialogueLine>
                {
                    new DialogueLine("NPC", "Hi", 1.5f)
                }, lockMovement: false);
                DialogueEventChannelSO dlgCh = ScriptableObject.CreateInstance<DialogueEventChannelSO>();
                dlgComp.Configure("Talk", seq, dlgCh);

                Physics.SyncTransforms();
                sensor.RefreshTargetNow();
                Assert.AreSame(dlgComp, sensor.CurrentTarget);
                Assert.IsTrue(sensor.TryInteract());
                Assert.AreEqual("TalkListen", bridge.LastTriggeredInteractionState);
                Assert.AreEqual(0f, bridge.ActiveHandIKWeight, 0.01f, "Dialogue must not engage Hand IK.");
                npcObj.SetActive(false);
                Object.Destroy(seq);
                Object.Destroy(dlgCh);
                yield return WaitSimulatedSeconds(1.85f);

                // 5. KeyLockInteractable -> UnlockDoor + Hand IK
                GameObject doorObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                doorObj.transform.SetParent(tempRoot.transform);
                doorObj.transform.localScale = new Vector3(0.3f, 0.3f, 0.2f);
                doorObj.transform.position = basePos + fwd * 0.50f + _mover.transform.right * 0.12f + Vector3.up * 1.05f;
                var lockComp = doorObj.AddComponent<KeyLockInteractable>();

                Physics.SyncTransforms();
                sensor.RefreshTargetNow();
                Assert.AreSame(lockComp, sensor.CurrentTarget);
                Vector3 lockContact = sensor.ComputeHandContactPoint(lockComp, doorObj.transform);
                Assert.IsTrue(sensor.TryInteract());
                Assert.AreEqual("UnlockDoor", bridge.LastTriggeredInteractionState);
                yield return WaitSimulatedSeconds(0.50f);
                Assert.Greater(bridge.ActiveHandIKWeight, 0.70f);
                Assert.Less(Vector3.Distance(rightHand.position, lockContact), 0.22f);
                doorObj.SetActive(false);
                yield return WaitSimulatedSeconds(1.00f);

                // 6. CipherBoxPuzzle -> OperatePuzzle + Two-Handed IK
                GameObject boxObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                boxObj.transform.SetParent(tempRoot.transform);
                boxObj.transform.localScale = new Vector3(0.3f, 0.2f, 0.25f);
                boxObj.transform.position = basePos + fwd * 0.48f + Vector3.up * 0.85f;
                var boxComp = boxObj.AddComponent<CipherBoxPuzzle>();

                Physics.SyncTransforms();
                sensor.RefreshTargetNow();
                Assert.AreSame(boxComp, sensor.CurrentTarget);
                Assert.IsTrue(sensor.TryInteract());
                Assert.AreEqual("OperatePuzzle", bridge.LastTriggeredInteractionState);
                yield return WaitSimulatedSeconds(0.55f);
                Assert.Greater(bridge.ActiveHandIKWeight, 0.70f);
            }
            finally
            {
                Object.Destroy(tempRoot);
                Object.Destroy(itemMid);
                Object.Destroy(itemLow);
            }
        }
    }
}
