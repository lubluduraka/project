---
title: LEGACY-07 — Мини-инвентарь улик и склейка фрагментов фото/писем
summary: Мини-инвентарь улик и склейка фрагментов фото/писем
legacy_id: TASK-07
slice: legacy
chapter: Исходный срез · Phase 2
phase: Phase 2
sprint: 0
sequence: 7
status: review
owner: me
ai_mode: ai-safe
scene_lock: UI / Evidence
priority: 1
area: puzzle
focus_q: false
depends_on: []
source: '[[Phase_2_Puzzles_And_Quests]]'
phase_doc: '[[Phase_2_Puzzles_And_Quests]]'
tags:
- task
- phase-2
- legacy-slice
aliases:
- TASK-07
- TASK-07_Evidence_Viewer_And_Photo_Fragments
---

# LEGACY-07 — Мини-инвентарь улик (`EvidenceInventory`) и осмотр фото/писем

> [!info] Исходный срез
> Детский снимок хранится отдельно от двух частей семейного. См. [[TASK-22_Swing_Echo|TASK-22]] · [[TASK-28_Photo_Alignment|TASK-28]].

## Контекст

Ключевая часть детективного цикла из [[01_GDD_Concept]]: у Rye есть компактный карман на **4–6 сюжетных улик** (холодная зажигалка, фрагменты обгоревшего письма, обрывки фотографий, ключи от тайников). Игрок открывает инвентарь по `I` / `Tab`, может детально рассмотреть любую улику (текст + локализованная текстура `T_BurnedLetter_Part1/Part2` или 3D-превью), а когда находит вторую половину разорванного документа/фото — две части автоматически склеиваются в единую улику, открывая правду и подсказки к шифрам.

> [!tip] Связь с уже готовой системой локализации и улик
> В проекте уже есть:
> - Текстуры обеих половин письма `T_BurnedLetter_Part1_{ru,en}.png`, `T_BurnedLetter_Part2_{ru,en}.png`, `T_BurnedLetter_Full_{ru,en}.png` (и чистые `Blank`-варианты) в `LocalizationTextures.asset` (`tex.burned_letter.part1`, `tex.burned_letter.part2`, `tex.burned_letter.full`).
> - Координатор оверлеев `UIOverlayGate` поверх `OnUIOverlayToggled.asset` (LIFO-стек, не даёт залипнуть камере и управлению).
> - Скрипт `LocalizedUIImage` и `LocalizationService.GetText(...)`.

## Порядок работы и зависимости

`dev-1` работает в `Sandbox_Test.unity`. Передать `dev-2` готовый префаб подбираемого ключа и его ID. В `Zone_01_Shore.unity` ключ размещает `dev-2`.

Для [[LEGACY-05_Zone1_Greybox_And_First_Puzzle|LEGACY-05]] сначала подготовить стартовую пару, `EV_Key_ShoreGate` с ID `Key_ShoreGate` и подбор по `E`. Затем добавить осмотр и объединение. Финальную часть письма выдавать на тестовом стенде и в финале [[LEGACY-09_Zone2_Zone3_Quest_State_And_Two_Endings|LEGACY-09]].

Проверить сбор в обоих порядках, повторный подбор и загрузку после склейки. При загрузке целого письма первая половина не выдаётся снова, финальная реплика не повторяется. 4–6 предметов — ориентир объёма MVP. При заполненной сетке сюжетная улика должна оставаться доступной.

## Какие файлы и сцены можно трогать

- `Assets/_Game/Scenes/Sandbox_Test.unity` (только стенд), `Assets/_Game/Scripts/Player/PlayerInputActions.inputactions`, редакторский сборщик стенда и `LocalizationTools.cs` в `Assets/_Game/Scripts/Editor/`, таблицы `ScriptableObjects/Localization/` внутри `Assets/_Game/`.
- `Assets/_Game/Scripts/Evidence/` (`EvidenceItemSO.cs`, `EvidenceInventory.cs`, `EvidencePickupInteractable.cs`, `EvidenceViewerUI.cs`, `EvidenceEventChannelSO.cs`)
- `Assets/_Game/ScriptableObjects/Evidence/` (стартовые и сюжетные SO-улики: `EV_ColdLighter`, `EV_BurnedLetter_Part1`, `EV_BurnedLetter_Part2`, `EV_BurnedLetter_Combined`, `EV_Photo_Ashwick_A`, `EV_Photo_Ashwick_B`, `EV_Photo_Ashwick_Full`, `EV_Key_ShoreGate`, `EV_Key_Attic`, `EV_Key_TowerPath`)
- `Assets/_Game/ScriptableObjects/Events/` (`OnEvidenceInventoryChanged.asset`, `OnEvidenceCombined.asset`)
- `Assets/_Game/Prefabs/UI/` (`PF_EvidenceViewerUI.prefab` + интеграция в `PF_NarrativeHUD.prefab`)
- `Assets/_Game/Prefabs/Player/Player.prefab` (добавление `EvidenceInventory`)
- `Assets/_Game/Tests/EditMode/` и `Assets/_Game/Tests/PlayMode/`

## Что сделать (подробные шаги)

### 1. Данные улик (`EvidenceItemSO.cs`)
- [x] Создать `ScriptableObject` `EvidenceItemSO` (`CreateAssetMenu: "Mist & Echo/Evidence/Evidence Item"`):
  - `string itemId` (уникальный ID, например `"ColdLighter"`, `"BurnedLetter_Part1"`, `"Key_ShoreGate"`).
  - `EvidenceCategory category` (`Document`, `PhotoFragment`, `KeyItem`, `Keepsake`).
  - `string title`, `string titleKey`, `[TextArea] string description`, `string descriptionKey` (резолв через `LocalizationService.GetText` с фолбэком!).
  - `Sprite iconSprite` (маленькая иконка в слот инвентаря) и `Sprite inspectSprite` (крупное изображение для экрана осмотра) + опциональный `string inspectTextureKey` (например `"tex.burned_letter.part1"`, чтобы `EvidenceViewerUI` брал локализованную версию из `LocalizationService.GetSprite` при смене языка!).
  - **Поля для склейки парных фрагментов:**
    - `EvidenceItemSO combinePartner` — ссылка на вторую половину (например, `BurnedLetter_Part1` ↔ `BurnedLetter_Part2`).
    - `EvidenceItemSO combinedResult` — итоговая целая улика (например, `EV_BurnedLetter_Combined` или `EV_Photo_Combined`).
  - `bool isKeyItem` (чтобы `KeyLockInteractable` мог проверять наличие нужного ключа по `itemId` или ссылке на `EvidenceItemSO`).

### 2. Инвентарь и авто-склейка (`EvidenceInventory.cs`) и подбор в мире (`EvidencePickupInteractable.cs`)
- [x] Реализовать `EvidenceInventory.cs` (на `Player.prefab`, опционально со списком стартовых улик `startingItems`):
  - `IReadOnlyList<EvidenceItemSO> Items`, методы `AddItem(EvidenceItemSO item)`, `RemoveItem(EvidenceItemSO item)`, `HasItem(string itemId)` / `HasItem(EvidenceItemSO item)`.
  - **Логика склейки (`TryCombineWithPartner`):** при добавлении предмета, у которого заданы `combinePartner` и `combinedResult`, если `combinePartner` уже есть в инвентаре:
    - Удалить (или пометить как объединённые) обе половины и добавить `combinedResult` (или сохранить половины и выдать `combinedResult`, не дублируя повторно).
    - Вызвать событие `InventoryChanged` и `ItemCombined(partA, partB, combinedResult)` (+ `VoidEventChannelSO` / короткое уведомление-субтитр *«Фрагменты сложились воедино»* цветом `AccentMemory`).
  - Добавить метод сериализации списка `itemId` (`ExportIds()` / `ImportIds(...)`) для будущей системы сохранений в [[LEGACY-09_Zone2_Zone3_Quest_State_And_Two_Endings]].
- [x] Реализовать `EvidencePickupInteractable.cs : MonoBehaviour, IInteractable`:
  - Показывает локализуемую подсказку `[E] Взять: <Название>`.
  - При `Interact(PlayerContext context)` находит `EvidenceInventory` на `context.PlayerObject`, добавляет `evidenceItem`, опционально запускает короткую вспышку-комментарий (`pickupWhisperKey`), отключает/уничтожает объект в мире (или скрывает меш, сохраняя состояние подбора).

### 3. UI осмотра улик (`PF_EvidenceViewerUI.prefab` + `EvidenceViewerUI.cs`)
- [x] **Привязка ввода:** добавить действие `Inventory` (`I` и `Tab`, а на геймпаде `Select/View`) в `PlayerInputActions.inputactions` (или подписаться через `InputActionReference` с fallback-проверкой в `Update`).
- [x] **Визуал по [[02_Art_Bible]] (`ShadowCool #1B1F24`):**
  - Слева: вертикальная или сетчатая колонка из 4–6 слотов улик с иконкой, названием и рамкой подсветки выбранного слота (`AccentWarm` для обычных / `AccentMemory` для писем и фото).
  - Справа: крупная область осмотра — `Image` (`preserveAspect = true`) со спрайтом улики (поддерживает смену языка через `inspectTextureKey`), прокручиваемый `ScrollRect` с заголовком и полным текстом/описанием, плюс подсказка `[I / Tab / Esc] Закрыть`.
  - **Интеграция с `UIOverlayGate`:** при открытии вызывает `UIOverlayGate.Acquire(onUIOverlayToggled, this)` (блокирует движение игрока, `InteractionSensor` и освобождает курсор для кликов по слотам!); при закрытии по `I` / `Tab` / `Esc` / кнопке `Close` вызывает `UIOverlayGate.Release`, корректно передавая управление обратно камере (с учётом `_overlayClosedFrame`!).
  - **Защита от перекрытия с другими окнами:** если открыт диалог или `NoteReaderUI` (`UIOverlayGate.IsLocked` и `EvidenceViewerUI` не владеет стеком), открытие инвентаря по `I`/`Tab` блокируется до закрытия верхнего оверлея.

### 4. Наполнение стартовыми и тестовыми SO-уликами
- [x] Создать ScriptableObject-ассеты в `Assets/_Game/ScriptableObjects/Evidence/`:
  - `EV_ColdLighter.asset` — «Холодная металлическая зажигалка» (стартовая улика в кармане).
  - `EV_BurnedLetter_Part1.asset` (текстура `tex.burned_letter.part1`, текст из `Note_BurnedLetter_Part1`, партнер `EV_BurnedLetter_Part2`, результат `EV_BurnedLetter_Combined`).
  - `EV_BurnedLetter_Part2.asset` (текстура `tex.burned_letter.part2`, текст из `Note_BurnedLetter_Part2`, партнер `EV_BurnedLetter_Part1`, результат `EV_BurnedLetter_Combined`).
  - `EV_BurnedLetter_Combined.asset` (текстура `tex.burned_letter.full`, полный текст письма целиком!).
  - Тестовый набор фрагментов фотографии `EV_Photo_Ashwick_A.asset` + `EV_Photo_Ashwick_B.asset` → `EV_Photo_Ashwick_Full.asset` (с датой/подсказкой для шифра шкатулки в [[LEGACY-08_Cipher_Box_And_Memory_Flash]]).
- [x] Добавить таблицы RU+EN ключей для всех улик в `LocalizationTools.cs` / `LocalizationStrings.asset`.
- [x] Сгенерировать префабы и тестовый стенд через Editor-билдер в `Sandbox_Test.unity` (например, подбор `BurnedLetter_Part2` рядом с ящиком для демонстрации склейки прямо в песочнице!).

### 5. Автотесты (EditMode + PlayMode)
- [x] **EditMode (`Task07EvidenceEditModeTests.cs`):** проверка `AddItem`, `HasItem`, защиты от дублей, автоматической склейки `BurnedLetter_Part1 + BurnedLetter_Part2 -> BurnedLetter_Combined` в любом порядке подбора, и локализации описания при переключении `ru` ↔ `en`.
- [x] **PlayMode (`EvidenceViewerPlayModeTests.cs`):** проверка открытия инвентаря по `Tab`/`I` (пауза игрока, `UIOverlayGate.IsLocked`), переключения слотов, склейки при подборе второй половины через `InteractionSensor` (`E`), и чистого возврата камеры/курсора по `Esc`.

## Definition of Done (проверка)

- [x] Нажатие `I` / `Tab` в Play Mode открывает `EvidenceViewerUI` со стартовыми `ColdLighter` и `BurnedLetter_Part1`, а движение и камера ставятся на паузу
- [x] При подборе `BurnedLetter_Part2` (или 2-го фрагмента фото) обе части корректно объединяются в целый документ (`BurnedLetter_Combined`), отображаемый в `EvidenceViewerUI` с локализованной текстурой `T_BurnedLetter_Full`
- [x] Закрытие окна по `Esc` / `I` / `Tab` / кнопке мгновенно возвращает залоченный курсор и управление без конфликтов с `DialogueManager` и `NoteReaderUI`
- [x] Все EditMode и PlayMode тесты проходят (`0` ошибок в Console, все `.meta`-файлы в наличии)

## Проверка 14.12.2026

- `Sandbox_Test` → Play → `I` или `Tab`. Выбор мышью или стрелками вверх и вниз. Слева впереди от старта лежит вторая половина письма, справа ключ. Дальше справа два фрагмента фото. Подбор по `E`. Цифры 4 / 17 используются только для стенда LEGACY-08.
- Для dev-2 в [[LEGACY-05_Zone1_Greybox_And_First_Puzzle]] — поставить у сарая `Assets/_Game/ScriptableObjects/Evidence/PF_Pickup_Key_ShoreGate.prefab`. ID для замка — `Key_ShoreGate`. Нужны обновлённые `Player.prefab` и `PF_NarrativeHUD.prefab`, а для кнопок — EventSystem с Input System UI Input Module.
- Пересборка стенда из меню `Tools → Mist & Echo → Build Evidence (LEGACY-07)` открывает песочницу. Для обычной игры пересборка не требуется.
- Unity 6000.7.0f1, отдельная копия проекта. Play Mode 30/30, Edit Mode 13/14. Все пять Edit Mode проверок улик и Play Mode сценарий LEGACY-07 прошли. Проверены блокировка движения и камеры, возврат ввода, закрытие кнопкой и клавишами, подбор ключа и письма, RU/EN, обе последовательности склейки и загрузка без повторного события.
- Console при открытии стенда — 0 ошибок, 2 предупреждения UAL0010 и UAL0013 в `AssetPackBuilder.cs`. Падает `CuratedAssetPack_PassesFullArtBibleAndCompactBudgetValidation` из [[LEGACY-11_Curate_Free_3D_Asset_Pack]] из-за отсутствующих префабов окружения.
- До закрытия проверить захват курсора в живом Game View после закрытия окна (камера пропускает управление курсором в batch mode) и повторить общий Edit Mode после LEGACY-11.

## Результат проверки · шаг 0

15–16.12.2026 · Unity 6000.7.0f1 · `e569d4c` и локальные правки · [[step 0|Общий отчёт и сценарий приёмки]]

Оба порядка подбора фото, склейка, единый инвентарь, закрытие просмотра и возврат ввода проверены. Общие тесты прошли, .meta на месте. Обновлён поиск DialogueManager при подборе. В живом окне проверить захват мыши после Esc, I, Tab и кнопки закрытия.
