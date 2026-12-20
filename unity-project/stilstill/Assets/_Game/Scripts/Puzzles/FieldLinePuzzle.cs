using System;
using MistAndEcho.Core;
using MistAndEcho.Interaction;
using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistAndEcho.Puzzles
{
    // Optional side route. Never owns the hill gate, the key or a permanent inventory item.
    public sealed class FieldLinePuzzle : MonoBehaviour, IInteractable
    {
        public const string SonMet = "shore.son_met";
        private const string OldCall = "shore.field_call_done";
        public BoolEventChannelSO overlay;
        public DialogueManager dialogue;
        public DialogueSequenceSO phone, introduction;
        public GameObject panel;
        public TMP_Dropdown ditch, cart, ridge, destination;
        public TMP_Text feedback;
        public Button connect, close;
        public event Action CallEnded;
        public event Action SonDeparted;
        private GameStateManager state;
        private bool calling;
        public bool IsOpen { get; private set; }

        public void Bind(GameStateManager progress)
        {
            Close();
            Unlisten();
            state = progress;
            if (panel) panel.SetActive(false);
            if (dialogue) dialogue.DialogueCompleted += Finish;
        }

        public string GetPromptText() => LocalizationService.GetText("puzzle.field_line.open");
        public bool CanInteract() => isActiveAndEnabled && state != null && state.Solved(StoryFactIds.MorningKeyGiven)
            && !state.Solved(StoryFactIds.FieldCall) && !state.Solved(OldCall)
            && !IsOpen && !calling && overlay && !UIOverlayGate.IsLocked(overlay)
            && dialogue && dialogue.isActiveAndEnabled && !dialogue.IsDialogueActive && Time.timeScale > 0;
        public void Interact(PlayerContext context) => TryOpen();

        public bool TryOpen()
        {
            if (!CanInteract() || !phone || !phone.HasLines || phone.AllowSkip || !phone.LockPlayerMovement
                || !panel || transform.IsChildOf(panel.transform) || !ditch || !cart || !ridge || !destination
                || !connect || !close || !feedback || !UIOverlayGate.Acquire(overlay, this)) return false;
            IsOpen = true;
            panel.SetActive(true);
            feedback.text = LocalizationService.GetText("puzzle.field_line.mark");
            connect.onClick.AddListener(Submit);
            close.onClick.AddListener(Close);
            ditch.Select();
            return true;
        }

        // From the shore looking uphill: outer cables cross, then left pair, then outer pair.
        public static bool RoutesToCabin(int afterDitch, int afterCart, int afterRidge, int output)
        {
            const int source = 2;
            if (afterDitch != 4 - source) return false;
            int leftSwap = afterDitch == 3 ? 3 : 3 - afterDitch;
            return afterCart == leftSwap && afterRidge == 4 - afterCart &&
                output == afterRidge && output == 3;
        }

        public void Submit()
        {
            if (!IsOpen || Time.timeScale <= 0 || !UIOverlayGate.IsTopOwner(overlay, this)
                || dialogue.IsDialogueActive) return;
            if (!RoutesToCabin(ditch.value + 1, cart.value + 1, ridge.value + 1, destination.value + 1))
            {
                feedback.text = LocalizationService.GetText("puzzle.field_line.no_answer");
                return;
            }
            calling = true;
            if (!dialogue.StartDialogue(phone)) { calling = false; return; }
            Close();
        }

        private void Finish(DialogueSequenceSO completed)
        {
            if (state == null) return;
            if (introduction && completed == introduction && state.Solve(SonMet)) SonDeparted?.Invoke();
            if (!calling || completed != phone) return;
            calling = false;
            if (state.Solve(StoryFactIds.FieldCall)) CallEnded?.Invoke();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            if (panel) panel.SetActive(false);
            if (connect) connect.onClick.RemoveListener(Submit);
            if (close) close.onClick.RemoveListener(Close);
            UIOverlayGate.Release(overlay, this);
        }

        private void LateUpdate()
        {
            if (calling && (!dialogue || !dialogue.isActiveAndEnabled || dialogue.CurrentSequence != phone))
                calling = false;
        }
        private void Unlisten()
        {
            if (dialogue) dialogue.DialogueCompleted -= Finish;
            calling = false;
        }
        private void OnDisable()
        {
            Close();
            Unlisten();
            state = null;
        }
    }
}
