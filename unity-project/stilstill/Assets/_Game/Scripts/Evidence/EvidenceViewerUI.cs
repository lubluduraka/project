using System.Collections.Generic;
using MistAndEcho.Core;
using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MistAndEcho.Evidence
{
    public sealed class EvidenceViewerUI : MonoBehaviour
    {
        public BoolEventChannelSO overlay;
        public InputActionAsset controls;
        public EvidenceEventChannelSO combined;
        public GameObject panel;
        public TMP_Text heading, title, description, hint, notification;
        public Image preview;
        public Button closeButton, slotTemplate;
        public ScrollRect details, list;

        private readonly List<Button> slots = new();
        private EvidenceInventory inventory;
        private EvidenceItemSO selected;
        private InputAction toggle;
        private float hideAt;

        public bool IsOpen => panel.activeSelf;
        public EvidenceItemSO Selected => selected;

        private void Awake()
        {
            closeButton.onClick.AddListener(Close);
            toggle = controls.FindAction("Player/Inventory", true).Clone();
        }

        private void OnEnable()
        {
            toggle.Enable();
            combined.Raised += OnCombined;
            LocalizationService.LanguageChanged += LanguageChanged;
        }

        private void OnDisable()
        {
            Close();
            toggle.Disable();
            combined.Raised -= OnCombined;
            LocalizationService.LanguageChanged -= LanguageChanged;
        }

        private void OnDestroy() => toggle?.Dispose();

        private void OnCombined(EvidenceItemSO first, EvidenceItemSO second, EvidenceItemSO result)
        {
            selected = result;
            notification.text = LocalizationService.GetText("evidence.joined");
            hideAt = Time.unscaledTime + 2.5f;
            notification.gameObject.SetActive(true);
            if (IsOpen)
                Refresh();
        }

        private void LanguageChanged(string language)
        {
            if (IsOpen)
                Refresh();
            if (notification.gameObject.activeSelf)
                notification.text = LocalizationService.GetText("evidence.joined");
        }

        private void Update()
        {
            if (notification.gameObject.activeSelf && Time.unscaledTime >= hideAt)
                notification.gameObject.SetActive(false);

            if (UIOverlayGate.GetLastReleaseFrame(overlay) == Time.frameCount)
                return;

            var keyboard = Keyboard.current;
            if (!IsOpen)
            {
                if (toggle.WasPressedThisFrame())
                    Open();
                return;
            }

            if (!UIOverlayGate.IsTopOwner(overlay, this))
                return;
            if (toggle.WasPressedThisFrame() || keyboard?.escapeKey.wasPressedThisFrame == true)
                Close();
            else if (keyboard?.downArrowKey.wasPressedThisFrame == true)
                Step(1);
            else if (keyboard?.upArrowKey.wasPressedThisFrame == true)
                Step(-1);
        }

        private void Step(int delta)
        {
            int count = inventory.Items.Count;
            if (count < 2)
                return;
            int current = 0;
            while (current < count && inventory.Items[current] != selected)
                current++;
            int index = (current + delta + count) % count;
            Select(index);
            list.verticalNormalizedPosition = 1f - (float)index / (count - 1);
        }

        public void Open()
        {
            if (IsOpen || UIOverlayGate.IsLocked(overlay))
                return;
            inventory = FindFirstObjectByType<EvidenceInventory>();
            if (!inventory || !UIOverlayGate.Acquire(overlay, this))
                return;
            inventory.InventoryChanged += Refresh;
            panel.SetActive(true);
            Refresh();
        }

        public void Close()
        {
            if (!panel || !IsOpen)
                return;
            if (inventory)
                inventory.InventoryChanged -= Refresh;
            panel.SetActive(false);
            UIOverlayGate.Release(overlay, this);
        }

        private void Select(int index)
        {
            selected = inventory.Items[index];
            Refresh();
        }

        private void Refresh()
        {
            heading.text = LocalizationService.GetText("evidence.heading");
            hint.text = LocalizationService.GetText("evidence.close");
            var items = inventory.Items;
            if (!inventory.HasItem(selected))
                selected = items.Count > 0 ? items[0] : null;

            while (slots.Count < items.Count)
            {
                int index = slots.Count;
                var button = Instantiate(slotTemplate, list.content);
                button.onClick.AddListener(() => Select(index));
                slots.Add(button);
            }

            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                slot.gameObject.SetActive(i < items.Count);
                if (i >= items.Count)
                    continue;
                var item = items[i];
                var accent = item.category == EvidenceCategory.Document ||
                    item.category == EvidenceCategory.PhotoFragment ? Palette.AccentMemory : Palette.AccentWarm;
                slot.image.color = item == selected ? accent : Palette.OvercastSky;
                slot.GetComponentInChildren<TMP_Text>().text = item.Title;
                slot.transform.Find("Icon").GetComponent<Image>().sprite = item.iconSprite;
            }

            title.text = selected ? selected.Title : LocalizationService.GetText("evidence.empty");
            description.text = selected ? selected.Description : "";
            preview.sprite = selected ? selected.Preview : null;
            preview.enabled = preview.sprite != null;
            details.StopMovement();
            details.verticalNormalizedPosition = 1;
        }
    }
}