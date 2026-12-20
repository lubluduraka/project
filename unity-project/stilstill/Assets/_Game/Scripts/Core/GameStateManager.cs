using System;
using System.Collections.Generic;
using MistAndEcho.Evidence;

namespace MistAndEcho.Core
{
    public static class SwingPhotoStates
    {
        public const string Together = "Together", Late = "Late", Missed = "Missed";
        public static bool IsValid(string value) => value is Together or Late or Missed;
    }

    public static class PrologueStages
    {
        public const string ShipwreckDone = "shipwreck_done", CabinAwake = "cabin_awake",
            RoundStarted = "round_started", CrateFound = "crate_found", LanternsLit = "lanterns_lit",
            BoatReplied = "boat_replied", SupperDone = "supper_done", NightComplete = "night_complete",
            MorningKeyGiven = "morning_key_given";
    }

    public static class StoryFactIds
    {
        public const string KnockMarks = "shore.knocked";
        public const string Rescued = "shore.rescued", CabinAwake = "shore.cabin_awake",
            LetterPart1 = "shore.letter_part1", RoundStarted = "shore.round_started",
            CrateFound = "shore.crate_found", FlounderPhoto = "shore.flounder_photo",
            LanternsLit = "shore.lanterns_lit", BoatReplied = "shore.boat_replied",
            SupperDone = "shore.supper_done", NightWindows = "shore.night_windows",
            MorningKeyGiven = "shore.morning_key_given", TitleShown = "shore.title_shown",
            ShoreGateOpened = "shore.gate_opened", ShoreGate = "Zone_01_Shore.gate";

        public const string FieldCall = "field.call_done", SwingVisited = "gardens.swing_visited",
            SwingJar = "memory.swing";

        public const string HouseWitness = "Zone_02_House.witness", CellarDrained = "house.cellar_drained",
            AtticExperiment = "house.attic_experiment", AddressKnown = "house.address_known",
            HouseBox = "Zone_02_House.box", HouseGate = "Zone_02_House.gate";

        public const string Ledger = "station.ledger", TideDrained = "station.tide_drained",
            Ebb = "station.ebb", TowerWitness = "Zone_03_Tower.witness", TowerBox = "Zone_03_Tower.box",
            Thursday = "tower.thursday_remembered", Truth = "truth", TicketInspected = "ticket.inspected";

        public const string ConfirmedA = "ending.a.confirmed", ConfirmedB = "ending.b.confirmed",
            KeyReturnedA = "ending.a.key_returned", KeyReturnedB = "ending.b.key_returned",
            CompletedA = "ending.a.completed", CompletedB = "ending.b.completed";
    }

    // One snapshot per run. A collected fragment stays collected when it leaves the pocket.
    [Serializable]
    public sealed class GameStateManager
    {
        public const int CurrentSchemaVersion = 2;
        public const string ShoreKey = "Key_ShoreGate";
        public const string EndingA = "EndingA", EndingB = "EndingB";

        public int schemaVersion = CurrentSchemaVersion;
        public string currentScene;
        public string questStepId;
        public List<string> itemIds = new();
        public List<string> collectedIds = new();
        public List<string> solvedIds = new();

        // Continue/respawn contract for the episode owners:
        // - Rescued resumes after the wreck. The evening stage restores the round, never the morning key.
        // - Garden entry is separate from the street until garden.wicket. Respawn only moves the player.
        // - Ebb keeps the pier open even without the ledger. Truth resumes before a manual ticket inspection.
        // - An acknowledged A/B stays on that branch. Only the final title ends Continue.
        public string prologueStage = string.Empty;
        public string swingPhotoState = SwingPhotoStates.Missed;
        // A new run before the shutter and an explicit skip have the same display image.
        public bool swingPhotoRecorded;
        public bool swingJarMemory;
        public string endingChoice = string.Empty;
        public bool epilogueCompleted;

        [field: NonSerialized] public event Action ProgressChanged;

        public bool Solved(string id) => solvedIds.Contains(id);
        public bool CanInspectTicket => Solved(StoryFactIds.Truth) && !Solved(StoryFactIds.TicketInspected);
        public bool CanRevealTicket => Solved(StoryFactIds.Truth) && Solved(StoryFactIds.TicketInspected);
        public bool ShoreKeyReturned => Solved(StoryFactIds.KeyReturnedA) || Solved(StoryFactIds.KeyReturnedB);

        // Called at the second shutter or on a confirmed skip, never on approach or first take.
        public bool RecordSwingPhoto(string result)
        {
            if (swingPhotoRecorded || swingPhotoState != SwingPhotoStates.Missed ||
                !SwingPhotoStates.IsValid(result)) return false;
            swingPhotoState = result;
            swingPhotoRecorded = true;
            ProgressChanged?.Invoke();
            return true;
        }

        public bool Solve(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || Solved(id)) return false;
            switch (id)
            {
                case StoryFactIds.Rescued: prologueStage = PrologueStages.ShipwreckDone; break;
                case StoryFactIds.CabinAwake: prologueStage = PrologueStages.CabinAwake; break;
                case StoryFactIds.RoundStarted: prologueStage = PrologueStages.RoundStarted; break;
                case StoryFactIds.CrateFound: prologueStage = PrologueStages.CrateFound; break;
                case StoryFactIds.LanternsLit: prologueStage = PrologueStages.LanternsLit; break;
                case StoryFactIds.BoatReplied: prologueStage = PrologueStages.BoatReplied; break;
                case StoryFactIds.SupperDone: prologueStage = PrologueStages.SupperDone; break;
                case StoryFactIds.NightWindows: prologueStage = PrologueStages.NightComplete; break;
                case StoryFactIds.MorningKeyGiven: prologueStage = PrologueStages.MorningKeyGiven; break;
                case StoryFactIds.SwingJar:
                    swingJarMemory = true;
                    break;
                case StoryFactIds.TicketInspected:
                    if (!CanInspectTicket) return false;
                    break;
                case StoryFactIds.ConfirmedA:
                case StoryFactIds.ConfirmedB:
                    if (!CanRevealTicket || !string.IsNullOrEmpty(endingChoice)) return false;
                    endingChoice = id == StoryFactIds.ConfirmedA ? EndingA : EndingB;
                    break;
                case StoryFactIds.KeyReturnedA:
                case StoryFactIds.KeyReturnedB:
                    if (ShoreKeyReturned || endingChoice != (id == StoryFactIds.KeyReturnedA ? EndingA : EndingB))
                        return false;
                    itemIds.Remove(ShoreKey);
                    break;
                case StoryFactIds.CompletedA:
                case StoryFactIds.CompletedB:
                    if (epilogueCompleted || endingChoice != (id == StoryFactIds.CompletedA ? EndingA : EndingB))
                        return false;
                    epilogueCompleted = true;
                    break;
            }
            solvedIds.Add(id);
            ProgressChanged?.Invoke();
            return true;
        }

        public void Capture(EvidenceInventory inventory)
        {
            itemIds = inventory.ExportIds();
            if (ShoreKeyReturned) itemIds.Remove(ShoreKey);
            foreach (var item in inventory.catalog)
            {
                if (item && (inventory.HasItem(item) || inventory.HasItem(item.combinedResult)) &&
                    !collectedIds.Contains(item.itemId))
                    collectedIds.Add(item.itemId);
            }
        }

        // The slot is upgraded in memory only. A menu preview must never rewrite a user's file.
        public static void MigrateLegacyState(GameStateManager state)
        {
            if (state.schemaVersion >= CurrentSchemaVersion) return;
            state.itemIds ??= new();
            state.collectedIds ??= new();
            state.solvedIds ??= new();
            if (string.IsNullOrEmpty(state.swingPhotoState)) state.swingPhotoState = SwingPhotoStates.Missed;

            bool pastGate = state.currentScene is SceneLoader.House or SceneLoader.Tower ||
                            state.Solved(StoryFactIds.ShoreGate) || state.Solved(StoryFactIds.ShoreGateOpened);
            bool hadKey = pastGate || state.itemIds.Contains(ShoreKey) ||
                          state.collectedIds.Contains(ShoreKey) || state.Solved(StoryFactIds.MorningKeyGiven);
            if (hadKey)
            {
                if (!state.ShoreKeyReturned && !state.itemIds.Contains(ShoreKey)) state.itemIds.Add(ShoreKey);
                if (!state.collectedIds.Contains(ShoreKey)) state.collectedIds.Add(ShoreKey);
                state.Solve(StoryFactIds.MorningKeyGiven);
                state.prologueStage = PrologueStages.MorningKeyGiven;
            }
            else if (state.currentScene == SceneLoader.Shore && (state.itemIds.Count > 0 ||
                     state.collectedIds.Count > 0 || state.solvedIds.Count > 0 || !string.IsNullOrEmpty(state.questStepId)))
            {
                // Skip the wreck, but leave the key and the existing shore route available.
                if (string.IsNullOrEmpty(state.prologueStage))
                {
                    state.Solve(StoryFactIds.Rescued);
                    state.prologueStage = PrologueStages.ShipwreckDone;
                }
            }
            if (pastGate)
            {
                state.Solve(StoryFactIds.ShoreGate);
                state.Solve(StoryFactIds.ShoreGateOpened);
            }
            if (state.currentScene == SceneLoader.Tower &&
                (state.Solved(StoryFactIds.Truth) || state.itemIds.Contains("BurnedLetter_Combined")))
            {
                // The old flow could bypass the keeper, but both facts require the open cache.
                state.Solve(StoryFactIds.TowerBox);
                if (!state.collectedIds.Contains("BurnedLetter_Part2")) state.collectedIds.Add("BurnedLetter_Part2");
            }
            // Legacy builds only had a final outcome, no playable epilogue checkpoint.
            if (state.Solved(StoryFactIds.CompletedA)) state.endingChoice = EndingA;
            if (state.Solved(StoryFactIds.CompletedB)) state.endingChoice = EndingB;
            if (!string.IsNullOrEmpty(state.endingChoice)) state.epilogueCompleted = true;
            state.schemaVersion = CurrentSchemaVersion;
        }
    }
}
