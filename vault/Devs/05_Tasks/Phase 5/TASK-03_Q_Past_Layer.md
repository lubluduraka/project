---
title: TASK-03 — Q показывает прошлое и даёт услышать его
summary: Q показывает прошлое и даёт услышать его
legacy_id: TASK-19
slice: ten-seconds
chapter: Основа и Q
phase: Phase 5
sprint: 1
sequence: 3
status: review
owner: me
ai_mode: ai-safe
scene_lock: Stand (Sandbox / Dev)
priority: 1
area: mechanic
focus_q: true
depends_on:
- '[[TASK-02_Q_Local_Anchors]]'
source: '[[01_GDD_Concept#Что можно делать во время Q]]'
phase_doc: '[[09_Svet_v_okne]]'
tags:
- task
- ten-seconds
- svet-v-okne
- memory-q
aliases:
- TASK-19
- TASK-19_Q_Past_Layer
---

# TASK-03 — Q показывает прошлое и даёт услышать его

[[09_Svet_v_okne|Десять секунд]] · 1. Проверка основы · [[Svet_v_okne_Story|Сюжет и загадки]]

Одна вспышка на короткое время возвращает фрагмент прежнего мира. Этот приём пригодится для досок, силуэта, лампы и старой улицы.

## Порядок работы и зависимости

Сначала [[TASK-02_Q_Local_Anchors|TASK-02]]. После приёмки входящих задач перевести в ready. Передать результат в [[TASK-06_Q_Garden_Playtest|TASK-06]].

## Какие файлы и сцены можно трогать

Новый компонент рядом с Scripts/Puzzles/MemoryAnchor.cs, Prefabs/Expansion/Memory, тесты и Sandbox_Test. Пробный сад подключает его автор в TASK-06.

## Постановка сцены для ИИ-агента

- **Сцена и пространство:** `Assets/_Game/Scenes/Sandbox_Test.unity` + префаб `Assets/_Game/Prefabs/Expansion/Memory/PF_MemoryPastBoardsExample.prefab`. Стенд демонстрирует одновременное присутствие настоящего и слоя прошлого на одной площадке (например, провал настила + проявляемые доски прошлого).
- **Камера и свет (`Palette.cs`):** 3-е лицо; настоящее — приглушённый `TimberDark #312F2E` / `GroundMuted #535852`, слой прошлого — холодное сияние `AccentMemory #78B7B2` с плавным появлением и растворением (никакой кислотности, `Smoothness ∈ [0.05, 0.20]`).
- **Готовые ассеты в `stilstill`:** `Assets/_Game/Scripts/Puzzles/MemoryPastLayer.cs`, `Assets/_Game/Scripts/Puzzles/MemoryAnchor.cs`, `Assets/_Game/Scripts/Editor/MemoryPastLayerSetupTool.cs`, `Assets/_Game/Prefabs/Expansion/Memory/PF_MemoryPastBoardsExample.prefab`.
- **Партитура битов (Beat-by-Beat):**

| Бит | Ввод игрока | Визуал и коллайдеры | Звук + субтитр без звука | Состояние |
| --- | --- | --- | --- | --- |
| 1 | До нажатия `Q` | Активны только объекты настоящего; группа `pastObjects` скрыта | Обычный эмбиент зоны | Нейтрально |
| 2 | Нажать `Q` у якоря | `pastObjects` проявляются, опционально скрывая/подменяя указанные элементы настоящего; при декоративном слое коллайдеры отключены, при материальном (см. `TASK-09`) включается безопасная опора | `AudioClip` прошлого + обязательный `soundCaptionKey` в субтитрах | `solvedIds` не меняется |
| 3 | Затухание / пауза `Esc` / выгрузка сцены | Плавное возвращение настоящего; `Time.timeScale = 0` замораживает таймер слоя; `OnDisable` гарантированно сбрасывает состояние | Плавное затухание `AudioSource` без щелчков | Нет залипших объектов |

- **Done Gate для ИИ:** `Task19MemoryPastLayerEditModeTests` и `Task19MemoryPastLayerPlayModeTests` зелёные; 270p/360p читаемость обоих слоёв подтверждена.

## Что сделать

- [x] Привязать эффект к сработавшей точке. Сохранить общий onMemoryFlashTriggered для уже подключённых эффектов. У соседней точки прошлое не должно включиться от общего события.
- [x] На pulseDuration показывать выделенную группу прошлого, при необходимости скрывать группу настоящего. Сохранить исходную видимость каждого объекта. Исключить физику, подбор, повторные триггеры и подсказки E у призрачных копий.
- [x] Добавить локальный звук из мира с видимым источником и локализованной подписью. Согласовать с MemoryFovPulse, шёпотом и микшером из [[LEGACY-14_Audio_Ambience_Footsteps_And_GameFeel|LEGACY-14]]. Не дублировать сигнал.
- [x] Проверить завершение, паузу, отключение точки, смену шага и выгрузку. Подготовить пример с досками и инструкцию назначения двух групп в Inspector.

## Инструкция назначения двух групп в Inspector (для [[TASK-06_Q_Garden_Playtest|TASK-06]])

1. На нужный сокет памяти (в `PF_GardenTrial.prefab`: `MemorySockets/garden.turn.cart` в `(0, 1.10, 10.45)` или `MemorySockets/garden.turn.swing` в `(-9.50, 1.10, 10.45)`) добавить компонент `MemoryPastLayer` рядом с `MemoryAnchor` (или указать его в поле `Anchor`).
2. **Группа прошлого (`Past Objects`)**: назначить сценовый/префабный корневой объект прошлого, который по умолчанию выключен (из `TASK-04`: `PastBoards/Cart_Left` для `garden.turn.cart` и `PastBoards/Swing_Right` для `garden.turn.swing`). На время `anchor.pulseDuration` объекты включаются, а `Collider`, `Rigidbody`, `IInteractable`, вложенные `MemoryAnchor` и `playOnAwake` `AudioSource` нейтрализуются и точно восстанавливаются по окончании вспышки. При передаче Prefab-ассета создаётся призрачная копия без физики и интерактива, уничтожаемая при завершении.
3. **Группа настоящего (`Present Objects To Hide`)**: опционально указать декоративные объекты настоящего (например, заросли камыша), которые временно скрываются на `pulseDuration` и возвращаются в исходный `activeSelf`. Сам объект `MemoryAnchor` и его предки защищены от скрытия.
4. **Локальный звук, видимый маячок и подпись**:
   - `Sound Source Point` — точка в мире для `Local Sound Clip` (`Wood0.ogg` или fallback `AudioBank.memory` через группу `AudioBank.sfx`, `spatialBlend = 1`). При активном локальном звуке общий `PuzzleFeedback.Sound` не дублируется, а `MemoryFovPulse` срабатывает один раз.
   - `Sound Beacon Visual` и `Sound Beacon Light` (либо `Auto Create Beacon If Missing = true`) — визуальный маячок цвета `AccentMemory`, делающий направление понятным даже без звука.
   - `Sound Caption Key` + `Sound Caption Fallback Ru` / `Sound Caption Fallback En` — локализованная звуковая ремарка, объединяемая с `MemoryAnchor.Whisper` в единый вызов субтитров (рекомендуемый ключ при дальнейшем наполнении `LocalizationStrings.asset`: `echo.past.boards.sound`; сам `LocalizationStrings.asset` в `TASK-03` не изменялся).
5. Для проверки в редакторе без запуска Play Mode доступно контекстное меню компонента **Preview Past Layer** и метод `RestoreAll()`.

## Definition of Done

- [x] После трёх повторов и прерывания нет лишних копий, звука, света и коллизий. Игрок не падает при исчезновении прошлого.
- [x] Без звука направление понятно. Обычные точки без групп и звук исходной вспышки продолжают работать.
- [x] Выполнены применимые [[09_Svet_v_okne#Как закрыть карточку|общие проверки]] и записан результат.

## Результат проверки

| Дата и ревизия | Сценарий | Что получилось | Что осталось и кому передать |
| --- | --- | --- | --- |
| 15.12.2026 (`59d02ac` + локальные правки TASK-03; прогон в изолированной копии из-за открытого Unity Editor) | Визуальный прогон (`BuildAndCaptureBatchMode` до/во время/после на `Task16_GardenSwing`), EditMode (`Task08PuzzlesEditModeTests` + `Task19MemoryPastLayerEditModeTests`), PlayMode (`PuzzlesAndMemoryFlashPlayModeTests` + `Task19MemoryPastLayerPlayModeTests`), проверка `.meta` и `git status -sb` | Пройдено: 3 ревью-кадра подтвердили исчезновение `PresentReeds`, проявление 6 призрачных досок `PastBoards` + `SoundBeacon` и точный возврат; EditMode **14/14** (`Failed=0`); PlayMode **10/10** (`Failed=0`, включая все 7 тестов `LEGACY-08/TASK-02` и сценарии `TASK-03`: соседняя точка, пауза `Time.timeScale == 0`, 3 повтора и прерывание, отключение точки, смена шага квеста, обычные точки); `MissingMetaCount = 0`. | Передать в [[TASK-06_Q_Garden_Playtest\|TASK-06]] (`dev-1` / автор `TASK-06`): подключить `MemoryPastLayer` на `garden.turn.cart` и `garden.turn.swing` в `PF_GardenTrial.prefab` по инструкции выше. Зависимость `TASK-02` находится на `main` в статусе `review`. При появлении диалога **Reload** в открытом `Sandbox_Test.unity` нажать Reload (резервная копия в `Temp/restore/task19/`). |
| 15.12.2026 · working tree поверх `9bfda6e` | Доработка edge cases `MemoryPastLayer` + полный прогон EditMode (`-nographics`) и PlayMode (GPU) | Исправлены: точный возврат `scale`/`intensity`/`color` маячка при повторных прерываниях, порядок `RestoreAll()` (`SetActive` объектов прошлого до возврата коллайдеров/поведений, исключая срабатывание `playOnAwake`-звука), `HideFlags.DontSave` и авто-очистка EditMode-превью, runtime-вариант материала с `_EMISSION` для материалов без эмиссии (например `M_RyeOak`), сохранение `ActiveBeaconVisual` на неактивном маячке в PlayMode. Прошли все тесты `Task19MemoryPastLayerEditModeTests` (EditMode **61/62**, 1 сторонний сбой `Task06`) и `Task19MemoryPastLayerPlayModeTests` (PlayMode **72/72**, `Failed=0`). | Подготовлено к интеграции в [[TASK-06_Q_Garden_Playtest\|TASK-06]]; статус `review` сохраняется до приёмки. |
| 16.12.2026 · локально поверх `7f49565` | Unity 6000.7.0f1, отдельная копия. В `Assets/_Game/` изменены `Scripts/Puzzles/MemoryPastLayer.cs`, `Tests/EditMode/Task19MemoryPastLayerEditModeTests.cs`, `Tests/PlayMode/Task19MemoryPastLayerPlayModeTests.cs`. Сцены и префабы без правок. | На исходном коде воспроизведены активный коллайдер копии в первом кадре и потеря исходного цвета свечения. Копия теперь готовится под выключенным родителем, при прерывании скрывается сразу, исходные параметры рендера возвращаются. Проверены пауза, три повтора, переключение цели, отключение, выгрузка во время вспышки, защита родителя слоя и опора игрока на месте первой доски. `Task19MemoryPastLayerEditModeTests` 4/4, `Task19MemoryPastLayerPlayModeTests` 8/8. | Сначала парная приёмка TASK-02. Затем оценить направление со звуком и без него, разборчивость подписи и яркость маячка в Game View. Интеграцию в сад не меняли. |
| 16.12.2026 · обе карточки | Полные наборы до и после правок. В отдельном прогоне Q через Input System в `Sandbox_Test`, камера стенда 640×360 с туманом. | До правок Edit Mode 62/62 и Play Mode 75/75. После правок 62/62 и 80/80. Проверены RU/EN, замена четырёх камышей шестью досками и возврат, микшер SFX, один общий сигнал и отсутствие реакции у соседа. YAML сцены, обоих префабов памяти и материала досок разобран, битых fileID, GUID и отсутствующих пар .meta в проверенных файлах нет. | В полном прогоне до и после есть предупреждения AudioListener и сообщение службы лицензирования Unity об обновлении токена. Ошибок компиляции и исключений игрового кода нет. Прежний сбой LEGACY-11 не повторился. |

### Парная проверка в Play Mode

1. Запусти `Assets/_Game/Scenes/Sandbox_Test.unity`. Подойди к `(5, 0, 0)` и смотри вдоль +X на `Task19_PastBoardsStand`. Нажми Q. На 3 секунды вместо камышей появятся шесть досок и маячок. Ожидается один скрип с подписью «[Скрип старых досок над водой]». Подсказка E на досках не появляется.
2. Повтори через 5 игровых секунд с выключенным звуком в Game View. Проверь, понятно ли направление по доскам и маячку. В EN ожидается «[Creak of old boards over the water]». Верни звук к исходной настройке.
3. На третьей вспышке нажми Esc, подожди 3 секунды и продолжи игру. Эффект должен завершиться после оставшегося игрового времени. При следующей Q отключи компонент `MemoryAnchor` на `Task16_GardenSwing` во время вспышки. Камыши должны вернуться сразу, свет, доски и звук должны исчезнуть. Проверь Console и останови Play без сохранения.
