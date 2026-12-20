---
title: TASK-24 — Перенос стеклянного негатива из 17 апреля через Q
summary: Реализовать перенос целого стеклянного негатива крыльца из воспоминания Q
  в настоящее без дублей
legacy_id: TASK-58
slice: ten-seconds
chapter: II · В доме кто-то есть
phase: Phase 7
sprint: 4
sequence: 24
status: todo
owner: me
ai_mode: ai-safe
scene_lock: Stand (Sandbox / Dev)
priority: 0
area: mechanic
focus_q: true
depends_on:
- '[[TASK-09_Material_Past]]'
- '[[TASK-11_Memory_Progress]]'
source: '[[02 В доме кто-то есть#Кухня. Семнадцатое апреля]]'
phase_doc: '[[09_Svet_v_okne]]'
tags:
- task
- ten-seconds
- memory-q
- mechanic
aliases:
- TASK-58
- TASK-58_Q_Item_Transfer_From_Past
---

# TASK-24 — Перенос стеклянного негатива из 17 апреля через Q

[[09_Svet_v_okne#II · В доме кто-то есть|II · В доме кто-то есть]] · [[02 В доме кто-то есть#Кухня. Семнадцатое апреля|Сцена в кухне]] · [[01_GDD_Concept#Что можно делать во время Q|Правила Q в GDD]] · [[13_Story_State#Что остаётся после Q|Сохранение переноса]]

## Контекст и сюжетная цель

По обновлённому сценарию и [[01_GDD_Concept#Где обязательно потребуется Q (6 ключевых точек маршрута)|6 обязательным точкам Q]], обычные предметы, двери и поверхности воспоминания исчезают, когда вспышка гаснет. Но в игре есть **единственное сюжетное исключение переноса вещи в настоящее**: на кухне сгоревшего дома (`Zone_02_House`) стеклянный негатив крыльца оплавился в пожаре. Когда Rye кладёт собранный семейный снимок (`EV_Photo_Ashwick_Full`) на обугленный стол и нажимает **Q**, на столе на несколько секунд проступает весенняя кухня 17 апреля, и игрок **забирает целый стеклянный негатив (`EV_PorchGlassNegative`) прямо из воспоминания**.

После угасания Q скатерть исчезает, **а холодный стеклянный негатив остаётся у Rye в руках** (в единственном экземпляре, сохраняется в слоте с флагом `memory.transfer.glass_negative` и не появляется повторно при следующей вспышке), позволяя пройти головоломку рамок [[TASK-28_Photo_Alignment|TASK-28]] и сцену [[TASK-29_April_Kitchen|TASK-29]].

> [!note] Изоляция разработки
> ИИ-агент реализует компонент `PastTransferableItem` и ассет `EV_PorchGlassNegative` на тестовом стенде (`Sandbox_Test`), не редактируя боевую `Zone_02_House.unity`; монтаж на кухню выполняет владелец сцены в [[TASK-28_Photo_Alignment|TASK-28]] / [[TASK-29_April_Kitchen|TASK-29]].

## Порядок работы и зависимости

- **Вход:** приёмка [[TASK-09_Material_Past|TASK-09]] (актуальная система материального прошлого F8) и [[TASK-11_Memory_Progress|TASK-11]] (контракт `GameStateManager` / `SaveSystem`).
- **Выход:** готовый компонент `PastTransferableItem` + ассет `EV_PorchGlassNegative` (`memory.transfer.glass_negative`) и интеграция с `MemoryPastLayer` / `GameStateManager` для передачи в [[TASK-28_Photo_Alignment|TASK-28]] и [[TASK-29_April_Kitchen|TASK-29]].

## Границы правок (разрешённые и запрещённые файлы)

- **Разрешено изменять / создавать:**
  - `Assets/_Game/Scripts/Puzzles/PastTransferableItem.cs` (новый `IInteractable`-компонент, работающий поверх `MemoryPastLayer`)
  - `Assets/_Game/Scripts/Puzzles/MemoryPastLayer.cs` (минимальный хук исключения уже перенесённых объектов при повторной вспышке)
  - `Assets/_Game/Scripts/Core/GameStateManager.cs` / `StoryFactIds` (только если не хватает общего префикса/флага `memory.transfer.<id>`, согласовать с `TASK-11`)
  - `Assets/_Game/Tests/EditMode/Task58PastItemTransferEditModeTests.cs` и `Assets/_Game/Tests/PlayMode/Task58PastItemTransferPlayModeTests.cs` (с парными `.meta`)
- **Запрещено трогать без согласования:**
  - `Zone_01_Shore.unity`, `Zone_02_House.unity`, `Zone_03_Tower.unity`, `Player.prefab` (монтаж в боевую сцену — только после явного выбора предмета командой)
  - Не менять поведение обычных временных предметов и настила в `TASK-09`

## Техническая спецификация для ИИ-агента

1. **Контракт `PastTransferableItem` (`IInteractable`):**
   - Поля: `string transferFactId = "memory.transfer.glass_negative"`, `EvidenceItemSO targetEvidence` (`EV_PorchGlassNegative`, с RU/EN описанием без спойлера кода `417`), опциональный предикат предусловия (`requiredItemId = "Photo_Ashwick_Full"`), ссылка на родительский `MemoryPastLayer`, `GameObject pastVisualRoot`.
   - `CanInteract()` возвращает `true` **только когда** активна вспышка `MemoryPastLayer` **и** `!State.Solved(transferFactId)`.
   - При `Interact()`:
     1. Выдаёт предмет через `EvidenceInventory.AddItem(targetEvidence)` (строго 1 экземпляр).
     2. Фиксирует `State.Solve(transferFactId)` и сохраняет чекпоинт (`SaveSystem.Write(State)`).
     3. Немедленно скрывает `pastVisualRoot` в слое прошлого, чтобы предмет визуально «ушёл» в руки Rye.
2. **Угасание Q и повторная вспышка:**
   - Когда вспышка Q заканчивается, обычный слой прошлого исчезает, а перенесённый предмет **остаётся** в `EvidenceInventory` (если Rye ещё не отдал и не использовал его).
   - При повторном нажатии Q в том же месте `MemoryPastLayer` **не включает** `pastVisualRoot`, если `State.Solved(transferFactId) == true` — второй экземпляр никогда не появляется.
3. **Загрузка сохранения (`Continue`) и использование предмета:**
   - После `Save` → `Continue` предмет остаётся у Rye в одном экземпляре.
   - Если позже по сюжету предмет был отдан или использован (`!pocket.HasItem(...)`, но `State.Solved(transferFactId) == true`), повторная вспышка Q всё равно **не создаёт** новый дубликат.
4. **Разделение с обычными вещами из прошлого:**
   - Убедиться, что обычный предмет слоя `MemoryPastLayer` (без `PastTransferableItem`) по-прежнему исчезает после угасания Q и **не** попадает в `EvidenceInventory` (проверка пункта 2 из [[14_Story_Playtest#Взаимодействие с прошлым|листа прогона]]).

## Что сделать (подробный чек-лист)

- [ ] Реализовать компонент `PastTransferableItem` (`IInteractable`) с привязкой к `MemoryPastLayer`, `EvidenceInventory` и `GameStateManager`.
- [ ] Обеспечить скрытие перенесённого объекта в слое прошлого при повторном вызове Q (включая случай, когда предмет уже отдан/использован).
- [ ] Проверить, что обычные временные объекты Q по-прежнему исчезают без следа в инвентаре.
- [ ] Написать EditMode и PlayMode тесты, покрывающие все 3 чекбокса раздела [[14_Story_Playtest#Взаимодействие с прошлым|«Взаимодействие с прошлым»]].
- [ ] Подготовить короткую инструкцию подключения префаба для владельца выбранной сцены.

## Автотесты и верификация

- **PlayMode (`Task58PastItemTransferPlayModeTests.cs`):**
  - `TransferItem_SurvivesFlashEnd_AndPersistsOnReload`: взять предмет во время Q → дождаться конца Q → предмет остался в инвентаре (1 шт.) → перезагрузить сохранение → предмет по-прежнему 1 шт.
  - `RepeatFlash_DoesNotSpawnDuplicate_EvenAfterItemUsed`: повторная Q в той же точке не показывает предмет и не выдаёт дубль (в т.ч. после удаления предмета из инвентаря при использовании).
  - `TemporaryPastProp_VanishesAfterFlash_AndNeverEntersInventory`: обычный предмет прошлого исчезает после Q и отсутствует в инвентаре.

## Definition of Done (проверка)

- [ ] Все три проверки из [[14_Story_Playtest#Взаимодействие с прошлым]] подтверждены автотестами без ошибок в Console.
- [ ] Повторная вспышка Q не выдаёт дублей даже после использования/передачи вещи и после `Continue`.
- [ ] Не затронуты боевые сцены и не сломана работа `TASK-09`; добавлены `.meta`-файлы; заполнен журнал ниже.

## Результат проверки

| Дата и ревизия | Вход и действия | Фактический результат | Что осталось и кому передано |
| --- | --- | --- | --- |
| — | — | — | — |
