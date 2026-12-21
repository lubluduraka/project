---
title: "Инвентарь и объединение предметов"
date: 2026-12-21
tags:
  - mechanic
  - inventory
  - evidence
status: active
scripts:
  - Assets/_Game/Scripts/Evidence/EvidenceInventory.cs
  - Assets/_Game/Scripts/Evidence/EvidenceItemSO.cs
  - Assets/_Game/Scripts/Evidence/EvidencePickupInteractable.cs
  - Assets/_Game/Scripts/Evidence/EvidenceEventChannelSO.cs
---

# Инвентарь и объединение предметов

Назад: [[00_Start_Here|Главная]] · Связано: [[02_Interaction_System|Взаимодействие (E)]], [[07_Save_And_Settings|Сохранения и настройки]]

## `EvidenceItemSO`

`ScriptableObject` (`CreateAssetMenu: Mist & Echo/Evidence/Evidence Item`) описывает предмет/улику.

- Категории (`EvidenceCategory`): `Document`, `PhotoFragment`, `KeyItem`, `Keepsake`.
- Идентификация и тексты: `itemId`, `title` / `titleKey`, `description` / `descriptionKey`.
- Визуал и 2D/3D осмотр: `iconSprite`, `inspectSprite` / `inspectTextureKey`, `inspectPrefab`, `backInspectSprite` / `backInspectTextureKey`, `inspectInitialEuler`, `inspectDefaultDistance = 0.65`, `inspectScale = 1`, `canFlip = true`.
- **Объединение**: `combinePartner` + `combinedResult`.

## `EvidenceInventory`

Хранит список подобранных предметов на игроке.

- `startingItems` — стартовые предметы (добавляются в `Awake`).
- `catalog` — полный каталог допустимых `EvidenceItemSO` (используется при загрузке сохранений через `ImportIds` и при `GameStateManager.Capture`).
- События:
  - `InventoryChanged` + канал `OnEvidenceInventoryChanged`.
  - `ItemCombined(partner, added, result)` + канал `OnEvidenceCombined`.

### Правила добавления и автообъединения (`Insert`)

1. Предмет с пустым `itemId`, дубликат по `itemId` или предмет, чья собранная версия (`combinedResult`) уже в инвентаре, **не добавляется**.
2. Если в инвентаре лежат части предмета, для которых добавляемый является `combinedResult`, они удаляются (готовый документ/ключ заменяет фрагменты).
3. Если у предмета заданы `combinePartner` и `combinedResult`, и `combinePartner` уже есть в инвентаре:
   - `combinePartner` удаляется;
   - вместо обеих частей добавляется `combinedResult`;
   - вызываются `ItemCombined` и `OnEvidenceCombined`.

### Экспорт / импорт

- `ExportIds()` → `List<string>` текущих `itemId`.
- `ImportIds(IEnumerable<string>)` → атомарно восстанавливает инвентарь по `catalog`; если хотя бы один ID отсутствует в каталоге, возвращает `false` и не портит текущий инвентарь.

## `EvidencePickupInteractable`

Реализует `IInteractable`:

- Подсказка: `evidence.take` (fallback `"Взять"`) + `: ` + `evidenceItem.Title`.
- При подборе вызывает `inventory.AddItem(evidenceItem)` и выключает объект (`gameObject.SetActive(false)`).
- Если предмет (или его `combinedResult`) уже в инвентаре, объект всё равно скрывается.
- Опционально показывает шёпот через `pickupWhisperKey`.

## Предметы на стенде (`Assets/Lab/`)

| Asset | `itemId` | `title` | `combinePartner` | `combinedResult` | Где получить |
| --- | --- | --- | --- | --- | --- |
| `part-a.asset` | `part-a` | `Деталь A` | `part-b` | `key` | Подобрать (`E`) на станции `Деталь A` |
| `part-b.asset` | `part-b` | `Деталь B` | `part-a` | `key` | Награда из шкатулки `Код • 417` |
| `key.asset` | `key` | `Ключ` | — | — | Автообъединение `part-a` + `part-b` |
