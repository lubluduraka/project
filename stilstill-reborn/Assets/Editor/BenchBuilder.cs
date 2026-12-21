using System;
using System.Linq;
using MistAndEcho.Core;
using MistAndEcho.Evidence;
using MistAndEcho.Interaction;
using MistAndEcho.Narrative;
using MistAndEcho.Player;
using MistAndEcho.Puzzles;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

public static class BenchBuilder
{
    const string ScenePath = "Assets/Scenes/MechanicsLab.unity";
    static T Asset<T>(string name) where T : Object => AssetDatabase.FindAssets(name, new[]{"Assets/_Game"})
        .Select(AssetDatabase.GUIDToAssetPath).Where(p => System.IO.Path.GetFileNameWithoutExtension(p) == name)
        .Select(AssetDatabase.LoadAssetAtPath<T>).Single(o => o);

    static GameObject Shape(string label, PrimitiveType type, Vector3 position, Vector3 scale)
    {
        var obj = GameObject.CreatePrimitive(type);
        obj.name = label;
        obj.transform.position = position;
        obj.transform.localScale = scale;
        return obj;
    }

    public static void Build()
    {
        if (System.IO.File.Exists(ScenePath)) throw new InvalidOperationException("Scene already exists");
        if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var light = new GameObject("Directional Light").AddComponent<Light>();
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(55,-30,0);
        light.shadows = LightShadows.Soft;
        var camera = new GameObject("Main Camera").AddComponent<Camera>();
        camera.tag = "MainCamera";
        camera.gameObject.AddComponent<AudioListener>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.32f,.35f,.38f);
        camera.transform.SetPositionAndRotation(new Vector3(0,4,-5), Quaternion.Euler(29,0,0));
        Shape("Floor", PrimitiveType.Cube, new Vector3(4.5f,-.2f,0), new Vector3(23,.4f,15));
        var player = new GameObject("Player");
        player.tag = "Player";
        player.transform.position = Vector3.up * .05f;
        var body = Shape("Capsule", PrimitiveType.Capsule, Vector3.up, new Vector3(.8f,.9f,.8f));
        Object.DestroyImmediate(body.GetComponent<Collider>());
        body.transform.SetParent(player.transform, false);
        var cc = player.AddComponent<CharacterController>();
        cc.minMoveDistance = 0;
        cc.radius = .4f;
        cc.height = 1.8f;
        cc.center = Vector3.up * .9f;
        var mover = player.AddComponent<ThirdPersonMover>();
        var controls = Asset<InputActionAsset>("PlayerInputActions");
        var actions = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(controls)).OfType<InputActionReference>();
        InputActionReference Bind(string key) => actions.First(a => a.action == controls.FindAction("Player/" + key, true));
        mover.ConfigureInputActions(Bind("Move"), Bind("Sprint"), Bind("Interact"));
        mover.SetCameraTransform(camera.transform);
        var overlay = Asset<BoolEventChannelSO>("OnUIOverlayToggled");
        mover.SetUIOverlayChannel(overlay);
        var sensor = player.AddComponent<InteractionSensor>();
        sensor.SetPlayerMover(mover);
        sensor.SetCameraTransform(camera.transform);
        sensor.ConfigureChannels(overlay, Asset<InteractionPromptEventChannelSO>("OnInteractionPromptChanged"));
        var flash = player.AddComponent<MemoryFlashController>();
        flash.controls = controls;
        flash.overlay = overlay;
        flash.onMemoryFlashTriggered = Asset<VoidEventChannelSO>("OnMemoryFlashTriggered");
        var lab = new GameObject("Mechanics Lab");
        var spawn = new GameObject("Spawn").transform;
        spawn.position = player.transform.position;
        lab.AddComponent<OutOfBoundsRespawn>().Configure(spawn, cc);
        lab.AddComponent<DialogueManager>().Configure(null, overlay);
        var bench = lab.AddComponent<BenchController>();
        bench.overlay = overlay;
        bench.view = camera;
        bench.pocket = player.AddComponent<EvidenceInventory>();
        EvidenceItemSO Item(string id, string title)
        {
            var item = ScriptableObject.CreateInstance<EvidenceItemSO>();
            item.itemId = id;
            item.title = title;
            AssetDatabase.CreateAsset(item, "Assets/Lab/" + id + ".asset");
            return item;
        }
        var a = Item("part-a", "Деталь A");
        var b = Item("part-b", "Деталь B");
        var key = Item("key", "Ключ");
        a.combinePartner = b;
        b.combinePartner = a;
        a.combinedResult = b.combinedResult = key;
        EditorUtility.SetDirty(a);
        EditorUtility.SetDirty(b);
        bench.pocket.catalog = new[]{a,b,key};
        var anchor = new GameObject("Q • Память");
        anchor.transform.position = new Vector3(0, .8f, 2.4f);
        bench.memory = anchor.AddComponent<MemoryAnchor>();
        bench.memory.mode = MemoryAnchorMode.Local;
        bench.memory.anchorId = "test";
        var layer = anchor.AddComponent<MemoryPastLayer>();
        layer.anchor = bench.memory;
        var current = Shape("Present", PrimitiveType.Sphere, anchor.transform.position, Vector3.one * 1.6f);
        var past = Shape("Past", PrimitiveType.Cube, anchor.transform.position, Vector3.one * 1.6f);
        Object.DestroyImmediate(current.GetComponent<Collider>());
        past.SetActive(false);
        layer.presentObjectsToHide = new[]{current};
        layer.pastObjects = new[]{past};
        bench.pickup = Shape("Деталь A", PrimitiveType.Cube, new Vector3(3,.45f,2.4f), new Vector3(.85f,.9f,.55f)).AddComponent<EvidencePickupInteractable>();
        bench.pickup.evidenceItem = a;
        bench.box = Shape("Код • 417", PrimitiveType.Cube, new Vector3(6,.55f,2.4f), new Vector3(1.4f,1.1f,1)).AddComponent<CipherBoxPuzzle>();
        bench.box.requested = Asset<CipherBoxEventChannelSO>("OnCipherBoxRequested");
        bench.box.rewardEvidence = b;
        var pivot = new GameObject("Hinge").transform;
        pivot.position = new Vector3(8,0,2.4f);
        bench.door = Shape("Замок", PrimitiveType.Cube, new Vector3(9,1,2.4f), new Vector3(2,2,.2f)).AddComponent<KeyLockInteractable>();
        bench.door.transform.SetParent(pivot,true);
        bench.door.doorPivot = pivot;
        bench.door.requiredKey = key;
        if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new InvalidOperationException("Cannot save scene");
        EditorBuildSettings.scenes = new[]{new EditorBuildSettingsScene(ScenePath,true)};
        AssetDatabase.SaveAssets();
        Debug.Log("REBORN SCENE BUILT");
    }
}
