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

1. **Стиль:** Пиксельный ретро-рендер (PS1/PS2 low-res `270p–360p` с `Point`-фильтрацией без сглаживания) + стилизованный low-poly / аниме-силуэт от 3-го лица в плотном пасмурном тумане, где тёмные силуэты архитектуры, столбов и пугала выделяются на фоне серо-облачного неба.
2. **Палитра:** Низкая насыщенность (холодный сланец, приглушённая сухая трава, выцветшее дерево) + **один-два сигнальных акцента** для навигации и головоломок (тёплый янтарный огонь фонарей и холодный бирюзовый отблеск загадок).
3. **Свет и настроение:** Рассеянный пасмурный свет без жёстких кислотных теней, глубокая воздушная перспектива (`ExponentialSquared` Fog), мягкие направленные тени на земле и редкие акценты частиц (дым из трубы, ветер, искры).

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
- **Пикселизация и облачный горизонт (см. [[TASK-09_Pixel_Retro_Atmosphere_And_Visual_Pass]]):** фиксированное низкое разрешение рендера (`480×270` или `640×360`, `FilterMode.Point`, без MSAA, отдельный резкий UI) + многослойные серые облака на скайбоксе, растворяющиеся в `FogMist` (`#7E878E`), и чёткие длинные тени от низкого бокового солнца.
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

## Кураторский каталог бесплатных 3D-ассетов (TASK-06)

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

### Модели и ожидаемые префабы

Сверка 14.12.2026 по `Assets/_Game/Art/Models/` — 16 FBX. Ниже перечислены 14 моделей базового набора и имена префабов, которые должен создать `AssetPackBuilder`. В `Prefabs/Props/` при сверке были только `PF_BurnedLetter_Part1` и `PF_BurnedLetter_Part2` для двух дополнительных моделей `Props/SM_BurnedLetter_Part1.fbx` и `Props/SM_BurnedLetter_Part2.fbx`. При повторном импорте проверить смену RU/EN на обеих половинах.

| Файл в `Assets/_Game/Art/Models/` | Префаб в `Assets/_Game/Prefabs/` | Треугольники | Размер | Материалы палитры | Зона / Назначение |
|---|---|---:|---:|---|---|
| `Props/SM_KeroseneLantern.fbx` | `Props/PF_KeroseneLantern.prefab` | 1 184 | 38.1 KB | `M_TimberDark`, `M_ShadowCool`, `M_GlassMist`, `M_AccentWarm_Emissive` | Все зоны — ключевая лампа и ориентир (+ PointLight `AccentWarm`) |
| `Props/SM_LanternPost.fbx` | `Props/PF_LanternPost.prefab` | 152 | 18.9 KB | `M_TimberDark`, `M_ShadowCool`, `M_GroundMuted` | Зоны 1–3 — дорожные столбики под фонари |
| `Props/SM_CipherBox.fbx` | `Props/PF_CipherBox.prefab` | 312 | 29.5 KB | `M_TimberDark`, `M_ShadowCool`, `M_HeroSecondary` | Зоны 2–3 — шкатулка с отдельной крышкой и 3 вращаемыми дисками (`TASK-08`) |
| `Environment/SM_BoatWreck.fbx` | `Props/PF_BoatWreck.prefab` | 488 | 24.5 KB | `M_TimberDark`, `M_ShadowCool` | Зона 1 — обломки лодки на каменистом берегу |
| `Environment/SM_BurnedHouseRuin.fbx` | `Props/PF_BurnedHouseRuin.prefab` | 456 | 21.4 KB | `M_TimberDark`, `M_GroundMuted`, `M_ShadowCool` | Зона 2 — сгоревший дом с проломом крыши, стропилами и трубой |
| `Environment/SM_UtilityPole.fbx` | `Props/PF_UtilityPole.prefab` | 452 | 22.0 KB | `M_TimberDark`, `M_ShadowCool`, `M_HeroSecondary` | Зоны 1–3 — силуэтные столбы с изоляторами под `LineRenderer`-провода |
| `Environment/SM_FenceSection.fbx` | `Props/PF_FenceSection.prefab` | 132 | 18.1 KB | `M_TimberDark`, `M_ShadowCool` | Зоны 1–2 — модульный деревянный забор (3 м) |
| `Environment/SM_WoodPlanks.fbx` | `Props/PF_WoodPlanks.prefab` | 60 | 16.7 KB | `M_TimberDark`, `M_ShadowCool` | Зоны 1–2 — обломки досок и дрова |
| `Environment/SM_Rock_A.fbx` | `Props/PF_Rock_A.prefab` | 160 | 20.1 KB | `M_GroundMuted`, `M_ShadowCool` | Зоны 1–3 — крупный прибрежный валун |
| `Environment/SM_Rock_B.fbx` | `Props/PF_Rock_B.prefab` | 240 | 22.5 KB | `M_GroundMuted`, `M_FoliageDry` | Зоны 1–3 — группа прибрежных камней со мхом |
| `Environment/SM_GrassTuft_A.fbx` | `Props/PF_GrassTuft_A.prefab` | 77 | 16.8 KB | `M_FoliageDry` | Зоны 1–2 — пучок сухой травы (без коллайдера) |
| `Environment/SM_GrassTuft_B.fbx` | `Props/PF_GrassTuft_B.prefab` | 63 | 17.4 KB | `M_FoliageDry`, `M_GroundMuted` | Зоны 1–2 — высокий наклонённый ветром тростник/трава |
| `Wildlife/SM_Crow.fbx` | `Props/PF_Crow.prefab` | 296 | 20.6 KB | `M_HeroPrimary`, `M_ShadowCool` | Зоны 1–3 — ворон для пугала, столбов и крыш |
| `Characters/SK_Rye_Base.fbx` | `Player/PF_Rye_Visual.prefab` | 874 | 619.5 KB | `M_HeroPrimary`, `M_HeroSecondary`, `M_ShadowCool`, `M_TimberDark` | Герой **Rye** (Humanoid-риг, 21 кость, 5 встроенных клипов `Idle`/`Walk`/`Run`/`Jump`/`Interact`; готов к подмене анимациями с Mixamo) |

### Правила импорта и проверки в Unity

1. При добавлении любых новых `.fbx` в `Assets/_Game/Art/Models/` `PaletteModelImporter` автоматически отключает встроенные камеры/свет, нажимает сжатие мешей и ремапит материалы в `Assets/_Game/Art/Materials/M_*.mat`.
2. После добавления новых моделей запусти в меню Unity: **`Tools → Mist & Echo → TASK-06 → Reimport Models & Build Prop Prefabs`**, затем **`Validate Asset Pack`** (или прогони EditMode-тесты `Task06AssetPackEditModeTests`).
3. **Запрещено** коммитить в `Assets/_Game/Art/Models/` сторонние `.unity` демо-сцены и текстуры крупнее `1024×1024`.
