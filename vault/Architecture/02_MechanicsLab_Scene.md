---
title: "Сцена MechanicsLab и BenchController"
date: 2026-12-21
tags:
  - architecture
  - scene
  - mechanics-lab
status: active
scripts:
  - Assets/Lab/BenchController.cs
  - Assets/Editor/BenchBuilder.cs
  - Assets/Scenes/MechanicsLab.unity
---

# Сцена MechanicsLab и BenchController

Назад: [[00_Start_Here|Главная]] · Связано: [[01_Automated_Checks|Автопроверки]]

Единственная сцена в `stilstill-reborn` — **`Assets/Scenes/MechanicsLab.unity`** (Unity `6000.7.0f1`). Это изолированный технический стенд без художественных ресурсов и сюжетного контента.

## Расположение станций

Игрок стартует в `(0, 0.05, 0)` на платформе `Floor` (`center=(4.5, -0.2, 0)`, `scale=(23, 0.4, 15)`). Станции выстроены в ряд вдоль оси **X** на `z = 2.4`:

| X | Объект | Механика | Действие |
| --- | --- | --- | --- |
| `0` | `Q • Память` | [[03_Memory_Flash_Q\|Вспышка памяти (Q)]] | `Q` — на 3 сек меняет сферу `Present` на неинтерактивный куб `Past` (перезарядка 5 сек) |
| `3` | `Деталь A` | [[04_Evidence_And_Inventory\|Подбор предмета]] | `E` — забирает `part-a` |
| `6` | `Код • 417` | [[05_Puzzles\|Кодовая шкатулка]] | `E` → ввести `417` → `Enter` — выдаёт `part-b`, автоматически объединяющуюся с `part-a` в `key` |
| `9` | `Замок` (`Hinge` на `x=8`) | [[05_Puzzles\|Замок под ключ]] | `E` — отпирает и поворачивает дверь на `-90°` |

## `BenchController`

Временный контроллер стенда (`Assets/Lab/BenchController.cs`), рисующий простой IMGUI-интерфейс (масштабируется относительно `900×510`):

- Следует камерой за игроком с фиксированным смещением (`LateUpdate`).
- Показывает верхнюю панель управления, подписи над активными станциями, уведомления (`2s`), панель подсказки `E`.
- Управляет оверлеями **инвентаря** (`Tab` / `I`, стрелки `←`/`→`, `Esc`) и **кодовой шкатулки** (`0–9`, Numpad, `Backspace`, `Enter`, `Esc`).
- Реализует горячие клавиши **`F5`** (сохранение `mechanics.json` с проверкой обратной записи) и **`F9`** (чтение и перезагрузка сцены через `static GameStateManager pending`).
- При загрузке сцены восстанавливает `pocket.ImportIds`, скрывает подобранный `pickup`, вызывает `box.RestoreSolved()` и `door.RestoreUnlocked()`.

## Сборка сцены (`BenchBuilder.cs`)

Статический генератор `BenchBuilder.Build()` программно создаёт:
- свет, камеру, пол `Floor`, игрока с `CharacterController`, `ThirdPersonMover`, `InteractionSensor`, `MemoryFlashController`, `EvidenceInventory`;
- объект `Mechanics Lab` со `Spawn`, `OutOfBoundsRespawn`, `DialogueManager` и `BenchController`;
- ассеты `Assets/Lab/part-a.asset`, `part-b.asset`, `key.asset` с взаимными ссылками `combinePartner` / `combinedResult`;
- все 4 станции и сохраняет сцену в `EditorBuildSettings`.
> [!warning] Защита от перезаписи
> `BenchBuilder.Build()` бросает исключение, если `Assets/Scenes/MechanicsLab.unity` уже существует.
