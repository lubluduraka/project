---
title: "00 AI Hub — Точка входа"
tags:
  - hub
  - ai-context
  - unity
status: active
engine: Unity (URP 3D)
---

# 00 — AI Hub (Центр управления проектом)

> [!important] Инструкция для ИИ-агента
> **Проект планируется на Unity (URP 3D, синглплеер).**
> Перед тем как писать код, настраивать сцену или предлагать фичи:
> 1. Прочитай [[01_GDD_Concept]], [[02_Art_Bible]] и [[03_Tech_And_Git_Rules]].
> 2. Проверь текущую фазу в [[Roadmap_Map.canvas]] и задачи в [[Tasks_Board.base]].
> 3. Работай строго в рамках выбранной задачи из `05_Tasks/` и соблюдай правила Git для двоих.

## Краткий профиль игры

- **Жанр:** Singleplayer 3D Adventure / Environmental Puzzle / Narrative Quests
- **Движок:** Unity 6 (или Unity 2022.3+ LTS), **URP 3D**, New Input System, Cinemachine
- **Визуальный референс:** туманные пасмурные поля и руины в духе прикреплённого референса + созерцательная атмосфера *Ghost of Tsushima*
- **Подача и сюжет:** атмосферное повествование через окружение, редкие диалоги с NPC/записки и квесты с постепенным усложнением головоломок
- **Синхронизация команды (2 человека):** Git (`unity-project/` + `vault/` в одном репозитории)

## Карта документов волта

| Документ | Назначение |
|---|---|
| [[01_GDD_Concept]] | Идея, Core Loop, квесты, 3-актный Vertical Slice и жёсткий MVP Scope |
| [[02_Art_Bible]] | Визуальный референс (туман, палитра, свет, силуэты) и правила бесплатных ассетов |
| [[03_Tech_And_Git_Rules]] | Архитектура кода, Event Channels, разделение сцен и Git-правила для двоих |
| [[06_AI_Prompts_And_Workflow]] | Готовые промпты для постановки задач ИИ |
| [[Roadmap_Map.canvas]] | Визуальная схема проекта и фаз разработки |
| [[Tasks_Board.base]] | Таблица и Канбан-доска всех задач (фильтры по фазе и исполнителю) |

## Дорожная карта по фазам

1. [[04_Roadmap/Phase_0_Bootstrap_And_Git|Phase 0 — Bootstrap, Git и Visual Baseline]]
2. [[04_Roadmap/Phase_1_Movement_And_First_Loop|Phase 1 — Персонаж, камера и первый цикл]]
3. [[04_Roadmap/Phase_2_Puzzles_And_Quests|Phase 2 — Головоломки, квесты и подача истории]]
4. [[04_Roadmap/Phase_3_Atmosphere_Audio_UI|Phase 3 — Туман, звук, геймфил и UI]]
5. [[04_Roadmap/Phase_4_Polish_And_Build|Phase 4 — Плейтест и билд]]

## Активные задачи (встроенный вид)

> [!tip] Подсказка
> Если таблица ниже не рендерится, включи **Settings → Core plugins → Bases** в Obsidian (или открой [[Tasks_Board.base]] напрямую).

![[Tasks_Board.base#Active Queue]]
