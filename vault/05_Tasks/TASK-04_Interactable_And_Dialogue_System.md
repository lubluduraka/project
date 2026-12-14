---
title: "TASK-04 — Система взаимодействия (IInteractable), диалоги и улики"
tags:
  - task
  - phase-1
status: todo
owner: ai
phase: Phase 1
area: narrative
priority: 2
phase_doc: "[[Phase_1_Movement_And_First_Loop]]"
---

# TASK-04 — Система взаимодействия (`IInteractable`), диалоги и стартовые улики

## Контекст

Основа для общения с 2–3 жителями, чтения писем и подбора предметов в мире: игрок нажимает `E`, видит контекстную подсказку и открывает короткие реплики или записку.

## Какие файлы и сцены можно трогать

- `Assets/_Game/Scripts/Interaction/`
- `Assets/_Game/Scripts/Narrative/`
- `Assets/_Game/ScriptableObjects/Events/`
- `Assets/_Game/Prefabs/UI/`

## Что сделать

- [ ] Создать интерфейс `IInteractable` и `InteractionSensor.cs` на игроке (луч/сфера перед героем)
- [ ] Создать минималистичный UI подсказки (`[E] ...`) и панель субтитров в палитре `ShadowCool`
- [ ] Создать событие `OnUIOverlayToggled(bool)` для паузы управления при чтении записок/осмотре улик
- [ ] Создать `DialogueSequenceSO`, `DialogueManager.cs` и `ReadableNoteInteractable.cs`

## Definition of Done (проверка)

- [ ] При взаимодействии с NPC или запиской аккуратно открываются субтитры/текст, а управление корректно возвращается
- [ ] При наведении на тестовый объект показывается и срабатывает `[E]`
