---
title: "TASK-19 — Q показывает прошлое и даёт услышать его"
sequence: 2
chapter: "Проверка основы"
tags: [task, ten-seconds, svet-v-okne, memory-q]
status: in-progress
owner: dev-1
phase: Phase 5
area: mechanic
priority: 1
phase_doc: "[[09_Svet_v_okne]]"
summary: "Q показывает прошлое и даёт услышать его"
sprint: 1
focus_q: true
depends_on: ["[[TASK-16_Q_Local_Anchors]]"]
---

# TASK-19 — Q показывает прошлое и даёт услышать его

[[09_Svet_v_okne|Десять секунд]] · 1. Проверка основы · [[Svet_v_okne_Story|Сюжет и загадки]]

Одна вспышка на короткое время возвращает фрагмент прежнего мира. Этот приём пригодится для досок, силуэта, лампы и старой улицы.

## Порядок работы и зависимости

Сначала [[TASK-16_Q_Local_Anchors|TASK-16]]. После приёмки входящих задач перевести в ready. Передать результат в [[TASK-20_Q_Garden_Playtest|TASK-20]].

## Какие файлы и сцены можно трогать

Новый компонент рядом с Scripts/Puzzles/MemoryAnchor.cs, Prefabs/Expansion/Memory, тесты и Sandbox_Test. Пробный сад подключает его автор в TASK-20.

## Что сделать

- [x] Привязать эффект к сработавшей точке. Сохранить общий onMemoryFlashTriggered для уже подключённых эффектов. У соседней точки прошлое не должно включиться от общего события.
- [x] На pulseDuration показывать выделенную группу прошлого, при необходимости скрывать группу настоящего. Сохранить исходную видимость каждого объекта. Исключить физику, подбор, повторные триггеры и подсказки E у призрачных копий.
- [x] Добавить локальный звук из мира с видимым источником и локализованной подписью. Согласовать с MemoryFovPulse, шёпотом и микшером из [[TASK-12_Audio_Ambience_Footsteps_And_GameFeel|TASK-12]]. Не дублировать сигнал.
- [x] Проверить завершение, паузу, отключение точки, смену шага и выгрузку. Подготовить пример с досками и инструкцию назначения двух групп в Inspector.

## Инструкция назначения двух групп в Inspector (для [[TASK-20_Q_Garden_Playtest|TASK-20]])

1. На нужный сокет памяти (в `PF_GardenTrial.prefab`: `MemorySockets/garden.turn.cart` в `(0, 1.10, 10.45)` или `MemorySockets/garden.turn.swing` в `(-9.50, 1.10, 10.45)`) добавить компонент `MemoryPastLayer` рядом с `MemoryAnchor` (или указать его в поле `Anchor`).
2. **Группа прошлого (`Past Objects`)**: назначить сценовый/префабный корневой объект прошлого, который по умолчанию выключен (из `TASK-17`: `PastBoards/Cart_Left` для `garden.turn.cart` и `PastBoards/Swing_Right` для `garden.turn.swing`). На время `anchor.pulseDuration` объекты включаются, а `Collider`, `Rigidbody`, `IInteractable`, вложенные `MemoryAnchor` и `playOnAwake` `AudioSource` нейтрализуются и точно восстанавливаются по окончании вспышки. При передаче Prefab-ассета создаётся призрачная копия без физики и интерактива, уничтожаемая при завершении.
3. **Группа настоящего (`Present Objects To Hide`)**: опционально указать декоративные объекты настоящего (например, заросли камыша), которые временно скрываются на `pulseDuration` и возвращаются в исходный `activeSelf`. Сам объект `MemoryAnchor` и его предки защищены от скрытия.
4. **Локальный звук, видимый маячок и подпись**:
   - `Sound Source Point` — точка в мире для `Local Sound Clip` (`Wood0.ogg` или fallback `AudioBank.memory` через группу `AudioBank.sfx`, `spatialBlend = 1`). При активном локальном звуке общий `PuzzleFeedback.Sound` не дублируется, а `MemoryFovPulse` срабатывает один раз.
   - `Sound Beacon Visual` и `Sound Beacon Light` (либо `Auto Create Beacon If Missing = true`) — визуальный маячок цвета `AccentMemory`, делающий направление понятным даже без звука.
   - `Sound Caption Key` + `Sound Caption Fallback Ru` / `Sound Caption Fallback En` — локализованная звуковая ремарка, объединяемая с `MemoryAnchor.Whisper` в единый вызов субтитров (рекомендуемый ключ при дальнейшем наполнении `LocalizationStrings.asset`: `echo.past.boards.sound`; сам `LocalizationStrings.asset` в `TASK-19` не изменялся).
5. Для проверки в редакторе без запуска Play Mode доступно контекстное меню компонента **Preview Past Layer** и метод `RestoreAll()`.

## Definition of Done

- [x] После трёх повторов и прерывания нет лишних копий, звука, света и коллизий. Игрок не падает при исчезновении прошлого.
- [x] Без звука направление понятно. Обычные точки без групп и звук исходной вспышки продолжают работать.
- [x] Выполнены применимые [[09_Svet_v_okne#Как закрыть карточку|общие проверки]] и записан результат.

## Результат проверки

| Дата и ревизия | Сценарий | Что получилось | Что осталось и кому передать |
| --- | --- | --- | --- |
| 15.12.2026 (`59d02ac` + локальные правки TASK-19; прогон в изолированной копии из-за открытого Unity Editor) | Визуальный прогон (`BuildAndCaptureBatchMode` до/во время/после на `Task16_GardenSwing`), EditMode (`Task08PuzzlesEditModeTests` + `Task19MemoryPastLayerEditModeTests`), PlayMode (`PuzzlesAndMemoryFlashPlayModeTests` + `Task19MemoryPastLayerPlayModeTests`), проверка `.meta` и `git status -sb` | Пройдено: 3 ревью-кадра подтвердили исчезновение `PresentReeds`, проявление 6 призрачных досок `PastBoards` + `SoundBeacon` и точный возврат; EditMode **14/14** (`Failed=0`); PlayMode **10/10** (`Failed=0`, включая все 7 тестов `TASK-08/TASK-16` и сценарии `TASK-19`: соседняя точка, пауза `Time.timeScale == 0`, 3 повтора и прерывание, отключение точки, смена шага квеста, обычные точки); `MissingMetaCount = 0`. | Передать в [[TASK-20_Q_Garden_Playtest\|TASK-20]] (`dev-1` / автор `TASK-20`): подключить `MemoryPastLayer` на `garden.turn.cart` и `garden.turn.swing` в `PF_GardenTrial.prefab` по инструкции выше. Зависимость `TASK-16` находится на `main` в статусе `review`. При появлении диалога **Reload** в открытом `Sandbox_Test.unity` нажать Reload (резервная копия в `Temp/restore/task19/`). |
| 15.12.2026 · working tree поверх `9bfda6e` | Доработка edge cases `MemoryPastLayer` + полный прогон EditMode (`-nographics`) и PlayMode (GPU) | Исправлены: точный возврат `scale`/`intensity`/`color` маячка при повторных прерываниях, порядок `RestoreAll()` (`SetActive` объектов прошлого до возврата коллайдеров/поведений, исключая срабатывание `playOnAwake`-звука), `HideFlags.DontSave` и авто-очистка EditMode-превью, runtime-вариант материала с `_EMISSION` для материалов без эмиссии (например `M_RyeOak`), сохранение `ActiveBeaconVisual` на неактивном маячке в PlayMode. Прошли все тесты `Task19MemoryPastLayerEditModeTests` (EditMode **61/62**, 1 сторонний сбой `Task06`) и `Task19MemoryPastLayerPlayModeTests` (PlayMode **72/72**, `Failed=0`). | Подготовлено к интеграции в [[TASK-20_Q_Garden_Playtest\|TASK-20]]; статус `review` сохраняется до приёмки. |
