---
title: TASK-32 — Ночной вокзал и затопленный мол
summary: Ночной вокзал и затопленный мол
legacy_id: TASK-29
slice: ten-seconds
chapter: III · Один пассажир · вокзал
phase: Phase 8
sprint: 5
sequence: 32
status: in-progress
owner: me
ai_mode: ai-with-review
scene_lock: Zone_03_Tower
priority: 1
area: level
focus_q: true
depends_on:
- '[[TASK-11_Memory_Progress]]'
- '[[TASK-31_Departure_Puzzle]]'
source: '[[03 Один пассажир#Морской вокзал]]'
phase_doc: '[[09_Svet_v_okne]]'
tags:
- task
- svet-v-okne
- ten-seconds
- memory-q
aliases:
- TASK-29
- TASK-29_Maritime_Station
---

# TASK-32 — Ночной вокзал и затопленный мол

[[09_Svet_v_okne#III · Один пассажир · вокзал|III · Один пассажир · вокзал]] · [[03 Один пассажир#Морской вокзал|Текст и постановка]] · [[13_Story_State|Состояния]]

## Контекст и сюжетная цель

Эпизод открывает третью главу (**«III · Один пассажир»**) сразу после ночного выхода из дома Ansin и закрытия калитки в [[TASK-30_Ansin_House_And_Ashwick|TASK-30]]. Rye спускается к ночному морскому вокзалу Ashwick во время прилива. Касса заколочена фанерой, вода перекрыла низкую часть каменного мола к маяку, а таблица приливов на стене обещает проход только к **четырём утра**.

Сюжетная и пространственная цель задачи — собрать в сцене `Zone_03_Tower.unity` цельную, визуально читаемую в ночном тумане (в том числе при `270p` / `360p`) локацию морского вокзала и затопленного мола, не ломая существующий прямой вход к маяку и точку загрузки `Zone_03_Tower` для старых чекпоинтов. В рамках `TASK-32` готовятся геометрия, освещение, пропсы `AshwickProps`, эхо голоса за фанерой кассы, автомат для моментальных фото с двумя объявлениями, посадочные места под папки заказа № 28 (для [[TASK-31_Departure_Puzzle|TASK-31]]) и два состояния мола (прилив / отлив) для последующей склейки в [[TASK-33_Station_Integration|TASK-33]].

## Порядок работы и зависимости

- **Предусловие:** приёмка [[TASK-30_Ansin_House_And_Ashwick|TASK-30]] (выход из `Zone_02_House.unity` через `ZoneTransitionTrigger` -> `SceneLoader.Tower` передаёт в `GameStateManager` поплавок рыбака, адрес родителей и `EV_Farewell`).
- **Передача сцены (`[[10_Sequential_Roadmap#Передача сцен|порядок передачи]]`):** `dev-2` владеет записью `Zone_03_Tower.unity` на этапе `TASK-32`, затем передаёт сцену и якоря привязки в парную интеграцию [[TASK-33_Station_Integration|TASK-33]] (где `dev-1` подключает стенд кассы из [[TASK-31_Departure_Puzzle|TASK-31]]).
- **Следующая задача:** [[TASK-33_Station_Integration|TASK-33]].

## Границы правок (разрешённые и запрещённые файлы)

- **Разрешено изменять / создавать:**
  - `Assets/_Game/Scenes/Zone_03_Tower.unity` (участок прибытия с `Zone_02_House`, зона вокзала и затопленного мола, контроллер переключения состояния мола; существующий путь/спавн у маяка не удалять).
  - Новые префабы вокзала и окружения в `Assets/_Game/Prefabs/Environment/` или `Assets/_Game/Prefabs/Props/` (например, `PF_StationHall.prefab`, `PF_PhotoBooth.prefab`, `PF_TideTable.prefab`).
  - Новые/обновлённые ScriptableObjects в `Assets/_Game/ScriptableObjects/Dialogue/` (`DLG_Station_TicketEcho.asset`, `Note_PhotoBooth.asset`, `Note_TideTable.asset`) и `Assets/_Game/ScriptableObjects/Quests/` (новые `QuestStepSO` для участка вокзала по схеме [[TASK-11_Memory_Progress|TASK-11]]).
  - Локальные скрипты состояния мола/эха кассы (например, `Assets/_Game/Scripts/Puzzles/StationTideController.cs`, `Assets/_Game/Scripts/Puzzles/StationTicketEchoTrigger.cs`) и связанные записи в `LocalizationStrings.asset` / `LocalizationTools.cs`.
  - Автотесты в `Assets/_Game/Tests/EditMode/` и `Assets/_Game/Tests/PlayMode/`.
- **Запрещено трогать без отдельного согласования:**
  - `Zone_01_Shore.unity`, `Zone_02_House.unity`, `Sandbox_Test.unity`, `MainMenu.unity`, `Bootstrap.unity`.
  - `Player.prefab`, `PF_NarrativeHUD.prefab`, `EvidenceInspectStage.cs`, `CipherBoxPuzzle.cs` (в зоне `TASK-31`), верх и подвал маяка (`TASK-34` / `TASK-35`).
  - Исходные материалы в `Assets/_Game/Art/Materials/AshwickProps/` (соблюдать правило Art Bible `Smoothness` в диапазоне `0.05–0.20`, контролируемое `Task06AssetPackEditModeTests`).

## Постановка сцены для ИИ-агента

- **Сцена, точка входа и пространство (`Zone_03_Tower.unity` — Ночной морской вокзал и затопленный мол):**
  - Точка прибытия из Ashwick (`StationEntrySpawn`, безопасный респавн `OutOfBoundsRespawn` на воде!).
  - Зал ночного вокзала (`~14 × 10 м`): фанерная вставка в существующую кассу `SM_HarbourTicketWindow` (**служебная дверь кассы заклинена изнутри — добровольная дверь `Q`**, впустившая внутрь с выходом по внутренней щеколде, внутри монтируется `PF_StationLedgerStand` из `TASK-31`), доска приливов/отливов (`Note_TideTable`), старая фотобудка (`Note_PhotoBooth`), настенные часы вокзала (`03:10`), скамья ожидания (точка для `TASK-33`), выход к **затопленному каменному молу** (до отлива волны бьются о нижние тумбы, проход к маяку физически перекрыт водой).
- **Камера, перспектива и свет (`Palette.cs`):**
  - **3-е лицо**; глубокая портовая ночь (`ShadowCool #1B1F24`, сырой туман `FogMist #7E878E`), тусклая жёлтая лампа у расписания (`AccentWarm #E89B4C`), холодный бирюзовый блик `AccentMemory #78B7B2` на заклиненной служебной двери кассы, вдали за водой — вращающийся луч маяка (ритм 8 с).
- **Готовые ассеты в `stilstill` и 3D-эскизы:** `StationTicketEcho.cs`, `PF_StationLedgerStand.prefab`, `PF_LighthouseTower.prefab`, `DLG_29_TicketEcho.asset`, `OutOfBoundsRespawn.cs`; эскизы `ArtSource/TASK-56/Series-02/T56-S02-Marine-Terminal.blend`, `T56-S02-Booth.blend`, `T56-S02-Causeway-Low.blend`.
- **Партитура битов (Beat-by-Beat):**

| Бит | Ввод игрока | Визуал, коллайдеры и мир | Звук + субтитр без звука | Состояние |
| --- | --- | --- | --- | --- |
| 1 | Подойти к заколоченной фанерой кассе | Запускается **эхо у кассы** (`DLG_29_TicketEcho`, 5 строк RU/EN) → после последней фразы на полку падает карандаш | Глухой стук карандаша о дерево + субтитр | `station.ticket_echo` (строго после конца фразы, не повторяется!) |
| 2 | `(Опционально)` **нажать `Q`** у служебной двери кассы → шагнуть внутрь | Дверь прошлого открывается на 6–8 с; после угасания Rye внутри кассы (изнутри выпускает щеколда!); доступ к ведомости №28 (`TASK-31`) | Скрип двери, шум прибоя | `station.ledger` (можно полностью пропустить!) |
| 3 | Осмотр доски отливов / фотобудки / попытка выйти на мол | На доске — время отлива после `04:00`, на часах `03:10`; вода перекрывает мол (коллайдер + брызги волн) | Шум волн о каменные тумбы + субтитр «Прилив, мол скрыт под водой» | `station.mole.flooded` → передача в `TASK-33` |

- **Анти-софтлок и Done Gate для ИИ:** Внутри кассы невозможно запереться (внутренняя щеколда + повторный `Q`); пропуск кассы не блокирует переход к скамье `TASK-33`; `OutOfBoundsRespawn` на молу работает чисто; `Continue` не повторяет эхо карандаша.

## Техническая спецификация для ИИ-агента

### Архитектура, скрипты и существующие ассеты

1. **Существующие ассеты `AshwickProps` и окружения (`Assets/_Game/Art/Models/Props/AshwickProps/`):**
   - `SM_HarbourTicketWindow.fbx` — закрытая билетная касса вокзала; дополнить заглушкой из фанеры вместо стекла и отверстием ровно под проходящую руку (допускается локальный суб-меш фанеры в материале `M_OrchardTimber` / `M_TimberDark`).
   - `SM_WaitingBench.fbx` — скамья ожидания у заиндевевшего/дождевого окна (визуальный акцент с тёплым боковым светом из окна, якорь для сцены ожидания отлива в `TASK-33`).
   - `SM_QuayClock.fbx` — настенные вокзальные часы в зоне прямой видимости со скамьи; выделить отдельный `Transform` минутной/часовой стрелок (`ClockHourHand`, `ClockMinuteHand`), чтобы `TASK-33` мог перевести время до 4:00 (например `02:15` / `03:10`) на время после 4:00 (`04:08`).
   - `SM_DepartureSlats.fbx` — табло отправлений на стене вокзала (поддерживает причал `07`, рейсы `«Волна»`, `«Якорь»`, `«Чайка»`, `«Ракушка»`).
   - `SM_ShipwrightDesk.fbx` / `SM_FerryCase.fbx` — стойка/стол у освещённого окна под папки рейсов (`TASK-31`).
   - `SM_TideLamp.fbx`, `SM_LifeRing.fbx`, `SM_MooringBitts.fbx`, `SM_Landing.fbx`, `SM_PierSpan.fbx`, `SM_PileLine.fbx` — элементы причального настила и затопленного мола, ведущего в сторону `PF_LighthouseTower.prefab` (`Woodland_Zone_03_Tower.prefab`).
2. **Маршрут входа из `Zone_02_House` и совместимость со старой точкой маяка:**
   - При переходе из `Zone_02_House` через `ZoneTransitionTrigger` (`targetScene = SceneLoader.Tower`) игрок спавнится на входе в береговой вокзал (`StationEntrySpawn`), откуда по прямой оси взгляда одновременно читаются: фанерное окно кассы (`SM_HarbourTicketWindow`), тёплое окно со скамьёй (`SM_WaitingBench`), табло/часы (`SM_QuayClock`) и уходящий в воду мол.
   - Прежняя точка спавна/чекпоинта у маяка (`LighthouseSpawn` / `QuestManager.spawn`) и прежние взаимодействия маяка (`PF_Keeper`, `CipherBoxPuzzle`) сохраняются в сцене без удаления, чтобы старые слоты сохранения (или прямая загрузка `Zone_03_Tower` в состоянии после отлива) работали без падения.
3. **Эхо за фанерой кассы (`StationTicketEchoTrigger` — новый лёгкий компонент + `DialogueSequenceSO`):**
   - На полу перед `SM_HarbourTicketWindow` размещается полукруглый вытертый след от тысяч ботинок (`FloorShoePrintSemiCircle`), а сбоку — служебная дверь кассы, заколоченная и заклиненная изнутри. Для желающих осмотреть папки заказа № 28 (`TASK-31`) у двери кассы стоит локальный `MemoryAnchor` + `MemoryPastLayer`: нажатие **`Q`** на несколько секунд открывает дверь прошлого, пуская Rye внутрь кассы (после угасания `Q` игрок остаётся внутри, а обратно в зал его выпускает внутренняя щеколда — без риска запереться). Проход в кассу остаётся добровольным: можно сразу идти к скамье у окна.
   - Когда игрок встаёт в центр полукруга (`BoxCollider`/`SphereCollider` trigger) или взаимодействует с окном кассы (`IInteractable`), один раз (по факту `station.ticket_echo` в `GameStateManager.solvedIds`, без спама при повторном проходе) запускается короткая голосовая сцена (`DLG_Station_TicketEcho.asset` через `DialogueManager` или пространственные `AudioSource` + `DialogueManager.ShowTransientSubtitle`):
     - Женский голос из-за фанеры и ответ (4 короткие реплики о билете в один конец);
     - После последней реплики — резкий обрыв речи и отчётливый звук падения карандаша по ту сторону фанеры (`PencilDropAudioSource` с `spatialBlend = 1f`, задержка `~0.25s`, микшер `AudioBank.sfx`).
   - Важно: сцена не должна жёстко блокировать камеру игрока надолго или конфликтовать с `UIOverlayGate` (если используется неблокирующий `DialogueSequenceSO` с `lockPlayerMovement = false`, либо короткий авто-диалог с чистым возвратом).
4. **Автомат моментальных фотографий (`PF_PhotoBooth`):**
   - Устанавливается в зале ожидания напротив/рядом со скамьёй. На шторке булавкой приколот листок (`ReadableNoteInteractable` + `Note_PhotoBooth.asset`), открывающийся в `NoteReaderUI` (проверить `UIOverlayGate` и `Close`).
   - Содержит оба текста на одном листке: объявление Ansin с буквой **`А.`** и ответное раздражённое примечание другим почерком.
5. **Зона мола и два состояния (`StationTideController` — новый компонент):**
   - `floodedRoot` (активен при входе в вокзал): водная гладь перекрывает низкую часть каменного мола; невидимый мягкий барьер перед глубокой водой + короткая всплывающая подсказка/субтитр (`station.mole.flooded`: *«Вода перекрыла мол. Проход откроется в четыре утра»*) и локальный маркер/безопасный откат (`OutOfBoundsRespawn` / `safeDryPoint`), исключающий застревание в воде.
   - `drainedRoot` (включается в `TASK-33` после ожидания на скамье или при загрузке сохранения с флагом отлива): вода уходит с камней, открываются мокрые камни мола и `Collider` прохода к `PF_LighthouseTower`, проход свободен.
   - На стене вокзала рядом с выходом на мол — таблица приливов (`ReadableNoteInteractable` + `Note_TideTable.asset`), явно указывающая открытие прохода в **04:00**.
6. **Точки привязки для `TASK-31` и `TASK-33`:**
   - Оставить в иерархии `Zone_03_Tower` подписанные узлы-контейнеры: `Station/LedgerMountPoint` (освещённое окно + `SM_ShipwrightDesk`), `Station/WaitingBenchPoint` (`SM_WaitingBench` + `SM_QuayClock`), `Station/TideMoleController` (`StationTideController`), `Tower/LighthouseCheckpointSpawn`.

### Состояния, флаги и сохранения

- **`station.ticket_echo` (`solvedIds`):** одноразово фиксирует проигрывание голоса за фанерой и падения карандаша. При загрузке сохранения после этого момента диалог у кассы не повторяется автоматически, но осмотр окружения остаётся доступен.
- **`station.tide_drained` (`solvedIds`, используется совместно с `TASK-33`):** если флаг отсутствует (первое прибытие из `Zone_02_House`), `StationTideController` стартует в состоянии `Flooded`; если флаг установлен (после отлива или при входе по старому слоту маяка без флагов вокзала, согласованному с `TASK-11`), мол сразу в состоянии `Drained`.
- **Обратная совместимость со старыми тестами и сохранениями:** `QuestManager.Begin(previous)` при прямом запуске `Zone_03_Tower.unity` с шагом уровня маяка (`tower.talk` / `tower.box` / `tower.choice`) должен спавнить/переводить игрока на точку маяка или держать мол открытым, чтобы существующие PlayMode-проверки `Zone_03_Tower` (включая `Review5PolishPlayModeTests` и `EndingManager`) не упирались в затопленный мол.

### Локализация (RU / EN) и контент

Все новые строки регистрируются в `LocalizationTools.cs` / `LocalizationStrings.asset` на RU и EN (с поддержкой смены языка на лету через `LocalizedTMPText` / `LocalizationService`):

| Ключ | RU | EN | Ассет / Место |
| --- | --- | --- | --- |
| `story.Station.ticket.0` | В один конец? | One way? | `DLG_Station_TicketEcho.asset` (женский голос) |
| `story.Station.ticket.1` | Да. | Yes. | `DLG_Station_TicketEcho.asset` (голос из памяти / Rye) |
| `story.Station.ticket.2` | Обратно дороже будет, если отдельно брать. | It’ll cost more coming back if you buy it separately. | `DLG_Station_TicketEcho.asset` (женский голос) |
| `story.Station.ticket.3` | Я знаю. | I know. | `DLG_Station_TicketEcho.asset` |
| `sfx.Station.pencil_drop` | [За фанерой падает карандаш] | [A pencil drops behind the plywood] | `StationTicketEchoTrigger` (субтитр для глухого режима) |
| `note.photobooth.title` | Записка на шторке автомата | Note pinned to the booth curtain | `Note_PhotoBooth.asset` |
| `note.photobooth.body` | «Временно испорчен. Портреты делаю через дорогу от колодца. А.»\n\n(Ниже, другим почерком:)\n«Исправен. Прекратите клеить сюда ваши объявления». | "Temporarily out of order. Taking portraits across the road from the well. A."\n\n(Below, in different handwriting:)\n"Working fine. Stop pinning your flyers here." | `Note_PhotoBooth.asset` (`NoteReaderUI`) |
| `note.tidetable.title` | Таблица приливов | Tide Table | `Note_TideTable.asset` |
| `note.tidetable.body` | Ночной прилив перекрывает низкий мол.\nПолный отлив и проход к маяку: 04:00. | Night high tide covers the low mole.\nLow water — passage to the lighthouse opens at 04:00. | `Note_TideTable.asset` (`NoteReaderUI`) |
| `station.mole.flooded` | Вода перекрыла проход. Отлив будет в четыре утра. | Water covers the causeway. Low tide is at four in the morning. | Субтитр у кромки воды / барьер мола |

*(Не добавлять сюда имена покупателей, номер заказа, текст про сдачу или намёки на билет с открытой датой — они принадлежат [[TASK-31_Departure_Puzzle|TASK-31]] и [[TASK-37_Return_Ticket|TASK-37]].)*

### Ограничения, краевые случаи и что не сломать

- **Никакой блокировки игрока в воде:** при подходе к затопленному молу коллайдер и `OutOfBoundsRespawn` мягко останавливают игрока на сухих камнях или возвращают на `safeDryPoint` с `Physics.SyncTransforms()` и `ThirdPersonMover.ResetVelocity()`.
- **Видимость без звука и в `270p`/`360p`:** падение карандаша дублируется короткой нейтральной текстовой ремаркой `[За фанерой падает карандаш]`, а контур кассы, светлое окно у скамьи и кромка воды на молу должны чётко разделяться по тону и яркости (`ShadowCool` / `AccentWarm` / `GlassMist`) при включённом `PixelationRendererFeature`.
- **Материалы `AshwickProps`:** при размещении `SM_HarbourTicketWindow`, `SM_WaitingBench`, `SM_QuayClock`, `SM_DepartureSlats`, `SM_TideLamp`, `SM_LifeRing`, `SM_MooringBitts`, `SM_Landing`, `SM_PierSpan`, `SM_PileLine` не менять ассеты материалов на `Smoothness` вне `0.05–0.20`.
- **Сцена `Zone_03_Tower.unity`:** не оставлять временных тестовых объектов, дублей `EventSystem`, `AudioListener` или второго `Player.prefab`.

## Что сделать (подробный чек-лист)

- [ ] **Маршрут входа и композиция зала вокзала:** настроить точку прибытия из `Zone_02_House` (`StationEntrySpawn`) так, чтобы с первого кадра читались закрытая касса, свет окна со скамьёй, автомат для фото и затопленный мол; сохранить прежнюю точку загрузки у маяка (`LighthouseSpawn`) для прямой загрузки поздних шагов.
- [ ] **Закрытая касса и голос за фанерой:** установить `SM_HarbourTicketWindow.fbx` с фанерной заглушкой, отверстием под руку и полукруглым следом от ботинок на полу перед окошком; подключить `StationTicketEchoTrigger` + `DLG_Station_TicketEcho.asset` (диалог об одном конце, обрыв голоса, пространственный звук падения карандаша + текстовая ремарка, одноразовый флаг `station.ticket_echo`).
- [ ] **Место под папки, свет окна, скамья и часы:** установить `SM_ShipwrightDesk.fbx` / `SM_FerryCase.fbx` под свет окна (`LedgerMountPoint` для `TASK-31`), `SM_WaitingBench.fbx` у окна, `SM_DepartureSlats.fbx` и `SM_QuayClock.fbx` (с отдельными объектами стрелок, показывающими время до 4:00).
- [ ] **Фотоавтомат с двумя объявлениями:** разместить объект автомата моментальных фотографий в зале ожидания с `ReadableNoteInteractable` -> `Note_PhotoBooth.asset` (текст про портреты у колодца от `А.` и ответную записку «Исправен...»).
- [ ] **Затопленный мол и таблица приливов:** собрать путь мола из `SM_Landing`, `SM_PierSpan`, `SM_PileLine`, `SM_MooringBitts`, `SM_LifeRing`, `SM_TideLamp`; разместить `Note_TideTable.asset` («проход откроется в четыре утра»); реализовать `StationTideController` с двумя состояниями (`Flooded` / `Drained`), безопасным барьером у воды и точкой возврата `safeDryPoint`.
- [ ] **Передача привязок для `TASK-33`:** оформить в сцене/документе привязки `LedgerMountPoint`, `WaitingBenchPoint`, `QuayClock` и `StationTideController`, добавить RU/EN ключи и убедиться в отсутствии ошибок Console и недостающих `.meta`.

## Автотесты и верификация

- **EditMode-проверки:**
  - `LocalizationEditModeTests` / расширение проверки ключей: все новые ключи (`story.Station.ticket.*`, `note.photobooth.*`, `note.tidetable.*`, `station.mole.flooded`) заполнены на `ru` и `en`.
  - `Task06AssetPackEditModeTests`: ноль нарушений по `AshwickProps` и материалам.
- **PlayMode-проверки (`Task29StationPlayModeTests` — новый тест-файл или расширение сценарного набора):**
  - Загрузка `Zone_03_Tower` со стороны вокзала -> вход в полукруг перед `SM_HarbourTicketWindow` -> проигрывание эха один раз и запись `station.ticket_echo`; повторный вход в триггер диалог не перезапускает.
  - Взаимодействие с фотоавтоматом и таблицей приливов открывает `NoteReaderUI` и корректно возвращает камеру/ввод после `Esc`/`E`.
  - Подход к затопленному молу в состоянии `Flooded` не даёт пройти к маяку и не запирает игрока в коллайдере/воде; при переключении `StationTideController` в `Drained` проход к `PF_LighthouseTower` открывается; загрузка старой точки у маяка остаётся рабочей.
- **Визуальная и аудио-проверка:** ручной осмотр в Game View при `270p` и `360p` (силуэт кассы, полукруг на полу, свет у скамьи, стрелки `SM_QuayClock`, кромка воды на молу) + прогон без звука (читаемость субтитров эха и ремарки карандаша).

## Приёмка (Definition of Done)

- [ ] Из входа видны касса и ожидание. Вода не запирает игрока, прежняя точка загрузки у маяка доступна.
- [ ] Голос за фанерой и падение карандаша срабатывают однократно и понятно без звука; записки фотоавтомата и таблицы приливов читаются на RU и EN.
- [ ] Привязки `LedgerMountPoint`, `WaitingBenchPoint`, `QuayClock` и `StationTideController` проверены и переданы в [[TASK-33_Station_Integration|TASK-33]].
- [ ] Выполнены применимые [[09_Svet_v_okne#Как закрыть карточку|общие проверки]]. Результат записан ниже.

## Результат проверки

**[[Два прохождения до титров — 2026-12-21|Прогон 21.12]] · `cf6afaf` + локальные изменения.** У кассы есть отдельная логика `StationTicketEcho`. После загрузки башни активна цель `tower.talk`; интеграция зала, кассы и затопленного мола не подтверждена.

| Дата и ревизия | Вход и действия | Фактический результат | Что осталось и кому передано |
| --- | --- | --- | --- |
| — | — | — | — |
| 17.12.2026 · b0729f2 + локальные · B | Только Base, не игровая сцена; [[Фазы 7–9 — передача 2026-12-17 B]] | Эхо у кассы из 5 строк RU/EN опускает карандаш и отмечает факт только после фразы. Повторная привязка не повторяет эхо. | Нет StationEntrySpawn, игрового вокзала, безопасного респавна и маршрута от House. |
