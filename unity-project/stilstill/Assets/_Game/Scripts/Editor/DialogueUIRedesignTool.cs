using System;
using System.IO;
using MistAndEcho.Core;
using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using MistAndEcho.Rendering;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace MistAndEcho.Editor
{
    /// <summary>
    /// Upgrades PF_SubtitleUI.prefab & PF_NarrativeHUD.prefab to the Mist & Echo frosted lantern card design:
    /// - Generates compact crisp 9-sliced SDF rounded sprites & soft drop shadow in Assets/_Game/Art/UI/
    /// - Updates PF_SubtitleUI.prefab in place (preserving root & SubtitleUI fileIDs referenced by PF_NarrativeHUD)
    /// - Updates PF_NarrativeHUD.prefab SubtitleUI instance dimensions
    /// - Provides batch capture helper for 1920x1080 offscreen visual review over Sandbox_Test.unity
    /// </summary>
    public static class DialogueUIRedesignTool
    {
        public const string ArtUIFolder = "Assets/_Game/Art/UI";
        public const string SubtitlePrefabPath = "Assets/_Game/Prefabs/UI/PF_SubtitleUI.prefab";
        public const string NarrativeHudPrefabPath = "Assets/_Game/Prefabs/UI/PF_NarrativeHUD.prefab";
        public const string SandboxScenePath = "Assets/_Game/Scenes/Sandbox_Test.unity";
        public const string DefaultFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        public const string PanelSpritePath = ArtUIFolder + "/T_UI_DialoguePanel_Rounded.png";
        public const string BorderSpritePath = ArtUIFolder + "/T_UI_DialogueBorder_Rounded.png";
        public const string ShadowSpritePath = ArtUIFolder + "/T_UI_DialogueShadow_Soft.png";
        public const string HairlineSpritePath = ArtUIFolder + "/T_UI_GradientHairline.png";
        public const string PillSpritePath = ArtUIFolder + "/T_UI_ContinuePill_Rounded.png";

        [MenuItem("Tools/Mist & Echo/UI/Apply Dialogue UI Redesign")]
        public static void ApplyRedesignFromMenu()
        {
            ApplyRedesignInternal(captureReview: false, exitOnComplete: false);
        }

        [MenuItem("Tools/Mist & Echo/UI/Apply Dialogue UI Redesign + Capture Review")]
        public static void ApplyAndCaptureFromMenu()
        {
            ApplyRedesignInternal(captureReview: true, exitOnComplete: false);
        }

        public static void ApplyRedesignBatchMode()
        {
            ApplyRedesignInternal(captureReview: false, exitOnComplete: true);
        }

        public static void ApplyAndCaptureBatchMode()
        {
            ApplyRedesignInternal(captureReview: true, exitOnComplete: true);
        }

        private static void ApplyRedesignInternal(bool captureReview, bool exitOnComplete)
        {
            try
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                GenerateAllSprites();
                UpgradeSubtitlePrefabInPlace();
                UpdateNarrativeHudOverrides();

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                Debug.Log("[DialogueUIRedesignTool] Successfully applied Dialogue UI redesign.");

                if (captureReview)
                    CaptureReviewStates();

                if (exitOnComplete)
                    EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DialogueUIRedesignTool] Redesign failed:\n{ex}");
                if (exitOnComplete)
                    EditorApplication.Exit(1);
            }
        }

        private static void GenerateAllSprites()
        {
            EnsureFolderExists(ArtUIFolder);

            // 1. Rounded panel (64x64, r=12, 9-slice border 16)
            SavePng(PanelSpritePath, BuildRoundedRectTexture(64, 12f, 1f), new Vector4(16f, 16f, 16f, 16f));

            // 2. Rounded 1.5px hairline border (64x64, r=12, 9-slice border 16)
            SavePng(BorderSpritePath, BuildRoundedBorderTexture(64, 12f, 1.5f, 1f), new Vector4(16f, 16f, 16f, 16f));

            // 3. Soft Gaussian outer drop shadow (96x96, r=12, blur=18, 9-slice border 28)
            SavePng(ShadowSpritePath, BuildDropShadowTexture(96, 12f, 18f), new Vector4(28f, 28f, 28f, 28f));

            // 4. Horizontal fading gradient hairline (128x4)
            SavePng(HairlineSpritePath, BuildGradientHairlineTexture(128, 4), Vector4.zero);

            // 5. Rounded pill (48x48, r=8, 9-slice border 12)
            SavePng(PillSpritePath, BuildRoundedRectTexture(48, 8f, 1f), new Vector4(12f, 12f, 12f, 12f));

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        private static void UpgradeSubtitlePrefabInPlace()
        {
            if (!File.Exists(Path.GetFullPath(SubtitlePrefabPath)))
                throw new FileNotFoundException($"Missing prefab at '{SubtitlePrefabPath}'.");

            Sprite panelSprite = AssetDatabase.LoadAssetAtPath<Sprite>(PanelSpritePath);
            Sprite borderSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BorderSpritePath);
            Sprite shadowSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ShadowSpritePath);
            Sprite hairlineSprite = AssetDatabase.LoadAssetAtPath<Sprite>(HairlineSpritePath);
            Sprite pillSprite = AssetDatabase.LoadAssetAtPath<Sprite>(PillSpritePath);
            TMP_FontAsset fontAsset = LoadDefaultTmpFont();

            GameObject root = PrefabUtility.LoadPrefabContents(SubtitlePrefabPath);
            try
            {
                SubtitleUI subtitleUI = root.GetComponent<SubtitleUI>();
                CanvasGroup canvasGroup = root.GetComponent<CanvasGroup>();
                if (subtitleUI == null || canvasGroup == null)
                    throw new InvalidOperationException("PF_SubtitleUI root must contain CanvasGroup and SubtitleUI.");

                RectTransform rootRect = root.GetComponent<RectTransform>();
                rootRect.anchorMin = new Vector2(0.5f, 0f);
                rootRect.anchorMax = new Vector2(0.5f, 0f);
                rootRect.pivot = new Vector2(0.5f, 0f);
                rootRect.anchoredPosition = new Vector2(0f, 44f);
                rootRect.sizeDelta = new Vector2(960f, 196f);

                // 1. DropShadow sibling at index 0
                GameObject dropShadowGo = EnsureChild(root.transform, "DropShadow");
                dropShadowGo.transform.SetSiblingIndex(0);
                RectTransform dropShadowRect = EnsureComponent<RectTransform>(dropShadowGo);
                dropShadowRect.anchorMin = new Vector2(0.5f, 0f);
                dropShadowRect.anchorMax = new Vector2(0.5f, 0f);
                dropShadowRect.pivot = new Vector2(0.5f, 0f);
                dropShadowRect.anchoredPosition = new Vector2(0f, -4f);
                dropShadowRect.sizeDelta = new Vector2(996f, 232f);

                UnityEngine.UI.Image dropShadowImg = EnsureComponent<UnityEngine.UI.Image>(dropShadowGo);
                dropShadowImg.sprite = shadowSprite;
                dropShadowImg.type = UnityEngine.UI.Image.Type.Sliced;
                dropShadowImg.color = new Color(0.03f, 0.04f, 0.06f, 0.66f);
                dropShadowImg.raycastTarget = false;

                // 2. SubtitleCard sibling at index 1 (preserved existing object!)
                Transform cardTr = root.transform.Find("SubtitleCard");
                if (cardTr == null)
                    throw new InvalidOperationException("SubtitleCard child not found in PF_SubtitleUI.");
                GameObject cardGo = cardTr.gameObject;
                cardTr.SetSiblingIndex(1);

                UnityEngine.UI.Outline legacyOutline = cardGo.GetComponent<UnityEngine.UI.Outline>();
                if (legacyOutline != null)
                    UnityEngine.Object.DestroyImmediate(legacyOutline);

                RectTransform cardRect = EnsureComponent<RectTransform>(cardGo);
                cardRect.anchorMin = new Vector2(0f, 0f);
                cardRect.anchorMax = new Vector2(1f, 0f);
                cardRect.pivot = new Vector2(0.5f, 0f);
                cardRect.anchoredPosition = Vector2.zero;
                cardRect.sizeDelta = new Vector2(0f, 196f);

                UnityEngine.UI.Image cardBg = EnsureComponent<UnityEngine.UI.Image>(cardGo);
                cardBg.sprite = panelSprite;
                cardBg.type = UnityEngine.UI.Image.Type.Sliced;
                cardBg.color = WithAlpha(Palette.ShadowCool, 0.91f);
                cardBg.raycastTarget = false;

                UnityEngine.UI.VerticalLayoutGroup vlg = EnsureComponent<UnityEngine.UI.VerticalLayoutGroup>(cardGo);
                vlg.padding = new RectOffset(40, 36, 22, 20);
                vlg.spacing = 10f;
                vlg.childAlignment = TextAnchor.UpperLeft;
                vlg.childControlWidth = true;
                vlg.childControlHeight = true;
                vlg.childForceExpandWidth = true;
                vlg.childForceExpandHeight = false;

                UnityEngine.UI.ContentSizeFitter csf = EnsureComponent<UnityEngine.UI.ContentSizeFitter>(cardGo);
                csf.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
                csf.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

                // Overlay decorative children (ignoreLayout = true)
                GameObject borderFrameGo = EnsureChild(cardTr, "SoftBorderFrame");
                borderFrameGo.transform.SetSiblingIndex(0);
                StretchToParent(EnsureComponent<RectTransform>(borderFrameGo));
                EnsureComponent<UnityEngine.UI.LayoutElement>(borderFrameGo).ignoreLayout = true;
                UnityEngine.UI.Image borderFrameImg = EnsureComponent<UnityEngine.UI.Image>(borderFrameGo);
                borderFrameImg.sprite = borderSprite;
                borderFrameImg.type = UnityEngine.UI.Image.Type.Sliced;
                borderFrameImg.color = WithAlpha(Palette.FogMist, 0.28f);
                borderFrameImg.raycastTarget = false;

                GameObject topAccentGo = EnsureChild(cardTr, "TopAccentLine");
                topAccentGo.transform.SetSiblingIndex(1);
                RectTransform topAccentRect = EnsureComponent<RectTransform>(topAccentGo);
                topAccentRect.anchorMin = new Vector2(0f, 1f);
                topAccentRect.anchorMax = new Vector2(1f, 1f);
                topAccentRect.pivot = new Vector2(0.5f, 1f);
                topAccentRect.offsetMin = new Vector2(16f, -2f);
                topAccentRect.offsetMax = new Vector2(-16f, 0f);
                EnsureComponent<UnityEngine.UI.LayoutElement>(topAccentGo).ignoreLayout = true;
                UnityEngine.UI.Image topAccentImg = EnsureComponent<UnityEngine.UI.Image>(topAccentGo);
                topAccentImg.sprite = hairlineSprite;
                topAccentImg.type = UnityEngine.UI.Image.Type.Simple;
                topAccentImg.color = WithAlpha(Palette.AccentWarm, 0.65f);
                topAccentImg.raycastTarget = false;

                GameObject leftStripGo = EnsureChild(cardTr, "LeftAccentStrip");
                leftStripGo.transform.SetSiblingIndex(2);
                RectTransform leftStripRect = EnsureComponent<RectTransform>(leftStripGo);
                leftStripRect.anchorMin = new Vector2(0f, 0f);
                leftStripRect.anchorMax = new Vector2(0f, 1f);
                leftStripRect.pivot = new Vector2(0f, 0.5f);
                leftStripRect.offsetMin = new Vector2(16f, 16f);
                leftStripRect.offsetMax = new Vector2(19f, -16f);
                EnsureComponent<UnityEngine.UI.LayoutElement>(leftStripGo).ignoreLayout = true;
                UnityEngine.UI.Image leftStripImg = EnsureComponent<UnityEngine.UI.Image>(leftStripGo);
                leftStripImg.sprite = pillSprite;
                leftStripImg.type = UnityEngine.UI.Image.Type.Sliced;
                leftStripImg.color = WithAlpha(Palette.AccentWarm, 0.85f);
                leftStripImg.raycastTarget = false;

                // Flow children: SpeakerHeader, HeaderDivider, SubtitleBody, FooterRow
                GameObject speakerRowGo = EnsureChild(cardTr, "SpeakerHeader");
                speakerRowGo.transform.SetSiblingIndex(3);
                UnityEngine.UI.HorizontalLayoutGroup speakerHlg = EnsureComponent<UnityEngine.UI.HorizontalLayoutGroup>(speakerRowGo);
                speakerHlg.padding = new RectOffset(0, 0, 0, 0);
                speakerHlg.spacing = 10f;
                speakerHlg.childAlignment = TextAnchor.MiddleLeft;
                speakerHlg.childControlWidth = true;
                speakerHlg.childControlHeight = true;
                speakerHlg.childForceExpandWidth = false;
                speakerHlg.childForceExpandHeight = false;
                UnityEngine.UI.LayoutElement speakerRowLayout = EnsureComponent<UnityEngine.UI.LayoutElement>(speakerRowGo);
                speakerRowLayout.ignoreLayout = false;
                speakerRowLayout.minHeight = 28f;
                speakerRowLayout.preferredHeight = 28f;

                GameObject accentBarGo = EnsureChild(speakerRowGo.transform, "SpeakerAccentBar");
                accentBarGo.transform.SetSiblingIndex(0);
                RectTransform accentBarRect = EnsureComponent<RectTransform>(accentBarGo);
                accentBarRect.localEulerAngles = new Vector3(0f, 0f, 45f);
                UnityEngine.UI.LayoutElement accentBarLayout = EnsureComponent<UnityEngine.UI.LayoutElement>(accentBarGo);
                accentBarLayout.minWidth = 7f;
                accentBarLayout.preferredWidth = 7f;
                accentBarLayout.minHeight = 7f;
                accentBarLayout.preferredHeight = 7f;
                UnityEngine.UI.Image accentBarImg = EnsureComponent<UnityEngine.UI.Image>(accentBarGo);
                accentBarImg.sprite = null;
                accentBarImg.type = UnityEngine.UI.Image.Type.Simple;
                accentBarImg.color = Palette.AccentWarm;
                accentBarImg.raycastTarget = false;

                GameObject speakerNameGo = EnsureChild(speakerRowGo.transform, "SpeakerName");
                speakerNameGo.transform.SetSiblingIndex(1);
                TextMeshProUGUI speakerText = EnsureComponent<TextMeshProUGUI>(speakerNameGo);
                ConfigureTmp(speakerText, fontAsset, "Рыбак-отшельник", 19f, FontStyles.Bold, Palette.AccentWarm, TextAlignmentOptions.MidlineLeft);
                speakerText.characterSpacing = 3.2f;
                speakerText.textWrappingMode = TextWrappingModes.NoWrap;
                speakerText.overflowMode = TextOverflowModes.Ellipsis;
                UnityEngine.UI.LayoutElement speakerTextLayout = EnsureComponent<UnityEngine.UI.LayoutElement>(speakerNameGo);
                speakerTextLayout.flexibleWidth = 1f;
                speakerTextLayout.minHeight = 26f;

                GameObject lineProgressGo = EnsureChild(speakerRowGo.transform, "LineProgressText");
                lineProgressGo.transform.SetSiblingIndex(2);
                TextMeshProUGUI lineProgressText = EnsureComponent<TextMeshProUGUI>(lineProgressGo);
                ConfigureTmp(lineProgressText, fontAsset, "1 / 3", 15f, FontStyles.Normal, WithAlpha(Palette.FogMist, 0.80f), TextAlignmentOptions.MidlineRight);
                lineProgressText.characterSpacing = 2.0f;
                lineProgressText.textWrappingMode = TextWrappingModes.NoWrap;
                UnityEngine.UI.LayoutElement progressLayout = EnsureComponent<UnityEngine.UI.LayoutElement>(lineProgressGo);
                progressLayout.minWidth = 48f;
                progressLayout.minHeight = 26f;

                GameObject headerDividerGo = EnsureChild(cardTr, "HeaderDivider");
                headerDividerGo.transform.SetSiblingIndex(4);
                UnityEngine.UI.Image headerDividerImg = EnsureComponent<UnityEngine.UI.Image>(headerDividerGo);
                headerDividerImg.sprite = hairlineSprite;
                headerDividerImg.type = UnityEngine.UI.Image.Type.Simple;
                headerDividerImg.color = WithAlpha(Palette.AccentWarm, 0.44f);
                headerDividerImg.raycastTarget = false;
                UnityEngine.UI.LayoutElement dividerLayout = EnsureComponent<UnityEngine.UI.LayoutElement>(headerDividerGo);
                dividerLayout.ignoreLayout = false;
                dividerLayout.minHeight = 1f;
                dividerLayout.preferredHeight = 1f;

                GameObject bodyGo = EnsureChild(cardTr, "SubtitleBody");
                bodyGo.transform.SetSiblingIndex(5);
                TextMeshProUGUI bodyText = EnsureComponent<TextMeshProUGUI>(bodyGo);
                ConfigureTmp(bodyText, fontAsset, string.Empty, 23f, FontStyles.Normal, Color.Lerp(Palette.HeroSecondary, Color.white, 0.25f), TextAlignmentOptions.TopLeft);
                bodyText.lineSpacing = 12f;
                bodyText.paragraphSpacing = 6f;
                bodyText.textWrappingMode = TextWrappingModes.Normal;
                UnityEngine.UI.LayoutElement bodyLayout = EnsureComponent<UnityEngine.UI.LayoutElement>(bodyGo);
                bodyLayout.ignoreLayout = false;
                bodyLayout.minHeight = 28f;
                bodyLayout.flexibleHeight = 0f;

                GameObject footerRowGo = EnsureChild(cardTr, "FooterRow");
                footerRowGo.transform.SetSiblingIndex(6);
                UnityEngine.UI.HorizontalLayoutGroup footerHlg = EnsureComponent<UnityEngine.UI.HorizontalLayoutGroup>(footerRowGo);
                footerHlg.padding = new RectOffset(0, 0, 0, 0);
                footerHlg.spacing = 0f;
                footerHlg.childAlignment = TextAnchor.MiddleRight;
                footerHlg.childControlWidth = false;
                footerHlg.childControlHeight = false;
                footerHlg.childForceExpandWidth = false;
                footerHlg.childForceExpandHeight = false;
                UnityEngine.UI.LayoutElement footerLayout = EnsureComponent<UnityEngine.UI.LayoutElement>(footerRowGo);
                footerLayout.ignoreLayout = false;
                footerLayout.minHeight = 36f;
                footerLayout.preferredHeight = 36f;

                GameObject continueBtnGo = EnsureChild(footerRowGo.transform, "ContinueButton");
                RectTransform continueBtnRect = EnsureComponent<RectTransform>(continueBtnGo);
                continueBtnRect.sizeDelta = new Vector2(168f, 34f);

                UnityEngine.UI.Image continueBtnImg = EnsureComponent<UnityEngine.UI.Image>(continueBtnGo);
                continueBtnImg.sprite = pillSprite;
                continueBtnImg.type = UnityEngine.UI.Image.Type.Sliced;
                continueBtnImg.color = WithAlpha(Color.Lerp(Palette.ShadowCool, Palette.OvercastSky, 0.22f), 0.88f);
                continueBtnImg.raycastTarget = true;

                UnityEngine.UI.Button continueButton = EnsureComponent<UnityEngine.UI.Button>(continueBtnGo);
                continueButton.targetGraphic = continueBtnImg;
                ConfigureButtonColors(continueButton);

                GameObject continueBorderGo = EnsureChild(continueBtnGo.transform, "ContinueButtonBorder");
                continueBorderGo.transform.SetSiblingIndex(0);
                StretchToParent(EnsureComponent<RectTransform>(continueBorderGo));
                UnityEngine.UI.Image continueBorderImg = EnsureComponent<UnityEngine.UI.Image>(continueBorderGo);
                continueBorderImg.sprite = borderSprite;
                continueBorderImg.type = UnityEngine.UI.Image.Type.Sliced;
                continueBorderImg.color = WithAlpha(Palette.AccentWarm, 0.56f);
                continueBorderImg.raycastTarget = false;

                GameObject continueHintGo = EnsureChild(continueBtnGo.transform, "ContinueHintText");
                continueHintGo.transform.SetSiblingIndex(1);
                TextMeshProUGUI continueHintText = EnsureComponent<TextMeshProUGUI>(continueHintGo);
                StretchToParent(continueHintText.rectTransform);
                ConfigureTmp(continueHintText, fontAsset, "[E] Далее", 15.5f, FontStyles.Bold, Palette.HeroSecondary, TextAlignmentOptions.Center);
                continueHintText.characterSpacing = 1.2f;
                continueHintText.textWrappingMode = TextWrappingModes.NoWrap;

                // Bind all references back onto SubtitleUI
                subtitleUI.BindReferences(
                    canvasGroup,
                    cardGo,
                    cardBg,
                    accentBarImg,
                    speakerText,
                    bodyText,
                    continueHintText,
                    continueButton,
                    speakerRowGo);

                subtitleUI.BindStyleReferences(
                    dropShadowGo,
                    dropShadowRect,
                    borderFrameImg,
                    topAccentImg,
                    leftStripImg,
                    headerDividerImg,
                    footerRowGo,
                    continueBorderImg,
                    lineProgressText);

                subtitleUI.SetFadeSpeed(7.5f);
                subtitleUI.SetTypewriterSpeed(55f);

                PrefabUtility.SaveAsPrefabAsset(root, SubtitlePrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void UpdateNarrativeHudOverrides()
        {
            if (!File.Exists(Path.GetFullPath(NarrativeHudPrefabPath)))
                return;

            GameObject root = PrefabUtility.LoadPrefabContents(NarrativeHudPrefabPath);
            try
            {
                Transform subtitleTr = root.transform.Find("SubtitleUI");
                if (subtitleTr != null)
                {
                    RectTransform rect = subtitleTr.GetComponent<RectTransform>();
                    rect.anchorMin = new Vector2(0.5f, 0f);
                    rect.anchorMax = new Vector2(0.5f, 0f);
                    rect.pivot = new Vector2(0.5f, 0f);
                    rect.anchoredPosition = new Vector2(0f, 44f);
                    rect.sizeDelta = new Vector2(960f, 196f);
                }

                PrefabUtility.SaveAsPrefabAsset(root, NarrativeHudPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void CaptureReviewStates()
        {
            string reviewDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "UIReview"));
            Directory.CreateDirectory(reviewDir);

            LocalizedStringTableSO stringTable = AssetDatabase.LoadAssetAtPath<LocalizedStringTableSO>(LocalizationTools.StringTablePath);
            LocalizedTextureTableSO textureTable = AssetDatabase.LoadAssetAtPath<LocalizedTextureTableSO>(LocalizationTools.TextureTablePath);
            LocalizationService.RegisterTables(stringTable, textureTable);
            string prevLang = LocalizationService.CurrentLanguage;

            PixelationPreset prevPreset = PixelationRuntimeSettings.Preset;
            bool prevDither = PixelationRuntimeSettings.DitheringEnabled;
            float prevIntensity = PixelationRuntimeSettings.DitherIntensity;
            int prevSteps = PixelationRuntimeSettings.ColorSteps;

            Scene scene = EditorSceneManager.OpenScene(SandboxScenePath, OpenSceneMode.Single);
            GameObject tempHud = null;
            GameObject uiCamGo = null;

            try
            {
                Camera mainCam = Camera.main;
                if (mainCam == null)
                    throw new InvalidOperationException("Main Camera not found in Sandbox_Test.");

                // Position camera toward the foggy Ashwick field vista for atmospheric context
                mainCam.transform.position = new Vector3(-21.8f, 1.72f, 7.0f);
                mainCam.transform.LookAt(new Vector3(-23.2f, 2.55f, 26.0f));

                DialogueManager dm = UnityEngine.Object.FindAnyObjectByType<DialogueManager>(FindObjectsInactive.Include);
                Canvas hudCanvas = dm != null ? dm.GetComponent<Canvas>() : null;
                if (hudCanvas == null)
                {
                    GameObject hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(NarrativeHudPrefabPath);
                    tempHud = PrefabUtility.InstantiatePrefab(hudPrefab, scene) as GameObject;
                    hudCanvas = tempHud.GetComponent<Canvas>();
                }

                // Hide unrelated HUD elements so only the dialogue card is inspected
                Transform promptTr = hudCanvas.transform.Find("InteractionPromptUI");
                if (promptTr != null) promptTr.gameObject.SetActive(false);
                Transform noteTr = hudCanvas.transform.Find("NoteReaderUI");
                if (noteTr != null) noteTr.gameObject.SetActive(false);
                Transform pauseTr = hudCanvas.transform.Find("PF_PauseMenuUI");
                if (pauseTr != null) pauseTr.gameObject.SetActive(false);

                SubtitleUI subtitle = hudCanvas.GetComponentInChildren<SubtitleUI>(true);
                if (subtitle == null)
                    throw new InvalidOperationException("SubtitleUI not found under NarrativeHUD.");

                // Prepare UI-only camera on the UI layer for crisp 1920x1080 compositing over the 270p 3D background
                int uiLayer = LayerMask.NameToLayer("UI");
                if (uiLayer < 0) uiLayer = 5;
                SetLayerRecursively(hudCanvas.gameObject, uiLayer);

                uiCamGo = new GameObject("TempUICaptureCamera", typeof(Camera));
                Camera uiCam = uiCamGo.GetComponent<Camera>();
                uiCam.transform.position = new Vector3(0f, -1000f, 0f);
                uiCam.clearFlags = CameraClearFlags.SolidColor;
                uiCam.backgroundColor = new Color(0f, 0f, 0f, 0f);
                uiCam.cullingMask = 1 << uiLayer;
                uiCam.orthographic = true;
                uiCam.nearClipPlane = 0.1f;
                uiCam.farClipPlane = 10f;
                UniversalAdditionalCameraData uiCamData = uiCam.GetUniversalAdditionalCameraData();
                uiCamData.renderPostProcessing = false;
                uiCamData.antialiasing = AntialiasingMode.None;

                RenderMode origRenderMode = hudCanvas.renderMode;
                Camera origWorldCam = hudCanvas.worldCamera;
                float origPlaneDist = hudCanvas.planeDistance;

                hudCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                hudCanvas.worldCamera = uiCam;
                hudCanvas.planeDistance = 1f;

                subtitle.SetTypewriterSpeed(0f);
                subtitle.SetFadeSpeed(0f);

                // Render 270p background once
                PixelationRuntimeSettings.SetPreset(PixelationPreset.Retro270p, saveToPrefs: false);
                PixelationRuntimeSettings.SetDithering(true, PixelationRuntimeSettings.DefaultDitherIntensity, PixelationRuntimeSettings.DefaultColorSteps, saveToPrefs: false);
                Color32[] bgPixels = RenderCameraPixels(mainCam, 1920, 1080, opaque: true);

                // Render UI states cleanly without pixelation
                PixelationRuntimeSettings.SetPreset(PixelationPreset.Off, saveToPrefs: false);
                PixelationRuntimeSettings.SetDithering(false, 0f, 0, saveToPrefs: false);

                // State 1: NPC Dialogue RU (multi-line 1 / 3)
                LocalizationService.SetLanguage("ru", false);
                subtitle.SetLineProgress(1, 3);
                subtitle.ShowLine(
                    "Рыбак-отшельник",
                    "Живой? Вот это удача... Тебя выбросило на камни ещё до рассвета. Погрейся, парень, туман сегодня сырой.",
                    showContinueHint: true,
                    isLastLine: false,
                    isMemoryWhisper: false);
                LogAndCompositeState("01_npc_dialogue_ru", subtitle, uiCam, bgPixels, reviewDir);

                // State 2: NPC Dialogue EN last line (4 / 4, [E] Finish)
                LocalizationService.SetLanguage("en", false);
                subtitle.SetLineProgress(4, 4);
                subtitle.ShowLine(
                    "Old neighbour",
                    "Three wheels on the box. Month first, then day. Just as it reads on the back of the photo, without the slash.",
                    showContinueHint: true,
                    isLastLine: true,
                    isMemoryWhisper: false);
                LogAndCompositeState("02_npc_dialogue_en_last", subtitle, uiCam, bgPixels, reviewDir);

                // State 3: Memory Whisper RU (italic, AccentMemory, collapsed footer)
                LocalizationService.SetLanguage("ru", false);
                subtitle.SetLineProgress(0, 0);
                subtitle.ShowLine(
                    "Воспоминание",
                    "Запах керосина и звон разбитого стекла в тумане... Лампа выпала из моих рук.",
                    showContinueHint: false,
                    isLastLine: true,
                    isMemoryWhisper: true);
                LogAndCompositeState("03_memory_whisper_ru", subtitle, uiCam, bgPixels, reviewDir);

                // State 4: Transient Bark without speaker (collapsed header, divider & footer)
                subtitle.SetLineProgress(0, 0);
                subtitle.ShowLine(
                    string.Empty,
                    "Голова гудит... В кармане только холодная зажигалка и обгоревший кусок письма.",
                    showContinueHint: false,
                    isLastLine: true,
                    isMemoryWhisper: false);
                LogAndCompositeState("04_transient_nospeaker_ru", subtitle, uiCam, bgPixels, reviewDir);

                subtitle.Hide();
                hudCanvas.renderMode = origRenderMode;
                hudCanvas.worldCamera = origWorldCam;
                hudCanvas.planeDistance = origPlaneDist;
            }
            finally
            {
                if (uiCamGo != null)
                    UnityEngine.Object.DestroyImmediate(uiCamGo);
                if (tempHud != null)
                    UnityEngine.Object.DestroyImmediate(tempHud);

                PixelationRuntimeSettings.SetPreset(prevPreset, saveToPrefs: false);
                PixelationRuntimeSettings.SetDithering(prevDither, prevIntensity, prevSteps, saveToPrefs: false);
                if (!string.IsNullOrEmpty(prevLang))
                    LocalizationService.SetLanguage(prevLang, false);
            }
        }

        private static void LogAndCompositeState(
            string fileName,
            SubtitleUI subtitle,
            Camera uiCam,
            Color32[] bgPixels,
            string reviewDir)
        {
            Canvas.ForceUpdateCanvases();
            RectTransform rootRect = subtitle.GetComponent<RectTransform>();
            RectTransform cardRect = subtitle.transform.Find("SubtitleCard") as RectTransform;
            RectTransform shadowRect = subtitle.transform.Find("DropShadow") as RectTransform;
            RectTransform headerRect = cardRect.Find("SpeakerHeader") as RectTransform;
            RectTransform bodyRect = cardRect.Find("SubtitleBody") as RectTransform;
            RectTransform footerRect = cardRect.Find("FooterRow") as RectTransform;
            RectTransform btnRect = footerRect.Find("ContinueButton") as RectTransform;

            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(cardRect);
            Canvas.ForceUpdateCanvases();

            Debug.Log($"[DialogueUIReview] State={fileName} | Root={rootRect.rect.size} | Card={cardRect.rect.size} | Shadow={shadowRect.rect.size} | Header={(headerRect.gameObject.activeSelf ? headerRect.rect.size.ToString() : "hidden")} | Body={bodyRect.rect.size} | Footer={(footerRect.gameObject.activeSelf ? footerRect.rect.size.ToString() : "hidden")} | Btn={(btnRect.gameObject.activeSelf ? btnRect.rect.size.ToString() : "hidden")}");

            Color32[] uiPixels = RenderCameraPixels(uiCam, 1920, 1080, opaque: false);
            Color32[] composite = new Color32[bgPixels.Length];
            for (int i = 0; i < composite.Length; i++)
            {
                Color32 bg = bgPixels[i];
                Color32 fg = uiPixels[i];
                float a = fg.a / 255f;
                float invA = 1f - a;
                byte r = (byte)Mathf.Clamp(Mathf.RoundToInt(fg.r * a + bg.r * invA), 0, 255);
                byte g = (byte)Mathf.Clamp(Mathf.RoundToInt(fg.g * a + bg.g * invA), 0, 255);
                byte b = (byte)Mathf.Clamp(Mathf.RoundToInt(fg.b * a + bg.b * invA), 0, 255);
                composite[i] = new Color32(r, g, b, 255);
            }

            Texture2D outTex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            try
            {
                outTex.SetPixels32(composite);
                outTex.Apply();
                byte[] png = outTex.EncodeToPNG();
                string outPath = Path.Combine(reviewDir, fileName + ".png");
                File.WriteAllBytes(outPath, png);
                Debug.Log($"[DialogueUIReview] Saved capture -> {outPath}");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(outTex);
            }
        }

        private static Color32[] RenderCameraPixels(Camera cam, int width, int height, bool opaque)
        {
            RenderTexture rt = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            RenderTexture prevTarget = cam.targetTexture;
            RenderTexture prevActive = RenderTexture.active;
            Texture2D tex = null;
            try
            {
                cam.targetTexture = rt;
                cam.Render();
                cam.Render();
                RenderTexture.active = rt;
                tex = new Texture2D(width, height, opaque ? TextureFormat.RGB24 : TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                return tex.GetPixels32();
            }
            finally
            {
                cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
                RenderTexture.ReleaseTemporary(rt);
                if (tex != null)
                    UnityEngine.Object.DestroyImmediate(tex);
            }
        }

        private static Texture2D BuildRoundedRectTexture(int size, float radius, float inset)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[size * size];
            float half = size * 0.5f;
            Vector2 boxHalf = new Vector2(half - inset, half - inset);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                    float dist = SdRoundedBox(p, boxHalf, radius);
                    float alpha = Mathf.Clamp01(0.5f - dist);
                    byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildRoundedBorderTexture(int size, float radius, float thickness, float inset)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[size * size];
            float half = size * 0.5f;
            Vector2 boxHalf = new Vector2(half - inset, half - inset);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                    float dist = SdRoundedBox(p, boxHalf, radius);
                    float outer = Mathf.Clamp01(0.5f - dist);
                    float inner = Mathf.Clamp01(dist + thickness + 0.25f);
                    float alpha = outer * inner;
                    byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildDropShadowTexture(int size, float radius, float blurRadius)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[size * size];
            float half = size * 0.5f;
            Vector2 boxHalf = new Vector2(half - blurRadius - 1f, half - blurRadius - 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                    float dist = SdRoundedBox(p, boxHalf, radius);
                    float alpha;
                    if (dist <= 0f)
                    {
                        alpha = 0.85f;
                    }
                    else if (dist >= blurRadius)
                    {
                        alpha = 0f;
                    }
                    else
                    {
                        float t = dist / blurRadius;
                        alpha = 0.85f * Mathf.Exp(-3.6f * t * t) * (1f - t);
                    }
                    byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildGradientHairlineTexture(int width, int height)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[width * height];

            for (int x = 0; x < width; x++)
            {
                float u = x / (float)(width - 1);
                float alpha;
                if (u <= 0.15f)
                {
                    alpha = 1f;
                }
                else
                {
                    float t = (u - 0.15f) / 0.85f;
                    alpha = Mathf.Pow(1f - t, 1.4f);
                }

                byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha) * 255f);
                Color32 col = new Color32(255, 255, 255, a);
                for (int y = 0; y < height; y++)
                    pixels[y * width + x] = col;
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }

        private static float SdRoundedBox(Vector2 p, Vector2 b, float r)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x) - b.x + r, Mathf.Abs(p.y) - b.y + r);
            return Mathf.Min(Mathf.Max(q.x, q.y), 0f) + new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude - r;
        }

        private static void SavePng(string assetPath, Texture2D tex, Vector4 border)
        {
            try
            {
                string fullPath = Path.GetFullPath(assetPath);
                Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
                File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tex);
            }

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            if (AssetImporter.GetAtPath(assetPath) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spriteBorder = border;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.sRGBTexture = true;
                importer.SaveAndReimport();
            }
        }

        private static void SetLayerRecursively(GameObject go, int layer)
        {
            go.layer = layer;
            Transform t = go.transform;
            for (int i = 0; i < t.childCount; i++)
                SetLayerRecursively(t.GetChild(i).gameObject, layer);
        }

        private static GameObject EnsureChild(Transform parent, string childName)
        {
            Transform existing = parent.Find(childName);
            if (existing != null)
                return existing.gameObject;

            GameObject go = new GameObject(childName, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static T EnsureComponent<T>(GameObject go) where T : Component
        {
            T comp = go.GetComponent<T>();
            if (comp == null)
                comp = go.AddComponent<T>();
            return comp;
        }

        private static void ConfigureTmp(
            TextMeshProUGUI tmp,
            TMP_FontAsset fontAsset,
            string initialText,
            float fontSize,
            FontStyles style,
            Color color,
            TextAlignmentOptions alignment)
        {
            if (fontAsset != null)
                tmp.font = fontAsset;
            tmp.text = initialText;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.raycastTarget = false;
        }

        private static void ConfigureButtonColors(UnityEngine.UI.Button button)
        {
            UnityEngine.UI.ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.Lerp(Color.white, Palette.AccentWarm, 0.35f);
            colors.selectedColor = Color.Lerp(Color.white, Palette.AccentWarm, 0.45f);
            colors.pressedColor = Color.Lerp(Color.white, Palette.TimberDark, 0.30f);
            colors.disabledColor = WithAlpha(Palette.FogMist, 0.45f);
            colors.fadeDuration = 0.12f;
            button.colors = colors;
        }

        private static void StretchToParent(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        private static TMP_FontAsset LoadDefaultTmpFont()
        {
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(DefaultFontPath);
            return font != null ? font : TMP_Settings.defaultFontAsset;
        }

        private static void EnsureFolderExists(string assetFolderPath)
        {
            string normalized = assetFolderPath.Replace("\\", "/").TrimEnd('/');
            if (AssetDatabase.IsValidFolder(normalized))
                return;

            string[] parts = normalized.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
