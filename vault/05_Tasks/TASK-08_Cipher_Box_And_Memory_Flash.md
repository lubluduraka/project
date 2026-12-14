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

# TASK-08 — Шкатулка с шифром (`CipherBoxPuzzle`), замки и вспышки воспоминаний

## Контекст

Реализация ключевых детективных и навигационных механик из [[01_GDD_Concept]] и [[02_Art_Bible]]:
1. **Головоломки доступа:** `KeyLockInteractable` (двери/тайники под ключ из `EvidenceInventory`) и `CipherBoxPuzzle` (шкатулка с 3–4-значным кодовым замком, цифры к которому игрок вычисляет по датам на фото, фразам жителей и письмам).
2. **Вспышка воспоминания (`MemoryFlash` по клавише `Q`):** замена миникарты и GPS-стрелок. В плотном тумане игрок нажимает `Q` и получает мягкий бирюзовый импульс (`AccentMemory #78B7B2`) в сторону ближайшей актуальной сюжетной точки + короткий текстовый отголосок памяти.

## Порядок работы и зависимости

Для берега первым передать замок с `Key_ShoreGate`, событие открытия и одноразовую вспышку при входе в триггер. Подбор ключа предусмотрен в [[TASK-07_Evidence_Viewer_And_Photo_Fragments|TASK-07]]. Для проверки замка в песочнице использовать отдельный тестовый экземпляр ключа.

Код `417` и награда письмом относятся к песочнице. Ответы для игровых зон определяет [[TASK-15_Cipher_Clues_And_Solutions|TASK-15]]. Проверить неверную попытку, закрытие и повторный ввод, код с начальным нулём и однократную выдачу награды.

## Какие файлы и сцены можно трогать

- Внутри `Assets/_Game/` — `Scripts/Player/PlayerInputActions.inputactions`, `Scripts/Editor/` для стенда, `Tests/EditMode/`, `Tests/PlayMode/` и строки в `ScriptableObjects/Localization/`.
- `Assets/_Game/Scripts/Puzzles/` (`CipherBoxPuzzle.cs`, `CipherBoxUI.cs`, `KeyLockInteractable.cs`, `MemoryAnchor.cs`)
- `Assets/_Game/Scripts/Player/MemoryFlashController.cs` (+ действие `MemoryFlash` на `Q` в `PlayerInputActions.inputactions`)
- `Assets/_Game/Prefabs/Puzzles/` (`PF_CipherBox_Puzzle.prefab`, `PF_KeyLockDoor.prefab`, `PF_MemoryAnchor.prefab`)
- `Assets/_Game/Prefabs/UI/` (`PF_CipherBoxUI.prefab` в `PF_NarrativeHUD.prefab`)
- `Assets/_Game/ScriptableObjects/Events/` (`OnCipherBoxRequested.asset`, `OnMemoryFlashTriggered.asset`)
- `Assets/_Game/Scenes/Sandbox_Test.unity` (тестовая шкатулка и 2 якоря воспоминаний)

## Что сделать (подробные шаги)

### 1. Замок под ключ (`KeyLockInteractable.cs`)
- [ ] Реализовать `KeyLockInteractable : MonoBehaviour, IInteractable`:
  - Ссылки: `EvidenceItemSO requiredKey` (или `string requiredKeyId`), `bool consumeKeyOnUnlock`, `UnityEvent onUnlocked`, `VoidEventChannelSO onUnlockedChannel`.
  - Подсказки: до открытия `[E] Открыть (нужен ключ)`, при наличии ключа `[E] Отпереть ключом`.
  - При `Interact`: проверяет `EvidenceInventory` на игроке. Если ключа нет — запускает неблокирующую реплику-подсказку (`lockedHintKey` / `lockedHintText` через `DialogueManager.ShowTransientSubtitle`) и звук дёрганья замка. Если ключ есть — помечает замок открытым (`IsUnlocked = true`), поворачивает/скрывает преграду (например, `doorPivot` плавно открывается на `90°`), проигрывает звук отпирания и вызывает `onUnlocked`.

### 2. Шкатулка с шифром (`CipherBoxPuzzle.cs` + `CipherBoxUI.cs`)
- [ ] **Логика шкатулки (`CipherBoxPuzzle : MonoBehaviour, IInteractable`):**
  - Параметры: `string targetCode = "417"` (поддержка 3 или 4 цифр), `bool isSolved`, `EvidenceItemSO rewardEvidence` (например, `EV_BurnedLetter_Part2` в Зоне 3 или ключ в Зоне 2), `Transform lidPivot` (для плавного откидывания крышки `SM_CipherBox` при открытии!).
  - При `Interact`: если уже решена — неактивна (`CanInteract() == false`); иначе поднимает канал `CipherBoxEventChannelSO`, передавая ссылку на текущую `CipherBoxPuzzle` в `CipherBoxUI`.
  - Добавить метод `TrySubmitCode(string enteredCode)`: при совпадении переводит `isSolved = true`, плавно открывает крышку (`lidPivot`), выдаёт `rewardEvidence` в `EvidenceInventory` (если указано), вызывает `onSolved` (`UnityEvent` + `VoidEventChannelSO`) и закрывает UI.
- [ ] **UI-оверлей ввода шифра (`PF_CipherBoxUI.prefab` + `CipherBoxUI.cs`):**
  - Палитра `ShadowCool (#1B1F24)` + тонкая рамка `TimberDark` + акцент `AccentWarm (#E89B4C)` на активном барабане.
  - 3–4 вертикальных барабана цифр (`0–9`) со стрелками `▲ / ▼` вверх-вниз: поддерживают **клики мышью**, **прокрутку колесом**, а также клавиатуру/геймпад (`A/D` или `←/→` — выбор барабана, `W/S` или `↑/↓` — смена цифры, `E`/`Enter` — проверить/подтвердить или авто-проверка при наборе, `Esc` — закрыть).
  - При неверном коде: короткая тряска панели / мягкое мигание красной/янтарной рамкой и звук щелчка без сброса прогресса.
  - Полная координация через `UIOverlayGate.Acquire/Release(onUIOverlayToggled, this)` (пауза игрока/камеры, разблокировка курсора, защита от закрытия по `Esc` в одном кадре с `ThirdPersonCameraController`).

### 3. Вспышка воспоминания (`MemoryFlashController.cs` + `MemoryAnchor.cs`)
- [ ] **Якорь воспоминания (`MemoryAnchor.cs`):**
  - Поля: `string anchorId`, `bool isActiveAnchor = true`, `int priority`, `string whisperText`, `string whisperKey`, `float pulseDuration = 3.0f`, `ParticleSystem / Light pulseLight` цвета `AccentMemory (#78B7B2)`.
  - Метод `TriggerEcho()`: на `pulseDuration` секунд разгорается бирюзовое свечение / частицы `AccentMemory`, видимые сквозь туман на средней дистанции, и проигрывается звук-отголосок.
  - Возможность деактивации после выполнения шага квеста (`SetAnchorActive(false)`), чтобы вспышка всегда вела к *следующей* актуальной цели!
- [ ] **Контроллер на игроке (`MemoryFlashController.cs`):**
  - Добавить действие `MemoryFlash` (`<Keyboard>/q`, `<Gamepad>/buttonWest`) в `PlayerInputActions.inputactions`.
  - Кулдаун (`cooldown = 5.0f`), блокировка во время активного UI-оверлея (`UIOverlayGate.IsLocked`).
  - При нажатии `Q`:
    1. Находит ближайший активный `MemoryAnchor` (с учётом приоритета).
    2. Вызывает у него `TriggerEcho()` и запускает от игрока мягкую **направленную волну/след частиц (`ParticleSystem` или бегущий бирюзовый огонёк `AccentMemory`)** длиной 8–12 м в сторону этого якоря (чёткий ориентир даже в густом тумане 25 м!).
    3. Вызывает `DialogueManager.ShowTransientSubtitle` (или `OnSubtitleLineRequested`) с текстом `whisperKey` / `whisperText` и `isMemoryWhisper = true` (бирюзовая полоска в `SubtitleUI`).
    4. Опционально: лёгкий кратковременный сдвиг `Vignette` / `ColorAdjustments` в сторону холодного бирюзового на `0.8–1.2` секунды.

### 4. Тестовый стенд и автотесты
- [ ] Добавить в `Sandbox_Test.unity` (через Editor-инструмент) тестовую шкатулку `PF_CipherBox_Puzzle` (код `417`, награда `EV_BurnedLetter_Part2`), запертую тестовую дверь `PF_KeyLockDoor` и 2 `MemoryAnchor` (один у рыбака, второй в тумане в 30 м).
- [ ] **EditMode (`Task08PuzzlesEditModeTests.cs`):** проверка валидации кода в `CipherBoxPuzzle` (неверный/верный код, повторная активация после решения), проверка `KeyLockInteractable` с ключом и без ключа, выбор ближайшего активного `MemoryAnchor` с учётом приоритета.
- [ ] **PlayMode (`PuzzlesAndMemoryFlashPlayModeTests.cs`):** открытие `CipherBoxUI` по `E`, изменение цифр с клавиатуры и кликами, решение → выдача награды + возврат камеры по `Esc`; нажатие `Q` → запуск `MemoryFlash`, кулдаун и появление бирюзовой подсказки памяти.

## Definition of Done (проверка)

- [ ] Ввод правильного 3–4-значного кода в `CipherBoxUI` открывает крышку шкатулки, вызывает `onSolved`, выдаёт квестовую улику в `EvidenceInventory` и корректно возвращает управление
- [ ] `KeyLockInteractable` блокирует дверь без ключа (выдавая понятную подсказку) и открывает её при наличии ключа
- [ ] Нажатие `Q` в тумане даёт читаемый бирюзовый (`AccentMemory`) визуальный импульс в сторону актуального `MemoryAnchor` и не срабатывает при открытом UI-оверлее
- [ ] Все EditMode и PlayMode тесты проходят (`0` ошибок в Console)
