using System;
using MistAndEcho.Evidence;
using MistAndEcho.Interaction;
using UnityEngine;

namespace MistAndEcho.Narrative
{
    /// <summary>
    /// Chapter 1.05 ("Голос"): father's old radio in the living room.
    /// Inserts the battery found via Q1, plays static, triggers Nora's call.
    /// </summary>
    public sealed class RadioInteractable : MonoBehaviour, IInteractable
    {
        public EvidenceItemSO batteryItem;
        public EvidenceItemSO drawingItem;
        public bool isPowered;
        public event Action RadioPowered;
        public event Action MissingBatteryAttempted;

        public string GetPromptText()
        {
            if (isPowered)
                return "Помехи в эфире";
            return "Вставить батарейку в рацию";
        }

        public bool CanInteract() => isActiveAndEnabled && !isPowered;

        public void Interact(PlayerContext context)
        {
            if (!CanInteract())
                return;

            var inventory = context?.PlayerObject ? context.PlayerObject.GetComponent<EvidenceInventory>() : null;
            if (!inventory || !inventory.HasItem(batteryItem) || (drawingItem && !inventory.HasItem(drawingItem)))
            {
                MissingBatteryAttempted?.Invoke();
                return;
            }

            isPowered = true;
            inventory.RemoveItem(batteryItem);
            RadioPowered?.Invoke();
        }
    }
}
