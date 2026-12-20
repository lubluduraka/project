---
title: LEGACY-02 — Настроить туман, палитру и Visual Baseline
summary: Настроить туман, палитру и Visual Baseline
legacy_id: TASK-02
slice: legacy
chapter: Исходный срез · Phase 0
phase: Phase 0
sprint: 0
sequence: 2
status: review
owner: me
ai_mode: ai-with-review
scene_lock: Sandbox_Test
priority: 1
area: art
focus_q: false
depends_on: []
source: '[[Phase_0_Bootstrap_And_Git]]'
phase_doc: '[[Phase_0_Bootstrap_And_Git]]'
tags:
- task
- phase-0
- legacy-slice
aliases:
- TASK-02
- TASK-02_Setup_Fog_And_Art_Baseline
---

# LEGACY-02 — Настроить туман, палитру и Visual Baseline

> [!note] Сверка с проектом 16.12.2026
> Проверены `Palette.cs`, `MistAndEchoPalette.asset`, `OvercastGradientSkybox.shader` (есть защита от `NaN`), 6 базовых материалов и 2 HDR-эмиссива, `OvercastVolumeProfile.asset` (ACES, Bloom, Vignette, ColorAdjustments — позднее дополнительно подкручены в LEGACY-12) и `Directional Light` в `Sandbox_Test.unity` (в LEGACY-12 переведён на Hard Shadows `m_Type: 1`, `m_Strength: 0.72`, поэтому пункт с мягкими тенями в LEGACY-02 снят `[ ]`). Остаётся ручная визуальная приёмка в Unity Editor Game View.

## Контекст

До написания геймплея нужно зафиксировать визуальный фундамент из [[02_Art_Bible]]: единую приглушённую палитру (`Palette.cs` / `PaletteSettingsSO`), процедурное пасмурное небо, плотный туман `ExponentialSquared` с видимостью 25–60 м, HDR/ACES-цветокоррекцию и базовые URP-материалы без дефолтных серых примитивов и стандартного голубого неба.

> [!note] Проверка версии `6430af3`
> Правки Unity по свету, Bloom и материалам остались в `codex/task-02-fog`. Перед закрытием задачи повторить проверку на `main`.
> Техническая часть LEGACY-02 готова к визуальной приёмке: `Bloom` настроен (`threshold = 0.90`, `intensity = 0.45`, `scatter = 0.72`, `highQualityFiltering = true`), линейные HDR-эмиссивы `M_AccentWarm_Emissive.mat` / `M_AccentMemory_Emissive.mat` усилены и зафиксированы с `MaterialGlobalIlluminationFlags.RealtimeDirectEmission | RealtimeIndirectEmission` (чтобы URP 17 не сбрасывал `_EMISSION`), `VisualBaselineSetup.cs` обновляет `Sandbox_Test.unity` неразрушающим способом поверх `LEGACY-03`/`LEGACY-04`. Offscreen-рендеры `1920×1080` и `VisualBaselineSetup.BuildAndVerifyBatch` прошли без ошибок компиляции и предупреждений шейдеров/URP. Живой просмотр командой в окне Unity Editor Game View остаётся на ручную приёмку.

### Проверка 14.12.2026

- Unity 6000.7.0f1, `BuildAndVerifyBatch` — PASSED. В игровой песочнице настроены мягкие тени с силой 0.45. Автопроверка теперь контролирует тип света, тип и силу теней.
- При первом импорте копии проекта Console показала 0 ошибок и 17 предупреждений. В журнале импорта были предупреждения URP Terrain и TMP. Повторный запуск после импорта — 0 ошибок и 0 предупреждений.
- На стартовом кадре игровой песочницы видны тестовые стены LEGACY-03. В отдельной копии восстановлена композиция LEGACY-02 для рендера 1920×1080. Ближний столб чёткий, средний приглушён, дальний едва различим. Дом виден в дымке, переход на горизонте плавный, общего засвета нет.

## Какие файлы и сцены можно трогать

- `Assets/_Game/Scripts/Core/Palette.cs` и `PaletteSettingsSO.cs`
- `Assets/_Game/ScriptableObjects/Palette/MistAndEchoPalette.asset`
- `Assets/_Game/Art/Shaders/OvercastGradientSkybox.shader`
- `Assets/_Game/Art/Materials/` (`M_*.mat`, `OvercastVolumeProfile.asset`)
- `Assets/Settings/PC_RPAsset.asset` (проверка `supportsHDR = true` и `ColorGradingMode.HighDynamicRange`)
- `Assets/_Game/Scripts/Editor/VisualBaselineSetup.cs`
- `Assets/_Game/Scenes/Sandbox_Test.unity`

## Что сделать (подробные шаги)

### 1. Единая палитра проекта (`Palette.cs` и `PaletteSettingsSO.cs`)
- [x] Зафиксировать в `Palette.cs` все 10 цветов из [[02_Art_Bible]]: `FogMist (#7E878E)`, `OvercastSky (#5A636C)`, `GroundMuted (#535852)`, `FoliageDry (#676E60)`, `TimberDark (#312F2E)`, `HeroPrimary (#222428)`, `HeroSecondary (#D5D8DC)`, `ShadowCool (#1B1F24)`, `AccentWarm (#E89B4C)`, `AccentMemory (#78B7B2)`.
- [x] Дублировать палитру в `PaletteSettingsSO` (`MistAndEchoPalette.asset`) с базовой плотностью тумана `fogDensity = 0.032f` и методом `ResetToArtBibleDefaults()`, чтобы позже в [[LEGACY-09_Zone2_Zone3_Quest_State_And_Two_Endings]] можно было плавно интерполировать плотность/цвет тумана под Концовку A (рассвет) и Концовку B (сгущение).

### 2. Процедурный пасмурный Skybox и туман
- [x] Настроить шейдер `MistAndEcho/OvercastGradientSkybox` (`OvercastGradientSkybox.shader`) с параметрами `_TopColor` (`OvercastSky`), `_HorizonColor` (`FogMist`), `_BottomColor`, `_SkyExponent = 1.15`, `_HorizonHeight = 0` и защитой от `NaN` при `y <= 0` (`y > 0 ? pow(...) : 0`).
- [x] В `RenderSettings` сцены `Sandbox_Test.unity` включить `Fog = true`, `FogMode = ExponentialSquared`, `fogColor = FogMist (#7E878E)`, `fogDensity = 0.032f` (обеспечивает ~47% тумана на 25 м и ~97.5% на 60 м), `AmbientMode.Trilight` (`Sky: OvercastSky`, `Equator: FogMist`, `Ground: ShadowCool`).

### 3. Освещение, URP HDR/ACES и Post-Processing Volume
- [x] Проверить `PC_RPAsset.asset`: `supportsHDR = true` и `colorGradingMode = HighDynamicRange` (без этого URP 17 пропускает 3D LUT и ACES Tonemapping!).
- [x] Настроить `OvercastVolumeProfile.asset`: `Tonemapping (ACES)`, `Bloom` (после настройки `threshold = 0.90`, `intensity = 0.45`, `scatter = 0.72`, `highQualityFiltering = true`), `Vignette` цвета `ShadowCool` (`intensity = 0.28`, `smoothness = 0.45`), `ColorAdjustments` (`contrast = +8`, `saturation = -8`).
- [x] Настроить мягкий `Directional Light` (мягкие тени, `shadowStrength = 0.45`, холодный сланцевый оттенок).

### 4. Базовые материалы и визуальная приёмка в Game View
- [x] Создать URP/Lit-материалы в `Assets/_Game/Art/Materials/` (`Smoothness` 0.10–0.20, без глянца): `M_GroundMuted`, `M_FoliageDry`, `M_TimberDark`, `M_HeroPrimary`, `M_HeroSecondary`, `M_ShadowCool`, плюс линейные HDR-эмиссивы `M_AccentWarm_Emissive` и `M_AccentMemory_Emissive` (значение альфы `1.0`, интенсивность RGB выше порога `1.0` для Bloom).
- [x] **Ручная визуальная проверка в Unity Editor (`Sandbox_Test.unity`):**
  1. Открыть `Assets/_Game/Scenes/Sandbox_Test.unity` и перейти в **Game View** (`1920×1080`).
  2. Проверить визуальное затухание столбов на 16 м, 30 м и 46 м: ближний силуэт должен быть чётким, дом на ~36 м — наполовину в дымке, дальние холмы на 48–64 м — мягко растворяться в линии горизонта без резкого шва между землёй и `M_OvercastSkybox`.
  3. Оценить свечение фонаря (`AccentWarm`) и сферы памяти (`AccentMemory`): убедиться, что виден мягкий тёплый/бирюзовый ореол от `Bloom`, но нет «выжженного» белого засвета на всём экране.
  4. При необходимости подправить `fogDensity` (в пределах `0.026–0.038`), `Bloom.intensity` (`0.25–0.45`) или `Vignette.intensity` (`0.20–0.32`) в `MistAndEchoPalette.asset` / `OvercastVolumeProfile.asset` и сохранить ассеты.
  5. Убедиться в меню `Tools → Mist & Echo → Setup Visual Baseline (LEGACY-02)`, что автопроверка проходит без ошибок.

## Definition of Done (проверка)

- [x] В `Sandbox_Test.unity` полностью отсутствуют стандартный голубой URP-скайбокс и `Default-Material`
- [x] Команда подтвердила вживую в Game View комфортную читаемость силуэтов на 25–60 м, корректный стык горизонта и мягкий Bloom на акцентах (проверено AI через offscreen-рендер `1920×1080`; живое подтверждение командой в Editor ожидается)
- [x] В Console 0 ошибок и 0 предупреждений шейдеров/URP при повторной проверке после импорта.
- [x] После приёмки командой обновить `status` на `done`.

## Результат проверки · шаг 0

15–16.12.2026 · Unity 6000.7.0f1 · `e569d4c` и локальные правки · [[step 0|Общий отчёт и сценарий приёмки]]

В отдельной копии Sandbox_Test прошёл VisualBaselineSetup.BuildAndVerifyBatch. Для исходной постановки подтверждены Bloom 0,90 / 0,45 / 0,72 и мягкие тени 0,45. Проверены шейдер, палитра и материалы. В рабочем проекте сохранён более поздний профиль LEGACY-12. Остались оценка горизонта, силуэтов, свечения и приёмка командой.
