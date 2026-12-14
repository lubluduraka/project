using System;
using System.Collections.Generic;
using System.IO;
using MistAndEcho.Core;
using MistAndEcho.Interaction;
using MistAndEcho.Narrative;
using MistAndEcho.Player;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace MistAndEcho.Editor
{
    /// <summary>
    /// Builds and wires TASK-04 assets:
    /// - Event channels in Assets/_Game/ScriptableObjects/Events/
    /// - Sample GDD dialogue & note assets in Assets/_Game/ScriptableObjects/Dialogue/
    /// - Minimalist ShadowCool uGUI + TMP prefabs in Assets/_Game/Prefabs/UI/
    /// - InteractionSensor on Assets/_Game/Prefabs/Player/Player.prefab
    /// - Optional test NPC, readable note, Narrative HUD, and EventSystem in Sandbox_Test.unity
    /// </summary>
    public static class InteractionNarrativeBuilder
    {
        public const string InputActionsPath = "Assets/_Game/Scripts/Player/PlayerInputActions.inputactions";
        public const string EventsFolder = "Assets/_Game/ScriptableObjects/Events";
        public const string DialogueFolder = "Assets/_Game/ScriptableObjects/Dialogue";
        public const string UIPrefabsFolder = "Assets/_Game/Prefabs/UI";
        public const string PlayerPrefabPath = "Assets/_Game/Prefabs/Player/Player.prefab";
        public const string SandboxScenePath = "Assets/_Game/Scenes/Sandbox_Test.unity";
        public const string MaterialsFolder = "Assets/_Game/Art/Materials";
        public const string DefaultFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        public const string OverlayEventPath = EventsFolder + "/OnUIOverlayToggled.asset";
        public const string PromptEventPath = EventsFolder + "/OnInteractionPromptChanged.asset";
        public const string DialogueEventPath = EventsFolder + "/OnDialogueRequested.asset";
        public const string NoteEventPath = EventsFolder + "/OnNoteRequested.asset";
        public const string SubtitleLineEventPath = EventsFolder + "/OnSubtitleLineRequested.asset";

        public const string FishermanIntroDialoguePath = DialogueFolder + "/DLG_ShoreFisherman_Intro.asset";
        public const string FishermanRepeatDialoguePath = DialogueFolder + "/DLG_ShoreFisherman_Repeat.asset";
        public const string BurnedLetterPart1NotePath = DialogueFolder + "/Note_BurnedLetter_Part1.asset";

        public const string PromptPrefabPath = UIPrefabsFolder + "/PF_InteractionPromptUI.prefab";
        public const string SubtitlePrefabPath = UIPrefabsFolder + "/PF_SubtitleUI.prefab";
        public const string NoteReaderPrefabPath = UIPrefabsFolder + "/PF_NoteReaderUI.prefab";
        public const string NarrativeHudPrefabPath = UIPrefabsFolder + "/PF_NarrativeHUD.prefab";

        [MenuItem("Tools/Mist & Echo/TASK-04/Build Interaction, Dialogue & UI Prefabs")]
        public static void BuildAssetsFromMenu()
        {
            BuildAllInternal(wireSandboxScene: false, exitOnComplete: false);
        }

        [MenuItem("Tools/Mist & Echo/TASK-04/Build All & Wire Sandbox_Test Scene")]
        public static void BuildAllAndWireSandboxFromMenu()
        {
            BuildAllInternal(wireSandboxScene: true, exitOnComplete: false);
        }

        /// <summary>
        /// Batch-mode entry point:
        /// -executeMethod MistAndEcho.Editor.InteractionNarrativeBuilder.BuildAllBatchMode
        /// </summary>
        public static void BuildAllBatchMode()
        {
            BuildAllInternal(wireSandboxScene: true, exitOnComplete: true);
        }

        private static void BuildAllInternal(bool wireSandboxScene, bool exitOnComplete)
        {
            try
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                InputActionReference interactRef = FindInputActionRef(InputActionsPath, "Player/Interact");
                TMP_FontAsset fontAsset = LoadDefaultTmpFont();

                BoolEventChannelSO overlayChannel = EnsureAsset<BoolEventChannelSO>(OverlayEventPath);
                InteractionPromptEventChannelSO promptChannel = EnsureAsset<InteractionPromptEventChannelSO>(PromptEventPath);
                DialogueEventChannelSO dialogueChannel = EnsureAsset<DialogueEventChannelSO>(DialogueEventPath);
                NoteEventChannelSO noteChannel = EnsureAsset<NoteEventChannelSO>(NoteEventPath);
                StringEventChannelSO subtitleLineChannel = EnsureAsset<StringEventChannelSO>(SubtitleLineEventPath);

                DialogueSequenceSO fishermanIntro = EnsureFishermanIntroDialogue();
                DialogueSequenceSO fishermanRepeat = EnsureFishermanRepeatDialogue();
                ReadableNoteSO burnedLetterPart1 = EnsureBurnedLetterPart1Note();

                GameObject promptPrefab = BuildInteractionPromptPrefab(promptChannel, fontAsset);
                GameObject subtitlePrefab = BuildSubtitlePrefab(fontAsset);
                GameObject noteReaderPrefab = BuildNoteReaderPrefab(noteChannel, overlayChannel, interactRef, fontAsset);
                GameObject hudPrefab = BuildNarrativeHudPrefab(
                    promptPrefab,
                    subtitlePrefab,
                    noteReaderPrefab,
                    dialogueChannel,
                    subtitleLineChannel,
                    overlayChannel,
                    interactRef);

                WireInteractionSensorOnPlayerPrefab(overlayChannel, promptChannel);

                if (wireSandboxScene)
                {
                    WireSandboxTestScene(
                        hudPrefab,
                        fishermanIntro,
                        fishermanRepeat,
                        burnedLetterPart1,
                        dialogueChannel,
                        noteChannel);
                }

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                Debug.Log("[InteractionNarrativeBuilder] Successfully built TASK-04 channels, dialogue/note SOs, UI prefabs, and Player InteractionSensor.");

                if (exitOnComplete)
                    EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[InteractionNarrativeBuilder] Build failed: {ex}");
                if (exitOnComplete)
                    EditorApplication.Exit(1);
            }
        }

        private static DialogueSequenceSO EnsureFishermanIntroDialogue()
        {
            DialogueSequenceSO asset = EnsureAsset<DialogueSequenceSO>(FishermanIntroDialoguePath);
            asset.Configure(
                "DLG_ShoreFisherman_Intro",
                new List<DialogueLine>
                {
                    new DialogueLine(
                        "Рыбак-отшельник",
                        "Живой? Вот это удача... Тебя выбросило на камни ещё до рассвета. Погрейся, парень, туман сегодня сырой.",
                        4.0f),
                    new DialogueLine(
                        "Рыбак-отшельник",
                        "Лицо у тебя знакомое... Не ты ли тот самый Rye из Ashwick? Давно я в поселение не ходил, всё здесь у берега сижу.",
                        4.5f),
                    new DialogueLine(
                        "Рыбак-отшельник",
                        "Если ищешь дорогу назад — держись старых столбов с проводами. Они выведут прямо к окраине.",
                        4.0f)
                },
                lockMovement: true,
                manualAdvance: true,
                canSkip: true);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static DialogueSequenceSO EnsureFishermanRepeatDialogue()
        {
            DialogueSequenceSO asset = EnsureAsset<DialogueSequenceSO>(FishermanRepeatDialoguePath);
            asset.Configure(
                "DLG_ShoreFisherman_Repeat",
                new List<DialogueLine>
                {
                    new DialogueLine(
                        "Рыбак-отшельник",
                        "Иди вдоль столбов с проводами, Rye. В таком тумане легко сбиться с тропы.",
                        3.5f)
                },
                lockMovement: true,
                manualAdvance: true,
                canSkip: true);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static ReadableNoteSO EnsureBurnedLetterPart1Note()
        {
            ReadableNoteSO asset = EnsureAsset<ReadableNoteSO>(BurnedLetterPart1NotePath);
            asset.Configure(
                "BurnedLetter_Part1",
                "Обгоревший кусок письма",
                "«Сынок, если ты когда-нибудь вернёшься к причалу... Мы долго ждали, что туман рассеется и ты снова переступишь наш порог. Никто здесь не забыл ту ночь у старой пристани, и свет в окне до сих пор...»",
                "— Край листа обуглен. Вторая половина утрачена.");
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static GameObject BuildInteractionPromptPrefab(
            InteractionPromptEventChannelSO promptChannel,
            TMP_FontAsset fontAsset)
        {
            EnsureFolderExists(UIPrefabsFolder);

            GameObject root = new GameObject("PF_InteractionPromptUI", typeof(RectTransform), typeof(CanvasGroup));
            try
            {
                RectTransform rootRect = root.GetComponent<RectTransform>();
                rootRect.anchorMin = new Vector2(0.5f, 0f);
                rootRect.anchorMax = new Vector2(0.5f, 0f);
                rootRect.pivot = new Vector2(0.5f, 0f);
                rootRect.anchoredPosition = new Vector2(0f, 196f);
                rootRect.sizeDelta = new Vector2(360f, 56f);

                CanvasGroup canvasGroup = root.GetComponent<CanvasGroup>();
                canvasGroup.alpha = 0f;
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;

                GameObject pill = new GameObject(
                    "PromptPill",
                    typeof(RectTransform),
                    typeof(UnityEngine.UI.Image),
                    typeof(UnityEngine.UI.Outline),
                    typeof(UnityEngine.UI.HorizontalLayoutGroup),
                    typeof(UnityEngine.UI.ContentSizeFitter));
                pill.transform.SetParent(root.transform, false);

                RectTransform pillRect = pill.GetComponent<RectTransform>();
                pillRect.anchorMin = new Vector2(0.5f, 0.5f);
                pillRect.anchorMax = new Vector2(0.5f, 0.5f);
                pillRect.pivot = new Vector2(0.5f, 0.5f);
                pillRect.anchoredPosition = Vector2.zero;

                UnityEngine.UI.Image bgImage = pill.GetComponent<UnityEngine.UI.Image>();
                bgImage.color = WithAlpha(Palette.ShadowCool, 0.86f);
                bgImage.raycastTarget = false;

                UnityEngine.UI.Outline pillOutline = pill.GetComponent<UnityEngine.UI.Outline>();
                pillOutline.effectColor = WithAlpha(Palette.FogMist, 0.35f);
                pillOutline.effectDistance = new Vector2(1f, -1f);

                UnityEngine.UI.HorizontalLayoutGroup hlg = pill.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                hlg.padding = new RectOffset(14, 20, 10, 10);
                hlg.spacing = 12f;
                hlg.childAlignment = TextAnchor.MiddleCenter;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = false;
                hlg.childForceExpandHeight = false;

                UnityEngine.UI.ContentSizeFitter csf = pill.GetComponent<UnityEngine.UI.ContentSizeFitter>();
                csf.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
                csf.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

                // Keycap badge [E]
                GameObject badge = new GameObject(
                    "KeyBadge",
                    typeof(RectTransform),
                    typeof(UnityEngine.UI.Image),
                    typeof(UnityEngine.UI.Outline),
                    typeof(UnityEngine.UI.LayoutElement));
                badge.transform.SetParent(pill.transform, false);

                UnityEngine.UI.Image badgeImg = badge.GetComponent<UnityEngine.UI.Image>();
                badgeImg.color = Palette.HeroPrimary;
                badgeImg.raycastTarget = false;

                UnityEngine.UI.Outline badgeOutline = badge.GetComponent<UnityEngine.UI.Outline>();
                badgeOutline.effectColor = WithAlpha(Palette.AccentWarm, 0.90f);
                badgeOutline.effectDistance = new Vector2(1.5f, -1.5f);

                UnityEngine.UI.LayoutElement badgeLayout = badge.GetComponent<UnityEngine.UI.LayoutElement>();
                badgeLayout.minWidth = 36f;
                badgeLayout.minHeight = 36f;
                badgeLayout.preferredWidth = 36f;
                badgeLayout.preferredHeight = 36f;

                TextMeshProUGUI keyText = CreateTmpChild(
                    "KeyLabel",
                    badge.transform,
                    "E",
                    20f,
                    FontStyles.Bold,
                    Palette.AccentWarm,
                    TextAlignmentOptions.Center,
                    fontAsset);
                StretchToParent(keyText.rectTransform);
                keyText.textWrappingMode = TextWrappingModes.NoWrap;

                // Action prompt label
                TextMeshProUGUI actionText = CreateTmpChild(
                    "ActionLabel",
                    pill.transform,
                    "Осмотреть",
                    22f,
                    FontStyles.Normal,
                    Palette.HeroSecondary,
                    TextAlignmentOptions.MidlineLeft,
                    fontAsset);
                actionText.textWrappingMode = TextWrappingModes.NoWrap;
                actionText.overflowMode = TextOverflowModes.Ellipsis;
                UnityEngine.UI.LayoutElement actionLayout = actionText.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
                actionLayout.preferredWidth = -1f;

                InteractionPromptUI promptUI = root.AddComponent<InteractionPromptUI>();
                promptUI.BindReferences(canvasGroup, pill, pillRect, bgImage, badgeImg, keyText, actionText, actionLayout);
                promptUI.ConfigureChannel(promptChannel);

                return SavePrefab(root, PromptPrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static GameObject BuildSubtitlePrefab(TMP_FontAsset fontAsset)
        {
            EnsureFolderExists(UIPrefabsFolder);

            GameObject root = new GameObject("PF_SubtitleUI", typeof(RectTransform), typeof(CanvasGroup));
            try
            {
                RectTransform rootRect = root.GetComponent<RectTransform>();
                rootRect.anchorMin = new Vector2(0.5f, 0f);
                rootRect.anchorMax = new Vector2(0.5f, 0f);
                rootRect.pivot = new Vector2(0.5f, 0f);
                rootRect.anchoredPosition = new Vector2(0f, 36f);
                rootRect.sizeDelta = new Vector2(1040f, 196f);

                CanvasGroup canvasGroup = root.GetComponent<CanvasGroup>();
                canvasGroup.alpha = 0f;
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;

                GameObject card = new GameObject(
                    "SubtitleCard",
                    typeof(RectTransform),
                    typeof(UnityEngine.UI.Image),
                    typeof(UnityEngine.UI.Outline),
                    typeof(UnityEngine.UI.VerticalLayoutGroup),
                    typeof(UnityEngine.UI.ContentSizeFitter));
                card.transform.SetParent(root.transform, false);

                RectTransform cardRect = card.GetComponent<RectTransform>();
                cardRect.anchorMin = new Vector2(0f, 0f);
                cardRect.anchorMax = new Vector2(1f, 0f);
                cardRect.pivot = new Vector2(0.5f, 0f);
                cardRect.anchoredPosition = Vector2.zero;
                cardRect.sizeDelta = new Vector2(0f, 196f);

                UnityEngine.UI.Image cardBg = card.GetComponent<UnityEngine.UI.Image>();
                cardBg.color = WithAlpha(Palette.ShadowCool, 0.88f);
                cardBg.raycastTarget = false;

                UnityEngine.UI.Outline cardOutline = card.GetComponent<UnityEngine.UI.Outline>();
                cardOutline.effectColor = WithAlpha(Palette.FogMist, 0.30f);
                cardOutline.effectDistance = new Vector2(1f, -1f);

                UnityEngine.UI.VerticalLayoutGroup vlg = card.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
                vlg.padding = new RectOffset(28, 28, 18, 16);
                vlg.spacing = 10f;
                vlg.childAlignment = TextAnchor.UpperLeft;
                vlg.childControlWidth = true;
                vlg.childControlHeight = true;
                vlg.childForceExpandWidth = true;
                vlg.childForceExpandHeight = false;

                UnityEngine.UI.ContentSizeFitter cardFitter = card.GetComponent<UnityEngine.UI.ContentSizeFitter>();
                cardFitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
                cardFitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

                // Speaker header row
                GameObject speakerRow = new GameObject(
                    "SpeakerHeader",
                    typeof(RectTransform),
                    typeof(UnityEngine.UI.HorizontalLayoutGroup),
                    typeof(UnityEngine.UI.LayoutElement));
                speakerRow.transform.SetParent(card.transform, false);

                UnityEngine.UI.HorizontalLayoutGroup speakerHlg = speakerRow.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                speakerHlg.spacing = 10f;
                speakerHlg.childAlignment = TextAnchor.MiddleLeft;
                speakerHlg.childControlWidth = true;
                speakerHlg.childControlHeight = true;
                speakerHlg.childForceExpandWidth = false;
                speakerHlg.childForceExpandHeight = false;

                UnityEngine.UI.LayoutElement speakerRowLayout = speakerRow.GetComponent<UnityEngine.UI.LayoutElement>();
                speakerRowLayout.minHeight = 28f;
                speakerRowLayout.preferredHeight = 28f;

                GameObject accentBarGo = new GameObject(
                    "SpeakerAccentBar",
                    typeof(RectTransform),
                    typeof(UnityEngine.UI.Image),
                    typeof(UnityEngine.UI.LayoutElement));
                accentBarGo.transform.SetParent(speakerRow.transform, false);
                UnityEngine.UI.LayoutElement accentBarLayout = accentBarGo.GetComponent<UnityEngine.UI.LayoutElement>();
                accentBarLayout.minWidth = 4f;
                accentBarLayout.preferredWidth = 4f;
                accentBarLayout.minHeight = 22f;
                accentBarLayout.preferredHeight = 22f;
                UnityEngine.UI.Image accentBarImg = accentBarGo.GetComponent<UnityEngine.UI.Image>();
                accentBarImg.color = Palette.AccentWarm;
                accentBarImg.raycastTarget = false;

                TextMeshProUGUI speakerText = CreateTmpChild(
                    "SpeakerName",
                    speakerRow.transform,
                    "Рыбак-отшельник",
                    20f,
                    FontStyles.Bold,
                    Palette.AccentWarm,
                    TextAlignmentOptions.MidlineLeft,
                    fontAsset);
                speakerText.characterSpacing = 2f;
                UnityEngine.UI.LayoutElement speakerTextLayout = speakerText.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
                speakerTextLayout.flexibleWidth = 1f;
                speakerTextLayout.minHeight = 28f;

                // Subtitle body
                TextMeshProUGUI bodyText = CreateTmpChild(
                    "SubtitleBody",
                    card.transform,
                    string.Empty,
                    24f,
                    FontStyles.Normal,
                    Palette.HeroSecondary,
                    TextAlignmentOptions.TopLeft,
                    fontAsset);
                bodyText.lineSpacing = 8f;
                bodyText.textWrappingMode = TextWrappingModes.Normal;
                UnityEngine.UI.LayoutElement bodyLayout = bodyText.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
                bodyLayout.minHeight = 64f;
                bodyLayout.flexibleHeight = 0f;

                // Footer continue button row
                GameObject footerRow = new GameObject(
                    "FooterRow",
                    typeof(RectTransform),
                    typeof(UnityEngine.UI.HorizontalLayoutGroup),
                    typeof(UnityEngine.UI.LayoutElement));
                footerRow.transform.SetParent(card.transform, false);

                UnityEngine.UI.HorizontalLayoutGroup footerHlg = footerRow.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                footerHlg.childAlignment = TextAnchor.MiddleRight;
                footerHlg.childControlWidth = false;
                footerHlg.childControlHeight = false;
                footerHlg.childForceExpandWidth = false;
                footerHlg.childForceExpandHeight = false;

                UnityEngine.UI.LayoutElement footerLayout = footerRow.GetComponent<UnityEngine.UI.LayoutElement>();
                footerLayout.minHeight = 32f;
                footerLayout.preferredHeight = 32f;

                GameObject continueBtnGo = new GameObject(
                    "ContinueButton",
                    typeof(RectTransform),
                    typeof(UnityEngine.UI.Image),
                    typeof(UnityEngine.UI.Button));
                continueBtnGo.transform.SetParent(footerRow.transform, false);
                RectTransform continueBtnRect = continueBtnGo.GetComponent<RectTransform>();
                continueBtnRect.sizeDelta = new Vector2(180f, 32f);

                UnityEngine.UI.Image continueBtnImg = continueBtnGo.GetComponent<UnityEngine.UI.Image>();
                continueBtnImg.color = WithAlpha(Palette.HeroPrimary, 0.72f);
                continueBtnImg.raycastTarget = true;

                UnityEngine.UI.Button continueButton = continueBtnGo.GetComponent<UnityEngine.UI.Button>();
                ConfigureButtonColors(continueButton);

                TextMeshProUGUI continueHintText = CreateTmpChild(
                    "ContinueHintText",
                    continueBtnGo.transform,
                    "[E] Далее",
                    16f,
                    FontStyles.Normal,
                    Palette.FogMist,
                    TextAlignmentOptions.Center,
                    fontAsset);
                StretchToParent(continueHintText.rectTransform);

                SubtitleUI subtitleUI = root.AddComponent<SubtitleUI>();
                subtitleUI.BindReferences(
                    canvasGroup,
                    card,
                    cardBg,
                    accentBarImg,
                    speakerText,
                    bodyText,
                    continueHintText,
                    continueButton,
                    speakerRow);

                return SavePrefab(root, SubtitlePrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static GameObject BuildNoteReaderPrefab(
            NoteEventChannelSO noteChannel,
            BoolEventChannelSO overlayChannel,
            InputActionReference interactRef,
            TMP_FontAsset fontAsset)
        {
            EnsureFolderExists(UIPrefabsFolder);

            GameObject root = new GameObject("PF_NoteReaderUI", typeof(RectTransform), typeof(CanvasGroup));
            try
            {
                StretchToParent(root.GetComponent<RectTransform>());

                CanvasGroup canvasGroup = root.GetComponent<CanvasGroup>();
                canvasGroup.alpha = 0f;
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;

                GameObject overlayRoot = new GameObject("OverlayRoot", typeof(RectTransform));
                overlayRoot.transform.SetParent(root.transform, false);
                StretchToParent(overlayRoot.GetComponent<RectTransform>());

                // Full-screen dimmed backdrop
                GameObject dimmerGo = new GameObject("BackdropDimmer", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                dimmerGo.transform.SetParent(overlayRoot.transform, false);
                StretchToParent(dimmerGo.GetComponent<RectTransform>());
                UnityEngine.UI.Image dimmerImg = dimmerGo.GetComponent<UnityEngine.UI.Image>();
                dimmerImg.color = WithAlpha(Palette.ShadowCool, 0.62f);
                dimmerImg.raycastTarget = true;

                // Centered note card
                GameObject cardGo = new GameObject(
                    "NoteCard",
                    typeof(RectTransform),
                    typeof(UnityEngine.UI.Image),
                    typeof(UnityEngine.UI.Outline),
                    typeof(UnityEngine.UI.VerticalLayoutGroup));
                cardGo.transform.SetParent(overlayRoot.transform, false);

                RectTransform cardRect = cardGo.GetComponent<RectTransform>();
                cardRect.anchorMin = new Vector2(0.5f, 0.5f);
                cardRect.anchorMax = new Vector2(0.5f, 0.5f);
                cardRect.pivot = new Vector2(0.5f, 0.5f);
                cardRect.anchoredPosition = Vector2.zero;
                cardRect.sizeDelta = new Vector2(860f, 540f);

                UnityEngine.UI.Image cardImg = cardGo.GetComponent<UnityEngine.UI.Image>();
                cardImg.color = WithAlpha(Palette.ShadowCool, 0.94f);
                cardImg.raycastTarget = true;

                UnityEngine.UI.Outline cardOutline = cardGo.GetComponent<UnityEngine.UI.Outline>();
                cardOutline.effectColor = WithAlpha(Palette.FogMist, 0.35f);
                cardOutline.effectDistance = new Vector2(1.5f, -1.5f);

                UnityEngine.UI.VerticalLayoutGroup cardVlg = cardGo.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
                cardVlg.padding = new RectOffset(44, 44, 36, 30);
                cardVlg.spacing = 18f;
                cardVlg.childAlignment = TextAnchor.UpperLeft;
                cardVlg.childControlWidth = true;
                cardVlg.childControlHeight = true;
                cardVlg.childForceExpandWidth = true;
                cardVlg.childForceExpandHeight = false;

                // Title
                TextMeshProUGUI titleText = CreateTmpChild(
                    "NoteTitle",
                    cardGo.transform,
                    "Обгоревший кусок письма",
                    30f,
                    FontStyles.Bold,
                    Palette.HeroSecondary,
                    TextAlignmentOptions.MidlineLeft,
                    fontAsset);
                UnityEngine.UI.LayoutElement titleLayout = titleText.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
                titleLayout.minHeight = 42f;

                // Warm accent divider
                GameObject dividerGo = new GameObject(
                    "AccentDivider",
                    typeof(RectTransform),
                    typeof(UnityEngine.UI.Image),
                    typeof(UnityEngine.UI.LayoutElement));
                dividerGo.transform.SetParent(cardGo.transform, false);
                UnityEngine.UI.Image dividerImg = dividerGo.GetComponent<UnityEngine.UI.Image>();
                dividerImg.color = WithAlpha(Palette.AccentWarm, 0.85f);
                dividerImg.raycastTarget = false;
                UnityEngine.UI.LayoutElement dividerLayout = dividerGo.GetComponent<UnityEngine.UI.LayoutElement>();
                dividerLayout.minHeight = 2f;
                dividerLayout.preferredHeight = 2f;

                // Scrollable body area (prevents vertical clipping on long multi-paragraph letters such as BurnedLetter_Part2)
                GameObject scrollViewGo = new GameObject(
                    "BodyScrollView",
                    typeof(RectTransform),
                    typeof(UnityEngine.UI.ScrollRect),
                    typeof(UnityEngine.UI.LayoutElement));
                scrollViewGo.transform.SetParent(cardGo.transform, false);

                UnityEngine.UI.LayoutElement scrollLayout = scrollViewGo.GetComponent<UnityEngine.UI.LayoutElement>();
                scrollLayout.minHeight = 240f;
                scrollLayout.flexibleHeight = 1f;

                GameObject viewportGo = new GameObject(
                    "Viewport",
                    typeof(RectTransform),
                    typeof(UnityEngine.UI.Image),
                    typeof(UnityEngine.UI.RectMask2D));
                viewportGo.transform.SetParent(scrollViewGo.transform, false);
                RectTransform viewportRect = viewportGo.GetComponent<RectTransform>();
                StretchToParent(viewportRect);

                // Transparent Image receives drag and wheel raycasts for ScrollRect while RectMask2D clips overflow.
                UnityEngine.UI.Image viewportImg = viewportGo.GetComponent<UnityEngine.UI.Image>();
                viewportImg.color = new Color(0f, 0f, 0f, 0f);
                viewportImg.raycastTarget = true;

                GameObject contentGo = new GameObject(
                    "Content",
                    typeof(RectTransform),
                    typeof(UnityEngine.UI.VerticalLayoutGroup),
                    typeof(UnityEngine.UI.ContentSizeFitter));
                contentGo.transform.SetParent(viewportGo.transform, false);

                RectTransform contentRect = contentGo.GetComponent<RectTransform>();
                contentRect.anchorMin = new Vector2(0f, 1f);
                contentRect.anchorMax = new Vector2(1f, 1f);
                contentRect.pivot = new Vector2(0.5f, 1f);
                contentRect.anchoredPosition = Vector2.zero;
                contentRect.sizeDelta = Vector2.zero;

                UnityEngine.UI.VerticalLayoutGroup contentVlg = contentGo.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
                contentVlg.padding = new RectOffset(0, 8, 2, 6);
                contentVlg.childAlignment = TextAnchor.UpperLeft;
                contentVlg.childControlWidth = true;
                contentVlg.childControlHeight = true;
                contentVlg.childForceExpandWidth = true;
                contentVlg.childForceExpandHeight = false;

                UnityEngine.UI.ContentSizeFitter contentFitter = contentGo.GetComponent<UnityEngine.UI.ContentSizeFitter>();
                contentFitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
                contentFitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

                UnityEngine.UI.ScrollRect bodyScrollRect = scrollViewGo.GetComponent<UnityEngine.UI.ScrollRect>();
                bodyScrollRect.viewport = viewportRect;
                bodyScrollRect.content = contentRect;
                bodyScrollRect.horizontal = false;
                bodyScrollRect.vertical = true;
                bodyScrollRect.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;
                bodyScrollRect.inertia = true;
                bodyScrollRect.decelerationRate = 0.135f;
                bodyScrollRect.scrollSensitivity = 32f;

                // Body text inside scroll content
                TextMeshProUGUI bodyText = CreateTmpChild(
                    "NoteBody",
                    contentGo.transform,
                    string.Empty,
                    22f,
                    FontStyles.Normal,
                    Palette.HeroSecondary,
                    TextAlignmentOptions.TopLeft,
                    fontAsset);
                bodyText.lineSpacing = 12f;
                bodyText.textWrappingMode = TextWrappingModes.Normal;

                // Optional footer / signature
                TextMeshProUGUI footerText = CreateTmpChild(
                    "NoteFooter",
                    cardGo.transform,
                    string.Empty,
                    18f,
                    FontStyles.Italic,
                    Palette.FogMist,
                    TextAlignmentOptions.MidlineRight,
                    fontAsset);
                UnityEngine.UI.LayoutElement footerLayout = footerText.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
                footerLayout.minHeight = 28f;

                // Close button row
                GameObject closeRow = new GameObject(
                    "CloseRow",
                    typeof(RectTransform),
                    typeof(UnityEngine.UI.HorizontalLayoutGroup),
                    typeof(UnityEngine.UI.LayoutElement));
                closeRow.transform.SetParent(cardGo.transform, false);
                UnityEngine.UI.HorizontalLayoutGroup closeHlg = closeRow.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                closeHlg.childAlignment = TextAnchor.MiddleRight;
                closeHlg.childControlWidth = false;
                closeHlg.childControlHeight = false;
                closeHlg.childForceExpandWidth = false;
                closeHlg.childForceExpandHeight = false;
                UnityEngine.UI.LayoutElement closeRowLayout = closeRow.GetComponent<UnityEngine.UI.LayoutElement>();
                closeRowLayout.minHeight = 42f;
                closeRowLayout.preferredHeight = 42f;

                GameObject closeBtnGo = new GameObject(
                    "CloseButton",
                    typeof(RectTransform),
                    typeof(UnityEngine.UI.Image),
                    typeof(UnityEngine.UI.Outline),
                    typeof(UnityEngine.UI.Button));
                closeBtnGo.transform.SetParent(closeRow.transform, false);
                closeBtnGo.GetComponent<RectTransform>().sizeDelta = new Vector2(236f, 42f);

                UnityEngine.UI.Image closeBtnImg = closeBtnGo.GetComponent<UnityEngine.UI.Image>();
                closeBtnImg.color = WithAlpha(Palette.HeroPrimary, 0.92f);
                closeBtnImg.raycastTarget = true;

                UnityEngine.UI.Outline closeBtnOutline = closeBtnGo.GetComponent<UnityEngine.UI.Outline>();
                closeBtnOutline.effectColor = WithAlpha(Palette.AccentWarm, 0.75f);
                closeBtnOutline.effectDistance = new Vector2(1f, -1f);

                UnityEngine.UI.Button closeButton = closeBtnGo.GetComponent<UnityEngine.UI.Button>();
                ConfigureButtonColors(closeButton);

                TextMeshProUGUI closeHintText = CreateTmpChild(
                    "CloseHintText",
                    closeBtnGo.transform,
                    "[E / Esc] Закрыть",
                    16f,
                    FontStyles.Bold,
                    Palette.FogMist,
                    TextAlignmentOptions.Center,
                    fontAsset);
                StretchToParent(closeHintText.rectTransform);

                NoteReaderUI noteUI = root.AddComponent<NoteReaderUI>();
                noteUI.BindReferences(
                    canvasGroup,
                    overlayRoot,
                    dimmerImg,
                    cardImg,
                    dividerImg,
                    titleText,
                    bodyText,
                    footerText,
                    closeHintText,
                    closeButton,
                    bodyScrollRect);
                noteUI.Configure(noteChannel, overlayChannel, interactRef);

                return SavePrefab(root, NoteReaderPrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static GameObject BuildNarrativeHudPrefab(
            GameObject promptPrefab,
            GameObject subtitlePrefab,
            GameObject noteReaderPrefab,
            DialogueEventChannelSO dialogueChannel,
            StringEventChannelSO subtitleLineChannel,
            BoolEventChannelSO overlayChannel,
            InputActionReference interactRef)
        {
            EnsureFolderExists(UIPrefabsFolder);

            GameObject root = new GameObject(
                "PF_NarrativeHUD",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(UnityEngine.UI.CanvasScaler),
                typeof(UnityEngine.UI.GraphicRaycaster));
            try
            {
                Canvas canvas = root.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 10;
                canvas.vertexColorAlwaysGammaSpace = true;

                UnityEngine.UI.CanvasScaler scaler = root.GetComponent<UnityEngine.UI.CanvasScaler>();
                scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;

                GameObject promptInstance = (GameObject)PrefabUtility.InstantiatePrefab(promptPrefab, root.transform);
                promptInstance.name = "InteractionPromptUI";

                GameObject subtitleInstance = (GameObject)PrefabUtility.InstantiatePrefab(subtitlePrefab, root.transform);
                subtitleInstance.name = "SubtitleUI";

                GameObject noteInstance = (GameObject)PrefabUtility.InstantiatePrefab(noteReaderPrefab, root.transform);
                noteInstance.name = "NoteReaderUI";

                DialogueManager dialogueManager = root.AddComponent<DialogueManager>();
                dialogueManager.Configure(
                    dialogueChannel,
                    overlayChannel,
                    subtitleInstance.GetComponent<SubtitleUI>(),
                    interactRef,
                    subtitleLineChannel);

                return SavePrefab(root, NarrativeHudPrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void WireInteractionSensorOnPlayerPrefab(
            BoolEventChannelSO overlayChannel,
            InteractionPromptEventChannelSO promptChannel)
        {
            if (!File.Exists(PlayerPrefabPath))
                throw new FileNotFoundException($"Player prefab not found at '{PlayerPrefabPath}'. Run TASK-03 builder first.");

            GameObject prefabContents = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                InteractionSensor sensor = prefabContents.GetComponent<InteractionSensor>();
                if (sensor == null)
                    sensor = prefabContents.AddComponent<InteractionSensor>();

                sensor.SetPlayerMover(prefabContents.GetComponent<ThirdPersonMover>());
                sensor.ConfigureChannels(overlayChannel, promptChannel);
                PrefabUtility.SaveAsPrefabAsset(prefabContents, PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabContents);
            }
        }

        private static void WireSandboxTestScene(
            GameObject hudPrefab,
            DialogueSequenceSO fishermanIntro,
            DialogueSequenceSO fishermanRepeat,
            ReadableNoteSO burnedLetterPart1,
            DialogueEventChannelSO dialogueChannel,
            NoteEventChannelSO noteChannel)
        {
            if (!File.Exists(SandboxScenePath))
                return;

            Scene scene = EditorSceneManager.OpenScene(SandboxScenePath, OpenSceneMode.Single);

            EnsureSingleInputSystemEventSystem(scene);

            // Replace any existing Narrative HUD so repeated builder runs stay cleanly synced to PF_NarrativeHUD.
            DialogueManager[] existingManagers = UnityEngine.Object.FindObjectsByType<DialogueManager>(FindObjectsInactive.Include);
            for (int i = 0; i < existingManagers.Length; i++)
                UnityEngine.Object.DestroyImmediate(existingManagers[i].gameObject);

            GameObject hudInstance = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab, scene);
            hudInstance.name = "NarrativeHUD";

            // Ensure test interactables root placed in SW quadrant (clear of all TASK-03 movement & camera tests).
            GameObject testRoot = GameObject.Find("Task04_InteractionTestProps");
            if (testRoot != null)
                UnityEngine.Object.DestroyImmediate(testRoot);

            testRoot = new GameObject("Task04_InteractionTestProps");

            Material matHeroPrimary = LoadArtBibleMaterial("Mat_HeroPrimary.mat", "M_HeroPrimary.mat");
            Material matHeroSecondary = LoadArtBibleMaterial("Mat_HeroSecondary.mat", "M_HeroSecondary.mat");
            Material matTimberDark = LoadArtBibleMaterial("Mat_TimberDark.mat", "M_TimberDark.mat");
            Material matAccentWarm = LoadArtBibleMaterial("Mat_AccentWarm.mat", "M_AccentWarm_Emissive.mat");

            // Test NPC (Fisherman silhouette) placed in SW quadrant, well clear of TASK-03 tests.
            GameObject npcGo = new GameObject("NPC_ShoreFisherman_Test");
            npcGo.transform.SetParent(testRoot.transform, false);
            npcGo.transform.position = new Vector3(-4.2f, 0f, -2.8f);
            npcGo.transform.LookAt(new Vector3(0f, 0f, 0f));

            CapsuleCollider npcCollider = npcGo.AddComponent<CapsuleCollider>();
            npcCollider.center = new Vector3(0f, 0.9f, 0f);
            npcCollider.radius = 0.45f;
            npcCollider.height = 1.8f;

            CreateChildPrimitive("Coat", PrimitiveType.Capsule, npcGo.transform,
                new Vector3(0f, 0.85f, 0f), new Vector3(0.60f, 0.85f, 0.55f), matHeroPrimary);
            CreateChildPrimitive("Head", PrimitiveType.Sphere, npcGo.transform,
                new Vector3(0f, 1.62f, 0f), new Vector3(0.32f, 0.34f, 0.32f), matHeroSecondary);
            CreateChildPrimitive("LanternGlow", PrimitiveType.Sphere, npcGo.transform,
                new Vector3(0.34f, 0.92f, 0.25f), new Vector3(0.16f, 0.18f, 0.16f), matAccentWarm);

            DialogueInteractable npcInteractable = npcGo.AddComponent<DialogueInteractable>();
            npcInteractable.Configure(
                "Поговорить с рыбаком",
                fishermanIntro,
                dialogueChannel,
                fishermanRepeat,
                isOneShot: false);

            // Test Readable Note on a weathered crate at (-3.2, 0, -4.8)
            GameObject noteCrateGo = new GameObject("Note_BurnedLetter_Test");
            noteCrateGo.transform.SetParent(testRoot.transform, false);
            noteCrateGo.transform.position = new Vector3(-3.2f, 0f, -4.8f);

            BoxCollider crateCol = noteCrateGo.AddComponent<BoxCollider>();
            crateCol.center = new Vector3(0f, 0.45f, 0f);
            crateCol.size = new Vector3(0.85f, 0.90f, 0.85f);

            CreateChildPrimitive("Crate", PrimitiveType.Cube, noteCrateGo.transform,
                new Vector3(0f, 0.40f, 0f), new Vector3(0.75f, 0.80f, 0.75f), matTimberDark);

            GameObject letterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(LocalizationTools.LetterPart1PrefabPath);
            if (letterPrefab != null)
            {
                GameObject letterModel = PrefabUtility.InstantiatePrefab(letterPrefab, noteCrateGo.transform) as GameObject;
                if (letterModel != null)
                {
                    letterModel.name = "LetterModel_Part1";
                    letterModel.transform.localPosition = new Vector3(0f, 0.803f, 0f);
                    letterModel.transform.localRotation = Quaternion.Euler(0f, 16f, 0f);
                    letterModel.transform.localScale = new Vector3(1.8f, 1.8f, 1.8f);
                }

                CreateChildPrimitive("WarmMarker", PrimitiveType.Sphere, noteCrateGo.transform,
                    new Vector3(0.24f, 0.84f, 0.18f), new Vector3(0.08f, 0.08f, 0.08f), matAccentWarm);
            }
            else
            {
                CreateChildPrimitive("LetterSheet", PrimitiveType.Cube, noteCrateGo.transform,
                    new Vector3(0f, 0.82f, 0f), new Vector3(0.30f, 0.02f, 0.22f), matHeroSecondary);
                CreateChildPrimitive("WarmMarker", PrimitiveType.Sphere, noteCrateGo.transform,
                    new Vector3(0.14f, 0.86f, 0.08f), new Vector3(0.08f, 0.08f, 0.08f), matAccentWarm);
            }

            ReadableNoteInteractable noteInteractable = noteCrateGo.AddComponent<ReadableNoteInteractable>();
            noteInteractable.Configure(
                "Прочитать обгоревшее письмо",
                burnedLetterPart1,
                noteChannel,
                isOneShot: false);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, SandboxScenePath);
        }

        private static void EnsureSingleInputSystemEventSystem(Scene scene)
        {
            EventSystem[] systems = UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include);
            EventSystem primary = systems.Length > 0 ? systems[0] : null;

            for (int i = 1; i < systems.Length; i++)
                UnityEngine.Object.DestroyImmediate(systems[i].gameObject);

            if (primary == null)
            {
                GameObject esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                SceneManager.MoveGameObjectToScene(esGo, scene);
                return;
            }

            StandaloneInputModule legacy = primary.GetComponent<StandaloneInputModule>();
            if (legacy != null)
                UnityEngine.Object.DestroyImmediate(legacy);

            if (primary.GetComponent<InputSystemUIInputModule>() == null)
                primary.gameObject.AddComponent<InputSystemUIInputModule>();
        }

        private static GameObject CreateChildPrimitive(
            string childName,
            PrimitiveType primitiveType,
            Transform parent,
            Vector3 localPosition,
            Vector3 localScale,
            Material material)
        {
            GameObject go = GameObject.CreatePrimitive(primitiveType);
            go.name = childName;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = localScale;

            Collider col = go.GetComponent<Collider>();
            if (col != null)
                UnityEngine.Object.DestroyImmediate(col);

            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr != null && material != null)
                mr.sharedMaterial = material;

            return go;
        }

        private static TextMeshProUGUI CreateTmpChild(
            string objName,
            Transform parent,
            string initialText,
            float fontSize,
            FontStyles style,
            Color color,
            TextAlignmentOptions alignment,
            TMP_FontAsset fontAsset)
        {
            GameObject go = new GameObject(objName, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);

            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            if (fontAsset != null)
                tmp.font = fontAsset;
            tmp.text = initialText;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.raycastTarget = false;
            return tmp;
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

        private static Material LoadArtBibleMaterial(string primaryFileName, string fallbackFileName)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsFolder}/{primaryFileName}");
            if (mat != null)
                return mat;

            return AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsFolder}/{fallbackFileName}");
        }

        private static TMP_FontAsset LoadDefaultTmpFont()
        {
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(DefaultFontPath);
            return font != null ? font : TMP_Settings.defaultFontAsset;
        }

        private static GameObject SavePrefab(GameObject root, string prefabPath)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            if (prefab == null)
                throw new InvalidOperationException($"Failed to save prefab at '{prefabPath}'.");
            return prefab;
        }

        private static T EnsureAsset<T>(string assetPath) where T : ScriptableObject
        {
            EnsureFolderExists(Path.GetDirectoryName(assetPath));
            T existing = AssetDatabase.LoadAssetAtPath<T>(assetPath);
            if (existing != null)
                return existing;

            T created = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(created, assetPath);
            return created;
        }

        private static InputActionReference FindInputActionRef(string assetPath, string actionName)
        {
            UnityEngine.Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            foreach (UnityEngine.Object obj in subAssets)
            {
                if (obj is InputActionReference actionRef && actionRef.name == actionName)
                    return actionRef;
            }

            throw new InvalidOperationException(
                $"InputActionReference '{actionName}' not found inside '{assetPath}'.");
        }

        private static void EnsureFolderExists(string assetFolderPath)
        {
            if (string.IsNullOrEmpty(assetFolderPath))
                return;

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
