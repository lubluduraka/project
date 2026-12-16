using System;
using System.IO;
using System.Linq;
using MistAndEcho.Core;
using MistAndEcho.Evidence;
using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using MistAndEcho.Player;
using MistAndEcho.Puzzles;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MistAndEcho.Editor
{
    public static class PuzzleBuilder
    {
        const string Root = "Assets/_Game/";
        const string Folder = Root + "Prefabs/Puzzles/";
        const string Events = Root + "ScriptableObjects/Events/";
        const string Data = Root + "ScriptableObjects/Evidence/";
        const string UI = Root + "Prefabs/UI/";
        const string Sandbox = Root + "Scenes/Sandbox_Test.unity";

        [MenuItem("Tools/Mist & Echo/Build Puzzles (TASK-08)")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()))
                return;
            var scene = EditorSceneManager.OpenScene(Sandbox);
            var player = Object.FindAnyObjectByType<ThirdPersonMover>();
            var fisherman = GameObject.Find("NPC_ShoreFisherman_Test");
            if (!player || !fisherman)
                throw new InvalidOperationException("Sandbox requires a player and fisherman.");

            AddTranslations();
            var overlay = Load<BoolEventChannelSO>(Events + "OnUIOverlayToggled.asset");
            var request = Channel<CipherBoxEventChannelSO>("OnCipherBoxRequested");
            var triggered = Channel<VoidEventChannelSO>("OnMemoryFlashTriggered");
            var ui = BuildUI(request, overlay);
            using (var hud = new PrefabUtility.EditPrefabContentsScope(UI + "PF_NarrativeHUD.prefab"))
            {
                if (!hud.prefabContentsRoot.GetComponentInChildren<CipherBoxUI>(true))
                    PrefabUtility.InstantiatePrefab(ui, hud.prefabContentsRoot.transform);
            }

            var previous = GameObject.Find("Task08_Puzzles");
            if (previous)
                Object.DestroyImmediate(previous);
            var stand = new GameObject("Task08_Puzzles").transform;

            GameObject Place(GameObject prefab, Vector3 position)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, stand);
                instance.transform.position = position;
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
                return instance;
            }

            Place(BuildBox(request), new Vector3(0, .8f, 3.5f));
            var plinth = Shape(stand, "Plinth", new Vector3(0,.4f,3.5f), new Vector3(1,.8f,.75f), "TimberDark");
            plinth.transform.SetAsFirstSibling();
            Place(Load<GameObject>(Data + "PF_Pickup_Key_ShoreGate.prefab"), new Vector3(2, 1, 1.7f));
            var door = Place(BuildDoor(), new Vector3(4, 0, 3.5f)).GetComponent<KeyLockInteractable>();
            var anchor = BuildAnchor();
            var near = Place(anchor, fisherman.transform.position + Vector3.right).GetComponent<MemoryAnchor>();
            near.anchorId = "fisherman";
            near.triggerOnceOnEntry = true;
            near.whisperKey = "memory.shore";
            PrefabUtility.RecordPrefabInstancePropertyModifications(near);
            var far = Place(anchor, new Vector3(18, 0, 24)).GetComponent<MemoryAnchor>();
            far.anchorId = "fog";
            far.whisperKey = "memory.fog";
            PrefabUtility.RecordPrefabInstancePropertyModifications(far);
            UnityEventTools.AddBoolPersistentListener(door.onUnlocked, near.SetAnchorActive, false);
            PrefabUtility.RecordPrefabInstancePropertyModifications(door);

            if (!player.TryGetComponent<MemoryFlashController>(out var controller))
                controller = player.gameObject.AddComponent<MemoryFlashController>();
            controller.controls = Load<InputActionAsset>(Root + "Scripts/Player/PlayerInputActions.inputactions");
            controller.overlay = overlay;
            controller.onMemoryFlashTriggered = triggered;
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene, Sandbox))
                throw new IOException("Unable to save sandbox");
            Debug.Log("TASK-08 built");
        }

        static T Load<T>(string path) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new FileNotFoundException(path);

        static T Channel<T>(string name) where T : ScriptableObject
        {
            string path = Events + name + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }
            return asset;
        }

        static void AddTranslations()
        {
            var table = Load<LocalizedStringTableSO>(LocalizationTools.StringTablePath);
            void Add(string key, string ru, string en)
            {
                table.SetEntry(key, "ru", ru);
                table.SetEntry(key, "en", en);
            }
            Add("cipher.open", "Осмотреть шкатулку", "Inspect box");
            Add("cipher.title", "Шкатулка с шифром", "Combination lock");
            Add("cipher.confirm", "[E]   Проверить", "[E]   Check");
            Add("cipher.close", "[Esc]   Закрыть", "[Esc]   Close");
            Add("cipher.hint", "A / D   Выбрать     •     W / S   Изменить", "A / D   Select     •     W / S   Change");
            Add("lock.hint", "Ключ остался у сарая на берегу.", "The key is by the shed on the shore.");
            Add("lock.pending", "Проверить калитку", "Check the gate");
            Add("lock.open", "Отпереть ключом", "Unlock with key");
            Add("lock.closed", "Открыть (нужен ключ)", "Open (key needed)");
            Add("memory.shore", "У огня сидит рыбак. Он помнит меня...", "The fisherman by the fire remembers me...");
            Add("memory.fog", "За холмом ещё виден свет...", "A light still shines beyond the hill...");
            EditorUtility.SetDirty(table);
        }

        static Material Mat(string name) => Load<Material>(Root + "Art/Materials/M_" + name + ".mat");

        static GameObject Shape(Transform parent, string name, Vector3 position, Vector3 size, string material)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = size;
            part.GetComponent<Renderer>().sharedMaterial = Mat(material);
            return part;
        }

        static GameObject Save(GameObject go, string folder = Folder)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, folder + go.name + ".prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        static GameObject BuildBox(CipherBoxEventChannelSO request)
        {
            var root = new GameObject("PF_CipherBox_Puzzle");
            var box = root.AddComponent<CipherBoxPuzzle>();
            box.requested = request;
            box.rewardEvidence = Load<EvidenceItemSO>(Data + "EV_BurnedLetter_Part2.asset");
            var art = Object.Instantiate(Load<GameObject>(Root + "Art/Models/Props/SM_CipherBox.fbx"), root.transform);
            art.name = "CipherBox";
            var pivot = new GameObject("LidPivot").transform;
            pivot.SetParent(art.transform, false);
            var lid = art.GetComponentsInChildren<Renderer>().Single(r => r.name == "CipherBox_Lid");
            pivot.position = new Vector3(0, lid.bounds.min.y, lid.bounds.min.z);
            pivot.rotation = Quaternion.identity;
            lid.transform.SetParent(pivot, true);
            box.lidPivot = pivot;
            art.transform.Rotate(Vector3.up, 180, Space.World);
            art.transform.localScale *= 1.8f;
            var hit = root.AddComponent<BoxCollider>();
            hit.center = Vector3.up * .16f;
            hit.size = new Vector3(.74f, .34f, .52f);
            return Save(root);
        }

        static GameObject BuildDoor()
        {
            var go = new GameObject("PF_KeyLockDoor");
            var door = go.AddComponent<KeyLockInteractable>();
            door.requiredKey = Load<EvidenceItemSO>(Data + "EV_Key_ShoreGate.asset");
            door.doorPivot = new GameObject("Hinge").transform;
            door.doorPivot.SetParent(go.transform, false);
            door.doorPivot.localPosition = Vector3.left * .9f;
            Shape(door.doorPivot, "Leaf", new Vector3(.9f,1,0), new Vector3(1.8f,2,.12f), "TimberDark");
            Shape(door.doorPivot, "Latch", new Vector3(1.55f,1,-.09f), new Vector3(.15f,.2f,.07f), "AccentWarm_Emissive");
            return Save(go);
        }

        static GameObject BuildAnchor()
        {
            var go = new GameObject("PF_MemoryAnchor");
            var anchor = go.AddComponent<MemoryAnchor>();
            var trigger = go.AddComponent<SphereCollider>();
            trigger.radius = 2;
            trigger.isTrigger = true;
            var glow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(glow.GetComponent<Collider>());
            glow.name = "Echo";
            glow.GetComponent<Renderer>().sharedMaterial = Mat("AccentMemory_Emissive");
            glow.transform.SetParent(go.transform, false);
            glow.transform.localPosition = Vector3.up * 1.7f;
            glow.SetActive(false);
            anchor.glow = glow.transform;
            var light = new GameObject("Pulse").AddComponent<Light>();
            light.transform.SetParent(go.transform, false);
            light.transform.localPosition = glow.transform.localPosition;
            light.type = LightType.Point;
            light.range = 5;
            light.color = Palette.AccentMemory;
            light.enabled = false;
            anchor.pulseLight = light;
            return Save(go);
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


        static Button ButtonAt(RectTransform rect, Color color, string caption)
        {
            var background = Fill(rect, color);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            var label = Label(Rect(rect, "Caption"), 28, Palette.HeroSecondary);
            label.alignment = TextAlignmentOptions.Center;
            label.text = caption;
            return button;
        }

        static GameObject BuildUI(CipherBoxEventChannelSO request, BoolEventChannelSO overlay)
        {
            var root = Rect(null, "PF_CipherBoxUI");
            var ui = root.gameObject.AddComponent<CipherBoxUI>();
            ui.requested = request;
            ui.overlay = overlay;
            var shade = Rect(root, "Backdrop");
            ui.panel = shade.gameObject;
            var color = Palette.ShadowCool;
            color.a = .8f;
            Fill(shade, color);
            var frame = Rect(shade, "Frame", .24f, .18f, .52f, .64f);
            ui.frame = Fill(frame, Palette.TimberDark);
            var card = Rect(frame, "Lock");
            card.offsetMin = Vector2.one * 4;
            card.offsetMax = Vector2.one * -4;
            Fill(card, Palette.ShadowCool);
            ui.title = Label(Rect(card, "Heading", .07f, .8f, .86f, .16f), 48, Palette.HeroSecondary);
            ui.title.alignment = TextAlignmentOptions.Center;
            var row = Rect(card, "Wheels", .06f, .35f, .88f, .41f);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 22;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;
            ui.dials = new CipherDial[4];
            for (int i = 0; i < 4; i++)
            {
                var cell = Rect(row, "Dial" + i);
                cell.gameObject.AddComponent<LayoutElement>().preferredWidth = 160;
                var dial = cell.gameObject.AddComponent<CipherDial>();
                dial.border = Fill(cell, Palette.OvercastSky);
                var inner = Rect(cell, "Face");
                inner.offsetMin = Vector2.one * 3;
                inner.offsetMax = Vector2.one * -3;
                Fill(inner, Palette.HeroPrimary);
                dial.up = ButtonAt(Rect(inner, "Up", 0,.76f,1,.24f), Palette.TimberDark, "▲");
                dial.down = ButtonAt(Rect(inner, "Down", 0,0,1,.24f), Palette.TimberDark, "▼");
                dial.digit = Label(Rect(inner, "Number", 0,.24f,1,.52f), 85, Palette.HeroSecondary);
                dial.digit.alignment = TextAlignmentOptions.Center;
                ui.dials[i] = dial;
            }
            ui.hint = Label(Rect(card, "Controls", .04f, .22f, .92f, .105f), 25, Palette.HeroSecondary);
            ui.hint.alignment = TextAlignmentOptions.Center;
            ui.close = ButtonAt(Rect(card, "Close", .15f, .065f, .33f, .13f), Palette.HeroPrimary, "");
            ui.confirm = ButtonAt(Rect(card, "Check", .52f, .065f, .33f, .13f), Palette.OvercastSky, "");
            shade.gameObject.SetActive(false);
            return Save(root.gameObject, UI);
        }
    }
}