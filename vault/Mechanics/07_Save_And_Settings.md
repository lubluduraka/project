---
title: "Сохранения и настройки"
date: 2026-12-21
tags:
  - mechanic
  - save
  - settings
status: active
scripts:
  - Assets/_Game/Scripts/Core/GameStateManager.cs
  - Assets/_Game/Scripts/Core/SaveSystem.cs
  - Assets/_Game/Scripts/UI/CheckpointSaveProbe.cs
  - Assets/_Game/Scripts/UI/SettingsManager.cs
  - Assets/_Game/Scripts/UI/GameSettingsData.cs
---

# Сохранения и настройки

Назад: [[00_Start_Here|Главная]] · Связано: [[04_Evidence_And_Inventory|Инвентарь]], [[05_Puzzles|Головоломки и замки]], [[01_Movement_And_Camera|Движение и камера]]

## Система сохранений

Проект `stilstill-reborn` использует отдельный `Application.productName == "stilstill-reborn"`, чтобы не пересекаться со старыми сохранениями.

- **Файл по умолчанию:** `Path.Combine(Application.persistentDataPath, "mechanics.json")` (`CheckpointSaveProbe.DefaultSaveFileName`).
- **Для тестов в редакторе:** `CheckpointSaveProbe.TestSavePath` перенаправляет все записи/чтения во временный файл.

### Формат данных (`GameStateManager`)

| Поле | Тип | Описание |
| --- | --- | --- |
| `schemaVersion` | `int` | Текущая версия схемы: `1` |
| `currentScene` | `string` | Имя сцены (на стенде: `"MechanicsLab"`) |
| `itemIds` | `List<string>` | Текущие предметы в инвентаре |
| `collectedIds` | `List<string>` | Все когда-либо собранные предметы (включая части уже объединённого предмета) |
| `solvedIds` | `List<string>` | Решённые состояния (на стенде: `"box"`, `"lock"`) |

`Capture(EvidenceInventory)` записывает `itemIds` и добавляет в `collectedIds` все предметы из `catalog`, которые либо сами есть в инвентаре, либо присутствует их `combinedResult`.

### Надёжность (`SaveSystem`)

- **Атомарная запись (`Write`)**: пишет во временный файл `*.tmp`, затем делает `File.Replace` (или `File.Move`).
- **Строгая валидация (`ReadSnapshot`)**:
  - отклоняет пустой/битый JSON, несовпадающую `schemaVersion != 1` и чужой `currentScene`;
  - разбирает токены исходного JSON через `JsonReaderWriterFactory.CreateJsonReader`, потому что `JsonUtility` молча превращает `null`/отсутствующие массивы в `[]`;
  - проверяет дубликаты полей, типы полей (`array`/`string`/`number`) и что внутри массивов только непустые строки;
  - дедуплицирует ID через `NormalizeIds`.

> [!note] Что сохраняется на стенде (`F5` / `F9`)
> Сохраняются предметы (`itemIds`, `collectedIds`) и флаги `"box"` / `"lock"`. Позиция игрока и активный временный слой `Q` при загрузке сбрасываются (перезагрузка сцены `SceneManager.LoadScene`).

## Система настроек (`SettingsManager` + `GameSettingsData`)

Централизованный менеджер настроек, безопасный к Domain Reload (`BeforeSceneLoad` применяет сохранённые значения автоматически).

- Префикс ключей в `PlayerPrefs`: **`"Reborn.Settings."`** (язык хранится отдельно в `"MistAndEcho.Language"`).
- Все значения проходят нормализацию через `GameSettingsData.Clamped()`.

### Параметры по умолчанию

| Группа | Параметр | По умолчанию | Диапазон |
| --- | --- | --- | --- |
| Аудио | `masterVolume` / `musicVolume` / `sfxVolume` | `0.85` / `0.75` / `0.85` | `0..1` (перевод в дБ: `0 → -80 dB`, `1 → 0 dB`) |
| Камера | `mouseSensitivity` | `1.0` | `0.2..3.0` |
| Камера | `invertY` | `false` | `bool` |
| Камера | `cameraFov` | `55°` | `45..75°` |
| Камера | `cameraBobEnabled` | `true` | `bool` |
| Язык | `languageCode` | `"ru"` | `"ru"` / `"en"` |
| Графика | `fullscreenMode` | `Borderless` | `Fullscreen` / `Borderless` / `Windowed` |
| Графика | `vSyncEnabled` | `true` | `bool` |
| Графика | `qualityLevel` | `1` | `0..2` |
| Графика | `pixelationEnabled` | `true` | `bool` |

Поддерживает регистрацию `AudioMixer` (`MasterVol`, `MusicVol`, `SFXVol`) и события `SettingsChanged` и `PixelationToggled`.
