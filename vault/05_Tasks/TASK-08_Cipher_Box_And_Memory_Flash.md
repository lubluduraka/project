---
title: "TASK-08 — Шкатулка с шифром и вспышки воспоминаний (Memory Flash)"
tags:
  - task
  - phase-2
status: todo
owner: ai
phase: Phase 2
area: puzzle
priority: 1
phase_doc: "[[Phase_2_Puzzles_And_Quests]]"
---

# TASK-08 — Шкатулка с шифром (`CipherBoxPuzzle`) и вспышки воспоминаний

## Контекст

Реализация двух фирменных механик из [[01_GDD_Concept]]:
1. Классическая шкатулка/замок с 3–4-значным кодом (подсказки берутся из фото, писем и диалогов).
2. «Вспышка воспоминания» (`Q` / триггеры) — мягкий визуальный ориентир в тумане в духе *Ghost of Tsushima*, ведущий к памятным местам.

## Какие файлы и сцены можно трогать

- `Assets/_Game/Scripts/Puzzles/`
- `Assets/_Game/Scripts/Player/MemoryFlashController.cs`
- `Assets/_Game/Prefabs/Puzzles/`
- `Assets/_Game/Prefabs/UI/`

## Что сделать

- [ ] Создать `CipherBoxPuzzle.cs` (`IInteractable`) + `CipherBoxUI` с 3–4 вращающимися дисками / цифрами и событием `onSolved`
- [ ] Создать `KeyLockInteractable.cs` для запертых подвалов/чердаков (проверяет ключ в `EvidenceInventory`)
- [ ] Создать `MemoryFlashController.cs` (нажатие `Q` с кулдауном) и `MemoryAnchor.cs` — при активации мягко подсвечивает ближайший актуальный ориентир цветом `AccentMemory` (`#78B7B2`) и выдаёт короткий текстовый/звуковой отголосок

## Definition of Done (проверка)

- [ ] Ввод правильного кода на шкатулке вызывает `onSolved` и выдаёт квестовую улику / открывает проход
- [ ] Нажатие `Q` в тумане даёт читаемый визуальный импульс к активному ориентиру без миникарты
