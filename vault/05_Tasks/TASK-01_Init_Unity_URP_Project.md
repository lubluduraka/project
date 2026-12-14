---
title: "TASK-01 — Инициализировать Unity URP 3D и Git"
tags:
  - task
  - phase-0
status: ready
owner: dev-1
phase: Phase 0
area: setup
priority: 1
phase_doc: "[[Phase_0_Bootstrap_And_Git]]"
---

# TASK-01 — Инициализировать Unity URP 3D и Git

## Контекст

Базовая настройка проекта перед началом разработки. Нужна одинаковая версия Unity у обоих участников и чистый первый коммит (Restore Point).

## Какие файлы и сцены можно трогать

- `D:\the project\unity-project\` (новый проект)
- `D:\the project\.gitignore` (уже подготовлен в корне)

## Что сделать

- [x] Договориться с другом об одной версии Unity (`Unity 6 LTS` или `2022.3 LTS`)
- [x] Создать проект с шаблоном **Universal 3D (URP)** в папке `D:\the project\unity-project` 
- [x] Установить пакеты: `Input System`, `Cinemachine`, `TextMeshPro` (+ TMP Essentials), `ProBuilder`
- [x] Проверить в *Project Settings → Editor*: `Force Text` и `Visible Meta Files`
- [x] Создать структуру папок `Assets/_Game/` из [[03_Tech_And_Git_Rules]]
- [x] Сделать `git commit` и пуш, проверить на ПК друга, что проект открывается без ошибок

## Definition of Done (проверка)

- [x] Оба разработчика открыли `unity-project` без ошибок в Console
- [x] Папки `Library/` и `Temp/` не отслеживаются в `git status`
