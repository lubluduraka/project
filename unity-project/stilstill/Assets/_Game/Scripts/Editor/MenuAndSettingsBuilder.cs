using System;
using System.Collections.Generic;
using System.IO;
using MistAndEcho.Core;
using MistAndEcho.Localization;
using MistAndEcho.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace MistAndEcho.Editor
{
    /// <summary>
    /// Builds TASK-10 assets without editing foreign gameplay scenes (Sandbox_Test / Zone_01_Shore):
    /// - Populates RU + EN menu/pause/settings keys in LocalizationStrings.asset
    /// - Builds PF_SettingsPanel.prefab, PF_PauseMenuUI.prefab, PF_MainMenuUI.prefab
    /// - Wires PF_PauseMenuUI.prefab as topmost child inside PF_NarrativeHUD.prefab
    /// - Builds live foggy coastal diorama MainMenu.unity with approved TASK-06 prefabs
    /// - Ensures MainMenu.unity is scene index 0 in EditorBuildSettings
    /// </summary>
    public static class MenuAndSettingsBuilder
    {
        public const string UIPrefabsFolder = "Assets/_Game/Prefabs/UI";
        public const string PropsPrefabsFolder = "Assets/_Game/Prefabs/Props";
        public const string MaterialsFolder = "Assets/_Game/Art/Materials";
        public const string EventsFolder = "Assets/_Game/ScriptableObjects/Events";
        public const string ScenesFolder = "Assets/_Game/Scenes";

        public const string SettingsPanelPrefabPath = UIPrefabsFolder + "/PF_SettingsPanel.prefab";
        public const string PauseMenuPrefabPath = UIPrefabsFolder + "/PF_PauseMenuUI.prefab";
        public const string MainMenuPrefabPath = UIPrefabsFolder + "/PF_MainMenuUI.prefab";
        public const string NarrativeHudPrefabPath = UIPrefabsFolder + "/PF_NarrativeHUD.prefab";
        public const string MainMenuScenePath = ScenesFolder + "/MainMenu.unity";
        public const string OverlayEventPath = EventsFolder + "/OnUIOverlayToggled.asset";
        public const string DefaultFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
        public const string PaletteAssetPath = "Assets/_Game/ScriptableObjects/Palette/MistAndEchoPalette.asset";
        public const string SkyboxMatPath = MaterialsFolder + "/M_OvercastSkybox.mat";
        public const string VolumeProfilePath = MaterialsFolder + "/OvercastVolumeProfile.asset";
        public const string MistParticleMatPath = MaterialsFolder + "/M_MenuMistParticle.mat";

        [MenuItem("Tools/Mist & Echo/TASK-10/Build Menu, Settings & Pause UI")]
        public static void BuildAllFromMenu()
        {
            BuildAllInternal(exitOnComplete: false);
        }

        public static void BuildAllBatchMode()
        {
            BuildAllInternal(exitOnComplete: true);
        }

        private static void BuildAllInternal(bool exitOnComplete)
        {
            try
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                EnsureFolderExists(UIPrefabsFolder);
                EnsureFolderExists(ScenesFolder);

                TMP_FontAsset font = LoadDefaultFont();
                BoolEventChannelSO overlayChannel = AssetDatabase.LoadAssetAtPath<BoolEventChannelSO>(OverlayEventPath);
                if (overlayChannel == null)
                    throw new FileNotFoundException($"Missing required event channel at '{OverlayEventPath}'.");

                // 1. Update LocalizationStrings.asset without opening Sandbox_Test.unity
                LocalizedStringTableSO stringTable = AssetDatabase.LoadAssetAtPath<LocalizedStringTableSO>(LocalizationTools.StringTablePath);
                if (stringTable == null)
                    throw new FileNotFoundException($"Missing LocalizationStrings.asset at '{LocalizationTools.StringTablePath}'.");

                LocalizationTools.PopulateMenuAndSettings(stringTable);
                EditorUtility.SetDirty(stringTable);

                LocalizedTextureTableSO textureTable = AssetDatabase.LoadAssetAtPath<LocalizedTextureTableSO>(LocalizationTools.TextureTablePath);
                LocalizationService.RegisterTables(stringTable, textureTable);

                // 2. Build PF_SettingsPanel.prefab
                GameObject settingsPrefab = BuildSettingsPanelPrefab(font);

                // 3. Build PF_PauseMenuUI.prefab (contains nested PF_SettingsPanel)
                GameObject pausePrefab = BuildPauseMenuPrefab(font, overlayChannel, settingsPrefab);

                // 4. Wire PF_PauseMenuUI into PF_NarrativeHUD.prefab (without touching Zone_01_Shore or Sandbox_Test)
                WirePauseMenuIntoNarrativeHud(pausePrefab);

                // 5. Build PF_MainMenuUI.prefab (contains nested PF_SettingsPanel)
                GameObject mainMenuPrefab = BuildMainMenuPrefab(font, settingsPrefab);

                // 6. Build MainMenu.unity live foggy diorama scene
                BuildMainMenuScene(mainMenuPrefab, stringTable, textureTable);

                // 7. Put MainMenu.unity first in EditorBuildSettings
                EnsureMainMenuFirstInBuildSettings();

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                Debug.Log("[MenuAndSettingsBuilder] Successfully built TASK-10 prefabs, localization keys, and MainMenu.unity.");

                if (exitOnComplete)
                    EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[MenuAndSettingsBuilder] Build failed:\n{ex}");
                if (exitOnComplete)
                    EditorApplication.Exit(1);
            }
        }

        private static GameObject BuildSettingsPanelPrefab(TMP_FontAsset font)
        {
            GameObject root = new GameObject("PF_SettingsPanel", typeof(RectTransform), typeof(CanvasGroup));
            try
            {
                StretchFull(root.GetComponent<RectTransform>());
                CanvasGroup group = root.GetComponent<CanvasGroup>();
                group.alpha = 1f;
                group.interactable = true;
                group.blocksRaycasts = true;

                // Panel root toggled active/inactive on Open/Close
                GameObject panelRoot = new GameObject("SettingsOverlayRoot", typeof(RectTransform));
                panelRoot.transform.SetParent(root.transform, false);
                StretchFull(panelRoot.GetComponent<RectTransform>());

                // Full-screen translucent dimmer
                GameObject dimmer = CreatePanelImage("BackdropDimmer", panelRoot.transform, WithAlpha(Palette.ShadowCool, 0.72f), raycastTarget: true);
                StretchFull(dimmer.GetComponent<RectTransform>());

                // Main centered card (1440 x 840 at 1920x1080 = 75% width, generous readable layout)
                GameObject card = CreatePanelImage("SettingsCard", panelRoot.transform, WithAlpha(Palette.ShadowCool, 0.96f), raycastTarget: true);
                RectTransform cardRect = card.GetComponent<RectTransform>();
                cardRect.anchorMin = new Vector2(0.5f, 0.5f);
                cardRect.anchorMax = new Vector2(0.5f, 0.5f);
                cardRect.pivot = new Vector2(0.5f, 0.5f);
                cardRect.anchoredPosition = Vector2.zero;
                cardRect.sizeDelta = new Vector2(1420f, 820f);

                UnityEngine.UI.Outline cardOutline = card.AddComponent<UnityEngine.UI.Outline>();
                cardOutline.effectColor = WithAlpha(Palette.FogMist, 0.34f);
                cardOutline.effectDistance = new Vector2(1f, -1f);

                // Top accent line
                GameObject topBar = CreatePanelImage("TopAccentLine", card.transform, Palette.AccentWarm, raycastTarget: false);
                RectTransform topBarRect = topBar.GetComponent<RectTransform>();
                topBarRect.anchorMin = new Vector2(0f, 1f);
                topBarRect.anchorMax = new Vector2(1f, 1f);
                topBarRect.pivot = new Vector2(0.5f, 1f);
                topBarRect.anchoredPosition = Vector2.zero;
                topBarRect.sizeDelta = new Vector2(0f, 3f);

                // Header
                TMP_Text headerText = CreateLocalizedText(
                    "TitleText",
                    card.transform,
                    font,
                    "settings.title",
                    "НАСТРОЙКИ",
                    32f,
                    FontStyles.Bold,
                    Palette.HeroSecondary,
                    TextAlignmentOptions.Left);
                headerText.characterSpacing = 6f;
                RectTransform headerRect = headerText.rectTransform;
                headerRect.anchorMin = new Vector2(0f, 1f);
                headerRect.anchorMax = new Vector2(1f, 1f);
                headerRect.pivot = new Vector2(0f, 1f);
                headerRect.anchoredPosition = new Vector2(48f, -32f);
                headerRect.sizeDelta = new Vector2(-96f, 44f);

                GameObject headerDivider = CreatePanelImage("HeaderDivider", card.transform, WithAlpha(Palette.FogMist, 0.25f), raycastTarget: false);
                RectTransform headerDivRect = headerDivider.GetComponent<RectTransform>();
                headerDivRect.anchorMin = new Vector2(0f, 1f);
                headerDivRect.anchorMax = new Vector2(1f, 1f);
                headerDivRect.pivot = new Vector2(0.5f, 1f);
                headerDivRect.anchoredPosition = new Vector2(0f, -88f);
                headerDivRect.sizeDelta = new Vector2(-96f, 1f);

                // Columns container
                GameObject body = new GameObject("ColumnsContainer", typeof(RectTransform), typeof(UnityEngine.UI.HorizontalLayoutGroup));
                body.transform.SetParent(card.transform, false);
                RectTransform bodyRect = body.GetComponent<RectTransform>();
                bodyRect.anchorMin = new Vector2(0f, 0f);
                bodyRect.anchorMax = new Vector2(1f, 1f);
                bodyRect.offsetMin = new Vector2(48f, 108f);
                bodyRect.offsetMax = new Vector2(-48f, -112f);

                UnityEngine.UI.HorizontalLayoutGroup bodyHlg = body.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                bodyHlg.spacing = 48f;
                bodyHlg.childAlignment = TextAnchor.UpperLeft;
                bodyHlg.childControlWidth = true;
                bodyHlg.childControlHeight = true;
                bodyHlg.childForceExpandWidth = true;
                bodyHlg.childForceExpandHeight = true;

                // Left Column: Audio + Controls
                Transform leftCol = CreateColumn("LeftColumn", body.transform);
                CreateSectionHeader(leftCol, font, "settings.section.audio", "ЗВУК");
                (UnityEngine.UI.Slider masterSlider, TMP_Text masterVal) = CreateSliderRow(leftCol, font, "MasterVolumeRow", "settings.audio.master", "Общая громкость", 0f, 1f, 0.85f, "85%");
                (UnityEngine.UI.Slider musicSlider, TMP_Text musicVal) = CreateSliderRow(leftCol, font, "MusicVolumeRow", "settings.audio.music", "Музыка / Эмбиент", 0f, 1f, 0.75f, "75%");
                (UnityEngine.UI.Slider sfxSlider, TMP_Text sfxVal) = CreateSliderRow(leftCol, font, "SfxVolumeRow", "settings.audio.sfx", "Эффекты (SFX)", 0f, 1f, 0.85f, "85%");

                CreateSpacer(leftCol, 18f);
                CreateSectionHeader(leftCol, font, "settings.section.controls", "УПРАВЛЕНИЕ И КАМЕРА");
                (UnityEngine.UI.Slider sensSlider, TMP_Text sensVal) = CreateSliderRow(leftCol, font, "SensitivityRow", "settings.controls.sensitivity", "Чувствительность камеры", GameSettingsData.MinMouseSensitivity, GameSettingsData.MaxMouseSensitivity, GameSettingsData.DefaultMouseSensitivity, "1.0x");
                (UnityEngine.UI.Slider fovSlider, TMP_Text fovVal) = CreateSliderRow(leftCol, font, "FovRow", "settings.controls.fov", "Поле зрения (FOV)", GameSettingsData.MinCameraFov, GameSettingsData.MaxCameraFov, GameSettingsData.DefaultCameraFov, "55°");
                (UnityEngine.UI.Toggle invertToggle, TMP_Text invertState) = CreateToggleRow(leftCol, font, "InvertYRow", "settings.controls.invert_y", "Инверсия оси Y", false);

                // Right Column: Language + Display & Graphics
                Transform rightCol = CreateColumn("RightColumn", body.transform);
                CreateSectionHeader(rightCol, font, "settings.section.language", "ЯЗЫК");
                (UnityEngine.UI.Button langPrev, UnityEngine.UI.Button langNext, TMP_Text langVal) = CreateSelectorRow(rightCol, font, "LanguageRow", "settings.language.label", "Язык интерфейса", "Русский");

                CreateSpacer(rightCol, 18f);
                CreateSectionHeader(rightCol, font, "settings.section.graphics", "ЭКРАН И ГРАФИКА");
                (UnityEngine.UI.Button modePrev, UnityEngine.UI.Button modeNext, TMP_Text modeVal) = CreateSelectorRow(rightCol, font, "WindowModeRow", "settings.graphics.window_mode", "Режим окна", "Без рамки");
                (UnityEngine.UI.Button resPrev, UnityEngine.UI.Button resNext, TMP_Text resVal) = CreateSelectorRow(rightCol, font, "ResolutionRow", "settings.graphics.resolution", "Разрешение экрана", "1920 × 1080");
                (UnityEngine.UI.Toggle vsyncToggle, TMP_Text vsyncState) = CreateToggleRow(rightCol, font, "VSyncRow", "settings.graphics.vsync", "Вертикальная синхронизация", true);
                (UnityEngine.UI.Button qualPrev, UnityEngine.UI.Button qualNext, TMP_Text qualVal) = CreateSelectorRow(rightCol, font, "QualityRow", "settings.graphics.quality", "Качество графики", "Среднее");
                (UnityEngine.UI.Toggle pixelToggle, TMP_Text pixelState) = CreateToggleRow(rightCol, font, "PixelationRow", "settings.graphics.pixelation", "Ретро-пикселизация", true);

                // Bottom divider & footer action buttons
                GameObject footerDivider = CreatePanelImage("FooterDivider", card.transform, WithAlpha(Palette.FogMist, 0.25f), raycastTarget: false);
                RectTransform footerDivRect = footerDivider.GetComponent<RectTransform>();
                footerDivRect.anchorMin = new Vector2(0f, 0f);
                footerDivRect.anchorMax = new Vector2(1f, 0f);
                footerDivRect.pivot = new Vector2(0.5f, 0f);
                footerDivRect.anchoredPosition = new Vector2(0f, 94f);
                footerDivRect.sizeDelta = new Vector2(-96f, 1f);

                UnityEngine.UI.Button resetBtn = CreateActionButton(
                    "ResetDefaultsButton",
                    card.transform,
                    font,
                    "settings.reset",
                    "Сбросить настройки",
                    isPrimary: false,
                    width: 280f,
                    height: 48f);
                RectTransform resetRect = resetBtn.GetComponent<RectTransform>();
                resetRect.anchorMin = new Vector2(0f, 0f);
                resetRect.anchorMax = new Vector2(0f, 0f);
                resetRect.pivot = new Vector2(0f, 0f);
                resetRect.anchoredPosition = new Vector2(48f, 24f);

                UnityEngine.UI.Button applyBackBtn = CreateActionButton(
                    "ApplyBackButton",
                    card.transform,
                    font,
                    "settings.apply_back",
                    "Применить / Назад",
                    isPrimary: true,
                    width: 280f,
                    height: 48f);
                RectTransform applyRect = applyBackBtn.GetComponent<RectTransform>();
                applyRect.anchorMin = new Vector2(1f, 0f);
                applyRect.anchorMax = new Vector2(1f, 0f);
                applyRect.pivot = new Vector2(1f, 0f);
                applyRect.anchoredPosition = new Vector2(-48f, 24f);

                SettingsMenuUI controller = root.AddComponent<SettingsMenuUI>();
                controller.BindReferences(
                    panelRoot,
                    group,
                    masterSlider, masterVal,
                    musicSlider, musicVal,
                    sfxSlider, sfxVal,
                    sensSlider, sensVal,
                    fovSlider, fovVal,
                    invertToggle, invertState,
                    langPrev, langNext, langVal,
                    modePrev, modeNext, modeVal,
                    resPrev, resNext, resVal,
                    vsyncToggle, vsyncState,
                    qualPrev, qualNext, qualVal,
                    pixelToggle, pixelState,
                    resetBtn,
                    applyBackBtn);

                panelRoot.SetActive(false);
                return PrefabUtility.SaveAsPrefabAsset(root, SettingsPanelPrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static GameObject BuildPauseMenuPrefab(
            TMP_FontAsset font,
            BoolEventChannelSO overlayChannel,
            GameObject settingsPrefab)
        {
            GameObject root = new GameObject("PF_PauseMenuUI", typeof(RectTransform), typeof(CanvasGroup));
            try
            {
                StretchFull(root.GetComponent<RectTransform>());
                CanvasGroup group = root.GetComponent<CanvasGroup>();
                group.alpha = 1f;
                group.interactable = true;
                group.blocksRaycasts = true;

                GameObject overlayRoot = new GameObject("PauseOverlayRoot", typeof(RectTransform));
                overlayRoot.transform.SetParent(root.transform, false);
                StretchFull(overlayRoot.GetComponent<RectTransform>());

                GameObject dimmer = CreatePanelImage("BackdropDimmer", overlayRoot.transform, WithAlpha(Palette.ShadowCool, 0.68f), raycastTarget: true);
                StretchFull(dimmer.GetComponent<RectTransform>());

                // Centered minimalist Pause card
                GameObject pauseCard = CreatePanelImage("PauseCard", overlayRoot.transform, WithAlpha(Palette.ShadowCool, 0.94f), raycastTarget: true);
                RectTransform cardRect = pauseCard.GetComponent<RectTransform>();
                cardRect.anchorMin = new Vector2(0.5f, 0.5f);
                cardRect.anchorMax = new Vector2(0.5f, 0.5f);
                cardRect.pivot = new Vector2(0.5f, 0.5f);
                cardRect.anchoredPosition = Vector2.zero;
                cardRect.sizeDelta = new Vector2(460f, 540f);

                UnityEngine.UI.Outline cardOutline = pauseCard.AddComponent<UnityEngine.UI.Outline>();
                cardOutline.effectColor = WithAlpha(Palette.FogMist, 0.32f);
                cardOutline.effectDistance = new Vector2(1f, -1f);

                // Left vertical AccentWarm rail on card
                GameObject rail = CreatePanelImage("AccentRail", pauseCard.transform, Palette.AccentWarm, raycastTarget: false);
                RectTransform railRect = rail.GetComponent<RectTransform>();
                railRect.anchorMin = new Vector2(0f, 0f);
                railRect.anchorMax = new Vector2(0f, 1f);
                railRect.pivot = new Vector2(0f, 0.5f);
                railRect.anchoredPosition = Vector2.zero;
                railRect.sizeDelta = new Vector2(3f, 0f);

                TMP_Text titleText = CreateLocalizedText(
                    "PauseTitle",
                    pauseCard.transform,
                    font,
                    "pause.title",
                    "ПАУЗА",
                    34f,
                    FontStyles.Bold,
                    Palette.HeroSecondary,
                    TextAlignmentOptions.Left);
                titleText.characterSpacing = 8f;
                RectTransform titleRect = titleText.rectTransform;
                titleRect.anchorMin = new Vector2(0f, 1f);
                titleRect.anchorMax = new Vector2(1f, 1f);
                titleRect.pivot = new Vector2(0f, 1f);
                titleRect.anchoredPosition = new Vector2(40f, -34f);
                titleRect.sizeDelta = new Vector2(-80f, 46f);

                TMP_Text hintText = CreateLocalizedText(
                    "PauseHint",
                    pauseCard.transform,
                    font,
                    "pause.hint",
                    "[Esc] Вернуться в игру",
                    16f,
                    FontStyles.Normal,
                    Palette.FogMist,
                    TextAlignmentOptions.Left);
                RectTransform hintRect = hintText.rectTransform;
                hintRect.anchorMin = new Vector2(0f, 1f);
                hintRect.anchorMax = new Vector2(1f, 1f);
                hintRect.pivot = new Vector2(0f, 1f);
                hintRect.anchoredPosition = new Vector2(40f, -84f);
                hintRect.sizeDelta = new Vector2(-80f, 26f);

                // Button stack
                GameObject btnStack = new GameObject("ButtonStack", typeof(RectTransform), typeof(UnityEngine.UI.VerticalLayoutGroup));
                btnStack.transform.SetParent(pauseCard.transform, false);
                RectTransform stackRect = btnStack.GetComponent<RectTransform>();
                stackRect.anchorMin = new Vector2(0f, 0f);
                stackRect.anchorMax = new Vector2(1f, 1f);
                stackRect.offsetMin = new Vector2(36f, 36f);
                stackRect.offsetMax = new Vector2(-36f, -132f);

                UnityEngine.UI.VerticalLayoutGroup vlg = btnStack.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
                vlg.spacing = 12f;
                vlg.childAlignment = TextAnchor.UpperCenter;
                vlg.childControlWidth = true;
                vlg.childControlHeight = false;
                vlg.childForceExpandWidth = true;
                vlg.childForceExpandHeight = false;

                UnityEngine.UI.Button resumeBtn = CreateStylizedMenuButton("ResumeButton", btnStack.transform, font, "pause.resume", "Продолжить", 56f);
                UnityEngine.UI.Button settingsBtn = CreateStylizedMenuButton("SettingsButton", btnStack.transform, font, "pause.settings", "Настройки", 56f);
                UnityEngine.UI.Button restartBtn = CreateStylizedMenuButton("RestartZoneButton", btnStack.transform, font, "pause.restart", "Рестарт зоны", 56f);
                UnityEngine.UI.Button mainMenuBtn = CreateStylizedMenuButton("MainMenuButton", btnStack.transform, font, "pause.main_menu", "В главное меню", 56f);
                UnityEngine.UI.Button quitBtn = CreateStylizedMenuButton("QuitButton", btnStack.transform, font, "pause.quit", "Выход", 56f);

                // Confirmation dialog for returning to Main Menu
                (GameObject confirmRoot, UnityEngine.UI.Button confirmYes, UnityEngine.UI.Button confirmNo) = CreateConfirmDialog(
                    "ConfirmMainMenuDialog",
                    overlayRoot.transform,
                    font,
                    "pause.confirm_menu.title",
                    "Выйти в главное меню?",
                    "pause.confirm_menu.body",
                    "Несохранённый прогресс в текущей зоне может быть потерян.");
                confirmRoot.SetActive(false);

                // Nested reusable Settings panel
                GameObject settingsInstance = (GameObject)PrefabUtility.InstantiatePrefab(settingsPrefab, overlayRoot.transform);
                settingsInstance.name = "PF_SettingsPanel";
                SettingsMenuUI settingsUi = settingsInstance.GetComponent<SettingsMenuUI>();

                PauseMenuController controller = root.AddComponent<PauseMenuController>();
                controller.BindReferences(
                    overlayChannel,
                    overlayRoot,
                    group,
                    pauseCard,
                    settingsUi,
                    confirmRoot,
                    resumeBtn,
                    settingsBtn,
                    restartBtn,
                    mainMenuBtn,
                    quitBtn,
                    confirmYes,
                    confirmNo);

                overlayRoot.SetActive(false);
                group.alpha = 0f;
                group.interactable = false;
                group.blocksRaycasts = false;
                return PrefabUtility.SaveAsPrefabAsset(root, PauseMenuPrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static GameObject BuildMainMenuPrefab(TMP_FontAsset font, GameObject settingsPrefab)
        {
            GameObject root = new GameObject("PF_MainMenuUI", typeof(RectTransform));
            try
            {
                StretchFull(root.GetComponent<RectTransform>());

                GameObject contentRoot = new GameObject("MainMenuContent", typeof(RectTransform), typeof(CanvasGroup));
                contentRoot.transform.SetParent(root.transform, false);
                StretchFull(contentRoot.GetComponent<RectTransform>());
                CanvasGroup contentGroup = contentRoot.GetComponent<CanvasGroup>();
                contentGroup.alpha = 1f;
                contentGroup.interactable = true;
                contentGroup.blocksRaycasts = true;

                // Soft feathered left atmospheric scrim so text is always crisp over fog without a harsh edge
                CreateFeatheredLeftScrim(contentRoot.transform);

                // Left-aligned asymmetric menu block
                GameObject leftBlock = new GameObject("LeftMenuColumn", typeof(RectTransform));
                leftBlock.transform.SetParent(contentRoot.transform, false);
                RectTransform blockRect = leftBlock.GetComponent<RectTransform>();
                blockRect.anchorMin = new Vector2(0f, 0.5f);
                blockRect.anchorMax = new Vector2(0f, 0.5f);
                blockRect.pivot = new Vector2(0f, 0.5f);
                blockRect.anchoredPosition = new Vector2(88f, 24f);
                blockRect.sizeDelta = new Vector2(520f, 520f);

                // Game Title: MIST & ECHO (guaranteed single line, no wrap collision with subtitle)
                TMP_Text titleText = CreateLocalizedText(
                    "TitleText",
                    leftBlock.transform,
                    font,
                    "menu.title",
                    "MIST & ECHO",
                    48f,
                    FontStyles.Bold,
                    Palette.HeroSecondary,
                    TextAlignmentOptions.Left);
                titleText.characterSpacing = 8f;
                titleText.textWrappingMode = TextWrappingModes.NoWrap;
                RectTransform titleRect = titleText.rectTransform;
                titleRect.anchorMin = new Vector2(0f, 1f);
                titleRect.anchorMax = new Vector2(1f, 1f);
                titleRect.pivot = new Vector2(0f, 1f);
                titleRect.anchoredPosition = new Vector2(0f, 0f);
                titleRect.sizeDelta = new Vector2(0f, 62f);

                // Subtitle in FogMist (lightened slightly toward HeroSecondary for clean contrast on dark scrim)
                TMP_Text subtitleText = CreateLocalizedText(
                    "SubtitleText",
                    leftBlock.transform,
                    font,
                    "menu.subtitle",
                    "Туманы берега Эшвик",
                    20f,
                    FontStyles.Normal,
                    Color.Lerp(Palette.FogMist, Palette.HeroSecondary, 0.25f),
                    TextAlignmentOptions.Left);
                subtitleText.characterSpacing = 3.5f;
                subtitleText.textWrappingMode = TextWrappingModes.NoWrap;
                RectTransform subtitleRect = subtitleText.rectTransform;
                subtitleRect.anchorMin = new Vector2(0f, 1f);
                subtitleRect.anchorMax = new Vector2(1f, 1f);
                subtitleRect.pivot = new Vector2(0f, 1f);
                subtitleRect.anchoredPosition = new Vector2(2f, -68f);
                subtitleRect.sizeDelta = new Vector2(0f, 32f);

                // Button group with dynamic AccentWarm vertical divider that auto-fits 3 or 4 visible buttons
                GameObject buttonsGroup = new GameObject(
                    "MenuButtonsGroup",
                    typeof(RectTransform),
                    typeof(UnityEngine.UI.HorizontalLayoutGroup),
                    typeof(UnityEngine.UI.ContentSizeFitter));
                buttonsGroup.transform.SetParent(leftBlock.transform, false);
                RectTransform groupRect = buttonsGroup.GetComponent<RectTransform>();
                groupRect.anchorMin = new Vector2(0f, 1f);
                groupRect.anchorMax = new Vector2(1f, 1f);
                groupRect.pivot = new Vector2(0f, 1f);
                groupRect.anchoredPosition = new Vector2(0f, -138f);
                groupRect.sizeDelta = new Vector2(0f, 220f);

                UnityEngine.UI.HorizontalLayoutGroup groupHlg = buttonsGroup.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                groupHlg.spacing = 18f;
                groupHlg.childAlignment = TextAnchor.UpperLeft;
                groupHlg.childControlWidth = true;
                groupHlg.childControlHeight = true;
                groupHlg.childForceExpandWidth = false;
                groupHlg.childForceExpandHeight = true;

                UnityEngine.UI.ContentSizeFitter groupFitter = buttonsGroup.GetComponent<UnityEngine.UI.ContentSizeFitter>();
                groupFitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
                groupFitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

                // Thin vertical AccentWarm divider stretched to the exact height of visible menu buttons
                GameObject verticalBar = CreatePanelImage("AccentVerticalDivider", buttonsGroup.transform, Palette.AccentWarm, raycastTarget: false);
                UnityEngine.UI.LayoutElement barLe = verticalBar.AddComponent<UnityEngine.UI.LayoutElement>();
                barLe.minWidth = 3f;
                barLe.preferredWidth = 3f;
                barLe.flexibleWidth = 0f;

                // Buttons container to the right of the vertical accent bar
                GameObject btnList = new GameObject(
                    "MenuButtons",
                    typeof(RectTransform),
                    typeof(UnityEngine.UI.VerticalLayoutGroup),
                    typeof(UnityEngine.UI.LayoutElement));
                btnList.transform.SetParent(buttonsGroup.transform, false);
                UnityEngine.UI.LayoutElement listLe = btnList.GetComponent<UnityEngine.UI.LayoutElement>();
                listLe.flexibleWidth = 1f;

                UnityEngine.UI.VerticalLayoutGroup vlg = btnList.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
                vlg.spacing = 14f;
                vlg.childAlignment = TextAnchor.UpperLeft;
                vlg.childControlWidth = true;
                vlg.childControlHeight = true;
                vlg.childForceExpandWidth = true;
                vlg.childForceExpandHeight = false;

                UnityEngine.UI.Button continueBtn = CreateStylizedMenuButton("ContinueButton", btnList.transform, font, "menu.continue", "Продолжить", 58f);
                UnityEngine.UI.Button newGameBtn = CreateStylizedMenuButton("NewGameButton", btnList.transform, font, "menu.new_game", "Новая игра", 58f);
                UnityEngine.UI.Button settingsBtn = CreateStylizedMenuButton("SettingsButton", btnList.transform, font, "menu.settings", "Настройки", 58f);
                UnityEngine.UI.Button quitBtn = CreateStylizedMenuButton("QuitButton", btnList.transform, font, "menu.quit", "Выход", 58f);

                // Bottom-right status bar: version + quick RU/EN language toggle
                GameObject cornerBar = new GameObject("BottomRightBar", typeof(RectTransform), typeof(UnityEngine.UI.HorizontalLayoutGroup));
                cornerBar.transform.SetParent(contentRoot.transform, false);
                RectTransform cornerRect = cornerBar.GetComponent<RectTransform>();
                cornerRect.anchorMin = new Vector2(1f, 0f);
                cornerRect.anchorMax = new Vector2(1f, 0f);
                cornerRect.pivot = new Vector2(1f, 0f);
                cornerRect.anchoredPosition = new Vector2(-44f, 34f);
                cornerRect.sizeDelta = new Vector2(240f, 40f);

                UnityEngine.UI.HorizontalLayoutGroup cornerHlg = cornerBar.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                cornerHlg.spacing = 16f;
                cornerHlg.childAlignment = TextAnchor.MiddleRight;
                cornerHlg.childControlWidth = false;
                cornerHlg.childControlHeight = false;
                cornerHlg.childForceExpandWidth = false;
                cornerHlg.childForceExpandHeight = false;

                TMP_Text versionLbl = CreatePlainText("VersionLabel", cornerBar.transform, font, "0.2.0 BETA", 16f, FontStyles.Normal, Color.Lerp(Palette.FogMist, Palette.HeroSecondary, 0.35f), TextAlignmentOptions.Right);
                versionLbl.rectTransform.sizeDelta = new Vector2(110f, 36f);

                (UnityEngine.UI.Button langBtn, TMP_Text langLbl) = CreateCompactCornerButton("QuickLanguageButton", cornerBar.transform, font, "RU", 78f, 36f);

                // Compact New Game confirmation dialog
                (GameObject confirmRoot, UnityEngine.UI.Button confirmYes, UnityEngine.UI.Button confirmCancel) = CreateConfirmDialog(
                    "ConfirmNewGameDialog",
                    root.transform,
                    font,
                    "menu.confirm_new_game.title",
                    "Начать заново?",
                    "menu.confirm_new_game.body",
                    "Текущий чекпоинт будет удалён. Вы уверены, что хотите начать с берега?");
                confirmRoot.SetActive(false);

                // Reusable Settings panel nested inside MainMenuUI
                GameObject settingsInstance = (GameObject)PrefabUtility.InstantiatePrefab(settingsPrefab, root.transform);
                settingsInstance.name = "PF_SettingsPanel";
                SettingsMenuUI settingsUi = settingsInstance.GetComponent<SettingsMenuUI>();

                MainMenuUI controller = root.AddComponent<MainMenuUI>();
                var menuData = new SerializedObject(controller);
                var episodes = menuData.FindProperty("episodes");
                var paths = Directory.GetFiles("Assets/_Game/ScriptableObjects/Dialogue", "DLG_*.asset");
                Array.Sort(paths, StringComparer.Ordinal);
                foreach (var path in paths)
                {
                    if (!char.IsDigit(Path.GetFileName(path)[4])) continue;
                    int index = episodes.arraySize++;
                    episodes.GetArrayElementAtIndex(index).objectReferenceValue = AssetDatabase.LoadMainAssetAtPath(path.Replace('\\','/'));
                }
                menuData.ApplyModifiedPropertiesWithoutUndo();
                controller.BindReferences(
                    contentRoot,
                    contentGroup,
                    settingsUi,
                    confirmRoot,
                    continueBtn,
                    newGameBtn,
                    settingsBtn,
                    quitBtn,
                    confirmYes,
                    confirmCancel,
                    versionLbl,
                    langBtn,
                    langLbl);

                return PrefabUtility.SaveAsPrefabAsset(root, MainMenuPrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void WirePauseMenuIntoNarrativeHud(GameObject pausePrefab)
        {
            if (!File.Exists(Path.GetFullPath(NarrativeHudPrefabPath)))
                return;

            using (var scope = new PrefabUtility.EditPrefabContentsScope(NarrativeHudPrefabPath))
            {
                GameObject hudRoot = scope.prefabContentsRoot;
                PauseMenuController[] existing = hudRoot.GetComponentsInChildren<PauseMenuController>(true);
                for (int i = 0; i < existing.Length; i++)
                    UnityEngine.Object.DestroyImmediate(existing[i].gameObject);

                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(pausePrefab, hudRoot.transform);
                instance.name = "PF_PauseMenuUI";
                instance.transform.SetAsLastSibling();
            }
        }

        private static void BuildMainMenuScene(
            GameObject mainMenuUiPrefab,
            LocalizedStringTableSO stringTable,
            LocalizedTextureTableSO textureTable)
        {
            PaletteSettingsSO palette = AssetDatabase.LoadAssetAtPath<PaletteSettingsSO>(PaletteAssetPath);
            Material skyboxMat = AssetDatabase.LoadAssetAtPath<Material>(SkyboxMatPath);
            VolumeProfile volumeProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);

            if (skyboxMat == null)
                throw new FileNotFoundException($"Missing skybox material at '{SkyboxMatPath}'.");
            if (volumeProfile == null)
                throw new FileNotFoundException($"Missing VolumeProfile at '{VolumeProfilePath}'.");

            Color fogMist = palette != null ? palette.fogMist : Palette.FogMist;
            Color overcastSky = palette != null ? palette.overcastSky : Palette.OvercastSky;
            Color shadowCool = palette != null ? palette.shadowCool : Palette.ShadowCool;
            Color accentWarm = palette != null ? palette.accentWarm : Palette.AccentWarm;
            float fogDensity = palette != null ? palette.fogDensity : 0.032f;

            Material matGround = AssetDatabase.LoadAssetAtPath<Material>(MaterialsFolder + "/M_GroundMuted.mat");
            Material matShadow = AssetDatabase.LoadAssetAtPath<Material>(MaterialsFolder + "/M_ShadowCool.mat");
            Material matTimber = AssetDatabase.LoadAssetAtPath<Material>(MaterialsFolder + "/M_TimberDark.mat");
            Material matAccentWarm = AssetDatabase.LoadAssetAtPath<Material>(MaterialsFolder + "/M_AccentWarm_Emissive.mat");
            Material matMistParticle = EnsureMistParticleMaterial();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // RenderSettings matching Art Bible
            RenderSettings.skybox = skyboxMat;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fogMist;
            RenderSettings.fogDensity = fogDensity;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = overcastSky;
            RenderSettings.ambientEquatorColor = fogMist;
            RenderSettings.ambientGroundColor = Color.Lerp(shadowCool, Palette.GroundMuted, 0.45f);
            RenderSettings.reflectionIntensity = 0.55f;

            // Main Camera (positioned so focal pier/lantern sits center-right, keeping left side clean for UI)
            GameObject cameraRig = new GameObject("MainCameraRig");
            cameraRig.transform.position = new Vector3(-3.6f, 2.05f, -8.8f);
            cameraRig.transform.rotation = Quaternion.Euler(2.0f, 15.5f, 0f);

            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(cameraRig.transform, false);
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.backgroundColor = fogMist;
            cam.fieldOfView = 48f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 180f;
            camGo.AddComponent<AudioListener>();

            UniversalAdditionalCameraData camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderType = CameraRenderType.Base;
            camData.renderPostProcessing = true;
            camData.volumeLayerMask = ~0;
            camData.antialiasing = AntialiasingMode.None;

            // Overcast Directional Light
            GameObject sunGo = new GameObject("Directional Light");
            sunGo.transform.rotation = Quaternion.Euler(30f, -38f, 0f);
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = Color.Lerp(Color.white, fogMist, 0.30f);
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.42f;
            sunGo.AddComponent<UniversalAdditionalLightData>();
            RenderSettings.sun = sun;

            // Global Post-Processing Volume (ACES, Bloom, Vignette)
            GameObject volumeGo = new GameObject("Global Volume");
            Volume volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 0f;
            volume.weight = 1f;
            volume.sharedProfile = volumeProfile;

            // Live 3D Misty Coastal Diorama
            GameObject diorama = new GameObject("Environment_MainMenuDiorama");

            // Shore ground gently sloping into dark coastal water beneath the pier (zero Default-Material)
            CreateScenePrimitive("Shore_Ground", PrimitiveType.Plane, diorama.transform,
                new Vector3(-24.0f, 0.30f, 8f), new Vector3(0f, 0f, -2.0f), new Vector3(5.4f, 1f, 12f), matGround);
            CreateScenePrimitive("Misty_Water", PrimitiveType.Plane, diorama.transform,
                new Vector3(16f, -0.22f, 24f), Vector3.zero, new Vector3(24f, 1f, 24f), matShadow);

            // Distant fog-dissolved hills
            CreateScenePrimitive("DistantHill_Left", PrimitiveType.Sphere, diorama.transform,
                new Vector3(-22f, -4.5f, 44f), Vector3.zero, new Vector3(36f, 14f, 24f), matGround);
            CreateScenePrimitive("DistantHill_Right", PrimitiveType.Sphere, diorama.transform,
                new Vector3(26f, -5.0f, 52f), Vector3.zero, new Vector3(40f, 15f, 26f), matGround);

            // Approved TASK-06 prefabs composition (cleanly separated, zero prop intersection)
            PlacePropPrefab("PF_Pier.prefab", "Pier_CenterRight", diorama.transform,
                new Vector3(3.6f, -0.18f, 4.4f), new Vector3(0f, -18f, 0f), Vector3.one);
            PlacePropPrefab("PF_BoatWreck.prefab", "BoatWreck_Shore", diorama.transform,
                new Vector3(-0.35f, -0.04f, 0.25f), new Vector3(0f, 44f, 0f), Vector3.one);

            PlacePropPrefab("PF_Rock_A.prefab", "Rock_LeftShore", diorama.transform,
                new Vector3(-3.3f, -0.05f, 3.4f), new Vector3(0f, 20f, 0f), new Vector3(1.05f, 0.85f, 1.05f));
            PlacePropPrefab("PF_Rock_B.prefab", "Rock_NearBoat", diorama.transform,
                new Vector3(-1.9f, -0.05f, -0.9f), new Vector3(0f, -35f, 0f), Vector3.one);
            PlacePropPrefab("PF_Rock_A.prefab", "Rock_FarRight", diorama.transform,
                new Vector3(7.6f, -0.2f, 9.8f), new Vector3(0f, 110f, 0f), new Vector3(1.3f, 1.1f, 1.2f));

            // Lantern post + single hanging Kerosene Lantern suspended accurately from the post's hook arm
            GameObject lanternPost = PlacePropPrefab("PF_LanternPost.prefab", "LanternPost_Focal", diorama.transform,
                new Vector3(2.35f, -0.05f, 2.35f), new Vector3(0f, -68f, 0f), Vector3.one);

            // Disable PF_LanternPost's built-in static Wick light so only the swaying lantern's PointLight illuminates the scene
            Vector3 hookWorldPos = new Vector3(1.95f, 2.22f, 2.50f);
            if (lanternPost != null)
            {
                Light[] postLights = lanternPost.GetComponentsInChildren<Light>(true);
                for (int i = 0; i < postLights.Length; i++)
                    postLights[i].enabled = false;

                hookWorldPos = lanternPost.transform.TransformPoint(new Vector3(0f, 2.26f, 0.43f));
            }

            GameObject lanternPivot = new GameObject("Lantern_SwayPivot");
            lanternPivot.transform.SetParent(diorama.transform, false);
            lanternPivot.transform.position = hookWorldPos;

            GameObject lanternObj = PlacePropPrefab("PF_KeroseneLantern.prefab", "KeroseneLantern_Focal", lanternPivot.transform,
                new Vector3(0f, -0.40f, 0f), Vector3.zero, Vector3.one);

            Light lanternLight = null;
            if (lanternObj != null)
            {
                lanternLight = lanternObj.GetComponentInChildren<Light>(true);
                if (lanternLight != null)
                {
                    lanternLight.enabled = true;
                    lanternLight.color = accentWarm;
                    lanternLight.intensity = 7.2f;
                    lanternLight.range = 14f;
                    lanternLight.shadows = LightShadows.Soft;
                }
            }
            else
            {
                CreateScenePrimitive("Fallback_LanternFlame", PrimitiveType.Sphere, lanternPivot.transform,
                    new Vector3(0f, -0.22f, 0f), Vector3.zero, new Vector3(0.24f, 0.30f, 0.24f), matAccentWarm);
            }

            if (lanternLight == null)
            {
                GameObject lanternLightGo = new GameObject("Lantern_WarmLight");
                lanternLightGo.transform.SetParent(lanternPivot.transform, false);
                lanternLightGo.transform.localPosition = new Vector3(0f, -0.24f, 0f);
                lanternLight = lanternLightGo.AddComponent<Light>();
                lanternLight.type = LightType.Point;
                lanternLight.color = accentWarm;
                lanternLight.intensity = 7.2f;
                lanternLight.range = 14f;
                lanternLight.shadows = LightShadows.Soft;
                lanternLightGo.AddComponent<UniversalAdditionalLightData>();
            }

            // Utility poles receding into the mist + sagging dark power wires attached cleanly at upper crossarm height
            GameObject pole1 = PlacePropPrefab("PF_UtilityPole.prefab", "UtilityPole_Near", diorama.transform,
                new Vector3(5.8f, 0f, 8.6f), new Vector3(0f, -15f, 0f), Vector3.one);
            GameObject pole2 = PlacePropPrefab("PF_UtilityPole.prefab", "UtilityPole_Mid", diorama.transform,
                new Vector3(9.6f, 0f, 21.8f), new Vector3(0f, -12f, 0f), Vector3.one);
            GameObject pole3 = PlacePropPrefab("PF_UtilityPole.prefab", "UtilityPole_Far", diorama.transform,
                new Vector3(14.0f, 0f, 36.2f), new Vector3(0f, -10f, 0f), Vector3.one);

            const float poleWireHeight = 5.85f;
            if (pole1 != null && pole2 != null)
                CreateSaggingWire("Wire_NearToMid", diorama.transform, pole1.transform.position + new Vector3(0f, poleWireHeight, 0f), pole2.transform.position + new Vector3(0f, poleWireHeight, 0f), matTimber);
            if (pole2 != null && pole3 != null)
                CreateSaggingWire("Wire_MidToFar", diorama.transform, pole2.transform.position + new Vector3(0f, poleWireHeight, 0f), pole3.transform.position + new Vector3(0f, poleWireHeight, 0f), matTimber);

            // Perched crow silhouette on lantern post top + dry grass tufts
            PlacePropPrefab("PF_Crow.prefab", "Crow_Silhouette", diorama.transform,
                new Vector3(2.35f, 2.52f, 2.35f), new Vector3(0f, -125f, 0f), Vector3.one);
            PlacePropPrefab("PF_GrassTuft_A.prefab", "Grass_1", diorama.transform, new Vector3(-1.3f, 0f, 1.8f), new Vector3(0f, 14f, 0f), Vector3.one);
            PlacePropPrefab("PF_GrassTuft_B.prefab", "Grass_2", diorama.transform, new Vector3(0.9f, 0f, 2.9f), new Vector3(0f, 65f, 0f), Vector3.one);
            PlacePropPrefab("PF_GrassTuft_A.prefab", "Grass_3", diorama.transform, new Vector3(-2.6f, 0f, 0.8f), new Vector3(0f, 130f, 0f), Vector3.one);
            PlacePropPrefab("PF_GrassTuft_B.prefab", "Grass_4", diorama.transform, new Vector3(4.1f, 0f, 6.8f), new Vector3(0f, 210f, 0f), Vector3.one);
            PlacePropPrefab("PF_FenceSection.prefab", "Fence_Shore", diorama.transform, new Vector3(-2.2f, 0f, 6.8f), new Vector3(0f, 18f, 0f), Vector3.one);

            // Subtle drifting mist particles near lantern
            CreateMistParticles(diorama.transform, new Vector3(2.2f, 1.4f, 3.2f), matMistParticle, fogMist);

            // Gentle camera sway & lantern light flicker
            MainMenuBackdropMotion backdropMotion = diorama.AddComponent<MainMenuBackdropMotion>();
            backdropMotion.Bind(camGo.transform, lanternPivot.transform, lanternLight, 7.2f);

            // LocalizationBootstrap
            GameObject locGo = new GameObject("LocalizationBootstrap");
            LocalizationBootstrap locBootstrap = locGo.AddComponent<LocalizationBootstrap>();
            locBootstrap.Configure(stringTable, textureTable, LocalizationService.DefaultLanguage, useSavedLanguage: true);

            // EventSystem with New Input System UI module
            GameObject esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            esGo.GetComponent<EventSystem>().sendNavigationEvents = true;

            // Main Menu Overlay Canvas (1920x1080 ScaleWithScreenSize, Match 0.5)
            GameObject canvasGo = new GameObject(
                "MainMenuCanvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(UnityEngine.UI.CanvasScaler),
                typeof(UnityEngine.UI.GraphicRaycaster));

            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            UnityEngine.UI.CanvasScaler scaler = canvasGo.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            GameObject uiInstance = (GameObject)PrefabUtility.InstantiatePrefab(mainMenuUiPrefab, canvasGo.transform);
            uiInstance.name = "PF_MainMenuUI";

            if (!EditorSceneManager.SaveScene(scene, MainMenuScenePath))
                throw new IOException($"Failed to save '{MainMenuScenePath}'.");
        }

        private static void EnsureMainMenuFirstInBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>();
            scenes.Add(new EditorBuildSettingsScene(MainMenuScenePath, true));

            EditorBuildSettingsScene[] existing = EditorBuildSettings.scenes;
            if (existing != null)
            {
                for (int i = 0; i < existing.Length; i++)
                {
                    if (string.Equals(existing[i].path, MainMenuScenePath, StringComparison.OrdinalIgnoreCase))
                        continue;

                    scenes.Add(existing[i]);
                }
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // --- UI Builder Helpers ---

        private static Transform CreateColumn(string name, Transform parent)
        {
            GameObject col = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.VerticalLayoutGroup));
            col.transform.SetParent(parent, false);
            UnityEngine.UI.VerticalLayoutGroup vlg = col.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vlg.spacing = 12f;
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            return col.transform;
        }

        private static void CreateSectionHeader(Transform parent, TMP_FontAsset font, string locKey, string fallback)
        {
            GameObject holder = new GameObject("Section_" + locKey, typeof(RectTransform));
            holder.transform.SetParent(parent, false);
            holder.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 34f);

            TMP_Text txt = CreateLocalizedText("Label", holder.transform, font, locKey, fallback, 16f, FontStyles.Bold, Palette.AccentWarm, TextAlignmentOptions.Left);
            txt.characterSpacing = 4f;
            RectTransform rt = txt.rectTransform;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.offsetMin = new Vector2(0f, 6f);
            rt.offsetMax = Vector2.zero;

            GameObject line = CreatePanelImage("Underline", holder.transform, WithAlpha(Palette.AccentWarm, 0.35f), raycastTarget: false);
            RectTransform lineRt = line.GetComponent<RectTransform>();
            lineRt.anchorMin = new Vector2(0f, 0f);
            lineRt.anchorMax = new Vector2(1f, 0f);
            lineRt.pivot = new Vector2(0.5f, 0f);
            lineRt.anchoredPosition = Vector2.zero;
            lineRt.sizeDelta = new Vector2(0f, 1f);
        }

        private static void CreateSpacer(Transform parent, float height)
        {
            GameObject sp = new GameObject("Spacer", typeof(RectTransform));
            sp.transform.SetParent(parent, false);
            sp.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, height);
        }

        private static (UnityEngine.UI.Slider, TMP_Text) CreateSliderRow(
            Transform parent,
            TMP_FontAsset font,
            string rowName,
            string labelKey,
            string fallbackLabel,
            float min,
            float max,
            float initial,
            string initialDisplay)
        {
            GameObject row = CreatePanelImage(rowName, parent, WithAlpha(Palette.HeroPrimary, 0.52f), raycastTarget: false);
            row.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 54f);

            TMP_Text label = CreateLocalizedText("Label", row.transform, font, labelKey, fallbackLabel, 18f, FontStyles.Normal, Palette.HeroSecondary, TextAlignmentOptions.Left);
            RectTransform lrt = label.rectTransform;
            lrt.anchorMin = new Vector2(0f, 0f);
            lrt.anchorMax = new Vector2(0.46f, 1f);
            lrt.offsetMin = new Vector2(16f, 0f);
            lrt.offsetMax = new Vector2(-8f, 0f);

            // Slider
            GameObject sliderGo = new GameObject("Slider", typeof(RectTransform), typeof(UnityEngine.UI.Slider));
            sliderGo.transform.SetParent(row.transform, false);
            RectTransform srt = sliderGo.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0.47f, 0.5f);
            srt.anchorMax = new Vector2(0.84f, 0.5f);
            srt.pivot = new Vector2(0.5f, 0.5f);
            srt.anchoredPosition = Vector2.zero;
            srt.sizeDelta = new Vector2(0f, 24f);

            GameObject bg = CreatePanelImage("TrackBackground", sliderGo.transform, WithAlpha(Palette.TimberDark, 0.95f), raycastTarget: true);
            RectTransform bgRt = bg.GetComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 0.5f);
            bgRt.anchorMax = new Vector2(1f, 0.5f);
            bgRt.sizeDelta = new Vector2(0f, 6f);

            GameObject fillArea = new GameObject("FillArea", typeof(RectTransform));
            fillArea.transform.SetParent(sliderGo.transform, false);
            RectTransform fillAreaRt = fillArea.GetComponent<RectTransform>();
            fillAreaRt.anchorMin = new Vector2(0f, 0.5f);
            fillAreaRt.anchorMax = new Vector2(1f, 0.5f);
            fillAreaRt.sizeDelta = new Vector2(0f, 6f);

            GameObject fill = CreatePanelImage("Fill", fillArea.transform, Palette.AccentWarm, raycastTarget: false);
            StretchFull(fill.GetComponent<RectTransform>());

            GameObject handleArea = new GameObject("HandleSlideArea", typeof(RectTransform));
            handleArea.transform.SetParent(sliderGo.transform, false);
            RectTransform handleAreaRt = handleArea.GetComponent<RectTransform>();
            StretchFull(handleAreaRt);
            handleAreaRt.offsetMin = new Vector2(7f, 0f);
            handleAreaRt.offsetMax = new Vector2(-7f, 0f);

            GameObject handle = CreatePanelImage("Handle", handleArea.transform, Color.white, raycastTarget: true);
            RectTransform handleRt = handle.GetComponent<RectTransform>();
            handleRt.sizeDelta = new Vector2(14f, 22f);

            UnityEngine.UI.Slider slider = sliderGo.GetComponent<UnityEngine.UI.Slider>();
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = initial;
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.handleRect = handleRt;
            slider.targetGraphic = handle.GetComponent<UnityEngine.UI.Image>();
            slider.colors = CreateControlColorBlock(Palette.HeroSecondary, Palette.AccentWarm);

            TMP_Text valueText = CreatePlainText("ValueText", row.transform, font, initialDisplay, 18f, FontStyles.Bold, Palette.AccentWarm, TextAlignmentOptions.Right);
            RectTransform vrt = valueText.rectTransform;
            vrt.anchorMin = new Vector2(0.85f, 0f);
            vrt.anchorMax = new Vector2(1f, 1f);
            vrt.offsetMin = Vector2.zero;
            vrt.offsetMax = new Vector2(-16f, 0f);

            return (slider, valueText);
        }

        private static (UnityEngine.UI.Toggle, TMP_Text) CreateToggleRow(
            Transform parent,
            TMP_FontAsset font,
            string rowName,
            string labelKey,
            string fallbackLabel,
            bool initial)
        {
            GameObject row = CreatePanelImage(rowName, parent, WithAlpha(Palette.HeroPrimary, 0.52f), raycastTarget: false);
            row.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 54f);

            TMP_Text label = CreateLocalizedText("Label", row.transform, font, labelKey, fallbackLabel, 18f, FontStyles.Normal, Palette.HeroSecondary, TextAlignmentOptions.Left);
            RectTransform lrt = label.rectTransform;
            lrt.anchorMin = new Vector2(0f, 0f);
            lrt.anchorMax = new Vector2(0.68f, 1f);
            lrt.offsetMin = new Vector2(16f, 0f);
            lrt.offsetMax = new Vector2(-8f, 0f);

            GameObject toggleGo = new GameObject("Toggle", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Toggle));
            toggleGo.transform.SetParent(row.transform, false);
            UnityEngine.UI.Image hitArea = toggleGo.GetComponent<UnityEngine.UI.Image>();
            hitArea.color = new Color(0f, 0f, 0f, 0f);
            hitArea.raycastTarget = true;

            RectTransform trt = toggleGo.GetComponent<RectTransform>();
            trt.anchorMin = new Vector2(1f, 0.5f);
            trt.anchorMax = new Vector2(1f, 0.5f);
            trt.pivot = new Vector2(1f, 0.5f);
            trt.anchoredPosition = new Vector2(-16f, 0f);
            trt.sizeDelta = new Vector2(140f, 34f);

            // White targetGraphic so Selectable ColorTint applies exact Palette colors without squaring dark RGB
            GameObject box = CreatePanelImage("Box", toggleGo.transform, Color.white, raycastTarget: true);
            RectTransform boxRt = box.GetComponent<RectTransform>();
            boxRt.anchorMin = new Vector2(1f, 0.5f);
            boxRt.anchorMax = new Vector2(1f, 0.5f);
            boxRt.pivot = new Vector2(1f, 0.5f);
            boxRt.anchoredPosition = Vector2.zero;
            boxRt.sizeDelta = new Vector2(26f, 26f);

            UnityEngine.UI.Outline boxOutline = box.AddComponent<UnityEngine.UI.Outline>();
            boxOutline.effectColor = WithAlpha(Palette.FogMist, 0.80f);
            boxOutline.effectDistance = new Vector2(1.5f, -1.5f);

            GameObject check = CreatePanelImage("Checkmark", box.transform, Palette.AccentWarm, raycastTarget: false);
            RectTransform checkRt = check.GetComponent<RectTransform>();
            checkRt.anchorMin = new Vector2(0.5f, 0.5f);
            checkRt.anchorMax = new Vector2(0.5f, 0.5f);
            checkRt.sizeDelta = new Vector2(16f, 16f);

            TMP_Text stateTxt = CreatePlainText("StateText", toggleGo.transform, font, initial ? "Вкл" : "Выкл", 17f, FontStyles.Bold, initial ? Palette.AccentWarm : Palette.FogMist, TextAlignmentOptions.Right);
            RectTransform srt = stateTxt.rectTransform;
            srt.anchorMin = new Vector2(0f, 0f);
            srt.anchorMax = new Vector2(1f, 1f);
            srt.offsetMin = Vector2.zero;
            srt.offsetMax = new Vector2(-36f, 0f);

            UnityEngine.UI.Toggle toggle = toggleGo.GetComponent<UnityEngine.UI.Toggle>();
            toggle.isOn = initial;
            toggle.targetGraphic = box.GetComponent<UnityEngine.UI.Image>();
            toggle.graphic = check.GetComponent<UnityEngine.UI.Image>();
            toggle.colors = CreateControlColorBlock(
                Color.Lerp(Palette.HeroPrimary, Palette.OvercastSky, 0.28f),
                Color.Lerp(Palette.HeroPrimary, Palette.FogMist, 0.45f));

            return (toggle, stateTxt);
        }

        private static (UnityEngine.UI.Button, UnityEngine.UI.Button, TMP_Text) CreateSelectorRow(
            Transform parent,
            TMP_FontAsset font,
            string rowName,
            string labelKey,
            string fallbackLabel,
            string initialValue)
        {
            GameObject row = CreatePanelImage(rowName, parent, WithAlpha(Palette.HeroPrimary, 0.52f), raycastTarget: false);
            row.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 54f);

            TMP_Text label = CreateLocalizedText("Label", row.transform, font, labelKey, fallbackLabel, 18f, FontStyles.Normal, Palette.HeroSecondary, TextAlignmentOptions.Left);
            RectTransform lrt = label.rectTransform;
            lrt.anchorMin = new Vector2(0f, 0f);
            lrt.anchorMax = new Vector2(0.48f, 1f);
            lrt.offsetMin = new Vector2(16f, 0f);
            lrt.offsetMax = new Vector2(-8f, 0f);

            GameObject selector = new GameObject("Selector", typeof(RectTransform));
            selector.transform.SetParent(row.transform, false);
            RectTransform selRt = selector.GetComponent<RectTransform>();
            selRt.anchorMin = new Vector2(0.50f, 0.5f);
            selRt.anchorMax = new Vector2(1f, 0.5f);
            selRt.offsetMin = new Vector2(0f, -18f);
            selRt.offsetMax = new Vector2(-14f, 18f);

            UnityEngine.UI.Button prevBtn = CreateArrowButton("PrevButton", selector.transform, font, "<", isLeft: true);
            UnityEngine.UI.Button nextBtn = CreateArrowButton("NextButton", selector.transform, font, ">", isLeft: false);

            TMP_Text valueTxt = CreatePlainText("ValueText", selector.transform, font, initialValue, 18f, FontStyles.Bold, Palette.HeroSecondary, TextAlignmentOptions.Center);
            RectTransform vrt = valueTxt.rectTransform;
            vrt.anchorMin = new Vector2(0f, 0f);
            vrt.anchorMax = new Vector2(1f, 1f);
            vrt.offsetMin = new Vector2(40f, 0f);
            vrt.offsetMax = new Vector2(-40f, 0f);

            return (prevBtn, nextBtn, valueTxt);
        }

        private static UnityEngine.UI.Button CreateArrowButton(string name, Transform parent, TMP_FontAsset font, string glyph, bool isLeft)
        {
            // White targetGraphic so ColorBlock controls the exact rendered Palette tint
            GameObject go = CreatePanelImage(name, parent, Color.white, raycastTarget: true);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(isLeft ? 0f : 1f, 0.5f);
            rt.anchorMax = new Vector2(isLeft ? 0f : 1f, 0.5f);
            rt.pivot = new Vector2(isLeft ? 0f : 1f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(36f, 34f);

            UnityEngine.UI.Outline outline = go.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = WithAlpha(Palette.FogMist, 0.50f);
            outline.effectDistance = new Vector2(1f, -1f);

            TMP_Text txt = CreatePlainText("Glyph", go.transform, font, glyph, 20f, FontStyles.Bold, Palette.AccentWarm, TextAlignmentOptions.Center);
            StretchFull(txt.rectTransform);

            UnityEngine.UI.Button btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = go.GetComponent<UnityEngine.UI.Image>();
            btn.colors = CreateControlColorBlock(
                Color.Lerp(Palette.HeroPrimary, Palette.OvercastSky, 0.25f),
                Color.Lerp(Palette.HeroPrimary, Palette.FogMist, 0.48f));
            return btn;
        }

        private static UnityEngine.UI.Button CreateStylizedMenuButton(
            string name,
            Transform parent,
            TMP_FontAsset font,
            string locKey,
            string fallback,
            float height)
        {
            GameObject go = CreatePanelImage(name, parent, WithAlpha(Color.Lerp(Palette.ShadowCool, Palette.HeroPrimary, 0.55f), 0.72f), raycastTarget: true);
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, height);

            UnityEngine.UI.LayoutElement le = go.AddComponent<UnityEngine.UI.LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;
            le.flexibleHeight = 0f;

            // Left AccentWarm marker bar (appears on hover/select)
            GameObject bar = CreatePanelImage("AccentBar", go.transform, WithAlpha(Palette.AccentWarm, 0f), raycastTarget: false);
            RectTransform barRt = bar.GetComponent<RectTransform>();
            barRt.anchorMin = new Vector2(0f, 0f);
            barRt.anchorMax = new Vector2(0f, 1f);
            barRt.pivot = new Vector2(0f, 0.5f);
            barRt.anchoredPosition = Vector2.zero;
            barRt.sizeDelta = new Vector2(4f, 0f);

            TMP_Text label = CreateLocalizedText("Label", go.transform, font, locKey, fallback, 24f, FontStyles.Normal, Palette.HeroSecondary, TextAlignmentOptions.Left);
            label.characterSpacing = 1.5f;
            RectTransform lrt = label.rectTransform;
            lrt.anchorMin = new Vector2(0f, 0f);
            lrt.anchorMax = new Vector2(1f, 1f);
            lrt.offsetMin = new Vector2(22f, 0f);
            lrt.offsetMax = new Vector2(-18f, 0f);

            UnityEngine.UI.Button btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.transition = UnityEngine.UI.Selectable.Transition.None;

            MenuButtonHighlight highlight = go.AddComponent<MenuButtonHighlight>();
            highlight.BindReferences(btn, go.GetComponent<UnityEngine.UI.Image>(), bar.GetComponent<UnityEngine.UI.Image>(), lrt, label);

            return btn;
        }

        private static UnityEngine.UI.Button CreateActionButton(
            string name,
            Transform parent,
            TMP_FontAsset font,
            string locKey,
            string fallback,
            bool isPrimary,
            float width,
            float height)
        {
            Color normalColor = isPrimary
                ? WithAlpha(Color.Lerp(Palette.HeroPrimary, Palette.OvercastSky, 0.26f), 0.96f)
                : WithAlpha(Color.Lerp(Palette.HeroPrimary, Palette.OvercastSky, 0.16f), 0.94f);
            Color hoverColor = isPrimary
                ? WithAlpha(Color.Lerp(Palette.OvercastSky, Palette.AccentWarm, 0.30f), 0.98f)
                : WithAlpha(Color.Lerp(Palette.HeroPrimary, Palette.FogMist, 0.42f), 0.98f);

            // White targetGraphic so ColorBlock renders exact normal/highlight/pressed colors
            GameObject go = CreatePanelImage(name, parent, Color.white, raycastTarget: true);
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(width, height);

            UnityEngine.UI.Outline outline = go.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = isPrimary ? Palette.AccentWarm : WithAlpha(Palette.FogMist, 0.55f);
            outline.effectDistance = new Vector2(1f, -1f);

            TMP_Text label = CreateLocalizedText(
                "Label",
                go.transform,
                font,
                locKey,
                fallback,
                19f,
                isPrimary ? FontStyles.Bold : FontStyles.Normal,
                isPrimary ? Palette.AccentWarm : Palette.HeroSecondary,
                TextAlignmentOptions.Center);
            StretchFull(label.rectTransform);

            UnityEngine.UI.Button btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = go.GetComponent<UnityEngine.UI.Image>();
            btn.colors = CreateControlColorBlock(normalColor, hoverColor);
            return btn;
        }

        private static (UnityEngine.UI.Button, TMP_Text) CreateCompactCornerButton(
            string name,
            Transform parent,
            TMP_FontAsset font,
            string text,
            float width,
            float height)
        {
            // White targetGraphic so ColorBlock renders exact Palette colors
            GameObject go = CreatePanelImage(name, parent, Color.white, raycastTarget: true);
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(width, height);

            UnityEngine.UI.Outline outline = go.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = WithAlpha(Palette.AccentWarm, 0.78f);
            outline.effectDistance = new Vector2(1f, -1f);

            TMP_Text lbl = CreatePlainText("Label", go.transform, font, text, 16f, FontStyles.Bold, Palette.HeroSecondary, TextAlignmentOptions.Center);
            lbl.characterSpacing = 2f;
            StretchFull(lbl.rectTransform);

            UnityEngine.UI.Button btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = go.GetComponent<UnityEngine.UI.Image>();
            btn.colors = CreateControlColorBlock(
                WithAlpha(Color.Lerp(Palette.HeroPrimary, Palette.OvercastSky, 0.28f), 0.92f),
                WithAlpha(Color.Lerp(Palette.HeroPrimary, Palette.FogMist, 0.48f), 0.98f));
            return (btn, lbl);
        }

        private static void CreateFeatheredLeftScrim(Transform parent)
        {
            GameObject scrimRoot = new GameObject("LeftBackdropScrim", typeof(RectTransform));
            scrimRoot.transform.SetParent(parent, false);
            RectTransform rootRt = scrimRoot.GetComponent<RectTransform>();
            rootRt.anchorMin = new Vector2(0f, 0f);
            rootRt.anchorMax = new Vector2(0f, 1f);
            rootRt.pivot = new Vector2(0f, 0.5f);
            rootRt.anchoredPosition = Vector2.zero;
            rootRt.sizeDelta = new Vector2(820f, 0f);

            // Solid core backing behind left menu column
            const float coreWidth = 380f;
            const float maxAlpha = 0.60f;
            GameObject core = CreatePanelImage("ScrimCore", scrimRoot.transform, WithAlpha(Palette.ShadowCool, maxAlpha), raycastTarget: false);
            RectTransform coreRt = core.GetComponent<RectTransform>();
            coreRt.anchorMin = new Vector2(0f, 0f);
            coreRt.anchorMax = new Vector2(0f, 1f);
            coreRt.pivot = new Vector2(0f, 0.5f);
            coreRt.anchoredPosition = Vector2.zero;
            coreRt.sizeDelta = new Vector2(coreWidth, 0f);

            // 24 narrow smoothstep-feathered strips (no visible banding) dissolving smoothly into the foggy diorama
            const int steps = 24;
            const float fadeWidth = 440f;
            float stripWidth = fadeWidth / steps;
            for (int i = 0; i < steps; i++)
            {
                float t = (i + 0.5f) / steps;
                float smooth = t * t * (3f - 2f * t);
                float alpha = maxAlpha * (1f - smooth);
                GameObject band = CreatePanelImage($"ScrimFade_{i:00}", scrimRoot.transform, WithAlpha(Palette.ShadowCool, alpha), raycastTarget: false);
                RectTransform brt = band.GetComponent<RectTransform>();
                brt.anchorMin = new Vector2(0f, 0f);
                brt.anchorMax = new Vector2(0f, 1f);
                brt.pivot = new Vector2(0f, 0.5f);
                brt.anchoredPosition = new Vector2(coreWidth + i * stripWidth, 0f);
                brt.sizeDelta = new Vector2(stripWidth, 0f);
            }
        }

        private static (GameObject, UnityEngine.UI.Button, UnityEngine.UI.Button) CreateConfirmDialog(
            string name,
            Transform parent,
            TMP_FontAsset font,
            string titleKey,
            string titleFallback,
            string bodyKey,
            string bodyFallback)
        {
            GameObject root = new GameObject(name, typeof(RectTransform));
            root.transform.SetParent(parent, false);
            StretchFull(root.GetComponent<RectTransform>());

            GameObject dim = CreatePanelImage("ConfirmDimmer", root.transform, WithAlpha(Palette.ShadowCool, 0.72f), raycastTarget: true);
            StretchFull(dim.GetComponent<RectTransform>());

            GameObject card = CreatePanelImage("ConfirmCard", root.transform, WithAlpha(Palette.ShadowCool, 0.96f), raycastTarget: true);
            RectTransform crt = card.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.5f, 0.5f);
            crt.anchorMax = new Vector2(0.5f, 0.5f);
            crt.pivot = new Vector2(0.5f, 0.5f);
            crt.sizeDelta = new Vector2(560f, 270f);

            UnityEngine.UI.Outline outline = card.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = WithAlpha(Palette.AccentWarm, 0.65f);
            outline.effectDistance = new Vector2(1f, -1f);

            TMP_Text title = CreateLocalizedText("Title", card.transform, font, titleKey, titleFallback, 26f, FontStyles.Bold, Palette.HeroSecondary, TextAlignmentOptions.Left);
            RectTransform trt = title.rectTransform;
            trt.anchorMin = new Vector2(0f, 1f);
            trt.anchorMax = new Vector2(1f, 1f);
            trt.pivot = new Vector2(0f, 1f);
            trt.anchoredPosition = new Vector2(32f, -28f);
            trt.sizeDelta = new Vector2(-64f, 38f);

            TMP_Text body = CreateLocalizedText("Body", card.transform, font, bodyKey, bodyFallback, 18f, FontStyles.Normal, Palette.FogMist, TextAlignmentOptions.TopLeft);
            body.textWrappingMode = TextWrappingModes.Normal;
            RectTransform brt = body.rectTransform;
            brt.anchorMin = new Vector2(0f, 0f);
            brt.anchorMax = new Vector2(1f, 1f);
            brt.offsetMin = new Vector2(32f, 96f);
            brt.offsetMax = new Vector2(-32f, -78f);

            UnityEngine.UI.Button cancelBtn = CreateActionButton("CancelButton", card.transform, font, "menu.confirm_no", "Отмена", isPrimary: false, width: 220f, height: 46f);
            RectTransform cancelRt = cancelBtn.GetComponent<RectTransform>();
            cancelRt.anchorMin = new Vector2(0f, 0f);
            cancelRt.anchorMax = new Vector2(0f, 0f);
            cancelRt.pivot = new Vector2(0f, 0f);
            cancelRt.anchoredPosition = new Vector2(32f, 26f);

            UnityEngine.UI.Button yesBtn = CreateActionButton("ConfirmButton", card.transform, font, "menu.confirm_yes", "Подтвердить", isPrimary: true, width: 220f, height: 46f);
            RectTransform yesRt = yesBtn.GetComponent<RectTransform>();
            yesRt.anchorMin = new Vector2(1f, 0f);
            yesRt.anchorMax = new Vector2(1f, 0f);
            yesRt.pivot = new Vector2(1f, 0f);
            yesRt.anchoredPosition = new Vector2(-32f, 26f);

            return (root, yesBtn, cancelBtn);
        }

        private static GameObject CreatePanelImage(string name, Transform parent, Color color, bool raycastTarget)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            go.transform.SetParent(parent, false);
            UnityEngine.UI.Image img = go.GetComponent<UnityEngine.UI.Image>();
            img.color = color;
            img.raycastTarget = raycastTarget;
            return go;
        }

        private static TMP_Text CreateLocalizedText(
            string name,
            Transform parent,
            TMP_FontAsset font,
            string locKey,
            string fallback,
            float fontSize,
            FontStyles style,
            Color color,
            TextAlignmentOptions alignment)
        {
            TMP_Text tmp = CreatePlainText(name, parent, font, fallback, fontSize, style, color, alignment);
            LocalizedTMPText loc = tmp.gameObject.AddComponent<LocalizedTMPText>();
            loc.SetKey(locKey, fallback);
            return tmp;
        }

        private static TMP_Text CreatePlainText(
            string name,
            Transform parent,
            TMP_FontAsset font,
            string text,
            float fontSize,
            FontStyles style,
            Color color,
            TextAlignmentOptions alignment)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            if (font != null)
                tmp.font = font;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static UnityEngine.UI.ColorBlock CreateControlColorBlock(Color normal, Color highlighted)
        {
            UnityEngine.UI.ColorBlock cb = UnityEngine.UI.ColorBlock.defaultColorBlock;
            cb.normalColor = normal;
            cb.highlightedColor = highlighted;
            cb.selectedColor = highlighted;
            cb.pressedColor = Palette.AccentWarm;
            cb.disabledColor = WithAlpha(Palette.FogMist, 0.35f);
            cb.fadeDuration = 0.12f;
            return cb;
        }

        private static void StretchFull(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        // --- 3D Scene Helpers ---

        private static GameObject PlacePropPrefab(
            string prefabFileName,
            string instanceName,
            Transform parent,
            Vector3 position,
            Vector3 eulerAngles,
            Vector3 scale)
        {
            string path = PropsPrefabsFolder + "/" + prefabFileName;
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
                return null;

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.name = instanceName;
            instance.transform.localPosition = position;
            instance.transform.localRotation = Quaternion.Euler(eulerAngles);
            instance.transform.localScale = scale;
            return instance;
        }

        private static GameObject CreateScenePrimitive(
            string name,
            PrimitiveType type,
            Transform parent,
            Vector3 position,
            Vector3 eulerAngles,
            Vector3 scale,
            Material material)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(eulerAngles);
            go.transform.localScale = scale;

            if (go.TryGetComponent(out Renderer rend) && material != null)
                rend.sharedMaterial = material;

            return go;
        }

        private static void CreateSaggingWire(string name, Transform parent, Vector3 start, Vector3 end, Material material)
        {
            GameObject go = new GameObject(name, typeof(LineRenderer));
            go.transform.SetParent(parent, false);
            LineRenderer lr = go.GetComponent<LineRenderer>();
            const int segments = 12;
            lr.positionCount = segments;
            lr.startWidth = 0.03f;
            lr.endWidth = 0.03f;
            lr.useWorldSpace = true;
            if (material != null)
                lr.sharedMaterial = material;

            for (int i = 0; i < segments; i++)
            {
                float t = i / (float)(segments - 1);
                Vector3 p = Vector3.Lerp(start, end, t);
                p.y -= Mathf.Sin(t * Mathf.PI) * 0.65f;
                lr.SetPosition(i, p);
            }
        }

        private static void CreateMistParticles(Transform parent, Vector3 position, Material mat, Color mistColor)
        {
            GameObject go = new GameObject("MistDriftParticles", typeof(ParticleSystem));
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            ParticleSystem ps = go.GetComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.18f, 0.45f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.4f, 2.8f);
            main.maxParticles = 32;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            Color softMist = mistColor;
            softMist.a = 0.14f;
            main.startColor = softMist;

            var emission = ps.emission;
            emission.rateOverTime = 3.5f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(12f, 2.2f, 8f);

            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.35f, -0.15f);
            velocity.y = new ParticleSystem.MinMaxCurve(0.02f, 0.08f);
            velocity.z = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            if (mat != null)
                renderer.sharedMaterial = mat;
        }

        private static Material EnsureMistParticleMaterial()
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(MistParticleMatPath);
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null)
                shader = Shader.Find("Universal Render Pipeline/Unlit");

            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, MistParticleMatPath);
            }
            else if (shader != null && mat.shader != shader)
            {
                mat.shader = shader;
            }

            Color c = Palette.FogMist;
            c.a = 0.18f;
            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", c);
            if (mat.HasProperty("_BaseMap"))
            {
                Texture2D softParticle = AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd");
                if (softParticle != null)
                    mat.SetTexture("_BaseMap", softParticle);
            }
            if (mat.HasProperty("_Surface"))
                mat.SetFloat("_Surface", 1f); // Transparent
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static TMP_FontAsset LoadDefaultFont()
        {
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(DefaultFontPath);
            if (font == null)
                font = TMP_Settings.defaultFontAsset;
            return font;
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        private static void EnsureFolderExists(string assetFolderPath)
        {
            string full = Path.GetFullPath(assetFolderPath);
            if (!Directory.Exists(full))
                Directory.CreateDirectory(full);
        }
    }
}
