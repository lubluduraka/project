# Подключение нативного `UI Toolkit` HUD в Unity

Готовые файлы в этой папке:
- `GameHUD.uxml` — разметка всех игровых индикаторов (цель, `[Tab] Блокнот`, `[Q] Отголосок`, чистая подсказка `[E]` с полосой удержания, субтитры, баннер сохранения).
- `GameHUD.uss` — строго валидный Unity USS в палитре и шрифтах `MainMenu.uss` (без браузерных свойств).
- `GameHUDController.cs` — готовый компонент (`MistAndEcho.UI`).

## 3 шага подключения (после завершения текущей сессии ИИ)
1. Скопировать `GameHUD.uxml` и `GameHUD.uss` в `Assets/_Game/UI/HUD/`, а `GameHUDController.cs` — в `Assets/_Game/Scripts/UI/`.
2. Создать пустой GameObject `GameHUD` в сцене, добавить `UIDocument` (`Source Asset = GameHUD.uxml`, `PanelSettings` с `Scale With Screen Size`, `Reference Resolution = 1920×1080`, `Screen Match Mode = Match Width Or Height`, `Match = 0.5`, `Sort Order = 10`, ниже `MainMenu`) и повесить `GameHUDController`.
3. В `ChapterOneController`, `SchoolChapter` и `CampChapter` заменить вызовы старого `OnGUI` на:
   - `hud.SetObjective(chapterTitle, goal)`
   - `hud.SetPrompt("E", "Вытянуть ящик", holdProgress)` *(текст БЕЗ `[E]` / `E ·`!)*
   - `hud.ShowSubtitle(speaker, line, duration)`
   - `hud.SetEchoUnlocked(...)` / `hud.SetEchoBlend(echoBlend, isEchoActive)`
   - `hud.SetNotebookUnread(reader.HasUpdates)`
   - `hud.ShowSaveToast("СОХРАНЕНО")`
