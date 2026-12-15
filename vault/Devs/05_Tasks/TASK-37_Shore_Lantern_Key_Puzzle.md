---
title: "TASK-37 — Головоломка «Три береговых фонаря» для получения Key_ShoreGate"
tags:
  - task
  - phase-1
  - puzzle
status: todo
owner: ai
phase: Phase 1
area: puzzle
priority: 2
phase_doc: "[[Phase_1_Movement_And_First_Loop]]"
---

# TASK-37 — Головоломка «Три береговых фонаря» (`Key_ShoreGate`)

> [!note] Частичная сверка 16.12.2026
> На b46fa88 отсутствуют скрипты ShoreLanternPuzzle, их тесты и объекты TASK-37 в Shore и Sandbox. Старый отчёт ниже относится к другой копии. Перед восстановлением сверить TASK-41 и TASK-43.

> [!info] Исходный срез
> Для новой версии сохранить стенд как исходную проверку. На основном пути использовать спички и ответ катера. Ключ выдаёт рыбак утром. См. [[TASK-41_Lantern_Reply|TASK-41]] · [[TASK-43_Morning_Key|TASK-43]].

## Контекст

По [[01_GDD_Concept]] в первой зоне (`Zone_01_Shore`) ключ от ворот к поселению вынесен в отдельный тайник у старого сарая. Чтобы игрок уже на старте осмысленно воспользовался стартовой **холодной зажигалкой (`ColdLighter`)** и вспышкой памяти **`Q`** как инструментом расследования, для получения `Key_ShoreGate` нужна компактная, понятная без слов и не дублирующая числовые шкатулки (`417`, `071`) головоломка.

На этапе утверждения головоломка переработана в **исследовательский цикл из 3 деревьев с подсказками по `Q`** и перенесена напрямую в **`Zone_01_Shore.unity`** (а также обновлена на стенде в `Sandbox_Test.unity`).

## Концепция и логика головоломки

1. **3 дерева с вырезанными метками (`ShoreClueTree` на базе `Spruce_1.asset`):** расставлены по маршруту исследования `Zone_01_Shore.unity`:
   - Дерево 1 (пляж у старта, `(4.6, y, 10.5)`): **`1 · У РЫБАКА`** (`1 · BY THE FISHERMAN`)
   - Дерево 2 (склон у руин, `(-5.2, y, 34.5)`): **`2 · У ПРИЧАЛА`** (`2 · BY THE PIER`)
   - Дерево 3 (плато у лагеря рыбака, `(4.0, y, 198.5)`): **`3 · У ДОМА`** (`3 · BY THE HOUSE`)
2. **Последовательная подсказка на вспышку памяти (`Q`):** в `Zone_01_Shore` (`revealRadius = 0`) нажатие `Q` в любой точке берега подсвечивает **только следующее ещё не осмотренное дерево** (бирюзовый маяк `AccentMemory`, луч, точечный свет, короткая летящая искра и шёпот памяти). После осмотра дерева по `E` подсветка с него снимается, и следующее `Q` ведёт к следующему дереву. Когда все 3 дерева осмотрены, `Q` начинает подсвечивать сам тайник с фонарями у лагеря.
3. **Стойка с 3 фонарями и тайником (`PF_ShoreLanternPuzzle.prefab`, в `Zone_01_Shore` на `(0.4, y, 209.5)`):** на столбах фонарей закреплены таблички мест (вперемешку слева направо: `У ПРИЧАЛА` / `У ДОМА` / `У РЫБАКА`). Подойдя с `ColdLighter` (`E`), игрок зажигает фонари в порядке найденных номеров **`У РЫБАКА → У ПРИЧАЛА → У ДОМА`** (индексы **`2 → 0 → 1`**).
4. **Ошибка и повтор:** при нарушении порядка зажжённый фонарь вспыхивает и через `0.45 с` все огни гаснут (`PuzzleSoundCue.Locked`), позволяя сразу повторить попытку.
5. **Решение и награда (`Key_ShoreGate`):** исходный подбор `Key_ShoreGate` (`EvidencePickupInteractable`) в `Zone_01_Shore.unity` перенесён внутрь закрытого `CacheBox` и выключен до решения пазла. При верной последовательности `2 → 0 → 1` крышка тайника открывается, коллайдер ящика уступает место подбору, активируется и подсвечивается `Key_ShoreGate` внутри лотка; `QuestManager` также синхронизирует состояние тайника/ключа при сохранении и загрузке.

## Какие файлы и сцены можно трогать

- `Assets/_Game/Scripts/Audio/AudioManager.cs` (добавление `PuzzleSoundCue.LighterIgnite`)
- `Assets/_Game/Scripts/Puzzles/` (`ShoreClueTree.cs`, `ShoreLanternPuzzle.cs`, `ShoreLanternNode.cs`, `ShoreLanternCacheInteractable.cs`)
- `Assets/_Game/Scripts/Narrative/QuestManager.cs` (восстановление решённого состояния тайника и скрытие `Key_ShoreGate` до решения при save/load)
- `Assets/_Game/Scripts/Editor/ShoreLanternPuzzleBuilder.cs`
- `Assets/_Game/Prefabs/Puzzles/PF_ShoreLanternPuzzle.prefab`
- `Assets/_Game/Scenes/Zone_01_Shore.unity` и `Assets/_Game/Scenes/Sandbox_Test.unity`
- `Assets/_Game/Tests/EditMode/Task37ShoreLanternPuzzleEditModeTests.cs`
- `Assets/_Game/Tests/PlayMode/Task37ShoreLanternPuzzlePlayModeTests.cs`, `Assets/_Game/Tests/PlayMode/ShoreInventoryPlayModeTests.cs`

## Что сделать

- [ ] Добавить `PuzzleSoundCue.LighterIgnite` в `AudioManager.cs`
- [ ] Реализовать `ShoreClueTree.cs`, `ShoreLanternPuzzle.cs`, `ShoreLanternNode.cs`, `ShoreLanternCacheInteractable.cs` (последовательная подсветка 3 деревьев и тайника по `Q`, осмотр деревьев по `E`, таблички ориентиров на фонарях, зажигание `ColdLighter` в порядке `2 → 0 → 1`, сброс при ошибке, открытие тайника с активацией `Key_ShoreGate`)
- [ ] Обновить `QuestManager.cs` для корректного save/load состояния `ShoreLanternPuzzle` и скрытого до решения `Key_ShoreGate`
- [ ] Развернуть 3 дерева (`Task37_ShoreClueTrees`) и стойку фонарей (`Task37_ShoreLanternPuzzle`) в `Zone_01_Shore.unity` и обновить стенд в `Sandbox_Test.unity` (`revealRadius = 8.5f`) без `Default-Material`
- [ ] Обновить `Task37ShoreLanternPuzzleEditModeTests`, `Task37ShoreLanternPuzzlePlayModeTests` (прямая проверка в `Zone_01_Shore.unity`) и `ShoreInventoryPlayModeTests`, выполнить визуальный рендер-контроль (`01_tree1_beach`..`05_lanterns_solved`) и прогон тестов без ошибок

## Как открыть и проверить в `Zone_01_Shore.unity`

1. Открыть `Assets/_Game/Scenes/Zone_01_Shore.unity` (если сцена уже открыта в Unity Editor — нажать **Reload**).
2. Нажать Play и после пробуждения нажимать `Q` — подсветятся последовательно 3 ели (`1 · У РЫБАКА` → `2 · У ПРИЧАЛА` → `3 · У ДОМА`), осматривая каждую по `E`, затем `Q` укажет на стойку с фонарями у костра.
3. У стойки зажечь фонари по `E` с `ColdLighter` в порядке **`У РЫБАКА → У ПРИЧАЛА → У ДОМА`**: откроется ящик-тайник, внутри станет доступен `Key_ShoreGate`, которым открываются береговые ворота (`ShoreGateDemo`).

## Definition of Done

- [ ] В `Zone_01_Shore.unity` расставлены 3 ели с читаемыми русскоязычными метками (`1 · У РЫБАКА`, `2 · У ПРИЧАЛА`, `3 · У ДОМА`) и стойка `PF_ShoreLanternPuzzle.prefab` без `Default-Material` и пересечений с кронами/объектами
- [ ] Вспышка `Q` последовательно подсвечивает только следующее ещё не осмотренное дерево (3 раза), а после осмотра всех трёх — сам тайник с фонарями
- [ ] `Key_ShoreGate` скрыт внутри закрытого тайника до решения; ошибочный порядок гасит фонари через `0.45 с`, верный (`У РЫБАКА → У ПРИЧАЛА → У ДОМА`) открывает крышку и активирует подбор ключа
- [ ] EditMode и PlayMode тесты проходят (`0` ошибок), включая `ShoreInventoryPlayModeTests` и `PuzzlesAndMemoryFlashPlayModeTests`

## Результат проверки

| Дата и ревизия | Сценарий | Что получилось | Что осталось и кому передать |
| --- | --- | --- | --- |
| 15.12.2026 (локальная проверка в изолированной копии `D:\task37-shore-check` на `Unity 6000.7.0f1`) | `ShoreLanternPuzzleBuilder.BuildAndCaptureBatchMode` (рендеры `01_tree1_beach`, `02_tree2_ruin`, `03_tree3_camp`, `04_lanterns_shed`, `05_lanterns_solved`), EditMode (`Task37`, `Task08`, `Task09`, `Task10`, `Task19`, `Review5Polish`), PlayMode (`Task37`, `ShoreInventory`, `Task14`, `PuzzlesAndMemoryFlash`, `EvidenceViewer`, `MenuAndPause`, `Task19`, `Review5Polish`) | Сцены `Zone_01_Shore.unity` и `Sandbox_Test.unity` пересобраны; на 5 скриншотах проверены ели `Spruce_1`, читаемые кириллические таблички, свободная от веток стойка фонарей на `(0.4, y, 209.5)` и открытый ящик с `Key_ShoreGate`; EditMode **33/33 Passed** (`Failed=0, Skipped=0`); PlayMode **33/33 Passed** (`Failed=0, Skipped=0`); `MissingMetaCount = 0`. | Проверить вживую в `Zone_01_Shore.unity` (если сцена открыта в Unity — нажать **Reload**) и утвердить задачу по результатам ручного прохождения. |
