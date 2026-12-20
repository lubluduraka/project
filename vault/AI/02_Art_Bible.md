---
title: "02 Art Bible — Визуал, туман и бесплатные ассеты"
tags:
  - art-bible
  - visual
  - urp
status: active
---

# 02 — Art Bible (Единый визуальный стиль)

> [!important] Зачем этот файл нужен ИИ
> Главная проблема бесплатных 3D-ассетов из интернета — они все выглядят «из разных игр». Этот документ фиксирует **единый туманный фильтр, свет и палитру**, к которым приводятся все модели, шейдеры и UI.

## Art Bible в трёх строках

1. **Стиль:** Пиксельный ретро-рендер (PS1/PS2 low-res `270p–360p` с `Point`-фильтрацией без сглаживания) + стилизованный low-poly / аниме-силуэт (в прологе — от 1-го лица по [[Пролог — Глазами Rye]], с главы I — от 3-го лица) в плотном пасмурном тумане, где тёмные силуэты архитектуры, столбов и пугала выделяются на фоне серо-облачного неба.
2. **Палитра:** Низкая насыщенность (холодный сланец, приглушённая сухая трава, выцветшее дерево) + **один-два сигнальных акцента** для навигации и головоломок (тёплый янтарный огонь фонарей и холодный бирюзовый отблеск загадок).
3. **Свет и настроение:** Рассеянный пасмурный свет без жёстких кислотных теней, глубокая воздушная перспектива (`ExponentialSquared` Fog), мягкие направленные тени на земле и редкие акценты частиц (дым из трубы, ветер, искры).

## Парные кадры «Десяти секунд»

Собрать кадры парами для [[TASK-41_Staging_Review|сверки постановки]]. Оценивать силуэты и жесты в 270p и 360p с включённым туманом. Сохранять палитру ниже.

| В первый раз | Когда вернётся | Что должно читаться |
| --- | --- | --- |
| Окно со сколом после ответа катера | Днём с отлива в Б | Один и тот же изгиб дороги, полумесяц и две точки света |
| Луч над яблонями | Восемь секунд на чердаке | Свет дома движется, огонь хижины остаётся. Даже без цвета видна разница |
| Пальто на бегущем человеке в рассказе соседки | У смотрителя | Заплата рифмуется с тканью на насосе. Не показывать лицо в ранней подсказке |
| Сиденье, локоть и рука при автоспуске | Пакет и ящик у фонаря | Три варианта различимы в силуэте. Нужен свободный край кадра |
| Ужин и кружка с полоской | Стол в Б | Те же места, другая рука меняет ножи. Видны одна и две ложки сахара |

## Фиксированная палитра (`Palette.cs`)

ИИ-агент обязан завести единый источник цветов (`Palette.cs` или `PaletteSettings` ScriptableObject) и брать цвета для тумана, неба, материалов и UI только из него:

| Роль в кадре | Hex | Где используется |
|---|---|---|
| `FogMist` (Туман и горизонт) | `#7E878E` | `RenderSettings.fogColor`, горизонт скайбокса |
| `OvercastSky` (Верх неба) | `#5A636C` | Градиент пасмурного неба |
| `GroundMuted` (Земля и холмы) | `#535852` | Террейн, тропинки, дальние склоны |
| `FoliageDry` (Трава и мох) | `#676E60` | Пучки травы, кусты |
| `TimberDark` (Дерево и руины) | `#312F2E` | Столбы, провода, забор, разрушенные дома |
| `HeroPrimary` (Силуэт героя) | `#222428` | Основная одежда героя (чёткий тёмный силуэт в тумане) |
| `HeroSecondary` (Контраст героя) | `#D5D8DC` | Светлые акценты (колготки/воротник/детали) для читаемости |
| `ShadowCool` (Тени и UI-фон) | `#1B1F24` | Тёмные подложки субтитров, глубина теней |
| `AccentWarm` (Ориентир / Огонь) | `#E89B4C` | Свет керосиновой лампы, зажигалка, костёр жителя, угли и дым с искрой |
| `AccentMemory` (Воспоминание) | `#78B7B2` | Вспышки воспоминаний в тумане, активные подсказки памяти, блики улик |

## Разбор ключевых приёмов из видео-референса

Что именно даёт нужное «киношное» ощущение даже при минимуме ассетов:
- **Пикселизация и облачный горизонт (см. [[LEGACY-12_Pixel_Retro_Atmosphere_And_Visual_Pass]]):** фиксированное низкое разрешение рендера (`480×270` или `640×360`, `FilterMode.Point`, без MSAA, отдельный резкий UI) + многослойные серые облака на скайбоксе, растворяющиеся в `FogMist` (`#7E878E`), и чёткие длинные тени от низкого бокового солнца.
- **Плотность тумана скрывает границы мира:** на расстоянии 25–60 м объекты мягко растворяются в `#7E878E`, благодаря чему простые low-poly холмы на горизонте выглядят атмосферно.
- **Силуэтные ориентиры над линией горизонта:** деревянные столбы с провисающими проводами, крыша с тонкой струйкой дыма, пугало/статуи с воронами — сразу задают точку притяжения в тумане.
- **Живой фон без нагрузки:** лёгкий ветер в траве и редкие частицы тумана/дыма (а также плавный пианинный эмбиент) мгновенно оживляют пустую сцену.
- **Свет для 2 концовок:** базовая сцена использует плотный `FogMist` (`#7E878E`); в **Концовке A (Искупление)** плотность тумана плавно снижается, а Directional Light теплеет в рассвет; в **Концовке B (Побег)** туман сгущается до минимума видимости.
- **Никаких дефолтных серых материалов:** никогда не оставлять `Default-Material` или стандартный голубой URP-скайбокс.

## Стратегия по бесплатным 3D-ассетам

> [!tip] Правило «одного шейдера»
> Чтобы бесплатные модели из разных паков подружились в кадре, после импорта меняйте им материал на общий `URP/Lit` (с приглушённой текстурой / `Smoothness` 0.05–0.2) или простой стилизованный toon-материал из палитры.

Рекомендуемые бесплатные источники:
- **Персонаж и анимации:** *VRoid Studio* / бесплатные стилизованные персонажи + *Mixamo* (Idle, Walk, Run, Jump, Interact — достаточно 5 анимаций!).
- **Окружение (руины, дерево, камни, святилища):** *Quaternius*, *KayKit*, *Poly Pizza* (CC0), бесплатные паки *Unity Asset Store* (Japanese props / Old village / Nature low-poly).
- **Быстрый грейбоксинг в Unity:** встроенный пакет `ProBuilder` — для прототипов комнат, мостов, плит и стен.
- **Провода, ленты ветра, трава и дым:** легко делаются процедурно скриптами (`LineRenderer` для проводов между столбами, `ParticleSystem` для дыма и ветра, простой `Terrain` + кисть пучков травы).

## Кураторский каталог бесплатных 3D-ассетов (LEGACY-11)

### Кандидаты для подбора

До скачивания моделей и текстур показать 2–3 варианта со ссылками и скриншотами, проверить лицензию конкретного ассета и дождаться выбора команды. Ограничения после инцидента описаны в [[00_AI_Hub]]. Для собственных моделей проверить UV и силуэт в тумане.

| Назначение | Источник | Лицензия | Как использовать в проекте |
|---|---|---|---|
| Стилизованный аниме-персонаж (Rye / NPC) | [VRoid Studio](https://vroid.com/en/studio) | Бесплатно (свой персонаж) | Экспорт `.vrm` → Blender (VRM Add-on) → `.fbx` в `Assets/_Game/Art/Models/Characters/`, настройка `Humanoid` + ремап материалов на `M_HeroPrimary` / `M_HeroSecondary` |
| 5 базовых анимаций (`Idle`, `Walk`, `Run`, `Jump`, `Interact`) | [Mixamo](https://www.mixamo.com) | Бесплатно (Adobe account) | Загрузить `SK_Rye_Base.fbx` (или VRoid FBX), скачать 5 клипов (`FBX for Unity`, `Without Skin`, In-Place для `Walk`/`Run`), поставить `Rig = Humanoid` — ретаргетятся на `SK_Rye_Base` напрямую |
| CC0 библиотека гуманоидных анимаций (альтернатива без логина) | [Quaternius — Universal Animation Library](https://quaternius.itch.io/universal-animation-library) | CC0 (Public Domain) | Прямая загрузка гуманоидных клипов, совместимых с Unity Humanoid Avatar |
| Low-poly деревня, руины, природа | [Quaternius](https://quaternius.com) / [quaternius.itch.io](https://quaternius.itch.io) | CC0 (Public Domain) | Паки *Medieval Village MegaKit* и *Stylized Nature MegaKit* — брать **только нужные `.fbx`**, без демо-сцен |
| Отдельные low-poly пропы (лодка, вороны, фонари, заборы, камни) | [Poly Pizza](https://poly.pizza/) | CC0 (включить фильтр `CC0`) | Скачивать поштучно в `.fbx` / `.glb`, прогонять через `PaletteModelImporter` |
| Фотореалистичные рефы / пропы / текстуры (опционально) | [Poly Haven Models](https://polyhaven.com/models) / [Textures](https://polyhaven.com/textures) | CC0 (Public Domain) | **Обязательно:** качать максимум **1K** и децимировать геометрию в Blender до low-poly силуэта перед экспортом в Unity (никаких 4K-текстур в Git!) |

### Состав моделей на 15 декабря 2026 года

Контрольная точка [[step 0]] для [[LEGACY-11_Curate_Free_3D_Asset_Pack|LEGACY-11]]. Папка `Assets/_Game/Art/Models` содержит **58 FBX** на 14 213 576 байт. С файлами импорта и папками `.meta` объём равен 14 463 163 байтам. В этом каталоге нет сцен и текстур. Предыдущая таблица описывает первый комплект от 14 декабря.

| Каталог | FBX | Что входит |
|---|---:|---|
| Characters | 1 | `SK_Rye_Base` с 15 встроенными клипами |
| Environment | 26 | Берег, тропа, обломки лодки, причал, руины дома, маяк, пугало, камни, осока и мох |
| Props, корень | 11 | Три свидетеля, две части письма, два ключа, фонари, зажигалка и шкатулка |
| Props/AshwickProps | 19 | Пристань и катер, касса, часы, качели, предметы сада и мастерской |
| Wildlife | 1 | `SM_Crow` |

**Rye и NPC.** Сохранили согласованный вариант Б из Blender. У рыбака, соседки и смотрителя отдельные FBX. Движение ведёт `ThirdPersonMover`, связь с `AC_Rye` обеспечивает `PlayerAnimationBridge`. По [[LEGACY-03_Third_Person_Controller_And_Camera|LEGACY-03]] прыжок отключён. В актуальном наборе есть Idle, Walk, Run, TurnLeft, TurnRight, WakeUpShore, Inspect, Interact, PickupLow, PickupMid, ReadNote, TalkListen, UnlockDoor, OperatePuzzle и MemoryFlash. Mixamo и VRoid в этом наборе не используются.

**Берег.** В `Art/Textures/Shore` сверены с локальными манифестами Poly Haven версии 1K. Совпали MD5 для HDR, десяти JPG и двух исходных FBX до обработки. Материалы используют пары Diffuse и nor_gl. Ссылки на источники относятся только к этим наборам.

| Источник Poly Haven, CC0 | Применение |
|---|---|
| [Overcast Soil Pure Sky](https://polyhaven.com/a/overcast_soil_puresky) | Облачное небо берега |
| [Rock Face 02](https://polyhaven.com/a/rock_face_02) и [Rock Moss Set 02](https://polyhaven.com/a/rock_moss_set_02) | Исходники геометрии и карт камня и мха |
| [Rock Ground](https://polyhaven.com/a/rock_ground) и [Rocky Terrain](https://polyhaven.com/a/rocky_terrain) | Поверхности земли и берега |
| [Weathered Brown Planks](https://polyhaven.com/a/weathered_brown_planks) | Старое дерево |

**Границы проверки.** Бюджет 15 MB относится к Models. Отдельно хранятся текстуры берега, Woodland, звук и графика улик. Вне Models у двенадцати исходных PNG письма размер 1024 × 1280. Письмо и его локализации сохранены в исходном виде. Размеры и материалы проверяются средствами `AssetPackBuilder` и тестами `Task06AssetPackEditModeTests`. Перед заменой готового префаба сверяйте его с текущей сценой.

### Модели и префабы LEGACY-11 от 14 декабря 2026 года

14.12.2026 команда выбрала вариант Б и согласовала подключение к `Player.prefab` с сохранением управления и инвентаря. В качестве визуального ориентира использован ролик команды `video_2026-12-14_02-02-48 (1).mp4`. На 8–10 с читается силуэт со спины на фоне тумана. На 12–16 с видны поля шляпы, рваный подол пугала и ворон на перекладине.

**Происхождение.** За основу взяты 16 FBX репозитория. Скелет Rye сохранён, геометрия и пять движений переработаны в [Blender](https://www.blender.org/). В нём же созданы девять моделей — пугало, зажигалка, два ключа, маяк, причал и три NPC. Все они используют общие материалы проекта. Внешние модели, клипы и текстуры не скачивались. Ссылки в таблице кандидатов остаются вариантами на будущее.

**Подключение.** В `Player.prefab` активен `PF_Rye_Visual`, прежний `VisualRoot` отключён. `Art/Animations/AC_Rye.controller` смешивает Idle, Walk и Run по скорости. Jump и Interact запускаются по событиям, переходы длятся 0,14 с. Перемещением управляет ThirdPersonMover. `PlayerAnimationBridge` передаёт состояние в Animator. При повторной сборке пака редактор сохраняет контроллер, обе половины письма и их ссылки на локализованную текстуру. Команда `Connect Rye to Player` нужна только для отдельного согласованного подключения.

**Состав.** В каталоге 25 FBX, около 1,63 МиБ без метаданных. Указаны размеры файлов в КиБ и число треугольников после импорта в Unity. Модели окружения и NPC поставляются отдельными префабами. Расстановка остаётся за авторами сцен.

| Файл в `Assets/_Game/Art/Models/` | Префаб в `Assets/_Game/Prefabs/` | Треугольники | КиБ | Материалы палитры | Назначение |
|---|---|---:|---:|---|---|
| `Characters/SK_Rye_Base.fbx` | `Player/PF_Rye_Visual.prefab` | 3730 | 720.9 | `M_GroundMuted`, `M_HeroPrimary`, `M_HeroSecondary`, `M_ShadowCool`, `M_TimberDark` | Rye · Humanoid, 21 кость, тёмное пальто, воротник и высокие сапоги |
| `Environment/SM_BoatWreck.fbx` | `Props/PF_BoatWreck.prefab` | 464 | 24.5 | `M_ShadowCool`, `M_TimberDark` | Зона 1 — обломки лодки на каменистом берегу |
| `Environment/SM_BurnedHouseRuin.fbx` | `Props/PF_BurnedHouseRuin.prefab` | 452 | 21.4 | `M_GroundMuted`, `M_ShadowCool`, `M_TimberDark` | Зона 2 — сгоревший дом с проломом крыши, стропилами и трубой |
| `Environment/SM_FenceSection.fbx` | `Props/PF_FenceSection.prefab` | 132 | 18.1 | `M_ShadowCool`, `M_TimberDark` | Зоны 1–2 — модульный деревянный забор (3 м) |
| `Environment/SM_GrassTuft_A.fbx` | `Props/PF_GrassTuft_A.prefab` | 77 | 16.8 | `M_FoliageDry` | Зоны 1–2 — пучок сухой травы (без коллайдера) |
| `Environment/SM_GrassTuft_B.fbx` | `Props/PF_GrassTuft_B.prefab` | 63 | 17.4 | `M_FoliageDry`, `M_GroundMuted` | Зоны 1–2 — высокий наклонённый ветром тростник/трава |
| `Environment/SM_LighthouseTower.fbx` | `Props/PF_LighthouseTower.prefab` | 1608 | 60.9 | `M_AccentWarm_Emissive`, `M_GlassMist`, `M_GroundMuted`, `M_ShadowCool`, `M_TimberDark` | Зона 3 · башня с ограждением, фонарём и шпилем |
| `Environment/SM_Pier.fbx` | `Props/PF_Pier.prefab` | 1328 | 50.9 | `M_GroundMuted`, `M_ShadowCool`, `M_TimberDark` | Зона 3 · секция причала со сваями |
| `Environment/SM_Rock_A.fbx` | `Props/PF_Rock_A.prefab` | 160 | 20.1 | `M_GroundMuted`, `M_ShadowCool` | Зоны 1–3 — крупный прибрежный валун |
| `Environment/SM_Rock_B.fbx` | `Props/PF_Rock_B.prefab` | 240 | 22.5 | `M_FoliageDry`, `M_GroundMuted` | Зоны 1–3 — группа прибрежных камней со мхом |
| `Environment/SM_Scarecrow.fbx` | `Props/PF_Scarecrow.prefab` | 1138 | 58.4 | `M_HeroPrimary`, `M_HeroSecondary`, `M_ShadowCool`, `M_TimberDark` | Зона 1 · точка CrowPerch для PF_Crow на перекладине |
| `Environment/SM_UtilityPole.fbx` | `Props/PF_UtilityPole.prefab` | 452 | 22.0 | `M_HeroSecondary`, `M_ShadowCool`, `M_TimberDark` | Зоны 1–3 — силуэтные столбы с изоляторами под `LineRenderer`-провода |
| `Environment/SM_WoodPlanks.fbx` | `Props/PF_WoodPlanks.prefab` | 60 | 16.7 | `M_ShadowCool`, `M_TimberDark` | Зоны 1–2 — обломки досок и дрова |
| `Props/SM_BurnedLetter_Part1.fbx` | `Props/PF_BurnedLetter_Part1.prefab` | 4532 | 116.5 | `M_BurnedLetter_Paper`, `M_ShadowCool` | Первая половина письма, локализованная бумага |
| `Props/SM_BurnedLetter_Part2.fbx` | `Props/PF_BurnedLetter_Part2.prefab` | 5180 | 129.7 | `M_BurnedLetter_Paper`, `M_ShadowCool` | Вторая половина письма, локализованная бумага |
| `Props/SM_CipherBox.fbx` | `Props/PF_CipherBox.prefab` | 312 | 29.5 | `M_HeroSecondary`, `M_ShadowCool`, `M_TimberDark` | Зоны 2–3 — шкатулка с отдельной крышкой и 3 вращаемыми дисками (`LEGACY-08`) |
| `Props/SM_ColdLighter.fbx` | `Props/PF_ColdLighter.prefab` | 652 | 36.8 | `M_AccentWarm_Emissive`, `M_FoliageDry`, `M_GroundMuted`, `M_ShadowCool`, `M_TimberDark` | Зажигалка с шарниром `HingedLid`, колесом и фитилём |
| `Props/SM_Fisherman.fbx` | `Props/PF_Fisherman.prefab` | 1024 | 50.5 | `M_GroundMuted`, `M_HeroSecondary`, `M_ShadowCool`, `M_TimberDark` | Зона 1 · рыбак с посохом и широкополой шляпой |
| `Props/SM_Keeper.fbx` | `Props/PF_Keeper.prefab` | 1088 | 52.9 | `M_AccentWarm_Emissive`, `M_GroundMuted`, `M_HeroPrimary`, `M_HeroSecondary`, `M_ShadowCool`, `M_TimberDark` | Зона 3 · смотритель с ручным фонарём |
| `Props/SM_KeroseneLantern.fbx` | `Props/PF_KeroseneLantern.prefab` | 1184 | 38.1 | `M_AccentWarm_Emissive`, `M_GlassMist`, `M_ShadowCool`, `M_TimberDark` | Все зоны — ключевая лампа и ориентир (+ PointLight `AccentWarm`) |
| `Props/SM_LanternPost.fbx` | `Props/PF_LanternPost.prefab` | 152 | 18.9 | `M_GroundMuted`, `M_ShadowCool`, `M_TimberDark` | Зоны 1–3 — дорожные столбики под фонари |
| `Props/SM_Neighbour.fbx` | `Props/PF_Neighbour.prefab` | 1048 | 52.2 | `M_GroundMuted`, `M_HeroPrimary`, `M_HeroSecondary`, `M_ShadowCool`, `M_TimberDark` | Зона 2 · соседка с книгой |
| `Props/SM_RustyKey.fbx` | `Props/PF_RustyKey.prefab` | 448 | 29.6 | `M_ShadowCool`, `M_TimberDark` | Зона 1 · ключ с круглым ушком |
| `Props/SM_RustyKey_Attic.fbx` | `Props/PF_RustyKey_Attic.prefab` | 296 | 24.4 | `M_ShadowCool`, `M_TimberDark` | Зона 2 · ключ с ромбовидным ушком |
| `Wildlife/SM_Crow.fbx` | `Props/PF_Crow.prefab` | 296 | 20.6 | `M_HeroPrimary`, `M_ShadowCool` | Зоны 1–3 — ворон для пугала, столбов и крыш |

### Правила импорта и проверки в Unity

1. При добавлении любых новых `.fbx` в `Assets/_Game/Art/Models/` `PaletteModelImporter` автоматически отключает встроенные камеры/свет, нажимает сжатие мешей и ремапит материалы в `Assets/_Game/Art/Materials/M_*.mat`.
2. После добавления новых моделей запусти в меню Unity: **`Tools → Mist & Echo → TASK-06 → Reimport Models & Build Prop Prefabs`**, затем **`Validate Asset Pack`** (или прогони EditMode-тесты `Task06AssetPackEditModeTests`).
3. **Запрещено** коммитить в `Assets/_Game/Art/Models/` сторонние `.unity` демо-сцены и текстуры крупнее `1024×1024`.
