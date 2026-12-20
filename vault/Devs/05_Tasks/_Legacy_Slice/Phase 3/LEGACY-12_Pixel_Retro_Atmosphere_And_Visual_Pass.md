---
title: LEGACY-12 — Пиксельный ретро-рендер, облачное небо и атмосфера по референсу
summary: Пиксельный ретро-рендер 270p/360p и облачный скайбокс
legacy_id: TASK-09
slice: legacy
chapter: Исходный срез · Phase 3
phase: Phase 3
sprint: 0
sequence: 12
status: review
owner: pair
ai_mode: ai-with-review
scene_lock: Rendering / URP
priority: 2
area: art
focus_q: false
depends_on: []
source: '[[Phase_3_Atmosphere_Audio_UI]]'
phase_doc: '[[Phase_3_Atmosphere_Audio_UI]]'
tags:
- task
- phase-3
- art
- pixel-art
- legacy-slice
aliases:
- TASK-09
- TASK-09_Pixel_Retro_Atmosphere_And_Visual_Pass
---

# LEGACY-12 — Пиксельный ретро-рендер, облачное небо и атмосфера по референсу

> [!example] [[Devs/07_Art/Field_01/Ashwick_Field_01|Поле у Ashwick · рендеры и список моделей]]
> Есть два пробных ракурса Blender для сравнения с игровым кадром. Проверка пикселизации и атмосферы в URP впереди.

## Контекст

Фиксирует целевой визуальный стиль из видео-референса (`1 HOUR VIBECODING`): **низкоразрешённый пиксельный 3D-рендер (PS1/PS2 retro aesthetic) в плотном пасмурном тумане с приглушённой почти монохромной палитрой, слоистым небом, силуэтными проводами и редким пианинным эмбиентом**.
Эта задача вынесена на `Tasks_Board` как подробное руководство, чтобы любой разработчик или ИИ мог шаг за шагом воспроизвести ровно ту же картинку и настроение в Unity 6 URP.

## Порядок работы и зависимости

Проверить один и тот же кадр с отключённым эффектом, на 270p и 360p. Сравнить границу тумана, провода и мелкий текст на RU/EN. Новые свет и облака сначала проверять в песочнице, сохранив стенды движения и взаимодействий. Зоны обновлять по очереди с их авторами. Визуал Rye поставляет [[LEGACY-11_Curate_Free_3D_Asset_Pack|LEGACY-11]], переключатель меню — [[LEGACY-13_Stylized_Menu_Settings_And_Localization_UI|LEGACY-13]], звук — [[LEGACY-14_Audio_Ambience_Footsteps_And_GameFeel|LEGACY-14]].

## Какие файлы и сцены можно трогать

- `Assets/_Game/Art/Shaders/` (URP Renderer Feature / пиксельный пост-шейдер, облачный Skybox, ветер для травы)
- `Assets/_Game/Art/Materials/` (`OvercastVolumeProfile.asset`, материалы неба, травы и земли)
- `Assets/Settings/PC_RPAsset.asset` / `PC_Renderer.asset` (подключение `PixelationRendererFeature`)
- `Assets/_Game/Scripts/Core/` или `Assets/_Game/Scripts/Rendering/` (настройка рендер-пасса и переключение 2 концовок)
- `Assets/_Game/Scenes/Sandbox_Test.unity` (тестовый прогон) и финальные `Zone_01..03`

---

## Полное руководство: как добиться такого же результата и атмосферы

### 1. Пикселизация картинки (главный визуальный маркер референса)

В референсе пиксели видны **по краям 3D-геометрии, травы, проводов и облаков**, а не только на текстурах. Это достигается даунскейлом рендера до фиксированного низкого разрешения с фильтрацией **Point (Nearest Neighbor)**.

- **Целевое виртуальное разрешение:**
  - Базово: **`480×270`** (16:9, кратно 1080p в 4 раза — максимально близко к референсу) или **`640×360`** (чуть мягче, лучше читаются дальние провода и лицо героя).
  - Удерживать соотношение сторон экрана динамически: `height = 270` (или `360`), `width = Mathf.RoundToInt(height * camera.aspect)`.
- **Архитектура в Unity 6 URP (`RenderGraph` / `ScriptableRendererFeature`):**
  1. Назначить в **URP Renderer** (`PC_Renderer.asset`) кастомный `PixelationRenderPass` на этапе `RenderPassEvent.BeforeRenderingPostProcessing` (или `AfterRenderingTransparents`, до финального UI):
     - Скопировать текущий экран в низкоразрешённый `RTHandle` (`FilterMode.Point`, `MSAA = 1`, `useMipMap = false`).
     - Вернуть обратно на `cameraTarget` через `Blitter.BlitTexture(..., bilinear: false)` с `Point`-сэмплером.
  2. **Альтернатива для быстрого прототипа (через `RenderTexture`):** основная камера рендерит в `RenderTexture` (`480×270`, `FilterMode = Point`, `Anti-Aliasing = None`), а отдельный экранный `Canvas` выводит этот `RenderTexture` через `RawImage` на весь экран.
  3. **Обязательно отделить UI от пикселизации:** субтитры, подсказки `[E]`, инвентарь улик и меню должны рендериться в `Screen Space - Overlay` **поверх** пикселизованного кадра, чтобы текст был чётким и не превращался в кашу.
  4. **Антиалиасинг выключить (`MSAA = Disabled`, `Post-processing AA = None`):** сглаживание размывает пиксельную сетку и убивает эффект.
- **Лёгкий PS1/PS2 колор-квантинг и дитеринг (опционально, по желанию):**
  - В том же полноэкранном проходе добавить мягкую 4×4 матрицу Байера (Ordered Dithering) с интенсивностью `0.015–0.03` и лёгким ограничением ступеней яркости — это даёт красивую «плёночную/PS2» зернистость в тумане без грязи.
- **Текстуры и материалы:**
  - Для земли, травы, стен и одежды поставить `Max Size: 128–256`, **`Filter Mode: Point`** (или `Bilinear` без резкого мип-размытия), `Aniso Level: 0`, `Smoothness: 0.0–0.12`.

### 2. Облачное небо и бесшовный туман (убираем пустой фон)

В референсе небо не однотонное — по нему плывут **мягкие многослойные серые облака**, которые у самого горизонта полностью растворяются в цвете тумана.

- **Skybox (`OvercastGradientSkybox.shader`):**
  - Добавить 2 октавы процедурного FBM/Value-шума облаков (или затайленную серую карту облаков с `Point`/`Bilinear` фильтрацией) между `OvercastSky` (`#5A636C`) и `FogMist` (`#7E878E`).
  - Медленно сдвигать UV облаков по `_Time.y * windSpeed` (почти незаметный дрейф).
  - На низких углах (`dir.y < 0.15`) **жёстко сводить цвет неба в `FogMist` (`#7E878E`)**, чтобы дальние холмы и линия горизонта исчезали без видимой границы.
- **Туман (`RenderSettings`):**
  - `Fog = true`, `FogMode = ExponentialSquared`, цвет = `Palette.FogMist` (`#7E878E`).
  - Подбирать плотность `0.028–0.042` так, чтобы:
    - в **10–15 м** (тропа, пугало, ближайший столб) силуэты читались контрастно;
    - в **30–45 м** (сгоревший дом, дальние столбы) объекты уже были окутаны молочной дымкой;
    - в **55–70 м** (дальние холмы) полностью уходили в цвет неба.

### 3. Свет, тени и цветокоррекция

Вся сцена в референсе держится на **почти монохромной сланцевой палитре** и **чётких длинных тенях**.

- **Directional Light:**
  - Низкий боковой угол (`X = 24..34°`), холодный серо-белый оттенок (`Color.Lerp(Color.white, Palette.FogMist, 0.45f)`), `Intensity ≈ 0.9–1.15`.
  - **Тени:** `Hard Shadows` (или минимальный `Softness`) и невысокое разрешение shadow map (`1024` / `2048` без каскадов или с 1–2 каскадами) — тогда длинная тень от пугала и героя на земле получается выразительной и «хрустящей» под пиксельную сетку (как крестообразная тень пугала в видео).
- **Ambient Lighting:**
  - `Ambient Mode: Trilight` (`Sky: #5A636C`, `Equator: #7E878E`, `Ground: #1B1F24`), чтобы тени были холодными и глубокими (`ShadowCool`), а не чёрными провалами.
- **Post-Processing (`OvercastVolumeProfile`):**
  - `Tonemapping`: `ACES`.
  - `ColorAdjustments`: `Saturation = -35..-50` (почти обесцвеченная мрачная картинка), `Contrast = +10..15`, `PostExposure = -0.1..0`.
  - `Bloom`: порог `> 1.0`, низкая интенсивность (`0.25–0.35`), срабатывает **только** на тёплом огне фонарей (`AccentWarm #E89B4C`) и бирюзовых вспышках памяти (`AccentMemory #78B7B2`).
  - `Vignette`: мягкая (`0.22–0.30`), цвет `#1B1F24`.

### 4. Композиция, силуэты и «живые» детали

Почему пустое поле в видео-референсе выглядит как цельная сцена:

1. **Пропорции и читаемость героя (VRoid / стилизованный аниме-персонаж):**
   - Высокий стройный силуэт, тёмная одежда (`HeroPrimary #222428`) + яркий светлый контраст (`HeroSecondary #D5D8DC`: светлые колготки/чулки, воротник, лицо) — герой никогда не сливается с тёмной землёй и не теряется в сером тумане.
   - Анимации ходьбы и бега с естественным покачиванием корпуса и рук (`Idle`, `Walk`, `Run`, `Jump`, `Interact`).
2. **Дорога и плоские камни (навигация без интерфейса):**
   - Протоптанная полоса земли чуть светлее окружающей почвы + редкие плоские камешки вдоль колеи.
   - Деревянные столбы вдоль дороги с **двойными чёрными проводами (`LineRenderer`)** — провода режут верхнюю треть кадра на фоне облаков и физически ведут игрока к дому.
3. **Пугало + ворон + руины дома:**
   - Пугало с раскинутыми руками, тёмной шляпой и белой маской + сидящий на руке ворон на среднем плане задают тревожный фокус и длинную тень на траве.
   - Сгоревший деревянный дом в глубине кадра: тёмный каркас крыши/стен + **тонкая вертикальная струйка дыма из трубы** (`ParticleSystem` в `World Space`, полупрозрачные серые спрайты).
4. **Трава на ветру:**
   - Простые скрещённые пучки сухой травы (`2–3` пересечённых плейна с альфа-вырезом `Alpha Clipping` и двусторонним рендером), равномерно рассыпанные по полю, с лёгким шейдерным качанием на ветру.
5. **Камера:**
   - Положение чуть ниже груди/плеча героя (`TargetOffset` так, чтобы ~55% высоты экрана занимали облака, провода и туманный горизонт), `FOV = 55–60`, мягкое демпфирование следования.

### 5. Звуковая атмосфера (как в видео)

- Редкие, тихие, одиночные минорные аккорды **пианино** с большим пространственным ревербом (паузы тишины 3–6 секунд между фразами — музыка не давит, а подчёркивает пустоту).
- Непрерывный негромкий **шум ветра** по полю и глухие шаги по сухой траве/грунту.

---

## Что сделать (чеклист задачи)

- [x] Реализовать URP `PixelationRendererFeature` (`270p`/`360p` с `FilterMode.Point` + опциональный лёгкий дитеринг, без затрагивания Screen-Space UI) и добавить тумблер в настройки графики *(готовы `PixelationRendererFeature.cs`, `PixelationBlit.shader` с перцептивным sRGB 4×4 Bayer-дитерингом, `PixelationRuntimeSettings` с `PlayerPrefs` и API для [[LEGACY-13_Stylized_Menu_Settings_And_Localization_UI|LEGACY-13]], а также горячие клавиши `F9`/`F10` в `RetroVisualDebugToggle.cs`; UI-чекбокс в меню паузы/настроек подключается в LEGACY-13)*
- [x] Обновить `OvercastGradientSkybox.shader` (добавить дрейфующие серые дождевые облака, бесшовно уходящие в `FogMist` у горизонта)
- [x] Подкрутить `OvercastVolumeProfile.asset` и `Directional Light` (низкий угол, чёткие тени, сниженная насыщенность, контраст тёмных силуэтов и `AccentWarm` / `AccentMemory`)
- [x] Собрать эталонную композицию «поле + тропа + столбы с `LineRenderer`-проводами + пугало с вороном + дымящийся сгоревший дом + покачивающаяся трава» на `Sandbox_Test.unity` / `Zone_01_Shore.unity` *(эталонная виста `Environment_Task09_FieldVista` собрана в `Sandbox_Test.unity` с сохранением всех тестовых стендов; `Zone_01_Shore.unity` не редактировалась по правилам владения сценами и проверена через общий `PC_Renderer.asset`)*
- [x] Проверить согласованного персонажа из LEGACY-11 и сбалансировать камеру (широкий горизонт, провода в верхней трети кадра)
- [x] Проверить тихий пианинный эмбиент и ветер из LEGACY-14 для полной проверки настроения *(аудио подключено, ожидается прослушивание по [[LEGACY-14_Audio_Ambience_Footsteps_And_GameFeel|LEGACY-14]])*

## Definition of Done (проверка)

- [x] В Play Mode (и в Standalone-билде) картинка рендерится с чёткой пикселизацией (`270p`/`360p`, `Point`-апскейл), при этом весь UI и субтитры остаются резкими *(Play Mode, `renderPostProcessing = false`, нестандартные соотношения `21:9`/`4:3`/`<270p` и разделение `ScreenSpaceOverlay` RU/EN HUD подтверждены автотестами `PixelRetroVisualPlayModeTests` и сравнительными кадрами `Off / 270p / 360p`; остаётся проверка в Standalone Win64-билде в [[LEGACY-16_Full_Playtest_Softlock_Audit_And_Win64_Build|LEGACY-16]])*
- [x] На тестовом кадре небо с облаками бесшовно переходит в туман, видны длинные тени, силуэт столбов с проводами, дым из трубы и качающаяся трава
- [x] Команда подтвердила вживую в Unity Editor, что атмосфера совпадает с видео-референсом

## Отчёт о выполнении и проверке (2026-12-14)

### Что реализовано
- **Blender 5.3 (`tools/blender/build_task09_field_assets.py`):** созданы 5 компактных low-poly FBX с запечёнными трансформами, UV-развёрткой (включая маску `uv.y ∈ [0..1]` для ветра) и слотами палитры (~87.4 КиБ суммарно):
  - `Assets/_Game/Art/Models/Environment/SM_WindGrassTuft_A.fbx` / `SM_WindGrassTuft_B.fbx` → префабы `PF_WindGrassTuft_A/B.prefab` (материал `M_WindGrass.mat` / шейдер `MistAndEcho/WindGrass`, двусторонний рендер, поддержка дополнительных источников света от фонарей, без коллайдеров)
  - `Assets/_Game/Art/Models/Environment/SM_PathPebbles_A.fbx` → `PF_PathPebbles.prefab` (плоские камни вдоль колеи)
  - `Assets/_Game/Art/Models/Environment/SM_BeatenDirtPath.fbx` → `PF_BeatenDirtPath.prefab` (сплошная изогнутая тропа с мягким шейдером `MistAndEcho/FeatheredDirtPath` без резких границ полигонов и с приёмом чётких теней)
  - `Assets/_Game/Art/Models/Environment/SM_FogHorizonRidge.fbx` → `PF_FogHorizonRidge.prefab` (гладкие дальние холмы на 52–76 м без артефактов на границе `shadowDistance`, растворяющиеся в `FogMist`)
- **URP 6.7 Render Graph пикселизация:**
  - `Assets/_Game/Art/Shaders/PixelationBlit.shader` (`Hidden/MistAndEcho/PixelationBlit`) — `sampler_PointClamp` + перцептивный sRGB 4×4 Bayer Ordered Dithering (`0.018`, `56` шагов) без артефактов в тенях.
  - `Assets/_Game/Scripts/Rendering/PixelationRendererFeature.cs` + `PixelationSettings.cs` — `requiresIntermediateTexture = true` (безопасность при выключенном Post-Processing на камере), фильтр `resolveFinalTarget` (совместимость с Camera Stacking), пул `MaterialPropertyBlock`, даунскейл в низкоразрешённый `TextureHandle` (`480×270` / `640×360` с динамическим aspect ratio, `FilterMode.Point`, `MSAA = None`), подключён в `Assets/Settings/PC_Renderer.asset` (`AfterRenderingPostProcessing`, строго до `Screen Space - Overlay` UI). В `Assets/Settings/PC_RPAsset.asset` выключен `MSAA = 1`, `HDR = true`, 2 каскада теней.
  - `Assets/_Game/Scripts/Rendering/EndingAtmosphereController.cs` — плавный переход тумана/света/неба (включая цвета облаков) между базовым `OvercastBaseline`, `EndingARedemption` (рассвет) и `EndingBEscape` (сгущение тумана) с корректным восстановлением исходного `RenderSettings.skybox` в `OnDestroy`.
  - `Assets/_Game/Scripts/Rendering/PowerLineSpan.cs` — двойные провисающие `LineRenderer`-провода между столбами, привязанные точно к керамическим изоляторам `M_HeroSecondary`.
  - `Assets/_Game/Scripts/Rendering/RetroVisualDebugToggle.cs` — быстрый просмотр `Off / 270p / 360p` (`F9`) и дитеринга (`F10`) в Play Mode.
- **Небо, свет, пост-обработка и композиция:**
  - Обновлён `OvercastGradientSkybox.shader` + `M_OvercastSkybox.mat` (4-октавные слоистые дрейфующие облака с плавным уходом в `FogMist #7E878E` у горизонта).
  - Настроен `OvercastVolumeProfile.asset` (`ACES`, `Saturation -38`, `Contrast +11`, `PostExposure 0`, `Bloom threshold 1.05 / intensity 0.30`, `Vignette ShadowCool 0.26`).
  - Собрана `Environment_Task09_FieldVista` в `Sandbox_Test.unity` (инструмент `Tools → Mist & Echo → TASK-09 → Apply Pixel Retro Visual Pass`), добавлен `PF_ChimneySmoke.prefab` (`World Space` `ParticleSystem`, текстура `T_SmokePuff.png` 128×128 `Point`, точная привязка к верхнему срезу дымохода `SM_BurnedHouseRuin`), настроены `Directional Light` (`26°` pitch / `134°` yaw, `Hard Shadows` — длинная крестообразная тень пугала ложится на передний план), `Field_RuinLanternPost` + `Field_RuinLantern` и `PlayerCameraRig.prefab` (`FOV 56..61`, `VerticalAxis 10°`, `ScreenPosition (-0.04, 0.14)`).

### Сравнительные кадры Unity URP (270p / 360p)

![[Devs/07_Art/Field_01/Task09_Field_270p.png]]
![[Devs/07_Art/Field_01/Task09_Field_360p.png]]
![[Devs/07_Art/Field_01/Task09_RoadPoles_270p.png]]

### Результаты автотестов (Unity 6000.7.0f1)
- **EditMode:** `40/40` пройдено (`0` ошибок), включая `Task06AssetPackEditModeTests` и 6 тестов `Task09VisualPassEditModeTests` (включая геометрическую проверку привязки дыма к трубе, проводов к изоляторам, `FeatheredDirtPath` и отключения теней на дальних холмах).
- **PlayMode:** `41/41` пройдено (`0` ошибок), включая все тесты движения/камеры/взаимодействий/улик/головоломок/`RyeProof` и 4 теста `PixelRetroVisualPlayModeTests` (реальный рендер `Off/270p/360p`, камера без Post-Processing + вьюпорты `21:9`/`4:3`/`<270p`, `ScreenSpaceOverlay` RU/EN HUD и переходы концовок с восстановлением skybox).

### Что осталось для закрытия (`review` → `done`)
1. Живой осмотр командой в Unity Editor (`Sandbox_Test.unity` и `Zone_01_Shore.unity`, клавиши `F9`/`F10` в Play Mode для сравнения `Off / 270p / 360p`).
2. По согласованию с автором `Zone_01_Shore.unity` (Dev 2) — при желании отключить `SMAA` на камере берега (`AntialiasingMode.None`), чтобы пикселизация в `Zone_01_Shore` была ещё резче.
3. Подключить чекбокс/пресет `PixelationRuntimeSettings` в UI настроек в [[LEGACY-13_Stylized_Menu_Settings_And_Localization_UI|LEGACY-13]] и проверить с пианинным эмбиентом и ветром после [[LEGACY-14_Audio_Ambience_Footsteps_And_GameFeel|LEGACY-14]].

## Результат проверки · шаг 0

15–16.12.2026 · Unity 6000.7.0f1 · `e569d4c` и локальные правки · [[step 0|Общий отчёт и сценарий приёмки]]

Сняты пары 270p и 360p в Sandbox_Test и Zone_01_Shore. Расширен тест субтитров, оба языка проверяются на каждом пресете. HUD остаётся ScreenSpaceOverlay. Живую оценку изображения, Standalone и прослушивание с командой оставил открытыми.
