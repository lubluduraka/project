using System;
using System.IO;
using MistAndEcho.Core;
using MistAndEcho.Localization;
using MistAndEcho.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace MistAndEcho.Editor
{
    /// <summary>
    /// TASK-14 prefab & localization builder (without opening or modifying scenes or Build Settings):
    /// - Populates RU/EN keys for DemoCompleteUI in LocalizationStrings.asset
    /// - Builds Assets/_Game/Prefabs/UI/PF_DemoCompleteUI.prefab
    /// - Wires PF_DemoCompleteUI & OnUIOverlayToggled onto PF_ZoneTransitionTrigger.prefab
    /// </summary>
    public static class ShoreRespawnAndExitBuilder
    {
        public const string DemoCompletePrefabPath = "Assets/_Game/Prefabs/UI/PF_DemoCompleteUI.prefab";
        public const string ZoneTransitionPrefabPath = "Assets/_Game/Prefabs/Puzzles/PF_ZoneTransitionTrigger.prefab";
        public const string OverlayEventPath = "Assets/_Game/ScriptableObjects/Events/OnUIOverlayToggled.asset";
        public const string DefaultFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        [MenuItem("Tools/Mist & Echo/TASK-14/Build Demo Complete UI & Wire Transition Prefab")]
        public static void BuildFromMenu()
        {
            RunBuild(exitOnComplete: false);
        }

        public static void BuildBatch()
        {
            RunBuild(exitOnComplete: true);
        }

        private static void RunBuild(bool exitOnComplete)
        {
            try
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                BoolEventChannelSO overlay = AssetDatabase.LoadAssetAtPath<BoolEventChannelSO>(OverlayEventPath);
                if (overlay == null)
                    throw new FileNotFoundException($"Missing overlay event channel at '{OverlayEventPath}'.");

                TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(DefaultFontPath);

                LocalizedStringTableSO stringTable = AssetDatabase.LoadAssetAtPath<LocalizedStringTableSO>(LocalizationTools.StringTablePath);
                if (stringTable == null)
                    throw new FileNotFoundException($"Missing LocalizationStrings.asset at '{LocalizationTools.StringTablePath}'.");

                PopulateDemoCompleteLocalization(stringTable);
                EditorUtility.SetDirty(stringTable);

                DemoCompleteUI demoPrefab = BuildDemoCompletePrefab(font, overlay);
                WireZoneTransitionPrefab(overlay, demoPrefab);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                Debug.Log("[ShoreRespawnAndExitBuilder] Built PF_DemoCompleteUI, localization strings, and wired PF_ZoneTransitionTrigger.");

                if (exitOnComplete)
                    EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ShoreRespawnAndExitBuilder] Build failed:\n{ex}");
                if (exitOnComplete)
                    EditorApplication.Exit(1);
            }
        }

        public static void PopulateDemoCompleteLocalization(LocalizedStringTableSO table)
        {
            if (table == null)
                return;

            table.SetEntry(DemoCompleteUI.TitleKey, "ru", "Берег позади");
            table.SetEntry(DemoCompleteUI.TitleKey, "en", "Beyond the Shore");

            table.SetEntry(DemoCompleteUI.SubtitleKey, "ru", "Конец демо · Зона 1");
            table.SetEntry(DemoCompleteUI.SubtitleKey, "en", "End of Demo · Zone 1");

            table.SetEntry(DemoCompleteUI.BodyKey, "ru",
                "Ворота открыты, но дорога в посёлок ещё скрыта в тумане.\nВы можете начать прогулку по берегу заново.");
            table.SetEntry(DemoCompleteUI.BodyKey, "en",
                "The gate stands open, yet the road to the village is still veiled in mist.\nYou can restart your walk along the shore.");

            table.SetEntry(DemoCompleteUI.RestartKey, "ru", "Начать заново");
            table.SetEntry(DemoCompleteUI.RestartKey, "en", "Restart Demo");

            table.SetEntry(DemoCompleteUI.HintKey, "ru", "[ Enter ] Начать заново");
            table.SetEntry(DemoCompleteUI.HintKey, "en", "[ Enter ] Restart Demo");
        }

        private static DemoCompleteUI BuildDemoCompletePrefab(TMP_FontAsset font, BoolEventChannelSO overlay)
        {
            EnsureFolderExists("Assets/_Game/Prefabs/UI");

            GameObject root = new GameObject("PF_DemoCompleteUI",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
            try
            {
                Canvas canvas = root.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 550;

                CanvasScaler scaler = root.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;

                CanvasGroup canvasGroup = root.GetComponent<CanvasGroup>();
                canvasGroup.alpha = 0f;
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;

                // Backdrop dimmer + centered framed card
                GameObject panelRoot = new GameObject("Panel", typeof(RectTransform), typeof(Image));
                panelRoot.transform.SetParent(root.transform, false);
                RectTransform panelRt = panelRoot.GetComponent<RectTransform>();
                panelRt.anchorMin = Vector2.zero;
                panelRt.anchorMax = Vector2.one;
                panelRt.sizeDelta = Vector2.zero;
                Image backdrop = panelRoot.GetComponent<Image>();
                backdrop.color = new Color(Palette.ShadowCool.r, Palette.ShadowCool.g, Palette.ShadowCool.b, 0.88f);

                GameObject card = new GameObject("Card", typeof(RectTransform), typeof(Image), typeof(Outline));
                card.transform.SetParent(panelRoot.transform, false);
                RectTransform cardRt = card.GetComponent<RectTransform>();
                cardRt.anchorMin = new Vector2(0.5f, 0.5f);
                cardRt.anchorMax = new Vector2(0.5f, 0.5f);
                cardRt.sizeDelta = new Vector2(720f, 380f);
                card.GetComponent<Image>().color = new Color(0.08f, 0.10f, 0.12f, 0.96f);
                Outline cardOutline = card.GetComponent<Outline>();
                cardOutline.effectColor = new Color(Palette.AccentWarm.r, Palette.AccentWarm.g, Palette.AccentWarm.b, 0.55f);
                cardOutline.effectDistance = new Vector2(2f, -2f);

                TMP_Text subtitle = CreateLocalizedLabel(
                    card.transform, "SubtitleText", font, 18f, FontStyles.UpperCase,
                    Palette.AccentWarm, TextAlignmentOptions.Center,
                    new Vector2(0f, 130f), new Vector2(640f, 32f),
                    DemoCompleteUI.SubtitleKey, "Конец демо · Зона 1");

                TMP_Text title = CreateLocalizedLabel(
                    card.transform, "TitleText", font, 40f, FontStyles.Bold,
                    Palette.FogMist, TextAlignmentOptions.Center,
                    new Vector2(0f, 82f), new Vector2(640f, 54f),
                    DemoCompleteUI.TitleKey, "Берег позади");

                TMP_Text body = CreateLocalizedLabel(
                    card.transform, "BodyText", font, 21f, FontStyles.Normal,
                    new Color(Palette.FogMist.r, Palette.FogMist.g, Palette.FogMist.b, 0.88f),
                    TextAlignmentOptions.Center,
                    new Vector2(0f, -2f), new Vector2(620f, 100f),
                    DemoCompleteUI.BodyKey,
                    "Ворота открыты, но дорога в посёлок ещё скрыта в тумане.\nВы можете начать прогулку по берегу заново.");

                GameObject btnGo = new GameObject("RestartButton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
                btnGo.transform.SetParent(card.transform, false);
                RectTransform btnRt = btnGo.GetComponent<RectTransform>();
                btnRt.anchorMin = new Vector2(0.5f, 0.5f);
                btnRt.anchorMax = new Vector2(0.5f, 0.5f);
                btnRt.anchoredPosition = new Vector2(0f, -96f);
                btnRt.sizeDelta = new Vector2(300f, 52f);

                Image btnImg = btnGo.GetComponent<Image>();
                btnImg.color = new Color(0.16f, 0.19f, 0.22f, 1f);
                Outline btnOutline = btnGo.GetComponent<Outline>();
                btnOutline.effectColor = new Color(Palette.AccentWarm.r, Palette.AccentWarm.g, Palette.AccentWarm.b, 0.75f);
                btnOutline.effectDistance = new Vector2(1.5f, -1.5f);

                Button restartBtn = btnGo.GetComponent<Button>();
                ColorBlock colors = restartBtn.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = Palette.AccentWarm;
                colors.selectedColor = Palette.AccentWarm;
                colors.pressedColor = Palette.TimberDark;
                restartBtn.colors = colors;

                TMP_Text btnLabel = CreateLocalizedLabel(
                    btnGo.transform, "Label", font, 22f, FontStyles.Bold,
                    Palette.FogMist, TextAlignmentOptions.Center,
                    Vector2.zero, new Vector2(280f, 44f),
                    DemoCompleteUI.RestartKey, "Начать заново");

                TMP_Text hint = CreateLocalizedLabel(
                    card.transform, "HintText", font, 16f, FontStyles.Normal,
                    new Color(Palette.FogMist.r, Palette.FogMist.g, Palette.FogMist.b, 0.65f),
                    TextAlignmentOptions.Center,
                    new Vector2(0f, -148f), new Vector2(600f, 28f),
                    DemoCompleteUI.HintKey, "[ Enter ] Начать заново");

                panelRoot.SetActive(false);

                DemoCompleteUI controller = root.AddComponent<DemoCompleteUI>();
                controller.Configure(canvasGroup, panelRoot, title, subtitle, body, hint, restartBtn, btnLabel, overlay);

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, DemoCompletePrefabPath);
                if (saved == null)
                    throw new InvalidOperationException($"Failed to save prefab at '{DemoCompletePrefabPath}'.");

                return saved.GetComponent<DemoCompleteUI>();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void WireZoneTransitionPrefab(BoolEventChannelSO overlay, DemoCompleteUI demoPrefab)
        {
            if (!File.Exists(ZoneTransitionPrefabPath))
                throw new FileNotFoundException($"Missing prefab at '{ZoneTransitionPrefabPath}'.");

            using var edit = new PrefabUtility.EditPrefabContentsScope(ZoneTransitionPrefabPath);
            GameObject root = edit.prefabContentsRoot;

            BoxCollider col = root.GetComponent<BoxCollider>();
            if (col == null)
                col = root.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.enabled = false;

            ZoneTransitionTrigger trigger = root.GetComponent<ZoneTransitionTrigger>();
            if (trigger == null)
                trigger = root.AddComponent<ZoneTransitionTrigger>();

            var so = new SerializedObject(trigger);
            so.FindProperty("startLocked").boolValue = true;
            so.FindProperty("overlayChannel").objectReferenceValue = overlay;
            so.FindProperty("demoCompletePrefab").objectReferenceValue = demoPrefab;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static TMP_Text CreateLocalizedLabel(
            Transform parent,
            string objName,
            TMP_FontAsset font,
            float size,
            FontStyles style,
            Color color,
            TextAlignmentOptions alignment,
            Vector2 anchoredPos,
            Vector2 rectSize,
            string key,
            string fallback)
        {
            GameObject go = new GameObject(objName, typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LocalizedTMPText));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = rectSize;

            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            if (font != null)
                tmp.font = font;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.text = fallback;

            LocalizedTMPText localized = go.GetComponent<LocalizedTMPText>();
            localized.SetKey(key, fallback);

            return tmp;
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
