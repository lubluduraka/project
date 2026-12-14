---
title: TASK-03 — Контроллер 3-го лица и камера Cinemachine
tags:
  - task
  - phase-1
<<<<<<< Updated upstream
status: review
=======
status: ready
>>>>>>> Stashed changes
owner: ai
phase: Phase 1
area: player
priority: 1
phase_doc: "[[Phase_1_Movement_And_First_Loop]]"
---

# TASK-03 — Контроллер 3-го лица и камера Cinemachine

## Контекст

Персонаж должен уверенно и плавно ощущаться в туманном пространстве (*Ghost of Tsushima* vibe): мягкая камера, аккуратная инерция шага, свободный обзор мышью.

## Какие файлы и сцены можно трогать

- `Assets/_Game/Scripts/Player/`
- `Assets/_Game/Prefabs/Player/`
- `Assets/_Game/Scenes/Sandbox_Test.unity`

## Что сделать

- [x] Настроить Input Actions (`Move`, `Sprint`, `Jump`, `Interact`, `Look`) через New Input System
- [x] Реализовать `ThirdPersonMover.cs` на `CharacterController`: ходьба, бег, прыжок, гравитация, плавный поворот по направлению камеры
- [x] Настроить Cinemachine FreeLook / Orbital Follow камеру с коллизиями (`CinemachineDeoccluder` / `Collider`)
- [x] Собрать префаб игрока со стилизованной заглушкой силуэта из палитры [[02_Art_Bible]] (позже подменится на модель из [[TASK-06_Curate_Free_3D_Asset_Pack]])

## Definition of Done (проверка)

- [x] Персонаж бегает, прыгает и вращается относительно камеры в Play Mode
- [x] Камера не уходит внутрь стен и холмов
- [x] Нет ошибок в Console
