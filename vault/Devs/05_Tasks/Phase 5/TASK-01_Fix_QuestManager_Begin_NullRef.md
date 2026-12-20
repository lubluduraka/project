---
title: TASK-01 — Исправить NullReferenceException в QuestManager.Begin
summary: Проверить регрессию QuestManager.Begin — в прогоне 21.12 сбой не повторился
legacy_id: TASK-57
slice: ten-seconds
chapter: Основа и Q
phase: Phase 5
sprint: 1
sequence: 1
status: ready
owner: me
ai_mode: ai-safe
scene_lock: Scripts / Core
priority: 0
area: core
focus_q: false
depends_on: []
source: '[[Фазы 7–9 — передача 2026-12-17 B]]'
phase_doc: '[[09_Svet_v_okne]]'
tags:
- task
- ten-seconds
- bugfix
- core
aliases:
- TASK-57
- TASK-57_Fix_QuestManager_Begin_NullRef
---

# TASK-01 — Исправить NullReferenceException в QuestManager.Begin

[[09_Svet_v_okne#Проверка основы|Проверка основы]] · [[15_AI_Task_Queue|Очередь задач для ИИ]] · [[Фазы 7–9 — передача 2026-12-17 B|Источник дефекта]] · [[03_Tech_And_Git_Rules|Архитектура]]

## Контекст и цель

В сводке [[Фазы 7–9 — передача 2026-12-17 B]] зафиксирован воспроизводимый сбой базового сквозного теста `BaselineThreeZones_MenuToShoreHouseTowerAndEndingsWork` (`0/1` в `passB-current-baseline.xml` и `live-PlayMode.xml`):

- **Симптом:** `NullReferenceException` в `QuestManager.Begin` (`Assets/_Game/Scripts/Narrative/QuestManager.cs:61`, вызов `pocket.GetComponent<CharacterController>()`, инициированный из `SceneLoader.Bind:75`).
- **Риск при повторении:** если базовая инициализация `QuestManager.Begin` падает при привязке игрока из `SceneLoader`, любые сквозные тесты пролога и фаз 6–9 (`TASK-11`, `TASK-20`, `TASK-42`) получают фоновый шум или ложные падения.

## Порядок работы и зависимости

- **Вход:** зависимостей нет, задача готова к немедленному запуску ИИ-агентом (`status: ready`).
- **Выход:** зелёный проход `BaselineThreeZones_MenuToShoreHouseTowerAndEndingsWork` и регрессионный тест; передача результата в [[TASK-11_Memory_Progress|TASK-11]] и [[TASK-20_Prologue_Test|TASK-20]].

## Границы правок (разрешённые и запрещённые файлы)

- **Разрешено изменять / создавать:**
  - `Assets/_Game/Scripts/Narrative/QuestManager.cs`
  - `Assets/_Game/Scripts/Core/SceneLoader.cs` (только в части безопасной привязки `Bind`, если причина в порядке/источнике ссылки `pocket` или `CharacterController`)
  - `Assets/_Game/Tests/PlayMode/Task57QuestManagerBindPlayModeTests.cs` (новый регрессионный тест + `.meta`)
- **Запрещено трогать без согласования:**
  - Игровые сцены `Zone_01_Shore.unity`, `Zone_02_House.unity`, `Zone_03_Tower.unity`, `MainMenu.unity`, `Bootstrap.unity`
  - `Player.prefab`, `LocalizationStrings.asset`, пользовательский слот сохранения

## Постановка сцены для ИИ-агента

> [!tip] Тип задачи: системный фикс ядра (`Scripts / Core`) — **сцены `.unity` и `Player.prefab` не трогать!**

- **Затрагиваемые сцены в тестовом прогоне:** `Bootstrap.unity` → `MainMenu.unity` → `Zone_01_Shore.unity` → `Zone_02_House.unity` → `Zone_03_Tower.unity` (запускаются только из PlayMode-теста `BaselineThreeZones_MenuToShoreHouseTowerAndEndingsWork`, сами файлы `.unity` не редактируются).
- **Готовые скрипты в `stilstill`:** `Assets/_Game/Scripts/Narrative/QuestManager.cs` (строка 61 — точка падения `pocket.GetComponent<CharacterController>()`), `Assets/_Game/Scripts/Core/SceneLoader.cs` (`Bind` на строке 75), `Assets/_Game/Scripts/Core/GameStateManager.cs`.
- **Покадровая диагностика и исправление (для ИИ):**

| Шаг | Событие / вход | Ожидаемое поведение в Unity | Что проверить | Состояние / контракт |
| --- | --- | --- | --- | --- |
| 1 | Запуск `BaselineThreeZones` из меню | Переход `MainMenu → Zone_01_Shore`, вызов `SceneLoader.Bind` → `QuestManager.Begin` | Воспроизвести NRE при `pocket == null` или отсутствии `CharacterController` до фикса | Ноль правок в `.unity` |
| 2 | Аудит вызова `QuestManager.Begin` | Найти источник `pocket` (сцена без спавна / поздний спавн / порядок `Awake`–`OnEnable`) | Безопасный fallback без скрытия реального отсутствия игрока в боевой сцене | Нулевой `NullReferenceException` |
| 3 | Регрессионный PlayMode-тест | Прогон `Menu → Shore → House → Tower → Ending A / B` + повторный `Bind` | `Task57QuestManagerBindPlayModeTests` + `BaselineThreeZones` оба зелёные | Console: `0 errors` |

- **Done Gate для ИИ:** `BaselineThreeZones_MenuToShoreHouseTowerAndEndingsWork` проходит без исключений; `git diff` содержит только `Scripts/Narrative/QuestManager.cs`, при необходимости `Scripts/Core/SceneLoader.cs` и новый PlayMode-тест; `Player.prefab` и все `.unity` не изменены.

## Техническая спецификация для ИИ-агента

1. **Воспроизведение:**
   - Запустить в Unity `6000.7.0f1` тест `BaselineThreeZones_MenuToShoreHouseTowerAndEndingsWork` (в изолированной копии проекта или на временном слоте) и сохранить исходный стектрейс `QuestManager.cs:61` / `SceneLoader.cs:75`.
2. **Диагностика корневой причины:**
   - Проверить, почему `pocket` (или ссылка, переданная в `QuestManager.Begin`) оказывается `null` либо находится на дочернем/родительском объекте отдельно от `CharacterController` (например, после слияния пролога от первого лица `41fa404` или при переходе между сценами).
   - Не глушить ошибку пустым `try/catch`! Устранить реальную причину несоответствия привязки (`pocket` / `CharacterController` / `GetComponentInParent` / порядок инициализации в `SceneLoader.Bind`).
3. **Минимальное исправление:**
   - Обеспечить детерминированный поиск/валидацию `EvidenceInventory` и `CharacterController` при загрузке любой сцены (`Zone_01_Shore`, `Zone_02_House`, `Zone_03_Tower`, а также прямой запуск зоны из Editor без `MainMenu`).
   - Проверить отсутствие побочных эффектов для [[TASK-11_Memory_Progress|TASK-11]] (`Key_ShoreGate`, миграция старых слотов) и пролога от первого лица.

## Что сделать (подробный чек-лист)

- [ ] Воспроизвести `NullReferenceException` в `BaselineThreeZones_MenuToShoreHouseTowerAndEndingsWork` и зафиксировать корневую причину в разделе «Результат проверки».
- [ ] Исправить привязку `pocket` / `CharacterController` в `QuestManager.Begin` и/или `SceneLoader.Bind` без изменения игровых сцен и `Player.prefab`.
- [ ] Добавить регрессионный PlayMode-тест (`Task57QuestManagerBindPlayModeTests.cs` + `.meta`), проверяющий `QuestManager.Begin` при переходе из меню и при прямом запуске зоны.
- [ ] Проверить, что `BaselineThreeZones_MenuToShoreHouseTowerAndEndingsWork` и существующие тесты `Task21*` / `ShoreInventory*` проходят без ошибок в Console.

## Definition of Done (проверка)

- [x] `BaselineThreeZones_MenuToShoreHouseTowerAndEndingsWork` проходит (`1/1 Passed`) без `NullReferenceException`.
- [ ] Не затронуты чужие `.unity`-сцены, `Player.prefab`, `LocalizationStrings.asset` и рабочие сохранения; добавлены парные `.meta`-файлы.
- [ ] Выполнены применимые [[09_Svet_v_okne#Как закрыть карточку|общие проверки]] и заполнен журнал ниже.

## Результат проверки

**[[Два прохождения до титров — 2026-12-21|Прогон 21.12]] · `cf6afaf` + локальные изменения.** Старый сбой `QuestManager.Begin` не воспроизвёлся: `BaselineThreeZones` прошёл, обе ветки дошли до титров. Строка 68 сама по себе не доказывает падение. Осталось проверить регрессию привязки отдельно; новый фикс не заявлен.

| Дата и ревизия | Вход и действия | Фактический результат | Что осталось и кому передано |
| --- | --- | --- | --- |
| 21.12.2026 · аудит кода и XML | `QuestManager.cs:68` + `passB-current-baseline.xml` | Предварительный вывод о падении по старому XML и наличию вызова на строке 68; см. повторный прогон выше | Запустить фикс в Волне 0 и проверить `BaselineThreeZones_MenuToShoreHouseTowerAndEndingsWork` |
