---
title: "TASK-02 — Настроить туман, палитру и Visual Baseline"
tags:
  - task
  - phase-0
status: todo
owner: ai
phase: Phase 0
area: art
priority: 1
phase_doc: "[[Phase_0_Bootstrap_And_Git]]"
---

# TASK-02 — Настроить туман, палитру и Visual Baseline

## Контекст

До написания геймплея нужно заложить атмосферу из [[02_Art_Bible]] и видео-референса: густой пасмурный туман, единую палитру `Palette.cs` и URP Volume без дефолтных серых материалов.

## Какие файлы и сцены можно трогать

- `Assets/_Game/Scripts/Core/Palette.cs`
- `Assets/_Game/Art/Materials/`
- `Assets/_Game/Scenes/Sandbox_Test.unity`

## Что сделать

- [ ] Создать `Palette.cs` (или `PaletteSettingsSO`) со всеми hex-цветами из [[02_Art_Bible]]
- [ ] Настроить процедурный пасмурный градиентный Skybox (`#5A636C` → `#7E878E`)
- [ ] Включить `ExponentialSquared` Fog цвета `FogMist` (`#7E878E`), подобрать плотность под видимость 25–60 м
- [ ] Настроить мягкий `Directional Light` и `Volume` (Tonemapping ACES, лёгкий Bloom для фонарей, мягкий Vignette)
- [ ] Создать базовые материалы земли, дерева и акцентов в `Assets/_Game/Art/Materials/`

## Definition of Done (проверка)

- [ ] На `Sandbox_Test.unity` нет дефолтного синего неба и `Default-Material`
- [ ] В Console 0 ошибок шейдеров и URP
