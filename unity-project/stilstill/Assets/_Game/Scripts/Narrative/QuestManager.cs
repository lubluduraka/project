using System.Collections;
using System.Linq;
using MistAndEcho.Core;
using MistAndEcho.Evidence;
using MistAndEcho.Interaction;
using MistAndEcho.Player;
using MistAndEcho.Puzzles;
using MistAndEcho.Shore;
using UnityEngine;

namespace MistAndEcho.Narrative
{
    public sealed class QuestManager : MonoBehaviour
    {
        public BoolEventChannelSO overlay;
        [SerializeField] GameObject shipwreckPrefab;
        public QuestStepSO[] steps;
        public QuestObjectiveUI objectivePrefab;
        public EvidenceInventory pocket;
        public DialogueInteractable witness;
        public EvidencePickupInteractable[] pickups;
        public MemoryAnchor[] anchors;
        public MemoryAnchor keyAnchorPrefab;
        public CipherBoxPuzzle box;
        public EvidenceItemSO[] chapterItems;
        public EvidenceItemSO farewell;
        public KeyLockInteractable gate;
        public Collider exit;
        public DialogueSequenceSO confession;
        public DialogueManager dialogue;
        public MemoryAnchor flash;
        public Transform spawn;
        public GameStateManager State { get; private set; }
        public QuestStepSO ActiveStep { get; private set; }
        private QuestObjectiveUI objective;
        private ShoreGateDemo shore;
        private string zone;
        private CharacterController player;
        private bool dirty, remembering;
        private DialogueSequenceSO pendingWitness;
        private GardenPassage garden;
        private string WitnessId => zone + ".witness";
        private string BoxId => zone + ".box";
        private string GateId => zone + ".gate";

        public void Begin(GameStateManager previous, bool fromMenu = false)
        {
            zone = gameObject.scene.name;
            if (zone == SceneLoader.Shore)
            {
                if (PrologueRun.ShouldEnter(previous, fromMenu))
                {
                    State = previous ?? new GameStateManager();
                    gameObject.AddComponent<PrologueRun>().Begin(this,State,shipwreckPrefab);
                    return;
                }
                shore = GetComponent<ZoneTransitionTrigger>().gate;
                pocket = shore.player.GetComponent<EvidenceInventory>();
                witness = FindAnyObjectByType<DialogueInteractable>();
                pickups = FindObjectsByType<EvidencePickupInteractable>();
                var source = pickups.First(p => p.evidenceItem.itemId == GameStateManager.ShoreKey);
                var key = Instantiate(keyAnchorPrefab, source.transform.position, Quaternion.identity);
                key.anchorId = "shore.key";
                key.whisperKey = "echo.shore.key";
                anchors = FindObjectsByType<MemoryAnchor>()
                    .Where(anchor => anchor.mode == MemoryAnchorMode.Story).ToArray();
            }
            player = pocket.GetComponent<CharacterController>();
            objective = Instantiate(objectivePrefab);
            State = previous ?? new GameStateManager();
            if (previous == null)
            {
                foreach (var item in chapterItems) pocket.AddItem(item);
            }
            else
            {
                // One retired catalog entry must not throw away the rest of a late run.
                pocket.ImportIds(State.itemIds.Where(IsKnownItem));
            }
            if (shore && State.Solved(StoryFactIds.TitleShown))
            {
                // The old shore starts on the beach. Rejoin it on the road, clear of the wake trigger.
                shore.AfterPrologue = true;
                shore.spawn.position = new Vector3(0, .13f, 10.2f);
                shore.ReturnToShore();
                if (witness) witness.enabled = false;
            }
            if (witness)
            {
                witness.RestoreInteractionState(State.Solved(WitnessId));
                if (!dialogue) dialogue = FindAnyObjectByType<DialogueManager>();
            }
            if (dialogue)
            {
                dialogue.DialogueStarted += OnDialogueStarted;
                dialogue.DialogueCompleted += OnDialogueCompleted;
            }

            // The automatic shore whisper is independent of the current Q objective.
            if (shore)
            {
                foreach (var anchor in anchors)
                {
                    if (!anchor.triggerOnceOnEntry) continue;
                    anchor.EntryOnly = true;
                    anchor.SetAnchorActive(!State.Solved(anchor.anchorId));
                    anchor.EchoStarted += RecordEntry;
                }
            }
            // Carry the fisherman's key across zones. Only the small house key stays in the lock.
            // Continue at the garden entrance until the wicket opens. Older street saves stay there.
            if (zone == SceneLoader.House && spawn && !State.Solved(GardenPassage.Completed) &&
                (State.currentScene != zone || State.questStepId == GardenPassage.StepId) &&
                spawn.TryGetComponent(out garden))
            {
                SetStoryAnchor(null);
                garden.Enter(player, overlay, objective, FinishGarden);
            }
            State.currentScene = zone;
            State.Capture(pocket);
            UpdatePickups();

            if (shore && State.Solved(GateId))
                shore.Interact(new PlayerContext(player.gameObject, null, null));
            if (box)
            {
                if (State.Solved(BoxId))
                {
                    box.enabled = false;
                    box.lidPivot.localRotation *= Quaternion.Euler(-100, 0, 0);
                }
                else box.onSolved.AddListener(OnSolved);
            }
            if (gate && !State.Solved(GateId))
                gate.onUnlocked.AddListener(OnUnlocked);
            State.ProgressChanged += ProgressChanged;
            pocket.InventoryChanged += InventoryChanged;
            Refresh();
            if (zone == SceneLoader.Tower && State.Solved(BoxId) && !State.Solved(StoryFactIds.Truth))
                StartCoroutine(EnsureKeeperConversation());
        }

        private bool IsKnownItem(string id)
        {
            if (pocket.catalog.Any(item => item && item.itemId == id)) return true;
            Debug.LogWarning($"[QuestManager] Ignoring unknown evidence ID '{id}' in checkpoint.");
            return false;
        }

        private void FinishGarden()
        {
            State.Solve(GardenPassage.Completed);
            garden = null;
            Refresh();
        }

        // Scripted facts (a shutter, a handover, a ticket inspection) may have no pickup.
        // Save them through the same end-of-frame refresh as inventory changes.
        private void ProgressChanged()
        {
            dirty = true;
            if (State.ShoreKeyReturned && pocket.HasItem(GameStateManager.ShoreKey))
                pocket.RemoveItem(pocket.Items.First(item => item.itemId == GameStateManager.ShoreKey));
        }

        private void InventoryChanged()
        {
            dirty = true;
            if (shore && shore.HasKey && !State.ShoreKeyReturned)
                State.Solve(StoryFactIds.MorningKeyGiven);
        }

        private void OnDialogueStarted(DialogueSequenceSO sequence)
        {
            if (witness && witness.HasInteracted && !State.Solved(WitnessId) && !pendingWitness)
                pendingWitness = sequence;
        }

        private void OnDialogueCompleted(DialogueSequenceSO sequence)
        {
            if (sequence == pendingWitness)
            {
                pendingWitness = null;
                State.Solve(WitnessId);
            }
            if (remembering && sequence == confession)
                State.Solve(StoryFactIds.Truth);
        }

        private void UpdatePickups()
        {
            bool accessible = zone != SceneLoader.Tower || State.Solved(BoxId);
            foreach (var pickup in pickups)
                pickup.gameObject.SetActive(accessible && !State.collectedIds.Contains(pickup.evidenceItem.itemId));
        }

        private void OnSolved()
        {
            if (!State.Solve(BoxId)) return;
            if (farewell) pocket.AddItem(farewell);
            if (zone == SceneLoader.Tower)
            {
                UpdatePickups();
                StartCoroutine(EnsureKeeperConversation());
            }
            Refresh();
        }

        // An early 071 still requires the keeper's existing conversation. Wait for
        // the cipher panel to close before requesting it, including after Continue.
        private IEnumerator EnsureKeeperConversation()
        {
            if (!witness || State.Solved(WitnessId)) yield break;
            yield return null;
            while (UIOverlayGate.IsLocked(overlay)) yield return null;
            if (!witness.HasInteracted && !State.Solved(WitnessId))
                witness.Interact(new PlayerContext(player.gameObject, null, null));
        }

        private void OnUnlocked()
        {
            State.Solve(GateId);
            Refresh();
        }

        private void LateUpdate()
        {
            if (State == null) return;
            if (shore && shore.Open && State.Solve(GateId))
                State.Solve(StoryFactIds.ShoreGateOpened);
            if (dirty) Refresh();
            if (spawn && player.transform.position.y < -6)
            {
                if (garden)
                {
                    garden.Respawn();
                    return;
                }
                player.enabled = false;
                player.transform.SetPositionAndRotation(spawn.position, spawn.rotation);
                player.enabled = true;
                Physics.SyncTransforms();
                if (player.TryGetComponent<ThirdPersonMover>(out var mover))
                    mover.ResetVelocity();
            }
        }

        private void Refresh()
        {
            dirty = false;
            State.Capture(pocket);
            if (garden)
            {
                ActiveStep = garden.Step;
                State.questStepId = GardenPassage.StepId;
                if (exit) exit.enabled = false;
                SaveSystem.Write(State);
                return;
            }
            // Derive the step from facts, so guessing a code never skips missing clues.
            var current = steps.First(s =>
                !(s.completedBy == WitnessId && ((shore && pocket.HasItem(GameStateManager.ShoreKey)) ||
                    (zone == SceneLoader.Tower && State.Solved(StoryFactIds.Truth)))) &&
                !State.Solved(s.completedBy) &&
                !State.collectedIds.Contains(s.completedBy));
            State.questStepId = current.stepId;
            if (current != ActiveStep)
            {
                ActiveStep = current;
                SetStoryAnchor(current.anchorId);
                objective.Show(current);
                if (current.completedBy == StoryFactIds.Truth && confession && pocket.HasItem("BurnedLetter_Combined"))
                    StartCoroutine(Realization());
            }
            bool canExit = current.stepId == "house.exit";
            if (gate && zone == SceneLoader.House)
            {
                // An early box solution grants the key, but the photo and witness are still needed.
                gate.PendingGoalKey = canExit || current.completedBy == GateId ? null : current.stepTitleKey;
                // Older checkpoints can have spent the key before completing the house.
                if (canExit && State.Solved(GateId)) gate.RestoreUnlocked();
            }
            if (exit) exit.enabled = canExit;
            SaveSystem.Write(State);
        }

        public void SetStoryAnchor(string anchorId)
        {
            foreach (var anchor in anchors)
                if (anchor && !anchor.EntryOnly && anchor.mode == MemoryAnchorMode.Story)
                    anchor.SetAnchorActive(anchor.anchorId == anchorId);
        }

        internal CharacterController PlayerController => player;

        public bool CanLeave(Collider other) =>
            !garden && other == player && ActiveStep && ActiveStep.stepId == "house.exit";

        private IEnumerator Realization()
        {
            remembering = true;
            var memory = player.GetComponent<MemoryFlashController>();
            yield return null;
            while (!memory.TriggerFlash(flash)) yield return null;
            yield return new WaitForSeconds(.65f);
            while (UIOverlayGate.IsLocked(overlay)) yield return null;
            // Replacing or cancelling a dialogue is not a confession. Only the completed
            // sequence records truth. Opening the ticket is a separate, manual action.
            while (!State.Solved(StoryFactIds.Truth))
            {
                if (dialogue.isActiveAndEnabled && !UIOverlayGate.IsLocked(overlay) && !dialogue.CurrentSequence)
                    dialogue.StartDialogue(confession);
                yield return null;
            }
            remembering = false;
        }

        private void RecordEntry(MemoryAnchor anchor)
        {
            State.Solve(anchor.anchorId);
        }

        private void OnDestroy()
        {
            if (anchors != null)
                foreach (var anchor in anchors)
                    if (anchor && anchor.EntryOnly) anchor.EchoStarted -= RecordEntry;
            if (dialogue)
            {
                dialogue.DialogueStarted -= OnDialogueStarted;
                dialogue.DialogueCompleted -= OnDialogueCompleted;
            }
            if (State != null) State.ProgressChanged -= ProgressChanged;
            if (pocket) pocket.InventoryChanged -= InventoryChanged;
        }
    }
}
