---
title: "TASK-21 — Сохранения, предметы и три варианта снимка"
tags: [task, svet-v-okne, ten-seconds, memory-q]
status: in-progress
owner: dev-1
phase: Phase 6
area: core
priority: 1
phase_doc: "[[09_Svet_v_okne]]"
summary: "Сохранения, предметы и три варианта снимка"
sprint: 2
sequence: 6
chapter: "Пролог · Чужой огонь"
source: "[[07 После чтения — разбор и постановка#Что именно здесь придумано]]"
focus_q: true
depends_on: ["[[TASK-18_Story_Continuity]]", "[[TASK-20_Q_Garden_Playtest]]"]
---

# TASK-21 — Сохранения, предметы и три варианта снимка

[[09_Svet_v_okne#Пролог · Чужой огонь|Пролог · Чужой огонь]] · [[07 После чтения — разбор и постановка#Что именно здесь придумано|Текст и постановка]] · [[13_Story_State|Состояния]] · [[Svet_v_okne_Story|Хронология]]

## Контекст и сюжетная цель

Пролог и пять глав маршрута «Десять секунд» вводят этапы вечернего обхода на берегу, утренний ключ рыбака с сохранением до самого эпилога, адрес родителей из семейного фото, три состояния детского снимка у качелей (вместе / опоздал / пропущено) + отдельную память о стеклянной банке, поэтапное признание на маяке (`truth`) и осмотр обратного билета с выбором развязки A или B.

Текущая реализация сохранений (`SaveSystem.cs` + `GameStateManager.cs` + `QuestManager.cs` + `CheckpointSaveProbe.cs`) рассчитана на старый 3-зонный срез (`TASK-11`):
1. `SaveSystem.Read(string scene)` жёстко требует `state.itemIds.Contains("ColdLighter")`, хотя в новом прологе зажигалка лежит на полке в хижине до вечернего обхода (`TASK-40`), а в эпилоге Б бумаги сжигаются (`TASK-51`).
2. `CheckpointSaveProbe.TryReadValidCheckpoint(...)` не проверяет те же инварианты, что `SaveSystem.Read(...)`, из-за чего кнопка «Продолжить» в `MainMenuUI` может включиться, а сцена всё равно сбросится в начало.
3. `QuestManager.Begin(...)` при переходе `Zone_01_Shore` → `Zone_02_House` принудительно удаляет `Key_ShoreGate` из инвентаря (`pocket.RemoveItem(...)`), тогда как по новому сценарию ключ с зелёным поплавком остаётся у Rye до передачи смотрителю (А) или рыбаку (Б).
4. Отсутствуют поля и миграция для трёх вариантов детского снимка, отдельного факта `memory.swing` (банка), стадий пролога/вокзала/эпилога и старых слотов сохранения.

Цель `TASK-21` — сделать единую, обратно совместимую схему состояния `GameStateManager` и `SaveSystem` для всех эпизодов `Phase 6–9`, не ломая существующие сцены и тесты до переключения контента.

## Порядок работы и зависимости

- **Входящие зависимости:** выполнять после приёмки [[TASK-18_Story_Continuity|TASK-18]] ([[Svet_v_okne_Story#Сверка по сценам|хронология и условия раскрытия билета]]) и [[TASK-20_Q_Garden_Playtest|TASK-20]] (подтверждённая граница локальных `Q`-якорей и `MemoryPastLayer`).
- **Передача дальше:** после завершения схемы и миграции передать готовые контракты состояния в [[TASK-38_Shipwreck|TASK-38]] (старт пролога в `Zone_01_Shore`) и [[TASK-24_Swing_Echo|TASK-24]] (автоспуск и три варианта снимка у качелей).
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
  - Если `epilogueCompleted == true`, `CheckpointSaveProbe` должен либо помечать точку как завершённое прохождение (чтобы `Continue` открывал экран выбора/титров или безопасно возвращал к точке перед выбором, а не запускал заново сцену эпилога в хижине), либо очищать/финализировать слот по согласованию с `EndingManager` (`TASK-33`/`TASK-50`/`TASK-51`). Обязательное правило из `13_Story_State.md`: **не запускать заново игру из хижины эпилога** при `Continue` после финального титра.
- **Правило «однократной записи по действию» (идемпотентность):**
  - Запрещено записывать в `solvedIds` / `collectedIds` / новые поля:
    - временную вспышку `Q` (`MemoryFlashController.TriggerFlash` на локальных якорях);
    - простой вход в триггер радиуса `MemoryAnchor` (кроме явного разового сюжетного триггера `triggerOnceOnEntry`, если он прямо помечен как сюжетный шаг);
    - открытие панели (`EvidenceViewerUI`, `CipherBoxUI`, `NoteReaderUI`) до совершения действия внутри неё (например, `ticket.inspected` пишется только после открытия конверта/переворота билета, `swingPhotoState` — только в момент щелчка затвора на 2-м дубле, а не при входе к качелям).
  - Повторный осмотр качелей или фотографии после фиксации результата НЕ перезаписывает `swingPhotoState`.
- **Логика утреннего ключа (`Key_ShoreGate`) и малого ключа (`Key_TowerPath`):**
  - Ключ рыбака (`EV_Key_ShoreGate`, ID `Key_ShoreGate`) выдаётся ровно один раз утром (`shore.morning_key_given`).
  - После открытия ворот на холме (`shore.gate_opened` / `Zone_01_Shore.gate`) **НЕ удалять** `Key_ShoreGate` из `EvidenceInventory` ни в `KeyLockInteractable` (`consumeKeyOnUnlock = false`), ни при переходе `Zone_01_Shore` → `Zone_02_House` в `QuestManager.Begin`. Ключ остаётся в кармане до передачи смотрителю в концовке A (`TASK-50`) или возврата рыбаку у двери в концовке B (`TASK-51`).
  - Малый ключ от калитки дома (`EV_Key_TowerPath`) при выходе из Ashwick (`TASK-28`) расходуется / остаётся в калитке и не трогает поплавок рыбака.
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

- Новых пользовательских текстов `TASK-21` не добавляет (при необходимости отладочных или предупреждающих сообщений использовать существующие ключи локализации; для будущего состояния «ключ всё ещё в кармане» описать ключ в `EV_Key_ShoreGate` в рамках `TASK-43`).
- Важное правило для локализации состояния снимка у качелей и оборота билета: `GameStateManager` хранит **машинно-независимые ID** (`"Together"`, `"Late"`, `"Missed"`, `"EndingA"`, `"EndingB"`), а не локализованные строки RU/EN, чтобы смена языка в `SettingsMenuUI` не ломала сохранения.

### Ограничения, краевые случаи и что не сломать

- **Не ломать существующие тесты до миграции сцен:** `Review5PolishPlayModeTests` (`BaselineThreeZones_MenuToShoreHouseTowerAndEndingsWork`) и `ShoreInventoryPlayModeTests` проверяют текущую работу `QuestManager` и `EvidenceInventory` в текущих `Zone_01_Shore` / `Zone_02_House` / `Zone_03_Tower`. При изменении `QuestManager.Begin` (например, сохранении `Key_ShoreGate` при переходе в `Zone_02_House`) проверить совместимость с `steps` и убедиться, что `Review5PolishPlayModeTests` остаётся зелёным.
- **Ранние коды и нелинейный порядок:** сохранение и вычисление `ActiveStep` в `QuestManager` должно опираться на набор фактических флагов в `solvedIds` / `collectedIds`, чтобы ввод кода `417` или `071` заранее, перестановка подвала и чердака или разговор с соседкой после подбора фото не пропускали обязательные сцены (см. правило в `13_Story_State.md`).
- **Повреждённый JSON / пустой файл / прерывание записи:** `SaveSystem.Write` пишет во временный `.tmp`, `SaveSystem.Read` и `CheckpointSaveProbe` перехватывают исключения чтения и JSON-парсинга и возвращают `null`/`false` без необработанных исключений.
- **Респавн (`OutOfBoundsRespawn` / падение `y < -6`):** респавн НЕ должен откатывать уже записанные факты или выдавать повторные предметы; `New Game` (через `CheckpointSaveProbe.TryDeleteCheckpoint` / `MainMenuUI`) должен полностью очищать старые флаги, `swingPhotoState`, `swingJarMemory`, `endingChoice` и `epilogueCompleted`.

## Что сделать (подробный чек-лист)

- [ ] Расширить `GameStateManager.cs`: добавить `schemaVersion` (актуальная `2`), `prologueStage`, `swingPhotoState` (`Together` / `Late` / `Missed`), `swingJarMemory`, `endingChoice`, `epilogueCompleted` и статический реестр идентификаторов фактов для пролога (этап обхода, камбала, сон, утренний ключ), поля/садов (`memory.swing`), дома (адрес, подвал, чердак, шкатулка `417`), вокзала (ведомость, отлив), маяка (`071`, четверг, `truth`, осмотр билета) и эпилогов A/B.
- [ ] Реализовать миграцию старых сохранений (`MigrateLegacyState`) в `GameStateManager` / `SaveSystem`: восстановление `Key_ShoreGate` для слотов после ворот или в `Zone_02_House` без повторного вечернего обхода, выставление `swingPhotoState = Missed` по умолчанию, безопасная обработка поздних слотов `Zone_03_Tower` с `truth` без билета и с завершённым исходом.
- [ ] Обновить `SaveSystem.Read(string scene)`: убрать жёсткую проверку `state.itemIds.Contains("ColdLighter")`, валидировать структуру JSON и вызывать миграцию при `schemaVersion < 2`.
- [ ] Обновить `CheckpointSaveProbe.TryReadValidCheckpoint`: синхронизировать критерии валидности с `SaveSystem.Read`, учитывать `epilogueCompleted` (не перезапускать игру из хижины эпилога при `Continue`).
- [ ] Обновить `QuestManager.cs`: убрать удаление `Key_ShoreGate` при переходе `Zone_01_Shore` → `Zone_02_House`, чтобы утренний ключ оставался у Rye вплоть до эпилога; гарантировать, что `solvedIds`/`collectedIds` пополняются ровно один раз по фактическому действию и никогда от временной вспышки `Q`, входа в радиус или простого открытия панели; разделить `truth` и осмотр билета; не позволять раннему вводу кода пропускать сюжетные сцены.
- [ ] Согласовать с авторами сцен и зафиксировать в коде/комментариях правила возврата при `Continue` и респавне для каждой ключевой точки из [[13_Story_State]]: после крушения, в обходе, в саду, после отлива, после признания и после выбора A/B.
- [ ] Добавить EditMode и PlayMode тесты (на изолированных копиях JSON-слотов во временных файлах, с backup/restore реального `save_slot_0.json`) на старые слоты каждой зоны, повреждённый JSON, респавн, ранние коды, три состояния `swingPhotoState` + `swingJarMemory` и `New Game`.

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
- [ ] `SaveSystem.Read` и `CheckpointSaveProbe` согласованы, корректно загружают сохранения без `ColdLighter` (начало пролога и эпилог Б), мигрируют старые v1 слоты и безопасно игнорируют битые файлы.
- [ ] Утренний ключ `Key_ShoreGate` сохраняется у Rye после открытия ворот и при переходе в `Zone_02_House` вплоть до передачи в эпилоге A/B.
- [ ] Временная вспышка `Q`, вход в радиус и открытие UI не записываются как постоянные сюжетные факты; три варианта снимка (`Together` / `Late` / `Missed`) и память о банке (`memory.swing`) сохраняются независимо.
- [ ] Все EditMode и PlayMode тесты проходят (`0` ошибок в Console), реальные сохранения пользователя не затронуты, а применённые изменения проверены по [[09_Svet_v_okne#Как закрыть карточку|общим проверкам]].

## Результат проверки

| Дата и ревизия | Вход и действия | Фактический результат | Что осталось и кому передано |
| --- | --- | --- | --- |
| 16.12.2026 · пауза по просьбе автора, локальные правки поверх `c0bf36f` | В изолированной копии Unity 6000.7.0f1 до изменения кода запущены полные EditMode и PlayMode. | До правок прошли 64/64 EditMode и 96/104 PlayMode. Семь ошибок TASK-54 и одна TASK-55 связаны с нулевой громкостью фонового звука сада. После правок компиляция и тесты ещё не запускались. | Dev 1 · продолжить с QuestManager и тестов TASK-21. TASK-20 закрыта. TASK-18 в review, остаётся независимая читка. |

**Точка остановки · 23:30.** На диске сохранён черновик схемы v2, миграции и общей проверки слота для меню и загрузки в `Scripts/Core/GameStateManager.cs`, `Scripts/Core/SaveSystem.cs` и `Scripts/UI/CheckpointSaveProbe.cs` относительно `Assets/_Game/`. Сцены, префабы и реальный слот в рамках TASK-21 не менялись. Исходные отчёты лежат в `D:\MistEcho-QA21-1797452623957` (`baselineedit.xml`, `baselineplay.xml`).

В `QuestManager` ещё действует старое списание ключа при переходе в дом. Осталось проверить импорт неизвестных ID, ранние коды, завершение признания через событие диалога, независимый осмотр билета и точки возврата. Затем добавить тесты TASK-21 и повторить проверки на изолированной копии. До проверки не использовать рабочий слот для прогона.
