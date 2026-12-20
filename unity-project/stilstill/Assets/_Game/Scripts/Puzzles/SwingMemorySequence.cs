using System;
using MistAndEcho.Core;
using MistAndEcho.Interaction;
using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MistAndEcho.Puzzles
{
    // Hook the trunk to the existing InteractionSensor; no new input map or permanent item.
    public sealed class SwingMemorySequence : MonoBehaviour, IInteractable
    {
        public enum Beat { Idle, Jar, Setup, First, Reaction, Tripod, Running, After, Done }
        public BoolEventChannelSO overlay;
        public DialogueManager dialogue;
        public DialogueSequenceSO jar, setup, held, released, after;
        public Transform secondSeat, jarProp, liftedJar, water;
        public GameObject summer, viewfinder, splash;
        public AudioSource wasps, cameraClick;
        public InputActionReference holdSeat;
        [Min(.05f)] public float seatRadius = .95f;
        public Beat Current { get; private set; }
        public SwingShutter Timer { get; private set; }
        public bool HeldSeat { get; private set; }
        public event Action<Beat> BeatChanged;
        public event Action<string> Exposed;
        private DialogueSequenceSO expected;
        private GameStateManager state;
        private Transform actor;
        private float firstElapsed;
        private int readyFrame;
        private bool raised;
        private Vector3 restPosition;
        private Renderer waterRenderer;
        private MaterialPropertyBlock originalWater;

        public void Bind(GameStateManager progress, DialogueManager manager, BoolEventChannelSO channel)
        {
            Cancel();
            state = progress;
            dialogue = manager;
            overlay = channel;
            if (jarProp) restPosition = jarProp.localPosition;
            waterRenderer = water ? water.GetComponent<Renderer>() : null;
            if (waterRenderer)
            {
                originalWater = new MaterialPropertyBlock();
                waterRenderer.GetPropertyBlock(originalWater);
            }
            if (state != null && (state.swingPhotoRecorded || state.swingPhotoState != SwingPhotoStates.Missed))
                Current = Beat.Done;
            else Current = Beat.Idle;
        }

        private bool Free => isActiveAndEnabled && state != null && overlay && dialogue && dialogue.isActiveAndEnabled
            && Time.timeScale > 0 && !UIOverlayGate.IsLocked(overlay);
        private static bool Valid(DialogueSequenceSO s) => s && s.HasLines && s.LockPlayerMovement && !s.AllowSkip;

        public bool CanInteract() => Free && !dialogue.IsDialogueActive && !state.swingPhotoRecorded
            && state.swingPhotoState == SwingPhotoStates.Missed && (Current == Beat.Idle || Current == Beat.Tripod);

        public string GetPromptText() => LocalizationService.GetText(Current == Beat.Tripod ? "ep24.press" : "ep24.touch");

        public void Interact(PlayerContext context)
        {
            if (!CanInteract() || context?.PlayerTransform == null) return;
            if (Current == Beat.Tripod)
            {
                if (context.PlayerTransform == actor && Time.frameCount != readyFrame) PressShutter();
                return;
            }
            if (!secondSeat || !Valid(jar) || !Valid(setup) || !Valid(held) || !Valid(released) || !Valid(after)) return;
            dialogue.DialogueCompleted += Spoken;
            actor = context.PlayerTransform;
            state.Solve(StoryFactIds.SwingVisited);
            Timer = null;
            HeldSeat = false;
            if (summer) summer.SetActive(true);
            if (viewfinder) viewfinder.SetActive(true);
            if (splash) splash.SetActive(false);
            if (wasps && wasps.clip) wasps.Play();
            Speak(Beat.Jar, jar);
        }

        private void Enter(Beat beat)
        {
            Current = beat;
            BeatChanged?.Invoke(beat);
        }

        private void Speak(Beat beat, DialogueSequenceSO lines)
        {
            expected = lines;
            Enter(beat);
            if (!dialogue.StartDialogue(lines)) Cancel();
        }

        private void LiftJar()
        {
            if (raised) return;
            raised = true;
            if (jarProp && liftedJar) jarProp.position = liftedJar.position;
            if (waterRenderer)
            {
                var block = new MaterialPropertyBlock();
                waterRenderer.GetPropertyBlock(block);
                block.SetColor("_BaseColor", new Color32(0x78, 0xB7, 0xB2, 0xFF));
                waterRenderer.SetPropertyBlock(block);
            }
        }

        private void Spoken(DialogueSequenceSO lines)
        {
            if (!expected || expected != lines) return;
            expected = null;
            switch (Current)
            {
                case Beat.Jar:
                    LiftJar();
                    state.Solve(StoryFactIds.SwingJar);
                    Speak(Beat.Setup, setup);
                    break;
                case Beat.Setup:
                    if (viewfinder) viewfinder.SetActive(false);
                    if (!UIOverlayGate.Acquire(overlay, this)) { Cancel(); return; }
                    firstElapsed = 0;
                    Enter(Beat.First);
                    break;
                case Beat.Reaction:
                    if (splash) splash.SetActive(false);
                    readyFrame = Time.frameCount;
                    Enter(Beat.Tripod);
                    break;
                case Beat.After:
                    Restore();
                    Enter(Beat.Done);
                    break;
            }
        }

        public bool ChooseFirst(bool hold)
        {
            if (Current != Beat.First || !UIOverlayGate.IsTopOwner(overlay, this) || Time.timeScale <= 0) return false;
            HeldSeat = hold;
            if (cameraClick && cameraClick.clip) cameraClick.Play();
            if (splash) splash.SetActive(hold);
            Speak(Beat.Reaction, hold ? held : released);
            UIOverlayGate.Release(overlay, this);
            return Current == Beat.Reaction;
        }

        public bool PressShutter()
        {
            if (Current != Beat.Tripod || !CanInteract() || !actor) return false;
            Timer = new SwingShutter();
            Enter(Beat.Running);
            return true;
        }

        private void Update()
        {
            if (Current == Beat.Idle || Current == Beat.Done) return;
            if (!actor || !dialogue || !dialogue.isActiveAndEnabled ||
                (expected && dialogue.CurrentSequence != expected)) { Cancel(); return; }
            if (Current == Beat.Jar && dialogue.CurrentLineIndex == jar.Lines.Count - 1) LiftJar();
            if (Current == Beat.First && UIOverlayGate.IsTopOwner(overlay, this))
            {
                firstElapsed += Time.deltaTime;
                if (firstElapsed >= 2.25f)
                {
                    bool hold = holdSeat && holdSeat.action != null ? holdSeat.action.IsPressed() :
                        (Keyboard.current?.eKey.isPressed ?? false) || (Mouse.current?.leftButton.isPressed ?? false)
                        || (Gamepad.current?.buttonSouth.isPressed ?? false);
                    ChooseFirst(hold);
                }
            }
            if (Current == Beat.Running) AdvanceRun(Time.deltaTime);
        }

        public void AdvanceRun(float seconds)
        {
            if (Current != Beat.Running || !Free || !actor || !secondSeat) return;
            var delta = actor.position - secondSeat.position;
            bool arrived = Mathf.Abs(delta.y) <= 1.6f && delta.x * delta.x + delta.z * delta.z <= seatRadius * seatRadius;
            bool didCount = Timer.Counted;
            Timer.Step(seconds, arrived, false);
            if (!didCount && Timer.Counted)
                dialogue.ShowTransientSubtitle(LocalizationService.GetText("ep24.count"),
                    LocalizationService.GetText("episode.ansin"), 2, true);
            if (!Timer.Fired) return;
            if (!state.RecordSwingPhoto(Timer.Result)) { Cancel(); return; }
            if (cameraClick && cameraClick.clip) cameraClick.Play();
            if (splash) splash.SetActive(!HeldSeat && Timer.Arrived);
            Exposed?.Invoke(Timer.Result);
            Speak(Beat.After, after);
        }

        private void Restore()
        {
            if (dialogue) dialogue.DialogueCompleted -= Spoken;
            UIOverlayGate.Release(overlay, this);
            if (summer) summer.SetActive(false);
            if (viewfinder) viewfinder.SetActive(false);
            if (splash) splash.SetActive(false);
            if (wasps) wasps.Stop();
            if (raised && jarProp) jarProp.localPosition = restPosition;
            if (raised && waterRenderer) waterRenderer.SetPropertyBlock(originalWater);
            raised = false;
            actor = null;
            expected = null;
        }

        public void Cancel()
        {
            Restore();
            Current = state != null && state.swingPhotoRecorded ? Beat.Done : Beat.Idle;
        }

        private void OnDisable() => Cancel();
    }
}
