---
title: LEGACY-03 — Контроллер 3-го лица и камера Cinemachine
summary: Контроллер 3-го лица и камера Cinemachine
legacy_id: TASK-03
slice: legacy
chapter: Исходный срез · Phase 1
phase: Phase 1
sprint: 0
sequence: 3
status: done
owner: me
ai_mode: ai-safe
scene_lock: Player.prefab
priority: 1
area: player
focus_q: false
depends_on: []
source: '[[Phase_1_Movement_And_First_Loop]]'
phase_doc: '[[Phase_1_Movement_And_First_Loop]]'
tags:
- task
- phase-1
- legacy-slice
aliases:
- TASK-03
- TASK-03_Third_Person_Controller_And_Camera
---

# LEGACY-03 — Контроллер 3-го лица и камера Cinemachine

## Контекст

Контроллер и камера переделаны под плотный over-the-shoulder ракурс в духе референса (*Silent Hill f*): персонаж смещён в левую треть кадра, камера ближе к плечу и ведёт себя максимально мягко и весомо; передвижение стало более неспешным и плавным (без прыжка), а базовый набор анимаций расширен под подбор предметов с земли, осмотр улик/записок, взаимодействие, вспышку памяти и повороты на месте.

## Какие файлы и сцены можно трогать

- `Assets/_Game/Scripts/Player/` (`PlayerInputActions.inputactions`, `ThirdPersonMover.cs`, `ThirdPersonCameraController.cs`, `ShoreWakeUpSequence.cs`, `MemoryFlashController.cs`)
- `Assets/_Game/Scripts/Interaction/InteractionSensor.cs`
- `Assets/_Game/Scripts/Narrative/UIOverlayGate.cs`
- `Assets/_Game/Art/Animations/` (`PlayerAnimationBridge.cs`, `AC_Rye.controller`) и `Assets/_Game/Art/Models/Characters/SK_Rye_Base.fbx`
- `Assets/_Game/Prefabs/Player/` (`Player.prefab`, `PlayerCameraRig.prefab`, `PF_Rye_Visual.prefab`)
- `tools/blender/build_rye_animations.py` (исходник `Logs/Rye_Young_preTask03.blend` → `Logs/Rye_Young.blend`)
- `Assets/_Game/Scenes/Sandbox_Test.unity` и `Assets/_Game/Scenes/Zone_01_Shore.unity`

## Что сделать

- [x] Настроить Input Actions (`Move`, `Sprint`, `Interact`, `Look`, `Inventory`, `MemoryFlash` — действие `Jump` убрано) через New Input System
- [x] Переделать `ThirdPersonMover.cs` на `CharacterController`: снижены скорости (`walkSpeed = 1.65`, `sprintSpeed = 3.6`), плавная инерция на `Vector3.SmoothDamp` (`moveSmoothTime = 0.16`, `stopSmoothTime = 0.14`, `rotationSmoothTime = 0.18`), гравитация и прилипание к склонам без прыжка (`RequestJump()` отключён), добавлены `SignedTurnRate`, `FaceTowards`, `ApplyActionSlowdown` и `SetSequenceLocked`
- [x] Перенастроить Cinemachine 3 OTS-камеру (`PlayerCameraRig.prefab`) под референс *Silent Hill f*: ближе к плечу (`Radius = 1.85`, `CameraTarget.y = 1.38`, `ScreenPosition = (-0.18, 0.06)`, `VerticalAxis = 7°`), мягкое демпфирование (`PositionDamping = (0.32, 0.36, 0.32)`, `RotationComposer.Damping = (0.22, 0.26)`, `Look Orbit Accel/Decel = 0.08/0.14`), лёгкое дыхание в покое и покачивание шага на `TargetOffset`, плавный откат радиуса и FOV при беге (`55° → 59°`), защита от стен (`CinemachineDeoccluder`)
- [x] Доработать AAA-пластику рук, ладоней и локомоции в `tools/blender/build_rye_animations.py`: скульпт расслабленных согнутых пальцев и ладоней (`sculpt_relaxed_hands`, 1190 вершин на `Rye_Body`), многогармонический `Idle`, биомеханический `Walk` / `Run` с перекатом стопы и носка (`ToeBase`) и отставанием предплечий/кистей по фазе (`15` Humanoid-клипов в `SK_Rye_Base.fbx`, общий бюджет моделей `8.24 MB < 15 MB`)
- [x] Добавить вступительную анимацию и сцену пробуждения на берегу (`WakeUpShore`, 5.0с + `ShoreWakeUpSequence` в `Zone_01_Shore.unity`): гг лежит на берегу, приподнимает голову, опирается на ладони и колени и плавно встаёт с подъёмом OTS-камеры и авто-пропуском при открытии UI / телепорте
- [x] Добавить индивидуальные анимации под каждый тип `IInteractable` (`PickupLow`, `PickupMid`, `ReadNote`, `TalkListen`, `UnlockDoor`, `OperatePuzzle`, `Interact`, `Inspect`, `MemoryFlash`) и реальный Hand IK контакт в `PlayerAnimationBridge.cs` (`AvatarIKGoal.RightHand` + `LeftHand` для шкатулки, локтевые hints, ограничение анатомической досягаемости `0.72 м` к точной точке контакта из `InteractionSensor.ComputeHandContactPoint`)
- [x] Обновить `Player.prefab`, `PlayerCameraRig.prefab`, `PF_Rye_Visual.prefab`, `AC_Rye.controller` (`AnimatorCullingMode.AlwaysAnimate`, `iKPass = true`) и синхронизировать `Sandbox_Test.unity` и `Zone_01_Shore.unity` (`Tools → Mist & Echo → Apply LEGACY-03 Silent Hill f Overhaul`)

## Definition of Done (проверка)

- [x] Персонаж плавно ходит и бегает с пониженной скоростью, поворачивается относительно камеры и при взаимодействии, прыжок полностью отключён (`EditMode 48/48`, `PlayMode 50/50`)
- [x] Камера держит плотный OTS-ракурс из-за правого плеча, плавно реагирует на шаг и бег и не уходит внутрь стен и холмов
- [x] Расслабленные кисти/ладони, вступление `WakeUpShore` на берегу, все 6 индивидуальных анимаций взаимодействий + точный Hand IK контакт (`HAND_IK_PROOF: weight=1.00, dist=0.049m`), осмотр (`Inspect`), вспышка памяти (`MemoryFlash`) и повороты на месте (`TurnLeft` / `TurnRight`) проверены автотестами и визуально по рендерам (`Logs/RyeHandsCloseup.png`, `Logs/RyeWakeUpStart.png`, `Logs/RyeWakeUpMid.png`, `Logs/RyeHandIKContact.png`, `Logs/RyeTalkListen.png`, `Logs/RyeOperatePuzzle.png`, `Logs/RyeWalk.png`) без ошибок в Console

## Доработка по ревью (15.12.2026)

- В `ShoreWakeUpSequence.cs` добавлен автопропуск вступительной анимации при загрузке сохранения с уже начатым прогрессом (`solvedIds` или шаг дальше стартового) и мягкий ручной пропуск через `1.0 с` (`Space` / `E` / `Enter` / нижняя кнопка геймпада).
- В `ThirdPersonCameraController.cs` добавлен переключаемый параметр `cameraBobEnabled` (`SetCameraBobEnabled`) с мгновенным обнулением `TargetOffset` (подключён к `SettingsManager` / `SettingsMenuUI`).
- В `ThirdPersonMover.cs` неиспользуемое сериализованное поле `jumpAction` скрыто в Inspector атрибутом `[HideInInspector]`.
- Проверено в полном прогоне (`Unity 6000.7.0f1`, изолированная копия): PlayMode **67/67 Passed** (`Review5PolishPlayModeTests` + `ThirdPersonControllerPlayModeTests`), EditMode **60/61 Passed** (единственное не относящееся падение — `Task06AssetPackEditModeTests` по `Smoothness` у `AshwickProps`).

## Результат проверки · шаг 0

15–16.12.2026 · Unity 6000.7.0f1 · `e569d4c` и локальные правки · [[step 0|Общий отчёт и сценарий приёмки]]

В Sandbox_Test и на берегу проверены управление, камера у стены, повороты к предметам, разные высоты подбора и возврат управления. Все 20 тестов ThirdPersonControllerPlayModeTests прошли. Обе сюжетные ветки пройдены пешком через контроллер.
