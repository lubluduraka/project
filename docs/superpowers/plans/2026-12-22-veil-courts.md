# Вейл — план жилой петли

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Пешеходная петля 60–80 м рядом с площадью.

**Architecture:** Расширить генератор Chapter01Builder в той же сцене. Строить и снимать в изолированной копии актуального проекта с исправлениями карты.

**Tech Stack:** Unity 6000.7.0f1, C#, RebornChecks.

**Spec:** ../specs/2026-12-22-veil-courts-design.md

## Global Constraints
Без перехода на восточный берег, смены сцены, диалогов и интерьеров. Не закрывать Unity пользователя. Пути ниже относительно stilstill-reborn.

## Review Focus
Проход под аркой; обзор камеры; прямой путь к почте; зазоры на краю воды; возвращение от почты к башне.

### Task 1: Двор и переулок
- [ ] В `Assets/Editor/VeilChecks.cs` проверить `Check(GameObject.Find("MarketArch"), "Нет арки у двора")`, длину замкнутого маршрута `Check(length>=60 && length<=80,"Длина петли")` и пройти `Walk` в обе стороны. Запустить Unity `-batchmode -quit -executeMethod RebornChecks.Veil` до изменений, ожидать отсутствие арки.
- [ ] В `Assets/Editor/VeilCourts.cs` реализовать `static void BuildCourts(Transform env)` с аркой, двором, хозяйственными постройками и оградами. Вызвать после BuildCentre в `Assets/Editor/Chapter01Builder.cs`. В `Assets/Editor/VeilLandscape.cs` добавить линию тропы в Paths, сверить с фасадами и травой.
- [ ] Пересобрать `-executeMethod Chapter01Builder.Build` в копии. Проверить `Walk` от площади напрямую к почте, снять арку с обеих сторон с высоты игровой камеры.

### Task 2: Выход к воде и регрессия
- [ ] Проверить доступность западной точки со стороны почты и отсутствие брода: вдоль края открываемого участка проверять физическую ограду или непроходимый склон. Проверить исходный забор до замены.
- [ ] В `VeilLandscape.cs` заменить только нужный участок Fence у X=24 на ограду вдоль западной кромки, в `BuildCourts` вывести тропу к виду на ручей. Не добавлять мост.
- [ ] Проверить `RebornChecks.Veil` и `RebornChecks.VeilPlay` последовательно, дождаться VEIL SCENE PASS и REBORN PLAY PASS. Сравнить кадры магазина, двора, почты и берега. Проверить актуальность открытой сцены перед переносом в `Assets/Scenes/Chapter01_Veil.unity` и сверить изменения с резервной копией.