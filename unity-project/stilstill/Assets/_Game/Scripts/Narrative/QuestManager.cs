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
        public GameObject letterCopy;
        public GameStateManager State { get; private set; }
        public QuestStepSO ActiveStep { get; private set; }
        private QuestObjectiveUI objective;
        private ShoreGateDemo shore;
        private string zone;
        private CharacterController player;
        private bool dirty, remembering;
        private string WitnessId => zone + ".witness";
        private string BoxId => zone + ".box";
        private string GateId => zone + ".gate";

        public void Begin(GameStateManager previous)
        {
            zone = gameObject.scene.name;
            if (zone == SceneLoader.Shore)
            {
                shore = GetComponent<ZoneTransitionTrigger>().gate;
                pocket = shore.player.GetComponent<EvidenceInventory>();
                witness = FindAnyObjectByType<DialogueInteractable>();
                pickups = FindObjectsByType<EvidencePickupInteractable>();
                var source = pickups.First(p => p.evidenceItem.itemId == "Key_ShoreGate");
                var key = Instantiate(keyAnchorPrefab, source.transform.position, Quaternion.identity);
                key.anchorId = "shore.key";
                key.whisperKey = "echo.shore.key";
                anchors = FindObjectsByType<MemoryAnchor>()
                    .Where(anchor => anchor.mode == MemoryAnchorMode.Story).ToArray();
            }
            player = pocket.GetComponent<CharacterController>();
            objective = Instantiate(objectivePrefab);
            if (previous == null || !pocket.ImportIds(previous.itemIds))
            {
                previous = new GameStateManager();
                foreach (var item in chapterItems) pocket.AddItem(item);
            }
            State = previous;
            if (witness) witness.RestoreInteractionState(State.Solved(WitnessId));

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
            if (State.currentScene == SceneLoader.Shore && zone == SceneLoader.House)
                pocket.RemoveItem(pocket.catalog.First(i => i.itemId == "Key_ShoreGate"));
            State.currentScene = zone;
            State.Capture(pocket);
            foreach (var pickup in pickups)
                pickup.gameObject.SetActive(!State.collectedIds.Contains(pickup.evidenceItem.itemId) &&
                    (zone != SceneLoader.Tower || State.Solved(BoxId)));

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
            if (gate)
            {
                if (State.Solved(GateId))
                {
                    gate.enabled = false;
                    gate.doorPivot.localRotation *= Quaternion.Euler(0, -90, 0);
                }
                else gate.onUnlocked.AddListener(OnUnlocked);
            }
            pocket.InventoryChanged += InventoryChanged;
            Refresh();
            TryRemember();
        }

        private void InventoryChanged()
        {
            dirty = true;
            TryRemember();
        }

        private void TryRemember()
        {
            if (!remembering && confession && pocket.HasItem("BurnedLetter_Combined") && !State.Solved("truth"))
                StartCoroutine(Realization());
        }

        private void OnSolved()
        {
            if (!State.Solve(BoxId)) return;
            if (farewell) pocket.AddItem(farewell);
            if (zone == SceneLoader.Tower) pickups[0].gameObject.SetActive(true);
            Refresh();
        }

        private void OnUnlocked()
        {
            State.Solve(GateId);
            Refresh();
        }

        private void LateUpdate()
        {
            if (State == null) return;
            if (witness && witness.HasInteracted && !State.Solved(WitnessId))
                dirty |= State.Solve(WitnessId);
            if (shore && shore.Open && !State.Solved(GateId))
                dirty |= State.Solve(GateId);
            if (dirty) Refresh();
            if (spawn && player.transform.position.y < -6)
            {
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
            // Derive the step from facts, so guessing a code never skips missing clues.
            var current = steps.First(s =>
                !(s.completedBy == WitnessId && ((shore && pocket.HasItem("Key_ShoreGate")) ||
                    (zone == SceneLoader.Tower && State.Solved(BoxId)))) &&
                !State.Solved(s.completedBy) &&
                !State.collectedIds.Contains(s.completedBy));
            State.questStepId = current.stepId;
            if (current != ActiveStep)
            {
                ActiveStep = current;
                SetStoryAnchor(current.anchorId);
                objective.Show(current);
            }
            if (letterCopy) letterCopy.SetActive(State.Solved("truth"));
            if (exit) exit.enabled = current.stepId == "house.exit";
            SaveSystem.Write(State);
        }

        public void SetStoryAnchor(string anchorId)
        {
            foreach (var anchor in anchors)
                if (anchor && !anchor.EntryOnly && anchor.mode == MemoryAnchorMode.Story)
                    anchor.SetAnchorActive(anchor.anchorId == anchorId);
        }

        public bool CanLeave(Collider other) =>
            other == player && ActiveStep && ActiveStep.stepId == "house.exit";

        private IEnumerator Realization()
        {
            remembering = true;
            var memory = player.GetComponent<MemoryFlashController>();
            yield return null;
            while (!memory.TriggerFlash(flash)) yield return null;
            yield return new WaitForSeconds(.65f);
            while (UIOverlayGate.IsLocked(overlay)) yield return null;
            dialogue.StartDialogue(confession);
            while (dialogue.CurrentSequence == confession) yield return null;
            State.Solve("truth");
            Refresh();
        }

        private void RecordEntry(MemoryAnchor anchor)
        {
            dirty |= State.Solve(anchor.anchorId);
        }

        private void OnDestroy()
        {
            if (anchors != null)
                foreach (var anchor in anchors)
                    if (anchor && anchor.EntryOnly) anchor.EchoStarted -= RecordEntry;
            if (pocket) pocket.InventoryChanged -= InventoryChanged;
        }
    }
}
