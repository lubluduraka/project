---
title: "Диалоги, записки и локализация"
date: 2026-12-21
tags:
  - mechanic
  - narrative
  - localization
status: active
scripts:
  - Assets/_Game/Scripts/Narrative/DialogueManager.cs
  - Assets/_Game/Scripts/Narrative/DialogueSequenceSO.cs
  - Assets/_Game/Scripts/Narrative/ReadableNoteSO.cs
  - Assets/_Game/Scripts/Narrative/QuestStepSO.cs
  - Assets/_Game/Scripts/Core/Localization/LocalizationService.cs
  - Assets/_Game/Scripts/Core/Localization/LocalizationBootstrap.cs
  - Assets/_Game/Scripts/Core/Localization/LocalizedStringTableSO.cs
  - Assets/_Game/Scripts/Core/Localization/LocalizedTextureTableSO.cs
---

# Диалоги, записки и локализация

Назад: [[00_Start_Here|Главная]] · Связано: [[02_Interaction_System|Взаимодействие (E)]], [[03_Memory_Flash_Q|Вспышка памяти (Q)]]

> [!important] Чистая база без старого сюжета
> Все компоненты перенесены как переносимые системы **без старых сюжетных ассетов**: в проекте `0` ассетов `DialogueSequenceSO` (это проверяется в [[01_Automated_Checks|RebornChecks.Core]]).

## `DialogueManager`

Оркеструет показ `DialogueSequenceSO` и временных субтитров (в том числе шёпота памяти).

- Каналы: `OnDialogueRequested`, `OnSubtitleLineRequested`, `OnUIOverlayToggled`.
- **Блокирующие диалоги** (`sequence.LockPlayerMovement = true`): захватывают лок в [[01_Event_Channels_And_UI_Gate|UIOverlayGate]], поддерживают ручное переключение (`advanceAction`, `Space`, `Enter`, `E` при отсутствии `advanceAction`, `Button South`/`North`) и пропуск (`Esc`, `Button East`, если `AllowSkip = true`).
- **Временные субтитры** (`ShowTransientSubtitle`): не блокируют движение, не прерывают блокирующий диалог, автоматически закрываются по `duration` (`defaultAutoAdvanceDuration = 3.5s`, считается по `Time.unscaledDeltaTime`).
- Поддерживает опциональный `voiceAudioSource` для озвучки реплик.
- Реагирует на `LocalizationService.LanguageChanged` и перерисовывает текущую строку.

## Структуры данных

- **`DialogueSequenceSO`** (`Mist & Echo/Narrative/Dialogue Sequence`): `sequenceId`, `lockPlayerMovement = true`, `allowManualAdvance = true`, `allowSkip = true`, список `DialogueLine` (`speakerName`, `text`, `displayDuration = 3.5`, `isMemoryWhisper`, `voiceClip`, `speakerKey`, `textKey`).
- **`ReadableNoteSO`** (`Mist & Echo/Narrative/Readable Note`): `noteId`, `title`, `body`, `footer` и ключи локализации (`titleKey`, `bodyKey`, `footerKey`), конвертируется в неизменяемую структуру `NoteData`.
- **`QuestStepSO`** (`Mist & Echo/Quests/Step`): минимальный каркас шага (`stepId`, `stepTitleKey`, `anchorId`, `completedBy`).

## Локализация (`LocalizationService`)

Лёгкий статический сервис, безопасный к Domain Reload (`SubsystemRegistration`).

- Язык по умолчанию: **`"ru"`**, поддерживается **`"en"`**.
- Ключ в `PlayerPrefs`: `"MistAndEcho.Language"`.
- API:
  - `GetText(key, fallback)`
  - `GetTexture(key, fallback)`
  - `GetSprite(key, fallback)`
  - `SetLanguage(code, savePreference)` / `LoadSavedLanguage(fallback)`
  - событие `LanguageChanged(string)`.
- `LocalizationBootstrap` регистрирует `LocalizedStringTableSO` и `LocalizedTextureTableSO` при загрузке сцены.
- Синхронизирован в обе стороны с [[07_Save_And_Settings|SettingsManager]].
