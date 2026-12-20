using System;
using MistAndEcho.Core;
using MistAndEcho.Evidence;
using MistAndEcho.Narrative;
using MistAndEcho.Player;
using UnityEngine;

namespace MistAndEcho.Shore
{
    public enum CabinObject { Map, Glasses, Radio, Letter, Lighter, Saucer }
    public enum CabinPhase { Morning, Noon, Rain, Conversation, Choice, Sitting, Walking, Inspecting }

    public sealed class CabinSequence : MonoBehaviour
    {
        static readonly string[] Opening = { "warn", "water", "where", "bed", "ship", "bow", "swallow", "who" };
        static readonly string[] Alone = { "alone", "we", "sorry", "boot", "shelf", "leg" };
        static readonly string[] Waiting = { "waiting", "family", "pocket", "dry", "shelf", "leg" };

        public CabinPhase Phase { get; private set; }
        public CabinObject Focus { get; private set; }
        public float Elapsed { get; private set; }
        public bool EveningReady => state.Solved(StoryFactIds.LetterPart1);
        public string Line => Phase switch
        {
            CabinPhase.Morning => "morning",
            CabinPhase.Rain => "rain",
            CabinPhase.Conversation or CabinPhase.Inspecting => lines[index],
            CabinPhase.Choice => "who",
            _ => null
        };

        GameStateManager state;
        EvidenceInventory pocket;
        EvidenceItemSO letter;
        ThirdPersonMover mover;
        string[] lines;
        int index;
        bool started;

        // The owner imports the pocket first. QuestManager observes ProgressChanged in the shared scene.
        public void Begin(GameStateManager progress, EvidenceInventory inventory, EvidenceItemSO first,
            ThirdPersonMover player)
        {
            if (started || !progress.Solved(StoryFactIds.Rescued) ||
                progress.prologueStage is not (PrologueStages.ShipwreckDone or PrologueStages.CabinAwake))
                throw new InvalidOperationException("Expected a rescued player before the evening round.");
            if (!first || first.itemId != "BurnedLetter_Part1" || inventory.HasItem("BurnedLetter_Part2"))
                throw new InvalidOperationException("Invalid cabin evidence.");
            state = progress;
            pocket = inventory;
            letter = first;
            mover = player;
            started = true;
            Enter(state.Solved(StoryFactIds.CabinAwake) || EveningReady ? CabinPhase.Walking : CabinPhase.Morning);
        }

        void OnDisable()
        {
            if (!started) return;
            started = false;
            if (mover) mover.SetSequenceLocked(false);
        }

        void Enter(CabinPhase phase)
        {
            Phase = phase;
            Elapsed = 0;
            mover.SetSequenceLocked(phase != CabinPhase.Walking);
        }

        void Say(CabinPhase phase, params string[] script)
        {
            lines = script;
            index = 0;
            Enter(phase);
        }

        void Update() => Tick(Time.deltaTime);

        public void Tick(float seconds)
        {
            if (!started) return;
            Elapsed += seconds;
            switch (Phase)
            {
                case CabinPhase.Morning when Elapsed >= 4: Enter(CabinPhase.Noon); break;
                case CabinPhase.Noon when Elapsed >= 4: Enter(CabinPhase.Rain); break;
                case CabinPhase.Rain when Elapsed >= 4: Say(CabinPhase.Conversation, Opening); break;
                case CabinPhase.Sitting when Elapsed >= 2:
                    Enter(CabinPhase.Walking);
                    state.Solve(StoryFactIds.CabinAwake);
                    break;
            }
        }

#if UNITY_EDITOR
        internal void SkipConversation()
        {
            if (!started) return;
            if (Phase is CabinPhase.Morning or CabinPhase.Noon or CabinPhase.Rain ||
                (Phase == CabinPhase.Conversation && lines == Opening))
                Enter(CabinPhase.Choice);
            else if (Phase is CabinPhase.Conversation or CabinPhase.Sitting)
            {
                Enter(CabinPhase.Sitting);
                Tick(2);
            }
        }
#endif

        public void Choose(bool waiting)
        {
            if (Phase == CabinPhase.Choice) Say(CabinPhase.Conversation, waiting ? Waiting : Alone);
        }

        public void Advance()
        {
            if (Phase is not (CabinPhase.Conversation or CabinPhase.Inspecting)) return;
            if (Line == "soot")
            {
                TurnPage();
                return;
            }
            // Animation beats are relative to the current line, even within one conversation.
            Elapsed = 0;
            if (++index < lines.Length) return;
            if (Phase == CabinPhase.Inspecting) Enter(CabinPhase.Walking);
            else Enter(lines == Opening ? CabinPhase.Choice : CabinPhase.Sitting);
        }

        public void Inspect(CabinObject target)
        {
            if (!started || Phase != CabinPhase.Walking) return;
            Focus = target;
            const CabinPhase inspect = CabinPhase.Inspecting;
            switch (target)
            {
                case CabinObject.Map: Say(inspect, "coast", "whale", "whales", "wall"); break;
                case CabinObject.Glasses: Say(inspect, "april", "near", "yours", "cards"); break;
                case CabinObject.Radio: Say(inspect, "dial", "signal", "gone", "home"); break;
                case CabinObject.Lighter: Say(inspect, "wet"); break;
                case CabinObject.Saucer:
                    if (EveningReady) Say(inspect, "full", "under", "button", "luck");
                    else Say(inspect, "button");
                    break;
                case CabinObject.Letter: Say(inspect, "soot"); break;
            }
        }

        public void CloseInspection()
        {
            if (Phase == CabinPhase.Inspecting) Enter(CabinPhase.Walking);
        }

        void TurnPage()
        {
            if (!started) return;
            if (!EveningReady)
            {
                if (!pocket.HasItem(letter.itemId) && !state.collectedIds.Contains(letter.itemId) &&
                    !pocket.HasItem("BurnedLetter_Combined"))
                    pocket.AddItem(letter);
                state.Capture(pocket);
                state.Solve(StoryFactIds.LetterPart1);
                Say(CabinPhase.Inspecting, "back", "piece", "change");
            }
            else Say(CabinPhase.Inspecting, "back");
        }
    }
}
