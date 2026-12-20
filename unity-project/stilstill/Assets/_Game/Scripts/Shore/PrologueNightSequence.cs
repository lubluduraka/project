using System;
using MistAndEcho.Core;
using MistAndEcho.Narrative;
using UnityEngine;

namespace MistAndEcho.Shore
{
    // One sequence, two viewpoints. The actor/animation owner supplies the set and audio.
    public sealed class PrologueNightSequence : MonoBehaviour
    {
        public enum Beat { Idle, Windows, Wave, Road, Chair, Dream, Shutter, Glass, Flame, Awake, Complete }
        public DialogueManager dialogue;
        public BoolEventChannelSO overlay;
        public DialogueSequenceSO windows, road, tripod;
        public GameObject curtains, distantGlint, summer, fire;
        public GameObject[] threeLanterns = new GameObject[3];
        public Transform chair, underFoot;
        public AudioSource effects;
        public AudioClip shutter, glass;
        public event Action<Beat> BeatChanged;
        public event Action MorningRequested;
        public Beat Current { get; private set; }
        public bool FromBed { get; private set; }
        public bool Glint { get; private set; }
        private GameStateManager run;
        private DialogueSequenceSO expected;
        private float clock, cycle;
        private Vector3 chairStart;

        public bool TryBegin(GameStateManager progress, bool fromBed)
        {
            if (!isActiveAndEnabled || run != null || progress == null || !progress.Solved(StoryFactIds.SupperDone)
                || progress.Solved(StoryFactIds.NightWindows) || progress.Solved(StoryFactIds.MorningKeyGiven)
                || !dialogue || !dialogue.isActiveAndEnabled || dialogue.IsDialogueActive || !overlay
                || UIOverlayGate.IsLocked(overlay) || !Ready(windows) || !Ready(road) || !Ready(tripod)
                || windows == road || windows == tripod || road == tripod) return false;
            run = progress;
            FromBed = fromBed;
            cycle = 0;
            if (chair) chairStart = chair.position;
            if (curtains) curtains.SetActive(!fromBed);
            foreach (var lamp in threeLanterns) if (lamp) lamp.SetActive(true);
            if (summer) summer.SetActive(false);
            if (fire) fire.SetActive(false);
            LightWindow(true);
            dialogue.DialogueCompleted += Spoken;
            return Speak(Beat.Windows, windows);
        }

        private static bool Ready(DialogueSequenceSO s) => s && s.HasLines && s.LockPlayerMovement && !s.AllowSkip;

        private void Enter(Beat beat)
        {
            Current = beat;
            clock = 0;
            BeatChanged?.Invoke(beat);
        }

        private bool Speak(Beat beat, DialogueSequenceSO script)
        {
            expected = script;
            Enter(beat);
            if (!dialogue.StartDialogue(script)) { Cancel(); return false; }
            UIOverlayGate.Release(overlay, this);
            return true;
        }

        private void LightWindow(bool visible)
        {
            Glint = visible;
            if (distantGlint) distantGlint.SetActive(visible);
        }

        private void Spoken(DialogueSequenceSO script)
        {
            if (run == null || script != expected) return;
            expected = null;
            if (!UIOverlayGate.Acquire(overlay, this)) { Cancel(); return; }
            if (script == windows)
            {
                LightWindow(false);
                Enter(Beat.Wave);
            }
            else if (script == road) Enter(Beat.Chair);
            else
            {
                if (effects && shutter) effects.PlayOneShot(shutter);
                Enter(Beat.Shutter);
            }
        }

        private void Update() => Tick(Time.deltaTime);

        public void Tick(float dt)
        {
            if (run == null || dt <= 0 || !float.IsFinite(dt) || Time.timeScale <= 0) return;
            if (!dialogue || !dialogue.isActiveAndEnabled || (expected && dialogue.CurrentSequence != expected))
            { Cancel(); return; }
            if (!UIOverlayGate.IsTopOwner(overlay, expected ? (object)dialogue : this)) return;
            clock += dt;
            if (Current == Beat.Windows || Current == Beat.Road)
            {
                cycle = (cycle + dt) % 4.25f;
                LightWindow(cycle < 1.75f);
            }
            switch (Current)
            {
                case Beat.Wave:
                    LightWindow(clock >= .52f);
                    if (clock >= 1.2f) { cycle = 0; Speak(Beat.Road, road); }
                    break;
                case Beat.Chair:
                    if (chair && underFoot) chair.position = Vector3.Lerp(chairStart, underFoot.position,
                        Mathf.SmoothStep(0f, 1f, clock / 1.4f));
                    if (clock < 1.6f) break;
                    LightWindow(false);
                    if (summer) summer.SetActive(true);
                    Speak(Beat.Dream, tripod);
                    break;
                case Beat.Shutter:
                    if (clock < .12f) break;
                    if (effects && glass) effects.PlayOneShot(glass);
                    Enter(Beat.Glass);
                    break;
                case Beat.Glass:
                    if (clock < .18f) break;
                    if (summer) summer.SetActive(false);
                    if (fire) fire.SetActive(true);
                    Enter(Beat.Flame);
                    break;
                case Beat.Flame:
                    if (clock < .62f) break;
                    if (fire) fire.SetActive(false);
                    Enter(Beat.Awake);
                    break;
                case Beat.Awake:
                    if (clock < .65f) break;
                    var progress = run;
                    Detach();
                    progress.prologueStage = PrologueStages.NightComplete;
                    if (progress.Solve(StoryFactIds.NightWindows))
                    {
                        Enter(Beat.Complete);
                        MorningRequested?.Invoke();
                    }
                    break;
            }
        }

        private void Detach()
        {
            if (dialogue) dialogue.DialogueCompleted -= Spoken;
            UIOverlayGate.Release(overlay, this);
            expected = null;
            run = null;
        }

        private void OnDisable() => Cancel();

        private void Cancel()
        {
            if (run == null) return;
            Detach();
            LightWindow(false);
            if (fire) fire.SetActive(false);
            if (summer) summer.SetActive(false);
            if (chair) chair.position = chairStart;
            Current = Beat.Idle;
        }
    }
}
