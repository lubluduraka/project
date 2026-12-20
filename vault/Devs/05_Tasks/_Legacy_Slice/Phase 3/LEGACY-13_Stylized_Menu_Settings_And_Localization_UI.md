---
title: LEGACY-13 — Стилизованное меню, настройки (громкость, чувствительность, язык)
  и пауза
summary: Стилизованное меню, настройки (RU/EN) и пауза
legacy_id: TASK-10
slice: legacy
chapter: Исходный срез · Phase 3
phase: Phase 3
sprint: 0
sequence: 13
status: review
owner: me
ai_mode: ai-with-review
scene_lock: MainMenu + UI
priority: 2
area: ui
focus_q: false
depends_on: []
source: '[[Phase_3_Atmosphere_Audio_UI]]'
phase_doc: '[[Phase_3_Atmosphere_Audio_UI]]'
tags:
- task
- phase-3
- ui
- legacy-slice
aliases:
- TASK-10
- TASK-10_Stylized_Menu_Settings_And_Localization_UI
---

# LEGACY-13 — Стилизованное меню, базовые настройки и экран паузы

## Контекст

Минималистичное, но выразительное стартовое меню и экран паузы из [[01_GDD_Concept]] и [[Phase_3_Atmosphere_Audio_UI|Phase 3]], полностью выдержанные в туманной сланцевой палитре [[02_Art_Bible]] (`ShadowCool`, `FogMist`, `HeroSecondary`, `AccentWarm`). Главное меню должно погружать в атмосферу до нажатия «Играть» (на фоне живой туманной сцены с покачивающимся светом фонаря, а не чёрного экрана), а панель настроек должна менять громкость, чувствительность камеры, язык (`ru`/`en`) и графику в реальном времени с сохранением в `PlayerPrefs`.

## Порядок работы и зависимости

Главное меню открывает игру. Пока нет сохранений из [[LEGACY-09_Zone2_Zone3_Quest_State_And_Two_Endings|LEGACY-09]], скрыть «Продолжить». Проверить запуск без файла, с рабочим чекпоинтом и повреждённым файлом. При отмене «Новой игры» сохранить прежний прогресс. Параметры ретро-рендера и звука подключить к [[LEGACY-12_Pixel_Retro_Atmosphere_And_Visual_Pass|LEGACY-12]] и [[LEGACY-14_Audio_Ambience_Footsteps_And_GameFeel|LEGACY-14]].

## Какие файлы и сцены можно трогать

- `Assets/_Game/Scripts/UI/` (`MainMenuUI.cs`, `PauseMenuController.cs`, `SettingsMenuUI.cs`, `SettingsManager.cs`, `GameSettingsData.cs`)
- `Assets/_Game/Scripts/Player/ThirdPersonCameraController.cs` (добавление публичного API `SetSensitivityMultiplier(float)` / `SetInvertY(bool)` / `SetBaseFov(float)` для живого применения настроек)
- `Assets/_Game/Prefabs/UI/` (`PF_SettingsPanel.prefab`, `PF_PauseMenuUI.prefab`, `PF_MainMenuUI.prefab`)
- `Assets/_Game/Scenes/MainMenu.unity` (или живая диорама-сцена главного меню, подключённая первой в Build Settings)
- `Assets/_Game/ScriptableObjects/Localization/LocalizationStrings.asset` (ключи меню и настроек RU/EN)
- `Assets/_Game/Tests/EditMode/` и `Assets/_Game/Tests/PlayMode/`

## Что сделать (подробные шаги)

### 1. Центральный менеджер настроек (`GameSettingsData.cs` + `SettingsManager.cs`)
- [x] Создать структуру/класс `GameSettingsData` с дефолтами и безопасным диапазоном значений:
  - **Звук:** `masterVolume` (`0.0–1.0`, по умолчанию `0.85`), `musicVolume` (`0.0–1.0`, по умолчанию `0.75`), `sfxVolume` (`0.0–1.0`, по умолчанию `0.85`).
  - **Управление и камера:** `mouseSensitivity` (`0.2–3.0`, по умолчанию `1.0`), `invertY` (`bool`, по умолчанию `false`), `cameraFov` (`45–75`, по умолчанию `55`).
  - **Язык:** `languageCode` (синхронизируется с `LocalizationService.CurrentLanguage` / `PlayerPrefs`).
  - **Графика и экран:** `fullscreenMode` (`Fullscreen` / `Borderless` / `Windowed`), `resolutionIndex`, `vSyncEnabled` (`bool`, по умолчанию `true`), `qualityLevel` (`0..2`), `pixelationEnabled` (подготовка-хук для [[LEGACY-12_Pixel_Retro_Atmosphere_And_Visual_Pass]]).
- [x] Реализовать статический `SettingsManager` (с `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` для чистых перезапусков домена):
  - `LoadAndApplyAll()`: загружает настройки из `PlayerPrefs` при старте игры (до первой сцены), применяет громкость к `AudioMixer` (формула `20f * Mathf.Log10(Mathf.Clamp(v, 0.0001f, 1f))` для `MasterVol`, `MusicVol`, `SFXVol`) + `AudioListener.volume` как безопасный фолбэк.
  - `ApplyGraphics()`: обновляет `Screen.SetResolution`, `QualitySettings.vSyncCount`, `QualitySettings.SetQualityLevel`.
  - Событие `SettingsChanged(GameSettingsData)` для мгновенного обновления активных компонентов в сцене (камера, рендер-пасс).
  - Метод `ResetToDefaults()` для кнопки «Сбросить по умолчанию».

### 2. Поддержка чувствительности и инверсии в `ThirdPersonCameraController.cs`
- [x] Добавить в `ThirdPersonCameraController.cs` методы `SetSensitivityMultiplier(float multiplier)`, `SetInvertY(bool invert)` и `SetBaseFov(float fov)`:
  - В `CinemachineInputAxisController` аккуратно запоминать базовые `Gain` осей Look X / Look Y при `Awake()` и масштабировать их на `multiplier` (а для Look Y умножать на `-1` при `invertY == true`), чтобы повторное применение не перемножало коэффициенты бесконечно!
  - Подписаться в `OnEnable`/`OnDisable` на `SettingsManager.SettingsChanged` и при старте сразу применить `SettingsManager.Current`.

### 3. Стилизованное Главное меню (`MainMenu.unity` + `MainMenuUI.cs`)
- [x] **Живой туманный 3D-фон (как в референсе):**
  - В `MainMenu.unity` собрать атмосферную виньетку без игрока-управления: статичная или плавно покачивающаяся камера смотрит сквозь плотный `FogMist (#7E878E)` на силуэт деревянного причала / столба с проводами, обломки лодки и тёплое пламя `PF_KeroseneLantern` (`AccentWarm #E89B4C`), опционально редкий падающий туман/дым.
  - Без `Default-Material` и синего неба — та же настройка `M_OvercastSkybox` + `OvercastVolumeProfile` (`ACES`, `Bloom`, `Vignette`).
- [x] **UI в стилистике `ShadowCool`:**
  - Слева (с асимметричным выравниванием, чтобы не закрывать фонарь в центре/справа):
    - Название игры **`MIST & ECHO`** (и подзаголовок в `FogMist`, шрифт с лёгким трекингом).
    - Вертикальная тонкая разделительная черта цвета `AccentWarm`.
    - Кнопки без тяжёлых рамок (полупрозрачная подложка `ShadowCool`, при наведении/выборе слева появляется янтарный маркер `AccentWarm` и плавный сдвиг текста вправо на `6–8px`):
      - **Продолжить** (`Continue` — активна и показана первой только если есть сохранение чекпоинта в `SaveSystem`, иначе скрыта/неактивна).
      - **Новая игра** (`New Game` — если есть сохранение, показывает компактное подтверждение «Начать заново?»).
      - **Настройки** (`Settings` — открывает `PF_SettingsPanel`).
      - **Выход** (`Quit` — закрывает билд, в Editor логирует выход).
  - В правом нижнем углу — мелкая подпись версии (`v0.1 MVP`) и текущий язык (`RU` / `EN`) с быстрой кнопкой переключения прямо в углу.
  - Все надписи привязаны к `LocalizedTMPText` (работает моментальный перевод всего меню!).

### 4. Экран паузы в игре (`PF_PauseMenuUI.prefab` + `PauseMenuController.cs`)
- [x] **Безопасная обработка клавиши `Esc` с `UIOverlayGate`:**
  - Пауза открывается по `Esc` (или `Start` на геймпаде) **только если** в текущем кадре стек `UIOverlayGate` пуст и не освобождался в этом же кадре (`UIOverlayGate.GetLastReleaseFrame(onUIOverlayToggled) != Time.frameCount` и `!UIOverlayGate.IsLocked(onUIOverlayToggled)`).
  - Иначе `Esc` сначала закрывает верхний оверлей (`NoteReaderUI`, `EvidenceViewerUI`, `CipherBoxUI` или `DialogueManager`), и только следующее нажатие `Esc` открывает меню паузы!
- [x] **Поведение при паузе:**
  - Вызывает `UIOverlayGate.Acquire(onUIOverlayToggled, this)` + сохраняет предыдущий `Time.timeScale` и ставит `Time.timeScale = 0f`, освобождает курсор.
  - Пункты паузы: **Продолжить**, **Настройки** (`PF_SettingsPanel`), **Загрузить чекпоинт / Рестарт зоны**, **В главное меню** (с подтверждением), **Выход**.
  - При закрытии меню паузы (или в `OnDisable`) гарантированно восстанавливает сохранённое значение `Time.timeScale` и вызывает `UIOverlayGate.Release`.

### 5. Универсальная панель настроек (`PF_SettingsPanel.prefab` + `SettingsMenuUI.cs`)
- [x] Сделать единый переиспользуемый префаб `PF_SettingsPanel.prefab`, который открывается как из `MainMenu`, так и поверх `PauseMenu` (со стеком `Back / Esc` только для панели настроек, не закрывая всю паузу сразу!).
- [x] Вкладки или чётко сгруппированные секции в стиле `ShadowCool`:
  - **Звук:** слайдеры `Общая громкость`, `Музыка / Эмбиент`, `Эффекты (SFX)` с числовым отображением `%`.
  - **Управление:** слайдер `Чувствительность камеры` (`0.2x – 3.0x`), тумблер `Инверсия оси Y`, слайдер `Поле зрения (FOV)` (`45° – 75°`).
  - **Язык:** переключатель `< Русский | English >` (вызывает `LocalizationService.SetLanguage(...)` — мгновенно переводит все UI-элементы, подсказки и текстуры документов).
  - **Экран и графика:** режим окна, разрешение экрана (`Screen.resolutions` без дублей по `width x height`), `VSync`, качество (`Low / Medium / High`), тумблер `Ретро-пикселизация` (если подключён пасс из [[LEGACY-12_Pixel_Retro_Atmosphere_And_Visual_Pass]]).
- [x] Кнопки **«Применить / Назад»** и **«Сбросить настройки»**, плюс полная навигация с клавиатуры/геймпада (`Navigation = Automatic` + выделенный первый контрол при открытии).

### 6. Локализация и автотесты
- [x] Добавить все ключи меню, паузы и настроек (`menu.*`, `pause.*`, `settings.*`) на `ru` и `en` в `LocalizationTools.cs` / `LocalizationStrings.asset`.
- [x] **EditMode (`Task10SettingsEditModeTests.cs`):** проверка сохранения/загрузки `GameSettingsData` в `PlayerPrefs`, расчёта `dB` без `-Infinity` при громкости `0`, сброса к дефолтам и переключения языка.
- [x] **PlayMode (`MenuAndPausePlayModeTests.cs`):** проверка:
  1. Открытие/закрытие `PauseMenu` по `Esc` ставит `Time.timeScale = 0` и возвращает `1` + управление камерой.
  2. Если открыта записка (`NoteReaderUI`), нажатие `Esc` закрывает записку, а **не** открывает паузу в том же кадре.
  3. Изменение `mouseSensitivity` и `invertY` в `SettingsMenuUI` корректно меняет коэффициенты `CinemachineInputAxisController` без накопительного умножения.

## Definition of Done (проверка)

- [x] Главное меню открывается на живом туманном фоне с тёплым светом фонаря; кнопки «Новая игра», «Продолжить», «Настройки» и «Выход» работают и переведены на `ru` и `en` *(автотесты пройдены; требуется визуальная приёмка в Unity Game View)*
- [x] В игре нажатие `Esc` (при отсутствии открытой записки/диалога) ставит время на паузу (`Time.timeScale = 0`) и открывает меню паузы; повторный `Esc` возвращает игру и камеру без залипания курсора *(автотесты пройдены; требуется ручная проверка курсора в живом окне Game View)*
- [x] Ползунки громкости, чувствительности камеры, инверсии Y, FOV, тумблер покачивания камеры и переключатель языка сразу применяются к игре и сохраняются между перезапусками *(автотесты пройдены; `AudioMixer` из LEGACY-14 подключён через `AudioManager` → `SettingsManager.RegisterAudioMixer`)*
- [x] Все EditMode и PlayMode тесты проходят (`0` ошибок в Console, все `.meta`-файлы в наличии)

## Результат проверки и оставшиеся шаги (2026-12-14)

**Реализовано:**
- `Assets/_Game/Scripts/UI/`: `GameSettingsData.cs`, `SettingsManager.cs`, `CheckpointSaveProbe.cs`, `MenuButtonHighlight.cs`, `MainMenuBackdropMotion.cs`, `SettingsMenuUI.cs`, `MainMenuUI.cs`, `PauseMenuController.cs`.
- `Assets/_Game/Scripts/Player/ThirdPersonCameraController.cs`: добавлен API `SetSensitivityMultiplier`, `SetInvertY`, `SetBaseFov` с однократным захватом базовых `Gain` (без накопительного умножения) и подпиской на `SettingsManager.SettingsChanged`.
- `Assets/_Game/Prefabs/UI/`: собраны `PF_SettingsPanel.prefab`, `PF_PauseMenuUI.prefab`, `PF_MainMenuUI.prefab`; `PF_PauseMenuUI` подключён верхним слоем в `PF_NarrativeHUD.prefab` (чужие сцены `Zone_01_Shore.unity` и `Sandbox_Test.unity` не редактировались).
- `Assets/_Game/Scenes/MainMenu.unity`: собрана живая туманная диорама на ассетах LEGACY-11 (`PF_Pier`, `PF_KeroseneLantern`, `PF_LanternPost`, `PF_BoatWreck`, `PF_UtilityPole` + `LineRenderer`, `PF_Crow`, `M_OvercastSkybox`, `OvercastVolumeProfile`), подключена первой в `EditorBuildSettings`.
- `Assets/_Game/ScriptableObjects/Localization/LocalizationStrings.asset` и `LocalizationTools.cs`: добавлены все ключи `menu.*`, `pause.*`, `settings.*` на `ru` и `en`.

**Проверено автоматически и визуально (Unity `6000.7.0f1`, совмещено с `LEGACY-12` и `LEGACY-11` на базе `c1f022e`):**
- Сборка `MistAndEcho.Editor.MenuAndSettingsBuilder.BuildAllBatchMode`: `ExitCode = 0`, `0` ошибок и `0` предупреждений компиляции; в `MainMenu.unity` камера переведена на `AntialiasingMode.None` под пиксельный проход `LEGACY-12`, а `SettingsManager` напрямую управляет `PixelationRuntimeSettings.SetEnabled(...)`.
- EditMode тесты: `48/48 Passed` (`failed=0`, `skipped=0`, включая `Task10SettingsEditModeTests` с проверкой синхронизации `SettingsManager` → `PixelationRuntimeSettings` и `Task09VisualPassEditModeTests` / `Task06AssetPackEditModeTests`).
- PlayMode тесты (с GPU): `49/49 Passed` (`failed=0`, `skipped=0`, включая `MenuAndPausePlayModeTests` 8/8, `PixelRetroVisualPlayModeTests` 4/4, `ThirdPersonControllerPlayModeTests` 19/19, `ShoreInventoryPlayModeTests` 2/2, `PuzzlesAndMemoryFlashPlayModeTests` 4/4, `InteractionAndDialoguePlayModeTests` 10/10, `EvidenceViewerPlayModeTests` 1/1, `RyeProof` 1/1).
- GPU-рендер ревью-проходы (1920×1080): визуально проверены `MainMenu.unity` (без сохранения / с сохранением), `PF_SettingsPanel` и `PF_PauseMenuUI` — устранены перенос заголовка, тройной наложенный свет фонаря и его клиппинг в столб, затемнение `ColorTint`-контролов, схлопывание кнопки `RU/EN` и серый текст кнопок паузы.

**Осталось для ручной приёмки (перед переводом в `done`):**
1. Открыть `Assets/_Game/Scenes/MainMenu.unity` в Unity Editor (Play Mode): вживую оценить анимацию покачивания камеры/фонаря, hover-эффекты кнопок с янтарным маркером, переключение `RU`/`EN` и навигацию клавиатурой/геймпадом.
2. Проверить вживую в `Zone_01_Shore.unity` / `Sandbox_Test.unity` открытие и закрытие паузы по `Esc` с физической мышью (отсутствие залипания курсора, плавный отклик чувствительности/FOV/инверсии Y, тумблер ретро-пикселизации и переход в `MainMenu`).
3. В [[LEGACY-09_Zone2_Zone3_Quest_State_And_Two_Endings]] и [[LEGACY-14_Audio_Ambience_Footsteps_And_GameFeel]] интеграция `SaveSystem` (`save_slot_0.json`) и `MainAudioMixer` подключена и проверена автотестами.

## Доработка по ревью (15.12.2026)

- В `PauseMenuController.cs` для кнопки «Рестарт зоны» добавлено окно подтверждения, а `RestartZoneOrLoadCheckpoint()` теперь использует чекпоинт только при совпадении сцены с текущей активной сценой (исключён тихий перенос в другую сцену из `save_slot_0.json`).
- В `GameSettingsData.cs`, `SettingsManager.cs` и `SettingsMenuUI.cs` добавлено сохранение и поиск разрешения по паре `resolutionWidth × resolutionHeight` (устойчиво к смене монитора/порядка списка) и настройка `cameraBobEnabled` («Покачивание камеры» / `Camera Bob`).
- Проверено в полном прогоне (`Unity 6000.7.0f1`, изолированная копия): PlayMode **67/67 Passed** (`MenuAndPausePlayModeTests` + `Review5PolishPlayModeTests`), EditMode **60/61 Passed** (все тесты `Task10SettingsEditModeTests` и `Review5PolishEditModeTests` пройдены; 1 стороннее падение `Task06AssetPackEditModeTests` на `AshwickProps`).

## Результат проверки · шаг 0

15–16.12.2026 · Unity 6000.7.0f1 · `e569d4c` и локальные правки · [[step 0|Общий отчёт и сценарий приёмки]]

В MainMenu изменены восемь параметров через интерфейс. Настройки звука, FOV, чувствительности, инверсии, покачивания и языка восстановлены в другом процессе Unity. Проверены пауза и вызов выхода в Editor. Остались вид меню, курсор и выход из EXE.

## Результат проверки · 16.12.2026 · меню и качество графики

Unity `6000.7.0f1`, URP, D3D11. Проверена изолированная копия `b09597d` с изменениями LEGACY-13 из `f9b2c64` и локальным обновлением `SettingsManager.cs`. Владелец `ai`, явных `depends_on` нет. Использованы работающие части LEGACY-12, LEGACY-09 и LEGACY-14, их приёмка остаётся в соответствующих карточках.

### Что изменилось в `Assets/_Game/`

- В единственной изменённой сцене `Scenes/MainMenu.unity` камера смотрит вдоль причала на маяк. Фонарь и ворона справа, заголовок «Десять секунд» и пункты слева. Использованы существующие модели, материалы и свет.
- В `Prefabs/UI/PF_MainMenuUI.prefab`, `PF_PauseMenuUI.prefab`, `PF_SettingsPanel.prefab` обновлены фон, маркер выбора, окна подтверждения, две колонки настроек, области нажатия и подгонка панели под экран. Сохранены uGUI и TextMesh Pro.
- В `Scripts/UI/MainMenuUI.cs` и `PauseMenuController.cs` добавлен плавный градиент под текстом. Главное меню сверяет рабочий слот с `SaveSystem` и доступными зонами. Неполный файл не открывает «Продолжить», при наличии файла замена требует подтверждения.
- В `Scripts/UI/SettingsManager.cs`, `SettingsMenuUI.cs` и `ScriptableObjects/Localization/LocalizationStrings.asset` подключены профили URP, подсказка о рендере и тенях, состояние ретро и перевод RU/EN.
- Обновлены `Tests/EditMode/Task10SettingsEditModeTests.cs` и `Tests/PlayMode/MenuAndPausePlayModeTests.cs`. Игровые сцены, общие настройки URP, исходные GUID и `.meta` сохранены.

### Проверка качества графики

Раньше переключатель передавал индексы 0–2 в список уровней Unity, а для Standalone доступен только PC. В исходном прогоне во всех положениях масштаб был 100%, тени до 55 м. Теперь `SettingsManager` меняет копию PC-профиля на время игры. VSync применяется после выбора профиля. Индекс Unity остаётся PC, а камера и тени меняются сразу.

| Качество | Масштаб | Кадр камеры при Game View 1920×1080 | Дальность теней | Каскады | Карта теней | Ретро при включении |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Низкое | 70% | 1343×755 | 24 м | 1 | 1024 | 270p |
| Среднее по умолчанию | 100% | 1920×1080 | 55 м | 2 | 2048 | 360p |
| Высокое | 125% | 2400×1350 | 80 м | 4 | 4096 | 360p |

Разрешения сняты с фактической цели рендера камеры в Game View. Ретро включается отдельно. При 360p различия среднего и высокого уровня менее заметны. Для сравнения мелких деталей выключить пикселизацию.

### Что подтверждено

- [x] Компиляция без ошибок. EditMode **64/64**, включая LEGACY-13 **8/8** и LEGACY-11 **14/14**. PlayMode **97/97**, включая меню и паузу **10/10**. Пропусков нет. Прежнее падение на AshwickProps не воспроизвелось.
- [x] При выборе качества через UI проверены активный профиль, параметры теней, VSync, ретро и восстановление из PlayerPrefs. В Game View проверены три размера кадра, переключение фильтра масштабирования, вид меню, паузы, подтверждений и настроек RU/EN. Кадры до и после приложены к передаче в чате.
- [x] Проверены доступность всех элементов настроек через автоматическую навигацию, наведение, возврат фокуса, отсутствие обрезанных подписей настроек, камера, Esc при открытой записке и Esc поверх настроек паузы.
- [x] В двух отдельных запусках с тестовым профилем проверены неполный слот, новая игра без файла, чекпоинт на берегу, пауза с виртуального геймпада, возврат в меню, восстановление звука, камеры, языка и графики, отмена перезаписи без изменения файла и «Продолжить» в `Zone_01_Shore`.
- [x] Проверены YAML и локальные ссылки сцены, трёх префабов и локализации. Все 53 внешних GUID разрешаются однозначно, 52 ключа меню заполнены на двух языках, 11 пар файлов с `.meta` на месте. `MainMenu` первая в Build Settings. `git diff --check` без замечаний.

В исходной и итоговой компиляции совпадают предупреждения `CS0618`, `UAC1001`, `UAL0010`, `UAL0013` вне изменённых файлов. В тестовых сценах встречаются сообщения об отсутствии AudioListener. При завершении съёмки кадров Unity сообщает о JobTempAlloc, это воспроизводилось и до правок. Новых ошибок LEGACY-13 в финальных прогонах нет.

### Ручная приёмка

1. Открыть `unity-project/stilstill` → `Assets/_Game/Scenes/MainMenu.unity` → Game View 1920×1080 → Play. Оценить движение фона и свет, поводить мышью по пунктам, пройти стрелками и Enter, переключить RU/EN справа внизу. Если мешают координаты, нажать F3. Открывать готовую сцену напрямую. Команда `Tools → Mist & Echo → TASK-10 → Build Menu, Settings & Pause UI` использует старый шаблон и может перезаписать оформление. Генератор за границами карточки.
2. Открыть «Настройки» → «Экран и графика», выключить «Ретро-пикселизация». Стрелками у «Качество графики» пройти три положения, сверить подсказку с таблицей. После каждого выбора нажать «Применить и вернуться», сравнить провода и края фонаря. Включить ретро, сверить 270p и 360p. Остановить и снова запустить Play, убедиться, что выбор сохранился.
3. С существующим слотом выбрать «Новая игра» → «Отмена» → «Продолжить». Без слота выбрать «Новая игра». В зоне нажать Esc или Start, открыть настройки, изменить громкость, FOV, чувствительность и инверсию Y. Первый Esc возвращает в паузу, второй возвращает управление. Проверить мышь, захват курсора, звук и физический геймпад. При открытой записке первый Esc закрывает только записку.
4. Проверить отмену «Перезапустить зону», затем «В главное меню» с подтверждением. В Editor кнопка «Выход» пишет сообщение в Console. На следующей отдельно запрошенной сборке Windows проверить режимы окна, разрешение, влияние VSync на частоту кадров и выход из EXE. Сборка Windows в эту проверку не входила.

Статус `review`. Оба пункта ручной приёмки в Definition of Done оставлены открытыми.
