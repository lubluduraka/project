using System;
using System.Collections.Generic;
using System.IO;
using MistAndEcho.Core;
using MistAndEcho.Evidence;
using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using MistAndEcho.Rendering;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace MistAndEcho.Editor
{
    /// <summary>
    /// TASK-36 upgrade builder & visual review tool:
    /// - Generates double-sided vintage evidence textures (front + handwritten reverse clues 4, 17, 4 / 17, 07)
    /// - Builds thin double-sided 3D card meshes, URP/Lit materials, and inspect prefabs in Prefabs/UI/InspectItems/
    /// - Wires all 12 EvidenceItemSO assets with 3D inspect prefabs, initial angles, and spoiler-free descriptions
    /// - Upgrades PF_EvidenceViewerUI.prefab in place (preserving root & EvidenceViewerUI fileIDs)
    /// - Captures 1920x1080 offscreen visual review PNGs into Temp/UIReview/Task36/
    /// </summary>
    public static class InventoryInspectUpgradeTool
    {
        public const string EvidenceTexFolder = "Assets/_Game/Art/Textures/Evidence";
        public const string ArtUIFolder = "Assets/_Game/Art/UI";
        public const string InspectRootFolder = "Assets/_Game/Prefabs/UI/InspectItems";
        public const string InspectMeshFolder = InspectRootFolder + "/Meshes";
        public const string InspectMatFolder = InspectRootFolder + "/Materials";
        public const string EvidenceSOFolder = "Assets/_Game/ScriptableObjects/Evidence";
        public const string QuestSOFolder = "Assets/_Game/ScriptableObjects/Quests";
        public const string PropsPrefabsFolder = "Assets/_Game/Prefabs/Props";
        public const string EvidenceViewerPrefabPath = "Assets/_Game/Prefabs/UI/PF_EvidenceViewerUI.prefab";
        public const string NarrativeHudPrefabPath = "Assets/_Game/Prefabs/UI/PF_NarrativeHUD.prefab";
        public const string SandboxScenePath = "Assets/_Game/Scenes/Sandbox_Test.unity";
        public const string DefaultFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        public const string InspectVignettePath = ArtUIFolder + "/T_UI_InspectVignette.png";
        public const string PhotoFullFrontPath = EvidenceTexFolder + "/T_Photo_Ashwick_Full_Front.png";
        public const string PhotoFullBackPath = EvidenceTexFolder + "/T_Photo_Ashwick_Full_Back.png";
        public const string PhotoLeftFrontPath = EvidenceTexFolder + "/T_Photo_Ashwick_A_Front.png";
        public const string PhotoLeftBackPath = EvidenceTexFolder + "/T_Photo_Ashwick_A_Back.png";
        public const string PhotoRightFrontPath = EvidenceTexFolder + "/T_Photo_Ashwick_B_Front.png";
        public const string PhotoRightBackPath = EvidenceTexFolder + "/T_Photo_Ashwick_B_Back.png";
        public const string PhotoLampFrontPath = EvidenceTexFolder + "/T_Photo_Lamp_Front.png";
        public const string PhotoLampBackPath = EvidenceTexFolder + "/T_Photo_Lamp_Back.png";
        public const string FarewellFrontRuPath = EvidenceTexFolder + "/Localized/ru/T_Farewell_Front_ru.png";
        public const string FarewellFrontEnPath = EvidenceTexFolder + "/Localized/en/T_Farewell_Front_en.png";
        public const string FarewellBackPath = EvidenceTexFolder + "/T_Farewell_Back.png";
        public const string BurnedLetterBackPath = EvidenceTexFolder + "/T_BurnedLetter_Back.png";

        [MenuItem("Tools/Mist & Echo/UI/Apply Inventory & 3D Inspect Upgrade (TASK-36)")]
        public static void ApplyUpgradeFromMenu() => ApplyInternal(captureReview: false, exitOnComplete: false);

        [MenuItem("Tools/Mist & Echo/UI/Apply Inventory & 3D Inspect Upgrade + Capture Review")]
        public static void ApplyAndCaptureFromMenu() => ApplyInternal(captureReview: true, exitOnComplete: false);

        public static void ApplyUpgradeBatchMode() => ApplyInternal(captureReview: false, exitOnComplete: true);

        public static void ApplyAndCaptureBatchMode() => ApplyInternal(captureReview: true, exitOnComplete: true);

        private static void ApplyInternal(bool captureReview, bool exitOnComplete)
        {
            try
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                EnsureUiSpritesExist();
                GenerateAllEvidenceTextures();
                UpdateLocalizationTables();
                BuildInspectMeshesAndPrefabs();
                BuildMetalProps();
                WireAllEvidenceItems();
                UpgradeEvidenceViewerPrefabInPlace();

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                Debug.Log("[InventoryInspectUpgradeTool] Successfully applied TASK-36 inventory UI & 3D inspect upgrade.");

                if (captureReview)
                    CaptureReviewStates();

                if (exitOnComplete)
                    EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[InventoryInspectUpgradeTool] Upgrade failed:\n{ex}");
                if (exitOnComplete)
                    EditorApplication.Exit(1);
            }
        }

        private static void EnsureUiSpritesExist()
        {
            EnsureFolderExists(ArtUIFolder);
            if (!File.Exists(Path.GetFullPath(DialogueUIRedesignTool.PanelSpritePath)))
                DialogueUIRedesignTool.ApplyRedesignFromMenu();

            // Soft vignette for the recessed 3D inspection bay
            Texture2D vignette = new Texture2D(256, 256, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[256 * 256];
            for (int y = 0; y < 256; y++)
            {
                for (int x = 0; x < 256; x++)
                {
                    float nx = (x + 0.5f) / 128f - 1f;
                    float ny = (y + 0.5f) / 128f - 1f;
                    float r = Mathf.Clamp01(Mathf.Sqrt(nx * nx + ny * ny) / 1.25f);
                    // Slight warm-teal studio center glow fading into dark vignette corners
                    float centerGlow = Mathf.Pow(1f - r, 1.8f) * 0.065f;
                    float cornerDark = Mathf.Pow(r, 2.5f) * 0.55f;
                    if (cornerDark >= centerGlow)
                    {
                        byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(cornerDark - centerGlow) * 255f);
                        pixels[y * 256 + x] = new Color32(10, 12, 16, a);
                    }
                    else
                    {
                        byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(centerGlow - cornerDark) * 255f);
                        pixels[y * 256 + x] = new Color32(120, 183, 178, a);
                    }
                }
            }
            vignette.SetPixels32(pixels);
            vignette.Apply();
            SaveSpritePng(InspectVignettePath, vignette, Vector4.zero, FilterMode.Bilinear);
        }

        private static void GenerateAllEvidenceTextures()
        {
            EnsureFolderExists(EvidenceTexFolder);
            EnsureFolderExists(EvidenceTexFolder + "/Localized/ru");
            EnsureFolderExists(EvidenceTexFolder + "/Localized/en");

            // 1. Ashwick Photo Front (full 640x480, then torn halves 360x480)
            Texture2D fullFront = PaintAshwickPhotoFront(640, 480);
            SaveSpritePng(PhotoFullFrontPath, CloneTexture(fullFront), Vector4.zero, FilterMode.Bilinear);

            Texture2D leftFront = CropPhotoHalf(fullFront, isLeftHalf: true, 360, 480);
            SaveSpritePng(PhotoLeftFrontPath, leftFront, Vector4.zero, FilterMode.Bilinear);

            Texture2D rightFront = CropPhotoHalf(fullFront, isLeftHalf: false, 360, 480);
            SaveSpritePng(PhotoRightFrontPath, rightFront, Vector4.zero, FilterMode.Bilinear);
            UnityEngine.Object.DestroyImmediate(fullFront);

            // 2. Ashwick Photo Backs (4, 17, 4 / 17 handwritten in dark ink on aged photo paper)
            Texture2D leftBack = PaintPhotoBackWithText(360, 480, "4", isLeftHalf: true, isHalf: true);
            SaveSpritePng(PhotoLeftBackPath, leftBack, Vector4.zero, FilterMode.Bilinear);

            Texture2D rightBack = PaintPhotoBackWithText(360, 480, "17", isLeftHalf: false, isHalf: true);
            SaveSpritePng(PhotoRightBackPath, rightBack, Vector4.zero, FilterMode.Bilinear);

            Texture2D fullBack = PaintPhotoBackWithText(640, 480, "4 / 17", isLeftHalf: false, isHalf: false);
            SaveSpritePng(PhotoFullBackPath, fullBack, Vector4.zero, FilterMode.Bilinear);

            // 3. Shattered Lamp Photo (front & back)
            SaveSpritePng(PhotoLampFrontPath, PaintLampPhotoFront(640, 480), Vector4.zero, FilterMode.Bilinear);
            SaveSpritePng(PhotoLampBackPath, PaintAgedPaperBase(640, 480, 91, addFoldCrease: false, sootCorners: true), Vector4.zero, FilterMode.Bilinear);

            // 4. Farewell Note (RU & EN fronts with prominent 07 stamp + aged back)
            SaveSpritePng(FarewellFrontRuPath, PaintFarewellNoteFront(480, 640, isEnglish: false), Vector4.zero, FilterMode.Bilinear);
            SaveSpritePng(FarewellFrontEnPath, PaintFarewellNoteFront(480, 640, isEnglish: true), Vector4.zero, FilterMode.Bilinear);
            SaveSpritePng(FarewellBackPath, PaintAgedPaperBase(480, 640, 47, addFoldCrease: true, sootCorners: false), Vector4.zero, FilterMode.Bilinear);

            // 5. Charred back for Combined Burned Letter
            SaveSpritePng(BurnedLetterBackPath, PaintAgedPaperBase(512, 640, 123, addFoldCrease: true, sootCorners: true), Vector4.zero, FilterMode.Bilinear);

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        private static void UpdateLocalizationTables()
        {
            LocalizedStringTableSO stringTable = AssetDatabase.LoadAssetAtPath<LocalizedStringTableSO>(LocalizationTools.StringTablePath);
            if (stringTable == null)
                throw new FileNotFoundException(LocalizationTools.StringTablePath);

            LocalizationTools.PopulateEvidence(stringTable);
            EditorUtility.SetDirty(stringTable);

            LocalizedTextureTableSO textureTable = AssetDatabase.LoadAssetAtPath<LocalizedTextureTableSO>(LocalizationTools.TextureTablePath);
            if (textureTable == null)
                throw new FileNotFoundException(LocalizationTools.TextureTablePath);

            Texture2D farewellRu = AssetDatabase.LoadAssetAtPath<Texture2D>(FarewellFrontRuPath);
            Texture2D farewellEn = AssetDatabase.LoadAssetAtPath<Texture2D>(FarewellFrontEnPath);
            if (farewellRu != null)
                textureTable.SetEntry("tex.farewell.front", "ru", farewellRu);
            if (farewellEn != null)
                textureTable.SetEntry("tex.farewell.front", "en", farewellEn);
            EditorUtility.SetDirty(textureTable);

            LocalizationService.RegisterTables(stringTable, textureTable);
        }

        private static void BuildInspectMeshesAndPrefabs()
        {
            EnsureFolderExists(InspectRootFolder);
            EnsureFolderExists(InspectMeshFolder);
            EnsureFolderExists(InspectMatFolder);

            Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material rimMat = LoadOrCreateMaterial(InspectMatFolder + "/M_InspectPaperRim.mat", litShader, null, Palette.TimberDark);

            Mesh fullPhotoMesh = SaveMeshAsset(InspectMeshFolder + "/M_InspectCard_PhotoFull.asset",
                BuildDoubleSidedCardMesh(0.17f, 0.1275f, 0.00085f, tornMode: 0));
            Mesh leftPhotoMesh = SaveMeshAsset(InspectMeshFolder + "/M_InspectCard_PhotoLeft.asset",
                BuildDoubleSidedCardMesh(0.095f, 0.1275f, 0.00085f, tornMode: -1));
            Mesh rightPhotoMesh = SaveMeshAsset(InspectMeshFolder + "/M_InspectCard_PhotoRight.asset",
                BuildDoubleSidedCardMesh(0.095f, 0.1275f, 0.00085f, tornMode: 1));
            Mesh notePortraitMesh = SaveMeshAsset(InspectMeshFolder + "/M_InspectCard_NotePortrait.asset",
                BuildDoubleSidedCardMesh(0.1328f, 0.166f, 0.00065f, tornMode: 0));

            // Photo Ashwick A (Left)
            CreateInspectCardPrefab(
                InspectRootFolder + "/PF_Inspect_Photo_Ashwick_A.prefab",
                leftPhotoMesh,
                CreateTexturedPaperMaterial(InspectMatFolder + "/M_Photo_Ashwick_A_Front.mat", litShader, PhotoLeftFrontPath),
                CreateTexturedPaperMaterial(InspectMatFolder + "/M_Photo_Ashwick_A_Back.mat", litShader, PhotoLeftBackPath),
                rimMat);

            // Photo Ashwick B (Right)
            CreateInspectCardPrefab(
                InspectRootFolder + "/PF_Inspect_Photo_Ashwick_B.prefab",
                rightPhotoMesh,
                CreateTexturedPaperMaterial(InspectMatFolder + "/M_Photo_Ashwick_B_Front.mat", litShader, PhotoRightFrontPath),
                CreateTexturedPaperMaterial(InspectMatFolder + "/M_Photo_Ashwick_B_Back.mat", litShader, PhotoRightBackPath),
                rimMat);

            // Photo Ashwick Full
            CreateInspectCardPrefab(
                InspectRootFolder + "/PF_Inspect_Photo_Ashwick_Full.prefab",
                fullPhotoMesh,
                CreateTexturedPaperMaterial(InspectMatFolder + "/M_Photo_Ashwick_Full_Front.mat", litShader, PhotoFullFrontPath),
                CreateTexturedPaperMaterial(InspectMatFolder + "/M_Photo_Ashwick_Full_Back.mat", litShader, PhotoFullBackPath),
                rimMat);

            // Photo Lamp
            CreateInspectCardPrefab(
                InspectRootFolder + "/PF_Inspect_Photo_Lamp.prefab",
                fullPhotoMesh,
                CreateTexturedPaperMaterial(InspectMatFolder + "/M_Photo_Lamp_Front.mat", litShader, PhotoLampFrontPath),
                CreateTexturedPaperMaterial(InspectMatFolder + "/M_Photo_Lamp_Back.mat", litShader, PhotoLampBackPath),
                rimMat);

            // Farewell Note (localized front via LocalizedRendererTexture)
            Material farewellFrontMat = CreateTexturedPaperMaterial(InspectMatFolder + "/M_Farewell_Front.mat", litShader, FarewellFrontRuPath);
            Material farewellBackMat = CreateTexturedPaperMaterial(InspectMatFolder + "/M_Farewell_Back.mat", litShader, FarewellBackPath);
            GameObject farewellPrefab = CreateInspectCardPrefab(
                InspectRootFolder + "/PF_Inspect_Farewell.prefab",
                notePortraitMesh,
                farewellFrontMat,
                farewellBackMat,
                rimMat);
            WireLocalizedFrontTexture(farewellPrefab, "tex.farewell.front", FarewellFrontRuPath);

            // Burned Letter Combined (localized front via LocalizedRendererTexture)
            string letterRuPath = EvidenceTexFolder + "/Localized/ru/T_BurnedLetter_Full_ru.png";
            Material letterFrontMat = CreateTexturedPaperMaterial(InspectMatFolder + "/M_Letter_Combined_Front.mat", litShader, letterRuPath);
            Material letterBackMat = CreateTexturedPaperMaterial(InspectMatFolder + "/M_Letter_Combined_Back.mat", litShader, BurnedLetterBackPath);
            GameObject letterPrefab = CreateInspectCardPrefab(
                InspectRootFolder + "/PF_Inspect_BurnedLetter_Combined.prefab",
                notePortraitMesh,
                letterFrontMat,
                letterBackMat,
                rimMat);
            WireLocalizedFrontTexture(letterPrefab, "tex.burned_letter.full", letterRuPath);
        }

        // Keep the pickup prefabs intact. Only the inspection copies get the small metalwork.
        private static void BuildMetalProps()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            Material Finish(string name, Color tint, float metallic)
            {
                var mat = LoadOrCreateMaterial(InspectMatFolder + "/M_Inspect_" + name + ".mat", shader, null, tint);
                mat.SetFloat("_Smoothness", 0.2f);
                mat.SetFloat("_Metallic", metallic);
                return mat;
            }

            var pewter = Finish("Pewter", Color.Lerp(Palette.OvercastSky, Palette.FogMist, 0.45f), 0.32f);
            var iron = Finish("Iron", Color.Lerp(Palette.ShadowCool, Palette.FogMist, 0.36f), 0.24f);
            var bronze = Finish("Bronze", Color.Lerp(Palette.TimberDark, Palette.AccentWarm, 0.47f), 0.3f);
            var brass = Finish("Brass", Color.Lerp(Palette.AccentWarm, Palette.HeroSecondary, 0.24f), 0.2f);
            var verdigris = Finish("Verdigris", Color.Lerp(Palette.GroundMuted, Palette.AccentMemory, 0.66f), 0.15f);

            // Build one combined detail mesh per shape. Dimensions below are in millimetres.
            var parts = new List<CombineInstance>();
            var cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            var cylinder = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
            void Add(Mesh mesh, Vector3 position, Vector3 size, float roll = 0f)
            {
                parts.Add(new CombineInstance
                {
                    mesh = mesh,
                    transform = Matrix4x4.TRS(position * 0.001f, Quaternion.Euler(0f, 0f, roll), size * 0.001f)
                });
            }

            Mesh Bake(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.CombineMeshes(parts.ToArray());
                parts.Clear();
                return SaveMeshAsset(InspectMeshFolder + "/" + name + ".asset", mesh);
            }

            void Stroke(float x, float y, float width, float height, float angle = 0f) =>
                Add(cube, new Vector3(x, y, -7.48f), new Vector3(width, height, 0.32f), angle);

            // A little lighthouse inlay on the flat centre facet of the case.
            Stroke(0, 35, 14, 0.65f);
            Stroke(0, 6, 14, 0.65f);
            Stroke(0, 27, 2.8f, 2.8f, 45f);
            Stroke(-4.7f, 27, 4, 0.6f, 12f);
            Stroke(4.7f, 27, 4, 0.6f, -12f);
            Stroke(0, 24.2f, 6.5f, 0.9f);
            Stroke(-2.1f, 19.2f, 0.95f, 10, -8f);
            Stroke(2.1f, 19.2f, 0.95f, 10, 8f);
            Stroke(0, 14, 11, 0.9f);
            Stroke(0, 11.6f, 7.5f, 0.6f);
            Stroke(0, 9.6f, 3.5f, 0.5f);
            var inlay = Bake("M_LighthouseInlay");

            foreach (float y in new[] { 26f, 62f, 64f })
                Add(cylinder, new Vector3(0, y, -3.5f), new Vector3(8.5f, 0.55f, 8.5f));
            Add(cylinder, new Vector3(0, 70.5f, -3.5f), new Vector3(10, 0.85f, 10));
            var collars = Bake("M_KeyCollars");

            Make("ColdLighter", "ColdLighter", pewter, brass, inlay);
            Make("Key_ShoreGate", "RustyKey", bronze, brass, collars);
            Make("Key_Attic", "RustyKey_Attic", iron, pewter, collars);
            Make("Key_TowerPath", "RustyKey", pewter, verdigris, collars);

            void Make(string id, string source, Material body, Material accent, Mesh detail)
            {
                var root = new GameObject("PF_Inspect_" + id);
                try
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PropsPrefabsFolder + "/PF_" + source + ".prefab");
                    var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
                    foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>())
                    {
                        var mats = renderer.sharedMaterials;
                        for (int i = 0; i < mats.Length; i++)
                        {
                            mats[i] = mats[i].name switch
                            {
                                "M_GroundMuted" => body,
                                "M_TimberDark" => renderer.name == "Case" ? iron : body,
                                "M_FoliageDry" => brass,
                                "M_ShadowCool" when detail == collars => iron,
                                _ => mats[i]
                            };
                        }
                        renderer.sharedMaterials = mats;
                        PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                    }
                    root.AddComponent<MeshFilter>().sharedMesh = detail;
                    root.AddComponent<MeshRenderer>().sharedMaterial = accent;
                    PrefabUtility.SaveAsPrefabAsset(root, InspectRootFolder + "/" + root.name + ".prefab");
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(root);
                }
            }
        }

        private static void WireAllEvidenceItems()
        {
            LocalizedStringTableSO stringTable = AssetDatabase.LoadAssetAtPath<LocalizedStringTableSO>(LocalizationTools.StringTablePath);

            // Determine upright orientation of the existing SM_BurnedLetter_Part1/2 Blender meshes
            Vector3 letterHalfEuler = ResolveFlatSheetInitialEuler(PropsPrefabsFolder + "/PF_BurnedLetter_Part1.prefab");

            void ConfigureSO(
                string assetPath,
                string inspectPrefabPath,
                string frontSpritePath,
                string backSpritePath,
                Vector3 initialEuler,
                float defaultDistance,
                float scale,
                bool canFlip,
                string frontTexKey = null)
            {
                EvidenceItemSO item = AssetDatabase.LoadAssetAtPath<EvidenceItemSO>(assetPath);
                if (item == null)
                    throw new FileNotFoundException(assetPath);

                if (stringTable != null && !string.IsNullOrWhiteSpace(item.descriptionKey) &&
                    stringTable.TryGet(item.descriptionKey, "ru", out string ruDesc))
                    item.description = ruDesc;
                if (stringTable != null && !string.IsNullOrWhiteSpace(item.titleKey) &&
                    stringTable.TryGet(item.titleKey, "ru", out string ruTitle))
                    item.title = ruTitle;

                if (!string.IsNullOrEmpty(inspectPrefabPath))
                    item.inspectPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(inspectPrefabPath);

                if (!string.IsNullOrEmpty(frontSpritePath))
                {
                    Sprite spr = AssetDatabase.LoadAssetAtPath<Sprite>(frontSpritePath);
                    if (spr != null)
                    {
                        item.inspectSprite = spr;
                        item.iconSprite = spr;
                    }
                }

                if (!string.IsNullOrEmpty(backSpritePath))
                    item.backInspectSprite = AssetDatabase.LoadAssetAtPath<Sprite>(backSpritePath);

                if (!string.IsNullOrEmpty(frontTexKey))
                    item.inspectTextureKey = frontTexKey;

                item.inspectInitialEuler = initialEuler;
                item.inspectDefaultDistance = defaultDistance;
                item.inspectScale = scale;
                item.canFlip = canFlip;
                EditorUtility.SetDirty(item);
            }

            ConfigureSO(
                EvidenceSOFolder + "/EV_ColdLighter.asset",
                InspectRootFolder + "/PF_Inspect_ColdLighter.prefab",
                null, null,
                new Vector3(9f, -17f, -4f), 0.66f, 0.92f, true);

            ConfigureSO(
                EvidenceSOFolder + "/EV_BurnedLetter_Part1.asset",
                PropsPrefabsFolder + "/PF_BurnedLetter_Part1.prefab",
                null, BurnedLetterBackPath,
                letterHalfEuler, 0.64f, 1.0f, true);

            ConfigureSO(
                EvidenceSOFolder + "/EV_BurnedLetter_Part2.asset",
                PropsPrefabsFolder + "/PF_BurnedLetter_Part2.prefab",
                null, BurnedLetterBackPath,
                letterHalfEuler, 0.64f, 1.0f, true);

            ConfigureSO(
                EvidenceSOFolder + "/EV_BurnedLetter_Combined.asset",
                InspectRootFolder + "/PF_Inspect_BurnedLetter_Combined.prefab",
                null, BurnedLetterBackPath,
                Vector3.zero, 0.64f, 1.0f, true);

            ConfigureSO(
                EvidenceSOFolder + "/EV_Photo_Ashwick_A.asset",
                InspectRootFolder + "/PF_Inspect_Photo_Ashwick_A.prefab",
                PhotoLeftFrontPath, PhotoLeftBackPath,
                new Vector3(1f, -3f, 0f), 0.64f, 1.0f, true);

            ConfigureSO(
                EvidenceSOFolder + "/EV_Photo_Ashwick_B.asset",
                InspectRootFolder + "/PF_Inspect_Photo_Ashwick_B.prefab",
                PhotoRightFrontPath, PhotoRightBackPath,
                new Vector3(1f, -3f, 0f), 0.64f, 1.0f, true);

            ConfigureSO(
                EvidenceSOFolder + "/EV_Photo_Ashwick_Full.asset",
                InspectRootFolder + "/PF_Inspect_Photo_Ashwick_Full.prefab",
                PhotoFullFrontPath, PhotoFullBackPath,
                Vector3.zero, 0.64f, 1.0f, true);

            ConfigureSO(
                EvidenceSOFolder + "/EV_Key_ShoreGate.asset",
                InspectRootFolder + "/PF_Inspect_Key_ShoreGate.prefab",
                null, null,
                new Vector3(16f, -24f, 22f), 0.64f, 0.95f, true);

            ConfigureSO(
                EvidenceSOFolder + "/EV_Key_Attic.asset",
                InspectRootFolder + "/PF_Inspect_Key_Attic.prefab",
                null, null,
                new Vector3(16f, -24f, 22f), 0.64f, 0.95f, true);

            ConfigureSO(
                EvidenceSOFolder + "/EV_Key_TowerPath.asset",
                InspectRootFolder + "/PF_Inspect_Key_TowerPath.prefab",
                null, null,
                new Vector3(16f, -24f, 22f), 0.64f, 0.95f, true);

            ConfigureSO(
                QuestSOFolder + "/EV_Farewell.asset",
                InspectRootFolder + "/PF_Inspect_Farewell.prefab",
                FarewellFrontRuPath, FarewellBackPath,
                Vector3.zero, 0.64f, 1.0f, true,
                frontTexKey: "tex.farewell.front");

            ConfigureSO(
                QuestSOFolder + "/EV_Photo_Lamp.asset",
                InspectRootFolder + "/PF_Inspect_Photo_Lamp.prefab",
                PhotoLampFrontPath, PhotoLampBackPath,
                new Vector3(1f, -3f, 0f), 0.64f, 1.0f, true);
        }

        private static Vector3 ResolveFlatSheetInitialEuler(string prefabPath)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
                return new Vector3(-90f, 0f, 0f);

            GameObject temp = UnityEngine.Object.Instantiate(prefab);
            try
            {
                Renderer[] rs = temp.GetComponentsInChildren<Renderer>(true);
                if (rs.Length == 0)
                    return new Vector3(-90f, 0f, 0f);

                Bounds b = rs[0].bounds;
                for (int i = 1; i < rs.Length; i++)
                    b.Encapsulate(rs[i].bounds);

                // If the sheet is flat in XZ (Y is thinnest axis), tilt +90 X and 180 Y so text faces -Z upright
                if (b.size.y < b.size.x * 0.25f && b.size.y < b.size.z * 0.25f)
                    return new Vector3(90f, 180f, 0f);

                return Vector3.zero;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(temp);
            }
        }

        private static void UpgradeEvidenceViewerPrefabInPlace()
        {
            if (!File.Exists(Path.GetFullPath(EvidenceViewerPrefabPath)))
                throw new FileNotFoundException(EvidenceViewerPrefabPath);

            Sprite panelSprite = AssetDatabase.LoadAssetAtPath<Sprite>(DialogueUIRedesignTool.PanelSpritePath);
            Sprite borderSprite = AssetDatabase.LoadAssetAtPath<Sprite>(DialogueUIRedesignTool.BorderSpritePath);
            Sprite shadowSprite = AssetDatabase.LoadAssetAtPath<Sprite>(DialogueUIRedesignTool.ShadowSpritePath);
            Sprite hairlineSprite = AssetDatabase.LoadAssetAtPath<Sprite>(DialogueUIRedesignTool.HairlineSpritePath);
            Sprite pillSprite = AssetDatabase.LoadAssetAtPath<Sprite>(DialogueUIRedesignTool.PillSpritePath);
            Sprite vignetteSprite = AssetDatabase.LoadAssetAtPath<Sprite>(InspectVignettePath);
            TMP_FontAsset fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(DefaultFontPath) ?? TMP_Settings.defaultFontAsset;

            GameObject root = PrefabUtility.LoadPrefabContents(EvidenceViewerPrefabPath);
            try
            {
                EvidenceViewerUI view = root.GetComponent<EvidenceViewerUI>();
                if (view == null)
                    throw new InvalidOperationException("PF_EvidenceViewerUI root missing EvidenceViewerUI component.");

                EvidenceInspectStage stage = EnsureComponent<EvidenceInspectStage>(root);
                view.inspectStage = stage;

                RectTransform rootRect = EnsureComponent<RectTransform>(root);
                StretchToParent(rootRect);

                Transform pocketTr = root.transform.Find("Pocket");
                if (pocketTr == null)
                    throw new InvalidOperationException("Pocket child missing inside PF_EvidenceViewerUI.");
                GameObject pocketGo = pocketTr.gameObject;
                view.panel = pocketGo;

                // Clear old Pocket children cleanly before building the upgraded hierarchy (keeping Pocket & root fileIDs!)
                for (int i = pocketTr.childCount - 1; i >= 0; i--)
                    UnityEngine.Object.DestroyImmediate(pocketTr.GetChild(i).gameObject);

                RectTransform pocketRect = EnsureComponent<RectTransform>(pocketGo);
                StretchToParent(pocketRect);
                UnityEngine.UI.Image scrim = EnsureComponent<UnityEngine.UI.Image>(pocketGo);
                scrim.sprite = null;
                scrim.color = WithAlpha(Palette.ShadowCool, 0.78f);
                scrim.raycastTarget = true;

                // Keep the paper close to full screen, even on wide displays.
                GameObject frameGo = CreateUiObject(pocketTr, "DossierFrame");
                RectTransform frameRect = frameGo.GetComponent<RectTransform>();
                frameRect.anchorMin = new Vector2(0.022f, 0.018f);
                frameRect.anchorMax = new Vector2(0.978f, 0.982f);
                frameRect.offsetMin = Vector2.zero;
                frameRect.offsetMax = Vector2.zero;

                // Soft Drop Shadow behind card
                GameObject shadowGo = CreateUiObject(frameGo.transform, "DropShadow");
                RectTransform shadowRect = shadowGo.GetComponent<RectTransform>();
                shadowRect.anchorMin = Vector2.zero;
                shadowRect.anchorMax = Vector2.one;
                shadowRect.offsetMin = new Vector2(-22f, -26f);
                shadowRect.offsetMax = new Vector2(22f, 18f);
                UnityEngine.UI.Image shadowImg = shadowGo.AddComponent<UnityEngine.UI.Image>();
                shadowImg.sprite = shadowSprite;
                shadowImg.type = UnityEngine.UI.Image.Type.Sliced;
                shadowImg.color = new Color(0.02f, 0.03f, 0.05f, 0.72f);
                shadowImg.raycastTarget = false;

                // Main Rounded Card
                GameObject cardGo = CreateUiObject(frameGo.transform, "DossierCard");
                StretchToParent(cardGo.GetComponent<RectTransform>());
                UnityEngine.UI.Image cardBg = cardGo.AddComponent<UnityEngine.UI.Image>();
                cardBg.sprite = panelSprite;
                cardBg.type = UnityEngine.UI.Image.Type.Sliced;
                cardBg.color = WithAlpha(Palette.ShadowCool, 0.95f);
                cardBg.raycastTarget = true;

                // Subtle Border Frame
                GameObject borderGo = CreateUiObject(cardGo.transform, "CardBorder");
                StretchToParent(borderGo.GetComponent<RectTransform>());
                UnityEngine.UI.Image borderImg = borderGo.AddComponent<UnityEngine.UI.Image>();
                borderImg.sprite = borderSprite;
                borderImg.type = UnityEngine.UI.Image.Type.Sliced;
                borderImg.color = WithAlpha(Palette.FogMist, 0.28f);
                borderImg.raycastTarget = false;

                // Top Accent Hairline
                GameObject topAccentGo = CreateUiObject(cardGo.transform, "TopAccentLine");
                RectTransform topAccentRect = topAccentGo.GetComponent<RectTransform>();
                topAccentRect.anchorMin = new Vector2(0f, 1f);
                topAccentRect.anchorMax = new Vector2(1f, 1f);
                topAccentRect.pivot = new Vector2(0.5f, 1f);
                topAccentRect.offsetMin = new Vector2(24f, -3f);
                topAccentRect.offsetMax = new Vector2(-24f, -1f);
                UnityEngine.UI.Image topAccentImg = topAccentGo.AddComponent<UnityEngine.UI.Image>();
                topAccentImg.sprite = hairlineSprite;
                topAccentImg.color = WithAlpha(Palette.AccentMemory, 0.72f);
                topAccentImg.raycastTarget = false;

                // Header
                GameObject headerGo = CreateUiObject(cardGo.transform, "HeaderBar");
                RectTransform headerRect = headerGo.GetComponent<RectTransform>();
                headerRect.anchorMin = new Vector2(0f, 1f);
                headerRect.anchorMax = new Vector2(1f, 1f);
                headerRect.offsetMin = new Vector2(24f, -62f);
                headerRect.offsetMax = new Vector2(-24f, -2f);

                GameObject diamondGo = CreateUiObject(headerGo.transform, "HeadingDiamond");
                RectTransform diamondRect = diamondGo.GetComponent<RectTransform>();
                diamondRect.anchorMin = new Vector2(0f, 0.5f);
                diamondRect.anchorMax = new Vector2(0f, 0.5f);
                diamondRect.pivot = new Vector2(0.5f, 0.5f);
                diamondRect.anchoredPosition = new Vector2(12f, 0f);
                diamondRect.sizeDelta = new Vector2(12f, 12f);
                diamondRect.localEulerAngles = new Vector3(0f, 0f, 45f);
                UnityEngine.UI.Image diamondImg = diamondGo.AddComponent<UnityEngine.UI.Image>();
                diamondImg.color = Palette.AccentMemory;
                diamondImg.raycastTarget = false;

                GameObject headingGo = CreateUiObject(headerGo.transform, "Heading");
                RectTransform headingRect = headingGo.GetComponent<RectTransform>();
                headingRect.anchorMin = Vector2.zero;
                headingRect.anchorMax = new Vector2(0f, 1f);
                headingRect.offsetMin = new Vector2(34f, 0f);
                headingRect.offsetMax = new Vector2(168f, 0f);
                view.heading = ConfigureTmp(headingGo.AddComponent<TextMeshProUGUI>(), fontAsset, "Улики", 26f,
                    FontStyles.Bold, Palette.HeroSecondary, TextAlignmentOptions.MidlineLeft);
                view.heading.characterSpacing = 3.0f;

                GameObject countPillGo = CreateUiObject(headerGo.transform, "CountPill");
                RectTransform countPillRect = countPillGo.GetComponent<RectTransform>();
                countPillRect.anchorMin = new Vector2(0f, 0.21f);
                countPillRect.anchorMax = new Vector2(0f, 0.79f);
                countPillRect.offsetMin = new Vector2(174f, 0f);
                countPillRect.offsetMax = new Vector2(228f, 0f);
                UnityEngine.UI.Image countBg = countPillGo.AddComponent<UnityEngine.UI.Image>();
                countBg.sprite = pillSprite;
                countBg.type = UnityEngine.UI.Image.Type.Sliced;
                countBg.color = WithAlpha(Palette.HeroPrimary, 0.90f);
                countBg.raycastTarget = false;

                GameObject countTxtGo = CreateUiObject(countPillGo.transform, "CountLabel");
                StretchToParent(countTxtGo.GetComponent<RectTransform>());
                view.countLabel = ConfigureTmp(countTxtGo.AddComponent<TextMeshProUGUI>(), fontAsset, "2", 18f,
                    FontStyles.Bold, Palette.AccentMemory, TextAlignmentOptions.Center);

                // Close Button
                GameObject closeGo = CreateUiObject(headerGo.transform, "CloseButton");
                RectTransform closeRect = closeGo.GetComponent<RectTransform>();
                closeRect.anchorMin = new Vector2(1f, 0.18f);
                closeRect.anchorMax = new Vector2(1f, 0.82f);
                closeRect.offsetMin = new Vector2(-260f, 0f);
                closeRect.offsetMax = Vector2.zero;
                UnityEngine.UI.Image closeBg = closeGo.AddComponent<UnityEngine.UI.Image>();
                closeBg.sprite = pillSprite;
                closeBg.type = UnityEngine.UI.Image.Type.Sliced;
                closeBg.color = WithAlpha(Palette.HeroPrimary, 0.95f);
                view.closeButton = closeGo.AddComponent<UnityEngine.UI.Button>();
                view.closeButton.targetGraphic = closeBg;
                ConfigureButtonColors(view.closeButton);

                GameObject closeBorder = CreateUiObject(closeGo.transform, "Border");
                StretchToParent(closeBorder.GetComponent<RectTransform>());
                UnityEngine.UI.Image closeBorderImg = closeBorder.AddComponent<UnityEngine.UI.Image>();
                closeBorderImg.sprite = borderSprite;
                closeBorderImg.type = UnityEngine.UI.Image.Type.Sliced;
                closeBorderImg.color = WithAlpha(Palette.FogMist, 0.35f);
                closeBorderImg.raycastTarget = false;

                GameObject closeHintGo = CreateUiObject(closeGo.transform, "Hint");
                StretchToParent(closeHintGo.GetComponent<RectTransform>());
                view.hint = ConfigureTmp(closeHintGo.AddComponent<TextMeshProUGUI>(), fontAsset,
                    "[ I / Tab / Esc ]   Закрыть", 18f, FontStyles.Bold, Palette.HeroSecondary, TextAlignmentOptions.Center);

                // Header Divider
                GameObject headerDividerGo = CreateUiObject(cardGo.transform, "HeaderDivider");
                RectTransform hdRect = headerDividerGo.GetComponent<RectTransform>();
                hdRect.anchorMin = new Vector2(0f, 1f);
                hdRect.anchorMax = new Vector2(1f, 1f);
                hdRect.offsetMin = new Vector2(20f, -63f);
                hdRect.offsetMax = new Vector2(-20f, -61f);
                UnityEngine.UI.Image hdImg = headerDividerGo.AddComponent<UnityEngine.UI.Image>();
                hdImg.sprite = hairlineSprite;
                hdImg.color = WithAlpha(Palette.AccentMemory, 0.45f);
                hdImg.raycastTarget = false;

                // Bottom carousel
                GameObject listPanelGo = CreateUiObject(cardGo.transform, "ItemsPanel");
                RectTransform listPanelRect = listPanelGo.GetComponent<RectTransform>();
                listPanelRect.anchorMin = Vector2.zero;
                listPanelRect.anchorMax = new Vector2(1f, 0f);
                listPanelRect.offsetMin = new Vector2(18f, 9f);
                listPanelRect.offsetMax = new Vector2(-18f, 99f);
                UnityEngine.UI.Image listPanelBg = listPanelGo.AddComponent<UnityEngine.UI.Image>();
                listPanelBg.sprite = panelSprite;
                listPanelBg.type = UnityEngine.UI.Image.Type.Sliced;
                listPanelBg.color = WithAlpha(Palette.HeroPrimary, 0.45f);
                listPanelBg.raycastTarget = false;

                GameObject itemsGo = CreateUiObject(listPanelGo.transform, "Items");
                RectTransform itemsRect = itemsGo.GetComponent<RectTransform>();
                StretchToParent(itemsRect);
                itemsRect.offsetMin = new Vector2(64f, 4f);
                itemsRect.offsetMax = new Vector2(-64f, -4f);
                view.list = CreateScrollRect(itemsRect, horizontal: true);
                view.list.scrollSensitivity = 120f;
                var row = view.list.content.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                row.padding = new RectOffset(2, 2, 2, 2);
                row.spacing = 12f;
                row.childAlignment = TextAnchor.MiddleCenter;
                row.childControlWidth = row.childControlHeight = true;
                row.childForceExpandWidth = false;
                row.childForceExpandHeight = true;

                view.previousButton = ActionButton(listPanelRect, "Previous", "<", 0f, 4f, 50f, out var prevLabel);
                view.nextButton = ActionButton(listPanelRect, "Next", ">", 1f, -54f, 50f, out var nextLabel);
                prevLabel.fontSize = nextLabel.fontSize = 26f;

                // Slot Template (MUST remain child 0 of list.content!)
                GameObject slotGo = CreateUiObject(view.list.content, "Slot");
                UnityEngine.UI.LayoutElement slotLe = slotGo.AddComponent<UnityEngine.UI.LayoutElement>();
                slotLe.minWidth = slotLe.preferredWidth = 332f;
                UnityEngine.UI.Image slotImg = slotGo.AddComponent<UnityEngine.UI.Image>();
                slotImg.sprite = pillSprite;
                slotImg.type = UnityEngine.UI.Image.Type.Sliced;
                slotImg.color = WithAlpha(Palette.HeroPrimary, 0.72f);
                view.slotTemplate = slotGo.AddComponent<UnityEngine.UI.Button>();
                view.slotTemplate.targetGraphic = slotImg;
                ConfigureButtonColors(view.slotTemplate);

                GameObject slotInset = CreateUiObject(slotGo.transform, "Inset");
                RectTransform insetRect = slotInset.GetComponent<RectTransform>();
                StretchToParent(insetRect);
                insetRect.offsetMin = new Vector2(2f, 2f);
                insetRect.offsetMax = new Vector2(-2f, -2f);
                UnityEngine.UI.Image insetImg = slotInset.AddComponent<UnityEngine.UI.Image>();
                insetImg.sprite = pillSprite;
                insetImg.type = UnityEngine.UI.Image.Type.Sliced;
                insetImg.color = WithAlpha(Palette.ShadowCool, 0.82f);
                insetImg.raycastTarget = false;

                GameObject slotBorder = CreateUiObject(slotGo.transform, "Border");
                StretchToParent(slotBorder.GetComponent<RectTransform>());
                UnityEngine.UI.Image slotBorderImg = slotBorder.AddComponent<UnityEngine.UI.Image>();
                slotBorderImg.sprite = borderSprite;
                slotBorderImg.type = UnityEngine.UI.Image.Type.Sliced;
                slotBorderImg.color = WithAlpha(Palette.FogMist, 0.25f);
                slotBorderImg.raycastTarget = false;

                GameObject slotBar = CreateUiObject(slotGo.transform, "AccentBar");
                RectTransform barRect = slotBar.GetComponent<RectTransform>();
                barRect.anchorMin = new Vector2(0f, 0.16f);
                barRect.anchorMax = new Vector2(0f, 0.84f);
                barRect.pivot = new Vector2(0f, 0.5f);
                barRect.offsetMin = new Vector2(8f, 0f);
                barRect.offsetMax = new Vector2(12f, 0f);
                UnityEngine.UI.Image barImg = slotBar.AddComponent<UnityEngine.UI.Image>();
                barImg.sprite = pillSprite;
                barImg.type = UnityEngine.UI.Image.Type.Sliced;
                barImg.color = Palette.AccentMemory;
                barImg.raycastTarget = false;

                GameObject slotIconGo = CreateUiObject(slotGo.transform, "Icon");
                RectTransform iconRect = slotIconGo.GetComponent<RectTransform>();
                iconRect.anchorMin = new Vector2(0.06f, 0.15f);
                iconRect.anchorMax = new Vector2(0.24f, 0.85f);
                iconRect.offsetMin = Vector2.zero;
                iconRect.offsetMax = Vector2.zero;
                UnityEngine.UI.Image iconImg = slotIconGo.AddComponent<UnityEngine.UI.Image>();
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;

                GameObject slotNameGo = CreateUiObject(slotGo.transform, "Name");
                RectTransform slotNameRect = slotNameGo.GetComponent<RectTransform>();
                slotNameRect.anchorMin = new Vector2(0.26f, 0.36f);
                slotNameRect.anchorMax = new Vector2(0.97f, 0.95f);
                slotNameRect.offsetMin = Vector2.zero;
                slotNameRect.offsetMax = Vector2.zero;
                TMP_Text slotName = ConfigureTmp(slotNameGo.AddComponent<TextMeshProUGUI>(), fontAsset, "Улика", 21f,
                    FontStyles.Bold, Palette.HeroSecondary, TextAlignmentOptions.MidlineLeft);
                slotName.enableAutoSizing = true;
                slotName.fontSizeMin = 15f;
                slotName.fontSizeMax = 19f;
                slotName.textWrappingMode = TextWrappingModes.Normal;
                slotName.overflowMode = TextOverflowModes.Ellipsis;

                GameObject slotCatGo = CreateUiObject(slotGo.transform, "Category");
                RectTransform slotCatRect = slotCatGo.GetComponent<RectTransform>();
                slotCatRect.anchorMin = new Vector2(0.26f, 0.055f);
                slotCatRect.anchorMax = new Vector2(0.97f, 0.35f);
                slotCatRect.offsetMin = Vector2.zero;
                slotCatRect.offsetMax = Vector2.zero;
                TMP_Text slotCat = ConfigureTmp(slotCatGo.AddComponent<TextMeshProUGUI>(), fontAsset, "Фотоснимок", 14f,
                    FontStyles.Normal, Palette.FogMist, TextAlignmentOptions.MidlineLeft);
                slotCat.textWrappingMode = TextWrappingModes.NoWrap;
                slotCat.overflowMode = TextOverflowModes.Ellipsis;

                slotGo.SetActive(false);

                // The optional transcript takes space below the object. Controls never cover its edges.
                RectTransform body = CreateUiObject(cardGo.transform, "InspectArea").GetComponent<RectTransform>();
                StretchToParent(body);
                body.offsetMin = new Vector2(20f, 158f);
                body.offsetMax = new Vector2(-20f, -70f);
                GameObject inspectCardGo = CreateUiObject(body, "InspectCard");
                view.inspectCard = inspectCardGo.GetComponent<RectTransform>();
                StretchToParent(view.inspectCard);
                UnityEngine.UI.Image inspectCardBg = inspectCardGo.AddComponent<UnityEngine.UI.Image>();
                inspectCardBg.sprite = panelSprite;
                inspectCardBg.type = UnityEngine.UI.Image.Type.Sliced;
                inspectCardBg.color = new Color(0.08f, 0.095f, 0.12f, 0.96f);
                inspectCardBg.raycastTarget = false;

                GameObject vignetteGo = CreateUiObject(inspectCardGo.transform, "Vignette");
                StretchToParent(vignetteGo.GetComponent<RectTransform>());
                UnityEngine.UI.Image vigImg = vignetteGo.AddComponent<UnityEngine.UI.Image>();
                vigImg.sprite = vignetteSprite;
                vigImg.color = Color.white;
                vigImg.raycastTarget = false;

                // Interactive 3D Viewport (full-area drag/scroll target + aspect-locked RawImage child)
                GameObject viewportGo = CreateUiObject(inspectCardGo.transform, "InspectViewport");
                RectTransform vpRect = viewportGo.GetComponent<RectTransform>();
                StretchToParent(vpRect);
                vpRect.offsetMin = new Vector2(4f, 4f);
                vpRect.offsetMax = new Vector2(-4f, -4f);
                UnityEngine.UI.Image vpHitImg = viewportGo.AddComponent<UnityEngine.UI.Image>();
                vpHitImg.color = Color.clear;
                vpHitImg.raycastTarget = true;
                view.inspectViewport = viewportGo.AddComponent<EvidenceInspectViewport>();

                GameObject renderOutGo = CreateUiObject(viewportGo.transform, "InspectRenderOutput");
                StretchToParent(renderOutGo.GetComponent<RectTransform>());
                UnityEngine.UI.AspectRatioFitter arf = renderOutGo.AddComponent<UnityEngine.UI.AspectRatioFitter>();
                arf.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.FitInParent;
                arf.aspectRatio = 4f / 3f;
                view.inspectImage = renderOutGo.AddComponent<UnityEngine.UI.RawImage>();
                view.inspectViewport.renderOutput = view.inspectImage.rectTransform;
                view.inspectImage.color = Color.white;
                view.inspectImage.raycastTarget = false;

                // Preserve legacy Preview Image (raycastTarget = false, hidden when 3D inspectImage is active,
                // while keeping valid sprite & rect height > 0 for existing PlayMode tests)
                GameObject previewGo = CreateUiObject(inspectCardGo.transform, "Preview");
                RectTransform prevRect = previewGo.GetComponent<RectTransform>();
                StretchToParent(prevRect);
                prevRect.offsetMin = new Vector2(20f, 20f);
                prevRect.offsetMax = new Vector2(-20f, -20f);
                view.preview = previewGo.AddComponent<UnityEngine.UI.Image>();
                view.preview.preserveAspect = true;
                view.preview.raycastTarget = false;
                view.preview.enabled = false;

                GameObject inspectBorderGo = CreateUiObject(inspectCardGo.transform, "InspectBorder");
                StretchToParent(inspectBorderGo.GetComponent<RectTransform>());
                UnityEngine.UI.Image inspectBorderImg = inspectBorderGo.AddComponent<UnityEngine.UI.Image>();
                inspectBorderImg.sprite = borderSprite;
                inspectBorderImg.type = UnityEngine.UI.Image.Type.Sliced;
                inspectBorderImg.color = WithAlpha(Palette.FogMist, 0.30f);
                inspectBorderImg.raycastTarget = false;

                var toolbar = CreateUiObject(cardGo.transform, "InspectControls").GetComponent<RectTransform>();
                toolbar.anchorMin = Vector2.zero;
                toolbar.anchorMax = Vector2.right;
                toolbar.offsetMin = new Vector2(22f, 102f);
                toolbar.offsetMax = new Vector2(-22f, 156f);

                GameObject sidePillGo = CreateUiObject(toolbar, "SideBadgePill");
                RectTransform sidePillRect = sidePillGo.GetComponent<RectTransform>();
                sidePillRect.anchorMin = new Vector2(0f, 0.18f);
                sidePillRect.anchorMax = new Vector2(0f, 0.82f);
                sidePillRect.offsetMin = Vector2.zero;
                sidePillRect.offsetMax = new Vector2(210f, 0f);
                UnityEngine.UI.Image sidePillBg = sidePillGo.AddComponent<UnityEngine.UI.Image>();
                sidePillBg.sprite = pillSprite;
                sidePillBg.type = UnityEngine.UI.Image.Type.Sliced;
                sidePillBg.color = WithAlpha(Palette.ShadowCool, 0.88f);
                sidePillBg.raycastTarget = false;

                GameObject sideBorderGo = CreateUiObject(sidePillGo.transform, "Border");
                StretchToParent(sideBorderGo.GetComponent<RectTransform>());
                UnityEngine.UI.Image sideBorderImg = sideBorderGo.AddComponent<UnityEngine.UI.Image>();
                sideBorderImg.sprite = borderSprite;
                sideBorderImg.type = UnityEngine.UI.Image.Type.Sliced;
                sideBorderImg.color = WithAlpha(Palette.FogMist, 0.28f);
                sideBorderImg.raycastTarget = false;

                GameObject sideTextGo = CreateUiObject(sidePillGo.transform, "SideBadge");
                StretchToParent(sideTextGo.GetComponent<RectTransform>());
                view.sideBadge = ConfigureTmp(sideTextGo.AddComponent<TextMeshProUGUI>(), fontAsset, "ЛИЦЕВАЯ СТОРОНА",
                    13.5f, FontStyles.Bold, Palette.HeroSecondary, TextAlignmentOptions.Center);
                view.sideBadge.characterSpacing = 1.6f;

                view.textButton = ActionButton(toolbar, "TextButton", "[T] Текст", 1f, -508f, 176f, out view.textLabel);
                view.textLabel.color = Palette.AccentMemory;
                view.textButton.transform.Find("Border").GetComponent<UnityEngine.UI.Image>().color =
                    WithAlpha(Palette.AccentMemory, 0.75f);
                view.flipButton = ActionButton(toolbar, "FlipButton", "[F] Перевернуть", 1f, -322f, 180f, out view.flipLabel);
                view.resetButton = ActionButton(toolbar, "ResetButton", "[R] Сброс", 1f, -132f, 132f, out view.resetLabel);

                UnityEngine.UI.Button ActionButton(RectTransform parent, string name, string text,
                    float anchor, float x, float width, out TMP_Text label)
                {
                    GameObject go = CreateUiObject(parent, name);
                    RectTransform rect = go.GetComponent<RectTransform>();
                    rect.anchorMin = rect.anchorMax = new Vector2(anchor, 0.5f);
                    rect.offsetMin = new Vector2(x, -20f);
                    rect.offsetMax = new Vector2(x + width, 20f);
                    var bg = go.AddComponent<UnityEngine.UI.Image>();
                    bg.sprite = pillSprite;
                    bg.type = UnityEngine.UI.Image.Type.Sliced;
                    bg.color = Palette.HeroPrimary;
                    var button = go.AddComponent<UnityEngine.UI.Button>();
                    button.targetGraphic = bg;
                    ConfigureButtonColors(button);

                    var border = CreateUiObject(rect, "Border").AddComponent<UnityEngine.UI.Image>();
                    StretchToParent(border.rectTransform);
                    border.sprite = borderSprite;
                    border.type = UnityEngine.UI.Image.Type.Sliced;
                    border.color = WithAlpha(Palette.FogMist, 0.4f);
                    border.raycastTarget = false;
                    label = ConfigureTmp(CreateUiObject(rect, "Label").AddComponent<TextMeshProUGUI>(), fontAsset,
                        text, 17f, FontStyles.Bold, Palette.HeroSecondary, TextAlignmentOptions.Center);
                    StretchToParent(label.rectTransform);
                    return button;
                }

                GameObject detailsCardGo = CreateUiObject(body, "DetailsCard");
                view.detailsCard = detailsCardGo.GetComponent<RectTransform>();
                view.detailsCard.anchorMin = Vector2.zero;
                view.detailsCard.anchorMax = new Vector2(1f, 0.32f);
                view.detailsCard.offsetMin = view.detailsCard.offsetMax = Vector2.zero;
                UnityEngine.UI.Image detailsCardBg = detailsCardGo.AddComponent<UnityEngine.UI.Image>();
                detailsCardBg.sprite = panelSprite;
                detailsCardBg.type = UnityEngine.UI.Image.Type.Sliced;
                detailsCardBg.color = WithAlpha(Palette.HeroPrimary, 0.65f);
                detailsCardBg.raycastTarget = false;

                GameObject detailsBorder = CreateUiObject(detailsCardGo.transform, "Border");
                StretchToParent(detailsBorder.GetComponent<RectTransform>());
                UnityEngine.UI.Image detailsBorderImg = detailsBorder.AddComponent<UnityEngine.UI.Image>();
                detailsBorderImg.sprite = borderSprite;
                detailsBorderImg.type = UnityEngine.UI.Image.Type.Sliced;
                detailsBorderImg.color = WithAlpha(Palette.FogMist, 0.20f);
                detailsBorderImg.raycastTarget = false;

                GameObject catBadgeGo = CreateUiObject(detailsCardGo.transform, "CategoryBadge");
                RectTransform catBadgeRect = catBadgeGo.GetComponent<RectTransform>();
                catBadgeRect.anchorMin = Vector2.zero;
                catBadgeRect.anchorMax = new Vector2(0.16f, 1f);
                catBadgeRect.offsetMin = new Vector2(22f, 12f);
                catBadgeRect.offsetMax = new Vector2(-12f, -14f);
                view.categoryBadge = ConfigureTmp(catBadgeGo.AddComponent<TextMeshProUGUI>(), fontAsset, "ФОТОСНИМОК",
                    16f, FontStyles.Bold, Palette.AccentMemory, TextAlignmentOptions.TopLeft);
                view.categoryBadge.characterSpacing = 2.0f;

                GameObject titleGo = CreateUiObject(headerGo.transform, "Title");
                RectTransform titleRect = titleGo.GetComponent<RectTransform>();
                titleRect.anchorMin = Vector2.zero;
                titleRect.anchorMax = new Vector2(1f, 1f);
                titleRect.offsetMin = new Vector2(272f, 0f);
                titleRect.offsetMax = new Vector2(-272f, 0f);
                view.title = ConfigureTmp(titleGo.AddComponent<TextMeshProUGUI>(), fontAsset, "Улика", 26f,
                    FontStyles.Bold, Palette.AccentMemory, TextAlignmentOptions.Center);
                view.title.enableAutoSizing = true;
                view.title.fontSizeMin = 18f;
                view.title.fontSizeMax = 26f;

                GameObject detailsScrollGo = CreateUiObject(detailsCardGo.transform, "Details");
                RectTransform detailsScrollRect = detailsScrollGo.GetComponent<RectTransform>();
                detailsScrollRect.anchorMin = new Vector2(0.16f, 0f);
                detailsScrollRect.anchorMax = new Vector2(0.98f, 1f);
                detailsScrollRect.offsetMin = new Vector2(0f, 12f);
                detailsScrollRect.offsetMax = new Vector2(0f, -12f);
                view.details = CreateScrollRect(detailsScrollRect);

                view.description = ConfigureTmp(view.details.content.gameObject.AddComponent<TextMeshProUGUI>(), fontAsset,
                    string.Empty, 23f, FontStyles.Normal, Palette.HeroSecondary, TextAlignmentOptions.TopLeft);
                view.description.lineSpacing = 8f;
                view.description.textWrappingMode = TextWrappingModes.Normal;

                detailsCardGo.SetActive(false);

                GameObject controlsHintGo = CreateUiObject(toolbar, "ControlsHint");
                RectTransform controlsHintRect = controlsHintGo.GetComponent<RectTransform>();
                StretchToParent(controlsHintRect);
                controlsHintRect.offsetMin = new Vector2(224f, 0f);
                controlsHintRect.offsetMax = new Vector2(-522f, 0f);
                view.controlsHint = ConfigureTmp(controlsHintGo.AddComponent<TextMeshProUGUI>(), fontAsset,
                    "ЛКМ — вращать    ·    Колесо — масштаб    ·    ПКМ — сдвиг",
                    17f, FontStyles.Normal, WithAlpha(Palette.HeroSecondary, 0.8f), TextAlignmentOptions.Center);
                view.controlsHint.enableAutoSizing = true;
                view.controlsHint.fontSizeMin = 13f;
                view.controlsHint.fontSizeMax = 17f;

                // Rebuild / ensure floating Combination notification pill on root
                Transform oldNotif = root.transform.Find("Combination");
                if (oldNotif != null)
                    UnityEngine.Object.DestroyImmediate(oldNotif.gameObject);

                GameObject notifGo = CreateUiObject(root.transform, "Combination");
                RectTransform notifRect = notifGo.GetComponent<RectTransform>();
                notifRect.anchorMin = new Vector2(0.26f, 0.015f);
                notifRect.anchorMax = new Vector2(0.74f, 0.065f);
                notifRect.offsetMin = Vector2.zero;
                notifRect.offsetMax = Vector2.zero;
                UnityEngine.UI.Image notifBg = notifGo.AddComponent<UnityEngine.UI.Image>();
                notifBg.sprite = pillSprite;
                notifBg.type = UnityEngine.UI.Image.Type.Sliced;
                notifBg.color = WithAlpha(Palette.ShadowCool, 0.94f);
                notifBg.raycastTarget = false;

                GameObject notifBorder = CreateUiObject(notifGo.transform, "Border");
                StretchToParent(notifBorder.GetComponent<RectTransform>());
                UnityEngine.UI.Image notifBorderImg = notifBorder.AddComponent<UnityEngine.UI.Image>();
                notifBorderImg.sprite = borderSprite;
                notifBorderImg.type = UnityEngine.UI.Image.Type.Sliced;
                notifBorderImg.color = WithAlpha(Palette.AccentMemory, 0.78f);
                notifBorderImg.raycastTarget = false;

                GameObject notifTxtGo = CreateUiObject(notifGo.transform, "Label");
                StretchToParent(notifTxtGo.GetComponent<RectTransform>());
                view.notification = ConfigureTmp(notifTxtGo.AddComponent<TextMeshProUGUI>(), fontAsset,
                    "Фрагменты сложились воедино", 20f, FontStyles.Bold, Palette.AccentMemory, TextAlignmentOptions.Center);
                view.notificationPanel = notifGo;
                notifGo.SetActive(false);

                pocketGo.SetActive(false);

                PrefabUtility.SaveAsPrefabAsset(root, EvidenceViewerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void CaptureReviewStates()
        {
            string reviewDir = Path.GetFullPath("Temp/UIReview/Task36");
            Directory.CreateDirectory(reviewDir);

            Scene scene = EditorSceneManager.OpenScene(SandboxScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
                throw new InvalidOperationException($"Failed to open '{SandboxScenePath}'.");

            GameObject hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(NarrativeHudPrefabPath);
            if (hudPrefab == null)
                throw new FileNotFoundException(NarrativeHudPrefabPath);

            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Player/Player.prefab");
            GameObject tempPlayer = null;
            GameObject tempHud = null;
            GameObject uiCamGo = null;

            PixelationPreset prevPreset = PixelationRuntimeSettings.Preset;
            bool prevDither = PixelationRuntimeSettings.DitheringEnabled;
            float prevIntensity = PixelationRuntimeSettings.DitherIntensity;
            int prevSteps = PixelationRuntimeSettings.ColorSteps;
            string prevLang = LocalizationService.CurrentLanguage;

            try
            {
                // Disable existing Player/HUD in scene temporarily for clean review
                foreach (EvidenceInventory inv in UnityEngine.Object.FindObjectsByType<EvidenceInventory>())
                    inv.gameObject.SetActive(false);
                foreach (EvidenceViewerUI v in UnityEngine.Object.FindObjectsByType<EvidenceViewerUI>())
                    v.gameObject.SetActive(false);

                Camera mainCam = Camera.main ?? UnityEngine.Object.FindAnyObjectByType<Camera>();
                PixelationRuntimeSettings.SetPreset(PixelationPreset.Retro360p, saveToPrefs: false);
                PixelationRuntimeSettings.SetDithering(true, PixelationRuntimeSettings.DefaultDitherIntensity, PixelationRuntimeSettings.DefaultColorSteps, saveToPrefs: false);
                Color32[] bgPixels = mainCam != null ? RenderCameraPixels(mainCam, 1920, 1080, opaque: true) : new Color32[1920 * 1080];

                PixelationRuntimeSettings.SetPreset(PixelationPreset.Off, saveToPrefs: false);
                PixelationRuntimeSettings.SetDithering(false, 0f, 0, saveToPrefs: false);

                tempPlayer = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
                EvidenceInventory pocket = tempPlayer.GetComponent<EvidenceInventory>();

                // Populate pocket with representative story items for inspection review
                EvidenceItemSO LoadEv(string p) => AssetDatabase.LoadAssetAtPath<EvidenceItemSO>(p);
                pocket.AddItem(LoadEv(EvidenceSOFolder + "/EV_ColdLighter.asset"));
                pocket.AddItem(LoadEv(EvidenceSOFolder + "/EV_BurnedLetter_Part1.asset"));
                pocket.AddItem(LoadEv(EvidenceSOFolder + "/EV_Photo_Ashwick_A.asset"));
                pocket.AddItem(LoadEv(QuestSOFolder + "/EV_Farewell.asset"));

                tempHud = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab);
                EvidenceViewerUI viewer = tempHud.GetComponentInChildren<EvidenceViewerUI>(true);
                Canvas hudCanvas = tempHud.GetComponentInChildren<Canvas>(true);

                int uiLayer = LayerMask.NameToLayer("UI");
                if (uiLayer < 0) uiLayer = 5;
                SetLayerRecursively(tempHud, uiLayer);

                uiCamGo = new GameObject("Task36UICaptureCam");
                Camera uiCam = uiCamGo.AddComponent<Camera>();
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

                uiCam.targetTexture = RenderTexture.GetTemporary(1920, 1080, 24);
                hudCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                hudCanvas.worldCamera = uiCam;
                hudCanvas.planeDistance = 1f;

                LocalizationService.SetLanguage("ru", false);
                Canvas.ForceUpdateCanvases();
                viewer.Open();

                void SnapAndSave(string filename)
                {
                    viewer.inspectStage.SnapTargetsImmediate();
                    viewer.RefreshInspectBadge();
                    Canvas.ForceUpdateCanvases();
                    UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(viewer.panel.GetComponent<RectTransform>());
                    Canvas.ForceUpdateCanvases();
                    Color32[] uiPixels = RenderCameraPixels(uiCam, 1920, 1080, opaque: false);
                    SaveComposite(Path.Combine(reviewDir, filename), bgPixels, uiPixels, 1920, 1080);
                }

                // 1. Photo A front RU
                viewer.SelectById("Photo_Ashwick_A");
                SnapAndSave("01_photo_a_front_ru.png");

                // 2. Photo A back RU (must show upright non-mirrored '4')
                viewer.FlipSelected();
                SnapAndSave("02_photo_a_back_ru.png");

                // 3. Combined Photo Full back EN (must show upright non-mirrored '4 / 17')
                pocket.AddItem(LoadEv(EvidenceSOFolder + "/EV_Photo_Ashwick_B.asset"));
                LocalizationService.SetLanguage("en", false);
                viewer.SelectById("Photo_Ashwick_Full");
                viewer.FlipSelected();
                SnapAndSave("03_photo_full_back_en.png");

                // 4. Cold Lighter 3D RU
                LocalizationService.SetLanguage("ru", false);
                viewer.SelectById("ColdLighter");
                viewer.RotateInspect(new Vector2(35f, -15f));
                SnapAndSave("04_lighter_3d_ru.png");

                // 5. Burned Letter Part 1 3D RU
                viewer.SelectById("BurnedLetter_Part1");
                SnapAndSave("05_letter_part1_front_ru.png");

                // 6. Farewell Note front RU (must show '07' / 'Причал 07')
                viewer.SelectById("Farewell");
                SnapAndSave("06_farewell_front_ru.png");

                pocket.AddItem(LoadEv(EvidenceSOFolder + "/EV_Key_ShoreGate.asset"));
                viewer.SelectById("Key_ShoreGate");
                SnapAndSave("07_key.png");
                pocket.AddItem(LoadEv(EvidenceSOFolder + "/EV_BurnedLetter_Part2.asset"));
                viewer.SelectById("BurnedLetter_Combined");
                SnapAndSave("08_letter.png");
                viewer.ToggleText();
                SnapAndSave("09_transcript.png");
                viewer.ToggleText();
                viewer.ZoomInspect(6f);
                viewer.inspectStage.Pan(Vector2.down);
                SnapAndSave("10_reading.png");
                pocket.AddItem(LoadEv(EvidenceSOFolder + "/EV_Key_Attic.asset"));
                pocket.AddItem(LoadEv(EvidenceSOFolder + "/EV_Key_TowerPath.asset"));
                viewer.SelectById("Key_Attic");
                SnapAndSave("11_attic.png");
                viewer.SelectById("Key_TowerPath");
                SnapAndSave("12_tower.png");
                viewer.Close();
            }
            finally
            {
                if (uiCamGo != null)
                {
                    var cam = uiCamGo.GetComponent<Camera>();
                    var target = cam.targetTexture;
                    cam.targetTexture = null;
                    if (target) RenderTexture.ReleaseTemporary(target);
                    UnityEngine.Object.DestroyImmediate(uiCamGo);
                }
                if (tempHud != null) UnityEngine.Object.DestroyImmediate(tempHud);
                if (tempPlayer != null) UnityEngine.Object.DestroyImmediate(tempPlayer);

                PixelationRuntimeSettings.SetPreset(prevPreset, saveToPrefs: false);
                PixelationRuntimeSettings.SetDithering(prevDither, prevIntensity, prevSteps, saveToPrefs: false);
                if (!string.IsNullOrEmpty(prevLang))
                    LocalizationService.SetLanguage(prevLang, false);
            }
        }

        #region Procedural Texture Painting

        private static Texture2D PaintAshwickPhotoFront(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[w * h];

            Color skyTop = Color.Lerp(Palette.OvercastSky, new Color(0.55f, 0.54f, 0.50f), 0.30f);
            Color skyBot = Color.Lerp(Palette.FogMist, new Color(0.76f, 0.72f, 0.65f), 0.35f);
            Color hillFar = Color.Lerp(Palette.GroundMuted, Palette.FogMist, 0.45f);
            Color ground = Color.Lerp(Palette.GroundMuted, new Color(0.38f, 0.36f, 0.32f), 0.40f);
            Color timber = Palette.TimberDark;
            Color warmLight = Palette.AccentWarm;
            Color paperBorder = new Color(0.84f, 0.80f, 0.72f, 1f);

            int border = 26;
            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1);
                for (int x = 0; x < w; x++)
                {
                    float nx = x / (float)(w - 1);
                    if (x < border || x >= w - border || y < border || y >= h - border)
                    {
                        float grain = (Hash(x, y, 1) - 0.5f) * 0.05f;
                        px[y * w + x] = ClampColor(paperBorder + new Color(grain, grain, grain, 0f));
                        continue;
                    }

                    // Horizon & hills
                    float hillH = 0.42f + 0.05f * Mathf.Sin(nx * 5.2f) + 0.025f * Mathf.Cos(nx * 11f);
                    float shoreWater = 0.24f + 0.02f * Mathf.Sin(nx * 8f);
                    Color c;
                    if (ny > hillH)
                    {
                        float t = Mathf.Clamp01((ny - hillH) / (1f - hillH));
                        c = Color.Lerp(skyBot, skyTop, t);
                    }
                    else if (ny > shoreWater && nx < 0.42f)
                    {
                        c = Color.Lerp(hillFar, skyBot, 0.45f);
                    }
                    else
                    {
                        c = Color.Lerp(ground, hillFar, Mathf.Clamp01((ny - 0.1f) * 1.4f));
                    }

                    // Subtle aged vignette & film grain
                    float vig = Mathf.Pow(Vector2.Distance(new Vector2(nx, ny), new Vector2(0.5f, 0.5f)) * 1.3f, 2f) * 0.25f;
                    float g = (Hash(x, y, 2) - 0.5f) * 0.06f;
                    c = Color.Lerp(c, Palette.ShadowCool, vig) + new Color(g, g, g * 0.9f, 0f);
                    c.a = 1f;
                    px[y * w + x] = ClampColor(c);
                }
            }

            // Left: utility poles leading toward water
            DrawLine(px, w, h, 96, 86, 102, 345, 7f, timber);
            DrawLine(px, w, h, 72, 315, 132, 317, 4f, timber);
            DrawLine(px, w, h, 212, 132, 216, 290, 5f, Color.Lerp(timber, skyBot, 0.25f));
            DrawLine(px, w, h, 194, 272, 236, 273, 3f, Color.Lerp(timber, skyBot, 0.25f));
            // Sagging wires
            for (int x = 74; x <= 234; x++)
            {
                float t = (x - 74f) / 160f;
                int wy = Mathf.RoundToInt(Mathf.Lerp(315f, 272f, t) - Mathf.Sin(t * Mathf.PI) * 18f);
                DrawDisk(px, w, h, x, wy, 1.3f, Color.Lerp(timber, skyBot, 0.3f));
            }

            // Right: Ashwick cottage silhouette & warm window dot
            FillRect(px, w, h, 420, 145, 550, 250, timber);
            // Pitched roof
            for (int row = 0; row < 78; row++)
            {
                int left = 408 + row;
                int right = 562 - row;
                if (left <= right)
                    FillRect(px, w, h, left, 250 + row, right, 251 + row, Palette.HeroPrimary);
            }
            // Chimney & warm window
            FillRect(px, w, h, 512, 290, 528, 346, Palette.HeroPrimary);
            FillRect(px, w, h, 466, 182, 496, 216, warmLight);

            // Fence posts
            for (int fx = 335; fx <= 585; fx += 28)
                DrawLine(px, w, h, fx, 112, fx + 1, 148, 2.5f, timber);
            DrawLine(px, w, h, 335, 136, 585, 136, 2f, timber);

            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D CropPhotoHalf(Texture2D full, bool isLeftHalf, int outW, int outH)
        {
            int fullW = full.width;
            int fullH = full.height;
            Color32[] src = full.GetPixels32();
            Texture2D tex = new Texture2D(outW, outH, TextureFormat.RGBA32, false);
            Color32[] dst = new Color32[outW * outH];

            int srcOffset = isLeftHalf ? 0 : fullW - outW;
            for (int y = 0; y < outH; y++)
            {
                float ny = y / (float)(outH - 1);
                float tearU = TearCurveNormalized(ny); // 0..1 across full width (~0.5)
                int tearFullX = Mathf.RoundToInt(tearU * fullW);

                for (int x = 0; x < outW; x++)
                {
                    int sx = srcOffset + x;
                    bool keep = isLeftHalf ? sx <= tearFullX : sx >= tearFullX;
                    if (!keep)
                    {
                        dst[y * outW + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    int distToTear = Mathf.Abs(sx - tearFullX);
                    Color32 c = src[y * fullW + sx];
                    if (distToTear <= 4)
                    {
                        Color paperEdge = new Color(0.88f, 0.84f, 0.76f, 1f);
                        c = ClampColor(Color.Lerp(c, paperEdge, 0.75f - distToTear * 0.12f));
                    }
                    dst[y * outW + x] = c;
                }
            }

            tex.SetPixels32(dst);
            tex.Apply();
            return tex;
        }

        private static Texture2D PaintPhotoBackWithText(int w, int h, string text, bool isLeftHalf, bool isHalf)
        {
            Texture2D tex = PaintAgedPaperBase(w, h, isHalf ? (isLeftHalf ? 11 : 29) : 73, addFoldCrease: !isHalf, sootCorners: false);
            Color32[] px = tex.GetPixels32();

            // Apply torn silhouette transparency on half-backs so back UV aligns with the torn mesh
            if (isHalf)
            {
                // Note: When flipped around Y, left half's tear is on SCREEN-LEFT when U=0..1 maps +X->-X!
                // Wait: in M_InspectCard_PhotoLeft, front has straight edge at -X (u=0) and torn edge at +X (u=1).
                // Back has u=0 at +X (torn edge) and u=1 at -X (straight edge)!
                // Therefore on A_Back, the torn margin is near u=0 (x near 0); on B_Back, the torn margin is near u=1 (x near w)!
                for (int y = 0; y < h; y++)
                {
                    float ny = y / (float)(h - 1);
                    int tearX = Mathf.RoundToInt((isLeftHalf ? 0.06f : 0.94f) + (TearCurveNormalized(ny) - 0.5f) * w * 0.35f);
                    for (int x = 0; x < w; x++)
                    {
                        int dist = isLeftHalf ? (x - tearX) : (tearX - x);
                        if (dist >= 0 && dist <= 5)
                            px[y * w + x] = ClampColor(Color.Lerp(px[y * w + x], new Color(0.86f, 0.82f, 0.74f, 1f), 0.7f));
                    }
                }
            }

            // Faint ruled pencil mark line below the ink digits
            Color inkColor = new Color(0.11f, 0.13f, 0.17f, 0.96f);
            Color inkWash = new Color(0.22f, 0.24f, 0.28f, 0.42f);

            int cx = w / 2;
            int cy = h / 2 + 10;
            DrawLine(px, w, h, cx - 95, cy - 82, cx + 95, cy - 80, 2.2f, inkWash);

            // Bold unmistakable ink strokes for 4, 17, 4 / 17
            float scale = isHalf ? 1.05f : 1.0f;
            DrawVectorString(px, w, h, text, cx, cy, scale, 9.5f, inkColor);

            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D PaintLampPhotoFront(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[w * h];
            int border = 26;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (x < border || x >= w - border || y < border || y >= h - border)
                    {
                        px[y * w + x] = ClampColor(new Color(0.82f, 0.78f, 0.70f, 1f));
                        continue;
                    }
                    float g = (Hash(x, y, 5) - 0.5f) * 0.05f;
                    Color floor = Color.Lerp(Palette.TimberDark, Palette.ShadowCool, 0.55f) + new Color(g, g, g, 0f);
                    px[y * w + x] = ClampColor(floor);
                }
            }

            // Dark kerosene puddle + warm reflection
            for (int y = 60; y < 340; y++)
            {
                for (int x = 80; x < 560; x++)
                {
                    float dx = (x - 320f) / 190f;
                    float dy = (y - 200f) / 95f;
                    if (dx * dx + dy * dy < 1f)
                    {
                        Color p = Color.Lerp(Palette.ShadowCool, Palette.AccentWarm, 0.16f * (1f - (dx * dx + dy * dy)));
                        px[y * w + x] = ClampColor(p);
                    }
                }
            }

            // Pale coat collar reflection inside glass shard + shattered lantern rim
            DrawLine(px, w, h, 240, 200, 390, 260, 12f, Palette.HeroSecondary);
            DrawLine(px, w, h, 220, 170, 340, 290, 6f, Palette.AccentMemory);
            DrawLine(px, w, h, 340, 290, 420, 190, 6f, Palette.AccentMemory);
            DrawLine(px, w, h, 420, 190, 220, 170, 6f, Palette.AccentMemory);
            DrawDisk(px, w, h, 435, 250, 24f, Palette.TimberDark);
            DrawDisk(px, w, h, 435, 250, 11f, Palette.AccentWarm);

            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D PaintFarewellNoteFront(int w, int h, bool isEnglish)
        {
            Texture2D tex = PaintAgedPaperBase(w, h, isEnglish ? 31 : 33, addFoldCrease: true, sootCorners: false);
            Color32[] px = tex.GetPixels32();

            Color stampRed = new Color(0.46f, 0.19f, 0.17f, 0.92f);
            Color ink = new Color(0.14f, 0.15f, 0.19f, 0.95f);

            // Top boarding ticket header lines + stamp box
            FillRect(px, w, h, 42, h - 108, w - 42, h - 104, ink);
            FillRect(px, w, h, 42, 118, w - 42, 121, WithAlpha(ink, 0.45f));

            // Stamp border for PIER 07 / ПРИЧАЛ 07
            DrawRectOutline(px, w, h, 108, 255, w - 108, 435, 5f, stampRed);
            DrawVectorString(px, w, h, "07", w / 2, 330, 1.35f, 11f, stampRed);

            // Stylized handwritten note lines above and below stamp
            for (int i = 0; i < 4; i++)
            {
                int ly = h - 165 - i * 24;
                DrawLine(px, w, h, 56, ly, w - 72 - (i % 2) * 48, ly + 2, 3.2f, WithAlpha(ink, 0.65f));
            }
            for (int i = 0; i < 3; i++)
            {
                int ly = 215 - i * 24;
                DrawLine(px, w, h, 56, ly, w - 95 - (i % 2) * 60, ly + 1, 3.2f, WithAlpha(ink, 0.65f));
            }

            // Signature 'R.' at bottom-right
            DrawVectorString(px, w, h, "R", w - 105, 82, 0.55f, 6f, ink);
            DrawDisk(px, w, h, w - 70, 56, 4.5f, ink);

            // Small header tag at top
            DrawVectorString(px, w, h, isEnglish ? "PIER" : "N", w / 2 - (isEnglish ? 0 : 12), h - 72, 0.44f, 5.2f, stampRed);
            if (!isEnglish)
            {
                DrawDisk(px, w, h, w / 2 + 22, h - 62, 6.5f, stampRed);
                DrawLine(px, w, h, w / 2 + 14, h - 78, w / 2 + 30, h - 78, 2.8f, stampRed);
            }

            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D PaintAgedPaperBase(int w, int h, int seed, bool addFoldCrease, bool sootCorners)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[w * h];
            Color basePaper = new Color(0.83f, 0.78f, 0.69f, 1f);
            Color edgeWear = new Color(0.56f, 0.50f, 0.41f, 1f);

            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1);
                for (int x = 0; x < w; x++)
                {
                    float nx = x / (float)(w - 1);
                    float n1 = Hash(x / 3, y / 3, seed) * 0.045f;
                    float n2 = Hash(x, y, seed + 1) * 0.03f;
                    float edgeDist = Mathf.Min(Mathf.Min(nx, 1f - nx), Mathf.Min(ny, 1f - ny));
                    float edgeFactor = Mathf.Clamp01(1f - edgeDist / 0.14f) * 0.35f;

                    Color c = Color.Lerp(basePaper, edgeWear, edgeFactor) - new Color(n1 + n2, n1 + n2, (n1 + n2) * 1.1f, 0f);

                    if (addFoldCrease)
                    {
                        float crease = Mathf.Exp(-Mathf.Pow((ny - 0.50f) * 48f, 2f)) * 0.11f;
                        c = Color.Lerp(c, edgeWear, crease);
                    }

                    if (sootCorners)
                    {
                        float corner = Mathf.Pow(Vector2.Distance(new Vector2(nx, ny), new Vector2(0.5f, 0.5f)) * 1.25f, 2.4f) * 0.45f;
                        c = Color.Lerp(c, Palette.TimberDark, Mathf.Clamp01(corner));
                    }

                    c.a = 1f;
                    px[y * w + x] = ClampColor(c);
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        private static float TearCurveNormalized(float ny)
        {
            return 0.50f + 0.022f * Mathf.Sin(ny * 14f) + 0.012f * Mathf.Cos(ny * 33f);
        }

        private static void DrawVectorString(Color32[] px, int w, int h, string text, int cx, int cy, float scale, float stroke, Color color)
        {
            if (string.IsNullOrEmpty(text))
                return;

            float glyphW = 58f * scale;
            float glyphH = 92f * scale;
            float spacing = 20f * scale;
            float totalW = text.Length * glyphW + (text.Length - 1) * spacing;
            float startX = cx - totalW * 0.5f;
            float baseY = cy - glyphH * 0.5f;

            for (int i = 0; i < text.Length; i++)
            {
                float gx = startX + i * (glyphW + spacing);
                DrawVectorGlyph(px, w, h, text[i], gx, baseY, glyphW, glyphH, stroke, color);
            }
        }

        private static void DrawVectorGlyph(Color32[] px, int w, int h, char ch, float x, float y, float gw, float gh, float stroke, Color color)
        {
            void Seg(float x0, float y0, float x1, float y1) =>
                DrawLine(px, w, h, x + x0 * gw, y + y0 * gh, x + x1 * gw, y + y1 * gh, stroke, color);

            switch (ch)
            {
                case '4':
                    Seg(0.75f, 0.04f, 0.75f, 0.96f);
                    Seg(0.75f, 0.96f, 0.14f, 0.34f);
                    Seg(0.14f, 0.34f, 0.94f, 0.34f);
                    break;
                case '1':
                    Seg(0.28f, 0.72f, 0.58f, 0.96f);
                    Seg(0.58f, 0.96f, 0.58f, 0.04f);
                    Seg(0.30f, 0.04f, 0.84f, 0.04f);
                    break;
                case '7':
                    Seg(0.14f, 0.94f, 0.88f, 0.94f);
                    Seg(0.88f, 0.94f, 0.32f, 0.04f);
                    Seg(0.40f, 0.48f, 0.76f, 0.48f);
                    break;
                case '0':
                    Seg(0.22f, 0.10f, 0.22f, 0.90f);
                    Seg(0.22f, 0.90f, 0.78f, 0.90f);
                    Seg(0.78f, 0.90f, 0.78f, 0.10f);
                    Seg(0.78f, 0.10f, 0.22f, 0.10f);
                    break;
                case '/':
                    Seg(0.20f, 0.06f, 0.82f, 0.94f);
                    break;
                case 'R':
                    Seg(0.20f, 0.04f, 0.20f, 0.96f);
                    Seg(0.20f, 0.96f, 0.76f, 0.96f);
                    Seg(0.76f, 0.96f, 0.76f, 0.52f);
                    Seg(0.76f, 0.52f, 0.20f, 0.52f);
                    Seg(0.42f, 0.52f, 0.82f, 0.04f);
                    break;
                case 'P':
                    Seg(0.20f, 0.04f, 0.20f, 0.96f);
                    Seg(0.20f, 0.96f, 0.76f, 0.96f);
                    Seg(0.76f, 0.96f, 0.76f, 0.52f);
                    Seg(0.76f, 0.52f, 0.20f, 0.52f);
                    break;
                case 'I':
                    Seg(0.50f, 0.04f, 0.50f, 0.96f);
                    Seg(0.26f, 0.96f, 0.74f, 0.96f);
                    Seg(0.26f, 0.04f, 0.74f, 0.04f);
                    break;
                case 'E':
                    Seg(0.22f, 0.04f, 0.22f, 0.96f);
                    Seg(0.22f, 0.96f, 0.80f, 0.96f);
                    Seg(0.22f, 0.50f, 0.68f, 0.50f);
                    Seg(0.22f, 0.04f, 0.80f, 0.04f);
                    break;
                case 'N':
                    Seg(0.20f, 0.04f, 0.20f, 0.96f);
                    Seg(0.20f, 0.96f, 0.80f, 0.04f);
                    Seg(0.80f, 0.04f, 0.80f, 0.96f);
                    break;
            }
        }

        private static void DrawLine(Color32[] px, int w, int h, float x0, float y0, float x1, float y1, float radius, Color color)
        {
            float dist = Vector2.Distance(new Vector2(x0, y0), new Vector2(x1, y1));
            int steps = Mathf.Max(2, Mathf.CeilToInt(dist * 1.5f));
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                DrawDisk(px, w, h, Mathf.Lerp(x0, x1, t), Mathf.Lerp(y0, y1, t), radius, color);
            }
        }

        private static void DrawDisk(Color32[] px, int w, int h, float cx, float cy, float radius, Color color)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(cx - radius - 1));
            int maxX = Mathf.Min(w - 1, Mathf.CeilToInt(cx + radius + 1));
            int minY = Mathf.Max(0, Mathf.FloorToInt(cy - radius - 1));
            int maxY = Mathf.Min(h - 1, Mathf.CeilToInt(cy + radius + 1));

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    float alpha = Mathf.Clamp01(radius + 0.5f - d) * color.a;
                    if (alpha <= 0f)
                        continue;

                    int idx = y * w + x;
                    Color dst = px[idx];
                    Color blended = Color.Lerp(dst, new Color(color.r, color.g, color.b, 1f), alpha);
                    blended.a = Mathf.Max(dst.a, alpha);
                    px[idx] = ClampColor(blended);
                }
            }
        }

        private static void FillRect(Color32[] px, int w, int h, int x0, int y0, int x1, int y1, Color color)
        {
            x0 = Mathf.Clamp(x0, 0, w - 1);
            x1 = Mathf.Clamp(x1, 0, w - 1);
            y0 = Mathf.Clamp(y0, 0, h - 1);
            y1 = Mathf.Clamp(y1, 0, h - 1);
            Color32 c = ClampColor(color);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    px[y * w + x] = c;
        }

        private static void DrawRectOutline(Color32[] px, int w, int h, int x0, int y0, int x1, int y1, float thick, Color color)
        {
            DrawLine(px, w, h, x0, y0, x1, y0, thick, color);
            DrawLine(px, w, h, x1, y0, x1, y1, thick, color);
            DrawLine(px, w, h, x1, y1, x0, y1, thick, color);
            DrawLine(px, w, h, x0, y1, x0, y0, thick, color);
        }

        private static float Hash(int x, int y, int seed)
        {
            int n = x * 374761393 + y * 668265263 + seed * 1274126177;
            n = (n ^ (n >> 13)) * 1274126177;
            return ((n ^ (n >> 16)) & 0x7fffffff) / (float)int.MaxValue;
        }

        private static Color32 ClampColor(Color c) =>
            new Color32(
                (byte)Mathf.Clamp(Mathf.RoundToInt(c.r * 255f), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(c.g * 255f), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(c.b * 255f), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(c.a * 255f), 0, 255));

        private static Texture2D CloneTexture(Texture2D src)
        {
            Texture2D copy = new Texture2D(src.width, src.height, src.format, false);
            copy.SetPixels32(src.GetPixels32());
            copy.Apply();
            return copy;
        }

        #endregion

        #region Mesh & Prefab Builders

        /// <summary>
        /// Builds a thin double-sided card mesh:
        /// Submesh 0 = Front (-Z), u=0 at -X, u=1 at +X.
        /// Submesh 1 = Back (+Z), u=0 at +X, u=1 at -X so flipping 180° around Y reads left-to-right!
        /// Submesh 2 = Rim.
        /// tornMode: 0 = flat rectangle, -1 = left half with torn right edge, +1 = right half with torn left edge.
        /// </summary>
        private static Mesh BuildDoubleSidedCardMesh(float hw, float hh, float hd, int tornMode)
        {
            Mesh mesh = new Mesh
            {
                name = "InspectCardMesh",
                subMeshCount = 3
            };

            const int rows = 24;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var frontTris = new List<int>();
            var backTris = new List<int>();
            var rimTris = new List<int>();

            float LeftX(float ny) => tornMode == 1 ? -hw + (TearCurveNormalized(ny) - 0.5f) * hw * 0.9f : -hw;
            float RightX(float ny) => tornMode == -1 ? hw + (TearCurveNormalized(ny) - 0.5f) * hw * 0.9f : hw;

            // Front (-Z) grid strips (2 verts per row)
            int frontBase = verts.Count;
            for (int r = 0; r <= rows; r++)
            {
                float ny = r / (float)rows;
                float y = Mathf.Lerp(-hh, hh, ny);
                verts.Add(new Vector3(LeftX(ny), y, -hd));
                verts.Add(new Vector3(RightX(ny), y, -hd));
                uvs.Add(new Vector2(0f, ny));
                uvs.Add(new Vector2(1f, ny));
            }
            for (int r = 0; r < rows; r++)
            {
                int i0 = frontBase + r * 2;
                frontTris.Add(i0);
                frontTris.Add(i0 + 2);
                frontTris.Add(i0 + 3);
                frontTris.Add(i0);
                frontTris.Add(i0 + 3);
                frontTris.Add(i0 + 1);
            }

            // Back (+Z) grid strips — mirrored X-to-U so 180-deg Y flip reads unmirrored left-to-right!
            int backBase = verts.Count;
            for (int r = 0; r <= rows; r++)
            {
                float ny = r / (float)rows;
                float y = Mathf.Lerp(-hh, hh, ny);
                verts.Add(new Vector3(RightX(ny), y, hd));
                verts.Add(new Vector3(LeftX(ny), y, hd));
                uvs.Add(new Vector2(0f, ny));
                uvs.Add(new Vector2(1f, ny));
            }
            for (int r = 0; r < rows; r++)
            {
                int i0 = backBase + r * 2;
                backTris.Add(i0);
                backTris.Add(i0 + 2);
                backTris.Add(i0 + 3);
                backTris.Add(i0);
                backTris.Add(i0 + 3);
                backTris.Add(i0 + 1);
            }

            // Rim along perimeter
            void AddRimQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int k = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                uvs.Add(Vector2.zero); uvs.Add(Vector2.up); uvs.Add(Vector2.one); uvs.Add(Vector2.right);
                rimTris.Add(k); rimTris.Add(k + 1); rimTris.Add(k + 2);
                rimTris.Add(k); rimTris.Add(k + 2); rimTris.Add(k + 3);
            }

            for (int r = 0; r < rows; r++)
            {
                float ny0 = r / (float)rows;
                float ny1 = (r + 1) / (float)rows;
                float y0 = Mathf.Lerp(-hh, hh, ny0);
                float y1 = Mathf.Lerp(-hh, hh, ny1);
                AddRimQuad(new Vector3(LeftX(ny0), y0, hd), new Vector3(LeftX(ny1), y1, hd),
                    new Vector3(LeftX(ny1), y1, -hd), new Vector3(LeftX(ny0), y0, -hd));
                AddRimQuad(new Vector3(RightX(ny0), y0, -hd), new Vector3(RightX(ny1), y1, -hd),
                    new Vector3(RightX(ny1), y1, hd), new Vector3(RightX(ny0), y0, hd));
            }
            AddRimQuad(new Vector3(LeftX(1f), hh, -hd), new Vector3(LeftX(1f), hh, hd),
                new Vector3(RightX(1f), hh, hd), new Vector3(RightX(1f), hh, -hd));
            AddRimQuad(new Vector3(LeftX(0f), -hh, hd), new Vector3(LeftX(0f), -hh, -hd),
                new Vector3(RightX(0f), -hh, -hd), new Vector3(RightX(0f), -hh, hd));

            // Curl the sheet gently across its height. Use the same deformation on both
            // faces and the rim so the edges remain closed when viewed from the side.
            for (int i = 0; i < verts.Count; i++)
            {
                Vector3 v = verts[i];
                float y = v.y / hh;
                float x = v.x / hw;
                float tip = Mathf.Pow(Mathf.Abs(y), 10f);
                v.z += hh * (0.022f * y * y + 0.016f * x * y + 0.025f * tip * x);
                v.x -= Mathf.Sign(x) * hw * (0.016f * tip + 0.004f * Mathf.Sin(17f * y + x));
                verts[i] = v;
            }
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(frontTris, 0);
            mesh.SetTriangles(backTris, 1);
            mesh.SetTriangles(rimTris, 2);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh SaveMeshAsset(string assetPath, Mesh mesh)
        {
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                UnityEngine.Object.DestroyImmediate(mesh);
                EditorUtility.SetDirty(existing);
                return existing;
            }

            AssetDatabase.CreateAsset(mesh, assetPath);
            return mesh;
        }

        private static Material CreateTexturedPaperMaterial(string matPath, Shader shader, string texPath)
        {
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            return LoadOrCreateMaterial(matPath, shader, tex, Color.white);
        }

        private static Material LoadOrCreateMaterial(string matPath, Shader shader, Texture2D mainTex, Color color)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }

            mat.SetColor("_BaseColor", color);
            mat.SetColor("_Color", color);
            if (mainTex != null)
            {
                mat.SetTexture("_BaseMap", mainTex);
                mat.mainTexture = mainTex;
            }
            mat.SetFloat("_Smoothness", 0.08f);
            mat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject CreateInspectCardPrefab(string prefabPath, Mesh mesh, Material frontMat, Material backMat, Material rimMat)
        {
            GameObject go = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
            try
            {
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterials = new[] { frontMat, backMat, rimMat };
                return PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        private static void WireLocalizedFrontTexture(GameObject prefab, string texKey, string fallbackPath)
        {
            string path = AssetDatabase.GetAssetPath(prefab);
            Texture2D fallback = AssetDatabase.LoadAssetAtPath<Texture2D>(fallbackPath);
            GameObject contents = PrefabUtility.LoadPrefabContents(path);
            try
            {
                MeshRenderer mr = contents.GetComponentInChildren<MeshRenderer>(true);
                LocalizedRendererTexture loc = EnsureComponent<LocalizedRendererTexture>(contents);
                loc.Configure(mr, texKey, fallback, "_BaseMap", 0);
                PrefabUtility.SaveAsPrefabAsset(contents, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        #endregion

        #region Helpers

        private static void SaveSpritePng(string assetPath, Texture2D tex, Vector4 border, FilterMode filterMode)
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
                importer.filterMode = filterMode;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.sRGBTexture = true;
                importer.SaveAndReimport();
            }
        }

        private static UnityEngine.UI.ScrollRect CreateScrollRect(RectTransform area, bool horizontal = false)
        {
            UnityEngine.UI.Image bg = area.gameObject.AddComponent<UnityEngine.UI.Image>();
            bg.color = Color.clear;
            bg.raycastTarget = true;
            UnityEngine.UI.ScrollRect scroll = area.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();
            scroll.horizontal = horizontal;
            scroll.vertical = !horizontal;
            scroll.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 36f;

            GameObject vpGo = CreateUiObject(area, "Viewport");
            RectTransform vpRect = vpGo.GetComponent<RectTransform>();
            StretchToParent(vpRect);
            vpGo.AddComponent<UnityEngine.UI.RectMask2D>();
            scroll.viewport = vpRect;

            GameObject contentGo = CreateUiObject(vpRect, "Content");
            RectTransform contentRect = contentGo.GetComponent<RectTransform>();
            contentRect.anchorMin = horizontal ? new Vector2(0.5f, 0f) : Vector2.up;
            contentRect.anchorMax = horizontal ? new Vector2(0.5f, 1f) : Vector2.one;
            contentRect.pivot = horizontal ? new Vector2(0.5f, 0.5f) : Vector2.up;
            contentRect.offsetMin = contentRect.offsetMax = Vector2.zero;
            var fitter = contentGo.AddComponent<UnityEngine.UI.ContentSizeFitter>();
            if (horizontal)
                fitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
            else
                fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = contentRect;
            return scroll;
        }

        private static GameObject CreateUiObject(Transform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static T EnsureComponent<T>(GameObject go) where T : Component =>
            go.TryGetComponent<T>(out var existing) ? existing : go.AddComponent<T>();

        private static TMP_Text ConfigureTmp(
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
            return tmp;
        }

        private static void ConfigureButtonColors(UnityEngine.UI.Button button)
        {
            button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            UnityEngine.UI.ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.Lerp(Color.white, Palette.AccentMemory, 0.35f);
            colors.selectedColor = Color.Lerp(Color.white, Palette.AccentMemory, 0.45f);
            colors.pressedColor = Color.Lerp(Color.white, Palette.TimberDark, 0.30f);
            colors.disabledColor = WithAlpha(Palette.FogMist, 0.40f);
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

        private static void SetLayerRecursively(GameObject go, int layer)
        {
            go.layer = layer;
            Transform t = go.transform;
            for (int i = 0; i < t.childCount; i++)
                SetLayerRecursively(t.GetChild(i).gameObject, layer);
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

        private static void SaveComposite(string outPath, Color32[] bgPixels, Color32[] uiPixels, int w, int h)
        {
            Color32[] composite = new Color32[w * h];
            for (int i = 0; i < composite.Length; i++)
            {
                Color32 bg = bgPixels[i];
                Color32 fg = uiPixels[i];
                float a = fg.a / 255f;
                float invA = 1f - a;
                composite[i] = new Color32(
                    (byte)Mathf.Clamp(Mathf.RoundToInt(fg.r * a + bg.r * invA), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(fg.g * a + bg.g * invA), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(fg.b * a + bg.b * invA), 0, 255),
                    255);
            }

            Texture2D outTex = new Texture2D(w, h, TextureFormat.RGB24, false);
            try
            {
                outTex.SetPixels32(composite);
                outTex.Apply();
                File.WriteAllBytes(outPath, outTex.EncodeToPNG());
                Debug.Log($"[InventoryInspectReview] Saved capture -> {outPath}");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(outTex);
            }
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

        #endregion
    }
}
