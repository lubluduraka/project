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
        public GameObject panel, notificationPanel;
        public TMP_Text heading, title, description, hint, notification;
        public UnityEngine.UI.Image preview;
        public UnityEngine.UI.Button closeButton, slotTemplate;
        public UnityEngine.UI.ScrollRect details, list;

        [Header("3D / Double-Sided Inspect (TASK-36)")]
        public EvidenceInspectStage inspectStage;
        public EvidenceInspectViewport inspectViewport;
        public UnityEngine.UI.RawImage inspectImage;
        public Image inspectBorder;
        public UnityEngine.UI.Button flipButton, resetButton, textButton, previousButton, nextButton;
        public TMP_Text textLabel;
        public RectTransform inspectCard, detailsCard;
        public TMP_Text flipLabel, resetLabel, controlsHint, categoryBadge, sideBadge, countLabel;
        public AudioSource uiAudioSource;
        public AudioClip selectClip, flipClip;

        private readonly List<UnityEngine.UI.Button> slots = new();
        private EvidenceInventory inventory;
        private EvidenceItemSO selected;
        private InputAction toggle;
        private float hideAt;
        private bool wasShowingBack;
        private float lastListWidth;
        private int selectedIndex;

        public bool IsOpen => panel != null && panel.activeSelf;
        public EvidenceItemSO Selected => selected;

        private void Awake()
        {
            if (closeButton != null)
                closeButton.onClick.AddListener(Close);
            if (flipButton != null)
                flipButton.onClick.AddListener(FlipSelected);
            if (resetButton != null)
                resetButton.onClick.AddListener(ResetInspectView);
            if (textButton != null)
                textButton.onClick.AddListener(ToggleText);
            if (previousButton != null)
                previousButton.onClick.AddListener(() => Step(-1));
            if (nextButton != null)
                nextButton.onClick.AddListener(() => Step(1));
            if (inspectViewport != null)
            {
                inspectViewport.Panned += PanInspect;
                inspectViewport.Dragged += RotateInspect;
                inspectViewport.Scrolled += ZoomInspect;
            }

            toggle = controls.FindAction("Player/Inventory", true).Clone();
        }

        private void OnEnable()
        {
            toggle?.Enable();
            if (combined != null)
                combined.Raised += OnCombined;
            LocalizationService.LanguageChanged += LanguageChanged;
        }

        private void OnDisable()
        {
            Close();
            toggle?.Disable();
            if (combined != null)
                combined.Raised -= OnCombined;
            LocalizationService.LanguageChanged -= LanguageChanged;
        }

        private void OnDestroy()
        {
            if (inspectViewport != null)
            {
                inspectViewport.Panned -= PanInspect;
                inspectViewport.Dragged -= RotateInspect;
                inspectViewport.Scrolled -= ZoomInspect;
            }
            toggle?.Dispose();
        }

        private void OnCombined(EvidenceItemSO first, EvidenceItemSO second, EvidenceItemSO result)
        {
            selected = result;
            if (notificationPanel != null && notification != null)
            {
                notification.text = LocalizationService.GetText("evidence.joined");
                hideAt = Time.unscaledTime + 2.5f;
                notificationPanel.SetActive(!IsOpen);
            }
            if (IsOpen)
                Refresh();
        }

        private void LanguageChanged(string language)
        {
            if (IsOpen)
            {
                if (inspectStage != null)
                    inspectStage.RefreshLocalizedVisuals();
                Refresh();
            }
            if (notificationPanel != null && notificationPanel.activeSelf)
                notification.text = LocalizationService.GetText("evidence.joined");
        }

        private void Update()
        {
            if (notificationPanel != null && notificationPanel.activeSelf && Time.unscaledTime >= hideAt)
                notificationPanel.SetActive(false);

            if (UIOverlayGate.GetLastReleaseFrame(overlay) == Time.frameCount)
                return;

            var keyboard = Keyboard.current;
            if (!IsOpen)
            {
                if (toggle != null && toggle.WasPressedThisFrame())
                    Open();
                return;
            }

            if (!UIOverlayGate.IsTopOwner(overlay, this))
                return;

            if ((toggle != null && toggle.WasPressedThisFrame()) || keyboard?.escapeKey.wasPressedThisFrame == true)
            {
                Close();
                return;
            }

            if (keyboard != null)
            {
                if (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame)
                    Step(1);
                else if (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame)
                    Step(-1);
                else if (keyboard.tKey.wasPressedThisFrame)
                    ToggleText();
                else if (keyboard.fKey.wasPressedThisFrame)
                    FlipSelected();
                else if (keyboard.rKey.wasPressedThisFrame)
                    ResetInspectView();

                if (inspectStage != null && inspectStage.HasActiveItem)
                {
                    Vector2 axes = Vector2.zero;
                    if (keyboard.dKey.isPressed) axes.x += 1f;
                    if (keyboard.aKey.isPressed) axes.x -= 1f;
                    if (keyboard.wKey.isPressed) axes.y += 1f;
                    if (keyboard.sKey.isPressed) axes.y -= 1f;
                    if (axes != Vector2.zero)
                        inspectStage.RotateByKeyboard(axes, Time.unscaledDeltaTime);

                    if (keyboard.equalsKey.wasPressedThisFrame || keyboard.numpadPlusKey.wasPressedThisFrame)
                        ZoomInspect(1f);
                    else if (keyboard.minusKey.wasPressedThisFrame || keyboard.numpadMinusKey.wasPressedThisFrame)
                        ZoomInspect(-1f);
                }
            }

            UpdateSideBadge(force: false);
        }

        private void Step(int delta)
        {
            if (inventory == null)
                return;
            int count = inventory.Items.Count;
            if (count < 2)
                return;
            int current = 0;
            while (current < count && inventory.Items[current] != selected)
                current++;
            int index = (current + delta + count) % count;
            Select(index);
        }

        private void LateUpdate()
        {
            if (IsOpen && inspectBorder && inspectStage)
                inspectBorder.enabled = !inspectStage.IsZoomedIn;

            if (IsOpen && selectedIndex >= 0 && list.horizontal &&
                !Mathf.Approximately(lastListWidth, list.viewport.rect.width))
                RevealSlot(selectedIndex);
        }

        private void RevealSlot(int index)
        {
            list.StopMovement();
            lastListWidth = list.viewport.rect.width;
            var row = list.content.GetComponent<HorizontalLayoutGroup>();
            float usableWidth = lastListWidth - row.padding.horizontal;
            float preferred = slotTemplate.GetComponent<LayoutElement>().preferredWidth;
            int visible = Mathf.Max(1, Mathf.RoundToInt((usableWidth + row.spacing) / (preferred + row.spacing)));
            float width = Mathf.Max(1f, Mathf.Floor((usableWidth + row.spacing) / visible - row.spacing));
            foreach (var slot in slots)
            {
                var layout = slot.GetComponent<LayoutElement>();
                layout.minWidth = layout.preferredWidth = width;
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(list.content);
            int first = Mathf.Clamp(index - visible / 2, 0, Mathf.Max(0, inventory.Items.Count - visible));
            float overflow = Mathf.Max(0f, list.content.rect.width - lastListWidth);
            float shift = Mathf.Min(first * (width + row.spacing), overflow);
            list.content.anchoredPosition = new Vector2(0.5f * overflow - shift, 0f);
        }

        public void ToggleText()
        {
            if (IsOpen && selected && detailsCard != null)
                SetTextVisible(!detailsCard.gameObject.activeSelf);
        }

        private void SetTextVisible(bool visible)
        {
            if (!detailsCard || !inspectCard)
                return;

            detailsCard.gameObject.SetActive(visible);
            inspectCard.anchorMin = new Vector2(0f, visible ? detailsCard.anchorMax.y : 0f);
            inspectCard.offsetMin = new Vector2(0f, visible ? 8f : 0f);
            textLabel.text = visible
                ? LocalizationService.GetText("evidence.inspect.hide", "[T] Скрыть текст")
                : LocalizationService.GetText("evidence.inspect.read", "[T] Текст");
            textButton.interactable = selected != null;
            if (visible)
            {
                details.StopMovement();
                LayoutRebuilder.ForceRebuildLayoutImmediate(details.content);
                details.verticalNormalizedPosition = 1f;
            }
        }

        private void PanInspect(Vector2 delta)
        {
            if (IsOpen && inspectStage != null)
                inspectStage.Pan(delta);
        }

        public void Open()
        {
            if (IsOpen || UIOverlayGate.IsLocked(overlay))
                return;
            inventory = FindAnyObjectByType<EvidenceInventory>();
            if (!inventory || !UIOverlayGate.Acquire(overlay, this))
                return;
            inventory.InventoryChanged += Refresh;
            if (notificationPanel != null && notification != null)
                notificationPanel.SetActive(false);
            panel.SetActive(true);
            SetTextVisible(false);
            Refresh();
        }

        public void Close()
        {
            if (!panel || !IsOpen)
                return;
            if (inventory)
                inventory.InventoryChanged -= Refresh;
            if (inspectStage != null)
                inspectStage.Hide();
            panel.SetActive(false);
            UIOverlayGate.Release(overlay, this);
        }

        public void FlipSelected()
        {
            if (!IsOpen || inspectStage == null || !inspectStage.HasActiveItem)
                return;
            if (selected != null && !selected.canFlip)
                return;

            inspectStage.ToggleFlip();
            PlayUiSound(flipClip);
            UpdateSideBadge(force: true);
        }

        public void ResetInspectView()
        {
            if (!IsOpen || inspectStage == null || !inspectStage.HasActiveItem)
                return;

            inspectStage.ResetView();
            UpdateSideBadge(force: true);
        }

        public void RefreshInspectBadge() => UpdateSideBadge(force: true);

        public void RotateInspect(Vector2 deltaPixels)
        {
            if (!IsOpen || inspectStage == null || !inspectStage.HasActiveItem)
                return;

            inspectStage.RotateByDelta(deltaPixels);
            UpdateSideBadge(force: false);
        }

        public void ZoomInspect(float scrollDelta)
        {
            if (!IsOpen || inspectStage == null || !inspectStage.HasActiveItem)
                return;

            inspectStage.ZoomByDelta(scrollDelta);
        }

        public bool SelectById(string itemId)
        {
            if (inventory == null || string.IsNullOrWhiteSpace(itemId))
                return false;

            for (int i = 0; i < inventory.Items.Count; i++)
            {
                if (inventory.Items[i] != null && inventory.Items[i].itemId == itemId)
                {
                    Select(i);
                    return true;
                }
            }

            return false;
        }

        private void Select(int index)
        {
            if (inventory == null || index < 0 || index >= inventory.Items.Count)
                return;

            selected = inventory.Items[index];
            PlayUiSound(selectClip);
            Refresh();
        }

        private void Refresh()
        {
            if (inventory == null)
                return;

            if (heading != null)
                heading.text = LocalizationService.GetText("evidence.heading", "Улики");
            if (hint != null)
                hint.text = LocalizationService.GetText("evidence.close", "[ I / Tab / Esc ]   Закрыть");

            var items = inventory.Items;
            if (!inventory.HasItem(selected))
                selected = items.Count > 0 ? items[0] : null;

            if (countLabel != null)
                countLabel.text = items.Count > 0 ? $"{items.Count}" : "0";

            if (previousButton != null) previousButton.interactable = items.Count > 1;
            if (nextButton != null) nextButton.interactable = items.Count > 1;
            selectedIndex = -1;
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
                bool isSelected = item == selected;
                if (isSelected)
                    selectedIndex = i;
                var accent = GetCategoryAccent(item.category);

                Transform fillTr = slot.transform.Find("Inset");
                UnityEngine.UI.Image fillImg = fillTr != null ? fillTr.GetComponent<UnityEngine.UI.Image>() : null;
                Transform borderTr = slot.transform.Find("Border");
                UnityEngine.UI.Image borderImg = borderTr != null ? borderTr.GetComponent<UnityEngine.UI.Image>() : null;
                Transform barTr = slot.transform.Find("AccentBar");
                UnityEngine.UI.Image barImg = barTr != null ? barTr.GetComponent<UnityEngine.UI.Image>() : null;

                if (borderImg != null)
                {
                    slot.image.color = isSelected ? WithAlpha(accent, 0.22f) : WithAlpha(Palette.HeroPrimary, 0.72f);
                    borderImg.color = isSelected ? WithAlpha(accent, 0.90f) : WithAlpha(Palette.FogMist, 0.22f);
                    if (fillImg != null)
                        fillImg.color = isSelected ? WithAlpha(Palette.HeroPrimary, 0.95f) : WithAlpha(Palette.ShadowCool, 0.80f);
                    if (barImg != null)
                        barImg.color = isSelected ? accent : WithAlpha(accent, 0.42f);
                }
                else
                {
                    slot.image.color = isSelected ? accent : Palette.OvercastSky;
                }

                Transform nameTr = slot.transform.Find("Name");
                TMP_Text nameText = nameTr != null ? nameTr.GetComponent<TMP_Text>() : slot.GetComponentInChildren<TMP_Text>();
                if (nameText != null)
                {
                    nameText.text = item.Title;
                    nameText.color = isSelected ? Color.white : Palette.HeroSecondary;
                }

                Transform catTr = slot.transform.Find("Category");
                if (catTr != null && catTr.TryGetComponent(out TMP_Text catText))
                {
                    catText.text = GetCategoryLabel(item);
                    catText.color = isSelected ? WithAlpha(accent, 0.95f) : Color.Lerp(Palette.FogMist, Palette.HeroSecondary, 0.35f);
                }

                Transform iconTr = slot.transform.Find("Icon");
                if (iconTr != null && iconTr.TryGetComponent(out UnityEngine.UI.Image iconImg))
                {
                    iconImg.sprite = item.iconSprite != null ? item.iconSprite : item.Preview;
                    iconImg.enabled = iconImg.sprite != null;
                }
            }

            if (selectedIndex >= 0 && list.horizontal)
                RevealSlot(selectedIndex);

            if (title != null)
            {
                title.text = selected ? selected.Title : LocalizationService.GetText("evidence.empty", "Карман пуст");
                title.color = selected ? GetCategoryAccent(selected.category) : Palette.FogMist;
            }

            if (description != null)
                description.text = selected ? selected.Description : string.Empty;

            if (categoryBadge != null)
            {
                categoryBadge.text = selected ? GetCategoryLabel(selected) : string.Empty;
                categoryBadge.gameObject.SetActive(selected != null);
                if (selected != null)
                    categoryBadge.color = WithAlpha(GetCategoryAccent(selected.category), 0.95f);
            }

            if (preview != null)
                preview.sprite = selected ? selected.Preview : null;

            bool use3DStage = inspectStage != null && inspectImage != null && selected != null;
            if (use3DStage)
            {
                inspectStage.ShowItem(selected, inspectImage.rectTransform);
                inspectImage.texture = inspectStage.OutputTexture;
                inspectImage.enabled = inspectStage.OutputTexture != null;
                if (preview != null)
                    preview.enabled = !inspectImage.enabled && preview.sprite != null;
            }
            else
            {
                if (inspectStage != null)
                    inspectStage.Hide();
                if (inspectImage != null)
                {
                    inspectImage.texture = null;
                    inspectImage.enabled = false;
                }
                if (preview != null)
                    preview.enabled = preview.sprite != null;
            }

            if (flipButton != null)
                flipButton.interactable = selected != null && selected.canFlip;
            if (resetButton != null)
                resetButton.interactable = selected != null;

            if (flipLabel != null)
                flipLabel.text = LocalizationService.GetText("evidence.inspect.flip", "[F] Перевернуть");
            if (resetLabel != null)
                resetLabel.text = LocalizationService.GetText("evidence.inspect.reset", "[R] Сброс");
            if (controlsHint != null)
                controlsHint.text = LocalizationService.GetText(
                    "evidence.inspect.controls",
                    "ЛКМ — вращать    ·    Колесо — масштаб    ·    ПКМ — сдвиг");

            UpdateSideBadge(force: true);

            SetTextVisible(selected != null && detailsCard && detailsCard.gameObject.activeSelf);
        }

        private void UpdateSideBadge(bool force)
        {
            if (sideBadge == null)
                return;

            bool hasActive = inspectStage != null && inspectStage.HasActiveItem;
            sideBadge.transform.parent.gameObject.SetActive(hasActive);
            if (!hasActive)
                return;

            bool isBack = inspectStage.IsShowingBackSide;
            if (!force && isBack == wasShowingBack)
                return;

            wasShowingBack = isBack;
            sideBadge.text = isBack
                ? LocalizationService.GetText("evidence.side.back", "ОБРАТНАЯ СТОРОНА")
                : LocalizationService.GetText("evidence.side.front", "ЛИЦЕВАЯ СТОРОНА");
            sideBadge.color = isBack ? Palette.AccentMemory : Palette.HeroSecondary;
        }

        private static Color GetCategoryAccent(EvidenceCategory category)
        {
            return category == EvidenceCategory.Document || category == EvidenceCategory.PhotoFragment
                ? Palette.AccentMemory
                : Palette.AccentWarm;
        }

        private static string GetCategoryLabel(EvidenceItemSO item)
        {
            if (item == null)
                return string.Empty;

            string cat = item.category switch
            {
                EvidenceCategory.Document => LocalizationService.GetText("evidence.cat.document", "Документ"),
                EvidenceCategory.PhotoFragment => LocalizationService.GetText("evidence.cat.photo", "Фотоснимок"),
                EvidenceCategory.KeyItem => LocalizationService.GetText("evidence.cat.key", "Ключ"),
                _ => LocalizationService.GetText("evidence.cat.keepsake", "Личная вещь")
            };

            if (item.combinePartner != null && item.combinedResult != null)
                return $"{cat} · {LocalizationService.GetText("evidence.tag.fragment", "Фрагмент")}";

            if (item.itemId == "BurnedLetter_Combined" || item.itemId == "Photo_Ashwick_Full")
                return $"{cat} · {LocalizationService.GetText("evidence.tag.combined", "Собрано")}";

            return cat;
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        private void PlayUiSound(AudioClip clip)
        {
            if (uiAudioSource != null && clip != null)
                uiAudioSource.PlayOneShot(clip);
        }
    }
}
