---
title: "Phase 0 — Bootstrap, Git и Visual Baseline"
tags:
  - roadmap
  - phase-0
status: active
---

# Phase 0 — Фундамент и Visual Baseline

> [!info] Исходный срез
> Исторический этап проекта. Для «Десяти секунд» сверить [[09_Svet_v_okne|сцены]] и [[10_Sequential_Roadmap|передачу файлов]].

> [!info] Цель фазы
> Поднять чистый Unity URP 3D проект в `unity-project/stilstill/`, настроить единую туманную атмосферу из [[02_Art_Bible]] и зафиксировать «чистую точку отката» в Git до старта геймплея.

## Шаги

- [ ] **0.1 Инициализация Unity-проекта:** создать проект **URP 3D** в `unity-project/stilstill`, убедиться, что у обоих друзей совпадает версия Unity Editor.
- [ ] **0.2 Настройка Serialization & Packages:**
  - Проверить `Force Text` + `Visible Meta Files`.
  - Установить пакеты: `Input System`, `Cinemachine`, `TextMeshPro` (импортировать TMP Essentials), `ProBuilder` (по желанию).
- [ ] **0.3 Visual Baseline (до первых скриптов геймплея):**
  - Создать `Palette.cs` / `PaletteSettings` с hex-цветами из [[02_Art_Bible]].
  - Настроить пасмурный градиентный Skybox, `ExponentialSquared` Fog (`#7E878E`), мягкий Directional Light + URP Volume (Tonemapping, легкий Bloom, Vignette).
  - Убедиться, что на тестовой сцене нет `Default-Material` и дефолтного голубого неба.
- [ ] **0.4 Restore Point в Git:** сделать чистый коммит со всеми `.meta`-файлами (без `Library/` и `Temp/`), чтобы всегда можно было откатиться к чистому шаблону.

## Критерий выхода из фазы

- Оба участника успешно клонировали репозиторий и открыли `Sandbox_Test.unity` с 0 ошибок в консоли.
- Сцена с туманом и силуэтным светом уже передаёт настроение видео-референса.
