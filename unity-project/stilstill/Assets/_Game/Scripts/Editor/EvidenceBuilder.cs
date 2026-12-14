using System;
using System.IO;
using MistAndEcho.Core;
using MistAndEcho.Evidence;
using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MistAndEcho.Editor
{
    public static class EvidenceBuilder
    {
        const string Root = "Assets/_Game/";
        const string Data = Root + "ScriptableObjects/Evidence/";
        const string Events = Root + "ScriptableObjects/Events/";
        const string UI = Root + "Prefabs/UI/";
        const string Sandbox = Root + "Scenes/Sandbox_Test.unity";

        [MenuItem("Tools/Mist & Echo/Build Evidence (TASK-07)")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()))
                return;

            var scene = EditorSceneManager.OpenScene(Sandbox);
            if (!AssetDatabase.IsValidFolder(Data.TrimEnd('/')))
                AssetDatabase.CreateFolder(Root + "ScriptableObjects", "Evidence");

            var table = Load<LocalizedStringTableSO>(LocalizationTools.StringTablePath);
            LocalizationTools.PopulateEvidence(table);
            EditorUtility.SetDirty(table);
            var textures = Load<LocalizedTextureTableSO>(LocalizationTools.TextureTablePath);
            var changed = Asset<VoidEventChannelSO>(Events + "OnEvidenceInventoryChanged.asset");
            var combined = Asset<EvidenceEventChannelSO>(Events + "OnEvidenceCombined.asset");

            EvidenceItemSO Item(string id, EvidenceCategory category, string art, string note = null)
            {
                var item = Asset<EvidenceItemSO>(Data + "EV_" + id + ".asset");
                item.itemId = id;
                item.category = category;
                item.isKeyItem = category == EvidenceCategory.KeyItem;
                string prefix = note ?? "evidence." + id;
                item.titleKey = prefix + ".title";
                item.descriptionKey = prefix + ".body";
                if (!table.TryGet(item.titleKey, "ru", out item.title) ||
                    !table.TryGet(item.descriptionKey, "ru", out item.description))
                    throw new InvalidOperationException("Missing evidence translation: " + id);

                if (category == EvidenceCategory.Document)
                {
                    item.inspectTextureKey = "tex.burned_letter." + art;
                    textures.TryGetSprite(item.inspectTextureKey, "ru", out item.inspectSprite);
                }
                else
                    item.inspectSprite = MakeSprite(art);
                item.iconSprite = item.inspectSprite;
                EditorUtility.SetDirty(item);
                return item;
            }

            var lighter = Item("ColdLighter", EvidenceCategory.Keepsake, "Lighter");
            var first = Item("BurnedLetter_Part1", EvidenceCategory.Document, "part1", "note.burned_letter_1");
            var second = Item("BurnedLetter_Part2", EvidenceCategory.Document, "part2", "note.burned_letter_2");
            var letter = Item("BurnedLetter_Combined", EvidenceCategory.Document, "full");
            var left = Item("Photo_Ashwick_A", EvidenceCategory.PhotoFragment, "PhotoLeft");
            var right = Item("Photo_Ashwick_B", EvidenceCategory.PhotoFragment, "PhotoRight");
            var photo = Item("Photo_Ashwick_Full", EvidenceCategory.PhotoFragment, "Photo");
            var key = Item("Key_ShoreGate", EvidenceCategory.KeyItem, "Key");
            var attic = Item("Key_Attic", EvidenceCategory.KeyItem, "Key");
            var tower = Item("Key_TowerPath", EvidenceCategory.KeyItem, "Key");
            Pair(first, second, letter);
            Pair(left, right, photo);

            using (var player = new PrefabUtility.EditPrefabContentsScope(Root + "Prefabs/Player/Player.prefab"))
            {
                var go = player.prefabContentsRoot;
                if (!go.TryGetComponent<EvidenceInventory>(out var pocket))
                    pocket = go.AddComponent<EvidenceInventory>();
                pocket.startingItems = new[] { lighter, first };
                pocket.catalog = new[] { lighter, first, second, letter, left, right, photo, key, attic, tower };
                pocket.onInventoryChanged = changed;
                pocket.onCombined = combined;
            }

            var viewer = BuildViewer(combined);
            using (var hud = new PrefabUtility.EditPrefabContentsScope(UI + "PF_NarrativeHUD.prefab"))
            {
                var parent = hud.prefabContentsRoot.transform;
                if (!parent.GetComponentInChildren<EvidenceViewerUI>(true))
                    PrefabUtility.InstantiatePrefab(viewer, parent);
            }

            var old = GameObject.Find("Task07_Evidence");
            if (old)
                Object.DestroyImmediate(old);
            var stand = new GameObject("Task07_Evidence").transform;
            void Place(EvidenceItemSO item, float x, float z)
            {
                var pickup = Pickup(item);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(pickup, stand);
                instance.transform.position = new Vector3(x, 0.96f, z);
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
            }
            Place(second, -1.65f, 1.65f);
            Place(key, 1.65f, 1.65f);
            Place(left, 3.2f, 3.5f);
            Place(right, 5.2f, 3.5f);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene, Sandbox))
                throw new IOException("Failed to save Sandbox_Test");
            Debug.Log("TASK-07 built");
        }

        static T Load<T>(string path) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new FileNotFoundException(path);

        static T Asset<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }
            return asset;
        }

        static void Pair(EvidenceItemSO a, EvidenceItemSO b, EvidenceItemSO whole)
        {
            a.combinePartner = b;
            b.combinePartner = a;
            a.combinedResult = b.combinedResult = whole;
        }

        public static GameObject RebuildPickupPrefab(EvidenceItemSO item)
        {
            if (item == null)
                throw new ArgumentNullException(nameof(item));
            return Pickup(item);
        }

        static GameObject Pickup(EvidenceItemSO item)
        {
            var go = new GameObject("PF_Pickup_" + item.itemId);
            go.AddComponent<EvidencePickupInteractable>().evidenceItem = item;
            var hit = go.AddComponent<BoxCollider>();
            hit.isTrigger = true;
            hit.center = Vector3.zero;
            hit.size = new Vector3(0.65f, 0.65f, 0.45f);

            if (TryAttachCuratedModelVisual(go.transform, item.itemId))
            {
                go.transform.localScale = Vector3.one;
            }
            else
            {
                hit.size = new Vector3(0.65f, 0.65f, 0.25f);
                var art = go.AddComponent<SpriteRenderer>();
                art.sprite = item.iconSprite;
                art.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
                float scale = 0.48f / Mathf.Max(art.sprite.bounds.size.x, art.sprite.bounds.size.y);
                go.transform.localScale = Vector3.one * scale;
                hit.size /= scale;
            }

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, Data + go.name + ".prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        static bool TryAttachCuratedModelVisual(Transform parent, string itemId)
        {
            string props = Root + "Prefabs/Props/";
            string prefabPath;
            Vector3 localPos = Vector3.zero;
            Vector3 localEuler = Vector3.zero;
            float visualScale = 1f;

            switch (itemId)
            {
                case "Key_ShoreGate":
                case "Key_TowerPath":
                    prefabPath = props + "PF_RustyKey.prefab";
                    localPos = new Vector3(0f, -0.08f, 0f);
                    localEuler = new Vector3(-25f, 20f, 35f);
                    visualScale = 2.8f;
                    break;
                case "Key_Attic":
                    prefabPath = props + "PF_RustyKey_Attic.prefab";
                    localPos = new Vector3(0f, -0.08f, 0f);
                    localEuler = new Vector3(-25f, 20f, 35f);
                    visualScale = 2.8f;
                    break;
                case "ColdLighter":
                    prefabPath = props + "PF_ColdLighter.prefab";
                    visualScale = 3.0f;
                    break;
                case "BurnedLetter_Part1":
                    prefabPath = props + "PF_BurnedLetter_Part1.prefab";
                    visualScale = 1.0f;
                    break;
                case "BurnedLetter_Part2":
                    prefabPath = props + "PF_BurnedLetter_Part2.prefab";
                    visualScale = 1.0f;
                    break;
                default:
                    return false;
            }

            var modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (modelPrefab == null)
                return false;

            var visual = (GameObject)PrefabUtility.InstantiatePrefab(modelPrefab, parent);
            visual.name = "ModelVisual";
            visual.transform.localPosition = localPos;
            visual.transform.localRotation = Quaternion.Euler(localEuler);
            visual.transform.localScale = Vector3.one * visualScale;

            // Remove nested colliders so only the root trigger BoxCollider handles interaction rays.
            if (PrefabUtility.IsPartOfPrefabInstance(visual))
                PrefabUtility.UnpackPrefabInstance(visual, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (var col in visual.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(col);

            return true;
        }

        // The small pixel illustrations share the same palette as the scene.
        static Sprite MakeSprite(string art)
        {
            string path = Data + art + ".png";
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing)
                return existing;
            var tex = new Texture2D(96, 64);
            tex.SetPixels(new Color[96 * 64]);
            void Box(int x, int y, int width, int height, Color color)
            {
                for (int i = x; i < x + width; i++)
                    for (int j = y; j < y + height; j++)
                        tex.SetPixel(i, j, color);
            }

            if (art == "Key")
            {
                Box(25, 30, 55, 5, Palette.AccentWarm);
                Box(67, 21, 5, 9, Palette.AccentWarm);
                Box(75, 25, 5, 5, Palette.AccentWarm);
                for (int x = -13; x <= 13; x++)
                    for (int y = -13; y <= 13; y++)
                        if (x*x + y*y >= 64 && x*x + y*y <= 169)
                            tex.SetPixel(25+x, 32+y, Palette.AccentWarm);
                Box(39, 28, 4, 9, Palette.HeroSecondary);
            }
            else if (art == "Lighter")
            {
                Box(31, 5, 34, 54, Palette.FogMist);
                Box(34, 6, 6, 52, Palette.HeroSecondary);
                Box(59, 5, 6, 54, Palette.OvercastSky);
                Box(31, 39, 34, 2, Palette.TimberDark);
                Box(28, 36, 4, 8, Palette.AccentWarm);
                Box(43, 16, 11, 2, Palette.ShadowCool);
            }
            else
            {
                Box(0, 0, 96, 64, Palette.HeroSecondary);
                for (int x = 4; x < 92; x++)
                {
                    int hill = 22 + Mathf.RoundToInt(5 * Mathf.Sin(x * 0.1f));
                    Box(x, 8, 1, hill - 8, Palette.GroundMuted);
                    for (int y = hill; y < 60; y++)
                        tex.SetPixel(x, y, Color.Lerp(Palette.FogMist, Palette.OvercastSky, (y-hill)/38f));
                }
                Box(61, 20, 20, 13, Palette.TimberDark);
                for (int y = 0; y < 10; y++)
                    Box(58+y, 33+y, 26-2*y, 1, Palette.HeroPrimary);
                Box(65, 24, 4, 5, Palette.AccentWarm);
                Box(18, 12, 3, 41, Palette.HeroPrimary);
                Box(11, 47, 17, 2, Palette.HeroPrimary);
                Box(38, 19, 2, 22, Palette.TimberDark);
                Box(34, 38, 10, 1, Palette.TimberDark);
                for (int y = 0; y < 64; y++)
                {
                    int seam = 46 + y % 5;
                    if (art == "PhotoLeft")
                        Box(seam, y, 96-seam, 1, Color.clear);
                    if (art == "PhotoRight")
                        Box(0, y, seam, 1, Color.clear);
                }
            }
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
            return Load<Sprite>(path);
        }

        static RectTransform Rect(Transform parent, string name, float x = 0, float y = 0, float w = 1, float h = 1)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(x, y);
            rect.anchorMax = new Vector2(x+w, y+h);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        static Image Fill(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        static TMP_Text Label(RectTransform rect, float size, Color color)
        {
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = Load<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.raycastTarget = false;
            return text;
        }

        static ScrollRect Scroll(RectTransform area)
        {
            Fill(area, Color.clear);
            var scroll = area.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 38;
            scroll.viewport = Rect(area, "Viewport");
            scroll.viewport.gameObject.AddComponent<RectMask2D>();
            scroll.content = Rect(scroll.viewport, "Content", 0, 1, 1, 0);
            scroll.content.pivot = new Vector2(0, 1);
            scroll.content.gameObject.AddComponent<ContentSizeFitter>().verticalFit =
                ContentSizeFitter.FitMode.PreferredSize;
            return scroll;
        }

        static GameObject BuildViewer(EvidenceEventChannelSO combined)
        {
            var root = Rect(null, "PF_EvidenceViewerUI");
            var view = root.gameObject.AddComponent<EvidenceViewerUI>();
            view.overlay = Load<BoolEventChannelSO>(Events + "OnUIOverlayToggled.asset");
            view.controls = Load<InputActionAsset>(Root + "Scripts/Player/PlayerInputActions.inputactions");
            view.combined = combined;
            var panel = Rect(root, "Pocket");
            view.panel = panel.gameObject;
            var shade = Palette.ShadowCool;
            shade.a = 0.97f;
            Fill(panel, shade);
            Fill(Rect(panel, "Accent", .065f, .825f, .055f, .004f), Palette.AccentMemory);
            view.heading = Label(Rect(panel, "Heading", .065f, .84f, .32f, .11f), 54, Palette.HeroSecondary);
            Fill(Rect(panel, "Rule", .065f, .826f, .87f, .002f), Palette.OvercastSky);
            var close = Rect(panel, "Close", .69f, .85f, .245f, .08f);
            Fill(close, Palette.HeroPrimary);
            view.closeButton = close.gameObject.AddComponent<Button>();
            view.hint = Label(Rect(close, "Hint"), 26, Palette.HeroSecondary);
            view.hint.alignment = TextAlignmentOptions.Center;
            view.list = Scroll(Rect(panel, "Items", .065f, .09f, .32f, .69f));
            var layout = view.list.content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.spacing = 12;
            var slot = Rect(view.list.content, "Slot");
            slot.gameObject.AddComponent<LayoutElement>().preferredHeight = 106;
            Fill(slot, Palette.OvercastSky);
            view.slotTemplate = slot.gameObject.AddComponent<Button>();
            view.slotTemplate.targetGraphic = slot.GetComponent<Image>();
            var inset = Rect(slot, "Inset");
            inset.offsetMin = Vector2.one * 2;
            inset.offsetMax = Vector2.one * -2;
            Fill(inset, Palette.HeroPrimary);
            Fill(Rect(slot, "Icon", .025f, .12f, .18f, .76f), Color.white).preserveAspect = true;
            var name = Label(Rect(slot, "Name", .235f, .04f, .73f, .92f), 28, Palette.HeroSecondary);
            name.enableAutoSizing = true;
            name.fontSizeMin = 18;
            name.fontSizeMax = 28;
            slot.gameObject.SetActive(false);

            view.preview = Fill(Rect(panel, "Preview", .435f, .415f, .5f, .37f), Color.white);
            view.preview.preserveAspect = true;
            view.title = Label(Rect(panel, "Title", .435f, .335f, .5f, .075f), 36, Palette.AccentMemory);
            view.title.enableAutoSizing = true;
            view.title.fontSizeMin = 23;
            view.title.fontSizeMax = 36;
            view.details = Scroll(Rect(panel, "Details", .435f, .085f, .5f, .24f));
            view.description = Label(view.details.content, 26, Palette.HeroSecondary);
            view.description.alignment = TextAlignmentOptions.TopLeft;
            view.notification = Label(Rect(root, "Combination", .1f, .01f, .8f, .065f), 32, Palette.AccentMemory);
            view.notification.alignment = TextAlignmentOptions.Center;
            view.notification.gameObject.SetActive(false);
            panel.gameObject.SetActive(false);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root.gameObject, UI + root.name + ".prefab");
            Object.DestroyImmediate(root.gameObject);
            return prefab;
        }
    }
}