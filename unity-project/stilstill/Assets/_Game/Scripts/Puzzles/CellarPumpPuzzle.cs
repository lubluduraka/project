using System;
using MistAndEcho.Core;
using MistAndEcho.Evidence;
using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using UnityEngine;

namespace MistAndEcho.Puzzles
{
    // One room, five handles. None of these actions lock movement or disable the return stair.
    public sealed class CellarPumpPuzzle : MonoBehaviour
    {
        public enum ActionId { Inflow, Handle, Envelope, Proof, Marks }
        public const string Closed = "house.cellar_inflow_closed", Steps = "house.cellar_steps_heard";
        public const string First = "Photo_Ashwick_A", Full = "Photo_Ashwick_Full";
        public DialogueManager dialogue;
        public BoolEventChannelSO overlay;
        public EvidenceItemSO left;
        public Transform water, lever;
        public GameObject fish, envelope, proof;
        public ParticleSystem dust, ash;
        public AudioSource shortKnock, longKnock, squeak, gurgle;
        public float stepHeight = .135f;
        public int Level { get; private set; }
        public event Action<string> Cue;
        public bool InRoom { get; set; }
        public bool InflowClosed => state != null && (state.Solved(Closed) || Level < 6);
        public bool TookPhoto => items && (items.HasItem(First) || items.HasItem(Full) ||
            state.collectedIds.Contains(First) || state.collectedIds.Contains(Full));
        private GameStateManager state;
        private EvidenceInventory items;
        private Vector3 high;
        private Quaternion rest;
        private bool cached;
        private float stroke, angle, clock;
        private int sound;
        private bool stayed, repeatBoard;

        public static int SavedWater(GameStateManager s) => s.Solved(StoryFactIds.CellarDrained) ? 1 :
            s.Solved(Steps) ? 3 : 6;

        public void Bind(GameStateManager progress, EvidenceInventory inventory, DialogueManager manager, BoolEventChannelSO channel)
        {
            state = progress; items = inventory; dialogue = manager; overlay = channel;
            if (!cached)
            {
                if (water) high = water.localPosition;
                if (lever) rest = lever.localRotation;
                cached = true;
            }
            sound = 0; stroke = clock = 0; InRoom = false;
            Level = state != null ? SavedWater(state) : 6;
            Refresh();
        }

        private bool Ready => state != null && items && overlay && isActiveAndEnabled && Time.timeScale > 0
            && !UIOverlayGate.IsLocked(overlay);
        public bool Can(ActionId part) => Ready && part switch
        {
            ActionId.Inflow => !InflowClosed,
            ActionId.Handle => stroke <= 0,
            ActionId.Envelope => Level == 1 && !TookPhoto && left && left.itemId == First,
            ActionId.Proof => Level == 1 && TookPhoto,
            ActionId.Marks => true,
            _ => false
        };

        public string Prompt(ActionId part)
        {
            string key = part == ActionId.Handle && Level == 3 ? "Short" : part.ToString();
            return LocalizationService.GetText("ep45." + key);
        }

        private void Say(string key)
        {
            Cue?.Invoke(key);
            if (dialogue) dialogue.ShowTransientSubtitle(LocalizationService.GetText("ep45."+key),"",2.5f);
        }

        public bool Use(ActionId part)
        {
            if (!Can(part)) return false;
            switch (part)
            {
                case ActionId.Inflow:
                    state.Solve(Closed);
                    Refresh();
                    return true;
                case ActionId.Handle:
                    if (Level == 1) { Say("dry"); return true; }
                    stroke = .55f;
                    angle = Level == 6 ? 56 : 31;
                    if (!InflowClosed)
                    {
                        Sound(gurgle); Say("flood");
                        return true;
                    }
                    Sound(squeak);
                    if (Level == 6)
                    {
                        Level = 3;
                        clock = 0; sound = 1; stayed = InRoom;
                        repeatBoard = state.Solved(StoryFactIds.AtticExperiment);
                        state.Solve(Steps);
                        Sound(shortKnock);
                        if (dust) dust.Play();
                        Say("steps");
                    }
                    else { Level = 1; state.Solve(StoryFactIds.CellarDrained); }
                    Refresh();
                    return true;
                case ActionId.Envelope:
                    if (!items.AddItem(left)) return false;
                    state.Capture(items);
                    Refresh();
                    Say("back");
                    return true;
                case ActionId.Proof: Say("mustache"); return true;
                case ActionId.Marks: Say("boots"); return true;
                default: return false;
            }
        }

        private static void Sound(AudioSource source) { if (source && source.clip) source.PlayOneShot(source.clip); }

        private void Refresh()
        {
            if (fish) fish.SetActive(!InflowClosed);
            if (envelope) envelope.SetActive(Level == 1 && !TookPhoto);
            if (proof) proof.SetActive(Level == 1 && TookPhoto);
            float wave = Mathf.Sin(Mathf.PI * stroke / .55f);
            if (water) water.localPosition = high - Vector3.up * ((6-Level)*stepHeight + (!InflowClosed ? .09f*wave : 0));
            if (lever) lever.localRotation = rest * Quaternion.Euler(0,0,-wave*angle);
        }

        public void Advance(float dt)
        {
            if (!Ready || dt <= 0) return;
            if (stroke > 0)
            {
                stroke = Mathf.Max(0,stroke-dt);
                Refresh();
            }
            if (sound == 0) return;
            clock += dt;
            stayed &= InRoom;
            if (sound == 1 && clock >= .22f) { Sound(shortKnock); sound++; }
            if (sound == 2 && clock >= .5f) { Sound(longKnock); sound++; }
            if (sound == 3 && clock >= 1.15f)
            {
                if (repeatBoard && stayed) Say("again");
                sound++;
            }
            if (sound == 4 && clock >= 2.67f)
            {
                if (stayed) { if (ash) ash.Play(); Say("ash"); }
                sound = 0;
            }
        }

        private void Update() => Advance(Time.deltaTime);
        private void OnTriggerEnter(Collider other) { if (other.GetComponentInParent<CharacterController>()) InRoom = true; }
        private void OnTriggerExit(Collider other) { if (other.GetComponentInParent<CharacterController>()) { InRoom = false; stayed = false; } }
    }
}
