---
title: "Вспышка памяти (Q)"
date: 2026-12-21
tags:
  - mechanic
  - memory-flash
  - core-pillar
status: active
scripts:
  - Assets/_Game/Scripts/Player/MemoryFlashController.cs
  - Assets/_Game/Scripts/Puzzles/MemoryAnchor.cs
  - Assets/_Game/Scripts/Puzzles/MemoryPastLayer.cs
---

# Вспышка памяти (Q)

Назад: [[00_Start_Here|Главная]] · Связано: [[01_Event_Channels_And_UI_Gate|Каналы событий и UIOverlayGate]], [[02_MechanicsLab_Scene|Сцена MechanicsLab]]

Ключевая механика проекта: нажатие `Q` рядом с точкой памяти на время проявляет **временный неинтерактивный слой прошлого** и скрывает выбранные объекты настоящего.

## Компоненты

### 1. `MemoryFlashController` (на игроке)

- Подписывается на `Player/MemoryFlash` (`Q` на клавиатуре, `Button West` на геймпаде) из `PlayerInputActions`.
- Перезарядка: **`cooldown = 5` сек** с момента нажатия. При попытке повторного нажатия во время перезарядки проигрывает `PuzzleSoundCue.CooldownBlocked` (не чаще раза в `0.35s`).
- Не срабатывает, когда `Time.timeScale <= 0`, открыт UI-оверлей (`UIOverlayGate.IsLocked(overlay)`), либо оверлей закрылся в этом же кадре.
- Выбор лучшего якоря (`FindBest`) из всех активных `MemoryAnchor` (игнорируя `EntryOnly`):
  1. `Local` всегда приоритетнее `Story`.
  2. Больший `priority`.
  3. Меньшее квадратичное расстояние до игрока.
  4. Лексикографически меньший `anchorId` (детерминированный тай-брейк).
- При активации вызывает `anchor.TriggerEcho()`, показывает временный субтитр-шёпот (`DialogueManager.ShowTransientSubtitle`) на `anchor.pulseDuration` и поднимает канал `OnMemoryFlashTriggered`.

### 2. `MemoryAnchor` (на точке памяти)

| Поле | По умолчанию | Назначение |
| --- | --- | --- |
| `anchorId` | `""` | Идентификатор точки (`"test"` на стенде) |
| `mode` | `Story` (`Local` на стенде) | `Story` (глобальная/входная) или `Local` (требует дистанцию и угол) |
| `isActiveAnchor` | `true` | Включён ли якорь |
| `priority` | `0` | Приоритет выбора при перекрытии |
| `pulseDuration` | `3` сек | Длительность проявления слоя прошлого |
| `triggerOnceOnEntry` | `false` | Для `Story`: однократный триггер в `OnTriggerStay` |
| `localRadius` | `3 м` | Радиус срабатывания для `Local` |
| `viewAngle` | `360°` | Горизонтальный сектор обзора (`360` — любое направление) |
| `requiredActiveObject` | `null` | Опциональный объект, который должен быть активен в иерархии |
| `whisperText` / `whisperKey` | `""` | Текст/ключ локализации шёпота |

События: `EchoStarted(MemoryAnchor)` и `EchoEnded(MemoryAnchor)`. При отключении компонента (`OnDisable`) импульс автоматически сбрасывается.

### 3. `MemoryPastLayer` (рядом с `MemoryAnchor`)

Управляет визуальным переключением «настоящее ↔ прошлое» и гарантированно откатывает состояние при завершении, прерывании, `OnDisable` или `OnDestroy`.

- **`pastObjects`** — объекты сцены или префабы, показываемые на время `anchor.pulseDuration`. В сцене изначально **выключены**.
  - Если передан префаб (не из сцены), он инстанцируется под неактивным корнем `*_Ghost` (`HideFlags.DontSave`), нейтрализуется и удаляется при восстановлении.
- **`presentObjectsToHide`** — объекты настоящего, временно скрываемые на время импульса (игнорирует сам объект слоя и родителя якоря).
- **Нейтрализация объектов прошлого (`NeutralizePastHierarchy`)**:
  - все `Collider` → `enabled = false` (неинтерактивность и отсутствие столкновений);
  - все `Rigidbody` → `isKinematic = true`, `detectCollisions = false`;
  - все вложенные `IInteractable` и сторонние `MemoryAnchor` → `enabled = false`;
  - все `AudioSource` с `playOnAwake` → остановлены и выключены.
- **Локальный 3D-звук и подпись**:
  - `playLocalSound = true`, `localSoundClip`, `localSoundVolume = 0.75`, `soundMinDistance = 1.5`, `soundMaxDistance = 14`, `soundSourcePoint`.
  - Если клип назначен, создаётся `LocalEchoAudioSource` (`spatialBlend = 1`, логарифмическое затухание, `dopplerLevel = 0`) и подавляется стандартный звук `PuzzleSoundCue.MemoryEcho`.
  - Поддерживает паузу/возобновление аудио при `Time.timeScale <= 0`.
  - `soundCaptionKey` / `soundCaptionFallbackRu` / `soundCaptionFallbackEn` добавляются к шёпоту якоря.
- Есть контекстное меню инспектора **`Preview Past Layer`**.

## Состояние на стенде (`MechanicsLab`)

- Объект: `Q • Память` (`(0, 0.8, 2.4)`), `mode = Local`, `anchorId = "test"`.
- `presentObjectsToHide`: сфера `Present` (без коллайдера).
- `pastObjects`: куб `Past` (в сцене выключен, коллайдер нейтрализуется на время показа).
- Тайминг: **3 сек** показ, **5 сек** перезарядка с момента нажатия (через ~2 сек после возвращения сферы `Q` снова доступен).
