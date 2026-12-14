---
title: TASK-03 — Контроллер 3-го лица и камера Cinemachine
tags:
  - task
  - phase-1
status: review
owner: ai
phase: Phase 1
area: player
priority: 1
phase_doc: "[[Phase_1_Movement_And_First_Loop]]"
---

# TASK-03 — Контроллер 3-го лица и камера Cinemachine

## Контекст

Контроллер и камера переделаны под плотный over-the-shoulder ракурс в духе референса (*Silent Hill f*): персонаж смещён в левую треть кадра, камера ближе к плечу и ведёт себя максимально мягко и весомо; передвижение стало более неспешным и плавным (без прыжка), а базовый набор анимаций расширен под подбор предметов с земли, осмотр улик/записок, взаимодействие, вспышку памяти и повороты на месте.

## Какие файлы и сцены можно трогать

- `Assets/_Game/Scripts/Player/` (`PlayerInputActions.inputactions`, `ThirdPersonMover.cs`, `ThirdPersonCameraController.cs`, `MemoryFlashController.cs`)
- `Assets/_Game/Scripts/Interaction/InteractionSensor.cs`
- `Assets/_Game/Art/Animations/` (`PlayerAnimationBridge.cs`, `AC_Rye.controller`) и `Assets/_Game/Art/Models/Characters/SK_Rye_Base.fbx`
- `Assets/_Game/Prefabs/Player/` (`Player.prefab`, `PlayerCameraRig.prefab`, `PF_Rye_Visual.prefab`)
- `tools/blender/build_rye_animations.py` (исходник `Logs/Rye_Young.blend`)
- `Assets/_Game/Scenes/Sandbox_Test.unity` и `Assets/_Game/Scenes/Zone_01_Shore.unity`

## Что сделать

- [x] Настроить Input Actions (`Move`, `Sprint`, `Interact`, `Look`, `Inventory`, `MemoryFlash` — действие `Jump` убрано) через New Input System
- [x] Переделать `ThirdPersonMover.cs` на `CharacterController`: снижены скорости (`walkSpeed = 1.65`, `sprintSpeed = 3.6`), плавная инерция на `Vector3.SmoothDamp` (`moveSmoothTime = 0.16`, `stopSmoothTime = 0.14`, `rotationSmoothTime = 0.18`), гравитация и прилипание к склонам без прыжка (`RequestJump()` отключён), добавлены `SignedTurnRate`, `FaceTowards` и `ApplyActionSlowdown`
- [x] Перенастроить Cinemachine 3 OTS-камеру (`PlayerCameraRig.prefab`) под референс *Silent Hill f*: ближе к плечу (`Radius = 1.85`, `CameraTarget.y = 1.38`, `ScreenPosition = (-0.18, 0.06)`, `VerticalAxis = 7°`), мягкое демпфирование (`PositionDamping = (0.32, 0.36, 0.32)`, `RotationComposer.Damping = (0.22, 0.26)`, `Look Orbit Accel/Decel = 0.08/0.14`), лёгкое дыхание в покое и покачивание шага на `TargetOffset`, плавный откат радиуса и FOV при беге (`55° → 59°`), защита от стен (`CinemachineDeoccluder`)
- [x] Создать в Blender 5.3 и интегрировать 9 Humanoid-анимаций для Rye (`Idle`, `Walk`, `Run`, `PickupLow`, `Interact`, `Inspect`, `MemoryFlash`, `TurnLeft`, `TurnRight`), включить `IK Pass` (`OnAnimatorIK` — мягкий поворот головы к активному `[E]`-объекту или направлению камеры), подключить авто-срабатывание `PickupLow` при подборе улик, `Inspect` при открытом просмотре улик/записок, `Interact` и `MemoryFlash` (`Q`) через `PlayerAnimationBridge.cs` и `InteractionSensor.cs`
- [x] Обновить `Player.prefab`, `PlayerCameraRig.prefab`, `PF_Rye_Visual.prefab`, `AC_Rye.controller` и синхронизировать `Sandbox_Test.unity` и `Zone_01_Shore.unity` (`Tools → Mist & Echo → Apply TASK-03 Silent Hill f Overhaul`)

## Definition of Done (проверка)

- [x] Персонаж плавно ходит и бегает с пониженной скоростью, поворачивается относительно камеры и при взаимодействии, прыжок полностью отключён (`EditMode 47/47`, `PlayMode 49/49`)
- [x] Камера держит плотный OTS-ракурс из-за правого плеча, плавно реагирует на шаг и бег и не уходит внутрь стен и холмов
- [x] Подбор предметов с земли (`PickupLow`), осмотр (`Inspect`), взаимодействие (`Interact`), вспышка памяти (`MemoryFlash`) и повороты на месте (`TurnLeft` / `TurnRight`) проигрываются и проверены визуально без ошибок в Console
