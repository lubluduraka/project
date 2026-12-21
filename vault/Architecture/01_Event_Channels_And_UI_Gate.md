---
title: "Каналы событий и UIOverlayGate"
date: 2026-12-21
tags:
  - architecture
  - events
  - ui-gate
status: active
scripts:
  - Assets/_Game/Scripts/Narrative/UIOverlayGate.cs
  - Assets/_Game/Scripts/Core/BoolEventChannelSO.cs
  - Assets/_Game/ScriptableObjects/Events/
---

# Каналы событий и UIOverlayGate

Назад: [[00_Start_Here|Главная]] · Связано: [[02_MechanicsLab_Scene|Сцена MechanicsLab]]

Системы в `stilstill-reborn` слабо связаны между собой через `ScriptableObject`-каналы в `Assets/_Game/ScriptableObjects/Events/`:

| Asset | Назначение |
| --- | --- |
| `OnUIOverlayToggled` | Блокировка/разблокировка ввода игрока и камеры при открытии UI |
| `OnInteractionPromptChanged` | Обновление подсказки `E` из `InteractionSensor` |
| `OnMemoryFlashTriggered` | Событие успешного срабатывания вспышки памяти `Q` |
| `OnEvidenceInventoryChanged` | Изменение состава инвентаря |
| `OnEvidenceCombined` | Объединение пары предметов в результат (`part-a + part-b → key`) |
| `OnCipherBoxRequested` | Запрос открытия интерфейса кодовой шкатулки |
| `OnDialogueRequested` | Запрос запуска `DialogueSequenceSO` |
| `OnNoteRequested` | Запрос открытия записки (`NoteData`) |
| `OnSubtitleLineRequested` | Показ разовой строки субтитров |

## `UIOverlayGate` (LIFO-стек блокировок)

Статический координатор поверх `BoolEventChannelSO` (`OnUIOverlayToggled`), гарантирующий, что вложенные UI-оверлеи (диалог, инвентарь, шкатулка, головоломки) не вернут управление игроку раньше времени и не съедят одно и то же нажатие закрытия.

- **`Acquire(channel, owner)`** — добавляет владельца в стек; событие `channel.Raise(true)` отправляется только на переходе `0 → 1`.
- **`Release(channel, owner)`** — снимает владельца, записывает `LastReleaseFrames[channel] = Time.frameCount`; событие `channel.Raise(false)` отправляется только на переходе `1 → 0`.
- **`IsTopOwner(channel, owner)`** — проверяет, что ввод обрабатывает только верхний активный оверлей.
- **`GetLastReleaseFrame(channel)`** — защита от повторного срабатывания `E`/`Q`/`Esc` в кадре закрытия UI.
- **`PruneDeadOwners(channel)`** — автоматически вычищает уничтоженные `UnityEngine.Object`, чтобы стек не залип навсегда.

```mermaid
flowchart TB
    Overlay["UIOverlayGate<br/>(OnUIOverlayToggled)"]
    Inventory["Инвентарь (BenchController)"] --> Overlay
    Cipher["Шкатулка (BenchController)"] --> Overlay
    Dialogue["DialogueManager"] --> Overlay
    Photo["PhotoAlignmentPuzzle"] --> Overlay

    Overlay -->|"true / false"| Mover["ThirdPersonMover"]
    Overlay -->|"true / false"| Cam["ThirdPersonCameraController"]
    Overlay -->|"true / false"| Sensor["InteractionSensor"]
    Overlay -->|"IsLocked / LastReleaseFrame"| Flash["MemoryFlashController"]
```
