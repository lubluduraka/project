---
title: LEGACY-01 — Инициализировать Unity URP 3D и Git
summary: Инициализировать Unity URP 3D и Git
legacy_id: TASK-01
slice: legacy
chapter: Исходный срез · Phase 0
phase: Phase 0
sprint: 0
sequence: 1
status: done
owner: me
ai_mode: human-only
scene_lock: Project Setup
priority: 1
area: setup
focus_q: false
depends_on: []
source: '[[Phase_0_Bootstrap_And_Git]]'
phase_doc: '[[Phase_0_Bootstrap_And_Git]]'
tags:
- task
- phase-0
- legacy-slice
aliases:
- TASK-01
- TASK-01_Init_Unity_URP_Project
---

# LEGACY-01 — Инициализировать Unity URP 3D и Git

## Контекст

Базовая настройка проекта перед началом разработки. Нужна одинаковая версия Unity у обоих участников и чистый первый коммит (Restore Point).

## Какие файлы и сцены можно трогать

- `unity-project/stilstill/` (существующий проект)
- `.gitignore` (уже подготовлен в корне)

## Что сделать

- [x] Договориться с другом об одной версии Unity (`6000.7.0f1`)
- [x] Создать проект с шаблоном **Universal 3D (URP)** в папке `unity-project/stilstill`
- [x] Установить пакеты: `Input System`, `Cinemachine`, `TextMeshPro` (+ TMP Essentials), `ProBuilder`
- [x] Проверить в *Project Settings → Editor*: `Force Text` и `Visible Meta Files`
- [x] Создать структуру папок `Assets/_Game/` из [[03_Tech_And_Git_Rules]]
- [x] Сделать `git commit` и пуш, проверить на ПК друга, что проект открывается без ошибок

## Definition of Done (проверка)

- [x] Оба разработчика открыли `unity-project/stilstill` без ошибок в Console
- [x] Папки `Library/` и `Temp/` не отслеживаются в `git status`

## Результат проверки · шаг 0

15–16.12.2026 · Unity 6000.7.0f1 · `e569d4c` и локальные правки · [[step 0|Общий отчёт и сценарий приёмки]]

Версия 6000.7.0f1, URP, пакеты, Force Text, Visible Meta Files и игнорирование Library и Temp проверены. Все восемь отметок уже стояли. По шагу 0 требуется подтверждение актуального запуска от второго разработчика.
