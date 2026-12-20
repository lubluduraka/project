---
title: TASK-43 — Контрольная сборка Windows x64
summary: Контрольная сборка Windows x64
legacy_id: TASK-35
slice: ten-seconds
chapter: Проверка и сборка
phase: Phase 9
sprint: 8
sequence: 43
status: todo
owner: pair
ai_mode: human-only
scene_lock: Build / Win64
priority: 3
area: build
focus_q: true
depends_on:
- '[[TASK-42_Five_Chapters_QA]]'
source: '[[07 После чтения — разбор и постановка#После первого прогона]]'
phase_doc: '[[09_Svet_v_okne]]'
tags:
- task
- svet-v-okne
- ten-seconds
- memory-q
aliases:
- TASK-35
- TASK-35_Five_Chapters_Win64
---

# TASK-43 — Контрольная сборка Windows x64

[[09_Svet_v_okne#Проверка и сборка|Проверка и сборка]] · [[07 После чтения — разбор и постановка#После первого прогона|Текст и постановка]] · [[13_Story_State|Состояния]]

## Контекст и сюжетная цель

Финальная релизная веха 5-главной версии игры «Десять секунд»: сборка standalone-исполняемого файла **Windows x64** (`MistAndEcho.exe`) через `ReleaseBuildPipeline.cs` и независимая приёмка этого конкретного билда **на втором ПК вне Unity Editor**.
В отличие от [[LEGACY-16_Full_Playtest_Softlock_Audit_And_Win64_Build|LEGACY-16]] (который остаётся архивным отчётом исходного 3-зонного вертикального среза), `TASK-43` проверяет полную историю со всеми 5 главами, `Q`-воспоминаниями в садах и у окна, обоими играемыми эпилогами (А — «На крыльце» / «Искупление», Б — «До следующего рейса» / «Побег»), возвратом в `Zone_01_Shore` для ветки Б и чистотой сохранений/логов в standalone.

## Порядок работы и зависимости

- **Вход:** после приёмки [[TASK-42_Five_Chapters_QA|TASK-42]] (все блокировки и софт-локи в Editor устранены, тесты зелёные).
- **Выход:** передать напарнику собранный standalone-билд (в отдельной папке вне Git) и итоговый отчёт в этой карточке.
- **Важно:** карточку [[LEGACY-16_Full_Playtest_Softlock_Audit_And_Win64_Build|LEGACY-16]] не перезаписывать — она остаётся историческим отчётом исходного среза.

## Границы правок (разрешённые и запрещённые файлы)

- **Разрешено изменять и создавать:**
  - `ProjectSettings/EditorBuildSettings.asset` (итоговый список и порядок сцен для сборки: исключить `SampleScene.unity`, `Sandbox_Test.unity` и `Dev_GardenTrial.unity`).
  - `Assets/_Game/Scripts/Editor/ReleaseBuildPipeline.cs` (проверка списка сцен, меню `Tools/Mist & Echo/Build/Build Windows x64`, настройка выходной папки сборки без затирания чужого архива).
  - Локальная папка билда (например `Build/Windows_x64/` или `Builds/Win64_FiveChapters/` — строго в `.gitignore`, **вне Git**!).
  - Таблица результатов в этой карточке (ревизия, версия Unity, путь к сборке, выдержка из `Player.log`, длительности глав, замечания).
- **Запрещено трогать без согласования:**
  - Не удалять и не переписывать [[LEGACY-16_Full_Playtest_Softlock_Audit_And_Win64_Build|LEGACY-16]].
  - Не перезаписывать существующую сборку напарника без согласования (использовать отдельную папку/имя архива с ревизией и датой).
  - Не допускать попадания в Git бинарников (`*.exe`, `*.dll`, `Build/`, `Builds/`), папок `Library/`, `Temp/`, а также тестовых/пользовательских файлов `save_slot_0.json`.

## Постановка сцены для ИИ-агента

> [!tip] Тип задачи: контрольная сборка Windows x64 и проверка на втором ПК (`Build / Win64`, `ai_mode: human-only`). **Запрещено** раздавать контрольную копию исходного среза или `Candidate/` вместо релиз-кандидата 5 глав!

- **Инструмент сборки в `stilstill`:** `Assets/_Game/Scripts/Editor/ReleaseBuildPipeline.cs` (проверить `EditorBuildSettings.scenes`: `Bootstrap`, `MainMenu`, `Zone_01_Shore`, `Zone_02_House`, `Zone_03_Tower`; ни одной `Dev_*`/`Sandbox_Test` сцены в релизном списке!).
- **Обязательный чек-лист выпуска:**
  1. Сборка в новую версионную папку вне индекса Git (`unity-project/Builds/MistAndEcho_TenSeconds_vX.Y/`).
  2. Зафиксировать в карточке: git-ревизию, build log (`0 errors`), SHA-256 файла `MistAndEcho_Data/globalgamemanagers` и итоговый размер билда.
  3. Прогон обеих веток (А и Б) + `Continue` на **втором ПК напарника** с приложением чистого `Player.log`.
- **Done Gate:** Подтверждённый запуск на обоих ПК, чистый `Player.log`, обе концовки пройдены до титров.

## Техническая спецификация для ИИ-агента

### Архитектура, скрипты и существующие ассеты

1. **Ревизия `ProjectSettings/EditorBuildSettings.asset` и `ReleaseBuildPipeline.cs`:**
   - Сейчас в `ProjectSettings/EditorBuildSettings.asset` включены:
     - `Assets/_Game/Scenes/MainMenu.unity`
     - `Assets/_Game/Scenes/Zone_01_Shore.unity`
     - `Assets/Scenes/SampleScene.unity` (**лишняя сцена — должна быть отключена/исключена!**)
     - `Assets/_Game/Scenes/Zone_02_House.unity`
     - `Assets/_Game/Scenes/Zone_03_Tower.unity`
     - `Assets/_Game/Scenes/Bootstrap.unity`
   - В `Assets/_Game/Scripts/Editor/ReleaseBuildPipeline.cs` сейчас задано:
     - Меню: `[MenuItem("Tools/Mist & Echo/Build/Build Windows x64")]` (`ReleaseBuildPipeline.BuildWindows64`).
     - Список: `static readonly string[] Story = { "MainMenu", "Zone_01_Shore", "Zone_02_House", "Zone_03_Tower" };` (при необходимости добавить `Bootstrap` первой сценой или проверить инициализацию при прямом старте с `MainMenu.unity` — см. ниже).
     - Настройки: `ScriptingImplementation.Mono2x`, `productName = "Mist & Echo"`, `1920×1080`, иконка `Assets/_Game/ScriptableObjects/Evidence/Lighter.png`, `BuildTarget.StandaloneWindows64`, `BuildOptions.StrictMode`.
     - Выход по умолчанию: `Build/Windows_x64/MistAndEcho.exe` (для сохранения чужого/предыдущего билда копировать/выгружать в отдельную папку/архив с номером ревизии в `Builds/`, не затирая сборку напарника).
2. **Проверка инициализации при старте с `MainMenu.unity` (или `Bootstrap.unity`):**
   - Убедиться, что при холодном запуске `MistAndEcho.exe` с `MainMenu` автоматически срабатывают все `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]` сервисы:
     - `SceneLoader.Bootstrap()` (`DontDestroyOnLoad`)
     - `AudioManager.Bootstrap()` (`DontDestroyOnLoad`)
     - `EndingAtmosphereController.RegisterGameplayFog()`
     - `LocalizationBootstrap` / `SettingsManager.LoadAndApplyAll(...)`
   - Убедиться, что в `EditorBuildSettings.asset` и в `BuildPlayerOptions.scenes` **исключены** `Assets/Scenes/SampleScene.unity`, `Assets/_Game/Scenes/Sandbox_Test.unity` и `Assets/_Game/Scenes/Dev_GardenTrial.unity`.
   - Убедиться, что для всех трёх игровых сцен (`Zone_01_Shore`, `Zone_02_House`, `Zone_03_Tower`) в итоговой сборке корректно работают переходы `SceneLoader.Request(...)`, включая возврат `Zone_03_Tower → Zone_01_Shore` в эпилоге Б (`TASK-40`).
3. **Сценарий сквозной приёмки в standalone на втором ПК (вне Unity Editor):**
   - Распаковать/запустить именно переданный билд на **чистой пользовательской папке сохранений** (или с предварительным удалением старого `save_slot_0.json` для первого чистого прогона).
   - Зафиксировать точную ревизию Git (`git rev-parse --short HEAD`) и версию Unity (`6000.7.0f1`).
   - Пройти от `MainMenu`:
     1. Проверить отсутствие `Продолжить` при отсутствии слота (чистый старт), настройки языка `RU ↔ EN`, `270p`/`360p`, звук.
     2. Пройти игру до **первой концовки (А — «Искупление»)**, проверяя `Q` в садах (`Zone_02_House`) и у окна/чердака (`Zone_02_House`), затем вернувшись в `MainMenu` — проверить поведение `Продолжить` после эпилога (изолированное завершение, без отката в Пролог или случайного сброса в выбор).
     3. Проверить `Continue` на чекпоинте в процессе прохождения (перезапуск `.exe`, нажатие «Продолжить» в `MainMenu` — восстановление точной зоны и шага) и отдельно на ветке Б: **переход с причала (`Zone_03_Tower`) по отливу обратно в `Zone_01_Shore`**, проверка `Continue` в эпилоге Б (без повтора Пролога и без второго ключа) до титра **«Побег»**.
     4. Проверить переключение языка **RU ↔ EN** прямо в игре и в меню в standalone-сборке.

### Состояния, флаги и сохранения

- В standalone проверить путь `%USERPROFILE%\AppData\LocalLow\...\save_slot_0.json` и `Player.log`:
  - Чистый старт без слота → `New Game` → сохранение создаётся корректно.
  - После эпилога (А или Б) нажатие `Continue` (если доступно) или повторный запуск не запускает заново Пролог из хижины эпилога и не ломает состояния следующей `New Game`.
  - В конце проверки очистить/удалить тестовые слоты из временного каталога, если передаётся архив, и убедиться, что в репозитории нет `save_slot_0.json`.

### Локализация (RU / EN) и контент

- В standalone проверить наличие всех локализованных шрифтов/текстур (`LocalizationStrings.asset`, `LocalizationTextures.asset`) в билде (чтобы ни один текст или текстура `T_BurnedLetter_*`, `T_Farewell_Front_*`, `T_Photo_Ashwick_*` не потерялась из-за stripping или невключённых ресурсов).

### Ограничения, краевые случаи и что не сломать

- **Не затирать чужую сборку:** перед запуском `BuildWindows64` проверить, есть ли уже сборка в `Build/Windows_x64/` или `Builds/`, и перенести/положить новый билд в отдельную именованную папку/архив.
- **`BuildOptions.StrictMode`:** сборка должна пройти с `0` ошибок компиляции и `0` ошибок `BuildReport` (и проверкой, что нет редакторских `#if UNITY_EDITOR` протечек в runtime-скриптах).
- **`Player.log` на втором ПК:** проверить полный файл `Player.log` после завершения обеих веток — `0` `Exception`, `0` `NullReferenceException`, `0` `Shader error`, `0` пропущенных ассетов/сцен.

## Что сделать (подробный чек-лист)

- [ ] **Подготовка и проверка конфигурации сборки:**
  - [ ] Отдельно согласовать состав Windows-сборки. Пока F2 и счётчик FPS доступны только в редакторе. Если команда решит включить их в релиз, добавить выключенную по умолчанию опцию «Показывать FPS и время кадра» и проверить её вместе с F2.
  - [ ] Зафиксировать точную Git-ревизию и версию Unity (`6000.7.0f1`).
  - [ ] Проверить `ProjectSettings/EditorBuildSettings.asset` и `ReleaseBuildPipeline.cs`: включены `MainMenu`, (при необходимости `Bootstrap`), `Zone_01_Shore`, `Zone_02_House`, `Zone_03_Tower`; **исключены** `SampleScene.unity`, `Sandbox_Test.unity` и `Dev_GardenTrial.unity`.
  - [ ] Собрать Windows x64 билд через `Tools → Mist & Echo → Build → Build Windows x64` (или CLI `-batchmode -quit -executeMethod MistAndEcho.Editor.ReleaseBuildPipeline.BuildWindows64`) в отдельную папку вне Git, не заменяя чужую сборку.
- [ ] **Проверка в standalone на втором ПК (вне Unity Editor):**
  - [ ] Запустить собранный `.exe` на втором ПК с чистым состоянием сохранений; проверить `MainMenu` и корректную инициализацию сервисов.
  - [ ] Пройти полностью от меню до титра **«Искупление» (А)** и до титра **«Побег» (Б)** без блокировок.
  - [ ] Проверить `Continue` в процессе прохождения, возврат в `Zone_01_Shore` в ветке Б (без повтора Пролога), изоляцию `Continue` после завершения эпилога и `New Game` после эпилога.
  - [ ] Проверить работу `Q` в затопленных садах и у окна в `Zone_02_House`, а также переключение `RU ↔ EN` в standalone.
- [ ] **Отчётность и чистота репозитория:**
  - [ ] Приложить к результату: точный путь/имя архива сборки, полный `Player.log` (с подтверждением `0` новых ошибок/исключений), таблицу фактических длительностей по главам и список мелких замечаний (если есть).
  - [ ] Выполнить `git status`: убедиться, что в Git нет бинарников (`Build/`, `Builds/`, `*.exe`, `*.dll`), `Library/`, `Temp/`, пользовательских `save_slot_0.json` и незакоммиченных `.meta`-файлов.
  - [ ] Убедиться, что [[LEGACY-16_Full_Playtest_Softlock_Audit_And_Win64_Build|LEGACY-16]] остаётся нетронутым отчётом исходного среза.

## Автотесты и верификация

- **Pre-build проверка в Unity Editor:**
  - Перед сборкой прогнать `EditMode` + `PlayMode` после финального коммита.
  - Проверить `BuildReport.summary.result == BuildResult.Succeeded` и `totalErrors == 0` при `BuildOptions.StrictMode`.
- **Post-build верификация standalone (`MistAndEcho.exe`):**
  - Проверка `Player.log` по пути `%USERPROFILE%\AppData\LocalLow\<CompanyName>\Mist & Echo\Player.log`: отсутствие `Exception`, `Error`, `MissingReferenceException`, `Shader error` на протяжении обеих веток и всех переходов сцен.
  - Проверка `Application.CanStreamedLevelBeLoaded`: `SampleScene`, `Sandbox_Test`, `Dev_GardenTrial` недоступны в билде; `MainMenu`, `Zone_01_Shore`, `Zone_02_House`, `Zone_03_Tower` загружаются без рывков.

## Приёмка (Definition of Done)

- [ ] Напарник запустил именно эту сборку и завершил обе ветки без блокировок и новых ошибок в Player.log. LEGACY-16 остаётся отчётом исходного среза.
- [ ] Выполнены применимые [[09_Svet_v_okne#Как закрыть карточку|общие проверки]]. Результат записан ниже.

## Результат проверки

**[[Два прохождения до титров — 2026-12-21|Прогон 21.12]] · `cf6afaf` + локальные изменения.** Сборка не проводилась. `ReleaseBuildPipeline.cs:31` явно добавляет оба стенда в список поставки. Одной правки EditorBuildSettings недостаточно; проверить состав готового Win64.

| Дата и ревизия | Вход и действия | Фактический результат | Что осталось и кому передано |
| --- | --- | --- | --- |
| — | — | --- | — |
| 17.12.2026 · b0729f2 + локальные · B | Проверка/план, не игровой прогон; [[Фазы 7–9 — передача 2026-12-17 B]] | Проверены папки билдов и отличие по SHA-256 globalgamemanagers. Ни новой сборки полного маршрута, ни раздачи не делали. | Сначала закрыть 34 и провести обе ветки на одной утверждённой Win64 у напарника. |
