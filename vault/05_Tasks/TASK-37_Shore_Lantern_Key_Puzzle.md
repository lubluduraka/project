---
title: "TASK-37 — Головоломка «Три береговых фонаря» для получения Key_ShoreGate"
tags:
  - task
  - phase-1
  - puzzle
status: in-progress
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
- `Assets/_Game/Scenes/Sandbox_Test.unity` (тестовый стенд на свободной юго-западной площадке `(-10, 0, -7)`)
- `Assets/_Game/Tests/EditMode/Task37ShoreLanternPuzzleEditModeTests.cs`
- `Assets/_Game/Tests/PlayMode/Task37ShoreLanternPuzzlePlayModeTests.cs`
- **Не изменять:** `Zone_01_Shore.unity`, `Zone_02_House.unity`, `Zone_03_Tower.unity`, `MainMenu.unity`, `Player.prefab`, `PF_NarrativeHUD.prefab`, `LocalizationStrings.asset`.

## Что сделать

- [ ] Добавить `PuzzleSoundCue.LighterIgnite` в `AudioManager.cs`
- [ ] Реализовать `ShoreLanternPuzzle.cs`, `ShoreLanternNode.cs`, `ShoreLanternCacheInteractable.cs` (поддержка `ColdLighter`, каскадная подсказка `Q` `I → II → III` с `Time.deltaTime`, сброс при ошибке, плавное открытие тайника и однократная выдача `EV_Key_ShoreGate`)
- [ ] Создать Editor-сборщик `ShoreLanternPuzzleBuilder.cs`, префаб `PF_ShoreLanternPuzzle.prefab` без `Default-Material` и стенд `Task37_ShoreLanternPuzzleStand` в `Sandbox_Test.unity` без поломки инвариантов существующих автотестов
- [ ] Написать EditMode- и PlayMode-тесты (`Task37ShoreLanternPuzzleEditModeTests`, `Task37ShoreLanternPuzzlePlayModeTests`), выполнить визуальный рендер-контроль (`01_unlit`, `02_memory_hint_q`, `03_solved_open`) и прогон тестов без ошибок в Console

## Definition of Done

- [ ] На префабе `PF_ShoreLanternPuzzle.prefab` 3 погасших фонаря и закрытый тайник без `Default-Material` и лишних коллайдеров на призрачных эффектах
- [ ] Вспышка `Q` показывает поочерёдный призрачный ориентир `I → II → III` (`[2, 0, 1]`) и чисто гаснет через `revealDuration`
- [ ] Ошибочный порядок гасит все фонари и сбрасывает шаг; верный порядок открывает крышку тайника и позволяет один раз забрать `Key_ShoreGate`
- [ ] Новые и затронутые EditMode/PlayMode тесты проходят (`0` ошибок), `Zone_01_Shore.unity` не затронута

## Результат проверки

| Дата и ревизия | Сценарий | Что получилось | Что осталось и кому передать |
| --- | --- | --- | --- |
| — | — | — | — |
