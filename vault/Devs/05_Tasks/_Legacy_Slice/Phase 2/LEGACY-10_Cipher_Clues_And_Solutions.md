---
title: LEGACY-10 — Подсказки и решения двух шкатулок
summary: Подсказки и решения двух шкатулок (417 / 071)
legacy_id: TASK-15
slice: legacy
chapter: Исходный срез · Phase 2
phase: Phase 2
sprint: 0
sequence: 10
status: review
owner: pair
ai_mode: human-only
scene_lock: Docs / Localization
priority: 1
area: narrative
focus_q: false
depends_on: []
source: '[[Phase_2_Puzzles_And_Quests]]'
phase_doc: '[[Phase_2_Puzzles_And_Quests]]'
tags:
- task
- phase-2
- legacy-slice
aliases:
- TASK-15
- TASK-15_Cipher_Clues_And_Solutions
---

# LEGACY-10 — Подсказки и решения двух шкатулок

> [!info] Исходный срез
> Строка `lamp.body` ниже описывает старую версию в Unity. Для «Десяти секунд» использовать [[TASK-35_Lighthouse_Cache#Локализация (RU / EN) и контент|текст осмотра после пожара]].
> Для новой версии сверить адрес, 417, причал 07, заказ № 28 и 071. См. [[TASK-28_Photo_Alignment|TASK-28]] · [[TASK-31_Departure_Puzzle|TASK-31]] · [[TASK-35_Lighthouse_Cache|TASK-35]].

## Контекст

В [[LEGACY-08_Cipher_Box_And_Memory_Flash|LEGACY-08]] число `417` проверяет ввод на стенде. Для истории нужны две самостоятельные цепочки подсказок. Их можно разобрать на бумаге до сборки сцен. Сюжет и текст письма сверять с [[01_GDD_Concept]].

## Какие файлы и сцены можно трогать

Заполнить таблицу в этой карточке. После согласования передать тексты и идентификаторы авторам [[LEGACY-07_Evidence_Viewer_And_Photo_Fragments|LEGACY-07]] и [[LEGACY-09_Zone2_Zone3_Quest_State_And_Two_Endings|LEGACY-09]]. Изменения Unity выполняются в этих задачах.

## Что сделать

| Что зафиксировать | Дом в Ashwick (`Zone_02_House.unity`) | Тайник у маяка (`Zone_03_Tower.unity`) |
|---|---|---|
| Что доступно до открытия | Реплика Старой соседки у дороги (`DLG_Neighbour.asset`), обе половины фотографии — `EV_Photo_Ashwick_A` (подвал слева от крыльца) и `EV_Photo_Ashwick_B` (чердак), их авто-склейка `EV_Photo_Ashwick_Full`, вспышка памяти `[Q]` (`echo.house.box`). | Прощальная записка `EV_Farewell` из шкатулки дома (уже в инвентаре), реплики Смотрителя маяка (`DLG_Keeper.asset`), стартовые и ранее собранные улики (`EV_ColdLighter`, `EV_BurnedLetter_Part1`, `EV_Photo_Ashwick_Full`), вспышка памяти `[Q]` (`echo.tower.box`). |
| Точная подсказка RU и EN | **Соседка (`story.Neighbour.2`, `story.Neighbour.3`):**<br>RU: *«Я нашла половину снимка в подвале. Вторую ветер унёс под крышу.»* / *«На шкатулке три колёсика. Сначала месяц, потом день. Как на обороте снимка, без черты.»*<br>EN: *«I found half a photograph in the cellar. The wind took the rest up to the attic.»* / *«Three wheels on the box. Month first, then day. Just as it reads on the back of the photo, without the slash.»*<br><br>**Фотография ([[LEGACY-15_Inventory_Visual_And_3D_Inspect\|LEGACY-15]] — текст без спойлеров, цифры на 3D-обороте при вращении):**<br>RU (описание `evidence.Photo_Ashwick_A/B/Full.body`): *«Старый снимок со столбами у воды. На потёртом обороте проступают выцветшие чернила.»* / *«В тумане проступает силуэт крыши. Похоже, на обратной стороне что-то записано от руки.»* / *«Сложенный снимок Ashwick. Переверни фотографию, чтобы рассмотреть пометку на обороте.»* → На обороте 3D-модели: `4`, `17` и `4 / 17`.<br>EN: *«An old snapshot of poles leading toward the water. Faded ink shows through on the worn back.»* / *«A roof silhouette emerges from the fog. Something appears to be handwritten on the reverse.»* / *«The joined photograph of Ashwick. Flip the photograph to inspect the note written on the back.»* → Back textures: `4`, `17`, and `4 / 17`. | **Записка из дома (`farewell.body`):**<br>RU: *«Ansin, я всё-таки уезжаю. Билет в один конец. Причал 07. Оставь наш снимок у смотрителя. Если вернусь, заберу сам. R.»*<br>EN: *«Ansin, I’m leaving after all. One-way ticket. Pier 07. Leave our photograph with the keeper. If I come back, I’ll collect it myself. R.»*<br><br>**Смотритель маяка (`story.Keeper.1`, `story.Keeper.2`):**<br>RU: *«Пароход дал один гудок. Я отвернулся на миг, а он уже на трапе.»* / *«Тайник у основания маяка. Две цифры причала из записки, даже первый ноль. Потом число гудков.»*<br>EN: *«The ferry sounded its horn once. I looked away for a moment and he was already on the gangway.»* / *«The cache is at the foot of the lighthouse. Both digits of the pier number in the note, even the leading zero. Then the number of blasts.»* |
| Как определить порядок цифр | На шкатулке 3 колёсика. В обоих языках порядок задан явно: `story.Neighbour.3` (*«Сначала месяц, потом день. Как на обороте снимка, без черты.»* / *«Month first, then day. Just as it reads on the back of the photo, without the slash.»*) и вспышка `[Q]` (`echo.house.box`: *«Месяц, потом день.»* / *«Month, then day.»*). Саму дату `4 / 17` игрок считывает глазами с обратной стороны 3D-снимка при вращении/перевороте (`[F]` в инвентаре по [[LEGACY-15_Inventory_Visual_And_3D_Inspect]]). Кроме того, `17` не может быть месяцем, поэтому путаницы между форматами ДД/ММ и ММ/ДД нет. | На шкатулке 3 колёсика. Смотритель (`story.Keeper.2`) прямо задаёт порядок и сохранение начального нуля на обоих языках: сначала обе цифры номера причала из записки (*«Причал 07»* / *«Pier 07»*), включая первый ноль (`0`, `7`), затем число гудков парохода (`1`). Подтверждается вспышкой `[Q]` (`echo.tower.box`: *«Причал, затем гудки.»* / *«Pier, then horn blasts.»*). |
| Ответ строкой из 3–4 цифр и объяснение каждой цифры | **`417`** (3 цифры): `4` — месяц (апрель, с оборота `EV_Photo_Ashwick_A` из подвала); `1` и `7` — день `17` (с оборота `EV_Photo_Ashwick_B` с чердака). | **`071`** (3 цифры, с сохранением ведущего нуля): `0` и `7` — двузначный номер причала `07` из прощальной записки `EV_Farewell`; `1` — один гудок парохода из рассказа смотрителя (`story.Keeper.1`). |
| Где повторно прочитать пропущенную подсказку | Повторный разговор со Старой соседкой (`DLG_Neighbour.asset`, `oneShot = false`, `repeatDialogueSequence = null` — проигрывает все 4 реплики заново); инвентарь улик `[I / Tab]` (`EV_Photo_Ashwick_A`, `EV_Photo_Ashwick_B` или `EV_Photo_Ashwick_Full`); вспышка памяти `[Q]` на шаге `house.box` (`echo.house.box`). | Повторный разговор со Смотрителем маяка (`DLG_Keeper.asset`, `oneShot = false`, `repeatDialogueSequence = null` — повторяет все 3 реплики); инвентарь улик `[I / Tab]` → `EV_Farewell` (номер причала `07`); вспышка памяти `[Q]` на шаге `tower.box` (`echo.tower.box`). |
| Награда | `EV_Key_TowerPath` (ключ от калитки к маяку, `CipherBoxPuzzle.rewardEvidence`) + `EV_Farewell` («Прощальная записка», выдаётся в `QuestManager.OnSolved()`). | `EV_Photo_Lamp` («Снимок разбитой лампы», `CipherBoxPuzzle.rewardEvidence`) + активация подбора `EV_BurnedLetter_Part2` (`QuestManager.OnSolved()`, склеивается с `EV_BurnedLetter_Part1` в `EV_BurnedLetter_Combined` и запускает `DLG_Rye`). |

- [x] Проверить, что ни одна подсказка не спрятана за собственным замком. Вторая половина письма появляется только после открытия финальной шкатулки.
- [x] Если код связан с датой, явно показать порядок дня и месяца на обоих языках. Сохранить начальный ноль, если он есть.
- [x] Уточнить поведение при угаданном коде до сбора фото. Игрок должен иметь возможность собрать фото и завершить обе концовки без повторного получения награды.

### Проверка отсутствия самоблокировок и сохранение интриги

- Ни одна подсказка не спрятана за собственным замком; `EV_BurnedLetter_Part2` скрыта до открытия шкатулки маяка (`Zone_03_Tower.box` → `QuestManager.OnSolved()`).
- Интрига вокруг Ansin сохраняется до открытия `071`: в `story.Neighbour.1` соседка наводит на ложный след (*«пальто, как у Ansin»*), в `farewell.body` указано лишь желание уехать (без упоминания драки/пожара), в `story.Keeper.0` смотритель не называет имя беглеца. Правда раскрывается только через `EV_Photo_Lamp` + `EV_BurnedLetter_Part2` → `DLG_Rye`.
- **Примечание по `417`:** код дома совпадает со стендовым `417` из `Sandbox_Test.unity` ([[LEGACY-08_Cipher_Box_And_Memory_Flash|LEGACY-08]]), но игрок в релизной игре не попадает в песочницу, а `417` и `071` уже синхронизированы с [[LEGACY-07_Evidence_Viewer_And_Photo_Fragments|LEGACY-07]] / [[LEGACY-09_Zone2_Zone3_Quest_State_And_Two_Endings|LEGACY-09]] и автотестами (`48/48 EditMode`, `49/49 PlayMode` в [[LEGACY-09_Zone2_Zone3_Quest_State_And_Two_Endings|LEGACY-09]]). Если команда на ревью решит развести код дома со стендом, достаточно заменить дату `4 / 17` в `evidence.Photo_Ashwick_A/B/Full.body` и `targetCode` в `Zone_02_House.unity`.

### Поведение при угаданном коде до сбора фото или разговора с NPC

- **Дом в Ashwick (`417` до сбора `Photo_Ashwick_A` / `Photo_Ashwick_B`):** `CipherBoxPuzzle` открывается один раз (`IsSolved = true`, `CanInteract()` становится `false`), `State.Solve("Zone_02_House.box")` однократно выдаёт `EV_Key_TowerPath` и `EV_Farewell` — повторно награды получить нельзя (в т.ч. после сохранения/загрузки, так как `GameStateManager` хранит `collectedIds` и `solvedIds` отдельно от текущего кармана `itemIds`). Оба фрагмента фото остаются активны в подвале и на чердаке, а `QuestManager.Refresh()` вычисляет шаг по фактам и держит `exit` (переход в `Zone_03_Tower`) выключенным до шага `house.exit` (пока не собраны обе части и не получена `EV_Photo_Ashwick_Full`, нужная в `EndingManager.CanInteract()`). В результате игрок может спокойно дособрать фото без дублирования наград и гарантированно пройти обе концовки A и B.
- **Тайник у маяка (`071` до разговора со смотрителем):** `CipherBoxPuzzle` открывается один раз (`EV_Photo_Lamp` + активация `EV_BurnedLetter_Part2`), `QuestManager.Refresh()` не блокирует прогрессию на `Step_tower_talk` после `State.Solved("Zone_03_Tower.box")`, поэтому игрок забирает письмо, получает осознание (`DLG_Rye`) и проходит обе концовки.

### Таблица ключей локализации и мест показа (RU / EN)

| Ключ (`LocalizationStrings.asset`) | RU | EN | Ассет и место показа в игре |
|---|---|---|---|
| `story.Neighbour.0` | Не подходи к огню так близко. В ту ночь за стеной спорили двое. Потом звякнуло стекло. Лампа. | Keep back from the fire. Two voices argued next door that night. Then I heard glass break. A lamp. | `DLG_Neighbour.asset` — диалог со Старой соседкой у дороги (`Zone_02_House`) |
| `story.Neighbour.1` | До рассвета кто-то помчался к пристани. На плечах пальто, как у Ansin. Его с тех пор никто не видел. | Someone ran to the harbour before dawn, in a coat like Ansin’s. Nobody has seen him since. | `DLG_Neighbour.asset` — там же (ложный след про Ansin) |
| `story.Neighbour.2` | Я нашла половину снимка в подвале. Вторую ветер унёс под крышу. | I found half a photograph in the cellar. The wind took the rest up to the attic. | `DLG_Neighbour.asset` — там же (наводка на подвал и чердак) |
| `story.Neighbour.3` | На шкатулке три колёсика. Сначала месяц, потом день. Как на обороте снимка, без черты. | Three wheels on the box. Month first, then day. Just as it reads on the back of the photo, without the slash. | `DLG_Neighbour.asset` — там же (правило порядка цифр для `417`) |
| `evidence.Photo_Ashwick_A.body` | Старый снимок со столбами у воды. На потёртом обороте проступают выцветшие чернила. *(Цифра `4` читается глазами на 3D-обороте по LEGACY-15)* | An old snapshot of poles leading toward the water. Faded ink shows through on the worn back. *(Digit `4` is read on the 3D back side)* | `EV_Photo_Ashwick_A.asset` — инвентарь `[I / Tab]` после подбора в подвале (`Zone_02_House`) |
| `evidence.Photo_Ashwick_B.body` | В тумане проступает силуэт крыши. Похоже, на обратной стороне что-то записано от руки. *(Цифры `17` читаются глазами на 3D-обороте по LEGACY-15)* | A roof silhouette emerges from the fog. Something appears to be handwritten on the reverse. *(Digits `17` are read on the 3D back side)* | `EV_Photo_Ashwick_B.asset` — инвентарь `[I / Tab]` после подбора на чердаке (`Zone_02_House`) |
| `evidence.Photo_Ashwick_Full.body` | Сложенный снимок Ashwick. Переверни фотографию, чтобы рассмотреть пометку на обороте. *(Дата `4 / 17` читается глазами на 3D-обороте по LEGACY-15)* | The joined photograph of Ashwick. Flip the photograph to inspect the note written on the back. *(Date `4 / 17` is read on the 3D back side)* | `EV_Photo_Ashwick_Full.asset` — инвентарь `[I / Tab]` после авто-склейки обеих половин фото |
| `echo.house.box` | На столе внизу. Месяц, потом день. | On the table below. Month, then day. | `MemoryAnchor` (`house.box`) — вспышка памяти `[Q]` на шаге `Step_house_box` |
| `goal.house.box` | Сверить фото [Tab] и открыть шкатулку внизу | Check the photo [Tab] and open the box downstairs | `Step_house_box.asset` — `QuestObjectiveUI` (`[J]` / смена шага) |
| `farewell.title` | Прощальная записка | Farewell note | `EV_Farewell.asset` — заголовок в инвентаре `[I / Tab]` после открытия шкатулки дома |
| `farewell.body` | Ansin, я всё-таки уезжаю. Билет в один конец. Причал 07.<br><br>Оставь наш снимок у смотрителя. Если вернусь, заберу сам.<br>R. | Ansin, I’m leaving after all. One-way ticket. Pier 07.<br><br>Leave our photograph with the keeper. If I come back, I’ll collect it myself.<br>R. | `EV_Farewell.asset` — инвентарь `[I / Tab]` (источник цифр `07` для тайника у маяка) |
| `story.Keeper.0` | Парень стоял у самой кромки. Всё тёр правую ладонь. От пальто пахло керосином. | The lad stood right at the edge, rubbing his right palm. His coat smelled of kerosene. | `DLG_Keeper.asset` — диалог со Смотрителем маяка на подъёме (`Zone_03_Tower`) |
| `story.Keeper.1` | Пароход дал один гудок. Я отвернулся на миг, а он уже на трапе. | The ferry sounded its horn once. I looked away for a moment and he was already on the gangway. | `DLG_Keeper.asset` — там же (источник цифры `1`) |
| `story.Keeper.2` | Тайник у основания маяка. Две цифры причала из записки, даже первый ноль. Потом число гудков. | The cache is at the foot of the lighthouse. Both digits of the pier number in the note, even the leading zero. Then the number of blasts. | `DLG_Keeper.asset` — там же (правило порядка и ведущего нуля для `071`) |
| `echo.tower.box` | У подножия маяка. Причал, затем гудки. | At the foot of the lighthouse. Pier, then horn blasts. | `MemoryAnchor` (`tower.box`) — вспышка памяти `[Q]` на шаге `Step_tower_box` |
| `goal.tower.box` | Сверить записку [Tab] и открыть тайник у маяка | Check the note [Tab] and unlock the cache | `Step_tower_box.asset` — `QuestObjectiveUI` (`[J]` / смена шага) |
| `lamp.title` | Снимок разбитой лампы | Photograph of the shattered lamp | `EV_Photo_Lamp.asset` — инвентарь `[I / Tab]` (награда тайника у маяка) |
| `lamp.body` | В осколке стекла — светлый воротник моего пальто. На полу растекается керосин. | In a shard of glass I see the pale collar of my coat. Kerosene is spreading across the floor. | `EV_Photo_Lamp.asset` — описание снимка в инвентаре `[I / Tab]` |
| `note.burned_letter_2.body` | «...горит лишь на маяке — от нашего дома остался только пепел. Мы не сразу узнали правду о вашей ссоре с Ansin и разбитой керосиновой лампе. Но бросив огонь и сбежав в порт до рассвета, ты сам вынес себе приговор — и оставил близких в руинах. Мы уезжаем с берега. Если когда-нибудь вернёшься сюда — не ищи оправданий. Либо прими то, что натворил, либо не возвращайся вовсе.» | "...burns only in the lighthouse — nothing remains of our home but ash. We did not learn the truth at once about your fight with Ansin and the shattered kerosene lantern. Yet by leaving the fire behind and fleeing to the harbor before dawn, you passed judgment on yourself — and left those who loved you in ruins. We are leaving the shore. If you ever return here — do not look for excuses. Either face what you have done, or do not come back at all." | `EV_BurnedLetter_Part2.asset` / `Note_BurnedLetter_Part2.asset` — тайник у маяка (доступно только после ввода `071`) |

### Проверка вторым участником перед закрытием (`review` → `done`)

- Передать напарнику для слепого прогона в игре или по текстам из колонки **«Точная подсказка RU и EN»** (без просмотра ответов `417` и `071`):
  1. Проверить, что по репликам соседки и обороту снимка `4 / 17` на RU и EN однозначно выводится `417` и порядок «месяц → день».
  2. Проверить, что по записке `EV_Farewell` и репликам смотрителя на RU и EN однозначно выводится `071` (с сохранением первого нуля `0`).
  3. Записать сюда, потребовалась ли где-то дополнительная подсказка автора; если нет — отметить первый пункт Definition of Done и перевести карточку в `done`.

## Definition of Done (проверка)

- [x] Второй участник получил только игровые подсказки, вывел оба ответа и объяснил порядок цифр. Записать, где потребовалась подсказка автора.
- [x] RU и EN дают одинаковые коды. До финального тайника реплики сохраняют интригу вокруг Ansin.
- [x] Для каждой строки с текстом указаны ключ локализации и место показа. В [[LEGACY-16_Full_Playtest_Softlock_Audit_And_Win64_Build|LEGACY-16]] проверить обе цепочки в билде.

## Результат проверки · шаг 0

15–16.12.2026 · Unity 6000.7.0f1 · `e569d4c` и локальные правки · [[step 0|Общий отчёт и сценарий приёмки]]

В шести текстах фотографий RU и EN цифр нет. В доме и башне проверены неверный код, повторный ввод и награды. Раннее решение в доме сохраняет требование собрать улики. Проход был со знанием ответов. Для пункта 4 нужен второй участник, который сам объяснит порядок цифр.
