using System;
using MistAndEcho.Core;
using MistAndEcho.Evidence;
using MistAndEcho.Narrative;
using TMPro;
using UnityEngine;

namespace MistAndEcho.Shore
{
    // One instance per cabin. Bind to the existing pocket and QuestManager.State, not a second run.
    public sealed class MorningKeySequence : MonoBehaviour
    {
        public const string Bread = "shore.bread_taken";
        public const string Shoes = "shore.shoes_on";
        public EvidenceInventory pocket;
        public EvidenceItemSO greenFloatKey;
        public DialogueManager dialogue;
        public DialogueSequenceSO farewell, reminder;
        public BoolEventChannelSO overlay;
        public CanvasGroup title;
        public TMP_Text lettering;
        public event Action KeyGiven;
        public event Action TitleShown;
        private GameStateManager run;
        private bool talking;
        private float time = -1;
        public bool AtMorning => run != null && run.Solved(StoryFactIds.NightWindows) && !run.ShoreKeyReturned;
        public bool CanLeave => AtMorning && run.Solved(StoryFactIds.MorningKeyGiven) && pocket
            && pocket.HasItem(GameStateManager.ShoreKey);
        public bool CanTalk => AtMorning && !talking && (CanLeave || run.Solved(Shoes)) && dialogue
            && dialogue.isActiveAndEnabled && !dialogue.IsDialogueActive && !UIOverlayGate.IsLocked(overlay)
            && Time.timeScale > 0;

        public bool Bind(GameStateManager progress)
        {
            if (progress == null || !isActiveAndEnabled || !pocket || !greenFloatKey || !dialogue || !overlay
                || greenFloatKey.itemId != GameStateManager.ShoreKey || !farewell || !farewell.HasLines
                || farewell.AllowSkip || !reminder || !reminder.HasLines || farewell == reminder || talking)
                return false;
            run = progress;
            time = -1;
            if (title)
            {
                title.alpha = 0;
                title.blocksRaycasts = title.interactable = false;
            }
            if (lettering)
            {
                lettering.text = "MIST & ECHO";
                lettering.color = new Color32(0xD5, 0xD8, 0xDC, 0xFF);
                lettering.raycastTarget = false;
            }
            return true;
        }

        public bool PutShoesOn() => AtMorning && !talking && !UIOverlayGate.IsLocked(overlay) && run.Solve(Shoes);
        public bool TakeBread() => AtMorning && !talking && !UIOverlayGate.IsLocked(overlay) && run.Solve(Bread);

        public bool Talk()
        {
            if (!CanTalk) return false;
            if (run.Solved(StoryFactIds.MorningKeyGiven)) return dialogue.StartDialogue(reminder);
            talking = true;
            dialogue.DialogueCompleted += Finish;
            if (dialogue.StartDialogue(farewell)) return true;
            Detach();
            return false;
        }

        private void Finish(DialogueSequenceSO script)
        {
            if (!talking || script != farewell) return;
            Detach();
            if (!AtMorning || run.Solved(StoryFactIds.MorningKeyGiven)) return;
            // InventoryChanged can mark MorningKeyGiven synchronously on the actual shore.
            if (!pocket.HasItem(greenFloatKey) && !pocket.AddItem(greenFloatKey)) return;
            run.Solve(Bread);
            run.Capture(pocket);
            run.Solve(StoryFactIds.MorningKeyGiven);
            // QuestManager flushes ProgressChanged in LateUpdate after inventory and stage agree.
            KeyGiven?.Invoke();
        }

        public bool EnterPath()
        {
            if (!CanLeave || !title || !lettering || !title.gameObject.activeInHierarchy
                || Time.timeScale <= 0 || UIOverlayGate.IsLocked(overlay) || !run.Solve(StoryFactIds.TitleShown))
                return false;
            time = 0;
            title.alpha = 0;
            TitleShown?.Invoke();
            return true;
        }

        public static float Opacity(float t) =>
            Mathf.SmoothStep(0, 1, t / .8f) * (1 - Mathf.SmoothStep(0, 1, (t - 3.75f) / 1.05f));

        private void Update()
        {
            if (talking && (!dialogue || !dialogue.isActiveAndEnabled || dialogue.CurrentSequence != farewell)) Detach();
            if (time < 0 || !title || UIOverlayGate.IsLocked(overlay)) return;
            time += Time.deltaTime;
            title.alpha = Opacity(time);
            if (time >= 4.8f) time = -1;
        }

        private void Detach()
        {
            if (dialogue) dialogue.DialogueCompleted -= Finish;
            talking = false;
        }
        private void OnDisable()
        {
            Detach();
            if (title) title.alpha = 0;
            run = null;
            time = -1;
        }
    }
}
