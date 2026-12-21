---
title: "Движение, камера и респавн"
date: 2026-12-21
tags:
  - mechanic
  - player
  - movement
  - camera
status: active
scripts:
  - Assets/_Game/Scripts/Player/ThirdPersonMover.cs
  - Assets/_Game/Scripts/Player/ThirdPersonCameraController.cs
  - Assets/_Game/Scripts/Core/OutOfBoundsRespawn.cs
  - Assets/_Game/Scripts/Player/PlayerInputActions.inputactions
---

# Движение, камера и респавн

Назад: [[00_Start_Here|Главная]] · Связано: [[02_Interaction_System|Взаимодействие (E)]], [[01_Event_Channels_And_UI_Gate|Каналы событий и UIOverlayGate]]

## `ThirdPersonMover`

Компонент передвижения от 3-го лица на базе `CharacterController` (`[RequireComponent(typeof(CharacterController))]`). Настроен под размеренный хоррор-темп: плавное ускорение и торможение, движение относительно камеры, удержание на склонах, **прыжок намеренно отключён** (`RequestJump()` — пустой метод для совместимости).

### Основные параметры (значения по умолчанию)

| Параметр | Значение | Назначение |
| --- | --- | --- |
| `walkSpeed` | `1.65` | Скорость шага |
| `sprintSpeed` | `3.6` | Скорость бега (удержание `Left Shift`) |
| `moveSmoothTime` | `0.16` | Сглаживание разгона |
| `stopSmoothTime` | `0.14` | Сглаживание остановки |
| `airControlFactor` | `0.45` | Множитель контроля в воздухе |
| `rotationSmoothTime` | `0.18` | Плавность поворота по направлению движения |
| `gravity` | `-22` | Гравитация |
| `groundedStickVelocity` | `-2` | Прижатие к земле |
| `terminalFallSpeed` | `-35` | Предельная скорость падения |
| `groundCheckDistance` | `0.08` | Дистанция `SphereCastNonAlloc` проверки земли |
| `groundCheckRadiusScale` | `0.9` | Масштаб радиуса сферы проверки земли |

### Ключевое поведение

- Подписывается на `OnUIOverlayToggled` (`BoolEventChannelSO`): при открытом UI-оверлее ставит ввод на паузу (`SetInputPaused(true)`).
- При подходе к интерактивному объекту (`InteractionSensor`) использует `GuideInteraction(point, remaining)` и `EndInteractionGuide()`, чтобы подход шёл через тот же путь коллизий и склонов, что и обычный `WASD`.
- Убирает составляющую скорости, направленную в стену, в `OnControllerColliderHit`, чтобы не копилась «фантомная» скорость.
- При движении вниз по склону рассчитывает прижимающую вертикальную скорость (`ComputeDownhillStickVelocity`).
- Имеет программные оверрайды ввода (`SetMoveInput`, `SetSprintHeld`) для кат-сцен и тестов.
- `ResetVelocity()` мгновенно обнуляет импульсы (используется при респавне).

## `ThirdPersonCameraController`

Переносимый контроллер Cinemachine-камеры от 3-го лица (`CinemachineCamera`, `CinemachineOrbitalFollow`, `CinemachineInputAxisController`, `CinemachineDeoccluder`, `CinemachineRotationComposer`).

> [!note] На стенде MechanicsLab
> На текущей сцене `MechanicsLab.unity` используется простая `Main Camera`, которая следует за игроком с фиксированным смещением в `BenchController.LateUpdate()`. `ThirdPersonCameraController` готов к подключению на игровых сценах с Cinemachine.

### Возможности

- Блокировка/разблокировка курсора (`lockCursorOnStart = true`, `allowEscapeUnlock = true`, клик ЛКМ повторно захватывает курсор, потеря фокуса освобождает).
- Пауза ввода камеры при открытом UI-оверлее (`OnUIOverlayToggled`) с защитой от срабатывания `Escape` в том же кадре, когда закрылся оверлей.
- Живая синхронизация с [[07_Save_And_Settings|SettingsManager]]: чувствительность мыши, инверсия оси Y, базовый FOV и покачивание камеры.
- Динамика при спринте: `baseFov = 55°` → `sprintFov = 59°`, отъезд орбиты `sprintRadiusPullback = 0.22`.
- Дыхание/покачивание камеры (`UpdateMotionBob`) через `rotationComposer.TargetOffset`.

## `OutOfBoundsRespawn`

Безопасный возврат **только игрока** на `spawnPoint` при входе в триггер воды/пропасти (`OnTriggerEnter`) или падении ниже порога `fallThresholdY = -3f` (проверка в `LateUpdate`).

- Защита от повторного срабатывания: `respawnCooldown = 0.2s` (по `Time.unscaledTime`).
- На время телепорта отключает `CharacterController`, сбрасывает скорость `ThirdPersonMover.ResetVelocity()` (и `Rigidbody`, если не кинематический), вызывает `Physics.SyncTransforms()`, включает `CharacterController` и делает `cc.Move(Vector3.down * 0.05f)`.
- **Не сбрасывает** инвентарь, открытые двери и решённые головоломки.

## Карта ввода (`PlayerInputActions.inputactions`)

Action Map `Player`:

| Action | Тип | Клавиатура/мышь | Геймпад |
| --- | --- | --- | --- |
| `Move` | `Value (Vector2)` | `WASD`, стрелки | `Left Stick` |
| `Look` | `Value (Vector2)` | `Pointer Delta` (`×0.1`) | `Right Stick` (`120, 100`) |
| `Sprint` | `Button` | `Left Shift` | `L3`, `RB` |
| `Interact` | `Button` | `E` | `Button North` |
| `Inventory` | `Button` | `I`, `Tab` | `Select` |
| `MemoryFlash` | `Button` | `Q` | `Button West` |
