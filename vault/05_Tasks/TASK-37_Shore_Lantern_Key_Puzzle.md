---
title: "TASK-37 — Головоломка «Три береговых фонаря» для получения Key_ShoreGate"
tags:
  - task
  - phase-1
  - puzzle
status: review
owner: ai
phase: Phase 1
area: puzzle
priority: 2
phase_doc: "[[Phase_1_Movement_And_First_Loop]]"
---

# TASK-37 — Головоломка «Три береговых фонаря» (`Key_ShoreGate`)

## Контекст

По [[01_GDD_Concept]] в первой зоне (`Zone_01_Shore`) ключ от ворот к поселению вынесен в отдельный тайник у старого сарая. Чтобы игрок уже на старте осмысленно воспользовался стартовой **холодной зажигалкой (`ColdLighter`)** и вспышкой памяти **`Q`** как инструментом расследования, для получения `Key_ShoreGate` нужна компактная, понятная без слов и не дублирующая числовые шкатулки (`417`, `071`) головоломка.

На этапе внедрения головоломка собирается как самостоятельный префаб `PF_ShoreLanternPuzzle.prefab` и стенд в `Sandbox_Test.unity` без изменения `Zone_01_Shore.unity`, чтобы автор берега мог перенести её в сцену одним префабом.

## Концепция и логика головоломки

1. **Тайник с ключом (`ShoreLanternCacheInteractable`):** закрытый ящик-тайник у береговых фонарей, в котором виден металлический замок, а три кабеля/дуги ведут к трём погасшим керосиновым фонарям. При попытке открыть закрытый тайник по `E` выдаётся подсказка о трёх погасших фонарях и воспоминании на `Q`.
2. **Подсказка на вспышку памяти (`Q`):** на нажатие `Q` рядом со стендом (подписка на `OnMemoryFlashTriggered` и/или опциональный `MemoryAnchor`) срабатывает призрачный каскад `AccentMemory (#78B7B2)` поочерёдно через `0.0 с → 0.65 с → 1.30 с`: над фонарями загораются призрачные огни и римские метки-зарубки `I`, `II`, `III`, задающие порядок **`[2, 0, 1]`** (Правый → Левый → Средний).
3. **Зажигание (`ColdLighter` + `E`):** подойдя к каждому фонарю, игрок зажигает его стартовой зажигалкой (`PuzzleSoundCue.LighterIgnite`, тёплое пламя `AccentWarm`).
4. **Ошибка и повтор:** при нарушении порядка зажжённый фонарь вспыхивает на `0.45 с`, затем сырой береговой порыв гасит все огни (`PuzzleSoundCue.Locked` + подсказка), позволяя сразу повторить попытку.
5. **Решение и награда:** при верной последовательности `2 → 0 → 1` все три фонаря остаются гореть, защёлка тайника щёлкает (`PuzzleSoundCue.Unlock`), крышка откидывается вверх и открывает `PF_RustyKey`. Взаимодействие с открытым тайником однократно выдаёт `EV_Key_ShoreGate` в `EvidenceInventory`.

## Какие файлы и сцены можно трогать

- `Assets/_Game/Scripts/Audio/AudioManager.cs` (добавление `PuzzleSoundCue.LighterIgnite`)
- `Assets/_Game/Scripts/Puzzles/` (`ShoreLanternPuzzle.cs`, `ShoreLanternNode.cs`, `ShoreLanternCacheInteractable.cs`)
- `Assets/_Game/Scripts/Editor/ShoreLanternPuzzleBuilder.cs`
- `Assets/_Game/Prefabs/Puzzles/PF_ShoreLanternPuzzle.prefab`
- `Assets/_Game/Scenes/Sandbox_Test.unity` (тестовый стенд на свободной западной площадке `(-13.5, 0, -1.5)`)
- `Assets/_Game/Tests/EditMode/Task37ShoreLanternPuzzleEditModeTests.cs`
- `Assets/_Game/Tests/PlayMode/Task37ShoreLanternPuzzlePlayModeTests.cs`
- **Не изменять:** `Zone_01_Shore.unity`, `Zone_02_House.unity`, `Zone_03_Tower.unity`, `MainMenu.unity`, `Player.prefab`, `PF_NarrativeHUD.prefab`, `LocalizationStrings.asset`.

## Что сделать

- [x] Добавить `PuzzleSoundCue.LighterIgnite` в `AudioManager.cs`
- [x] Реализовать `ShoreLanternPuzzle.cs`, `ShoreLanternNode.cs`, `ShoreLanternCacheInteractable.cs` (поддержка `ColdLighter`, каскадная подсказка `Q` `I → II → III` с `Time.deltaTime`, сброс при ошибке, плавное открытие тайника и однократная выдача `EV_Key_ShoreGate`)
- [x] Создать Editor-сборщик `ShoreLanternPuzzleBuilder.cs`, префаб `PF_ShoreLanternPuzzle.prefab` без `Default-Material` и стенд `Task37_ShoreLanternPuzzleStand` в `Sandbox_Test.unity` без поломки инвариантов существующих автотестов
- [x] Написать EditMode- и PlayMode-тесты (`Task37ShoreLanternPuzzleEditModeTests`, `Task37ShoreLanternPuzzlePlayModeTests`), выполнить визуальный рендер-контроль (`01_unlit`, `02_memory_hint_q`, `03_solved_open`) и прогон тестов без ошибок в Console

## Как перенести в `Zone_01_Shore.unity` (следующий шаг интеграции)

1. Перетащить `Assets/_Game/Prefabs/Puzzles/PF_ShoreLanternPuzzle.prefab` к старому сараю у ворот в `Zone_01_Shore.unity` и отключить/удалить старый открытый пикап `PF_Pickup_Key_ShoreGate`.
2. При желании привязать `ShoreLanternPuzzle.hintAnchor` к локальному `MemoryAnchor` у сарая/фонарей (по умолчанию срабатывает также по `OnMemoryFlashTriggered` в радиусе `revealRadius = 12 м`).
3. Поле `CacheBox/ShoreLanternCacheInteractable.rewardEvidence` уже привязано к `EV_Key_ShoreGate.asset` — после открытия крышки (`2 → 0 → 1`) ключ попадёт в `EvidenceInventory` и откроет ворота берега.

## Definition of Done

- [x] На префабе `PF_ShoreLanternPuzzle.prefab` 3 погасших фонаря и закрытый тайник без `Default-Material` и лишних коллайдеров на призрачных эффектах
- [x] Вспышка `Q` показывает поочерёдный призрачный ориентир `I → II → III` (`[2, 0, 1]`) и чисто гаснет через `revealDuration`
- [x] Ошибочный порядок гасит все фонари и сбрасывает шаг; верный порядок открывает крышку тайника и позволяет один раз забрать `Key_ShoreGate`
- [x] Новые и затронутые EditMode/PlayMode тесты проходят (`0` ошибок), `Zone_01_Shore.unity` не затронута

## Результат проверки

| Дата и ревизия | Сценарий | Что получилось | Что осталось и кому передать |
| --- | --- | --- | --- |
| 15.12.2026 (локальная сборка в `D:\task37-check` на `Unity 6000.7.0f1`) | `ShoreLanternPuzzleBuilder.BuildAndCaptureBatchMode` (рендеры `01_unlit`, `02_memory_hint_q`, `03_solved_open`), EditMode (`Task37`, `Task08`, `Task09`, `Task10`, `Task19`, `Review5Polish`), PlayMode (`Task37`, `PuzzlesAndMemoryFlash`, `EvidenceViewer`, `MenuAndPause`, `Task19`, `Review5Polish`) | Префаб `PF_ShoreLanternPuzzle.prefab` и стенд в `Sandbox_Test.unity` (`-13.5, 0, -1.5`) собраны без `Default-Material`; визуально проверены все 3 состояния (погашенные фонари, бирюзовый каскад `II / III / I` на `Q`, тёплое пламя + открытая крышка `+95°` и подсвеченный `PF_RustyKey`); EditMode **33/33 Passed** (`Failed=0`); PlayMode **27/27 Passed** (`Failed=0`); `MissingMetaCount = 0`. | Проверить вживую в `Sandbox_Test.unity` (если редактор спросит **Reload**, нажать Reload), затем перенести префаб `PF_ShoreLanternPuzzle.prefab` в `Zone_01_Shore.unity` по инструкции выше. |
