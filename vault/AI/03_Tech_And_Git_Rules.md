---
title: "03 Tech & Git Rules — Архитектура и работа вдвоём"
tags:
  - architecture
  - git
  - unity
status: active
---

# 03 — Техническая архитектура и правила Git для двоих

## Целевой стек Unity

- **Версия Unity:** `6000.7.0f1` по `unity-project/stilstill/ProjectSettings/ProjectVersion.txt` (одна и та же минорная версия у обоих участников!).
- **Render Pipeline:** **URP 3D** (обязательно с самого начала — переходить позже больно).
- **Ключевые пакеты:**
  - `com.unity.inputsystem` (New Input System)
  - `com.unity.cinemachine` (камера от 3-го лица и кинематографичные ракурсы в диалогах)
  - `com.unity.textmeshpro` (субтитры, подсказки взаимодействия, UI)
  - `com.unity.probuilder` (опционально, для быстрого левел-дизайна)
- **Платформа:** Windows x64 (Standalone Desktop).

## Структура папок внутри `unity-project/stilstill/Assets/_Game/`

Схема включает запланированные файлы. При прямом запуске зоны из Editor сервисы должны инициализироваться один раз. Исходный срез проверяет [[LEGACY-16_Full_Playtest_Softlock_Audit_And_Win64_Build|LEGACY-16]], полный маршрут — [[TASK-43_Five_Chapters_Win64|TASK-43]]. Передача файлов указана в [[10_Sequential_Roadmap#Передача сцен]], переходы и совместимость слотов в [[13_Story_State]].

```text
Assets/
  _Game/
    Art/
      Materials/       # Общие URP-материалы по Art Bible
      Models/          # Импортированные бесплатные модели
      Shaders/         # Кастомные Shader Graph (туман, тоон, ветер)
      Audio/           # Эмбиент, шаги, реплики/SFX
    Prefabs/
      Player/
      Puzzles/         # Шкатулка с шифром, двери с ключом, триггеры воспоминаний
      Props/
      UI/              # Субтитры, экран осмотра улик, окно шифра, меню концовок
    Scenes/
      Sandbox_Test.unity    # Общая песочница, правки по очереди
      MainMenu.unity        # Стартовая сцена билда по LEGACY-16
      Bootstrap.unity       # Инициализация сервисов, аудио, менеджер сцен
      Zone_01_Shore.unity   # Крушение, берег, хижина, поле и возврат в Б
      Zone_02_House.unity   # Сады, Ashwick, подвал, чердак и кухня
      Zone_03_Tower.unity   # Вокзал, маяк, причал, начало эпилогов
    ScriptableObjects/
      Events/          # EventChannels (развязка между системами)
      Evidence/        # Данные улик (зажигалка, фрагменты фото, письма, ключи)
      Quests/          # Данные квестов и шагов
      Dialogue/        # Наборы реплик 2–3 жителей и воспоминаний
      Palette/         # Единая палитра проекта
    Scripts/
      Core/            # GameState, EndingManager, SaveSystem, SceneLoader, Palette
      Player/          # Движение, камера, InteractionSensor, MemoryFlashController
      Interaction/     # IInteractable, замки, подбираемые улики
      Evidence/        # EvidenceInventory, EvidenceViewerUI, склейка фрагментов фото
      Puzzles/         # CipherBoxPuzzle (шкатулка с шифром), KeyLockInteractable
      Narrative/       # DialogueManager, QuestManager, SubtitleUI, NoteReaderUI
      Editor/          # Инструменты сборки и проверки сцены
```

## Паттерны, идеальные для вайбкодинга

> [!note] Главная идея — слабая связанность (Loose Coupling)
> ИИ часто ломает чужой код, если скрипты жёстко ссылаются друг на друга через `FindObjectOfType` и монолитные синглтоны. Используем **SO-события** и **интерфейсы**.

1. **`IInteractable`:** любой интерактивный объект (рычаг, фонарь, пугало, дверь) реализует один короткий интерфейс (`GetPromptText()`, `CanInteract()`, `Interact(PlayerContext)`).
2. **`ScriptableObject` Event Channels:**
   - Например: `StringEventChannelSO` (`OnDialogueRequested`), `VoidEventChannelSO` (`OnPuzzleSolved`), `QuestStepEventChannelSO`.
   - Головоломка просто вызывает `onPuzzleSolved.Raise()`, а `DialogueManager` и `DoorController` слушают событие независимо.
3. **Data-driven улики, диалоги и квесты:** тексты писем, фрагменты фотографий (`EvidenceItemSO`), диалоги с жителями и этапы квестов лежат не в C#-скриптах, а в `ScriptableObject`-ассетах — так оба разработчика и ИИ могут добавлять новые записки и загадки без правок кода.
4. **Изолированные UI-оверлеи:** экран осмотра письма/фото (`EvidenceViewerUI`) и окно ввода кода шкатулки (`CipherBoxUI`) временно ставят управление персонажем на паузу через единое событие `OnUIOverlayToggled(bool)`, не ломая контроллер.

## Git-протокол для двух друзей (чтобы ничего не сломалось)

> [!danger] Золотое правило Unity + Git
> Файлы `.unity` (сцены) и `.prefab` плохо мержатся при конфликтах. **Никогда не редактируйте одну и ту же сцену вдвоём одновременно!**

### Синхронизация Obsidian Git

Оба открываем папку `vault` внутри клона проекта как хранилище Obsidian. После первого `git pull --ff-only origin main` проверить, что в настройках сторонних плагинов включён Git. В строке состояния должна быть ветка `main`.

Каждые 5 минут при открытом Obsidian плагин добавляет изменения из `vault`, создаёт коммит при наличии правок, получает обновления и отправляет коммиты `main`. Для немедленного обмена открыть палитру команд (`Ctrl+P`) и выбрать `Git: Commit-and-sync`.

Индекс Git общий для Unity и заметок. Уже подготовленные через `git add` файлы Unity могут попасть в автоматический коммит. При работе с индексом приостановить автоматику Obsidian Git и возобновить после коммита. Перед одновременной правкой одной карточки договориться, кто меняет статус. При конфликте сверить обе версии и сохранить согласованный текст.

### Разделение зон ответственности

- **Сцены:**
  - `Bootstrap` / `Scripts/Core` / системные префабы — правит один человек (или по очереди по чёткой задаче).
  - `Zone_01`, `Zone_02`, `Zone_03` — закрепляются за конкретным автором на время работы над задачей.
  - В идеале: **один работает со скриптами и логикой в тестовой песочнице (`Sandbox_Test.unity`), второй — собирает атмосферу и левел-дизайн в `Zone_XX.unity`**.
- **Обязательные шаги перед и после сессии:**
  1. Перед началом работы проверь `git status` и на чистой рабочей копии выполни `git pull --ff-only origin main` до открытия Unity.
  2. Оба работаем в `main`. Перед коммитом добавляй только файлы своей задачи и проверяй `git diff --cached --stat`. Перед отправкой выполни `git pull --rebase origin main` на чистой рабочей копии, затем `git push origin main`. При конфликте сцены свяжись с её автором.
  3. Проверяй `git status`: папок `Library/`, `Temp/`, `obj/`, `Build/` в коммите быть не должно.
  4. **Каждому `.cs`, `.mat`, `.prefab`, `.png`, `.fbx` всегда сопутствует его `.meta`-файл.** Никогда не удаляй и не забывай `.meta` при коммите!
  5. Установи в Unity: `Edit → Project Settings → Editor → Asset Serialization → Mode: Force Text`, `Version Control → Mode: Visible Meta Files` (в Unity 6 обычно включено по умолчанию, но стоит проверить).
