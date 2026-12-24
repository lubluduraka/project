---
title: "Автопроверки (Core и Play)"
date: 2026-12-21
tags:
  - qa
  - tests
  - unity-batch
status: active
scripts:
  - Assets/Editor/RebornChecks.cs
  - Assets/Editor/RebornPlayChecks.cs
---

# Автопроверки (Core и Play)

Назад: [[00_Start_Here|Главная]] · Связано: [[02_MechanicsLab_Scene|Сцена MechanicsLab]]

В `Assets/Editor/` находятся два набора проверок для запуска Unity в **batch mode**.

## 1. `RebornChecks.Core`

Быстрая проверка логики и целостности проекта в Edit Mode. Выводит `REBORN CORE PASS` при успехе.

Что проверяет:
1. `Application.productName == "stilstill-reborn"` (изолированный каталог сохранений).
2. Наличие ссылок `combinePartner` и `combinedResult` на `part-a`.
3. Запрет дубликатов в `EvidenceInventory` и автообъединение `part-a` + `part-b` → `key`.
4. Отклонение неверного кода `"000"` в `CipherBoxPuzzle`.
5. Цикл записи/чтения `SaveSystem` во временный JSON и отказ при несовпадении имени сцены (`"Other"`).
6. Логику `FieldLinePuzzle.RoutesToOutput(2, 1, 3, 3)` (и отказ при `output = 2`).
7. Логику `PhotoAlignmentPuzzle.Match(Frame.Second, true)`.
8. Отсутствие старых ассетов `DialogueSequenceSO`.
9. Наличие ровно **одной** сцены в `Assets/`.

## 2. `RebornChecks.Play`

Сквозной прогон в Play Mode с виртуальной клавиатурой `InputSystem` (таймаут 40 сек, фиксированный `Time.captureFramerate = 60`, временный путь сохранения через `CheckpointSaveProbe.TestSavePath`). Выводит `REBORN PLAY PASS` при успехе.

> [!warning] Не передавайте `-quit`
> Для `RebornChecks.Play` **нельзя** передавать флаг `-quit` в командную строку Unity: проверка сама завершает редактор вызовом `EditorApplication.Exit(error ? 1 : 0)` после завершения корутины.

Что проверяет по шагам:
1. **Движение:** удержание `W + LeftShift` смещает игрока вперёд по `Z` и активирует `IsSprinting`.
2. **Станция 0 (`Q • Память`):** начальное состояние скрыто → `Q` включает слой прошлого и выключает коллайдер прошлого → после `pulseDuration` слой откатывается → немедленный повтор заблокирован перезарядкой → через ~`2.1s` повторное `Q` снова включает слой прошлого.
3. **Станция 1 (`Деталь A`):** `E` подбирает `part-a`.
4. **Станция 2 (`Код • 417`):** `E` блокирует движение (`IsInputPaused`) → ввод `417` + `Enter` решает шкатулку, снимает блокировку и даёт `key` (после автообъединения).
5. **Станция 3 (`Замок`):** `E` открывает дверь (`door.IsUnlocked`).
6. **Инвентарь:** `Tab` блокирует движение и показывает `1` предмет с непустым названием; `Esc` возвращает управление.
7. **Сохранение и загрузка:** `F5` создаёт временный JSON; `F9` перезагружает сцену и проверяет, что в инвентаре есть `key`, `pickup` выключен, шкатулка не интерактивна (`!box.CanInteract()`), дверь открыта (`door.IsUnlocked`).

## Пример запуска в batch mode

```powershell
# Edit Mode (Core)
& "<Unity.exe>" -batchmode -quit -projectPath "<путь>\stilstill-reborn" -executeMethod RebornChecks.Core -logFile core.log

# Play Mode (БЕЗ -quit!)
& "<Unity.exe>" -batchmode -projectPath "<путь>\stilstill-reborn" -executeMethod RebornChecks.Play -logFile play.log
```

## Школа и звук

[[Г03 — Школа в Unity|Школа в Unity]] · [[Г01–Г03 — Озвучка в Unity|Аудиозаписи]]

Проверено в отдельной копии Unity Editor 6000.7.0f1 на сцене `Chapter01_Veil`. Оба прогона завершились с `REBORN PLAY PASS`. Windows Player не собирали.

| Проверка | Результат |
| --- | --- |
| `RebornChecks.SchoolPlay` | 24 из 24 порядков получения предмета и следов. Перебраны шесть порядков трёх следов и четыре позиции жетона |
| Путь и сохранения | Возврат по мосту с двумя следами, чтение на мосту, F9 после выпадения жетона и открытия калитки, прохождение с нулём находок и отдельный сбор L13–L18 |
| Ввод | Hold и Toggle, ранняя калитка, прерывание ящика, доски, журнала и засова |
| Звук | 11 WAV декодированы. Проверены воспроизведение смеха и шёпота, смена перспективы в Q, пауза при Tab, четыре позиции диалога после F9 и финальное «Да» |
| `RebornChecks.Notebook` и `RebornChecks.VeilPlay` | Блокнот, четыре реплики Норы дома, рация, L01–L06 и мост |

Для повторного прогона Play Mode используются `Assets/Editor/SchoolChecks.cs` и `Assets/Editor/VeilChecks.cs`. Тесты работают с временным слотом. Художественный баланс звука требует отдельного прослушивания в игре.
