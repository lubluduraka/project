---
title: TASK-11 — Сохранения, предметы и три варианта снимка
summary: Сохранения, предметы и три варианта снимка
legacy_id: TASK-21
slice: ten-seconds
chapter: Пролог · Чужой огонь
phase: Phase 6
sprint: 2
sequence: 11
status: in-progress
owner: me
ai_mode: ai-safe
scene_lock: Scripts / Core
priority: 0
area: core
focus_q: true
depends_on:
- '[[TASK-01_Fix_QuestManager_Begin_NullRef]]'
- '[[TASK-05_Story_Continuity]]'
- '[[TASK-06_Q_Garden_Playtest]]'
source: '[[07 После чтения — разбор и постановка#Что именно здесь придумано]]'
phase_doc: '[[09_Svet_v_okne]]'
tags:
- task
- svet-v-okne
- ten-seconds
- memory-q
aliases:
- TASK-21
- TASK-21_Memory_Progress
---

# TASK-11 — Сохранения, предметы и три варианта снимка

[[09_Svet_v_okne#Пролог · Чужой огонь|Пролог · Чужой огонь]] · [[07 После чтения — разбор и постановка#Что именно здесь придумано|Текст и постановка]] · [[13_Story_State|Состояния]] · [[Svet_v_okne_Story|Хронология]]

## Контекст и сюжетная цель

Пролог и пять глав маршрута «Десять секунд» вводят этапы вечернего обхода на берегу, утренний ключ рыбака с сохранением до самого эпилога, адрес родителей из семейного фото, три состояния детского снимка у качелей (вместе / опоздал / пропущено) + отдельную память о стеклянной банке, поэтапное признание на маяке (`truth`) и осмотр обратного билета с выбором развязки A или B.

Текущая реализация сохранений (`SaveSystem.cs` + `GameStateManager.cs` + `QuestManager.cs` + `CheckpointSaveProbe.cs`) рассчитана на старый 3-зонный срез (`LEGACY-09`):
1. `SaveSystem.Read(string scene)` жёстко требует `state.itemIds.Contains("ColdLighter")`, хотя в новом прологе зажигалка лежит на полке в хижине до вечернего обхода (`TASK-14`), а в эпилоге Б бумаги сжигаются (`TASK-40`).
2. `CheckpointSaveProbe.TryReadValidCheckpoint(...)` не проверяет те же инварианты, что `SaveSystem.Read(...)`, из-за чего кнопка «Продолжить» в `MainMenuUI` может включиться, а сцена всё равно сбросится в начало.
3. `QuestManager.Begin(...)` при переходе `Zone_01_Shore` → `Zone_02_House` принудительно удаляет `Key_ShoreGate` из инвентаря (`pocket.RemoveItem(...)`), тогда как по новому сценарию ключ с зелёным поплавком остаётся у Rye до передачи смотрителю (А) или рыбаку (Б).
4. Отсутствуют поля и миграция для трёх вариантов детского снимка, отдельного факта `memory.swing` (банка), стадий пролога/вокзала/эпилога и старых слотов сохранения.

Цель `TASK-11` — сделать единую, обратно совместимую схему состояния `GameStateManager` и `SaveSystem` для всех эпизодов `Phase 6–9`, не ломая существующие сцены и тесты до переключения контента.

## Порядок работы и зависимости

- **Входящие зависимости:** выполнять после приёмки [[TASK-05_Story_Continuity|TASK-05]] ([[Svet_v_okne_Story#Сверка по сценам|хронология и условия раскрытия билета]]) и [[TASK-06_Q_Garden_Playtest|TASK-06]] (подтверждённая граница локальных `Q`-якорей и `MemoryPastLayer`).
- **Передача дальше:** после завершения схемы и миграции передать готовые контракты состояния в [[TASK-12_Shipwreck|TASK-12]] (старт пролога в `Zone_01_Shore`) и [[TASK-22_Swing_Echo|TASK-22]] (автоспуск и три варианта снимка у качелей).
- **Параллельная работа:** `owner: dev-1` работает в `Scripts/Core`, `Scripts/Narrative/QuestManager.cs`, `Scripts/UI/CheckpointSaveProbe.cs` и тестах, не редактируя `Zone_01_Shore.unity`, `Zone_02_House.unity`, `Zone_03_Tower.unity` и `Player.prefab` без согласования по [[10_Sequential_Roadmap#Передача сцен|правилам передачи сцен]].

## Границы правок (разрешённые и запрещённые файлы)

- **Разрешено изменять:**
  - `Assets/_Game/Scripts/Core/GameStateManager.cs`
  - `Assets/_Game/Scripts/Core/SaveSystem.cs`
  - `Assets/_Game/Scripts/Core/SceneLoader.cs` (при необходимости безопасной передачи состояния/эпилога)
  - `Assets/_Game/Scripts/Narrative/QuestManager.cs`
  - `Assets/_Game/Scripts/UI/CheckpointSaveProbe.cs`
  - `Assets/_Game/Tests/EditMode/` (новые тесты `Task21SaveStateEditModeTests.cs`)
  - `Assets/_Game/Tests/PlayMode/` (новые тесты `Task21MemoryProgressPlayModeTests.cs` и синхронизация регрессионных проверок сохранений)
  - Изолированные тестовые копии JSON-слотов во временной папке (`Path.GetTempPath()`) внутри тестов.
- **Запрещено трогать без согласования:**
  - `Assets/_Game/Scenes/Zone_01_Shore.unity`, `Zone_02_House.unity`, `Zone_03_Tower.unity`, `MainMenu.unity`, `Sandbox_Test.unity`
  - Реальные пользовательские сохранения в `Application.persistentDataPath/save_slot_0.json` (тесты обязаны делать backup/restore, как в `Review5PolishPlayModeTests`)
  - `Assets/_Game/Prefabs/Player/Player.prefab` и префабы сцен.

## Постановка сцены для ИИ-агента

> [!tip] Тип задачи: ядро состояний, сохранений и миграции слотов (`Scripts / Core`, **P0 Блокер**). Сцены `.unity` не редактировать — проверять на тестовых слотах и PlayMode-пробах!

- **Готовые скрипты в `stilstill`:** `Assets/_Game/Scripts/Core/GameStateManager.cs`, `SaveSystem.cs`, `SceneLoader.cs`, `EndingManager.cs`, `Assets/_Game/Scripts/Evidence/EvidenceInventory.cs`, `Assets/_Game/Scripts/Narrative/QuestManager.cs`, `Assets/_Game/Scripts/UI/CheckpointSaveProbe.cs`.
- **Матрица данных, которую ИИ обязан гарантировать в `GameStateManager` / `SaveSystem`:**

| Блок состояния | Точные поля / ключи (`13_Story_State`) | Инвариант при `Save → Continue` |
| --- | --- | --- |
| Пролог (`Zone_01_Shore`) | `prologueStage`, `shore.rescued`, `shore.cabin_awake`, `shore.letter_part1`, `shore.shed_unbarred`, `shore.crate_found`, `shore.flounder_photo`, `shore.lanterns_prepared`, `shore.boat_replied`, `shore.supper_done`, `shore.night_windows`, `shore.bread_taken`, `shore.morning_key_given`, `shore.title_shown` | Никакого повтора крушения, ужина, ответа катера или титра; детали обхода не попадают в `EvidenceInventory` |
| Сады и Качели | `garden.cross`, `garden.wicket`, `swingOutcome` (`Together`/`Late`/`Missed`), `memory.swing` | Вариант снимка хранится без нового слота инвентаря; `memory.swing` пишется отдельно после неба |
| Дом и Перенос Q | `house.cellar_drained`, `house.attic_experiment`, **`memory.transfer.glass_negative`** (`EV_PorchGlassNegative`), `house.photo_aligned`, `house.kitchen_flashback`, `house.sign_uncovered` | Негатив переносится в 1 экземпляре и не дублируется при повторном `Q`; `417` не открывает выход без `house.kitchen_flashback` |
| Маяк и Финал | `station.ledger`, `station.ebb`, `tower.thursday_seen`, `truth`, `ticket.inspected`, `ending.a.*` / `ending.b.*` | До `truth` билет скрыт даже в инвентаре; подтверждённый финал не переключается после перезагрузки |
| Миграция старых слотов | `MigrateLegacyState` (слоты исходного среза до ворот / после ворот / до выбора) | Старый слот не кидает игрока обратно в каюту; при израсходованном ключе на воротах восстанавливает возврат ключа без повторного поручения |

- **Done Gate для ИИ:** Все EditMode и PlayMode тесты сохранений/миграции зелёные; `CheckpointSaveProbe` подтверждает чистое восстановление на каждой контрольной точке.

## Техническая спецификация для ИИ-агента

### Архитектура, скрипты и существующие ассеты

- **Существующие скрипты и их текущее поведение:**
  - `Assets/_Game/Scripts/Core/GameStateManager.cs`: сериализуемый класс с полями `currentScene` (`string`), `questStepId` (`string`), `itemIds` (`List<string>`), `collectedIds` (`List<string>`), `solvedIds` (`List<string>`), методами `Solved(id)`, `Solve(id)`, `Capture(EvidenceInventory)`.
  - `Assets/_Game/Scripts/Core/SaveSystem.cs`: статические `Read(string scene)` и `Write(GameStateManager state)`. Сейчас `Read(scene)` проверяет `state?.currentScene == scene && state.itemIds != null && state.itemIds.Contains("ColdLighter") && state.collectedIds != null && state.solvedIds != null`. Пишет через `pending = path + ".tmp"` и `File.Replace` / `File.Move`.
  - `Assets/_Game/Scripts/UI/CheckpointSaveProbe.cs`: `TryReadValidCheckpoint(out CheckpointInfo info, string customPath = null)` читает JSON в `SavePayloadEnvelope` (`currentScene`, `sceneName`, `questStepId`), отсекает пустые/битые файлы. Используется `MainMenuUI.RefreshSaveState()` и `OnContinueClicked()`.
  - `Assets/_Game/Scripts/Narrative/QuestManager.cs`:
    - `Begin(GameStateManager previous)` восстанавливает `pocket` (`EvidenceInventory.ImportIds`), сбрасывает на `chapterItems` при `previous == null || !ImportIds(...)`.
    - Строка 81–82: `if (State.currentScene == SceneLoader.Shore && zone == SceneLoader.House) pocket.RemoveItem(... "Key_ShoreGate")` — **подлежит удалению/замене** логикой сохранения утреннего ключа до эпилога.
    - `TryRemember()` + `Realization()` ставит `State.Solve("truth")` по наличию `BurnedLetter_Combined`.
    - `Refresh()` вычисляет `ActiveStep` из `steps.First(...)` по `solvedIds`/`collectedIds` и вызывает `SaveSystem.Write(State)`.
  - `Assets/_Game/Scripts/Evidence/EvidenceInventory.cs`: `ExportIds()`, `ImportIds(IEnumerable<string>)`, `AddItem`, `RemoveItem`, `HasItem`.
  - `Assets/_Game/Scripts/Core/SceneLoader.cs`: передаёт `transfer` между сценами при `Request(target, carryProgress: true)` и вызывает `SaveSystem.Read(scene.name)` при прямом входе/Continue.

- **Предлагаемое расширение `GameStateManager` (совместимое с `UnityEngine.JsonUtility`):**
  - Добавить версионирование схемы: `public int schemaVersion = CurrentSchemaVersion;` (где `CurrentSchemaVersion = 2`; у старых JSON-слотов при десериализации `schemaVersion == 0`).
  - Добавить явные типизированные поля верхнего уровня (или строковые константы/enum для `JsonUtility`) с безопасными значениями по умолчанию:
    - `public string prologueStage = string.Empty;` — стадия пролога/берега (`""` / `"shipwreck_done"` / `"cabin_awake"` / `"round_started"` / `"crate_found"` / `"lanterns_lit"` / `"boat_replied"` / `"supper_done"` / `"night_complete"` / `"morning_key_given"`).
    - `public string swingPhotoState = SwingPhotoStates.Missed;` — состояние второго дубля у качелей: `"Together"` (вместе), `"Late"` (опоздал), `"Missed"` (пропущено / дефолт для старых слотов).
    - `public bool swingJarMemory;` — отдельный факт воспоминания о банке (`memory.swing`): записывается **один раз** после завершения разговора о цвете моря (и при завершении любого из двух первых дублей), независимо от того, успел ли игрок на второй дубль или ушёл раньше. Не занимает слот в `EvidenceInventory`.
    - `public string endingChoice = string.Empty;` — подтверждённая ветка выбора на причале (`""` / `"EndingA"` / `"EndingB"`).
    - `public bool epilogueCompleted;` — флаг завершения выбранного эпилога после итогового титра (`"А · На крыльце"` или `"Б · До следующего рейса"`), чтобы не перезапускать игру заново из хижины эпилога.
  - Добавить константы идентификаторов фактов (в отдельном статическом классе `StoryFactIds` внутри `MistAndEcho.Core` или в `GameStateManager`):
    - **Пролог (`Zone_01_Shore`):** `shore.rescued`, `shore.cabin_awake`, `shore.letter_part1`, `shore.round_started`, `shore.crate_found`, `shore.flounder_photo`, `shore.lanterns_lit`, `shore.boat_replied`, `shore.supper_done`, `shore.night_windows`, `shore.morning_key_given`, `shore.title_shown`, `shore.gate_opened`.
    - **Поле и сады (`Zone_01_Shore` / `Zone_02_House`):** `field.call_done` (опционально), `gardens.swing_visited`, `memory.swing` (дублируется в `swingJarMemory`).
    - **Дом и улица (`Zone_02_House`):** `Zone_02_House.witness`, `house.cellar_drained`, `house.attic_experiment`, `house.address_known` (с оборота `Photo_Ashwick_Full`), `Zone_02_House.box` (`417`), `Zone_02_House.gate` (`EV_Key_TowerPath`).
    - **Вокзал и маяк (`Zone_03_Tower`):** `station.ledger`, `station.tide_drained`, `station.ebb`, `Zone_03_Tower.witness`, `Zone_03_Tower.box` (`071`), `tower.thursday_remembered`, `truth` (строго после завершения диалога признания!), `ticket.inspected` (строго после ручного открытия/осмотра обратного билета после `truth`), `ending.a.confirmed`, `ending.b.confirmed`, `ending.a.key_returned`, `ending.b.key_returned`, `ending.a.completed`, `ending.b.completed`.

### Состояния, флаги и сохранения

- **Отмена обязательного требования `ColdLighter` в `SaveSystem.Read(string scene)`:**
  - В `SaveSystem.Read(string scene)` убрать проверку `state.itemIds.Contains("ColdLighter")`.
  - Валидный файл сохранения должен иметь: непустой `currentScene` (равный целевой `scene`), не-null `itemIds`, `collectedIds`, `solvedIds` (если в файле до миграции эти списки отсутствовали, `MigrateIfNeeded(state)` инициализирует пустые `List<string>` только при наличии валидного `currentScene`).
  - Проверять целостность `itemIds`: если при импорте в `EvidenceInventory` встречается неизвестный ID (повреждённый/устаревший ID), либо фильтровать по `catalog` с предупреждением, либо возвращать контролируемый fallback без падения `ImportIds`.
- **Согласованность `SaveSystem` и `CheckpointSaveProbe`:**
  - Расширить `CheckpointSaveProbe.SavePayloadEnvelope` полями `schemaVersion`, `epilogueCompleted`, `endingChoice` и проверкой базовой валидности JSON (включая допустимость `currentScene` в наборе игровых сцен `Zone_01_Shore`, `Zone_02_House`, `Zone_03_Tower`).
  - Если `epilogueCompleted == true`, `CheckpointSaveProbe` должен либо помечать точку как завершённое прохождение (чтобы `Continue` открывал экран выбора/титров или безопасно возвращал к точке перед выбором, а не запускал заново сцену эпилога в хижине), либо очищать/финализировать слот по согласованию с `EndingManager` (`TASK-38`/`TASK-39`/`TASK-40`). Обязательное правило из `13_Story_State.md`: **не запускать заново игру из хижины эпилога** при `Continue` после финального титра.
- **Правило «однократной записи по действию» (идемпотентность):**
  - Запрещено записывать в `solvedIds` / `collectedIds` / новые поля:
    - временную вспышку `Q` (`MemoryFlashController.TriggerFlash` на локальных якорях);
    - простой вход в триггер радиуса `MemoryAnchor` (кроме явного разового сюжетного триггера `triggerOnceOnEntry`, если он прямо помечен как сюжетный шаг);
    - открытие панели (`EvidenceViewerUI`, `CipherBoxUI`, `NoteReaderUI`) до совершения действия внутри неё (например, `ticket.inspected` пишется только после открытия конверта/переворота билета, `swingPhotoState` — только в момент щелчка затвора на 2-м дубле, а не при входе к качелям).
  - Повторный осмотр качелей или фотографии после фиксации результата НЕ перезаписывает `swingPhotoState`.
- **Логика утреннего ключа (`Key_ShoreGate`) и малого ключа (`Key_TowerPath`):**
  - Ключ рыбака (`EV_Key_ShoreGate`, ID `Key_ShoreGate`) выдаётся ровно один раз утром (`shore.morning_key_given`).
  - После открытия ворот на холме (`shore.gate_opened` / `Zone_01_Shore.gate`) **НЕ удалять** `Key_ShoreGate` из `EvidenceInventory` ни в `KeyLockInteractable` (`consumeKeyOnUnlock = false`), ни при переходе `Zone_01_Shore` → `Zone_02_House` в `QuestManager.Begin`. Ключ остаётся в кармане до передачи смотрителю в концовке A (`TASK-39`) или возврата рыбаку у двери в концовке B (`TASK-40`).
  - Малый ключ от калитки дома (`EV_Key_TowerPath`) при выходе из Ashwick (`TASK-30`) расходуется / остаётся в калитке и не трогает поплавок рыбака.
- **Разделение правды (`truth`) и обратного билета (`ticket.inspected`):**
  - До установки `State.Solved("truth")` данные обратной стороны билета, имя пассажира и дата оплаты в инвентаре/осмотре не раскрываются (`EV_ReturnTicket` / UI осмотра проверяет `State.Solved("truth") && State.Solved("ticket.inspected")`).
  - `truth` ставится в момент завершения признания; `ticket.inspected` ставится отдельным действием игрока после него.
- **Миграция старых слотов (`schemaVersion < 2`):**
  - Написать детерминированную функцию `GameStateManager.MigrateLegacyState(GameStateManager state)`:
    1. **Слот `Zone_01_Shore` до ворот** (нет `Zone_01_Shore.gate` в `solvedIds`):
       - Не повторять крушение, если уже есть любой шаг/улика; если в старом слоте `Key_ShoreGate` ещё не взят и `shore.morning_key_given` отсутствует, перевести на безопасный этап берега без поломки `QuestManager`.
    2. **Слот `Zone_01_Shore` после ворот или `Zone_02_House` (где старый код уже списал `Key_ShoreGate`):**
       - Если `state.currentScene == "Zone_02_House"` или `state.solvedIds.Contains("Zone_01_Shore.gate")`, и при этом в `itemIds` нет `"Key_ShoreGate"`, и нет `"ending.a.key_returned"` / `"ending.b.key_returned"`: автоматически вернуть `"Key_ShoreGate"` в `itemIds` и `collectedIds`, а также добавить `"shore.morning_key_given"` и `"shore.gate_opened"` в `solvedIds` — **без повторного запуска вечернего обхода**.
    3. **Любой старый слот без `swingPhotoState`:**
       - Установить `swingPhotoState = SwingPhotoStates.Missed` («пропущено»).
    4. **Поздний слот `Zone_03_Tower` (с `BurnedLetter_Combined` / `truth`, но без `ticket.inspected`):**
       - Оставить возможность открыть/осмотреть обратный билет на маяке сразу после `truth`, не требуя перепрохождения шкатулки `071`; если `endingChoice` уже был сохранён — сохранить завершённый исход.

### Локализация (RU / EN) и контент

- Новых пользовательских текстов `TASK-11` не добавляет (при необходимости отладочных или предупреждающих сообщений использовать существующие ключи локализации; для будущего состояния «ключ всё ещё в кармане» описать ключ в `EV_Key_ShoreGate` в рамках `TASK-18`).
- Важное правило для локализации состояния снимка у качелей и оборота билета: `GameStateManager` хранит **машинно-независимые ID** (`"Together"`, `"Late"`, `"Missed"`, `"EndingA"`, `"EndingB"`), а не локализованные строки RU/EN, чтобы смена языка в `SettingsMenuUI` не ломала сохранения.

### Ограничения, краевые случаи и что не сломать

- **Не ломать существующие тесты до миграции сцен:** `Review5PolishPlayModeTests` (`BaselineThreeZones_MenuToShoreHouseTowerAndEndingsWork`) и `ShoreInventoryPlayModeTests` проверяют текущую работу `QuestManager` и `EvidenceInventory` в текущих `Zone_01_Shore` / `Zone_02_House` / `Zone_03_Tower`. При изменении `QuestManager.Begin` (например, сохранении `Key_ShoreGate` при переходе в `Zone_02_House`) проверить совместимость с `steps` и убедиться, что `Review5PolishPlayModeTests` остаётся зелёным.
- **Ранние коды и нелинейный порядок:** сохранение и вычисление `ActiveStep` в `QuestManager` должно опираться на набор фактических флагов в `solvedIds` / `collectedIds`, чтобы ввод кода `417` или `071` заранее, перестановка подвала и чердака или разговор с соседкой после подбора фото не пропускали обязательные сцены (см. правило в `13_Story_State.md`).
- **Повреждённый JSON / пустой файл / прерывание записи:** `SaveSystem.Write` пишет во временный `.tmp`, `SaveSystem.Read` и `CheckpointSaveProbe` перехватывают исключения чтения и JSON-парсинга и возвращают `null`/`false` без необработанных исключений.
- **Респавн (`OutOfBoundsRespawn` / падение `y < -6`):** респавн НЕ должен откатывать уже записанные факты или выдавать повторные предметы; `New Game` (через `CheckpointSaveProbe.TryDeleteCheckpoint` / `MainMenuUI`) должен полностью очищать старые флаги, `swingPhotoState`, `swingJarMemory`, `endingChoice` и `epilogueCompleted`.

## Что сделать (подробный чек-лист)

- [x] Расширить `GameStateManager.cs`: добавить `schemaVersion` (актуальная `2`), `prologueStage`, `swingPhotoState` (`Together` / `Late` / `Missed`), `swingJarMemory`, `endingChoice`, `epilogueCompleted` и статический реестр идентификаторов фактов для пролога (этап обхода, камбала, сон, утренний ключ), поля/садов (`memory.swing`), дома (адрес, подвал, чердак, шкатулка `417`), вокзала (ведомость, отлив), маяка (`071`, четверг, `truth`, осмотр билета) и эпилогов A/B.
- [x] Реализовать миграцию старых сохранений (`MigrateLegacyState`) в `GameStateManager` / `SaveSystem`: восстановление `Key_ShoreGate` для слотов после ворот или в `Zone_02_House` без повторного вечернего обхода, выставление `swingPhotoState = Missed` по умолчанию, безопасная обработка поздних слотов `Zone_03_Tower` с `truth` без билета и с завершённым исходом.
- [x] Обновить `SaveSystem.Read(string scene)`: убрать жёсткую проверку `state.itemIds.Contains("ColdLighter")`, валидировать структуру JSON и вызывать миграцию при `schemaVersion < 2`.
- [x] Обновить `CheckpointSaveProbe.TryReadValidCheckpoint`: синхронизировать критерии валидности с `SaveSystem.Read`, учитывать `epilogueCompleted` (не перезапускать игру из хижины эпилога при `Continue`).
- [x] Обновить `QuestManager.cs`: убрать удаление `Key_ShoreGate` при переходе `Zone_01_Shore` → `Zone_02_House`, чтобы утренний ключ оставался у Rye вплоть до эпилога; гарантировать, что `solvedIds`/`collectedIds` пополняются ровно один раз по фактическому действию и никогда от временной вспышки `Q`, входа в радиус или простого открытия панели; разделить `truth` и осмотр билета; не позволять раннему вводу кода пропускать сюжетные сцены.
- [ ] Согласовать с авторами сцен и зафиксировать в коде/комментариях правила возврата при `Continue` и респавне для каждой ключевой точки из [[13_Story_State]]: после крушения, в обходе, в саду, после отлива, после признания и после выбора A/B.
- [x] Добавить EditMode и PlayMode тесты (на изолированных копиях JSON-слотов во временных файлах, с backup/restore реального `save_slot_0.json`) на старые слоты каждой зоны, повреждённый JSON, респавн, ранние коды, три состояния `swingPhotoState` + `swingJarMemory` и `New Game`.

## Автотесты и верификация

- **EditMode (`Assets/_Game/Tests/EditMode/Task21SaveStateEditModeTests.cs`):**
  - `SaveSystemRead_WorksWithoutColdLighterInInventory`: JSON без `"ColdLighter"` (пролог до полки и эпилог Б после сожжения) успешно читается `SaveSystem.Read` и согласован с `CheckpointSaveProbe.TryReadValidCheckpoint`.
  - `LegacySlots_MigrateCleanlyPerZone`: копия старого v1 слота для `Zone_01_Shore` (до и после ворот), `Zone_02_House` (где ключ был списан старым кодом) и `Zone_03_Tower` (с `truth` без билета) корректно мигрирует: ключ возвращается в `itemIds` без повторного обхода, `swingPhotoState` ставится в `Missed`.
  - `CorruptedOrEmptySave_ReturnsNullWithoutException`: битый JSON, пустой файл и отсутствующий `currentScene` безопасно отклоняются и в `SaveSystem.Read`, и в `CheckpointSaveProbe`.
  - `SwingPhotoAndJarMemory_AreIndependentAndWriteOnce`: проверка всех 3 значений `swingPhotoState` (`Together`, `Late`, `Missed`) и независимого `swingJarMemory`; повторная попытка записи не перезаписывает зафиксированный второй дубль.
- **PlayMode (`Assets/_Game/Tests/PlayMode/Task21MemoryProgressPlayModeTests.cs` + прогон `Review5PolishPlayModeTests`):**
  - `Continue_DoesNotDuplicateItemsOrResetLateSlotToShore`: загрузка слота в доме и у маяка не дублирует улики, сохраняет `Key_ShoreGate` до эпилога и не сбрасывает игрока на берег.
  - `TemporaryQAndPanelOpen_DoNotWritePersistentFacts`: нажатие `Q` на локальном якоре, вход в радиус и открытие/закрытие UI-панели без действия не добавляют записей в `solvedIds`/`collectedIds`.
  - `NewGame_ClearsAllV2FlagsAndPhotoState`: подтверждение новой игры полностью очищает прошлые `swingPhotoState`, `endingChoice` и `epilogueCompleted`.
  - Проверить прохождение `Review5PolishPlayModeTests` (`BaselineThreeZones_MenuToShoreHouseTowerAndEndingsWork`) без регрессий.

## Приёмка (Definition of Done)

- [ ] `Continue` не дублирует предметы, не возвращает поздний слот на берег и восстанавливает верный этап после крушения, сада, отлива и выбора.
- [x] `SaveSystem.Read` и `CheckpointSaveProbe` согласованы, корректно загружают сохранения без `ColdLighter` (начало пролога и эпилог Б), мигрируют старые v1 слоты и безопасно игнорируют битые файлы.
- [ ] Утренний ключ `Key_ShoreGate` сохраняется у Rye после открытия ворот и при переходе в `Zone_02_House` вплоть до передачи в эпилоге A/B.
- [x] Временная вспышка `Q`, вход в радиус и открытие UI не записываются как постоянные сюжетные факты; три варианта снимка (`Together` / `Late` / `Missed`) и память о банке (`memory.swing`) сохраняются независимо.
- [ ] Все EditMode и PlayMode тесты проходят (`0` ошибок в Console), реальные сохранения пользователя не затронуты, а применённые изменения проверены по [[09_Svet_v_okne#Как закрыть карточку|общим проверкам]].

## Результат проверки

**[[Два прохождения до титров — 2026-12-21|Прогон 21.12]] · `cf6afaf` + локальные изменения.** Сохранение прошло через ворота, калитку и маяк; обе ветки сохранили `shore.title_shown` и `garden.wicket`. Нужны точки восстановления внутри новых эпилогов, а не только сериализация отдельных действий.

**17.12.2026 · dev-1 · in-progress.** Независимая часть готова в Unity 6000.7.0f1. Код есть в `6a8581e`, изоляция теста пробуждения и уточнение проверки возврата добавлены локально поверх `eaed87b`. [[TASK-06_Q_Garden_Playtest|TASK-06]] закрыта. [[TASK-05_Story_Continuity|TASK-05]] остаётся в `review`, независимая читка не состоялась. Передача точек возврата авторам сцен и их проверка в новых эпизодах остаются открытыми.

| Дата | Вход и действия | Фактический результат |
| --- | --- | --- |
| 16.12.2026 | Изолированная копия до правок, полные EditMode и PlayMode | 64/64 и 96/104. В семи тестах TASK-07 и одном TASK-08 громкость фона сада была нулевой. В следующем полном прогоне эти восемь проверок прошли без изменений аудио. |
| 16.12.2026 | Первый полный прогон после внедрения схемы v2 | 97/97 и 109/110. Тест `RyeProof.Clips` загрузил слот с уже записанным спасением и пропустил пробуждение. На пустом слоте тест прошёл. Теперь для проверки анимации создаётся отдельный пустой слот, пропуск пробуждения проверяется на старом слоте. |
| 17.12.2026 | Повторная компиляция и полный прогон с сохранённым `shore.rescued` | **EditMode 97/97, PlayMode 110/110.** Все 39 тестов TASK-11 прошли (33 + 6), как и `Review5PolishPlayModeTests`, `ShoreInventoryPlayModeTests`, `BaselineThreeZones` и `RyeProof.Clips`. Пропусков нет, оба процесса завершились с кодом 0. |
| 17.12.2026 | Шесть сцен, два префаба, ассеты улик и заданий, изменённые скрипты | 35 файлов Unity, 11 773 документа YAML, все 248 GUID-ссылок разрешены. 43 пары файлов с `.meta` проверены, конфликтов GUID нет. |

Ошибок компиляции и исключений игрового кода в финальном прогоне нет. В логах до и после правок Unity Licensing сообщает, что не удалось обновить токен. Это не помешало тестам. В интерактивном Editor ещё нужно проверить Console при ручном прогоне.

### Изменения в Assets/_Game

- `Scripts/Core/GameStateManager.cs` и `Scripts/Core/SaveSystem.cs` хранят версию 2, этапы пролога, независимые факты, результат снимка и исход. Старый слот обновляется в памяти. Просмотр в меню ничего не перезаписывает. Запись идёт через `.tmp`.
- `Scripts/UI/CheckpointSaveProbe.cs` и загрузка используют одну проверку. Допускается пустой карман без зажигалки. Битый или завершённый слот не включает «Продолжить». Для завершённого прохождения сохраняется исход и остаётся подтверждение перезаписи при новой игре.
- `Scripts/Narrative/QuestManager.cs` сохраняет ключ рыбака при переходе в дом, отбрасывает неизвестный ID с предупреждением и не сбрасывает остальные улики. Ранний `417` не открывает выход без остальных шагов. После раннего `071` требуется разговор со смотрителем. Только завершение признания записывает `truth`.
- Добавлены `Tests/EditMode/Task21SaveStateEditModeTests.cs` и `Tests/PlayMode/Task21MemoryProgressPlayModeTests.cs` с парными `.meta`. В `Tests/PlayMode/Task20GardenPlaytestPlayModeTests.cs` сквозной тест проходит диалоги без ручной подстановки `truth`. В `Tests/PlayMode/RyeProof.cs` изменена только подготовка и очистка слота.
- Сцены, префабы, `SceneLoader.cs`, локализация и рабочий слот в рамках TASK-11 не менялись. В копии запускались `MainMenu`, `Zone_01_Shore`, `Zone_02_House`, `Zone_03_Tower`, `Sandbox_Test` и `Dev_GardenTrial`. Новые тесты пишут в системную временную папку, возвращают исходный путь и сверяют байты слота до и после.

### Что передать авторам сцен

- Спасение и вечерний обход сохраняются отдельно от выдачи ключа. Старый берег с прогрессом пропускает крушение. После ворот, в доме или у маяка миграция возвращает один `Key_ShoreGate`, если он ещё не передан. У калитки дома расходуется только `Key_TowerPath`.
- До `garden.wicket` точка возврата — вход в сад (`garden.cross`), после — улица. Старый слот на улице остаётся там. Временный Q, вход в радиус, просмотр улик, записки или панели кода не записывают сюжетный факт.
- На втором щелчке или при подтверждённом пропуске вызвать `RecordSwingPhoto` со значением `SwingPhotoStates.Together`, `Late` или `Missed`. До щелчка допустим повтор. После разговора о банке отдельно вызвать `Solve(StoryFactIds.SwingJar)`. Факт `station.ebb` не требует `station.ledger`.
- После `truth` доступен осмотр, включая поздний слот без повторного `071`. Только ручной осмотр записывает `ticket.inspected` и открывает оборот. Выбор A/B, передача ключа соответствующему персонажу и финальный титр — отдельные события. В текущем срезе сохранён старый `tower.choice`. Интерфейс билета и новые эпилоги в эту задачу не входят. Для будущих эпизодов проверены данные и события, физические точки появления и постановка требуют отдельных прогонов.

### Как повторить проверку

1. Через Unity Hub открыть в 6000.7.0f1 только тестовую копию `D:\MistEcho-QA21-1797452623957\stilstill`. Отчёты `baselineedit.xml`, `baselineplay.xml`, `fulledit.xml`, `fullplay.xml`, `ryefresh.xml`, `finaledit.xml`, `finalplay.xml` и логи лежат на уровень выше.
2. В **Window → General → Test Runner** запустить в EditMode `Task21SaveStateEditModeTests`, в PlayMode `Task21MemoryProgressPlayModeTests`, `Review5PolishPlayModeTests`, `ShoreInventoryPlayModeTests`, `BaselineThreeZones_MenuToShoreHouseTowerAndEndingsWork` и `RyeProof.Clips`. Для полного повторения выбрать **Run All** в каждой вкладке.
3. Для ручной проверки остановить Play. Скопировать тестовый слот в запасной файл и поместить приведённый ниже JSON в `%USERPROFILE%\AppData\LocalLow\DefaultCompany\MistIsolated211797452623957\save_slot_0.json`. Использовать только этот каталог копии.

```json
{"currentScene":"Zone_02_House","questStepId":"house.box","itemIds":["ColdLighter","BurnedLetter_Part1","Photo_Ashwick_Full"],"solvedIds":["Zone_02_House.witness"]}
```

4. Открыть `Assets/_Game/Scenes/MainMenu.unity` → Play → «Продолжить». Ожидается улица у дома. В инвентаре (`Tab` или `I`) должен быть один ключ рыбака. Открыть шкатулку на чердаке через `E`, ввести `417`, нажать Enter и дождаться выдачи малого ключа. Открыть калитку через `E`, проверить карман и пройти по тропе к маяку.
5. До беседы ввести `071` и подтвердить. Закончить разговор со смотрителем, взять вторую часть письма через `E`. Остановить Play во время признания и снова зайти через «Продолжить». Признание должно повториться. После последней реплики в `solvedIds` должен появиться `truth` без `ticket.inspected`. Передачу ключа в обеих ветках и сброс через «Новая игра» проверить в тестах `ConfirmedBranchAndHandoverSurviveContinue` и `NewGame_ClearsAllV2FlagsAndPhotoState`. После проверки остановить Play и вернуть резервную копию тестового слота.
6. После согласования с авторами эпизодов пройти вручную сохранение → выход в меню → «Продолжить» и респавн после спасения, в обходе, до и после калитки, после отлива без ведомости, после признания и в каждой подтверждённой ветке. Прервать выбор до подтверждения и убедиться, что ни одна ветка ещё не записана. Проверить позицию, цель, отсутствие повторной выдачи предметов и блокировку продолжения после итогового титра. Не закрывать этот пункт по одним тестам состояния.
