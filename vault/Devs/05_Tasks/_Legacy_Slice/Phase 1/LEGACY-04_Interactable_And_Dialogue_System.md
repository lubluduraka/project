---
title: LEGACY-04 — Система взаимодействия (IInteractable), диалоги и улики
summary: Система взаимодействия (IInteractable), диалоги и улики
legacy_id: TASK-04
slice: legacy
chapter: Исходный срез · Phase 1
phase: Phase 1
sprint: 0
sequence: 4
status: done
owner: me
ai_mode: ai-safe
scene_lock: Scripts / Core
priority: 2
area: narrative
focus_q: false
depends_on: []
source: '[[Phase_1_Movement_And_First_Loop]]'
phase_doc: '[[Phase_1_Movement_And_First_Loop]]'
tags:
- task
- phase-1
- legacy-slice
aliases:
- TASK-04
- TASK-04_Interactable_And_Dialogue_System
---

# LEGACY-04 — Система взаимодействия (`IInteractable`), диалоги и стартовые улики

## Контекст

Основа для общения с 2–3 жителями, чтения писем и подбора предметов в мире: игрок нажимает `E`, видит контекстную подсказку и открывает короткие реплики или записку.

## Какие файлы и сцены можно трогать

- `Assets/_Game/Scripts/Interaction/`
- `Assets/_Game/Scripts/Narrative/`
- `Assets/_Game/ScriptableObjects/Events/`
- `Assets/_Game/Prefabs/UI/`

## Что сделать

- [x] Создать интерфейс `IInteractable` и `InteractionSensor.cs` на игроке (луч/сфера перед героем)
- [x] Создать минималистичный UI подсказки (`[E] ...`) и панель субтитров в палитре `ShadowCool`
- [x] Создать событие `OnUIOverlayToggled(bool)` для паузы управления при чтении записок/осмотре улик
- [x] Создать `DialogueSequenceSO`, `DialogueManager.cs` и `ReadableNoteInteractable.cs`

## Definition of Done (проверка)

- [x] При взаимодействии с NPC или запиской аккуратно открываются субтитры/текст, а управление корректно возвращается
- [x] При наведении на тестовый объект показывается и срабатывает `[E]`
