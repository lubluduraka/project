using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Собирает места режиссёрской версии из моделей Tools/Art/DirectorsCut.
/// Каждое место живёт под своим корнем, старые сцены не пересобираются.
/// </summary>
public static partial class DirectorBuild
{
    const string Source = "Tools/Art/DirectorsCut/";
    const string Home = "Assets/_Game/Data/Director/";
    const string Mats = "Assets/_Game/Data/Chapter01/Materials/";

    [MenuItem("Tools/Veil/Режиссёрская версия/1. Импорт моделей")]
    public static string Import()
    {
        Directory.CreateDirectory(Home + "Models");
        Directory.CreateDirectory(Home + "Textures");
        int copied = 0;
        void Copy(string from, string to)
        {
            if (File.Exists(to) && File.GetLastWriteTimeUtc(to) >= File.GetLastWriteTimeUtc(from)) return;
            File.Copy(from, to, true);
            copied++;
        }
        foreach (var file in Directory.GetFiles(Source + "Export", "*.fbx")) Copy(file, Home + "Models/" + Path.GetFileName(file));
        foreach (var file in Directory.GetFiles(Source + "Tex", "*.png")) Copy(file, Home + "Textures/" + Path.GetFileName(file));
        AssetDatabase.Refresh();
        foreach (var path in AssetDatabase.FindAssets("t:Texture2D", new[] { Home + "Textures" }).Select(AssetDatabase.GUIDToAssetPath))
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            bool decal = path.Contains("Decal_");
            if (importer.anisoLevel == 9 && importer.wrapMode == (decal ? TextureWrapMode.Clamp : TextureWrapMode.Repeat)) continue;
            importer.anisoLevel = 9;
            importer.wrapMode = decal ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = true;
            importer.mipMapBias = -.4f;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
        }
        Paint("Veil_Concrete", "#8E9290", "Concrete", .62f, .018f, .10f);
        Paint("Veil_Tile", "#8C8779", "Lino", 1.25f, .005f, .34f);
        Paint("Veil_Rust", "#A9B0AB", "Painted", .62f, .006f, .30f);
        Paint("Veil_BlueBike", "#7FA3C4", "Painted", .5f, .003f, .30f);
        Paint("Veil_Tube", "#E6F4EA", null, 0, 0, 0, 1.15f);
        var memory = Material("Veil_Memory", "Stilstill/VeilMemory");
        memory.SetFloat("_Amber", .5f); memory.SetFloat("_Fade", .34f); memory.SetFloat("_Sway", .008f);
        foreach (var file in Directory.GetFiles(Home + "Textures", "Decal_*.png"))
        {
            string key = Path.GetFileNameWithoutExtension(file);
            Paint(key, "#EDE9DF", key, 0, 0, .04f, key.Contains("Sign") || key.Contains("Door") ? 0 : .05f, Home + "Materials/");
        }
        AssetDatabase.SaveAssets();
        foreach (var path in AssetDatabase.FindAssets("t:Model", new[] { Home + "Models" }).Select(AssetDatabase.GUIDToAssetPath)) Model(path);
        return "copied " + copied;
    }

    static Material Material(string name, string shader, string folder = Mats)
    {
        Directory.CreateDirectory(folder);
        string path = folder + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!mat) { mat = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(mat, path); }
        mat.shader = Shader.Find(shader);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Material Paint(string name, string tint, string texture, float tiles, float relief, float sheen, float glow = 0, string folder = Mats)
    {
        var mat = Material(name, tiles > 0 ? "Stilstill/VeilMatteTiled" : "Stilstill/VeilMatte", folder);
        ColorUtility.TryParseHtmlString(tint, out var c);
        mat.color = c;
        if (texture != null) mat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Home + "Textures/" + texture + ".png");
        mat.SetFloat("_Tiles", tiles); mat.SetFloat("_Relief", relief); mat.SetFloat("_Sheen", sheen); mat.SetFloat("_Glow", glow);
        return mat;
    }

    static void Model(string path)
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        bool changed = false;
        if (!importer.bakeAxisConversion || importer.importAnimation || importer.materialImportMode != ModelImporterMaterialImportMode.ImportStandard)
        {
            importer.bakeAxisConversion = true;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importCameras = importer.importLights = false;
            importer.importBlendShapes = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.None;
            importer.isReadable = true;
            importer.indexFormat = ModelImporterIndexFormat.Auto;
            importer.SaveAndReimport();
            changed = true;
        }
        var map = importer.GetExternalObjectMap();
        foreach (var mat in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>())
        {
            var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), mat.name);
            if (map.TryGetValue(id, out var old) && old) continue;
            var mine = AssetDatabase.LoadAssetAtPath<Material>(Mats + mat.name + ".mat");
            if (!mine) mine = AssetDatabase.LoadAssetAtPath<Material>(Home + "Materials/" + mat.name + ".mat");
            if (!mine) { Debug.LogError(path + ": нет материала " + mat.name); continue; }
            importer.AddRemap(id, mine);
            changed = true;
        }
        if (changed) importer.SaveAndReimport();
    }

    // ---- Помощники сборки ---------------------------------------------------------------------
    [System.Serializable] class Block { public string tag; public float[] c, s; }
    [System.Serializable] class Blocks { public Block[] items; }

    static Transform Root(string name, Vector3 at, float yaw = 0)
    {
        var scene = EditorSceneManager.GetActiveScene();
        foreach (var go in scene.GetRootGameObjects()) if (go.name == name) Object.DestroyImmediate(go);
        var root = new GameObject(name).transform;
        root.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
        return root;
    }

    static Transform Place(string model, Transform parent, Vector3 at = default, float yaw = 0, string name = null)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Home + "Models/" + model + ".fbx");
        var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        go.name = name ?? model;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = at;
        go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        return go.transform;
    }

    /// Блендер (восток, север, вверх) → локаль корня.
    static Vector3 L(float x, float y, float z) => new(x, z, y);

    static Transform Part(Transform root, string name)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
        throw new System.Exception("Нет детали " + name);
    }

    static void Solids(Transform root, string json, string material)
    {
        var data = JsonUtility.FromJson<Blocks>("{\"items\":" + json + "}");
        var owner = new GameObject("Solids").transform;
        owner.SetParent(root, false);
        foreach (var b in data.items) Solid(owner, b.tag, L(b.c[0], b.c[1], b.c[2]), L(b.s[0], b.s[1], b.s[2]), b.tag is "desk" or "bench" or "table" or "chair" ? "Wood" : material);
    }

    static BoxCollider Solid(Transform parent, string name, Vector3 at, Vector3 size, string surface = "Stone", float yaw = 0)
    {
        var box = new GameObject(name).AddComponent<BoxCollider>();
        box.transform.SetParent(parent, false);
        box.transform.localPosition = at;
        box.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        box.size = size;
        box.sharedMaterial = Surface(surface);
        return box;
    }

    static PhysicsMaterial Surface(string key)
    {
        foreach (var guid in AssetDatabase.FindAssets(key + " t:PhysicsMaterial"))
        {
            var mat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(AssetDatabase.GUIDToAssetPath(guid));
            if (mat.name.Contains(key)) return mat;
        }
        return null;
    }

    static Light Lamp(Transform parent, string name, Vector3 at, string tint, float power, float range, bool shadows = false)
    {
        var lamp = new GameObject(name).AddComponent<Light>();
        lamp.transform.SetParent(parent, false);
        lamp.transform.localPosition = at;
        lamp.type = LightType.Point;
        ColorUtility.TryParseHtmlString(tint, out var c);
        lamp.color = c;
        lamp.intensity = power;
        lamp.range = range;
        lamp.shadows = shadows ? LightShadows.Soft : LightShadows.None;
        lamp.shadowStrength = .8f;
        lamp.shadowBias = .02f;
        lamp.shadowNormalBias = .1f;
        return lamp;
    }

    static void Shadowless(Transform root, params string[] keys)
    {
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            if (keys.Any(k => r.name.StartsWith(k))) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    static void Save() => EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
}
