---
title: TASK-06 — Первый проход вдвоём от насыпи до калитки
summary: Первый проход вдвоём от насыпи до калитки
legacy_id: TASK-20
slice: ten-seconds
chapter: Основа и Q
phase: Phase 5
sprint: 1
sequence: 6
status: review
owner: pair
ai_mode: human-only
scene_lock: Stand (Dev_GardenTrial)
priority: 1
area: playtest
focus_q: true
depends_on:
- '[[TASK-03_Q_Past_Layer]]'
- '[[TASK-04_Gardens_Test_Route]]'
source: '[[14_Story_Playtest]]'
phase_doc: '[[09_Svet_v_okne]]'
tags:
- task
- ten-seconds
- svet-v-okne
- memory-q
aliases:
- TASK-20
- TASK-20_Q_Garden_Playtest
---

# TASK-06 — Первый проход вдвоём от насыпи до калитки

[[09_Svet_v_okne|Десять секунд]] · 1. Проверка основы · [[Svet_v_okne_Story|Сюжет и загадки]]

Решить, читается ли новая механика до переноса маршрута в основную сцену.

## Порядок работы и зависимости

Сначала [[TASK-04_Gardens_Test_Route|TASK-04]], [[TASK-03_Q_Past_Layer|TASK-03]]. После приёмки входящих задач перевести в ready. Передать результат в [[TASK-11_Memory_Progress|TASK-11]].

## Какие файлы и сцены можно трогать

Dev 2 подключает готовый компонент в Dev_GardenTrial и PF_GardenTrial. Dev 1 проверяет код и записывает наблюдения. Правки механики возвращать в TASK-02 или TASK-03.

## Постановка сцены для ИИ-агента

> [!tip] Тип задачи: слепой парный проход (`Stand (Dev_GardenTrial)`, `ai_mode: human-only`). Папку `vault/Devs/07_Art/TASK-20/` **не переименовывать** — на неё зашит `GardenQPlaytestSetupTool.cs:380`!

- **Сцена и инструменты:** `Assets/_Game/Scenes/Dev_GardenTrial.unity`, `Assets/_Game/Scripts/Editor/GardenQPlaytestSetupTool.cs`, парные кадры `vault/Devs/07_Art/TASK-20/CartJunction_*.png` и `SwingJunction_*.png`.
- **Сценарный маршрут для живого прогона:** Старт на насыпи → развилка у телеги (проверка без Q и с Q) → островок у качелей → калитка с видом на свет в окне дома.
- **Партитура приёмки (Beat-by-Beat):**

| Бит | Проверка | Что фиксирует ведущий | Критерий прохождения |
| --- | --- | --- | --- |
| 1 | До нажатия Q | Понимает ли второй игрок, куда идти и что путь оборван | Нет подсказок вслух |
| 2 | Нажатие Q на развилках | Читаются ли `MemoryPastLayer` доски, свет и субтитр звука в 270p/360p | Кадры до/во время Q в `07_Art/TASK-20/` |
| 3 | Пересказ без спойлеров | Дословный ответ в [[14_Story_Playtest]]: «Что ты заметил? Почему пошёл туда?» | Записано живым игроком |

- **Done Gate:** Заполненная живая запись напарника в таблице `Результат проверки` и перевод `TASK-02..06` в `done`.

## Что сделать

- [x] До интеграции снять исходный результат трёх сцен от меню до A и B. Записать ревизию, где остановились и уже известные сбои. Не считать непроверенные участки успешными.
- [x] Привязать к каждой развилке только ближайший отрезок настила. На выходе оставить обычную дальнюю цель. Не показывать весь маршрут одной вспышкой.
- [ ] Дать напарнику пройти без подсказок автора. Записать, куда пошёл, когда нажал Q и где застрял. Если оба знают маршрут, пометить тест как повторный.
- [ ] Повторить без Q, затем без звука и с частыми нажатиями. Открыть инвентарь во время вспышки. Проверить действие у границы радиуса.
- [ ] Спросить, откуда свет и что именно менялось при Q. Сохранить два кадра одного ракурса, время и решение о поправках.

## Definition of Done

- [ ] Оба поворота доступны без Q. С Q игрок распознаёт следующий отрезок и понимает, что может идти после исчезновения досок.
- [ ] После выхода работает сюжетное эхо. Обоими участниками записан результат и повторно проверены исправленные места.
- [ ] Выполнены применимые [[09_Svet_v_okne#Как закрыть карточку|общие проверки]] и записан результат.

## Подготовка к парному плейтесту (выполнено поверх `9bfda6e`)

### 1. Исходный срез трёх сцен (до интеграции на `9bfda6e`)

- **EditMode (`Unity 6000.7.0f1 -batchmode -nographics`):** `60/61 Passed`, `1 Failed` — известный сторонний сбой `Task06AssetPackEditModeTests.CuratedAssetPack_PassesFullArtBibleAndCompactBudgetValidation` (`Smoothness outside palette` на `AshwickProps` — в `ProjectSettings/EditorBuildSettings.asset` также остаётся лишняя `Assets/Scenes/SampleScene.unity` под индексом 2).
- **PlayMode:** при запуске с `-nographics` падали 7 графических тестов рендер-пайплайна; при запуске с GPU (`-batchmode` без `-nographics`) прошли **67/67** (`Failed=0`).
- **Сквозной автопроход меню и трёх сцен (`BaselineThreeZones_MenuToShoreHouseTowerAndEndingsWork`):** подтверждены `MainMenu` (`NewGame -> Zone_01_Shore`), `Zone_01_Shore` (`QuestManager`, `ShoreGateDemo`, переход в `Zone_02_House`), `Zone_02_House` (шкатулка `417`), `Zone_03_Tower` (шкатулка `071` -> `Photo_Lamp` -> `BurnedLetter_Part2` / `BurnedLetter_Combined` -> `tower.choice` -> выбор `EndingManager` A/B и переключение тумана `EndingARedemption < EndingBEscape`). Непроверенный участок: полный ручной проход от начала до финальных титров игроком на живой сборке.

### 2. Интеграция `MemoryPastLayer` в `PF_GardenTrial` и `Dev_GardenTrial.unity`

- `MemorySockets/garden.turn.cart` (`(0, 1.10, 10.45)`, `localRadius = 3.5`, `priority = 10`, `Mode = Local`) → `MemoryPastLayer` привязан **только** к `PastBoards/Cart_Left` (14 досок, 0 коллайдеров), `SoundSource` в `(-2.4, -0.75, 0)`, `Wood0.ogg`, ключ подписи `echo.past.boards.sound`.
- `MemorySockets/garden.turn.swing` (`(-9.50, 1.10, 10.45)`, `localRadius = 3.5`, `priority = 10`, `Mode = Local`) → `MemoryPastLayer` привязан **только** к `PastBoards/Swing_Right` (14 досок, 0 коллайдеров), `SoundSource` в `(0, -0.75, 2.4)`, `Wood0.ogg`, ключ подписи `echo.past.boards.sound`.
- `MemorySockets/garden.exit` (`(-9.50, 1.10, 23.0)`, `Mode = Story`, `priority = 0`) → без `MemoryPastLayer`, остаётся дальней сюжетной целью.
- В `Dev_GardenTrial.unity` добавлены `PF_NarrativeHUD` и `EventSystem` (`InputSystemUIInputModule`), в `LocalizationStrings.asset` — ключи `echo.past.boards.sound`, `echo.garden.cart`, `echo.garden.swing`, `echo.garden.exit` (RU/EN). Сцена не включена в `EditorBuildSettings.asset`, базовые сцены и `Player.prefab` не тронуты.

### 3. Снимки одного ракурса (`vault/Devs/07_Art/TASK-20/`)

- **Развилка у телеги (`garden.turn.cart`):**
  ![[Devs/07_Art/TASK-20/CartJunction_BeforeQ_360p.png]]
  ![[Devs/07_Art/TASK-20/CartJunction_DuringQ_360p.png]]
  ![[Devs/07_Art/TASK-20/CartJunction_DuringQ_270p.png]]
- **Развилка у качелей (`garden.turn.swing`):**
  ![[Devs/07_Art/TASK-20/SwingJunction_BeforeQ_360p.png]]
  ![[Devs/07_Art/TASK-20/SwingJunction_DuringQ_360p.png]]

## Результат проверки

Техническая сборка, тесты и сравнительные кадры готовы; для закрытия карточки остаётся живой парный проход без подсказок (плюс ручной проход без звука) и фиксация наблюдений напарника.

| Дата и ревизия | Сценарий | Что получилось | Что осталось и кому передать |
| --- | --- | --- | --- |
| 15.12.2026 · working tree поверх `9bfda6e` | `Task20GardenPlaytestPlayModeTests` + полный EditMode (`-nographics`) и PlayMode (GPU) | EditMode **61/62** (1 сторонний сбой `Task06`); PlayMode **72/72** (`Failed=0`), включая `GardenPrefabAndScene_IsolateJunctionsExcludeFromBuildAndWireHud`, `GardenPlaytest_QRevealsOnlyNearestStretch_BoundaryCooldownAndInventoryWork` (точная 3D-граница `localRadius = 3.5м`, изоляция сегментов, кулдаун, `Tab`-инвентарь во время Q, обход ложного прямого хода до ограды и возврат, проход маршрута без Q до `garden.exit`), `GardenSceneSingleLaunch_WiresAudioFovPulseLocalizationAndPauseMenuCleanly` (`LoadSceneMode.Single`: авто-инициализация `LocalizationBootstrap`, `AudioManager` + `MemoryFovPulse`, пауза по `Esc` посреди вспышки и защита кадра выхода) и `BaselineThreeZones_MenuToShoreHouseTowerAndEndingsWork`. На рендер-кадрах `360p`/`270p` свет маячка и призрачные доски `AccentMemory` различимы в `FogMist`. | Перевести `TASK-06` в `ready` после приёмки `TASK-04` и `TASK-03` в `done`; провести слепой проход с напарником без подсказок (включая проход без звука), записать ответы и решение о поправках. |

> [!note] Аудит хранилища 20.12.2026
> Статус переведён в `review`: техническая сборка и 72/72 PlayMode пройдены, но 6 пунктов живого слепого прогона с напарником ещё открыты.
