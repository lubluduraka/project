---
title: "TASK-06 — Подобрать и интегрировать бесплатные 3D-ассеты под туманный стиль"
tags:
  - task
  - phase-3
status: review
owner: dev-2
phase: Phase 3
area: art
priority: 2
phase_doc: "[[Phase_3_Atmosphere_Audio_UI]]"
---

# TASK-06 — Подобрать и интегрировать бесплатные 3D-ассеты под туманный стиль

> [!note] Сверка с проектом 16.12.2026
> В репозитории собраны все 22 префаба пропов (`PF_*`), `PF_Rye_Visual`, 3 NPC (`PF_Fisherman`, `PF_Neighbour`, `PF_Keeper`), `SM_LighthouseTower`, `SM_Pier`, `SM_Scarecrow`, `SM_ColdLighter`, оба ключа, `AC_Rye.controller` с 15 кастомными Humanoid-анимациями из Blender (`Jump` отключён по TASK-03) и таблица в `02_Art_Bible.md`; вес `Assets/_Game/Art/Models/` составляет `13.8 MB < 15 MB`. Задача остаётся `in-progress`, так как `Task06AssetPackEditModeTests.CuratedAssetPack_PassesFullArtBibleAndCompactBudgetValidation` сейчас падает из-за `_Smoothness` `0.24–0.42` на материалах `Assets/_Game/Art/Materials/AshwickProps/` (вне порога палитры `0.05–0.20`).

> [!example] [[07_Art/Field_01/Ashwick_Field_01|Поле у Ashwick · рендеры и список моделей]]
> Собраны девять моделей в Blender, включая пугало и отдельного ворона. До экспорта выбрать варианты вместе.

## Контекст

Чтобы бесплатные модели из интернета и сгенерированные/смоделированные пропсы не выглядели как «винегрет из стора», в [[02_Art_Bible]] зафиксировано правило одного шейдера (`URP/Lit` в единой приглушённой палитре, `Smoothness 0.05–0.2`) и компактного бюджета в Git.

> [!note] Что уже подготовлено в репозитории
> - Автоматический импортёр `Assets/_Game/Scripts/Editor/PaletteModelImporter.cs` (отключает embedded камеры/свет, сжимает меши, переводит слоты материалов на палитру `M_*.mat`, настраивает `Characters/*` в `Humanoid`).
> - Сборщик и валидатор пака `Assets/_Game/Scripts/Editor/AssetPackBuilder.cs` + EditMode-тест `Task06AssetPackEditModeTests`.
> - Базовые `.fbx` модели уже лежат в `Assets/_Game/Art/Models/` (`SK_Rye_Base.fbx`, `SM_KeroseneLantern.fbx`, `SM_BurnedLetter_Part1.fbx`, `SM_BurnedLetter_Part2.fbx`, `SM_CipherBox.fbx`, `SM_BoatWreck.fbx`, `SM_BurnedHouseRuin.fbx`, `SM_UtilityPole.fbx`, `SM_FenceSection.fbx`, `SM_WoodPlanks.fbx`, `SM_Rock_A/B.fbx`, `SM_GrassTuft_A/B.fbx`, `SM_LanternPost.fbx`, `SM_Crow.fbx`).

## Порядок работы и зависимости

**До скачивания** показать команде 2–3 варианта со ссылками, скриншотами и условиями использования. Дождаться явного выбора по [[00_AI_Hub]]. Сначала проверить уже имеющиеся FBX. Сравнить силуэт Rye на фоне тумана и читаемость одного пропа с игровой камеры. Зафиксировать решение команды до массовой замены.

Согласовать очередь изменений `Player.prefab` с авторами инвентаря и шагов. Существующие префабы обеих половин письма должны сохранить локализованные текстуры и ссылки после повторной сборки.

## Какие файлы и сцены можно трогать

- `Assets/_Game/Art/Animations/` для клипов и контроллера, `Assets/_Game/Tests/EditMode/Task06AssetPackEditModeTests.cs` для проверки пака.
- `Assets/_Game/Art/Models/` (`Characters/`, `Environment/`, `Props/`, `Wildlife/`)
- `Assets/_Game/Art/Materials/` (только общие материалы палитры `M_*.mat`, без дублирования стоковых материалов)
- `Assets/_Game/Prefabs/Props/` и `Assets/_Game/Prefabs/Player/`
- `Assets/_Game/Scripts/Editor/AssetPackBuilder.cs` и `PaletteModelImporter.cs`
- `vault/02_Art_Bible.md` (дополнение ссылок и таблицы при замене моделей)

## Что сделать (подробные шаги)

### 1. Сборка префабов и валидация текущего пака (`AssetPackBuilder`)
- [x] Открыть Unity Editor и запустить **`Tools → Mist & Echo → TASK-06 → Reimport Models & Build Prop Prefabs`**, чтобы сгенерировать недостающие префабы в `Assets/_Game/Prefabs/Props/` (`PF_KeroseneLantern`, `PF_LanternPost`, `PF_CipherBox`, `PF_BoatWreck`, `PF_BurnedHouseRuin`, `PF_UtilityPole`, `PF_FenceSection`, `PF_WoodPlanks`, `PF_Rock_A/B`, `PF_GrassTuft_A/B`, `PF_Crow`) и `PF_Rye_Visual.prefab`.
- [x] Проверить, что `SM_BurnedLetter_Part1.fbx` и `SM_BurnedLetter_Part2.fbx` также учтены в `AssetPackBuilder` (либо пропустить валидацию для `PF_BurnedLetter_Part1/2` с `M_BurnedLetter_Paper`), чтобы **`Task06AssetPackEditModeTests.CuratedAssetPack_PassesFullArtBibleAndCompactBudgetValidation`** проходил полностью (`Passed`, 0 ошибок).

### 2. Персонаж (VRoid / `SK_Rye_Base`) и 5 анимаций Mixamo
- [x] Определиться с финальным силуэтом главного героя Rye (оставить доработанный `SK_Rye_Base.fbx` или экспортировать модель из **VRoid Studio** `.vrm` → Blender → `.fbx` в `Assets/_Game/Art/Models/Characters/` с тёмным пальто `M_HeroPrimary` и светлыми акцентами `M_HeroSecondary`).
- [ ] Скачать с **Mixamo** (или CC0-пака Quaternius) 5 базовых анимаций (`FBX for Unity`, `Without Skin`, галочка **`In Place`** для `Walk` и `Run`):
  1. `Idle` (спокойная стойка)
  2. `Walk` (размеренный шаг по туману)
  3. `Run` (лёгкий бег на `Shift`)
  4. `Jump` (прыжок + приземление)
  5. `Interact` (короткий жест рукой для диалога/осмотра/подбора)
- [ ] Настроить `AnimatorController` (`AC_Rye.controller` в `Assets/_Game/Art/Animations/`) с параметрами `Speed` (float), `IsGrounded` (bool), `Jump` (trigger), `Interact` (trigger) и плавными переходами (`Transition Duration 0.12–0.18s`).
- [x] Подключить визуал и `Animator` внутрь `Assets/_Game/Prefabs/Player/Player.prefab` (не ломая `CharacterController`, `ThirdPersonMover` и `InteractionSensor`), добавить лёгкий скрипт-синхронизатор `PlayerAnimationBridge.cs` (`Speed = mover.CurrentHorizontalSpeed`, `IsGrounded = mover.IsGrounded`).

### 3. Точечная доукомплектация пропов и окружения (Quaternius / Poly Pizza / Poly Haven)
- [x] **При добавлении моделей из Poly Haven (гибридное правило):**
  - Скачивать только разрешение **1K** (никаких `.blend` и 4K/8K-текстур в Git!).
  - В открытом **Blender** (через подключённый аддон MCP или вручную) уменьшать геометрию модификатором `Decimate` до low-poly силуэта (`500–2500` треугольников для крупных пропов), выставлять пивот по низу-центру `(0, 0, 0)`, применять `Scale/Rotation` и экспортировать `.fbx` в `Assets/_Game/Art/Models/`.
- [x] Подготовить недостающие сюжетные модели (в Blender или из CC0-паков `Quaternius` / `Poly Pizza`):
  - **Пугало (`PF_Scarecrow`)** — силуэтная фигура для поля в Зоне 1 (с местом под посадку `PF_Crow`).
  - **Холодная металлическая зажигалка (`SM_ColdLighter` / `PF_ColdLighter`)** — крупный проп с откидной крышкой и фитилём `AccentWarm` для осмотра в инвентаре/финале.
  - **Старые ключи (`SM_RustyKey` / `PF_RustyKey`)** — 2 варианта силуэта (ключ от сарая в Зоне 1, ключ от чердака/подвала в Зоне 2).
  - **Маяк / Колокольня (`SM_LighthouseTower`)** и **причал** — доминанта Зоны 3 на горизонте.
  - **2–3 силуэтных NPC** (Рыбак-отшельник в дождевике, Старая соседка, Смотритель маяка) — перекрашенные в `HeroPrimary`/`TimberDark`/`HeroSecondary`.
- [x] Запрещено импортировать в проект лишние демо-сцены сторонних паков — переносить **только нужные `.fbx` и максимум 1K-текстуры**.
- [x] Дополнить список использованных источников и моделей в [[02_Art_Bible]].

## Definition of Done (проверка)

- [x] Все `.fbx` модели в `Assets/_Game/Art/Models/` переведены на материалы палитры из [[02_Art_Bible]] (никаких `Default-Material` или глянцевого пластика)
- [x] Суммарный вес `Assets/_Game/Art/Models/` остаётся компактным (`< 15 MB`), в папке нет демо-сцен и текстур крупнее `1024×1024`
- [x] EditMode-тест `Task06AssetPackEditModeTests` (включая `CuratedAssetPack_PassesFullArtBibleAndCompactBudgetValidation`) проходит полностью (`0` ошибок)
- [ ] Главный герой в `Player.prefab` воспроизводит анимации `Idle`, `Walk`, `Run`, `Jump` и `Interact` в Play Mode без проваливания под землю и сломанного рига

## Результат проверки · шаг 0

15–16.12.2026 · Unity 6000.7.0f1 · `e569d4c` и локальные правки · [[step 0|Общий отчёт и сценарий приёмки]]

В отдельной копии AssetPackBuilder.BuildAndValidateBatch успешно пересобрал 58 моделей. Снижена гладкость пяти материалов AshwickProps, все 14 тестов пака прошли. В [[02_Art_Bible]] добавлены состав, происхождение и объём. Пункты 4, 5 и 14 содержат старые требования Mixamo и Jump. По выбору команды применён Blender, 15 клипов без прыжка согласно TASK-03. Старую формулировку не отмечал выполненной. Для пункта 7 подтверждены исходники 1K, историю модификаторов Blender не подтверждал.
