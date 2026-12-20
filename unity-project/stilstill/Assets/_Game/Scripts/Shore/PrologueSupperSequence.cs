using System;
using MistAndEcho.Core;
using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MistAndEcho.Shore
{
    // Attach outside the question panel. All progress is owned by QuestManager.State.
    public sealed class PrologueSupperSequence : MonoBehaviour
    {
        public DialogueManager dialogue;
        public BoolEventChannelSO overlay;
        public DialogueSequenceSO portrait, twoSpoons;
        public DialogueSequenceSO[] answers = new DialogueSequenceSO[4];
        public GameObject panel;
        public Button clearTable;
        public Button[] questions = new Button[4];
        public Transform whiteMug, stripedMug, smallKnife, goodKnife;

        public event Action NightRequested;
        public bool AtTea { get; private set; }
        public bool Running => run != null;
        public int AskedMask { get; private set; }
        private GameStateManager run;
        private DialogueSequenceSO expected;
        private int pending;
        private readonly UnityAction[] callbacks = new UnityAction[4];

        public bool TryBegin(GameStateManager progress)
        {
            if (!isActiveAndEnabled || Running || progress == null || !progress.Solved(StoryFactIds.BoatReplied)
                || progress.Solved(StoryFactIds.SupperDone) || progress.Solved(StoryFactIds.MorningKeyGiven)
                || !dialogue || !dialogue.isActiveAndEnabled || dialogue.IsDialogueActive || !overlay
                || UIOverlayGate.IsLocked(overlay) || !Ready(portrait) || !Ready(twoSpoons) || portrait == twoSpoons
                || answers == null || answers.Length != 4 || questions == null || questions.Length != 4
                || !panel || transform.IsChildOf(panel.transform) || !clearTable) return false;
            for (int i = 0; i < 4; i++)
            {
                if (!questions[i] || questions[i] == clearTable || !Ready(answers[i])
                    || answers[i] == portrait || answers[i] == twoSpoons) return false;
                for (int j = 0; j < i; j++)
                    if (questions[i] == questions[j] || answers[i] == answers[j]) return false;
            }

            run = progress;
            AskedMask = 0;
            pending = -1;
            panel.SetActive(false);
            dialogue.DialogueCompleted += OnCompleted;
            LocalizationService.LanguageChanged += Labels;
            for (int i = 0; i < 4; i++)
            {
                int index = i;
                callbacks[i] = () => Ask(index);
                questions[i].onClick.AddListener(callbacks[i]);
            }
            clearTable.onClick.AddListener(ClearClicked);
            return Show(portrait);
        }

        private static bool Ready(DialogueSequenceSO s) =>
            s && s.HasLines && s.LockPlayerMovement && !s.AllowSkip;

        private void Labels(string _)
        {
            for (int i = 0; i < 4; i++)
            {
                var line = answers[i].Lines[0];
                var label = questions[i].GetComponentInChildren<TMP_Text>(true);
                if (label) label.text = LocalizationService.GetText(line.textKey, line.text);
            }
            var clear = clearTable.GetComponentInChildren<TMP_Text>(true);
            if (clear) clear.text = LocalizationService.GetText("ep42.clear");
        }

        private bool CanChoose => AtTea && Time.timeScale > 0 && UIOverlayGate.IsTopOwner(overlay, this)
                                  && dialogue && dialogue.isActiveAndEnabled && !dialogue.IsDialogueActive;

        public bool Ask(int i)
        {
            if (!CanChoose || i < 0 || i > 3 || (AskedMask & (1 << i)) != 0) return false;
            pending = i;
            return Show(answers[i]);
        }

        private void ClearClicked() => ClearTable();
        public bool ClearTable() => CanChoose && Show(twoSpoons);

        private bool Show(DialogueSequenceSO next)
        {
            expected = next;
            AtTea = false;
            panel.SetActive(false);
            // DialogueManager acquires its own lock first: no unpaused frame when the hub closes.
            if (!dialogue.StartDialogue(next)) { Abort(); return false; }
            UIOverlayGate.Release(overlay, this);
            return true;
        }

        private void OnCompleted(DialogueSequenceSO sequence)
        {
            if (!Running || !expected || sequence != expected) return;
            expected = null;
            if (sequence == twoSpoons)
            {
                var state = run;
                Abort();
                if (state.Solve(StoryFactIds.SupperDone)) NightRequested?.Invoke();
                return;
            }
            if (pending >= 0) AskedMask |= 1 << pending;
            pending = -1;
            if (!UIOverlayGate.Acquire(overlay, this)) { Abort(); return; }
            for (int i = 0; i < 4; i++) questions[i].interactable = (AskedMask & (1 << i)) == 0;
            clearTable.interactable = true;
            Labels(null);
            AtTea = true;
            panel.SetActive(true);
            clearTable.Select();
        }

        private void LateUpdate()
        {
            if (Running && (!dialogue || !dialogue.isActiveAndEnabled ||
                (expected && dialogue.CurrentSequence != expected))) Abort();
        }
        private void OnDisable() => Abort();

        private void Abort()
        {
            if (!Running) return;
            run = null;
            expected = null;
            AtTea = false;
            if (dialogue) dialogue.DialogueCompleted -= OnCompleted;
            LocalizationService.LanguageChanged -= Labels;
            if (panel) panel.SetActive(false);
            if (clearTable) clearTable.onClick.RemoveListener(ClearClicked);
            for (int i = 0; i < 4; i++)
                if (questions[i] && callbacks[i] != null) questions[i].onClick.RemoveListener(callbacks[i]);
            UIOverlayGate.Release(overlay, this);
        }
    }
}
