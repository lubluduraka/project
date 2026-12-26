# Veil I–IV · Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Перенести проверяемые улучшения из тестовой копии в актуальную сцену, закрыть оставшиеся дефекты и пройти путь от письма до водной станции.

**Architecture:** Изолированная копия свежих исходников, трёхстороннее сравнение с исходной и изменённой копиями прошлого прогона. Изменения сцены — по объектам и полям, новые ассеты вместе с метаданными, общий код — по функциям. Выход каждого этапа — работоспособная сцена, журнал и новые кадры, а не только компиляция.

**Tech Stack:** Unity 6000.7.0f1, Built-in RP, Input System, UI Toolkit, AudioMixer, Blender.

**Spec:** [Согласованный подход и границы](../specs/2026-12-26-veil-transfer-design.md) · [ведомость исходных записей](../../veil-audio-replacements.md).

## Global Constraints

- Корень `D:/verit`; `live=project/stilstill-reborn`, `base=pass-01a2af50/backup`, `donor=pass-01a2af50/test`, `snapshot=veil-baseline-20261226-uPxSya`. Для прогона создать отдельный `veil-integration-20261226/work` из актуальной версии, без Library/Temp. Если занят, выбрать новый каталог. Пути ниже относительно `work/Assets`, `N` означает `_Game/Scripts/Narrative`, `P` — `_Game/Scripts/Player`.
- Не трогать `mechanics.json`, не менять схему сохранений, не отключать проверки ради зелёного лога. Не собирать плеер, не переключать ветку, не включать в коммит чужие изменения. Снимки этапов вместо автокоммитов.
- Не генерировать предметы и постройки из примитивов C#, шум/синус в скриптах или новый UI на OnGUI. Не пересобирать сцену целиком через `Chapter01Builder`. Новые геометрические модели и правки существующих — Blender. Модели Poly Haven брать из `UnityProps/PolyHaven`. Только проверенные права на записи; отдельно отметить недостающие оригиналы.
- Маршрут `Editor/Journey.cs` дополняет, а не заменяет просмотр реальной игры. `RebornChecks.Route` в копии: `Unity.exe -batchmode -projectPath D:/verit/veil-integration-20261226/work -executeMethod RebornChecks.Route -logFile D:/verit/veil-integration-20261226/stage-N.log`. Не применять `-nographics` или ранний `-quit`. Проверять код возврата, `I-IV WALK PASS`, `REBORN PLAY PASS` и все ошибки, а не только последнюю строку. До следующего этапа сохранять `Logs/Camp` отдельно от предыдущих результатов.
- При каждом этапе дополнительно запускать обычный Unity Editor в Play Mode с временным слотом до `Awake` главы; проверять Game View, а не только `Camera.Render`: в batch пропускаются части UI и аудио. Вручную просмотреть свежие кадры и ошибки. Если проверка недоступна, фиксировать ограничение, не закрывать критерий. MCP не видит открытый редактор на момент аудита; основной редактор не закрывать.

## Review Focus

1. Контакт на краю мебели пропадает на один физический кадр — взаимодействие завершается один раз, но не через стену.
2. Сохранение восстановлено посередине кассеты — индекс, пауза и ответ Норе согласованы, нет двойного голоса.
3. В переходе Walk/Jog два события одной ноги — слышен один контакт; в воздухе нет звука.
4. Материал заменён или объединён — ракурсы дороги и арки, свет и интерактивные детали не потеряны.
5. Смена размера и повторное открытие меню — один HUD, без повторных подсказок и перекрытий субтитров.

---

### 1. Взаимодействия, камера, прохождение

**Files:** `Scenes/Chapter01_Veil.unity`, `P/ThirdPersonMover.cs`, `P/SimpleFollowCamera.cs`, `P/MemoryFlashController.cs`, `_Game/Scripts/Interaction/InteractionSensor.cs`, `N/{SchoolChapter,SchoolChapter.Actions,SchoolChapter.Visuals,CampChapter.Actions,CampChapter.Visuals,ChapterOneController,ChapterOneController.Hud}.cs`, `Editor/{Journey,RebornPlayChecks,CampChecks,SchoolChecks,VeilChecks}.cs`.

**Interfaces:** `ThirdPersonMover.InteractHeld`, `InteractDown`, `IsGrounded` → bool; `InteractionSensor.WithinReach(Collider, Transform)` → bool; `ActionProgress`, `SpanProgress` → float 0..1; `ChapterOneController.RefreshHud()` → void.

- [ ] Перенести в копию только маршрут и его подключение. Отделить зависящие от HUD/карты кадры от базового теста. Проверить `CheckpointSaveProbe.TestSavePath` до загрузки сцены, очистить флаг `Spine` после чтения. Исключить `Place`, прямую запись позиции героя, выдачу предметов и флагов в маршруте. На исходнике зафиксировать неуспех отдельных проверок `Check(c.mover.WalkSpeed == 2f && c.mover.SprintSpeed == 4.2f, "pace")`, `Check(c.IsNoteOpen && Has("LetterRead"), "bench")`, `Check(!c.sensor.WithinReach(behindWall, behindWall.transform), "LOS")` после введения соответствующего API. Проверить намеренный отпуск E, ввод во время подхода и кромку на y=0,33.
- [ ] Свести решение о земле к результату последнего движения и проверке опоры нормалью. Сохранять закреплённую цель при кратком провале контакта до предельного времени; при стене, уходе, новом движении, открытом меню и истечении времени завершать корректно и давать понятный отклик. Не засчитывать действие в падении. Удержание начинать у цели, без сброса на 0,29/0,43 с анимации. Клавиши читать из действий; формировать одну подсказку для E либо Q+E, отдельно обновить клоны Copybook/FallenToken. Перенести минимальный Toolkit HUD сейчас, без двойной отрисовки.
- [ ] Проверять `SchoolChapter.Inspect(SchoolPoint)` на доступность, дальность и видимость, немедленно показать Graduates. Перенести размеры L13/L14/L16/L18, убрать пустую запись материала MainMenu. В сцене выставить 2/4,2 м/с, у парты −0,6 м и 11°, сгладить камеру под навесом. Восстановить приоритет сюжетных флагов в `UpdateObjective()`, проверить возврат от моста, финальный титр I по следующей главе и Q в лагере.
- [ ] Перенести физическое заполнение Hearth у (230,183), проверить зазор по краям при `stepOffset=0,16`. Проверить обе секции Rail из донора (`10418961`, `2041636714`), освободить подход со стороны костра, не обходя Q6. Перенести 8 сдвигов `Ravine lip`, проверить проход в обе стороны и добавить естественные ориентиры из готовых ассетов.
- [ ] Выполнить прогон 1. Помимо полного маршрута проверить `Check(Has("SchoolTokenRecovered") && Has("SchoolGateOpen"), "school")` и доступ к пирсу до/после решения. Просмотреть остановку, парту, двор, овраг, костёр, причал и титр. Сделать снимок этапа.

### 2. Звук и события ног

**Files:** `_Game/Resources/{Footsteps,Veil.mixer,Chapter01,CampAudio/ru}`, `_Game/FootstepCredits.txt`, `_Game/{Dirt,Grass,Gravel,Stone,Water,Wood}.physicMaterial`, `_Game/Characters/Ashfall/{Walk,Jog}.anim`, `P/{FootstepFoley,AshfallAnimation}.cs`, `N/{VeilAudio,ChapterOneSound,ChapterOneController,CampChapter.Audio,CampChapter.Dock,SchoolChapter,SchoolChapter.Audio,SchoolChapter.Actions}.cs`, `_Game/Scripts/UI/{SettingsManager,MainMenuController}.cs`, `Scenes/Chapter01_Veil.unity`, `Editor/Journey.cs`.

**Interfaces:** `AshfallAnimation.BootContact(int left)` → `FootstepFoley.Contact(bool isLeft)`; `VeilAudio.Route(AudioSource, string)`, `Space(float seconds)`, `Receiver(AudioSource, bool)` → void.

- [ ] Зафиксировать исходное отсутствие событий, отдельных шин и банков: `Check(clip.events.Count(e => e.functionName == "BootContact") == 2, clip.name)`; `Check(Resources.LoadAll<AudioClip>("Footsteps/" + id).Length >= 5, id)` для шести поверхностей. Отсутствие записей — открытый дефект, не дублировать клипы для теста.
- [ ] Перенести сверенные OGG с атрибуцией, материалы и ссылки на коллайдерах, дополнить Gravel и Water там, где они физически существуют. Разметить мост, доски и пол сарая. Следовать ведомости замены WAV, включая внесценовые вызовы `Fx`. При отсутствии комплектующих фиксировать отсутствие отдельно, не выдавать бетон за мокрую брусчатку.
- [ ] Перенести события и получателя одним изменением, убрать счётчик дистанции, исключить удвоение на смешивании, варьировать питч/громкость, использовать тихий слой экипировки. Проверить материал по попаданию под стопой, а не координатам героя.
- [ ] Перенести микшер с Master/Music/SFX/Voice/Ambience и Room Send/Receive. У донора экспонирован RoomDecay, не полагаться на отсутствующие MasterVol/MusicVol/SFXVol. Согласовать регуляторы меню и шины без двойного умножения. Проверить времена реверберации лес/дом/школа/сарай 0,38/0,65/1,8/1,15 с. Общий радиоэффект 380–3400 Гц, тихая сатурация и записанный PTT для Норы и кассеты; голос Даниэля остаётся чистым. Музыка по открытиям, вызовам, переходам, с понижением под речь. Отдельно отметить недостающие оригинальные треки.
- [ ] Загружать текущую и следующую реплику лагеря асинхронно, не загружать весь банк в Start. Проверить отсутствие повторных запросов и пропуска первой реплики при медленной загрузке, возобновление `campTapeStep` и ответ Норе. Прогон 2: журнал событий, материалы, пауза/возобновление, слышимость переходов, кадры каждой поверхности. Сохранить результат.

### 3. Даниэль

**Files:** `_Game/Characters/Ashfall/{Ashfall.controller,Ashfall.png,Idle.anim,Walk.anim,Jog.anim,Pickup.anim}`, `P/AshfallAnimation.cs`, `N/SchoolChapter.Visuals.cs`, `Editor/Journey.cs`.

**Interfaces:** параметр Animator `Speed` в м/с; сохранить `BootContact(int)`, `Reach`, `Cancel`, `Complete` и доступ к целевой точке сенсора.

- [ ] До переноса проверить пороги `Check(thresholds.SequenceEqual(new[]{0f,2f,4.2f}), "locomotion")`. Снять анфас, профиль, старт, разворот и остановку.
- [ ] Взять Blend Tree, плавный наклон и постановку ног с учётом фактического типа рига. Не требовать Humanoid IK от Generic. Исключить двойное управление рукой со школьным IK, проверить отмену Pickup. Дополнить старт, торможение, поворот, осмотр, чтение, рацию и прислушивание Q; дополнительные клипы авторить в Blender или брать с совместимой лицензией. Проверить руки Idle, моргание и взгляд; сравнить текстуру донора, скорректировать лицо и кисти без изменения UV чужих деталей.
- [ ] Прогон 3: тест переходов Walk/Jog в обоих направлениях, по два чередующихся контакта за цикл, нет событий в покое/воздухе. Просмотреть серию кадров на ступенях, мосту и при чтении, сверить стопу со звуком. Сохранить результат.

### 4. Свет, предметы, композиция

**Files:** `Scenes/Chapter01_Veil.unity`, `../ProjectSettings/{QualitySettings,ProjectSettings}.asset`, `Shaders/{VeilFilm,VeilMatte,VeilSky}.shader`, `_Game/Resources/Chapter01/BridgeWater.shader`, `P/VeilFilm.cs`, `N/{ChapterOneAtmosphere,CampChapter.Visuals,ChapterOneController}.cs`, `_Game/Data/Chapter01/{VeilRoute.png,Materials/Veil_Interior.mat}`, `Editor/{CampBuilder,CampBuilder.Dock,CampBuilder.Terrain,VeilCentre,VeilDetails}.cs` (аудит генераторов без их запуска).

**Interfaces:** `ApplyAtmosphere(float echoBlend)`, `UpdateLight()` и `VeilFilm.SetEffects` с одной силой Q во всех зонах.

- [ ] До изменений снять одинаковые точки Gamma/Linear и Q off/on. Сохранить `PolyHaven_Dressings` (корневой Transform 1138387830), `LanternWarmGlow`, `Living_OilLamp_Light`, отключённые детали старых часов, отделки и CampLitter. Сцена live добавляет 128 сериализованных записей относительно base, донор — 360. Не подменять список SceneRoots. Проверить материал, трансформ и дубли предметов пространственно, а не только по fileID.
- [ ] Выбрать режим после калибровки материалов и сравнения кадров. Trilight, VeilSky, тени High/60 м, MSAA 2×/4×, 6–8 источников. Смягчить Dusk и обесцвечивание, шум только при Q. Реальные пятна ламп, сигнал рации, плавное затухание 23–43 м, дождь вытянутыми струями с редкими брызгами; общая янтарная виньетка, пыль и импульс Q.
- [ ] По локациям: карта и траектория LastBus с фарами/габаритами; скамья площади; обои, плинтус, текстиль и рисунок дома; штукатурка, плакаты и детали парт; вывески, 4 списка, пустая доска и CampSoil; канаты, фронтоны, плафоны, окна и наличники, причал, вода, камыш. Использовать существующие префабы/Blender; отсутствующие модели и карты перечислить с местом установки. Не включать готовый StaticCamp до сверки состава геометрии.
- [ ] Прогон 4: `Check(GameObject.Find("PolyHaven_Dressings") != null, "live dressing")`; проверить все местные fileID и ссылки, сравнить дорогу, арку, интерьер, школу, лагерь, дождь и Q. Сохранить результаты сравнения.

### 5. Интерфейс, постановка и производительность

**Files:** `N/{ChapterOneController.Hud,ChapterOneController,NotebookReader,NotebookView,CampChapter.Q6,CampChapter.Visuals,CampChapter.Audio,SchoolChapter.Visuals}.cs`, `_Game/UI/MainMenu/MainMenu.uss`, `_Game/Scripts/UI/MainMenuController.cs`, `Shaders/VeilMatte.shader`, `_Game/Data/Chapter01/Camp/StaticCamp.asset`, `Editor/{Journey,CampChecks}.cs`.

**Interfaces:** единственный `chapter-hud` под `MainMenuController.Root`, `CampChapter.Validate(string,string)` и существующие флаги `CampTapeHeard`, `NoraNameRestored`, `Chapter5Ready`.

- [ ] На трёх разрешениях до и после повторного открытия меню: `Check(host.Root.Query<VisualElement>("chapter-hud").ToList().Count == 1, "HUD")`. Проверить перекрытие длинных субтитров и подсказок, F5/F9 на временном слоте и один заголовок разворота 17–18.
- [ ] Свести HUD, прогресс, статус, бейдж и субтитры к Toolkit, исключить дубли и не мешать меню. Сгладить рыбу Q6, смягчить янтарь, границу и футер меню, кадр меню, фон письма и поля подписи. Сохранить почерк блокнота, добавить навигацию и поздние скетчи.
- [ ] Сверить RU/EN для CBA, AC.U и L20. Не оставлять противоречащую озвучку. Паузы 0,4–1 с сверх реальной длительности записи, без сложения соседних пустых строк и с сохранением индексов. Добавить минимум два разных события на переходах, не дублируя существующий крик вороны и не перебивая диалог. Проверить повторный проход и восстановление сейва.
- [ ] Снять замеры рендереров, батчей, коллайдеров и аллокаций. Объединять только неизменяемые объекты с совместимыми материалами и коллизиями; исключить мост, Q, интерактивы и анимированные детали. Не переносить запечённую геометрию донора при расхождении состава. Исключить повторное клонирование школьных мешей, проверить качели и улики.
- [ ] Прогон 5: Q6 `Check(total == 54 && passes == 1, "Unique solution")`, HUD 1280×720, 1920×1080, 2560×1440, кассета → ответ Норе → `Check(Has("Chapter5Ready"), "end")`. Проверить кадры и замеры в одинаковых точках.

### 6. Передача результата

- [ ] Повторить непрерывный маршрут I–IV с вводом и без телепортов, проверить консоль и сопоставить скриншоты каждого этапа. Отдельно указать автопроход и живой просмотр, не подменять один другим.
- [ ] Сравнить live со snapshot повторно. Перенести только проверенные файлы и `.meta`, не перетирать новые изменения пользователя или несохранённую открытую сцену. Проверить эквивалентность перенесённых данных, коллизии GUID, потери ссылок и финальный журнал. Не трогать vault и исходный donor.
- [ ] Отдать `project/docs/veil-integration-report.md`, свежие кадры и обновлённую ведомость. Если исходная visual-scorecard не найдена, отмечать предложенные оси как рабочие: композиция, свет и цвет, материалы, цельность окружения, герой в движении, читаемость UI. Для каждой — кадр и оценка с основанием, целевой минимум 4/5, не ставить балл непроверенному.
