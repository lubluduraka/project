using System;
using System.Collections.Generic;
using MistAndEcho.Narrative;
using UnityEngine;

namespace MistAndEcho.Evidence
{
    public sealed class EvidenceInventory : MonoBehaviour
    {
        public EvidenceItemSO[] startingItems = Array.Empty<EvidenceItemSO>();
        public EvidenceItemSO[] catalog = Array.Empty<EvidenceItemSO>();
        public VoidEventChannelSO onInventoryChanged;
        public EvidenceEventChannelSO onCombined;

        private readonly List<EvidenceItemSO> items = new();
        public IReadOnlyList<EvidenceItemSO> Items => items;
        public event Action InventoryChanged;
        public event Action<EvidenceItemSO, EvidenceItemSO, EvidenceItemSO> ItemCombined;

        private void Awake()
        {
            foreach (var item in startingItems)
                Insert(items, item, out _);
        }

        public bool HasItem(string itemId) => items.Exists(item => item.itemId == itemId);
        public bool HasItem(EvidenceItemSO item) => item && HasItem(item.itemId);

        public bool AddItem(EvidenceItemSO item)
        {
            if (!Insert(items, item, out var partner))
                return false;

            NotifyChanged();
            if (partner)
            {
                ItemCombined?.Invoke(partner, item, item.combinedResult);
                onCombined?.Raise(partner, item, item.combinedResult);
            }
            return true;
        }

        private static bool Insert(List<EvidenceItemSO> list, EvidenceItemSO item, out EvidenceItemSO partner)
        {
            partner = null;
            if (!item || string.IsNullOrWhiteSpace(item.itemId) ||
                list.Exists(entry => entry.itemId == item.itemId || entry == item.combinedResult))
                return false;

            // A complete document in a save supersedes its loose fragments.
            list.RemoveAll(entry => entry.combinedResult == item);
            if (item.combinePartner && item.combinedResult && list.Remove(item.combinePartner))
                partner = item.combinePartner;
            list.Add(partner ? item.combinedResult : item);
            return true;
        }

        public bool RemoveItem(EvidenceItemSO item)
        {
            if (!item || items.RemoveAll(entry => entry.itemId == item.itemId) == 0)
                return false;
            NotifyChanged();
            return true;
        }

        public List<string> ExportIds() => items.ConvertAll(item => item.itemId);

        public bool ImportIds(IEnumerable<string> ids)
        {
            if (ids == null)
                return false;

            var restored = new List<EvidenceItemSO>();
            foreach (var id in ids)
            {
                var item = Array.Find(catalog, entry => entry && entry.itemId == id);
                if (!item)
                    return false;
                Insert(restored, item, out _);
            }

            items.Clear();
            items.AddRange(restored);
            NotifyChanged();
            return true;
        }

        private void NotifyChanged()
        {
            InventoryChanged?.Invoke();
            onInventoryChanged?.Raise();
        }
    }
}