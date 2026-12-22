using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Предпросмотр сам очищает список ресурсов перед каждой генерацией.
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public static class RuralRoadBlockoutPreview
{
    const string OutputDir = @"C:\Users\Volkraft\.gemini\antigravity\brain\8e3db40a-e40f-4b42-a526-57aa7bd6f41a";
    const int ShotWidth = 1280;
    const int ShotHeight = 720;

    static readonly Color ColSlateSky = Hex("#929396");
    static readonly Color ColMistFog = Hex("#B4B4B8");
    static readonly Color ColEarth = Hex("#4F473A");
    static readonly Color ColEarthRut = Hex("#332C24");
    static readonly Color ColEarthRocky = Hex("#5D554B");
    static readonly Color ColGrassOlive = Hex("#55533E");
    static readonly Color ColGrassDark = Hex("#3F3E2E");
    static readonly Color ColGrassStraw = Hex("#766D50");
    static readonly Color ColWood = Hex("#5A5349");
    static readonly Color ColWoodAsh = Hex("#6F6B64");
    static readonly Color ColRoofDark = Hex("#433E38");
    static readonly Color ColBurlap = Hex("#BEB7AA");
    static readonly Color ColCrowBlack = Hex("#141517");
    static readonly Color ColHatDark = Hex("#2B2927");
    static readonly Color ColRope = Hex("#7A6E58");
    static readonly Color ColCoat = Hex("#4D4A38");
    static readonly Color ColStone = Hex("#696763");
    static readonly Color ColMetal = Hex("#595C60");

    static Shader sMatte;
    static Shader sCutout;
    static Shader sSky;

    static readonly List<UnityEngine.Object> TempResources = new List<UnityEngine.Object>();

    static Color Hex(string hex)
    {
        if (ColorUtility.TryParseHtmlString(hex, out var c)) return c;
        return Color.magenta;
    }

    static T Track<T>(T obj) where T : UnityEngine.Object
    {
        TempResources.Add(obj);
        return obj;
    }

    [MenuItem("Stilstill/Preview/Open Rural Road Blockout")]
    public static void OpenInEditor()
    {
        TempResources.Clear();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cam = BuildScene();
        cam.transform.SetPositionAndRotation(
            new Vector3(-1.0f, TerrainHeight(-1.0f, 0.8f) + 1.65f, 0.8f),
            Quaternion.LookRotation(new Vector3(1.2f, 2.55f, 34.0f) - new Vector3(-1.0f, TerrainHeight(-1.0f, 0.8f) + 1.65f, 0.8f), Vector3.up));
        cam.fieldOfView = 52f;
        Debug.Log("RURAL BLOCKOUT OPENED IN EDITOR");
    }

    [MenuItem("Stilstill/Preview/Capture Preview Shots")]
    public static void CapturePreviewShots()
    {
        TempResources.Clear();
        Directory.CreateDirectory(OutputDir);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cam = BuildScene();

        float startY = TerrainHeight(-1.6f, 0.2f) + 1.82f;
        CaptureShot(cam, "blockout_01_establishing.png",
            new Vector3(-1.6f, startY, 0.2f),
            new Vector3(1.1f, 2.55f, 34.0f),
            54f);

        float scX = 3.5f, scZ = 11.2f;
        float scGround = TerrainHeight(scX, scZ);
        CaptureShot(cam, "blockout_02_scarecrow_closeup.png",
            new Vector3(1.05f, TerrainHeight(1.05f, 7.1f) + 1.55f, 7.1f),
            new Vector3(scX + 0.12f, scGround + 1.58f, scZ),
            44f);

        float fhX = 12.5f, fhZ = 41.5f;
        float fhGround = TerrainHeight(fhX, fhZ);
        CaptureShot(cam, "blockout_03_farmhouse_closeup.png",
            new Vector3(6.8f, TerrainHeight(6.8f, 26.8f) + 2.1f, 26.8f),
            new Vector3(fhX + 0.1f, fhGround + 3.0f, fhZ),
            48f);

        CaptureShot(cam, "blockout_04_elevated_layout.png",
            new Vector3(-12.5f, 12.5f, -5.0f),
            new Vector3(4.5f, 2.0f, 28.0f),
            52f);

        Debug.Log("RURAL BLOCKOUT CAPTURE PASS");
    }

    static void CaptureShot(Camera cam, string filename, Vector3 pos, Vector3 target, float fov)
    {
        cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(target - pos, Vector3.up));
        cam.fieldOfView = fov;

        // Keep sky dome centered on camera so horizon never skews
        var sky = GameObject.Find("SkyDome");
        if (sky) sky.transform.position = pos;

        var rt = new RenderTexture(ShotWidth, ShotHeight, 24, RenderTextureFormat.ARGB32);
        rt.filterMode = FilterMode.Point;
        var prevActive = RenderTexture.active;
        var prevTarget = cam.targetTexture;

        cam.targetTexture = rt;
        RenderTexture.active = rt;
        cam.Render();

        var tex = new Texture2D(ShotWidth, ShotHeight, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, ShotWidth, ShotHeight), 0, 0);
        tex.Apply();

        cam.targetTexture = prevTarget;
        RenderTexture.active = prevActive;
        rt.Release();
        UnityEngine.Object.DestroyImmediate(rt);

        var fullPath = Path.Combine(OutputDir, filename);
        File.WriteAllBytes(fullPath, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        Debug.Log($"Captured: {fullPath}");
    }

    static void EnsureShaders()
    {
        sMatte = Shader.Find("Stilstill/RetroMatte");
        sCutout = Shader.Find("Stilstill/RetroCutout");
        sSky = Shader.Find("Stilstill/RetroSky");
        if (!sMatte) throw new InvalidOperationException("Missing shader: Stilstill/RetroMatte");
        if (!sCutout) throw new InvalidOperationException("Missing shader: Stilstill/RetroCutout");
        if (!sSky) throw new InvalidOperationException("Missing shader: Stilstill/RetroSky");
    }

    static Material MakeMatte(Texture2D tex, Color? tint = null)
    {
        var m = Track(new Material(sMatte));
        m.mainTexture = tex;
        m.color = tint ?? Color.white;
        return m;
    }

    static Material MakeCutout(Texture2D tex, float cutoff = 0.5f, Color? tint = null)
    {
        var m = Track(new Material(sCutout));
        m.mainTexture = tex;
        m.color = tint ?? Color.white;
        m.SetFloat("_Cutoff", cutoff);
        return m;
    }

    static Camera BuildScene()
    {
        EnsureShaders();

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = ColMistFog;
        RenderSettings.fogStartDistance = 12f;
        RenderSettings.fogEndDistance = 76f;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = ColSlateSky;
        RenderSettings.skybox = null;

        var camGo = new GameObject("PreviewCamera");
        var cam = camGo.AddComponent<Camera>();
        cam.tag = "MainCamera";
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = ColMistFog;
        cam.nearClipPlane = 0.2f;
        cam.farClipPlane = 300f;
        cam.allowMSAA = false;
        cam.allowHDR = false;

        var root = new GameObject("RuralRoadBlockout").transform;

        // Procedural nearest-neighbor textures
        var texWhite = MakeSolidTex(ColGrassOlive); // unused fallback
        var texPureWhite = MakeSolidTex(Color.white);
        var texGround = MakeGroundTex(64, 64, 101);
        var texWoodPlanks = MakeWoodPlanksTex(64, 64, 202);
        var texAshWood = MakeVerticalWoodTex(64, 64, ColWoodAsh, 303);
        var texPoleWood = MakeVerticalWoodTex(64, 64, ColWood, 309);
        var texRoofWood = MakeRoofTex(64, 64, 404);
        var texStone = MakeStoneTex(64, 64, 505);
        var texBurlapPlain = MakeBurlapTex(64, 64, false, 606);
        var texBurlapFace = MakeBurlapTex(64, 64, true, 606);
        var texCoat = MakeCoatTex(64, 64, 707);
        var texGrass = MakeGrassTuftTex(32, 32, 808);
        var texSmoke = MakeSmokeTex(32, 64, 909);
        var texSky = MakeSkyTex(256, 128, 1111);
        var texMetal = MakeNoiseTex(32, 32, ColMetal, 0.08f, 1212);

        var matGround = MakeMatte(texGround);
        var matPlanks = MakeMatte(texWoodPlanks);
        var matAshWood = MakeMatte(texAshWood);
        var matPoleWood = MakeMatte(texPoleWood);
        var matRoof = MakeMatte(texRoofWood);
        var matStone = MakeMatte(texStone);
        var matBurlapPlain = MakeMatte(texBurlapPlain);
        var matBurlapFace = MakeMatte(texBurlapFace);
        var matBlack = MakeMatte(texPureWhite, ColCrowBlack);
        var matHat = MakeMatte(texPureWhite, ColHatDark);
        var matRope = MakeMatte(texPureWhite, ColRope);
        var matMetal = MakeMatte(texMetal);
        var matCoat = MakeCutout(texCoat, 0.45f);
        var matGrass = MakeCutout(texGrass, 0.45f);
        var matSmoke = MakeCutout(texSmoke, 0.35f);

        // Sky dome
        var skyMat = Track(new Material(sSky));
        skyMat.mainTexture = texSky;
        skyMat.SetColor("_HorizonColor", ColMistFog);
        skyMat.SetColor("_ZenithTint", Color.white);
        var skyGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        skyGo.name = "SkyDome";
        UnityEngine.Object.DestroyImmediate(skyGo.GetComponent<Collider>());
        skyGo.transform.localScale = Vector3.one * 440f;
        skyGo.GetComponent<MeshRenderer>().sharedMaterial = skyMat;
        skyGo.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        skyGo.GetComponent<MeshRenderer>().receiveShadows = false;

        // 1. Terrain
        BuildTerrain(root, matGround);

        // 2. Hero Landmark — Ruined Farmhouse on right hilltop
        BuildFarmhouse(root, new Vector3(12.5f, TerrainHeight(12.5f, 41.5f), 41.5f), -24f,
            matPlanks, matRoof, matAshWood, matStone, matBlack, matSmoke);

        // 3. Hero Prop — Scarecrow & Perched Crow
        BuildScarecrowAndCrow(root, new Vector3(3.5f, TerrainHeight(3.5f, 11.2f), 11.2f),
            matPoleWood, matCoat, matRope, matBurlapPlain, matBurlapFace, matHat, matBlack);

        // 4. Split-Rail Fences
        BuildFences(root, matAshWood);

        // 5. Leaning Utility Poles & Sagging Power Cables
        BuildPolesAndWires(root, matPoleWood, matAshWood, matMetal, matBlack);

        // 6. Sparse Pixelated Grass Tufts & Distant Dead Trees
        BuildGrassTufts(root, matGrass);
        BuildDeadTrees(root, matPoleWood);

        // Keep compiler quiet about unused fallback
        if (texWhite == null) Debug.LogWarning("unused");

        return cam;
    }

    // -------------------------------------------------------------------------
    // Terrain & Road Math
    // -------------------------------------------------------------------------
    public static float RoadCenterX(float z)
    {
        // Smooth curve: z=0 -> -3.4, z=10 -> -1.1, z=22 -> 0.2, z=38 -> -1.2, z=60 -> 0.5
        float baseCurve = -3.4f + 3.6f * SmoothStep(0f, 22f, z);
        float sBend = Mathf.Sin((z - 12f) * 0.11f) * 1.15f * SmoothStep(10f, 24f, z);
        float returnCenter = Mathf.Sin(z * 0.045f) * 0.8f;
        return baseCurve + sBend * 0.55f + returnCenter * 0.25f - SmoothStep(24f, 40f, z) * 1.1f + SmoothStep(40f, 65f, z) * 1.5f;
    }

    public static float TerrainHeight(float x, float z)
    {
        float rc = RoadCenterX(z);
        float dx = x - rc;
        float adx = Mathf.Abs(dx);

        // Gentle road longitudinal rise
        float h = SmoothStep(0f, 95f, z) * 1.1f;

        // Wheel ruts
        float rutLeft = Mathf.Exp(-Mathf.Pow((dx + 1.15f) / 0.42f, 2f));
        float rutRight = Mathf.Exp(-Mathf.Pow((dx - 1.15f) / 0.42f, 2f));
        h -= (rutLeft + rutRight) * 0.14f;

        // Slight crown down center between tracks
        h += Mathf.Exp(-Mathf.Pow(dx / 0.55f, 2f)) * 0.05f;

        // Left rocky ash-brown hillside
        if (dx < -3.2f)
        {
            float t = SmoothStep(-3.2f, -34f, dx);
            float ridge = Mathf.Sin(z * 0.12f + x * 0.09f) * 0.55f + Mathf.Cos(z * 0.07f - x * 0.14f) * 0.35f;
            h += t * 4.4f + t * ridge;
        }

        // Right bumpy grassy bank rising into farmhouse hilltop mound
        if (dx > 2.8f)
        {
            float tBank = SmoothStep(2.8f, 18f, dx);
            float bumps = Mathf.Sin(z * 0.16f + x * 0.13f) * 0.32f + Mathf.Cos(z * 0.24f - x * 0.18f) * 0.2f;
            h += tBank * 1.15f + tBank * bumps * 0.7f;
        }

        // Distinct hilltop mound for ruined farmhouse around (12.5, 41.5)
        float dfx = (x - 12.5f) / 11.5f;
        float dfz = (z - 41.5f) / 10.5f;
        float fDist2 = dfx * dfx + dfz * dfz;
        float mound = Mathf.Exp(-fDist2 * 1.35f) * 3.85f;
        // Flatten top plateau slightly so farmhouse sits solidly
        if (mound > 3.25f) mound = 3.25f + (mound - 3.25f) * 0.2f;
        h += mound;

        // Subtle rise under scarecrow shoulder (keep road edge readable)
        float dsx = (x - 3.5f) / 3.5f;
        float dsz = (z - 11.2f) / 4.0f;
        h += Mathf.Exp(-(dsx * dsx + dsz * dsz)) * 0.18f;

        // Distant rolling hills fading into fog (z = 56..102)
        float farT = SmoothStep(54f, 92f, z);
        float farHills = (Mathf.Sin(x * 0.085f + 0.6f) * 2.2f + Mathf.Cos(x * 0.04f - z * 0.06f) * 1.8f + 2.8f);
        h += farT * farHills;

        return h;
    }

    static float SmoothStep(float a, float b, float x)
    {
        float t = Mathf.Clamp01((x - a) / (b - a));
        return t * t * (3f - 2f * t);
    }

    static float Hash2(float x, float z)
    {
        float v = Mathf.Sin(x * 127.1f + z * 311.7f) * 43758.5453f;
        return v - Mathf.Floor(v);
    }

    static void BuildTerrain(Transform parent, Material mat)
    {
        float minX = -54f, maxX = 64f, minZ = -10f, maxZ = 104f;
        float step = 2.0f;
        int nx = Mathf.RoundToInt((maxX - minX) / step);
        int nz = Mathf.RoundToInt((maxZ - minZ) / step);

        var gridPos = new Vector3[nx + 1, nz + 1];
        var gridUV = new Vector2[nx + 1, nz + 1];
        var gridCol = new Color[nx + 1, nz + 1];

        for (int iz = 0; iz <= nz; iz++)
        {
            for (int ix = 0; ix <= nx; ix++)
            {
                float baseX = minX + ix * step;
                float baseZ = minZ + iz * step;
                float rc = RoadCenterX(baseZ);
                float adx = Mathf.Abs(baseX - rc);

                // Slight PS1-style vertex jitter away from the carved wheel ruts
                float jitterScale = adx > 2.6f ? 0.34f : 0.05f;
                float jx = (Hash2(ix, iz) - 0.5f) * 2f * jitterScale;
                float jz = (Hash2(ix + 19, iz + 41) - 0.5f) * 2f * jitterScale;

                float px = baseX + jx;
                float pz = baseZ + jz;
                float py = TerrainHeight(px, pz);

                // Add angular facet roughness on off-road slopes
                if (adx > 3.6f)
                {
                    py += (Hash2(ix + 73, iz + 13) - 0.5f) * 0.24f;
                }

                gridPos[ix, iz] = new Vector3(px, py, pz);
                gridUV[ix, iz] = new Vector2(px * 0.28f, pz * 0.28f);

                float dx = px - RoadCenterX(pz);
                float n = Hash2(ix * 1.7f, iz * 2.3f);

                Color c;
                if (Mathf.Abs(dx) < 2.35f)
                {
                    float rut = Mathf.Exp(-Mathf.Pow((Mathf.Abs(dx) - 1.15f) / 0.42f, 2f));
                    float centerGrass = Mathf.Exp(-Mathf.Pow(dx / 0.58f, 2f));
                    c = Color.Lerp(ColEarth, ColEarthRut, rut * 0.92f);
                    // Patchy dead olive grass down the center median between tracks
                    float patchMask = centerGrass * (0.35f + 0.65f * n);
                    c = Color.Lerp(c, ColGrassOlive, Mathf.Clamp01(patchMask * 0.9f));
                    // Muddy edge blending into dead grass
                    float edge = SmoothStep(1.65f, 2.35f, Mathf.Abs(dx));
                    c = Color.Lerp(c, ColGrassOlive, edge * 0.65f);
                }
                else if (dx < -3.2f)
                {
                    // Gentle rocky ash-brown slope on left
                    float rockT = SmoothStep(-3.2f, -15f, dx);
                    c = Color.Lerp(ColGrassOlive, ColEarthRocky, rockT * 0.72f);
                    c = Color.Lerp(c, ColGrassDark, n * 0.22f);
                }
                else
                {
                    // Muted grassy mound on right
                    c = Color.Lerp(ColGrassOlive, ColGrassDark, n * 0.35f);
                    if (n > 0.78f) c = Color.Lerp(c, ColGrassStraw, 0.32f);
                    // Slightly darker ground right under farmhouse footprint
                    float df = Vector2.Distance(new Vector2(px, pz), new Vector2(12.5f, 41.5f));
                    if (df < 6.5f) c = Color.Lerp(c, ColEarthRut, (1f - df / 6.5f) * 0.35f);
                }

                gridCol[ix, iz] = c;
            }
        }

        var verts = new List<Vector3>(nx * nz * 6);
        var uvs = new List<Vector2>(nx * nz * 6);
        var cols = new List<Color>(nx * nz * 6);
        var tris = new List<int>(nx * nz * 6);

        void AddTri(int x0, int z0, int x1, int z1, int x2, int z2)
        {
            int idx = verts.Count;
            verts.Add(gridPos[x0, z0]);
            verts.Add(gridPos[x1, z1]);
            verts.Add(gridPos[x2, z2]);
            uvs.Add(gridUV[x0, z0]);
            uvs.Add(gridUV[x1, z1]);
            uvs.Add(gridUV[x2, z2]);
            // Average triangle tint slightly while keeping vertex shading variation for crisp planar facets
            Color avg = (gridCol[x0, z0] + gridCol[x1, z1] + gridCol[x2, z2]) / 3f;
            float facetNoise = (Hash2(x0 * 3 + x1, z0 * 5 + z2) - 0.5f) * 0.06f;
            Color c0 = ClampCol(Color.Lerp(gridCol[x0, z0], avg, 0.35f) + Color.white * facetNoise);
            Color c1 = ClampCol(Color.Lerp(gridCol[x1, z1], avg, 0.35f) + Color.white * facetNoise);
            Color c2 = ClampCol(Color.Lerp(gridCol[x2, z2], avg, 0.35f) + Color.white * facetNoise);
            cols.Add(c0);
            cols.Add(c1);
            cols.Add(c2);
            tris.Add(idx);
            tris.Add(idx + 1);
            tris.Add(idx + 2);
        }

        for (int iz = 0; iz < nz; iz++)
        {
            for (int ix = 0; ix < nx; ix++)
            {
                // Alternate diagonal slightly for natural angular terrain
                if (((ix + iz) & 1) == 0)
                {
                    AddTri(ix, iz, ix, iz + 1, ix + 1, iz + 1);
                    AddTri(ix, iz, ix + 1, iz + 1, ix + 1, iz);
                }
                else
                {
                    AddTri(ix, iz, ix, iz + 1, ix + 1, iz);
                    AddTri(ix + 1, iz, ix, iz + 1, ix + 1, iz + 1);
                }
            }
        }

        var mesh = Track(new Mesh());
        mesh.indexFormat = IndexFormat.UInt32;
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetColors(cols);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        CreateMeshObject("Terrain", parent, mesh, mat);
    }

    static Color ClampCol(Color c)
    {
        return new Color(Mathf.Clamp01(c.r), Mathf.Clamp01(c.g), Mathf.Clamp01(c.b), 1f);
    }

    // -------------------------------------------------------------------------
    // Hero Landmark — Ruined Farmhouse
    // -------------------------------------------------------------------------
    internal static void BuildFarmhouse(
        Transform parent, Vector3 pos, float rotY,
        Material matPlanks, Material matRoof, Material matAshWood,
        Material matStone, Material matBlack, Material matSmoke)
    {
        var house = new GameObject("RuinedFarmhouse").transform;
        house.SetParent(parent, false);
        house.SetPositionAndRotation(pos, Quaternion.Euler(0f, rotY, 0f));

        float w = 8.4f;
        float h = 4.1f;
        float d = 6.4f;
        float roofPeak = 3.1f;
        float foundation = -1.35f; // sunk deep into hilltop so zero edges float

        // Main plank walls (slight bottom + top eave ambient darkening baked into vertex colors)
        var walls = BuildBoxGraded("Walls", house, new Vector3(0f, (h + foundation) * 0.5f, 0f),
            new Vector3(w, h - foundation, d), Vector3.zero, matPlanks,
            new Color(0.72f, 0.72f, 0.72f, 1f), Color.white, new Color(0.74f, 0.74f, 0.74f, 1f), 2.0f);

        // Front and back gable triangles
        AddGableWall("GableFront", house, -d * 0.5f, w, h, roofPeak, -1f, matPlanks);
        AddGableWall("GableBack", house, d * 0.5f, w, h, roofPeak, 1f, matPlanks);

        // Interior dark void visible through caved-in roof gap
        AddBox("InteriorVoid", house, new Vector3(0f, h * 0.65f, 0f),
            new Vector3(w - 0.5f, h * 0.75f, d - 0.5f), Vector3.zero, matBlack, Color.white);

        // Broken weathered plank strips jutting irregularly
        AddBox("LoosePlank1", house, new Vector3(-2.8f, 1.8f, -d * 0.5f - 0.08f),
            new Vector3(0.28f, 1.8f, 0.06f), new Vector3(0f, 0f, 9f), matAshWood, new Color(0.85f, 0.85f, 0.85f));
        AddBox("LoosePlank2", house, new Vector3(1.6f, 2.3f, -d * 0.5f - 0.08f),
            new Vector3(0.24f, 1.5f, 0.06f), new Vector3(0f, 0f, -14f), matAshWood, new Color(0.8f, 0.8f, 0.8f));
        AddBox("LoosePlank3", house, new Vector3(w * 0.5f + 0.08f, 1.5f, -0.8f),
            new Vector3(0.06f, 1.9f, 0.25f), new Vector3(12f, 0f, 0f), matAshWood, new Color(0.85f, 0.85f, 0.85f));

        // Collapsing two-section gable roof with huge caved-in central gap
        float slopeLen = Mathf.Sqrt((w * 0.5f + 0.55f) * (w * 0.5f + 0.55f) + roofPeak * roofPeak);
        float slopeAngle = Mathf.Atan2(roofPeak, w * 0.5f) * Mathf.Rad2Deg; // ~36 deg

        // Left & right surviving roof deck sections (along X, split in Z so there's a big gap in the middle!)
        // Wait: ridge runs along Z or X? From the camera facing -Z wall, a wide silhouette reads best if ridge runs along X!
        // Let's rebuild gable orientation along X: Wait - earlier Gables were placed on -Z and +Z (ridge along Z).
        // Actually if ridge runs along X, the two slopes face front/back (-Z/+Z) and the caved-in middle gap bites dramatically across the skyline!
        // Let's adjust cleanly: keep main box, put gable walls on left (-X) and right (+X) sides, ridge runs along X!
        UnityEngine.Object.DestroyImmediate(house.Find("GableFront").gameObject);
        UnityEngine.Object.DestroyImmediate(house.Find("GableBack").gameObject);

        AddGableWallX("GableLeft", house, -w * 0.5f, d, h, roofPeak, -1f, matPlanks);
        AddGableWallX("GableRight", house, w * 0.5f, d, h, roofPeak, 1f, matPlanks);

        float halfSpanZ = d * 0.5f + 0.55f;
        float rAngle = Mathf.Atan2(roofPeak, d * 0.5f) * Mathf.Rad2Deg; // ~44 deg
        float rLen = Mathf.Sqrt(halfSpanZ * halfSpanZ + roofPeak * roofPeak);
        float yMid = h + roofPeak * 0.44f;
        float zMid = halfSpanZ * 0.52f;

        // Left surviving roof section (front & back slopes) x in [-4.55, -1.65] => width 2.9m
        AddBox("RoofLeftFront", house, new Vector3(-3.1f, yMid, -zMid),
            new Vector3(2.9f, 0.16f, rLen), new Vector3(-rAngle, 0f, -2.5f), matRoof, Color.white);
        AddBox("RoofLeftBack", house, new Vector3(-3.1f, yMid, zMid),
            new Vector3(2.9f, 0.16f, rLen), new Vector3(rAngle, 0f, -1.5f), matRoof, Color.white);

        // Right surviving roof section (front & back slopes) x in [1.75, 4.55] => width 2.8m
        AddBox("RoofRightFront", house, new Vector3(3.15f, yMid - 0.12f, -zMid),
            new Vector3(2.8f, 0.16f, rLen), new Vector3(-rAngle - 2f, 0f, 3.5f), matRoof, Color.white);
        AddBox("RoofRightBack", house, new Vector3(3.15f, yMid - 0.1f, zMid),
            new Vector3(2.8f, 0.16f, rLen), new Vector3(rAngle + 1f, 0f, 2.8f), matRoof, Color.white);

        // Huge caved-in gap in center x in [-1.65, +1.75] (~3.4m wide) exposing jagged skeletal rafters!
        float[] rafterX = { -1.45f, -0.82f, -0.15f, 0.48f, 1.12f, 1.62f };
        float[] rafterLean = { 4f, -7f, 11f, -5f, 8f, -10f };
        float[] rafterCutF = { 0.85f, 0.62f, 0.92f, 0.55f, 0.88f, 0.72f };
        float[] rafterCutB = { 0.72f, 0.95f, 0.65f, 0.88f, 0.6f, 0.9f };
        for (int i = 0; i < rafterX.Length; i++)
        {
            float lf = rLen * rafterCutF[i];
            float lb = rLen * rafterCutB[i];
            float rx = rafterX[i];
            float dzF = (1f - rafterCutF[i]) * rLen * 0.35f;
            float dyF = (1f - rafterCutF[i]) * roofPeak * 0.3f;
            AddBox($"RafterF_{i}", house, new Vector3(rx, yMid - dyF + 0.05f, -zMid + dzF),
                new Vector3(0.14f, 0.18f, lf), new Vector3(-rAngle + rafterLean[i] * 0.4f, rafterLean[i] * 0.3f, rafterLean[i]),
                matAshWood, new Color(0.85f, 0.83f, 0.8f));

            float dzB = (1f - rafterCutB[i]) * rLen * 0.35f;
            float dyB = (1f - rafterCutB[i]) * roofPeak * 0.3f;
            AddBox($"RafterB_{i}", house, new Vector3(rx, yMid - dyB + 0.05f, zMid - dzB),
                new Vector3(0.14f, 0.18f, lb), new Vector3(rAngle - rafterLean[i] * 0.4f, -rafterLean[i] * 0.25f, -rafterLean[i] * 0.8f),
                matAshWood, new Color(0.8f, 0.78f, 0.75f));
        }

        // Snapped sagging ridge beam halves
        AddBox("RidgeLeft", house, new Vector3(-2.3f, h + roofPeak - 0.15f, 0f),
            new Vector3(4.2f, 0.22f, 0.22f), new Vector3(0f, 0f, -6f), matRoof, Color.white);
        AddBox("RidgeRight", house, new Vector3(2.4f, h + roofPeak - 0.28f, 0f),
            new Vector3(4.0f, 0.22f, 0.22f), new Vector3(0f, 0f, 8f), matRoof, Color.white);

        // Hollow dark window frames (front wall faces -Z toward road/camera)
        BuildWindow("WinFrontLeft", house, new Vector3(-0.3f, 2.35f, -d * 0.5f - 0.03f), 0f, 1.05f, 1.35f, matAshWood, matBlack);
        BuildWindow("WinFrontRight", house, new Vector3(2.35f, 2.35f, -d * 0.5f - 0.03f), 0f, 1.05f, 1.35f, matAshWood, matBlack);
        BuildWindow("WinSideLeft", house, new Vector3(-w * 0.5f - 0.03f, 2.3f, 0.9f), 90f, 1.0f, 1.3f, matAshWood, matBlack);
        BuildWindow("WinGableLeft", house, new Vector3(-w * 0.5f - 0.03f, h + 1.15f, 0f), 90f, 0.85f, 1.05f, matAshWood, matBlack);

        // Dark sagging doorway on front left under porch
        BuildDoorway("DoorFront", house, new Vector3(-2.55f, 1.2f, -d * 0.5f - 0.03f), 1.1f, 2.15f, matAshWood, matBlack);

        // Sagging small front porch on the left side
        var porch = new GameObject("SaggingPorch").transform;
        porch.SetParent(house, false);
        porch.localPosition = new Vector3(-2.55f, 0f, -d * 0.5f - 1.1f);
        AddBox("PorchDeck", porch, new Vector3(0f, 0.1f, 0f), new Vector3(3.2f, 0.25f, 2.2f), new Vector3(2f, 0f, -2.5f), matPlanks, new Color(0.75f, 0.75f, 0.75f));
        AddBox("PorchSkirt", porch, new Vector3(0f, -0.5f, 0f), new Vector3(3.05f, 1.15f, 2.05f), Vector3.zero, matStone, new Color(0.42f, 0.42f, 0.44f));
        AddBox("PorchRoof", porch, new Vector3(0f, 2.62f, -0.05f), new Vector3(3.45f, 0.14f, 2.45f), new Vector3(-13f, 0f, -4.5f), matRoof, Color.white);
        AddBox("PorchPostL", porch, new Vector3(-1.42f, 1.25f, -0.95f), new Vector3(0.16f, 2.6f, 0.16f), new Vector3(3f, 0f, -5f), matAshWood, Color.white);
        AddBox("PorchPostM", porch, new Vector3(-0.08f, 1.32f, -0.95f), new Vector3(0.15f, 2.55f, 0.15f), new Vector3(-2f, 0f, 3f), matAshWood, Color.white);
        AddBox("PorchPostR", porch, new Vector3(1.38f, 1.38f, -0.95f), new Vector3(0.16f, 2.45f, 0.16f), new Vector3(2f, 0f, 4f), matAshWood, Color.white);

        // Crooked stone chimney on the right side
        var chimney = new GameObject("CrookedChimney").transform;
        chimney.SetParent(house, false);
        chimney.localPosition = new Vector3(w * 0.5f + 0.35f, 0f, -0.4f);
        chimney.localRotation = Quaternion.Euler(2f, 0f, -5.5f);
        AddBox("ChimneyBase", chimney, new Vector3(0f, 1.4f, 0f), new Vector3(1.3f, 5.2f, 1.45f), Vector3.zero, matStone, Color.white);
        AddBox("ChimneyTop", chimney, new Vector3(0f, 5.85f, 0f), new Vector3(0.95f, 4.1f, 1.05f), new Vector3(-2f, 0f, -2f), matStone, new Color(0.92f, 0.92f, 0.92f));
        AddBox("ChimneyCap", chimney, new Vector3(0f, 7.92f, 0f), new Vector3(1.12f, 0.22f, 1.22f), new Vector3(1f, 0f, 2f), matStone, new Color(0.8f, 0.8f, 0.8f));

        // Thin vertical wisp of pixelated grey smoke rising from chimney
        if (matSmoke) AddCrossedPlanes("ChimneySmoke", chimney, new Vector3(0f, 8.0f, 0f), 1.45f, 5.2f, matSmoke, Color.white);

        // Small unused local warning suppress
        if (walls == null && slopeLen < 0f && slopeAngle < 0f) Debug.Log("");
    }

    internal static void AddGableWallX(string name, Transform parent, float xPos, float depthZ, float baseH, float peakH, float normalSign, Material mat)
    {
        float hz = depthZ * 0.5f;
        Vector3 v0 = new Vector3(xPos, baseH, -hz);
        Vector3 v1 = new Vector3(xPos, baseH, hz);
        Vector3 v2 = new Vector3(xPos, baseH + peakH, 0f);
        var mesh = Track(new Mesh());
        // Check Unity left-handed cross product: (a->b) x (a->c)
        // For normalSign < 0 (facing -X): (v1-v0)x(v2-v0) = (0,0,d) x (0,p,hz) = (-d*p, 0, 0) -> -X!
        // For normalSign > 0 (facing +X): (v2-v0)x(v1-v0) -> +X!
        if (normalSign < 0f)
        {
            mesh.vertices = new[] { v0, v1, v2 };
            mesh.uv = new[] { new Vector2(0, 0), new Vector2(3f, 0), new Vector2(1.5f, 1.2f) };
        }
        else
        {
            mesh.vertices = new[] { v0, v2, v1 };
            mesh.uv = new[] { new Vector2(0, 0), new Vector2(1.5f, 1.2f), new Vector2(3f, 0) };
        }
        mesh.colors = new[] { new Color(0.84f, 0.84f, 0.84f), new Color(0.74f, 0.74f, 0.74f), new Color(0.78f, 0.78f, 0.78f) };
        mesh.triangles = new[] { 0, 1, 2 };
        mesh.RecalculateNormals();
        CreateMeshObject(name, parent, mesh, mat);
    }

    static void AddGableWall(string name, Transform parent, float zPos, float width, float baseH, float peakH, float normalSign, Material mat)
    {
        float hw = width * 0.5f;
        Vector3 v0 = new Vector3(-hw, baseH, zPos);
        Vector3 v1 = new Vector3(hw, baseH, zPos);
        Vector3 v2 = new Vector3(0f, baseH + peakH, zPos);
        var mesh = Track(new Mesh());
        mesh.vertices = normalSign < 0f ? new[] { v0, v2, v1 } : new[] { v0, v1, v2 };
        mesh.uv = new[] { new Vector2(0, 0), new Vector2(2f, 1.2f), new Vector2(4f, 0) };
        mesh.colors = new[] { Color.white, Color.white, Color.white };
        mesh.triangles = new[] { 0, 1, 2 };
        mesh.RecalculateNormals();
        CreateMeshObject(name, parent, mesh, mat);
    }

    static void BuildWindow(string name, Transform parent, Vector3 pos, float rotY, float w, float h, Material matFrame, Material matDark)
    {
        var g = new GameObject(name).transform;
        g.SetParent(parent, false);
        g.localPosition = pos;
        g.localRotation = Quaternion.Euler(0f, rotY, 0f);
        AddBox("Void", g, Vector3.zero, new Vector3(w, h, 0.08f), Vector3.zero, matDark, Color.white);
        float t = 0.12f;
        AddBox("FrameTop", g, new Vector3(0f, h * 0.5f + t * 0.4f, -0.04f), new Vector3(w + t * 2f, t, 0.14f), Vector3.zero, matFrame, Color.white);
        AddBox("FrameBot", g, new Vector3(0f, -h * 0.5f - t * 0.4f, -0.06f), new Vector3(w + t * 2.4f, t * 1.15f, 0.2f), new Vector3(0f, 0f, -2f), matFrame, Color.white);
        AddBox("FrameL", g, new Vector3(-w * 0.5f - t * 0.4f, 0f, -0.04f), new Vector3(t, h, 0.14f), Vector3.zero, matFrame, Color.white);
        AddBox("FrameR", g, new Vector3(w * 0.5f + t * 0.4f, 0f, -0.04f), new Vector3(t, h, 0.14f), Vector3.zero, matFrame, Color.white);
        AddBox("Mullion", g, new Vector3(0f, 0.06f, -0.03f), new Vector3(w, 0.06f, 0.08f), new Vector3(0f, 0f, 5f), matFrame, new Color(0.85f, 0.85f, 0.85f));
    }

    static void BuildDoorway(string name, Transform parent, Vector3 pos, float w, float h, Material matFrame, Material matDark)
    {
        var g = new GameObject(name).transform;
        g.SetParent(parent, false);
        g.localPosition = pos;
        AddBox("Void", g, Vector3.zero, new Vector3(w, h, 0.1f), Vector3.zero, matDark, Color.white);
        AddBox("FrameL", g, new Vector3(-w * 0.5f - 0.07f, 0f, -0.04f), new Vector3(0.14f, h, 0.16f), new Vector3(0f, 0f, -2f), matFrame, Color.white);
        AddBox("FrameR", g, new Vector3(w * 0.5f + 0.07f, 0f, -0.04f), new Vector3(0.14f, h, 0.16f), new Vector3(0f, 0f, 1.5f), matFrame, Color.white);
        AddBox("FrameT", g, new Vector3(0f, h * 0.5f + 0.07f, -0.04f), new Vector3(w + 0.3f, 0.16f, 0.16f), new Vector3(0f, 0f, -3f), matFrame, Color.white);
    }

    // -------------------------------------------------------------------------
    // Hero Prop — Scarecrow & Perched Crow
    // -------------------------------------------------------------------------
    internal static void BuildScarecrowAndCrow(
        Transform parent, Vector3 pos,
        Material matPost, Material matCoat, Material matRope,
        Material matBurlapPlain, Material matBurlapFace,
        Material matHat, Material matBlack)
    {
        var sc = new GameObject("ScarecrowAndCrow").transform;
        sc.SetParent(parent, false);
        // Orient directly toward establishing camera / road
        sc.SetPositionAndRotation(pos, Quaternion.Euler(0f, 22f, -3.5f));

        // Vertical rough wooden post (sunk into soil)
        AddBox("Post", sc, new Vector3(0f, 0.92f, 0f), new Vector3(0.14f, 2.55f, 0.14f), Vector3.zero, matPost, Color.white);

        // Horizontal crossbar at y=1.58 with subtle creepy tilt
        var armPivot = new GameObject("Crossbar").transform;
        armPivot.SetParent(sc, false);
        armPivot.localPosition = new Vector3(0f, 1.58f, -0.04f);
        armPivot.localRotation = Quaternion.Euler(0f, 0f, 4.2f);
        AddBox("Bar", armPivot, Vector3.zero, new Vector3(1.96f, 0.11f, 0.11f), Vector3.zero, matPost, Color.white);

        // Tattered olive-brown coat torso & jagged hem skirt (cutout double-sided)
        var coatMesh = Track(CreateTaperedCoatMesh(0.28f, 0.44f, 1.02f, 0.2f));
        CreateMeshObject("CoatBody", sc, coatMesh, matCoat, new Vector3(0f, 1.15f, -0.02f));

        // Ragged hanging coat sleeves draped along crossbar
        AddBox("SleeveLeft", armPivot, new Vector3(-0.46f, -0.04f, 0f), new Vector3(0.76f, 0.26f, 0.22f), new Vector3(0f, 0f, 3f), matCoat, Color.white);
        AddBox("SleeveRight", armPivot, new Vector3(0.46f, -0.04f, 0f), new Vector3(0.76f, 0.26f, 0.22f), new Vector3(0f, 0f, -3f), matCoat, Color.white);

        // Rope tie at neck
        AddBox("NeckRope", sc, new Vector3(0f, 1.67f, -0.02f), new Vector3(0.24f, 0.08f, 0.24f), new Vector3(0f, 14f, 0f), matRope, Color.white);
        AddBox("RopeTail", sc, new Vector3(0.08f, 1.56f, -0.15f), new Vector3(0.05f, 0.22f, 0.04f), new Vector3(8f, 0f, -18f), matRope, Color.white);

        // Dedicated faceted burlap head with clean front-face UV mapping for the unsettling smiley
        var headPivot = new GameObject("BurlapHead").transform;
        headPivot.SetParent(sc, false);
        headPivot.localPosition = new Vector3(0f, 1.93f, -0.03f);
        headPivot.localRotation = Quaternion.Euler(4f, 6f, -5f);
        BuildBurlapHeadMesh(headPivot, matBurlapPlain, matBurlapFace);

        // Battered wide-brimmed dark hat (tilted crookedly)
        var hat = new GameObject("Hat").transform;
        hat.SetParent(headPivot, false);
        hat.localPosition = new Vector3(0.02f, 0.22f, 0f);
        hat.localRotation = Quaternion.Euler(-8f, 12f, 9f);
        CreateMeshObject("Brim", hat, Track(CreateCrookedDiscMesh(0.44f, 0.04f, 8, 17)), matHat);
        CreateMeshObject("Crown", hat, Track(CreateTaperedHatCrownMesh(0.20f, 0.14f, 0.26f, 7)), matHat, new Vector3(0f, 0.01f, 0f));

        // Blocky black low-poly crow perched calmly on the right crossbar arm facing inward toward the scarecrow!
        var crow = new GameObject("PerchedCrow").transform;
        crow.SetParent(armPivot, false);
        // Right side from viewer's perspective (+X in armPivot local space)
        crow.localPosition = new Vector3(0.73f, 0.055f, 0f);
        // Facing left (-X, toward the scarecrow head)
        crow.localRotation = Quaternion.Euler(0f, -90f, -4.2f);
        BuildLowPolyCrow(crow, matBlack);
    }

    static void BuildBurlapHeadMesh(Transform parent, Material matPlain, Material matFace)
    {
        // Rounded low-poly 8-sided burlap sack so silhouette reads as a pale round head
        var sack = Track(CreateBurlapSackMesh(0.21f, 0.24f, 8));
        CreateMeshObject("HeadBase", parent, sack, matPlain);

        // Dedicated flat front mask quad facing -Z (camera side) with clean [0,1]x[0,1] UV for smiley
        var face = Track(new Mesh());
        float fw = 0.175f;
        float fh = 0.195f;
        float fz = -0.205f;
        face.vertices = new[]
        {
            new Vector3(-fw, -fh, fz),
            new Vector3(-fw,  fh, fz),
            new Vector3( fw,  fh, fz),
            new Vector3( fw, -fh, fz)
        };
        face.uv = new[]
        {
            new Vector2(0f, 0f),
            new Vector2(0f, 1f),
            new Vector2(1f, 1f),
            new Vector2(1f, 0f)
        };
        face.colors = new[] { Color.white, Color.white, Color.white, Color.white };
        face.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        face.RecalculateNormals();
        CreateMeshObject("FaceSmiley", parent, face, matFace);
    }

    static Mesh CreateBurlapSackMesh(float rx, float ry, int segs)
    {
        var v = new List<Vector3>();
        var uv = new List<Vector2>();
        var col = new List<Color>();
        var tri = new List<int>();
        // 3 rings + top/bottom poles for crisp low-poly round sack
        float[] ringY = { -ry * 0.68f, 0f, ry * 0.68f };
        float[] ringR = { rx * 0.78f, rx, rx * 0.76f };
        for (int r = 0; r < ringY.Length - 1; r++)
        {
            for (int i = 0; i < segs; i++)
            {
                float a0 = (i / (float)segs) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)segs) * Mathf.PI * 2f;
                Vector3 p00 = new Vector3(Mathf.Cos(a0) * ringR[r], ringY[r], Mathf.Sin(a0) * ringR[r] * 0.92f);
                Vector3 p01 = new Vector3(Mathf.Cos(a0) * ringR[r + 1], ringY[r + 1], Mathf.Sin(a0) * ringR[r + 1] * 0.92f);
                Vector3 p11 = new Vector3(Mathf.Cos(a1) * ringR[r + 1], ringY[r + 1], Mathf.Sin(a1) * ringR[r + 1] * 0.92f);
                Vector3 p10 = new Vector3(Mathf.Cos(a1) * ringR[r], ringY[r], Mathf.Sin(a1) * ringR[r] * 0.92f);
                int idx = v.Count;
                v.Add(p00); v.Add(p01); v.Add(p11); v.Add(p10);
                uv.Add(new Vector2(i / (float)segs, r * 0.5f));
                uv.Add(new Vector2(i / (float)segs, (r + 1) * 0.5f));
                uv.Add(new Vector2((i + 1) / (float)segs, (r + 1) * 0.5f));
                uv.Add(new Vector2((i + 1) / (float)segs, r * 0.5f));
                Color cBot = r == 0 ? new Color(0.82f, 0.80f, 0.78f) : Color.white;
                col.Add(cBot); col.Add(Color.white); col.Add(Color.white); col.Add(cBot);
                tri.Add(idx); tri.Add(idx + 1); tri.Add(idx + 2);
                tri.Add(idx); tri.Add(idx + 2); tri.Add(idx + 3);
            }
        }
        // Caps
        for (int i = 0; i < segs; i++)
        {
            float a0 = (i / (float)segs) * Mathf.PI * 2f;
            float a1 = ((i + 1) / (float)segs) * Mathf.PI * 2f;
            int idx = v.Count;
            v.Add(new Vector3(0f, ry, 0f));
            v.Add(new Vector3(Mathf.Cos(a1) * ringR[2], ringY[2], Mathf.Sin(a1) * ringR[2] * 0.92f));
            v.Add(new Vector3(Mathf.Cos(a0) * ringR[2], ringY[2], Mathf.Sin(a0) * ringR[2] * 0.92f));
            for (int k = 0; k < 3; k++) { uv.Add(Vector2.one * 0.5f); col.Add(Color.white); }
            tri.Add(idx); tri.Add(idx + 1); tri.Add(idx + 2);

            idx = v.Count;
            v.Add(new Vector3(0f, -ry, 0f));
            v.Add(new Vector3(Mathf.Cos(a0) * ringR[0], ringY[0], Mathf.Sin(a0) * ringR[0] * 0.92f));
            v.Add(new Vector3(Mathf.Cos(a1) * ringR[0], ringY[0], Mathf.Sin(a1) * ringR[0] * 0.92f));
            for (int k = 0; k < 3; k++) { uv.Add(Vector2.one * 0.5f); col.Add(new Color(0.75f, 0.74f, 0.72f)); }
            tri.Add(idx); tri.Add(idx + 1); tri.Add(idx + 2);
        }
        var m = new Mesh();
        m.SetVertices(v); m.SetUVs(0, uv); m.SetColors(col); m.SetTriangles(tri, 0);
        m.RecalculateNormals();
        return m;
    }

    static void BuildLowPolyCrow(Transform parent, Material matBlack)
    {
        // Local +Z is forward (pointed toward scarecrow head after rotation -90 Y)
        // Legs gripping crossbar
        AddBox("LegL", parent, new Vector3(-0.04f, 0.045f, 0f), new Vector3(0.022f, 0.09f, 0.022f), Vector3.zero, matBlack, Color.white);
        AddBox("LegR", parent, new Vector3(0.04f, 0.045f, 0f), new Vector3(0.022f, 0.09f, 0.022f), Vector3.zero, matBlack, Color.white);
        // Blocky angled torso
        AddBox("Body", parent, new Vector3(0f, 0.16f, -0.02f), new Vector3(0.14f, 0.14f, 0.25f), new Vector3(-22f, 0f, 0f), matBlack, Color.white);
        // Folded wing slabs
        AddBox("WingL", parent, new Vector3(-0.075f, 0.16f, -0.04f), new Vector3(0.03f, 0.10f, 0.22f), new Vector3(-20f, 4f, 6f), matBlack, Color.white);
        AddBox("WingR", parent, new Vector3(0.075f, 0.16f, -0.04f), new Vector3(0.03f, 0.10f, 0.22f), new Vector3(-20f, -4f, -6f), matBlack, Color.white);
        // Tail wedge extending back
        AddBox("Tail", parent, new Vector3(0f, 0.10f, -0.19f), new Vector3(0.08f, 0.03f, 0.17f), new Vector3(-24f, 0f, 0f), matBlack, Color.white);
        // Head facing +Z (inward toward scarecrow)
        AddBox("Head", parent, new Vector3(0f, 0.27f, 0.09f), new Vector3(0.105f, 0.105f, 0.12f), new Vector3(8f, 0f, 0f), matBlack, Color.white);
        // Pointed low-poly beak
        AddBox("Beak", parent, new Vector3(0f, 0.26f, 0.19f), new Vector3(0.035f, 0.035f, 0.11f), new Vector3(12f, 0f, 0f), matBlack, Color.white);
    }

    // -------------------------------------------------------------------------
    // Split-Rail Wooden Fences
    // -------------------------------------------------------------------------
    static void BuildFences(Transform parent, Material matAshWood)
    {
        var fences = new GameObject("SplitRailFences").transform;
        fences.SetParent(parent, false);

        // 1. Left roadside fence (z = 2..38)
        var leftPts = new List<Vector2>();
        for (float z = 2.5f; z <= 38.5f; z += 3.2f)
        {
            leftPts.Add(new Vector2(RoadCenterX(z) - 3.35f, z));
        }
        BuildFenceChain("LeftRoadFence", fences, leftPts, matAshWood, 11);

        // 2. Partial fence behind the scarecrow
        var scPts = new List<Vector2>
        {
            new Vector2(2.8f, 15.2f),
            new Vector2(5.6f, 15.8f),
            new Vector2(8.5f, 16.4f),
            new Vector2(11.4f, 17.6f)
        };
        BuildFenceChain("ScarecrowBackFence", fences, scPts, matAshWood, 22);

        // 3. Perimeter fence encircling the distant hilltop ruins
        var hillPts = new List<Vector2>();
        Vector2 center = new Vector2(12.5f, 41.5f);
        int segs = 14;
        for (int i = 0; i <= segs; i++)
        {
            float ang = (i / (float)segs) * Mathf.PI * 2f;
            float rx = 8.4f + (Hash2(i, 7) - 0.5f) * 1.1f;
            float rz = 7.4f + (Hash2(i, 19) - 0.5f) * 1.1f;
            hillPts.Add(center + new Vector2(Mathf.Cos(ang) * rx, Mathf.Sin(ang) * rz));
        }
        BuildFenceChain("HilltopFence", fences, hillPts, matAshWood, 33);
    }

    static void BuildFenceChain(string name, Transform parent, List<Vector2> pts, Material mat, int seed)
    {
        var g = new GameObject(name).transform;
        g.SetParent(parent, false);
        var rng = new System.Random(seed);

        for (int i = 0; i < pts.Count; i++)
        {
            float y = TerrainHeight(pts[i].x, pts[i].y);
            float h = 1.05f + (float)rng.NextDouble() * 0.25f;
            float leanX = ((float)rng.NextDouble() - 0.5f) * 10f;
            float leanZ = ((float)rng.NextDouble() - 0.5f) * 10f;
            AddBox($"Post_{i}", g, new Vector3(pts[i].x, y + h * 0.36f, pts[i].y),
                new Vector3(0.11f, h + 0.45f, 0.11f), new Vector3(leanX, (float)rng.NextDouble() * 20f, leanZ),
                mat, new Color(0.92f + (float)rng.NextDouble() * 0.1f, 0.92f, 0.92f));

            if (i < pts.Count - 1)
            {
                Vector3 p0 = new Vector3(pts[i].x, TerrainHeight(pts[i].x, pts[i].y), pts[i].y);
                Vector3 p1 = new Vector3(pts[i + 1].x, TerrainHeight(pts[i + 1].x, pts[i + 1].y), pts[i + 1].y);
                AddRailSpan($"RailTop_{i}", g, p0 + Vector3.up * 0.86f, p1 + Vector3.up * (0.82f + ((float)rng.NextDouble() - 0.5f) * 0.12f), mat);
                // Occasionally leave a missing/broken lower rail
                if (rng.NextDouble() > 0.12)
                {
                    AddRailSpan($"RailBot_{i}", g, p0 + Vector3.up * 0.44f, p1 + Vector3.up * (0.42f + ((float)rng.NextDouble() - 0.5f) * 0.1f), mat);
                }
            }
        }
    }

    static void AddRailSpan(string name, Transform parent, Vector3 a, Vector3 b, Material mat)
    {
        Vector3 mid = (a + b) * 0.5f;
        Vector3 dir = b - a;
        float len = dir.magnitude + 0.14f;
        var go = AddBox(name, parent, mid, new Vector3(0.06f, 0.085f, len), Vector3.zero, mat, Color.white);
        go.transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
    }

    // -------------------------------------------------------------------------
    // Leaning Utility Poles & Sagging Power Cables
    // -------------------------------------------------------------------------
    static void BuildPolesAndWires(Transform parent, Material matPole, Material matCross, Material matMetal, Material matBlack)
    {
        var group = new GameObject("UtilityPolesAndWires").transform;
        group.SetParent(parent, false);

        float[] poleZ = { 12.2f, 25.5f, 39.8f };
        float[] leanZ = { -5.2f, 4.1f, -6.0f };
        float[] leanX = { 1.5f, -2.0f, 1.0f };
        float[] heights = { 6.6f, 6.8f, 6.8f };

        var wireAnchors = new List<Vector3[]>();
        // Upper-left off-camera start anchor so wires sweep cleanly into frame
        wireAnchors.Add(new[]
        {
            new Vector3(-11.5f, 8.6f, -3.0f),
            new Vector3(-10.8f, 8.6f, -3.0f),
            new Vector3(-10.1f, 8.6f, -3.0f)
        });

        for (int i = 0; i < poleZ.Length; i++)
        {
            float z = poleZ[i];
            float x = RoadCenterX(z) - 4.75f;
            float y = TerrainHeight(x, z);

            var pole = new GameObject($"UtilityPole_{i + 1}").transform;
            pole.SetParent(group, false);
            pole.SetPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(leanX[i], 0f, leanZ[i]));

            float h = heights[i];
            AddBox("Shaft", pole, new Vector3(0f, h * 0.5f - 0.35f, 0f), new Vector3(0.24f, h + 0.7f, 0.24f), Vector3.zero, matPole, Color.white);

            // Crossarm + 3 tiny insulators
            float armY = h - 0.55f;
            AddBox("Crossarm", pole, new Vector3(0f, armY, 0.14f), new Vector3(1.95f, 0.14f, 0.14f), Vector3.zero, matCross, Color.white);

            float[] insOffsets = { -0.78f, 0f, 0.78f };
            var anchors = new Vector3[3];
            for (int k = 0; k < 3; k++)
            {
                Vector3 localIns = new Vector3(insOffsets[k], armY + 0.12f, 0.14f);
                AddBox($"Insulator_{k}", pole, localIns, new Vector3(0.08f, 0.12f, 0.08f), Vector3.zero, matBlack, Color.white);
                anchors[k] = pole.TransformPoint(localIns + Vector3.up * 0.05f);
            }
            wireAnchors.Add(anchors);

            // Foreground pole includes box transformer mounted snugly to shaft
            if (i == 0)
            {
                AddBox("Transformer", pole, new Vector3(0.30f, h - 1.55f, 0.02f), new Vector3(0.52f, 0.76f, 0.48f), Vector3.zero, matMetal, new Color(0.85f, 0.85f, 0.88f));
                AddBox("TransformerBracketTop", pole, new Vector3(0.14f, h - 1.32f, 0.02f), new Vector3(0.32f, 0.09f, 0.24f), Vector3.zero, matBlack, Color.white);
                AddBox("TransformerBracketBot", pole, new Vector3(0.14f, h - 1.78f, 0.02f), new Vector3(0.32f, 0.09f, 0.24f), Vector3.zero, matBlack, Color.white);
            }
        }

        // Far fog end anchor
        wireAnchors.Add(new[]
        {
            new Vector3(RoadCenterX(58f) - 5.5f, 7.6f, 58f),
            new Vector3(RoadCenterX(58f) - 4.7f, 7.6f, 58f),
            new Vector3(RoadCenterX(58f) - 3.9f, 7.6f, 58f)
        });

        // Build 3 thin sagging black catenary cables
        for (int span = 0; span < wireAnchors.Count - 1; span++)
        {
            for (int line = 0; line < 3; line++)
            {
                Vector3 a = wireAnchors[span][line];
                Vector3 b = wireAnchors[span + 1][line];
                float sag = span == 0 ? 0.85f : 1.05f;
                AddSaggingCable($"Cable_{span}_{line}", group, a, b, sag, 0.032f, 10, matBlack);
            }
        }
    }

    internal static void AddSaggingCable(string name, Transform parent, Vector3 a, Vector3 b, float sag, float thickness, int segments, Material mat)
    {
        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var cols = new List<Color>();
        var tris = new List<int>();

        for (int i = 0; i <= segments; i++)
        {
            float t = i / (float)segments;
            Vector3 p = Vector3.Lerp(a, b, t);
            p.y -= Mathf.Sin(t * Mathf.PI) * sag;

            verts.Add(p + Vector3.up * thickness * 0.5f);
            verts.Add(p - Vector3.up * thickness * 0.5f);
            verts.Add(p + Vector3.right * thickness * 0.5f);
            verts.Add(p - Vector3.right * thickness * 0.5f);
            for (int k = 0; k < 4; k++) { uvs.Add(Vector2.zero); cols.Add(Color.white); }
        }

        for (int i = 0; i < segments; i++)
        {
            int b0 = i * 4;
            int b1 = (i + 1) * 4;
            // Vertical ribbon
            tris.Add(b0); tris.Add(b1); tris.Add(b0 + 1);
            tris.Add(b1); tris.Add(b1 + 1); tris.Add(b0 + 1);
            // Horizontal ribbon so visible from high angles too
            tris.Add(b0 + 2); tris.Add(b1 + 2); tris.Add(b0 + 3);
            tris.Add(b1 + 2); tris.Add(b1 + 3); tris.Add(b0 + 3);
        }

        var mesh = Track(new Mesh());
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetColors(cols);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        CreateMeshObject(name, parent, mesh, mat);
    }

    // -------------------------------------------------------------------------
    // Sparse Alpha-Cutout Grass Tufts & Distant Dead Trees
    // -------------------------------------------------------------------------
    static void BuildGrassTufts(Transform parent, Material matGrass)
    {
        var g = new GameObject("GrassTufts").transform;
        g.SetParent(parent, false);
        var rng = new System.Random(2026);

        void PlaceTuft(float x, float z, float scaleMin = 0.42f, float scaleMax = 0.78f)
        {
            float y = TerrainHeight(x, z);
            float w = scaleMin + (float)rng.NextDouble() * (scaleMax - scaleMin);
            float h = w * (0.72f + (float)rng.NextDouble() * 0.42f);
            float tint = 0.84f + (float)rng.NextDouble() * 0.28f;
            var obj = AddCrossedPlanes("Tuft", g, new Vector3(x, y - 0.04f, z), w, h, matGrass,
                new Color(tint, tint, tint * 0.96f, 1f));
            obj.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 180f, 0f);
        }

        // Foreground roadside edges & center median
        for (int i = 0; i < 36; i++)
        {
            float z = 1.5f + (float)rng.NextDouble() * 26f;
            float rc = RoadCenterX(z);
            float side = rng.NextDouble() < 0.5 ? -1f : 1f;
            float offset = 2.0f + (float)rng.NextDouble() * 3.8f;
            PlaceTuft(rc + side * offset, z);
        }

        // Sparse dead grass patches right in the road median between wheel tracks
        for (int i = 0; i < 14; i++)
        {
            float z = 2.5f + (float)rng.NextDouble() * 18f;
            float x = RoadCenterX(z) + ((float)rng.NextDouble() - 0.5f) * 0.7f;
            PlaceTuft(x, z, 0.28f, 0.44f);
        }

        // Cluster around scarecrow post base
        for (int i = 0; i < 14; i++)
        {
            float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
            float rad = 0.35f + (float)rng.NextDouble() * 2.1f;
            PlaceTuft(3.5f + Mathf.Cos(ang) * rad, 11.2f + Mathf.Sin(ang) * rad, 0.45f, 0.82f);
        }

        // Along scarecrow back fence
        for (int i = 0; i < 12; i++)
        {
            float t = (float)rng.NextDouble();
            float x = Mathf.Lerp(2.8f, 11.4f, t) + ((float)rng.NextDouble() - 0.5f) * 1.1f;
            float z = Mathf.Lerp(15.2f, 17.6f, t) + ((float)rng.NextDouble() - 0.5f) * 1.1f;
            PlaceTuft(x, z);
        }

        // Around farmhouse hilltop fence & porch base
        for (int i = 0; i < 20; i++)
        {
            float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
            float rad = 4.5f + (float)rng.NextDouble() * 5.2f;
            PlaceTuft(12.5f + Mathf.Cos(ang) * rad, 41.5f + Mathf.Sin(ang) * rad, 0.55f, 0.95f);
        }
    }

    static void BuildDeadTrees(Transform parent, Material matBark)
    {
        var g = new GameObject("DistantDeadTrees").transform;
        g.SetParent(parent, false);
        var rng = new System.Random(4242);

        Vector2[] spots =
        {
            new Vector2(-18f, 56f), new Vector2(-11f, 64f), new Vector2(-4f, 68f),
            new Vector2(3.5f, 62f), new Vector2(18f, 55f), new Vector2(24f, 48f),
            new Vector2(-22f, 46f), new Vector2(9f, 58f)
        };

        for (int i = 0; i < spots.Length; i++)
        {
            float x = spots[i].x;
            float z = spots[i].y;
            float y = TerrainHeight(x, z);
            var t = new GameObject($"DeadTree_{i}").transform;
            t.SetParent(g, false);
            t.position = new Vector3(x, y - 0.25f, z);
            float h = 5.2f + (float)rng.NextDouble() * 3.8f;
            AddBox("Trunk", t, new Vector3(0f, h * 0.5f, 0f), new Vector3(0.32f, h, 0.32f),
                new Vector3(((float)rng.NextDouble() - 0.5f) * 8f, 0f, ((float)rng.NextDouble() - 0.5f) * 10f), matBark, new Color(0.65f, 0.65f, 0.65f));
            for (int b = 0; b < 5; b++)
            {
                float bh = h * (0.38f + b * 0.13f);
                float blen = 1.4f + (float)rng.NextDouble() * 1.9f;
                float yaw = b * 74f + (float)rng.NextDouble() * 55f;
                var br = new GameObject($"Branch_{b}").transform;
                br.SetParent(t, false);
                br.localPosition = new Vector3(0f, bh, 0f);
                br.localRotation = Quaternion.Euler(((float)rng.NextDouble() - 0.5f) * 18f, yaw, 32f + (float)rng.NextDouble() * 34f);
                AddBox("Limb", br, new Vector3(0f, blen * 0.5f, 0f), new Vector3(0.10f, blen, 0.10f), Vector3.zero, matBark, new Color(0.65f, 0.65f, 0.65f));
                // One gnarled crooked sub-twig
                AddBox("Twig", br, new Vector3(0.22f, blen * 0.82f, 0f), new Vector3(0.06f, blen * 0.55f, 0.06f), new Vector3(0f, 0f, -38f), matBark, new Color(0.62f, 0.62f, 0.62f));
            }
        }
    }

    // -------------------------------------------------------------------------
    // Mesh Helpers (Flat-Shaded Low Poly)
    // -------------------------------------------------------------------------
    static GameObject CreateMeshObject(string name, Transform parent, Mesh mesh, Material mat, Vector3 localPos = default)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var mf = go.AddComponent<MeshFilter>();
        mf.sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        return go;
    }

    static GameObject AddBox(string name, Transform parent, Vector3 localPos, Vector3 size, Vector3 localEuler, Material mat, Color color)
    {
        var mesh = Track(BuildBoxMesh(size, color, color, color, 1.0f));
        var go = CreateMeshObject(name, parent, mesh, mat, localPos);
        go.transform.localRotation = Quaternion.Euler(localEuler);
        return go;
    }

    static GameObject BuildBoxGraded(string name, Transform parent, Vector3 localPos, Vector3 size, Vector3 localEuler,
        Material mat, Color bottom, Color mid, Color top, float uvScale)
    {
        var mesh = Track(BuildBoxMesh(size, bottom, mid, top, uvScale));
        var go = CreateMeshObject(name, parent, mesh, mat, localPos);
        go.transform.localRotation = Quaternion.Euler(localEuler);
        return go;
    }

    static Mesh BuildBoxMesh(Vector3 size, Color bottom, Color mid, Color top, float uvScale)
    {
        Vector3 hs = size * 0.5f;
        var v = new List<Vector3>();
        var uv = new List<Vector2>();
        var col = new List<Color>();
        var tri = new List<int>();

        void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float uw, float uh, Color ca, Color cb, Color cc, Color cd)
        {
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            uv.Add(new Vector2(0, 0));
            uv.Add(new Vector2(0, uh * uvScale * 0.35f));
            uv.Add(new Vector2(uw * uvScale * 0.35f, uh * uvScale * 0.35f));
            uv.Add(new Vector2(uw * uvScale * 0.35f, 0));
            col.Add(ca); col.Add(cb); col.Add(cc); col.Add(cd);
            tri.Add(i); tri.Add(i + 1); tri.Add(i + 2);
            tri.Add(i); tri.Add(i + 2); tri.Add(i + 3);
        }

        // Front (-Z)
        Face(new Vector3(-hs.x, -hs.y, -hs.z), new Vector3(-hs.x, hs.y, -hs.z), new Vector3(hs.x, hs.y, -hs.z), new Vector3(hs.x, -hs.y, -hs.z), size.x, size.y, bottom, top, top, bottom);
        // Back (+Z)
        Face(new Vector3(hs.x, -hs.y, hs.z), new Vector3(hs.x, hs.y, hs.z), new Vector3(-hs.x, hs.y, hs.z), new Vector3(-hs.x, -hs.y, hs.z), size.x, size.y, bottom, top, top, bottom);
        // Left (-X)
        Face(new Vector3(-hs.x, -hs.y, hs.z), new Vector3(-hs.x, hs.y, hs.z), new Vector3(-hs.x, hs.y, -hs.z), new Vector3(-hs.x, -hs.y, -hs.z), size.z, size.y, bottom, top, top, bottom);
        // Right (+X)
        Face(new Vector3(hs.x, -hs.y, -hs.z), new Vector3(hs.x, hs.y, -hs.z), new Vector3(hs.x, hs.y, hs.z), new Vector3(hs.x, -hs.y, hs.z), size.z, size.y, bottom, top, top, bottom);
        // Top (+Y)
        Face(new Vector3(-hs.x, hs.y, -hs.z), new Vector3(-hs.x, hs.y, hs.z), new Vector3(hs.x, hs.y, hs.z), new Vector3(hs.x, hs.y, -hs.z), size.x, size.z, mid, mid, mid, mid);
        // Bottom (-Y)
        Face(new Vector3(-hs.x, -hs.y, hs.z), new Vector3(-hs.x, -hs.y, -hs.z), new Vector3(hs.x, -hs.y, -hs.z), new Vector3(hs.x, -hs.y, hs.z), size.x, size.z, bottom, bottom, bottom, bottom);

        var mesh = new Mesh();
        mesh.SetVertices(v);
        mesh.SetUVs(0, uv);
        mesh.SetColors(col);
        mesh.SetTriangles(tri, 0);
        mesh.RecalculateNormals();
        return mesh;
    }

    static GameObject AddCrossedPlanes(string name, Transform parent, Vector3 basePos, float width, float height, Material mat, Color col)
    {
        float hw = width * 0.5f;
        var mesh = Track(new Mesh());
        mesh.vertices = new[]
        {
            new Vector3(-hw, 0f, 0f), new Vector3(-hw, height, 0f), new Vector3(hw, height, 0f), new Vector3(hw, 0f, 0f),
            new Vector3(0f, 0f, -hw), new Vector3(0f, height, -hw), new Vector3(0f, height, hw), new Vector3(0f, 0f, hw)
        };
        mesh.uv = new[]
        {
            new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0),
            new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0)
        };
        mesh.colors = new[] { col, col, col, col, col, col, col, col };
        mesh.triangles = new[] { 0, 1, 2, 0, 2, 3, 4, 5, 6, 4, 6, 7 };
        mesh.RecalculateNormals();
        return CreateMeshObject(name, parent, mesh, mat, basePos);
    }

    static Mesh CreateTaperedCoatMesh(float topR, float botR, float height, float flareZ)
    {
        int sides = 6;
        var v = new List<Vector3>();
        var uv = new List<Vector2>();
        var col = new List<Color>();
        var tri = new List<int>();
        float yTop = height * 0.5f;
        float yBot = -height * 0.5f;

        for (int i = 0; i < sides; i++)
        {
            float a0 = (i / (float)sides) * Mathf.PI * 2f;
            float a1 = ((i + 1) / (float)sides) * Mathf.PI * 2f;
            Vector3 p00 = new Vector3(Mathf.Cos(a0) * botR, yBot, Mathf.Sin(a0) * (botR - flareZ * 0.35f));
            Vector3 p01 = new Vector3(Mathf.Cos(a0) * topR, yTop, Mathf.Sin(a0) * (topR * 0.72f));
            Vector3 p11 = new Vector3(Mathf.Cos(a1) * topR, yTop, Mathf.Sin(a1) * (topR * 0.72f));
            Vector3 p10 = new Vector3(Mathf.Cos(a1) * botR, yBot, Mathf.Sin(a1) * (botR - flareZ * 0.35f));

            int idx = v.Count;
            v.Add(p00); v.Add(p01); v.Add(p11); v.Add(p10);
            uv.Add(new Vector2(i / (float)sides, 0f));
            uv.Add(new Vector2(i / (float)sides, 1f));
            uv.Add(new Vector2((i + 1) / (float)sides, 1f));
            uv.Add(new Vector2((i + 1) / (float)sides, 0f));
            Color cBot = new Color(0.84f, 0.84f, 0.82f, 1f);
            Color cTop = Color.white;
            col.Add(cBot); col.Add(cTop); col.Add(cTop); col.Add(cBot);
            tri.Add(idx); tri.Add(idx + 1); tri.Add(idx + 2);
            tri.Add(idx); tri.Add(idx + 2); tri.Add(idx + 3);
        }

        var mesh = new Mesh();
        mesh.SetVertices(v);
        mesh.SetUVs(0, uv);
        mesh.SetColors(col);
        mesh.SetTriangles(tri, 0);
        mesh.RecalculateNormals();
        return mesh;
    }

    static Mesh CreateCrookedDiscMesh(float radius, float height, int sides, int seed)
    {
        var rng = new System.Random(seed);
        var v = new List<Vector3>();
        var uv = new List<Vector2>();
        var col = new List<Color>();
        var tri = new List<int>();
        var topPts = new Vector3[sides];
        var botPts = new Vector3[sides];
        for (int i = 0; i < sides; i++)
        {
            float ang = (i / (float)sides) * Mathf.PI * 2f;
            float r = radius * (0.88f + (float)rng.NextDouble() * 0.2f);
            float droop = ((float)rng.NextDouble() - 0.5f) * 0.08f;
            topPts[i] = new Vector3(Mathf.Cos(ang) * r, height * 0.5f + droop, Mathf.Sin(ang) * r);
            botPts[i] = new Vector3(Mathf.Cos(ang) * r, -height * 0.5f + droop, Mathf.Sin(ang) * r);
        }
        for (int i = 0; i < sides; i++)
        {
            int n = (i + 1) % sides;
            int idx = v.Count;
            v.Add(Vector3.up * height * 0.5f); v.Add(topPts[n]); v.Add(topPts[i]);
            uv.Add(Vector2.zero); uv.Add(Vector2.zero); uv.Add(Vector2.zero);
            col.Add(Color.white); col.Add(Color.white); col.Add(Color.white);
            tri.Add(idx); tri.Add(idx + 1); tri.Add(idx + 2);

            idx = v.Count;
            v.Add(Vector3.down * height * 0.5f); v.Add(botPts[i]); v.Add(botPts[n]);
            uv.Add(Vector2.zero); uv.Add(Vector2.zero); uv.Add(Vector2.zero);
            col.Add(new Color(0.7f, 0.7f, 0.7f)); col.Add(new Color(0.7f, 0.7f, 0.7f)); col.Add(new Color(0.7f, 0.7f, 0.7f));
            tri.Add(idx); tri.Add(idx + 1); tri.Add(idx + 2);
        }
        var mesh = new Mesh();
        mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetColors(col); mesh.SetTriangles(tri, 0);
        mesh.RecalculateNormals();
        return mesh;
    }

    static Mesh CreateTaperedHatCrownMesh(float botR, float topR, float height, int sides)
    {
        var v = new List<Vector3>();
        var uv = new List<Vector2>();
        var col = new List<Color>();
        var tri = new List<int>();
        for (int i = 0; i < sides; i++)
        {
            float a0 = (i / (float)sides) * Mathf.PI * 2f;
            float a1 = ((i + 1) / (float)sides) * Mathf.PI * 2f;
            Vector3 p00 = new Vector3(Mathf.Cos(a0) * botR, 0f, Mathf.Sin(a0) * botR);
            Vector3 p01 = new Vector3(Mathf.Cos(a0) * topR, height, Mathf.Sin(a0) * topR);
            Vector3 p11 = new Vector3(Mathf.Cos(a1) * topR, height, Mathf.Sin(a1) * topR);
            Vector3 p10 = new Vector3(Mathf.Cos(a1) * botR, 0f, Mathf.Sin(a1) * botR);
            int idx = v.Count;
            v.Add(p00); v.Add(p01); v.Add(p11); v.Add(p10);
            for (int k = 0; k < 4; k++) { uv.Add(Vector2.zero); col.Add(Color.white); }
            tri.Add(idx); tri.Add(idx + 1); tri.Add(idx + 2);
            tri.Add(idx); tri.Add(idx + 2); tri.Add(idx + 3);

            idx = v.Count;
            v.Add(new Vector3(0f, height, 0f)); v.Add(p11); v.Add(p01);
            for (int k = 0; k < 3; k++) { uv.Add(Vector2.zero); col.Add(Color.white); }
            tri.Add(idx); tri.Add(idx + 1); tri.Add(idx + 2);
        }
        var mesh = new Mesh();
        mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetColors(col); mesh.SetTriangles(tri, 0);
        mesh.RecalculateNormals();
        return mesh;
    }

    // -------------------------------------------------------------------------
    // Procedural Nearest-Neighbor Low-Res Textures (64x64–128x64)
    // -------------------------------------------------------------------------
    static Texture2D NewTex(int w, int h, FilterMode filter = FilterMode.Point)
    {
        var t = Track(new Texture2D(w, h, TextureFormat.RGBA32, false));
        t.filterMode = filter;
        t.wrapMode = TextureWrapMode.Repeat;
        return t;
    }

    static Texture2D MakeSolidTex(Color c)
    {
        var t = NewTex(4, 4);
        var px = new Color[16];
        for (int i = 0; i < 16; i++) px[i] = c;
        t.SetPixels(px);
        t.Apply(false, false);
        return t;
    }

    static Texture2D MakeNoiseTex(int w, int h, Color baseCol, float variance, int seed)
    {
        var rng = new System.Random(seed);
        var t = NewTex(w, h);
        var px = new Color[w * h];
        for (int i = 0; i < px.Length; i++)
        {
            float d = ((float)rng.NextDouble() - 0.5f) * 2f * variance;
            px[i] = ClampCol(new Color(baseCol.r + d, baseCol.g + d, baseCol.b + d, 1f));
        }
        t.SetPixels(px);
        t.Apply(false, false);
        return t;
    }

    static Texture2D MakeGroundTex(int w, int h, int seed)
    {
        var rng = new System.Random(seed);
        var t = NewTex(w, h);
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float v = 0.88f + ((float)rng.NextDouble() - 0.5f) * 0.28f;
                // Coarse 2x2 pixel clumping for authentic PS1 ground grain
                if (((x / 2) + (y / 2)) % 3 == 0) v -= 0.06f;
                if (rng.NextDouble() > 0.94) v -= 0.14f;
                px[y * w + x] = ClampCol(new Color(v, v, v, 1f));
            }
        }
        t.SetPixels(px);
        t.Apply(false, false);
        return t;
    }

    static Texture2D MakeWoodPlanksTex(int w, int h, int seed)
    {
        var rng = new System.Random(seed);
        var t = NewTex(w, h);
        var px = new Color[w * h];
        int plankH = 8;
        for (int y = 0; y < h; y++)
        {
            int pIdx = y / plankH;
            float plankShade = 0.86f + ((float)new System.Random(seed + pIdx * 17).NextDouble() - 0.5f) * 0.24f;
            bool seam = (y % plankH == 0);
            for (int x = 0; x < w; x++)
            {
                float grain = ((float)rng.NextDouble() - 0.5f) * 0.09f;
                bool vJoint = ((x + pIdx * 23) % 44 == 0);
                Color c = ColWood * (plankShade + grain);
                if (seam || vJoint) c *= 0.48f;
                px[y * w + x] = ClampCol(c);
            }
        }
        t.SetPixels(px);
        t.Apply(false, false);
        return t;
    }

    static Texture2D MakeVerticalWoodTex(int w, int h, Color baseCol, int seed)
    {
        var rng = new System.Random(seed);
        var t = NewTex(w, h);
        var px = new Color[w * h];
        for (int x = 0; x < w; x++)
        {
            float streak = 0.92f + ((float)rng.NextDouble() - 0.5f) * 0.22f;
            for (int y = 0; y < h; y++)
            {
                float d = ((float)rng.NextDouble() - 0.5f) * 0.08f;
                Color c = baseCol * (streak + d);
                if (x % 16 == 0 && rng.NextDouble() > 0.3) c *= 0.65f;
                px[y * w + x] = ClampCol(c);
            }
        }
        t.SetPixels(px);
        t.Apply(false, false);
        return t;
    }

    internal static Texture2D MakeRoofTex(int w, int h, int seed)
    {
        var rng = new System.Random(seed);
        var t = NewTex(w, h);
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            int row = y / 6;
            bool rowEdge = (y % 6 == 0);
            for (int x = 0; x < w; x++)
            {
                bool tileEdge = ((x + (row % 2) * 4) % 8 == 0);
                float v = 0.85f + ((float)rng.NextDouble() - 0.5f) * 0.26f;
                Color c = ColRoofDark * v;
                if (rowEdge || tileEdge) c *= 0.52f;
                px[y * w + x] = ClampCol(c);
            }
        }
        t.SetPixels(px);
        t.Apply(false, false);
        return t;
    }

    internal static Texture2D MakeStoneTex(int w, int h, int seed)
    {
        var rng = new System.Random(seed);
        var t = NewTex(w, h);
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            int row = y / 8;
            bool mortarH = (y % 8 == 0);
            for (int x = 0; x < w; x++)
            {
                int off = (row % 2) * 6;
                int colIdx = (x + off) / 12;
                bool mortarV = ((x + off) % 12 == 0);
                float sShade = 0.84f + ((float)new System.Random(seed + row * 31 + colIdx * 11).NextDouble() - 0.5f) * 0.26f;
                float n = ((float)rng.NextDouble() - 0.5f) * 0.1f;
                Color c = (mortarH || mortarV) ? ColStone * 0.45f : ColStone * (sShade + n);
                px[y * w + x] = ClampCol(c);
            }
        }
        t.SetPixels(px);
        t.Apply(false, false);
        return t;
    }

    internal static Texture2D MakeBurlapTex(int w, int h, bool drawSmiley, int seed)
    {
        var rng = new System.Random(seed);
        var t = NewTex(w, h);
        t.wrapMode = TextureWrapMode.Clamp;
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float weave = ((x % 2 == 0) ^ (y % 2 == 0)) ? 0.94f : 1.03f;
                float noise = ((float)rng.NextDouble() - 0.5f) * 0.08f;
                Color c = ColBurlap * (weave + noise);
                px[y * w + x] = ClampCol(c);
            }
        }

        if (drawSmiley)
        {
            void Dot(int cx, int cy, int r)
            {
                for (int dy = -r; dy <= r; dy++)
                {
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (dx * dx + dy * dy <= r * r + 1)
                        {
                            int pxX = cx + dx, pxY = cy + dy;
                            if (pxX >= 0 && pxX < w && pxY >= 0 && pxY < h)
                                px[pxY * w + pxX] = ColCrowBlack;
                        }
                    }
                }
            }
            // Slightly uneven crude unsettling black dot eyes
            Dot(22, 41, 3);
            Dot(43, 39, 3);

            // Wide unsettling curved grin
            for (int x = 14; x <= 50; x++)
            {
                float norm = (x - 32f) / 18f;
                int gy = Mathf.RoundToInt(17f + norm * norm * 10f);
                Dot(x, gy, 1);
                if (x % 9 == 0) Dot(x, gy - 1, 1);
            }
        }

        t.SetPixels(px);
        t.Apply(false, false);
        return t;
    }

    internal static Texture2D MakeCoatTex(int w, int h, int seed)
    {
        var rng = new System.Random(seed);
        var t = NewTex(w, h);
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                // Sharp jagged triangular tattered hem along bottom 24%
                float tooth = Mathf.Abs(((x % 12) / 6f) - 1f); // 0..1 sawtooth
                int hemLine = Mathf.RoundToInt(tooth * 15f) + ((x / 12) % 2) * 3;
                float a = y >= hemLine ? 1f : 0f;
                float n = ((float)rng.NextDouble() - 0.5f) * 0.14f;
                Color c = ColCoat * (0.94f + n);
                // Vertical dirty weave streaks
                if (x % 5 == 0) c *= 0.88f;
                px[y * w + x] = new Color(Mathf.Clamp01(c.r), Mathf.Clamp01(c.g), Mathf.Clamp01(c.b), a);
            }
        }
        t.SetPixels(px);
        t.Apply(false, false);
        return t;
    }

    internal static Texture2D MakeGrassTuftTex(int w, int h, int seed)
    {
        var rng = new System.Random(seed);
        var t = NewTex(w, h);
        t.wrapMode = TextureWrapMode.Clamp;
        var px = new Color[w * h];
        for (int i = 0; i < px.Length; i++) px[i] = new Color(0, 0, 0, 0);

        int blades = 11;
        for (int b = 0; b < blades; b++)
        {
            float baseX = 3f + (b / (float)(blades - 1)) * (w - 6f);
            float height = 12f + (float)rng.NextDouble() * (h - 14f);
            float lean = ((float)rng.NextDouble() - 0.5f) * 10f;
            Color bladeCol = rng.NextDouble() < 0.35 ? ColGrassStraw : ColGrassOlive;
            for (int y = 0; y < (int)height && y < h; y++)
            {
                float tf = y / height;
                int bx = Mathf.RoundToInt(baseX + lean * tf * tf);
                int halfW = tf < 0.55f ? 1 : 0;
                for (int dx = -halfW; dx <= halfW; dx++)
                {
                    int xx = bx + dx;
                    if (xx >= 0 && xx < w)
                    {
                        float shade = Mathf.Lerp(0.65f, 1.08f, tf);
                        px[y * w + xx] = new Color(
                            Mathf.Clamp01(bladeCol.r * shade),
                            Mathf.Clamp01(bladeCol.g * shade),
                            Mathf.Clamp01(bladeCol.b * shade), 1f);
                    }
                }
            }
        }
        t.SetPixels(px);
        t.Apply(false, false);
        return t;
    }

    internal static Texture2D MakeSmokeTex(int w, int h, int seed)
    {
        var rng = new System.Random(seed);
        var t = NewTex(w, h);
        t.wrapMode = TextureWrapMode.Clamp;
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            float tf = y / (float)(h - 1);
            float cx = w * 0.5f + Mathf.Sin(tf * 5.2f) * 3.8f;
            float radius = Mathf.Lerp(3.8f, 7.6f, tf);
            for (int x = 0; x < w; x++)
            {
                float dist = Mathf.Abs(x - cx) / radius;
                float density = (1f - dist) * (1f - tf * 0.52f);
                // Dithered pixelated alpha cutout smoke wisp clearly visible against misty sky
                float dither = (float)rng.NextDouble() * 0.42f;
                float a = (density - dither > 0.22f) ? 1f : 0f;
                float g = Mathf.Lerp(0.42f, 0.58f, tf);
                px[y * w + x] = new Color(g, g, g + 0.01f, a);
            }
        }
        t.SetPixels(px);
        t.Apply(false, false);
        return t;
    }

    internal static Texture2D MakeSkyTex(int w, int h, int seed)
    {
        var rng = new System.Random(seed);
        var t = NewTex(w, h, FilterMode.Bilinear);
        t.wrapMode = TextureWrapMode.Repeat;
        var px = new Color[w * h];

        for (int y = 0; y < h; y++)
        {
            float vf = y / (float)(h - 1);
            for (int x = 0; x < w; x++)
            {
                float uf = x / (float)w;
                float a = uf * Mathf.PI * 2f;
                // Soft layered overcast stratocumulus storm clouds
                float wave1 = Mathf.Sin(a * 3f + vf * 4.8f) * 0.5f + 0.5f;
                float wave2 = Mathf.Cos(a * 7f - vf * 9.5f + 1.2f) * 0.5f + 0.5f;
                float wave3 = Mathf.Sin(a * 12f + vf * 16.0f) * 0.5f + 0.5f;
                float wave4 = Mathf.Cos(a * 19f - vf * 24.0f + 0.4f) * 0.5f + 0.5f;
                float cloud = wave1 * 0.44f + wave2 * 0.28f + wave3 * 0.18f + wave4 * 0.10f;
                float grain = ((float)rng.NextDouble() - 0.5f) * 0.018f;

                float tone = Mathf.Lerp(0.48f, 0.66f, cloud) + grain;
                // Blend horizon band seamlessly toward mist grey (#B4B4B8 -> 0.706)
                float hBlend = SmoothStep(0.36f, 0.0f, vf);
                tone = Mathf.Lerp(tone, 0.706f, hBlend);
                px[y * w + x] = ClampCol(new Color(tone, tone, tone + 0.014f, 1f));
            }
        }
        t.SetPixels(px);
        t.Apply(false, false);
        return t;
    }
}
