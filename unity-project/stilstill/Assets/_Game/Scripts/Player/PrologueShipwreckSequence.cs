using System;
using MistAndEcho.Core;
using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using MistAndEcho.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MistAndEcho.Shore
{
    /// <summary>Opt-in only. The owner of the run decides whether this is a restore and owns the checkpoint.</summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(100)]
    public sealed class PrologueShipwreckSequence : MonoBehaviour
    {
        public const string Rescued = "shore.rescued";
        public enum Beat
        {
            Dormant, Cabin, Shingle, Lift, Approach, Call, Crawl, Hull,
            Knocks, Listen, Reply, Around, Found, Name, Finished
        }

        [SerializeField] private ShipwreckStage stage;
        [SerializeField] private BoolEventChannelSO overlay;

        public Beat Current { get; private set; }
        public float Elapsed { get; private set; }
        public int Knocks { get; private set; }
        public bool Called { get; private set; }
        public bool Answered { get; private set; }
        public event Action RescuedInMemory;

        private GameStateManager state;
        private ThirdPersonMover player;
        private float shoreTime, head, crawl, glance;
        private string caption, prompt;
        private bool active;

        // No Start/sceneLoaded hook. A loaded slot can have no solved IDs, so require provenance too.
        public bool TryBegin(GameStateManager run, bool restored, ThirdPersonMover mover = null)
        {
            if (Current != Beat.Dormant || restored || run == null || run.solvedIds?.Count != 0 ||
                run.itemIds?.Count != 0 || run.collectedIds?.Count != 0 || !isActiveAndEnabled ||
                (mover && mover.IsSequenceLocked) || UIOverlayGate.IsLocked(overlay))
                return false;

            state = run;
            player = mover;
            if (player)
            {
                player.ResetVelocity();
                player.SetSequenceLocked(true);
            }

            active = true;
            LocalizationService.LanguageChanged += Localize;
            stage.Open();
            Enter(Beat.Cabin);
            Present();
            return true;
        }

        private void OnDisable() => Close();

        private void Close()
        {
            if (!active) return;
            active = false;
            LocalizationService.LanguageChanged -= Localize;
            if (player) player.SetSequenceLocked(false);
            if (stage) stage.Close();
        }

        private void Enter(Beat beat)
        {
            Current = beat;
            Elapsed = 0;
            switch (beat)
            {
                case Beat.Shingle: stage.Land(); break;
                case Beat.Call: Called = true; break;
                case Beat.Knocks: Knock(); break;
                case Beat.Around: stage.BeginRescue(); break;
                case Beat.Found:
                    if (Answered)
                    {
                        Knock();
                        stage.BeginRescue();
                    }
                    break;
                case Beat.Finished:
                    state.Solve(Rescued);
                    Close();
                    RescuedInMemory?.Invoke();
                    break;
            }
        }

        private void Knock()
        {
            ++Knocks;
            stage.Knock();
        }

        private void Update()
        {
            if (!active) return;
            bool paused = Time.timeScale == 0 || Time.deltaTime <= 0 || UIOverlayGate.IsLocked(overlay) ||
                          UIOverlayGate.GetLastReleaseFrame(overlay) == Time.frameCount;
            stage.PauseSound(paused);
            if (paused) return;

            float dt = Time.deltaTime;
            Elapsed += dt;
            if (Current != Beat.Cabin) shoreTime += dt;
            var keys = Keyboard.current;
#if UNITY_EDITOR
            if (keys != null && keys.f12Key.wasPressedThisFrame)
            {
                // Stop at the next player-controlled beat, never choose a reply or knock.
                switch (Current)
                {
                    case Beat.Cabin: Enter(Beat.Shingle); Elapsed = 3; break;
                    case Beat.Lift: head = 1; Enter(Beat.Approach); break;
                    case Beat.Call: Enter(Beat.Approach); break;
                    case Beat.Crawl: crawl = 1; Enter(Beat.Hull); break;
                    case Beat.Knocks: case Beat.Listen:
                        if (Knocks > 0) { Enter(Beat.Reply); Elapsed = 3; }
                        else Enter(Beat.Finished);
                        break;
                    case Beat.Reply when Knocks == 0:
                    case Beat.Around: case Beat.Found: case Beat.Name: Enter(Beat.Finished); break;
                }
                if (active) Present();
                return;
            }
#endif
            bool forward = keys != null && keys.wKey.isPressed;
            bool lift = forward || (keys != null && keys.spaceKey.wasPressedThisFrame) ||
                        (Mouse.current != null && Mouse.current.delta.ReadValue().y > 2);
            bool call = keys != null && keys.rKey.wasPressedThisFrame;
            bool tap = keys != null && keys.eKey.wasPressedThisFrame;
            switch (Current)
            {
                case Beat.Cabin:
                    if (Elapsed >= 52) Enter(Beat.Shingle);
                    break;
                case Beat.Shingle:
                    if (Elapsed >= 3 && lift) Enter(Beat.Lift);
                    else if (Elapsed >= 24) Enter(Beat.Listen);
                    break;
                case Beat.Lift:
                    head = Ease(Elapsed / 3);
                    if (Elapsed >= 3) Enter(Beat.Approach);
                    break;
                case Beat.Approach:
                    if (call && !Called) Enter(Beat.Call);
                    else if (forward) Enter(Beat.Crawl);
                    else if (Elapsed >= 13) Enter(Beat.Listen);
                    break;
                case Beat.Call:
                    if (Elapsed >= 5) Enter(Beat.Approach);
                    break;
                case Beat.Crawl:
                    crawl = Ease(Elapsed / 4);
                    if (Elapsed >= 4) Enter(Beat.Hull);
                    break;
                case Beat.Hull:
                    if (tap) Enter(Beat.Knocks);
                    else if (Elapsed >= 13) Enter(Beat.Listen);
                    break;
                case Beat.Knocks:
                    if (Knocks < 3 && Elapsed >= Knocks * .66f) Knock();
                    if (Elapsed >= 9) Enter(Beat.Listen);
                    break;
                case Beat.Listen:
                    // Eight complete seconds of surf AFTER the question and the breath. Do not buffer E.
                    glance = Mathf.MoveTowards(glance, lift ? 1 : 0, dt * 1.6f);
                    if (Elapsed >= 8) Enter(Beat.Reply);
                    break;
                case Beat.Reply:
                    glance = Mathf.MoveTowards(glance, 0, dt);
                    if (Knocks > 0 && Elapsed >= 3 && tap)
                    {
                        Answered = true;
                        Enter(Beat.Found);
                    }
                    else if (Elapsed >= (Knocks == 0 ? 3.5f : 15)) Enter(Beat.Around);
                    break;
                case Beat.Around:
                    head = Mathf.Max(head, Ease(Elapsed / 4));
                    if (Elapsed >= 10) Enter(Beat.Found);
                    break;
                case Beat.Found:
                    if (Elapsed >= 10) Enter(Beat.Name);
                    break;
                case Beat.Name:
                    if (Elapsed >= 12) Enter(Beat.Finished);
                    break;
            }
            if (active) Present();
        }

        private static float Ease(float t) => Mathf.SmoothStep(0, 1, t);

        private void Present()
        {
            if (Current == Beat.Cabin) stage.Cabin(Elapsed);
            else stage.Shingle(Current, Elapsed, shoreTime, head, crawl, glance, Called, Answered);

            string next = Line(Current, Elapsed);
            string hint = Current switch
            {
                Beat.Shingle when Elapsed >= 3 => "prompt.lift",
                Beat.Approach => "prompt.crawl",
                Beat.Hull => "prompt.knock",
                Beat.Reply when Knocks > 0 && Elapsed >= 3 => "prompt.reply",
                _ => null
            };

            if (caption == next && prompt == hint) return;
            bool newLine = caption != next;
            caption = next;
            prompt = hint;
            Localize(null);
            if (newLine && caption != null) stage.Cue(caption);
        }

        private void Localize(string _)
        {
            string Text(string key) => key == null ? "" : LocalizationService.GetText("prologue.wreck." + key);
            string hint = Text(prompt);
            if (Current == Beat.Approach && !Called) hint += "     " + Text("prompt.call");
            stage.Text(Text(caption), hint);
        }

        private string Line(Beat beat, float t) => beat switch
        {
            Beat.Cabin => t switch
            {
                < 3.2f => "cabin.apple",
                < 4.5f => "cabin.tap",
                >= 7 and < 10 => "cabin.0",
                >= 11 and < 15.5f => "cabin.1",
                >= 27 and < 29 => "cabin.crash",
                >= 29 and < 32 => "cabin.open",
                >= 32 and < 34.1f => "cabin.rescue",
                >= 34.1f and < 37 => "cabin.door_sfx",
                >= 40 and < 45 => "count",
                >= 46 and < 50 => "count.rye",
                _ => null
            },
            Beat.Shingle when t < 3 => "sfx.surf",
            Beat.Lift when t >= 1 => "sfx.steps_left",
            Beat.Approach when t < 2 && !Called => "sfx.steps_left",
            Beat.Call => t < 1.8f ? "sfx.croak" : "sfx.steps_past",
            Beat.Knocks when t < 2 => "sfx.knock",
            Beat.Knocks when t < 4 => "sfx.stop",
            Beat.Knocks when t < 7 => "fisherman.hey",
            Beat.Knocks => "sfx.breath",
            Beat.Reply when t < 3 => "fisherman.wait",
            Beat.Around when t < 6 => "sfx.steps_around",
            Beat.Found when Answered && t < 1 => "sfx.reply",
            Beat.Found when Answered && t < 5 => "fisherman.found_knock",
            Beat.Found when !Answered && t < 7 => "fisherman.found_idle",
            Beat.Name when t < 5 => "fisherman.name",
            Beat.Name when t >= 6 && t < 9 => "rye.name",
            _ => null
        };
    }
}
