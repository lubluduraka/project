---
title: "stilstill-reborn · Главная"
date: 2026-12-21
tags:
  - hub
  - index
  - stilstill-reborn
status: active
aliases:
  - Главная
  - Start Here
  - stilstill-reborn
---

# stilstill-reborn

Техническая база нового проекта **stilstill-reborn** (Unity `6000.7.0f1`). Текущая ветка `main` содержит переносимые игровые механики и единственную сцену-стенд `stilstill-reborn/Assets/Scenes/MechanicsLab.unity` без сюжетных данных и художественных ресурсов.

> [!info] Синхронизация с Git
> Хранилище `vault/` лежит рядом с `stilstill-reborn/` в корне репозитория `lubluduraka/project` (ветка `main`).
> Плагин **obsidian-git** настроен с `basePath: ".."` и `limitToVault: true`: автосохранение каждые **5 минут**, `autoPullOnBoot: true`, `pullBeforePush: true`, формат коммита `docs(vault): sync {{date}}`.

## Карта разделов

### Механики (`Mechanics/`)

| Раздел | Статус на стенде | Основные скрипты |
| --- | --- | --- |
| [[01_Movement_And_Camera\|Движение, камера и респавн]] | В сцене (`ThirdPersonMover`, `OutOfBoundsRespawn`); камера стенда — с фиксированным смещением | `ThirdPersonMover`, `ThirdPersonCameraController`, `OutOfBoundsRespawn` |
| [[02_Interaction_System\|Взаимодействие (E)]] | В сцене | `InteractionSensor`, `IInteractable`, `PlayerContext`, `DialogueInteractable`, `ReadableNoteInteractable` |
| [[03_Memory_Flash_Q\|Вспышка памяти (Q)]] | В сцене (станция `Q • Память`) | `MemoryFlashController`, `MemoryAnchor`, `MemoryPastLayer` |
| [[04_Evidence_And_Inventory\|Инвентарь и объединение предметов]] | В сцене (`part-a` + `part-b` = `key`) | `EvidenceInventory`, `EvidenceItemSO`, `EvidencePickupInteractable` |
| [[05_Puzzles\|Головоломки и замки]] | На стенде: шкатулка `417` и замок; в библиотеке: `PhotoAlignmentPuzzle`, `FieldLinePuzzle`, `SwingShutter` | `CipherBoxPuzzle`, `KeyLockInteractable`, `PhotoAlignmentPuzzle`, `FieldLinePuzzle`, `SwingShutter`, `PuzzleFeedback` |
| [[06_Narrative_And_Localization\|Диалоги, записки и локализация]] | Каркас без старых реплик; `DialogueManager` в сцене | `DialogueManager`, `DialogueSequenceSO`, `ReadableNoteSO`, `QuestStepSO`, `LocalizationService` |
| [[07_Save_And_Settings\|Сохранения и настройки]] | В сцене (`F5`/`F9`, файл `mechanics.json`) | `SaveSystem`, `GameStateManager`, `CheckpointSaveProbe`, `SettingsManager`, `GameSettingsData` |

### Архитектура и стенд (`Architecture/`)

- [[01_Event_Channels_And_UI_Gate|Каналы событий и UIOverlayGate]] — 9 `ScriptableObject`-каналов и LIFO-стек блокировки управления.
- [[02_MechanicsLab_Scene|Сцена MechanicsLab и BenchController]] — схема стенда, управление и сборка сцены через `BenchBuilder`.

### Проверки (`QA/`)

- [[01_Automated_Checks|Автопроверки (Core и Play)]] — `RebornChecks.Core`, `RebornChecks.Play`, что именно проверяется и как запускать.

## Быстрая шпаргалка по управлению на стенде

| Клавиша | Действие |
| --- | --- |
| `WASD` / стрелки | Ходьба (относительно камеры) |
| `Left Shift` | Бег (прыжка нет) |
| `Q` | Временный слой прошлого возле сферы `Q • Память` (3 сек, перезарядка 5 сек) |
| `E` | Взаимодействие с объектом |
| `Tab` / `I` | Открыть/закрыть инвентарь (`←` / `→` выбор, `Esc` закрыть) |
| `0–9`, `Backspace`, `Enter`, `Esc` | Ввод кода на кодовой шкатулке (`417`) |
| `F5` / `F9` | Сохранить / загрузить `mechanics.json` |

## Поток взаимодействия на стенде

```mermaid
flowchart LR
    Start["Старт (x=0, z=0.05)"] --> Q["Q • Память<br/>(сфера ↔ куб прошлого)"]
    Q --> Pickup["Деталь A<br/>(part-a)"]
    Pickup --> Box["Код • 417<br/>(выдаёт part-b)"]
    Box --> Combine["Автообъединение<br/>part-a + part-b → key"]
    Combine --> Door["Замок<br/>(дверь открывается)"]
    Door --> Save["F5 / F9<br/>mechanics.json"]
```
