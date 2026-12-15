using System.Collections;
using System.Collections.Generic;
using MistAndEcho.Core;
using MistAndEcho.Interaction;
using MistAndEcho.Narrative;
using MistAndEcho.Player;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.TestTools;

namespace MistAndEcho.Tests.PlayMode
{
    public sealed class InteractionAndDialoguePlayModeTests
    {
        private readonly List<Object> _spawned = new List<Object>();
        private InputTestFixture _inputFixture;
        private InputActionAsset _runtimeActions;
        private InputActionReference _interactRef;

        private BoolEventChannelSO _overlayChannel;
        private InteractionPromptEventChannelSO _promptChannel;
        private DialogueEventChannelSO _dialogueChannel;
        private NoteEventChannelSO _noteChannel;
        private StringEventChannelSO _subtitleLineChannel;

        private GameObject _playerGo;
        private ThirdPersonMover _mover;
        private InteractionSensor _sensor;
        private GameObject _cameraGo;

        private Canvas _canvas;
        private InteractionPromptUI _promptUI;
        private SubtitleUI _subtitleUI;
        private NoteReaderUI _noteReaderUI;
        private DialogueManager _dialogueManager;

        private sealed class SpyInteractable : MonoBehaviour, IInteractable
        {
            public string Prompt = "Осмотреть предмет";
            public bool CanUse = true;
            public int InteractCount;
            public PlayerContext LastContext;

            public string GetPromptText() => Prompt;
            public bool CanInteract() => isActiveAndEnabled && CanUse;

            public void Interact(PlayerContext context)
            {
                InteractCount++;
                LastContext = context;
            }
        }

        private float _previousStep;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            UIOverlayGate.ResetAll();
            _previousStep = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;

            _inputFixture = new InputTestFixture();
            _inputFixture.Setup();

            _runtimeActions = Track(ScriptableObject.CreateInstance<InputActionAsset>());
            InputActionMap playerMap = _runtimeActions.AddActionMap("Player");
            InputAction interactAction = playerMap.AddAction("Interact", InputActionType.Button, "<Keyboard>/e");
            interactAction.AddBinding("<Gamepad>/buttonNorth");
            _runtimeActions.Enable();
            _interactRef = Track(InputActionReference.Create(interactAction));

            _overlayChannel = Track(ScriptableObject.CreateInstance<BoolEventChannelSO>());
            _promptChannel = Track(ScriptableObject.CreateInstance<InteractionPromptEventChannelSO>());
            _dialogueChannel = Track(ScriptableObject.CreateInstance<DialogueEventChannelSO>());
            _noteChannel = Track(ScriptableObject.CreateInstance<NoteEventChannelSO>());
            _subtitleLineChannel = Track(ScriptableObject.CreateInstance<StringEventChannelSO>());

            // Floor
            GameObject floor = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            floor.name = "TestFloor";
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(40f, 1f, 40f);

            // Camera facing +Z
            _cameraGo = Track(new GameObject("TestCamera", typeof(Camera)));
            _cameraGo.tag = "MainCamera";
            _cameraGo.transform.position = new Vector3(0f, 1.5f, -3f);
            _cameraGo.transform.rotation = Quaternion.identity;

            // Player with CharacterController + ThirdPersonMover + InteractionSensor
            _playerGo = Track(new GameObject("TestPlayer"));
            _playerGo.tag = "Player";
            _playerGo.transform.position = new Vector3(0f, 0.05f, 0f);
            _playerGo.transform.rotation = Quaternion.identity;

            CharacterController cc = _playerGo.AddComponent<CharacterController>();
            cc.minMoveDistance = 0f;
            cc.height = 1.8f;
            cc.radius = 0.32f;
            cc.center = new Vector3(0f, 0.9f, 0f);

            _mover = _playerGo.AddComponent<ThirdPersonMover>();
            _mover.ConfigureInputActions(null, null, null, _interactRef);
            _mover.SetCameraTransform(_cameraGo.transform);
            _mover.SetUIOverlayChannel(_overlayChannel);

            _sensor = _playerGo.AddComponent<InteractionSensor>();
            _sensor.SetCameraTransform(_cameraGo.transform);
            _sensor.ConfigureChannels(_overlayChannel, _promptChannel);

            // EventSystem with InputSystemUIInputModule
            GameObject esGo = Track(new GameObject("TestEventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule)));
            Assert.IsNotNull(esGo.GetComponent<InputSystemUIInputModule>());

            BuildTestNarrativeHud();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.captureDeltaTime = _previousStep;
            UIOverlayGate.ResetAll();

            for (int i = _spawned.Count - 1; i >= 0; i--)
            {
                if (_spawned[i] != null)
                    Object.Destroy(_spawned[i]);
            }
            _spawned.Clear();

            _inputFixture?.TearDown();
            yield return null;
        }

        internal static IEnumerator WaitForContact(InteractionSensor sensor)
        {
            // Give the Input System its next update before polling the queued request.
            yield return null;
            float deadline = Time.time + 4f;
            while (sensor.IsApproaching && Time.time < deadline) yield return null;
            Assert.IsFalse(sensor.IsApproaching, "Interaction did not finish in time");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Approach_CanStartWhileWalkingAndCancelOnNewDirection()
        {
            var prop = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            prop.transform.position = new Vector3(0, 1, 2);
            var target = prop.AddComponent<SpyInteractable>();
            Physics.SyncTransforms();
            _mover.SetMoveInput(Vector2.up);
            yield return null;
            Assert.IsTrue(_sensor.TryInteract());
            yield return new WaitForSeconds(.1f);
            Assert.IsTrue(_sensor.IsApproaching);
            _mover.SetMoveInput(Vector2.left);
            yield return new WaitForSeconds(.2f);
            Assert.IsFalse(_sensor.IsApproaching);
            Assert.AreEqual(0, target.InteractCount);
            Assert.Less(_playerGo.transform.position.x, -.04f);
        }

        [UnityTest]
        public IEnumerator Approach_TurnsBeforeWalkingAndUsesOriginalTargetOnlyOnce()
        {
            var prop = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            prop.transform.position = new Vector3(0, 1, 2);
            prop.transform.localScale = Vector3.one * 0.2f;
            var target = prop.AddComponent<SpyInteractable>();
            _playerGo.transform.rotation = Quaternion.Euler(0, 180, 0);
            Physics.SyncTransforms();
            yield return null;
            _mover.TriggerInteract();
            Assert.IsTrue(_sensor.IsApproaching);
            Assert.AreEqual(0, target.InteractCount);
            Assert.IsFalse(_sensor.TryInteract());
            _cameraGo.transform.rotation = Quaternion.Euler(0, 90, 0);
            yield return WaitForContact(_sensor);
            Assert.AreEqual(1, target.InteractCount);
            Assert.Greater(_playerGo.transform.position.z, 1.32f);
            Assert.Greater(Vector3.Dot(_playerGo.transform.forward, Vector3.forward), 0.96f);
        }

        [UnityTest]
        public IEnumerator Approach_NewObstacleOrLostTargetCancelsAndReturnsControl()
        {
            var prop = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            prop.transform.position = new Vector3(0, 1, 2);
            var target = prop.AddComponent<SpyInteractable>();
            Physics.SyncTransforms();
            yield return null;
            Assert.IsTrue(_sensor.TryInteract());
            var wall = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            wall.transform.position = new Vector3(0, 1, 1);
            wall.transform.localScale = new Vector3(3, 2, 0.1f);
            Physics.SyncTransforms();
            yield return WaitForContact(_sensor);
            Assert.AreEqual(0, target.InteractCount);
            wall.SetActive(false);
            Physics.SyncTransforms();
            Assert.IsTrue(_sensor.TryInteract());
            prop.SetActive(false);
            yield return WaitForContact(_sensor);
            Assert.AreEqual(0, target.InteractCount);
            _mover.SetMoveInput(Vector2.right);
            yield return new WaitForSeconds(0.35f);
            Assert.Greater(_playerGo.transform.position.x, 0.12f);
        }

        [UnityTest]
        public IEnumerator InteractionSensor_DetectsTargetShowsPromptAndTriggersOnE()
        {
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();

            GameObject prop = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            prop.name = "TestSpyProp";
            prop.transform.position = new Vector3(0f, 1.0f, 1.8f);
            prop.transform.localScale = new Vector3(0.6f, 0.6f, 0.6f);
            SpyInteractable spy = prop.AddComponent<SpyInteractable>();
            spy.Prompt = "Осмотреть маяк";

            Physics.SyncTransforms();
            yield return null;
            _sensor.RefreshTargetNow();

            Assert.AreSame(spy, _sensor.CurrentTarget, "Sensor must detect interactable in front of player.");
            Assert.IsTrue(_promptUI.IsVisible, "InteractionPromptUI must become visible when targeting interactable.");
            Assert.AreEqual("E", _promptUI.KeyLabelText.text);
            Assert.AreEqual("Осмотреть маяк", _promptUI.PromptActionText.text);

            // Press E via New Input System -> triggers Interact(PlayerContext)
            _inputFixture.PressAndRelease(keyboard.eKey);
            yield return WaitForContact(_sensor);

            Assert.AreEqual(1, spy.InteractCount, "Pressing E must invoke IInteractable.Interact.");
            Assert.IsNotNull(spy.LastContext, "PlayerContext must be populated.");
            Assert.AreSame(_playerGo, spy.LastContext.PlayerObject);
            Assert.AreSame(_sensor, spy.LastContext.Sensor);
            Assert.AreSame(_mover, spy.LastContext.Mover);

            // When CanInteract turns false, prompt hides cleanly
            spy.CanUse = false;
            yield return null;
            _sensor.RefreshTargetNow();

            Assert.IsNull(_sensor.CurrentTarget);
            Assert.IsFalse(_promptUI.IsVisible, "Prompt must hide when target becomes non-interactable.");
        }

        [UnityTest]
        public IEnumerator InteractionSensor_RespectsRangeBehindPlayerAndWallOcclusion()
        {
            GameObject prop = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            prop.transform.position = new Vector3(0f, 1.0f, 5.5f); // Beyond 2.6m range
            SpyInteractable spy = prop.AddComponent<SpyInteractable>();

            Physics.SyncTransforms();
            yield return null;
            _sensor.RefreshTargetNow();
            Assert.IsNull(_sensor.CurrentTarget, "Out-of-range target must not be selected.");

            // Place behind player (-Z) within range -> outside view cone
            prop.transform.position = new Vector3(0f, 1.0f, -1.8f);
            Physics.SyncTransforms();
            yield return null;
            _sensor.RefreshTargetNow();
            Assert.IsNull(_sensor.CurrentTarget, "Target behind player must not be selected.");

            // Place in front (+Z) but put solid wall between player and target
            prop.transform.position = new Vector3(0f, 1.0f, 2.1f);
            GameObject wall = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            wall.transform.position = new Vector3(0f, 1.0f, 1.0f);
            wall.transform.localScale = new Vector3(3f, 3f, 0.25f);

            Physics.SyncTransforms();
            yield return null;
            _sensor.RefreshTargetNow();
            Assert.IsNull(_sensor.CurrentTarget, "Target occluded behind a solid wall must not be selected.");

            // Remove wall -> target becomes selectable immediately
            Object.Destroy(wall);
            yield return null;
            Physics.SyncTransforms();
            _sensor.RefreshTargetNow();
            Assert.AreSame(spy, _sensor.CurrentTarget, "Unoccluded target in front must be selected.");
        }

        [UnityTest]
        public IEnumerator InteractionSensor_MultiColliderTarget_DetectsVisibleColliderWhenFirstIsOccluded()
        {
            GameObject root = Track(new GameObject("MultiColliderNPC"));
            root.transform.position = new Vector3(0f, 0f, 1.8f);
            SpyInteractable spy = root.AddComponent<SpyInteractable>();
            spy.Prompt = "Осмотреть составной объект";

            // Lower collider behind a low wall
            GameObject lowerPart = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lowerPart.name = "OccludedLowerPart";
            lowerPart.transform.SetParent(root.transform, false);
            lowerPart.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            lowerPart.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);

            // Upper collider clearly visible above the low wall
            GameObject upperPart = GameObject.CreatePrimitive(PrimitiveType.Cube);
            upperPart.name = "VisibleUpperPart";
            upperPart.transform.SetParent(root.transform, false);
            upperPart.transform.localPosition = new Vector3(0f, 1.35f, 0f);
            upperPart.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);

            // Low obstacle blocking only the lower collider
            GameObject lowWall = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            lowWall.name = "LowBarrier";
            lowWall.transform.position = new Vector3(0f, 0.35f, 1.0f);
            lowWall.transform.localScale = new Vector3(2.5f, 0.7f, 0.25f);

            Physics.SyncTransforms();
            yield return null;
            _sensor.RefreshTargetNow();

            Assert.AreSame(spy, _sensor.CurrentTarget,
                "Multi-collider interactable must still be detected when one collider is occluded but another is visible.");
        }

        [UnityTest]
        public IEnumerator DialogueInteractable_OpensSubtitlesPausesPlayerAndReturnsControlCleanly()
        {
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();

            DialogueSequenceSO intro = Track(ScriptableObject.CreateInstance<DialogueSequenceSO>());
            intro.Configure(
                "TestFishermanIntro",
                new List<DialogueLine>
                {
                    new DialogueLine("Рыбак", "Первая реплика о тумане.", 4f),
                    new DialogueLine("Рыбак", "Вторая реплика про Ashwick.", 4f)
                },
                lockMovement: true,
                manualAdvance: true,
                canSkip: true);

            GameObject npc = Track(GameObject.CreatePrimitive(PrimitiveType.Capsule));
            npc.transform.position = new Vector3(0f, 1.0f, 1.7f);
            DialogueInteractable npcInteractable = npc.AddComponent<DialogueInteractable>();
            npcInteractable.Configure("Поговорить с рыбаком", intro, _dialogueChannel);

            // Disable typewriter for deterministic single-press line advancement check first
            _subtitleUI.SetTypewriterSpeed(0f);

            int completedCount = 0;
            _dialogueManager.DialogueCompleted += _ => completedCount++;

            yield return null;
            _sensor.RefreshTargetNow();
            Assert.IsTrue(_promptUI.IsVisible);

            // Press E -> starts dialogue on line 0 (same-frame E must NOT skip line 0!)
            _inputFixture.PressAndRelease(keyboard.eKey);
            yield return WaitForContact(_sensor);

            Assert.IsTrue(_dialogueManager.IsDialogueActive, "Dialogue should start when interacting with NPC.");
            Assert.AreEqual(0, _dialogueManager.CurrentLineIndex, "Same-frame E press must not skip line 0.");
            Assert.IsTrue(_subtitleUI.IsVisible, "SubtitleUI must be visible during dialogue.");
            Assert.AreEqual("Рыбак", _subtitleUI.SpeakerText.text);
            Assert.AreEqual("Первая реплика о тумане.", _subtitleUI.BodyText.text);
            Assert.IsTrue(_mover.IsInputPaused, "Player movement must be paused via OnUIOverlayToggled.");
            Assert.IsFalse(_promptUI.IsVisible, "Interaction prompt must hide while dialogue is open.");

            // Press E again -> advances to line 1
            _inputFixture.PressAndRelease(keyboard.eKey);
            yield return null;

            Assert.IsTrue(_dialogueManager.IsDialogueActive);
            Assert.AreEqual(1, _dialogueManager.CurrentLineIndex);
            Assert.AreEqual("Вторая реплика про Ashwick.", _subtitleUI.BodyText.text);

            // Press E on last line -> finishes dialogue, resumes player, and does NOT re-trigger NPC on same frame!
            _inputFixture.PressAndRelease(keyboard.eKey);
            yield return null;

            Assert.IsFalse(_dialogueManager.IsDialogueActive, "Dialogue should finish after last line without re-opening.");
            Assert.AreEqual(1, completedCount, "DialogueCompleted should fire once.");
            Assert.IsFalse(_subtitleUI.IsVisible, "SubtitleUI should hide when dialogue ends.");
            Assert.IsFalse(_mover.IsInputPaused, "Player movement must resume when dialogue ends.");
            Assert.IsTrue(_promptUI.IsVisible, "Interaction prompt should return while still facing NPC.");
        }

        [UnityTest]
        public IEnumerator ReadableNoteInteractable_OpensNotePausesPlayerAndClosesOnEscapeAndButton()
        {
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();

            ReadableNoteSO letterSo = Track(ScriptableObject.CreateInstance<ReadableNoteSO>());
            letterSo.Configure(
                "BurnedLetter_Part1",
                "Обгоревший кусок письма",
                "Сынок, если ты когда-нибудь вернёшься к причалу...",
                "— Родители");

            GameObject noteGo = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            noteGo.transform.position = new Vector3(0f, 0.9f, 1.6f);
            ReadableNoteInteractable noteInteractable = noteGo.AddComponent<ReadableNoteInteractable>();
            noteInteractable.Configure("Прочитать письмо", letterSo, _noteChannel);

            yield return null;
            _sensor.RefreshTargetNow();
            Assert.IsTrue(_promptUI.IsVisible);

            // Press E to open note
            _inputFixture.PressAndRelease(keyboard.eKey);
            yield return WaitForContact(_sensor);

            Assert.IsTrue(_noteReaderUI.IsOpen, "NoteReaderUI must open on E.");
            Assert.AreEqual("Обгоревший кусок письма", _noteReaderUI.TitleText.text);
            Assert.AreEqual("Сынок, если ты когда-нибудь вернёшься к причалу...", _noteReaderUI.BodyText.text);
            Assert.AreEqual("— Родители", _noteReaderUI.FooterText.text);
            Assert.IsTrue(_mover.IsInputPaused, "Reading a note must pause player control.");
            Assert.IsFalse(_promptUI.IsVisible, "Prompt must hide while reading a note.");

            // Press Escape (held across a frame for Update() polling) to close note
            _inputFixture.Press(keyboard.escapeKey);
            yield return null;
            _inputFixture.Release(keyboard.escapeKey);
            yield return null;

            Assert.IsFalse(_noteReaderUI.IsOpen, "Escape must close NoteReaderUI.");
            Assert.IsFalse(_mover.IsInputPaused, "Closing note must restore player control.");
            Assert.IsTrue(_promptUI.IsVisible, "Prompt should reappear after closing note.");

            // Re-open with E, then close with E (must NOT immediately re-open on same frame!)
            _inputFixture.PressAndRelease(keyboard.eKey);
            yield return WaitForContact(_sensor);
            Assert.IsTrue(_noteReaderUI.IsOpen);
            Assert.IsTrue(_mover.IsInputPaused);

            _inputFixture.PressAndRelease(keyboard.eKey);
            yield return null;
            Assert.IsFalse(_noteReaderUI.IsOpen, "Pressing E while NoteReaderUI is open must close it without re-opening.");
            Assert.IsFalse(_mover.IsInputPaused, "Player control must return after closing with E.");

            // Re-open once more and verify UI CloseButton click closes cleanly
            _inputFixture.PressAndRelease(keyboard.eKey);
            yield return WaitForContact(_sensor);
            Assert.IsTrue(_noteReaderUI.IsOpen);

            _noteReaderUI.CloseButton.onClick.Invoke();
            yield return null;

            Assert.IsFalse(_noteReaderUI.IsOpen, "Clicking CloseButton must close NoteReaderUI.");
            Assert.IsFalse(_mover.IsInputPaused, "Player control must return after CloseButton click.");
        }

        [UnityTest]
        public IEnumerator OverlappingOverlays_AndDisableMidSession_NeverLeavePlayerFrozen()
        {
            DialogueSequenceSO seq = Track(ScriptableObject.CreateInstance<DialogueSequenceSO>());
            seq.Configure("OverlapSeq", new List<DialogueLine> { new DialogueLine("NPC", "Line") }, lockMovement: true);

            _dialogueManager.StartDialogue(seq);
            yield return null;
            Assert.IsTrue(_mover.IsInputPaused);

            // Open note while dialogue is active
            _noteReaderUI.OpenNote(new NoteData("n1", "Title", "Body"));
            yield return null;
            Assert.IsTrue(_mover.IsInputPaused);

            // Closing note while dialogue is still open MUST keep player paused
            _noteReaderUI.CloseNote();
            yield return null;
            Assert.IsTrue(_mover.IsInputPaused, "Player must remain paused while Dialogue is still active.");

            // Disabling DialogueManager mid-dialogue MUST release overlay lock so player is never stuck
            _dialogueManager.enabled = false;
            yield return null;
            Assert.IsFalse(_mover.IsInputPaused, "Disabling DialogueManager mid-dialogue must release UI overlay lock.");
        }

        [UnityTest]
        public IEnumerator OverlappingOverlays_SingleKeyPressClosesOnlyTopmostOverlay()
        {
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();

            DialogueSequenceSO seq = Track(ScriptableObject.CreateInstance<DialogueSequenceSO>());
            seq.Configure(
                "OverlapInputSeq",
                new List<DialogueLine>
                {
                    new DialogueLine("Рыбак", "Первая строка диалога."),
                    new DialogueLine("Рыбак", "Вторая строка диалога.")
                },
                lockMovement: true,
                manualAdvance: true,
                canSkip: true);

            _subtitleUI.SetTypewriterSpeed(0f);
            _dialogueManager.StartDialogue(seq);
            yield return null;

            // Open NoteReaderUI on top of active dialogue
            _noteReaderUI.OpenNote(new NoteData("n_top", "Письмо", "Текст поверх диалога."));
            yield return null;

            Assert.IsTrue(_noteReaderUI.IsOpen);
            Assert.IsTrue(_dialogueManager.IsDialogueActive);
            Assert.AreEqual(0, _dialogueManager.CurrentLineIndex);

            // A single E press must close ONLY the topmost NoteReaderUI without advancing DialogueManager underneath
            _inputFixture.PressAndRelease(keyboard.eKey);
            yield return null;

            Assert.IsFalse(_noteReaderUI.IsOpen, "Topmost NoteReaderUI should close on E.");
            Assert.IsTrue(_dialogueManager.IsDialogueActive, "Underlying DialogueManager must stay active.");
            Assert.AreEqual(0, _dialogueManager.CurrentLineIndex, "Underlying dialogue must not advance on the same E press that closed NoteReaderUI.");
            Assert.IsTrue(_mover.IsInputPaused, "Player must stay paused while underlying dialogue remains open.");

            // Next frame E press advances DialogueManager normally
            _inputFixture.PressAndRelease(keyboard.eKey);
            yield return null;

            Assert.AreEqual(1, _dialogueManager.CurrentLineIndex, "Dialogue should advance on the next frame E press.");
        }

        [UnityTest]
        public IEnumerator NonBlockingMemoryWhisper_WithActiveTypewriter_WaitsForRevealThenHoldsFullDuration()
        {
            DialogueSequenceSO whisper = Track(ScriptableObject.CreateInstance<DialogueSequenceSO>());
            whisper.Configure(
                "MemoryEchoTypewriter",
                new List<DialogueLine>
                {
                    new DialogueLine("Воспоминание", "Запах керосина и звон разбитого стекла в тумане.", 0.25f, isMemoryWhisper: true)
                },
                lockMovement: false,
                manualAdvance: false,
                canSkip: false);

            // Fast enough to finish in ~0.2s, verifying timer waits for typewriter rather than flashing for 1 frame
            _subtitleUI.SetTypewriterSpeed(240f);
            Assert.IsTrue(_dialogueManager.StartDialogue(whisper));
            yield return null;

            Assert.IsTrue(_subtitleUI.IsVisible);
            Assert.IsFalse(_mover.IsInputPaused);

            // Wait until typewriter finishes revealing
            float revealWait = 0f;
            while (_subtitleUI.IsRevealing && revealWait < 1.0f)
            {
                yield return null;
                revealWait += Time.unscaledDeltaTime;
            }

            Assert.IsFalse(_subtitleUI.IsRevealing, "Typewriter reveal should complete.");
            Assert.IsTrue(_dialogueManager.IsDialogueActive, "Whisper must remain visible for reading duration after reveal completes.");

            // Should still be visible 0.08s after reveal finished (not skipped on the very next frame!)
            float holdCheck = 0f;
            while (holdCheck < 0.08f)
            {
                yield return null;
                holdCheck += Time.unscaledDeltaTime;
            }
            Assert.IsTrue(_dialogueManager.IsDialogueActive, "Whisper must not vanish immediately on the frame after reveal finishes.");

            // Wait for remaining displayDuration to auto-complete
            float finishWait = 0f;
            while (_dialogueManager.IsDialogueActive && finishWait < 0.8f)
            {
                yield return null;
                finishWait += Time.unscaledDeltaTime;
            }
            Assert.IsFalse(_dialogueManager.IsDialogueActive, "Whisper should auto-complete after its full displayDuration.");
        }

        [UnityTest]
        public IEnumerator NonBlockingMemoryWhisper_ShowsMemoryAccentAndAutoHidesWithoutPausingPlayer()
        {
            DialogueSequenceSO whisper = Track(ScriptableObject.CreateInstance<DialogueSequenceSO>());
            whisper.Configure(
                "MemoryEcho",
                new List<DialogueLine>
                {
                    new DialogueLine("Воспоминание", "Запах керосина и звон стекла...", 0.25f, isMemoryWhisper: true)
                },
                lockMovement: false,
                manualAdvance: false,
                canSkip: false);

            _subtitleUI.SetTypewriterSpeed(0f);
            Assert.IsTrue(_dialogueManager.StartDialogue(whisper));
            yield return null;

            Assert.IsTrue(_subtitleUI.IsVisible);
            Assert.IsFalse(_mover.IsInputPaused, "Non-blocking memory whisper must NOT pause movement.");
            Assert.AreEqual(Palette.AccentMemory, _subtitleUI.SpeakerText.color,
                "Memory whisper speaker accent should use Palette.AccentMemory.");

            float elapsed = 0f;
            while (elapsed < 0.6f && _dialogueManager.IsDialogueActive)
            {
                yield return null;
                elapsed += Time.unscaledDeltaTime;
            }

            Assert.IsFalse(_dialogueManager.IsDialogueActive, "Non-blocking subtitle should auto-complete after displayDuration.");
            Assert.IsFalse(_subtitleUI.IsVisible);
        }

        [UnityTest]
        public IEnumerator UI_LayoutRectsAreNonZero_AndUseShadowCoolPalette()
        {
            _promptUI.ApplyState(new InteractionPromptState(true, "E", "Поговорить с рыбаком", null));
            _subtitleUI.ShowLine("Рыбак", "Проверка размеров субтитров.", true, false);
            _noteReaderUI.OpenNote(new NoteData("id", "Письмо", "Содержимое письма", "— Подпись"));

            yield return null;
            Canvas.ForceUpdateCanvases();

            if (_noteReaderUI.BodyScrollRect != null)
            {
                _noteReaderUI.BodyScrollRect.verticalNormalizedPosition = 0.25f;
                _noteReaderUI.OpenNote(new NoteData(
                    "BurnedLetter_Part2",
                    "Обгоревшее письмо (часть 2)",
                    "Длинный текст письма, который должен прокручиваться внутри ScrollRect без обрезки и наложения на кнопку закрытия.\n\nВторая строка.\nТретья строка.\nЧетвёртая строка.",
                    "— Родители"));
                Assert.AreEqual(1f, _noteReaderUI.BodyScrollRect.verticalNormalizedPosition, 0.001f,
                    "Opening a note must reset ScrollRect to the top.");
            }

            RectTransform promptRect = _promptUI.GetComponent<RectTransform>();
            RectTransform subtitleRect = _subtitleUI.GetComponent<RectTransform>();
            RectTransform noteRect = _noteReaderUI.GetComponent<RectTransform>();

            Assert.Greater(promptRect.rect.size.x, 0f);
            Assert.Greater(promptRect.rect.size.y, 0f);
            Assert.Greater(subtitleRect.rect.size.x, 0f);
            Assert.Greater(subtitleRect.rect.size.y, 0f);
            Assert.Greater(noteRect.rect.size.x, 0f);
            Assert.Greater(noteRect.rect.size.y, 0f);

            UnityEngine.UI.Image subtitleBg = _subtitleUI.transform.Find("SubtitleCard").GetComponent<UnityEngine.UI.Image>();
            Assert.AreEqual(Palette.ShadowCool.r, subtitleBg.color.r, 0.01f);
            Assert.AreEqual(Palette.ShadowCool.g, subtitleBg.color.g, 0.01f);
            Assert.AreEqual(Palette.ShadowCool.b, subtitleBg.color.b, 0.01f);

            _noteReaderUI.CloseNote();
            _subtitleUI.Hide();
            _promptUI.ApplyState(InteractionPromptState.Hidden);
        }

        private void BuildTestNarrativeHud()
        {
            GameObject canvasGo = Track(new GameObject(
                "TestNarrativeHUD",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(UnityEngine.UI.CanvasScaler),
                typeof(UnityEngine.UI.GraphicRaycaster)));

            _canvas = canvasGo.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            UnityEngine.UI.CanvasScaler scaler = canvasGo.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Prompt UI
            GameObject promptGo = new GameObject("InteractionPromptUI", typeof(RectTransform), typeof(CanvasGroup));
            promptGo.transform.SetParent(canvasGo.transform, false);
            promptGo.GetComponent<RectTransform>().sizeDelta = new Vector2(360f, 56f);

            GameObject pill = new GameObject("PromptPill", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            pill.transform.SetParent(promptGo.transform, false);
            pill.GetComponent<RectTransform>().sizeDelta = new Vector2(320f, 48f);

            GameObject keyBadge = new GameObject("KeyBadge", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            keyBadge.transform.SetParent(pill.transform, false);
            TMP_Text keyLabel = new GameObject("KeyLabel", typeof(RectTransform), typeof(TextMeshProUGUI))
                .GetComponent<TextMeshProUGUI>();
            keyLabel.transform.SetParent(keyBadge.transform, false);

            TMP_Text actionLabel = new GameObject("ActionLabel", typeof(RectTransform), typeof(TextMeshProUGUI))
                .GetComponent<TextMeshProUGUI>();
            actionLabel.transform.SetParent(pill.transform, false);

            _promptUI = promptGo.AddComponent<InteractionPromptUI>();
            _promptUI.BindReferences(
                promptGo.GetComponent<CanvasGroup>(),
                pill,
                pill.GetComponent<RectTransform>(),
                pill.GetComponent<UnityEngine.UI.Image>(),
                keyBadge.GetComponent<UnityEngine.UI.Image>(),
                keyLabel,
                actionLabel);
            _promptUI.SetFadeSpeed(0f);
            _promptUI.ConfigureChannel(_promptChannel);

            // Subtitle UI
            GameObject subtitleGo = new GameObject("SubtitleUI", typeof(RectTransform), typeof(CanvasGroup));
            subtitleGo.transform.SetParent(canvasGo.transform, false);
            subtitleGo.GetComponent<RectTransform>().sizeDelta = new Vector2(1040f, 178f);

            GameObject card = new GameObject("SubtitleCard", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            card.transform.SetParent(subtitleGo.transform, false);
            card.GetComponent<RectTransform>().sizeDelta = new Vector2(1040f, 178f);

            UnityEngine.UI.Image accentBar = new GameObject("SpeakerAccentBar", typeof(RectTransform), typeof(UnityEngine.UI.Image))
                .GetComponent<UnityEngine.UI.Image>();
            accentBar.transform.SetParent(card.transform, false);

            TMP_Text speakerText = new GameObject("SpeakerName", typeof(RectTransform), typeof(TextMeshProUGUI))
                .GetComponent<TextMeshProUGUI>();
            speakerText.transform.SetParent(card.transform, false);

            TMP_Text bodyText = new GameObject("SubtitleBody", typeof(RectTransform), typeof(TextMeshProUGUI))
                .GetComponent<TextMeshProUGUI>();
            bodyText.transform.SetParent(card.transform, false);

            GameObject contBtnGo = new GameObject("ContinueButton", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            contBtnGo.transform.SetParent(card.transform, false);
            TMP_Text contHint = new GameObject("ContinueHintText", typeof(RectTransform), typeof(TextMeshProUGUI))
                .GetComponent<TextMeshProUGUI>();
            contHint.transform.SetParent(contBtnGo.transform, false);

            _subtitleUI = subtitleGo.AddComponent<SubtitleUI>();
            _subtitleUI.BindReferences(
                subtitleGo.GetComponent<CanvasGroup>(),
                card,
                card.GetComponent<UnityEngine.UI.Image>(),
                accentBar,
                speakerText,
                bodyText,
                contHint,
                contBtnGo.GetComponent<UnityEngine.UI.Button>());
            _subtitleUI.SetFadeSpeed(0f);

            // NoteReader UI
            GameObject noteGo = new GameObject("NoteReaderUI", typeof(RectTransform), typeof(CanvasGroup));
            noteGo.transform.SetParent(canvasGo.transform, false);
            RectTransform noteRect = noteGo.GetComponent<RectTransform>();
            noteRect.anchorMin = Vector2.zero;
            noteRect.anchorMax = Vector2.one;
            noteRect.offsetMin = Vector2.zero;
            noteRect.offsetMax = Vector2.zero;

            GameObject overlayRoot = new GameObject("OverlayRoot", typeof(RectTransform));
            overlayRoot.transform.SetParent(noteGo.transform, false);
            UnityEngine.UI.Image dimmer = new GameObject("BackdropDimmer", typeof(RectTransform), typeof(UnityEngine.UI.Image))
                .GetComponent<UnityEngine.UI.Image>();
            dimmer.transform.SetParent(overlayRoot.transform, false);
            UnityEngine.UI.Image noteCard = new GameObject("NoteCard", typeof(RectTransform), typeof(UnityEngine.UI.Image))
                .GetComponent<UnityEngine.UI.Image>();
            noteCard.transform.SetParent(overlayRoot.transform, false);
            UnityEngine.UI.Image divider = new GameObject("AccentDivider", typeof(RectTransform), typeof(UnityEngine.UI.Image))
                .GetComponent<UnityEngine.UI.Image>();
            divider.transform.SetParent(noteCard.transform, false);

            TMP_Text titleText = new GameObject("NoteTitle", typeof(RectTransform), typeof(TextMeshProUGUI))
                .GetComponent<TextMeshProUGUI>();
            titleText.transform.SetParent(noteCard.transform, false);
            GameObject scrollViewGo = new GameObject("BodyScrollView", typeof(RectTransform), typeof(UnityEngine.UI.ScrollRect));
            scrollViewGo.transform.SetParent(noteCard.transform, false);
            GameObject viewportGo = new GameObject("Viewport", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.RectMask2D));
            viewportGo.transform.SetParent(scrollViewGo.transform, false);
            GameObject contentGo = new GameObject("Content", typeof(RectTransform), typeof(UnityEngine.UI.VerticalLayoutGroup), typeof(UnityEngine.UI.ContentSizeFitter));
            contentGo.transform.SetParent(viewportGo.transform, false);

            UnityEngine.UI.ScrollRect bodyScrollRect = scrollViewGo.GetComponent<UnityEngine.UI.ScrollRect>();
            bodyScrollRect.viewport = viewportGo.GetComponent<RectTransform>();
            bodyScrollRect.content = contentGo.GetComponent<RectTransform>();
            bodyScrollRect.horizontal = false;
            bodyScrollRect.vertical = true;

            TMP_Text noteBodyText = new GameObject("NoteBody", typeof(RectTransform), typeof(TextMeshProUGUI))
                .GetComponent<TextMeshProUGUI>();
            noteBodyText.transform.SetParent(contentGo.transform, false);
            TMP_Text footerText = new GameObject("NoteFooter", typeof(RectTransform), typeof(TextMeshProUGUI))
                .GetComponent<TextMeshProUGUI>();
            footerText.transform.SetParent(noteCard.transform, false);

            GameObject closeBtnGo = new GameObject("CloseButton", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            closeBtnGo.transform.SetParent(noteCard.transform, false);
            TMP_Text closeHint = new GameObject("CloseHintText", typeof(RectTransform), typeof(TextMeshProUGUI))
                .GetComponent<TextMeshProUGUI>();
            closeHint.transform.SetParent(closeBtnGo.transform, false);

            _noteReaderUI = noteGo.AddComponent<NoteReaderUI>();
            _noteReaderUI.BindReferences(
                noteGo.GetComponent<CanvasGroup>(),
                overlayRoot,
                dimmer,
                noteCard,
                divider,
                titleText,
                noteBodyText,
                footerText,
                closeHint,
                closeBtnGo.GetComponent<UnityEngine.UI.Button>(),
                bodyScrollRect);
            _noteReaderUI.SetFadeSpeed(0f);
            _noteReaderUI.Configure(_noteChannel, _overlayChannel, _interactRef);

            // DialogueManager
            _dialogueManager = canvasGo.AddComponent<DialogueManager>();
            _dialogueManager.Configure(
                _dialogueChannel,
                _overlayChannel,
                _subtitleUI,
                _interactRef,
                _subtitleLineChannel);
        }

        private T Track<T>(T obj) where T : Object
        {
            _spawned.Add(obj);
            return obj;
        }
    }
}
