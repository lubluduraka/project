---
title: "Система взаимодействия (E)"
date: 2026-12-21
tags:
  - mechanic
  - interaction
status: active
scripts:
  - Assets/_Game/Scripts/Interaction/InteractionSensor.cs
  - Assets/_Game/Scripts/Interaction/IInteractable.cs
  - Assets/_Game/Scripts/Interaction/InteractionPromptState.cs
  - Assets/_Game/Scripts/Interaction/InteractionPromptEventChannelSO.cs
  - Assets/_Game/Scripts/Interaction/PlayerContext.cs
  - Assets/_Game/Scripts/Interaction/DialogueInteractable.cs
  - Assets/_Game/Scripts/Interaction/ReadableNoteInteractable.cs
---

# Система взаимодействия (E)

Назад: [[00_Start_Here|Главная]] · Связано: [[01_Movement_And_Camera|Движение, камера и респавн]], [[01_Event_Channels_And_UI_Gate|Каналы событий и UIOverlayGate]]

## Контракт `IInteractable`

Все интерактивные объекты в мире реализуют интерфейс `IInteractable`:

- `GetPromptText()` — текст подсказки (через `LocalizationService` с fallback).
- `CanInteract()` — доступность действия в текущем состоянии.
- `Interact(PlayerContext context)` — выполнение действия, вызывается только после подхода и фазы контакта.

`PlayerContext` передаёт в объект ссылки на `PlayerObject`, камеру, `InteractionSensor` и `ThirdPersonMover`.

## `InteractionSensor`

Находится на игроке. Ищет лучший доступный `IInteractable` гибридным способом:

1. **`SphereCastNonAlloc`** вперёд по направлению взгляда (`aimDirection`) — объекты прямо перед игроком получают приоритет (`directBonus = -0.35f`).
2. **`OverlapSphereNonAlloc`** вокруг точки сенсора — подхватывает близкие объекты на уровне пояса и пола, даже если камера смотрит немного мимо.

### Параметры детекции (по умолчанию)

| Параметр | Значение |
| --- | --- |
| `interactionRange` | `2.6 м` |
| `sphereCastRadius` | `0.45 м` |
| `maxViewAngle` | `80°` |
| `originHeightOffset` | `1.15 м` |
| `checkLineOfSight` | `true` (луч до `bounds.center` и до `closestPoint`) |
| `keyPromptLabel` | `"E"` |

Оценка кандидата: `score = distance - 0.85 * bestAlignment + directBonus` (чем меньше, тем лучше). Очень близкие объекты (`distance <= sphereCastRadius * 1.5`) проходят без проверки угла.

### Фаза автоподхода и контакта

При нажатии `E` (`TryInteract()`):

1. Цель и её конкретный `Collider` фиксируются (поворот камеры больше не меняет получателя).
2. `ThirdPersonMover.GuideInteraction()` подводит и поворачивает игрока к цели (таймаут `3.5s`).
   - Дистанция остановки: `0.92 м` для `DialogueInteractable`, `0.43 м` для остальных.
   - Условие выравнивания: `dot(forward, horizontal.normalized) > 0.963`.
3. Если игрок отклоняет стик/нажимает новое направление движения, подход отменяется (`MovementInterrupted()`). Если `E` нажата на ходу в ту же сторону — подход продолжается.
4. Запускается короткая задержка контакта (под будущую анимацию руки):
   - диалог: `0.06s`;
   - низкий объект (`contact.y < player.y + 0.72`): `0.43s`;
   - обычный объект: `0.29s`.
5. Вызывается `Interacted` и `target.Interact(PlayerContext)`.

> [!tip] Защита от двойного нажатия
> После закрытия UI-оверлея (`OnUIOverlayToggled` → `false`) запоминается `_overlayClosedFrame`. В том же кадре повторное `E` не запускает новое взаимодействие.

## Готовые реализации `IInteractable`

- [[04_Evidence_And_Inventory|EvidencePickupInteractable]] — подбор предмета.
- [[05_Puzzles|CipherBoxPuzzle]] — кодовая шкатулка.
- [[05_Puzzles|KeyLockInteractable]] — замок/дверь под ключ.
- [[05_Puzzles|PhotoAlignmentPuzzle]] — совмещение снимков.
- `DialogueInteractable` — запуск `DialogueSequenceSO` через `OnDialogueRequested` (есть `repeatDialogueSequence` и `oneShot`).
- `ReadableNoteInteractable` — чтение `ReadableNoteSO` (или inline-полей) через `OnNoteRequested` (есть `oneShot`).
