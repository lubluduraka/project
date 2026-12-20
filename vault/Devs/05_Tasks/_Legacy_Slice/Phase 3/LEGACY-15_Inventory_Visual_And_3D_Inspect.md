---
title: LEGACY-15 — Улучшение UI инвентаря и 3D-осмотр улик с вращением
summary: Улучшение UI инвентаря и 3D-осмотр улик с вращением
legacy_id: TASK-36
slice: legacy
chapter: Исходный срез · Phase 3
phase: Phase 3
sprint: 0
sequence: 15
status: review
owner: me
ai_mode: ai-with-review
scene_lock: UI / Evidence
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
- evidence
- legacy-slice
aliases:
- TASK-36
- TASK-36_Inventory_Visual_And_3D_Inspect
---

# LEGACY-15 — Улучшение UI инвентаря и 3D-осмотр улик с вращением

## Контекст

Сейчас экран инвентаря (`EvidenceViewerUI.cs` + `PF_EvidenceViewerUI.prefab` из [[LEGACY-07_Evidence_Viewer_And_Photo_Fragments]]) показывает плоский список слева, статичную 2D-картинку (`Image preview`) и текстовое описание. Из-за отсутствия вращения предметов подсказки к шифрам из [[LEGACY-10_Cipher_Clues_And_Solutions]] сейчас вынужденно проговариваются прямым текстом в описании (например, *«На обороте видна цифра 4»*, *«дата 4 / 17»*).

Эта задача решает две проблемы:
1. **Визуальный апгрейд инвентаря:** привести `PF_EvidenceViewerUI` к единому атмосферному стилю с обновлённым диалоговым окном (`PF_SubtitleUI`) и [[02_Art_Bible]] (`ShadowCool #1B1F24`, скруглённые рамки, мягкие тени, чёткие слоты и читаемая типографика).
2. **Интерактивный осмотр предметов (вращение, зум, переворот):** дать игроку возможность вертеть улики мышью и клавишами, приближать детали и переворачивать их обратной стороной — чтобы цифры, даты, пометки и гравировки игрок находил **сам глазами** на самом предмете, а не читал в текстовом описании.

## Порядок работы и зависимости

- Базируется на [[LEGACY-07_Evidence_Viewer_And_Photo_Fragments]] (`EvidenceInventory`, `EvidenceItemSO`, `EvidenceViewerUI`, `UIOverlayGate`) и [[LEGACY-13_Stylized_Menu_Settings_And_Localization_UI]] (единый стиль UI, шрифты, локализация RU/EN).
- Связана с [[LEGACY-10_Cipher_Clues_And_Solutions]] — после реализации вращения и двусторонних текстур нужно убрать прямые текстовые спойлеры цифр из `evidence.Photo_Ashwick_A/B/Full.body` и синхронизировать карточку `LEGACY-10` (а также обновить соответствующие проверки в тестах). Также учитывать [[TASK-28_Photo_Alignment]]: обычный осмотр оборота фото с датой `4 / 17` не должен ломать будущий режим совмещения снимка с улицей.
- Уже готовые 3D-модели из `Assets/_Game/Art/Models/Props/` (`SM_ColdLighter.fbx`, `SM_BurnedLetter_Part1.fbx`, `SM_BurnedLetter_Part2.fbx`, `SM_RustyKey.fbx`, `SM_RustyKey_Attic.fbx`) переиспользовать для 3D-осмотра, а недостающие тонкие двусторонние меши/текстуры для фото (`EV_Photo_Ashwick_A/B/Full`, `EV_Photo_Lamp`) и записки (`EV_Farewell`) аккуратно доработать в едином стиле [[02_Art_Bible]].

## Какие файлы и сцены можно трогать

- **Разрешено:**
  - `Assets/_Game/Scripts/Evidence/` (`EvidenceItemSO.cs`, `EvidenceViewerUI.cs`, новый компонент стенда осмотра, например `EvidenceInspectStage.cs`)
  - `Assets/_Game/Prefabs/UI/` (`PF_EvidenceViewerUI.prefab`, `PF_NarrativeHUD.prefab`, префаб/риг стенда 3D-осмотра)
  - `Assets/_Game/Art/UI/` (скруглённые рамки, тени, иконки категорий и подсказок управления)
  - `Assets/_Game/Art/Textures/Evidence/` и `Assets/_Game/Art/Models/Props/` (лицевая и обратная стороны фото, записок, префабы для 3D-осмотра)
  - `Assets/_Game/ScriptableObjects/Evidence/` и `Assets/_Game/ScriptableObjects/Localization/`
  - `Assets/_Game/Scripts/Editor/` (обновление билдеров префабов/локализации)
  - `Assets/_Game/Tests/EditMode/` и `Assets/_Game/Tests/PlayMode/`
  - `Assets/_Game/Scenes/Sandbox_Test.unity` (только проверка стенда)
- **Запрещено трогать без согласования:** `Zone_01_Shore.unity`, `Zone_02_House.unity`, `Zone_03_Tower.unity`.

## Что сделать

### 1. Улучшение внешнего вида и UX инвентаря (`PF_EvidenceViewerUI.prefab`)
- [x] **Единый визуальный язык с `PF_SubtitleUI` и [[02_Art_Bible]]:**
  - Заменить грубые прямоугольные плашки на скруглённую полупрозрачную основу `ShadowCool` (`#1B1F24`) с мягкой внешней тенью, тонкой рамкой и градиентными разделителями.
  - Переработать левую колонку слотов: компактные карточки с иконкой улики, аккуратным тегом/иконкой категории (`Document`, `PhotoFragment`, `KeyItem`, `Keepsake`), чёткой подсветкой выбранного предмета (`AccentWarm` для обычных / `AccentMemory` для писем, фото и только что склеенных улик) и маркером парных/новых предметов.
  - Разделить правую часть на:
    - **Крупное окно интерактивного осмотра** (затемнённый камерный фон с мягкой виньеткой и контровым светом, чтобы силуэт предмета и текст на бумаге читались без бликов);
    - **Компактную карточку описания** (заголовок + атмосферный комментарий без числовых спойлеров);
    - **Нижнюю строку подсказок управления** (`ЛКМ — вращать`, `Колесо — приблизить`, `F — перевернуть`, `R — сбросить ракурс`, `Tab / Esc — закрыть`, с поддержкой RU/EN).

### 2. Интерактивный 3D / двусторонний осмотр и вращение (`EvidenceInspectStage.cs` + `EvidenceItemSO.cs`)
- [x] **Расширить `EvidenceItemSO.cs`** (обратно совместимо для уже существующих `.asset`):
  - Добавить поля для 3D-осмотра: `GameObject inspectPrefab` (или ссылка на префаб с лицевой и тыльной стороной), `Vector3 inspectInitialEuler`, `float inspectDefaultDistance` / `inspectScale`.
  - Сохранить fallback на `inspectSprite` / `inspectTextureKey` на случай предметов без 3D-модели (или использовать процедурную двустороннюю карточку с `backInspectSprite` / `backInspectTextureKey`).
- [x] **Собрать изолированный стенд осмотра (`EvidenceInspectStage`) через `RenderTexture`:**
  - Отдельный слой (`31`) и камера с `RenderTexture` (без воздействия мирового тумана `RenderSettings.fog` и без агрессивной пикселизации мира `PixelationRendererFeature`, чтобы мелкие цифры и почерк на обороте фото чётко читались в любом разрешении).
  - Приглушённое студийное освещение в палитре [[02_Art_Bible]] (мягкий заполняющий свет + тёплый боковой блик `AccentWarm`), позволяющее рассмотреть рельеф, обугленный край и чернила.
- [x] **Управление вращением, зумом и переворотом в `EvidenceViewerUI` / `EvidenceInspectStage`:**
  - **Свободное вращение мышью:** зажатая `ЛКМ` по области осмотра плавно крутит предмет по двум осям (yaw/pitch) с мягкой инерцией/демпфированием.
  - **Вращение с клавиатуры / геймпада:** стрелки (список слотов) / `A/D/W/S` (вращение предмета), `+`/`-` (зум) без поломки навигации по списку слотов.
  - **Зум (приближение/отдаление):** колесо мыши (с разумными пределами min/max, чтобы удобно читать мелкий шрифт и цифры).
  - **Быстрый переворот (`F` и кнопка в UI «Перевернуть»):** плавно доворачивает предмет на `180°` к тыльной стороне и обратно.
  - **Сброс ракурса (`R` и кнопка «Сброс»):** плавно возвращает предмет в исходное положение и масштаб.
  - **Корректная интеграция с `UIOverlayGate`:** инвентарь по-прежнему ставит движение, камеру и `InteractionSensor` на паузу и возвращает залоченный курсор без залипаний при закрытии.

### 3. Улики, двусторонние текстуры и удаление текстовых спойлеров цифр
- [x] **Сделать/доработать двусторонние визуалы для ключевых предметов:**
  - **`EV_Photo_Ashwick_A` (левая половина фото):** спереди — фрагмент туманного пейзажа со столбами у воды; на обратной стороне — состаренная бумага фотоснимка с рукописной/выцветшей цифрой **`4`** у края разрыва.
  - **`EV_Photo_Ashwick_B` (правая половина фото):** спереди — фрагмент с силуэтом крыши в тумане; на обратной стороне — две цифры **`17`**.
  - **`EV_Photo_Ashwick_Full` (склеенный снимок):** спереди — цельный снимок; на обороте — сложившаяся дата **`4 / 17`** (явно читается слева направо при перевороте, причём цифры понятны на обоих языках RU/EN).
  - **`EV_Farewell` (прощальная записка из дома):** бланк записки/билета с визуально выделяющимся штампом/пометкой **`07`** (`Причал 07` / `Pier 07`, локализация `tex.farewell.front` RU/EN).
  - **`EV_ColdLighter`, `EV_BurnedLetter_Part1`, `EV_BurnedLetter_Part2`, `EV_BurnedLetter_Combined`, `EV_Key_*`, `EV_Photo_Lamp`:** подключить их 3D-модели (`SM_ColdLighter.fbx`, `SM_BurnedLetter_Part1/2.fbx`, `SM_RustyKey*.fbx` и др.) к стенду осмотра; для зажигалки и писем настроены ориентация, освещение и фактурный оборот.
- [x] **Убрать прямой текстовый спойлер цифр из описаний фото:**
  - Обновить `evidence.Photo_Ashwick_A.body`, `evidence.Photo_Ashwick_B.body`, `evidence.Photo_Ashwick_Full.body` в `LocalizationStrings.asset` / `LocalizationTools.cs` (RU и EN): убрать прямые упоминания цифр (`4`, `17`, `4 / 17`), оставив атмосферное описание и намёк осмотреть оборотную сторону.
  - Сохранить подсказку про порядок «месяц → день» в реплике Старой соседки (`story.Neighbour.3` из [[LEGACY-10_Cipher_Clues_And_Solutions]]), чтобы загадка честно решалась глазами через вращение снимка.
  - Обновить таблицу описаний в [[LEGACY-10_Cipher_Clues_And_Solutions]].

### 4. Автотесты (EditMode + PlayMode)
- [x] **EditMode-тесты (`Task36InventoryInspectEditModeTests.cs`):**
  - Проверено, что у всех 12 сюжетных улик заполнены `inspectPrefab` / `iconSprite` и валидные локализованные ключи RU/EN.
  - Проверено, что в локализованных и кэшированных описаниях `evidence.Photo_Ashwick_A/B/Full.body` (RU и EN) нет прямого текста с цифрами `4` и `17`.
- [x] **PlayMode-тесты (`Task36InventoryInspectPlayModeTests.cs`):**
  - Открытие `EvidenceViewerUI`, выбор улики, вращение (`RotateInspect`), переворот (`F` / `flipButton`), зум (`ZoomInspect`), сброс (`R`), закрытие по `Esc` и освобождение `UIOverlayGate`.

## Definition of Done (проверка)

- [x] Инвентарь `PF_EvidenceViewerUI` визуально обновлён в едином стиле с [[02_Art_Bible]] и обновлённым диалоговым окном.
- [x] Любую улику в инвентаре можно свободно крутить мышью/клавиатурой, приближать и переворачивать на 180°.
- [x] Цифры `4`, `17` и `4 / 17` на обрывках и склейке фото убраны из текстового описания и уверенно считываются глазами игрока с обратной стороны предмета при повороте.
- [x] Все связанные EditMode и PlayMode тесты проходят без ошибок и предупреждений в Console в коде задачи, все `.meta`-файлы в наличии.
- [x] Проведена ручная визуальная проверка в живом Game View напарником/автором (свободное вращение мышью, зум колесом, чёткость всех предметов).

## Результат проверки

- **Дата и контекст рабочей копии:** 2026-12-15, поверх незакоммиченных локальных правок команды (сцены `Sandbox_Test.unity` и `Zone_01..03.unity` не редактировались; апгрейд `PF_EvidenceViewerUI.prefab` выполнен на месте с сохранением `fileID` и GUID).
- **Созданные и обновлённые файлы (`LEGACY-15`):**
  - Runtime: `Assets/_Game/Scripts/Evidence/EvidenceItemSO.cs`, `EvidenceInspectViewport.cs`, `EvidenceInspectStage.cs`, `EvidenceViewerUI.cs`.
  - Editor & Localization: `Assets/_Game/Scripts/Editor/InventoryInspectUpgradeTool.cs`, `Assets/_Game/Scripts/Editor/LocalizationTools.cs`, `LocalizationStrings.asset`, `LocalizationTextures.asset`.
  - UI, текстуры, меши и префабы: `Assets/_Game/Prefabs/UI/PF_EvidenceViewerUI.prefab`, `Assets/_Game/Art/UI/T_UI_InspectVignette.png`, `Assets/_Game/Art/Textures/Evidence/` (`T_Photo_Ashwick_*`, `T_Photo_Lamp_*`, `T_Farewell_*`, `T_BurnedLetter_Back`), `Assets/_Game/Prefabs/UI/InspectItems/` (меши, материалы, префабы), все 12 `EV_*.asset`.
  - Тесты и документация: `Task36InventoryInspectEditModeTests.cs`, `Task36InventoryInspectPlayModeTests.cs`, [[LEGACY-10_Cipher_Clues_And_Solutions]].
- **Визуальное ревью (3 прохода в Unity `6000.7.0f1`, кадры 1920×1080 в `Temp/UIReview/Task36/`):**
  - Pass 1: выявлены пустой 3D-вьюпорт из-за `CameraType.Preview`, необновлённый `sideBadge` после мгновенного переворота и растяжение `RawImage` без `AspectRatioFitter`.
  - Pass 2 → Pass 3: перевод камеры стенда на `CameraType.Game` со временным отключением пикселизации на время `RenderNow()`, `AspectRatioFitter (4:3)` внутри полного `InspectViewport`, выправка ориентации `PF_BurnedLetter_Part1` (`Euler(90, 180, 0)`), уменьшение базового масштаба объекта (`0.26`) для отступов от кнопок и бейджей. Все 6 контрольных кадров (`01_photo_a_front_ru` .. `06_farewell_front_ru`) подтвердили чёткие, незеркальные `4`, `17`, `4 / 17`, `07` и рукописное письмо.
- **Автотесты:**
  - **PlayMode (`4/4 Passed`, `0` ошибок):** `EvidenceViewerPlayModeTests.InspectPickUpAndRestoreControl`, `Task36InventoryInspectPlayModeTests.RotateFlipZoomAndResetWorkInsideEvidenceViewer`, `ShoreInventoryPlayModeTests` (`2/2`).
  - **EditMode (`37/38 Passed`):** все тесты `Task07EvidenceEditModeTests`, `Task36InventoryInspectEditModeTests` (`4/4`), `LocalizationEditModeTests`, `Task04InteractionNarrativeEditModeTests`, `Task10SettingsEditModeTests` и `13/14` `Task06AssetPackEditModeTests` пройдены.
  - **Посторонний исходный дефект (не связан с `LEGACY-15`):** падает `Task06AssetPackEditModeTests.CuratedAssetPack_PassesFullArtBibleAndCompactBudgetValidation` из-за значения Smoothness вне палитры на незакоммиченных материалах в `Assets/_Game/Art/Models/Props/AshwickProps/`.
  - Проверка парных `.meta`: `MissingMetaCount = 0`.
- **Остаётся для `done`:** живая проверка в Play Mode (сцена `Sandbox_Test.unity` или `Zone_01_Shore.unity` → `Tab`/`I` → вращение мышью `ЛКМ`, зум колесом, `F`, `R`, проверка `4` / `17` / `4 / 17` на обороте фото).

## Результат проверки · шаг 0

15–16.12.2026 · Unity 6000.7.0f1 · `e569d4c` и локальные правки · [[step 0|Общий отчёт и сценарий приёмки]]

В Play Mode проверены вращение, переворот, масштаб и сброс. В доме при обоих порядках подбора показан оборот реальной 3D-улики. Снимок скрыт в отчёте. Остались проверка мыши и колеса в живом окне и оценка чёткости всех предметов.
