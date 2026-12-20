---
title: LEGACY-06 — Возврат на берег и выход из первой зоны
summary: Возврат на берег и выход из первой зоны
legacy_id: TASK-14
slice: legacy
chapter: Исходный срез · Phase 1
phase: Phase 1
sprint: 0
sequence: 6
status: done
owner: friend
ai_mode: ai-safe
scene_lock: Zone_01_Shore
priority: 1
area: level
focus_q: false
depends_on: []
source: '[[Phase_1_Movement_And_First_Loop]]'
phase_doc: '[[Phase_1_Movement_And_First_Loop]]'
tags:
- task
- phase-1
- legacy-slice
aliases:
- TASK-14
- TASK-14_Shore_Respawn_And_Exit
---

# LEGACY-06 — Возврат на берег и выход из первой зоны

> [!info] Исходный срез
> Крушение в прологе проигрывается один раз, респавн остаётся отдельным. См. [[TASK-12_Shipwreck|TASK-12]].

## Контекст

Автор [[LEGACY-05_Zone1_Greybox_And_First_Puzzle|LEGACY-05]] расставляет точки на берегу. Ему нужны два готовых компонента, которые можно проверить ещё до появления второй зоны. Возврат после падения сохраняет прогресс, а явный рестарт демо начинает прохождение заново.

## Какие файлы и сцены можно трогать

- `Assets/_Game/Scripts/Core/OutOfBoundsRespawn.cs` и `ZoneTransitionTrigger.cs` в той же папке (`ThirdPersonMover.ResetVelocity()`).
- `Assets/_Game/Scripts/UI/DemoCompleteUI.cs`, `Assets/_Game/Prefabs/Puzzles/PF_ZoneTransitionTrigger.prefab`, панель завершения демо `Assets/_Game/Prefabs/UI/PF_DemoCompleteUI.prefab`, её строки (`demo.complete.*`) в `Assets/_Game/ScriptableObjects/Localization/LocalizationStrings.asset`, билдер `Assets/_Game/Scripts/Editor/ShoreRespawnAndExitBuilder.cs` и PlayMode-тесты `Assets/_Game/Tests/PlayMode/Task14ShoreRespawnAndExitPlayModeTests.cs`.
- Сцены `.unity` и `EditorBuildSettings.asset` не изменялись — сохранение сцен и настройка Build Profiles остаются за автором зоны.

## Что сделать

- [x] Передать точку `PlayerSpawnPoint` через инспектор (`OutOfBoundsRespawn.spawnPoint`). При падении или входе игрока в триггер воды возвращает только игрока на безопасную позицию, сбрасывает инерцию (`ThirdPersonMover.ResetVelocity()` / `Rigidbody`), пересинхронизирует физику и проверяет, что `CharacterController` снова принимает движение.
- [x] Разместить выход за створкой (`PF_ZoneTransitionTrigger.prefab`). До открытия ворот триггер выключен (`startLocked = true`). Поддерживает прямое подключение к `KeyLockInteractable.onUnlocked` (подписка на `unlockSource` или вызов `Unlock()` / `SetExitEnabled(true)`).
- [x] Если целевая сцена недоступна, показать один локализованный (RU/EN) экран завершения демо `PF_DemoCompleteUI.prefab` (`DemoCompleteUI`) с кнопкой рестарта (`Enter` / клик). Используется `UIOverlayGate`, управление освобождается при закрытии и перед рестартом.
- [x] Когда доступен загрузчик из [[LEGACY-09_Zone2_Zone3_Quest_State_And_Two_Endings|LEGACY-09]], передаёт один запрос `SceneLoader.Request(targetScene, true)` с защитой от множественных коллайдеров игрока (`_transitionPending`) и сбросом блокировки при ошибке загрузки (с коротким cooldown `0.25s`, сбрасываемым при выходе из триггера).

## Definition of Done (проверка)

- [x] Падение с ключом (`Key_ShoreGate`), затем вход в триггер воды после открытия ворот (`KeyLockInteractable.IsUnlocked == true`) сохраняют инвентарь и состояние двери; игрок сразу двигается; посторонние объекты респавн не вызывают (`Task14ShoreRespawnAndExitPlayModeTests`).
- [x] Несколько коллайдеров на игроке вызывают ровно один переход; без второй зоны открывается одна панель `DemoCompleteUI` на RU/EN, закрытие/рестарт освобождает `UIOverlayGate`, стартовые улики выданы по одному разу (`EditMode 48/48`, `PlayMode 54/54`, Console без ошибок).
- [x] Памятка с именами полей и порядком подключения подготовлена ниже. Реальный переход с загрузкой чекпоинта в `Zone_02_House` уже интегрирован в `SceneLoader` и `QuestManager` в рамках [[LEGACY-09_Zone2_Zone3_Quest_State_And_Two_Endings|LEGACY-09]].

## Памятка для автора LEGACY-05 (имена полей и порядок подключения)

### 1. Возврат с воды / обрыва — `OutOfBoundsRespawn`
1. Повесить компонент `MistAndEcho.Core.OutOfBoundsRespawn` на триггер воды / зоны падения (с `BoxCollider`, `Is Trigger = true`).
2. Поля инспектора:
   - `spawnPoint` (`Transform`) — указать объект `PlayerSpawnPoint`.
   - `playerController` (`CharacterController`, опционально) — можно оставить пустым (резолвится автоматически по `ThirdPersonMover` или тегу `Player`).
   - `playerTag` (`string`, по умолчанию `"Player"`).
   - `monitorFallThreshold` (`bool`, по умолчанию `true`) и `fallThresholdY` (`float`, по умолчанию `-3`).
   - `respawnCooldown` (`float`, по умолчанию `0.2`).

### 2. Выход из зоны — `PF_ZoneTransitionTrigger.prefab` (`ZoneTransitionTrigger`)
1. Поставить префаб за створкой ворот. `BoxCollider` по умолчанию выключен (`Is Trigger = true`).
2. Поля инспектора:
   - `targetScene` (`string`) — целевая сцена (`"Zone_02_House"`).
   - `unlockSource` (`KeyLockInteractable`) — если указать замок ворот, `ZoneTransitionTrigger` сам подпишется на `onUnlocked` и включит коллайдер (либо можно вручную привязать `KeyLockInteractable.onUnlocked → ZoneTransitionTrigger.Unlock()`).
   - `startLocked` (`bool`, по умолчанию `true`).
   - `overlayChannel` (`BoolEventChannelSO`) — `OnUIOverlayToggled.asset`.
   - `demoCompletePrefab` (`DemoCompleteUI`) — `Assets/_Game/Prefabs/UI/PF_DemoCompleteUI.prefab` (уже прописан в префабе).
   - `playerTag` (`string`, `"Player"`).
   - Поля `gate` (`ShoreGateDemo`) и `quests` (`QuestManager`) оставлены для совместимости с существующими сценами `Zone_01_Shore` / `Zone_02_House`; для отдельного триггера оставлять пустыми.

## Результат проверки · шаг 0

15–16.12.2026 · Unity 6000.7.0f1 · `e569d4c` и локальные правки · [[step 0|Общий отчёт и сценарий приёмки]]

Прошли четыре Task14ShoreRespawnAndExitPlayModeTests. Проверены пробуждение, падение, сохранность ключа и замка, повторный вход и запасной экран RU/EN. В обоих пеших проходах выход за створкой загрузил Zone_02_House.
