---
title: "Головоломки и замки"
date: 2026-12-21
tags:
  - mechanic
  - puzzles
status: active
scripts:
  - Assets/_Game/Scripts/Puzzles/CipherBoxPuzzle.cs
  - Assets/_Game/Scripts/Puzzles/CipherBoxEventChannelSO.cs
  - Assets/_Game/Scripts/Puzzles/KeyLockInteractable.cs
  - Assets/_Game/Scripts/Puzzles/PhotoAlignmentPuzzle.cs
  - Assets/_Game/Scripts/Puzzles/FieldLinePuzzle.cs
  - Assets/_Game/Scripts/Puzzles/SwingShutter.cs
  - Assets/_Game/Scripts/Puzzles/PuzzleFeedback.cs
  - Assets/_Game/Scripts/Puzzles/PuzzleSoundCue.cs
---

# Головоломки и замки

Назад: [[00_Start_Here|Главная]] · Связано: [[02_Interaction_System|Взаимодействие (E)]], [[04_Evidence_And_Inventory|Инвентарь]]

## 1. `CipherBoxPuzzle` (на стенде)

Кодовая шкатулка (`IInteractable`).

- Поля: `targetCode = "417"`, `lidPivot`, `rewardEvidence`, `requested` (`CipherBoxEventChannelSO`), `onSolved` (`UnityEvent`), `onSolvedChannel` (`VoidEventChannelSO`).
- Ограничение `CanInteract()`: не решена, `targetCode` состоит только из цифр и имеет длину **3 или 4**.
- При `Interact(context)` сохраняет ссылку на `EvidenceInventory` игрока и поднимает канал `OnCipherBoxRequested` (UI открывает панель ввода).
- `TrySubmitCode(enteredCode)`:
  - сверяет точное совпадение с `targetCode` (если есть `rewardEvidence`, требует инвентарь);
  - выставляет `IsSolved = true`, выдаёт `rewardEvidence` (на стенде — `part-b`, которая сразу объединяется с `part-a` в `key`);
  - плавно поворачивает крышку `lidPivot` на `(-100, 0, 0)` через `PuzzleFeedback.Rotate`;
  - вызывает `PuzzleFeedback.Sound(PuzzleSoundCue.Unlock)`, `onSolvedChannel` и `onSolved`.
- `RestoreSolved()` — тихое восстановление состояния из сохранения (без повторной выдачи награды).

## 2. `KeyLockInteractable` (на стенде)

Дверь или замок под предмет-ключ (`IInteractable`).

- Поля: `requiredKey`, `consumeKeyOnUnlock`, `doorPivot`, `lockedHintKey = "lock.hint"`, `lockedHintText = "Нужен ключ."`, `onUnlocked`, `onUnlockedChannel`.
- Если ключа нет в `EvidenceInventory` (или задан `PendingGoalKey`), показывает временный субтитр-подсказку и вызывает `PuzzleSoundCue.Locked`.
- При наличии ключа: `IsUnlocked = true`, при `consumeKeyOnUnlock` удаляет ключ, плавно поворачивает `doorPivot` на `(0, -90, 0)`, вызывает `PuzzleSoundCue.Unlock`, `onUnlockedChannel` и `onUnlocked`.
- `RestoreUnlocked()` — мгновенно поворачивает `doorPivot` на `(0, -90, 0)` без звука/событий при загрузке сохранения.

## 3. `PhotoAlignmentPuzzle` (в библиотеке, не в сцене стенда)

Головоломка совмещения кадра/фотографии (`IInteractable`) с блокировкой ввода через [[01_Event_Channels_And_UI_Gate|UIOverlayGate]].

- Состояние хранится в [[07_Save_And_Settings|GameStateManager]] под ключом `Aligned = "alignment"`.
- Опциональная привязка к предмету (`requiredItemId`).
- Выбор кадра `Frame.First` / `Frame.Second` и отражение (`Flip()`).
- Условие решения: `Match(frame, flip) => frame == Frame.Second && flip`.
- Подсказки по ошибкам (ключи локализации): `alignment.post`, `alignment.window`, `alignment.hint`, `alignment.pick`, `alignment.date`.

## 4. `FieldLinePuzzle` (в библиотеке, статическая логика)

Чистая математическая проверка маршрутизации полевой линии связи:

```csharp
RoutesToOutput(int afterDitch, int afterCart, int afterRidge, int output)
```

- Константа `source = 2`.
- Валидное решение: `afterDitch == 2`, `afterCart == 1`, `afterRidge == 3`, `output == 3`.

## 5. `SwingShutter` (в библиотеке, чистый таймер)

Изолированный экземпляр таймера затвора (без статики, сохраняемого обратного отсчёта или скрытых ретраев).

- Константы: `Delay = 10.0s`, `CountAt = 8.0s`.
- `Step(float seconds, bool inSeat, bool blocked)` — семплирует контакт в начале активного кадра; коллбэк после срабатывания затвора не может засчитать успех.
- `Result`: `null` (идёт), `"in-time"` (успел), `"late"` (опоздал).

## 6. `PuzzleFeedback` и `PuzzleSoundCue`

Статическая шина обратной связи (очищается при перезагрузке домена через `SubsystemRegistration`):

- События: `Cue(PuzzleSoundCue)` и `Tone(float frequency, float duration, bool echo)`.
- Перечисление `PuzzleSoundCue`: `Locked`, `Unlock`, `DialTick`, `MemoryEcho`, `CooldownBlocked`.
- Корутина `Rotate(Transform pivot, Vector3 angles)` — плавный поворот за **`0.65` сек** (`Quaternion.Slerp` + `SmoothStep`).
