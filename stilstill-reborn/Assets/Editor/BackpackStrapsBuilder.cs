using System;
using System.Collections.Generic;
using System.Linq;
using MistAndEcho.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BackpackStrapsBuilder
{
    public const string AssetPath = "Assets/_Game/Data/Chapter01/Story/BackpackStraps.asset";

    [MenuItem("Stilstill/Chapter 01/Rebuild Backpack Straps")]
    public static string BuildAndAttach()
    {
        var active = EditorSceneManager.GetActiveScene();
        if (active.path != "Assets/Scenes/Chapter01_Veil.unity")
            active = EditorSceneManager.OpenScene("Assets/Scenes/Chapter01_Veil.unity");

        var mover = UnityEngine.Object.FindAnyObjectByType<ThirdPersonMover>();
        if (!mover) throw new InvalidOperationException("ThirdPersonMover not found");
        var ashfall = mover.transform.Find("Ashfall");
        if (!ashfall) throw new InvalidOperationException("Ashfall child not found");
        var bodyTr = ashfall.Find("Body");
        if (!bodyTr) throw new InvalidOperationException("Ashfall/Body not found");
        var body = bodyTr.GetComponent<SkinnedMeshRenderer>();
        var bodyMesh = body.sharedMesh;
        var bones = body.bones;
        var bindposes = bodyMesh.bindposes;

        // Locate torso bones allowed for strap skinning (never arms/hands)
        var allowedBones = new HashSet<string> { "spine", "spine.001", "spine.002", "shoulder.L", "shoulder.R" };
        int spine2Idx = Array.FindIndex(bones, b => b && b.name == "spine.002");
        int spine1Idx = Array.FindIndex(bones, b => b && b.name == "spine.001");
        int spine0Idx = Array.FindIndex(bones, b => b && b.name == "spine");
        if (spine2Idx < 0) throw new InvalidOperationException("spine.002 bone not found");

        // Bake current Edit-Mode pose into Ashfall local space and build a torso-only collider
        var baked = new Mesh();
        body.BakeMesh(baked);
        var bVerts = baked.vertices;
        var aVerts = new Vector3[bVerts.Length];
        for (int i = 0; i < bVerts.Length; i++)
            aVerts[i] = ashfall.InverseTransformPoint(body.transform.TransformPoint(bVerts[i]));

        var bWeights = bodyMesh.boneWeights;
        bool[] isTorsoVert = new bool[bVerts.Length];
        for (int i = 0; i < bVerts.Length; i++)
        {
            string bn = bones[bWeights[i].boneIndex0] ? bones[bWeights[i].boneIndex0].name : "";
            isTorsoVert[i] = allowedBones.Contains(bn);
        }

        // Collect torso-only triangles (in Ashfall local space, for exact surface projection)
        var torsoTris = new List<int>();
        var srcTris = baked.triangles;
        for (int i = 0; i < srcTris.Length; i += 3)
        {
            int a = srcTris[i], b = srcTris[i + 1], c = srcTris[i + 2];
            if (isTorsoVert[a] && isTorsoVert[b] && isTorsoVert[c])
            {
                torsoTris.Add(a);
                torsoTris.Add(b);
                torsoTris.Add(c);
            }
        }
        var torsoMesh = new Mesh { vertices = aVerts, triangles = torsoTris.ToArray() };
        torsoMesh.RecalculateNormals();
        torsoMesh.RecalculateBounds();

        // Build temporary world-space MeshCollider for raycasts
        var colGo = new GameObject("_tmp_torso_col");
        colGo.transform.SetPositionAndRotation(ashfall.position, ashfall.rotation);
        colGo.transform.localScale = ashfall.lossyScale;
        var mc = colGo.AddComponent<MeshCollider>();
        mc.sharedMesh = torsoMesh;
        Physics.SyncTransforms();

        // Precompute skin matrices for every bone: bones[i].localToWorld * bindposes[i]
        var boneMats = new Matrix4x4[bones.Length];
        for (int i = 0; i < bones.Length; i++)
            boneMats[i] = bones[i] ? bones[i].localToWorldMatrix * bindposes[i] : Matrix4x4.identity;

        var outVerts = new List<Vector3>();
        var outNorms = new List<Vector3>();
        var outUVs = new List<Vector2>();
        var outWeights = new List<BoneWeight>();
        var strapTris = new List<int>();
        var buckleTris = new List<int>();

        const int segs = 40;
        try
        {
            // Helper: project a strap centerline point onto the jacket surface + clearance
            Vector3 FitToTorso(Vector3 localPt, Vector3 localOutHint, float clearance)
            {
                // Keep backpack anchor points unprojected so ends enter cleanly inside Satchel
                if (localPt.z < -0.105f) return localPt;

                Vector3 outDirW = ashfall.TransformDirection(localOutHint.normalized);
                Vector3 ptW = ashfall.TransformPoint(localPt);
                Ray ray = new Ray(ptW + outDirW * 0.16f, -outDirW);
                if (mc.Raycast(ray, out var hit, 0.30f))
                {
                    Vector3 hitLocal = ashfall.InverseTransformPoint(hit.point);
                    Vector3 nLocal = ashfall.InverseTransformDirection(hit.normal).normalized;
                    // Smooth blend between ray hit offset and outward hint
                    Vector3 pushDir = Vector3.Slerp(localOutHint.normalized, nLocal, 0.35f).normalized;
                    return hitLocal + pushDir * clearance;
                }
                return localPt;
            }

            // Helper: compute torso-only bone weights blended to spine.002 near backpack ends
            BoneWeight ComputeWeights(Vector3 ashfallLocal, float t)
            {
                // Smoothly weld ends (inside/near Satchel) to 100% spine.002
                float weld = 0f;
                if (t < 0.16f) weld = Mathf.SmoothStep(1f, 0f, t / 0.16f);
                else if (t > 0.84f) weld = Mathf.SmoothStep(1f, 0f, (1f - t) / 0.16f);
                if (ashfallLocal.z < -0.11f) weld = Mathf.Max(weld, Mathf.InverseLerp(-0.10f, -0.13f, ashfallLocal.z));

                int bestIdx = -1;
                float bestDist = float.MaxValue;
                for (int i = 0; i < aVerts.Length; i++)
                {
                    if (!isTorsoVert[i]) continue;
                    float d = (aVerts[i] - ashfallLocal).sqrMagnitude;
                    if (d < bestDist) { bestDist = d; bestIdx = i; }
                }

                var acc = new Dictionary<int, float>();
                void Add(int bi, float w)
                {
                    if (w <= 0f || bi < 0 || bi >= bones.Length) return;
                    if (!bones[bi] || !allowedBones.Contains(bones[bi].name)) return;
                    acc[bi] = acc.TryGetValue(bi, out float cur) ? cur + w : w;
                }

                if (bestIdx >= 0)
                {
                    var bw = bWeights[bestIdx];
                    Add(bw.boneIndex0, bw.weight0);
                    Add(bw.boneIndex1, bw.weight1);
                    Add(bw.boneIndex2, bw.weight2);
                    Add(bw.boneIndex3, bw.weight3);
                }

                // Fallback to nearest spine bone if empty
                if (acc.Count == 0)
                    acc[ashfallLocal.y > 1.28f ? spine2Idx : (ashfallLocal.y > 1.15f ? spine1Idx : spine0Idx)] = 1f;

                float sum = acc.Values.Sum();
                var blended = new Dictionary<int, float>();
                foreach (var kv in acc)
                    blended[kv.Key] = (kv.Value / sum) * (1f - weld);
                if (weld > 0f)
                    blended[spine2Idx] = blended.TryGetValue(spine2Idx, out float c) ? c + weld : weld;

                var top = blended.OrderByDescending(kv => kv.Value).Take(4).ToList();
                float tsum = top.Sum(kv => kv.Value);
                var result = new BoneWeight();
                if (top.Count > 0) { result.boneIndex0 = top[0].Key; result.weight0 = top[0].Value / tsum; }
                if (top.Count > 1) { result.boneIndex1 = top[1].Key; result.weight1 = top[1].Value / tsum; }
                if (top.Count > 2) { result.boneIndex2 = top[2].Key; result.weight2 = top[2].Value / tsum; }
                if (top.Count > 3) { result.boneIndex3 = top[3].Key; result.weight3 = top[3].Value / tsum; }
                return result;
            }

            Matrix4x4 SkinMatrix(BoneWeight bw)
            {
                var m = new Matrix4x4();
                void Accum(int bi, float w)
                {
                    if (w <= 0f) return;
                    var bm = boneMats[bi];
                    for (int r = 0; r < 16; r++) m[r] += bm[r] * w;
                }
                Accum(bw.boneIndex0, bw.weight0);
                Accum(bw.boneIndex1, bw.weight1);
                Accum(bw.boneIndex2, bw.weight2);
                Accum(bw.boneIndex3, bw.weight3);
                return m;
            }

            void AddVertex(Vector3 localPos, Vector3 localNormal, Vector2 uv, BoneWeight bw)
            {
                Vector3 wPos = ashfall.TransformPoint(localPos);
                Vector3 wNorm = ashfall.TransformDirection(localNormal).normalized;
                Matrix4x4 skin = SkinMatrix(bw);
                Matrix4x4 inv = skin.inverse;
                outVerts.Add(inv.MultiplyPoint3x4(wPos));
                outNorms.Add(inv.transpose.MultiplyVector(wNorm).normalized);
                outUVs.Add(uv);
                outWeights.Add(bw);
            }

            // Build Left (-1) and Right (+1) shoulder straps
            foreach (int side in new[] { -1, 1 })
            {
                // Anchor inside new compact Satchel top-back V-tabs -> over shoulder -> down chest -> under armpit -> Satchel bottom-side tabs
                Vector3[] ctrl = {
                    new(side * 0.092f, 1.316f, -0.128f), // P0: top-back leather tab anchor inside Satchel
                    new(side * 0.126f, 1.438f, -0.072f), // P1: upper V rising toward shoulder
                    new(side * 0.146f, 1.472f,  0.015f), // P2: shoulder crest (clear of collar)
                    new(side * 0.144f, 1.422f,  0.105f), // P3: collarbone
                    new(side * 0.138f, 1.330f,  0.150f), // P4: upper chest
                    new(side * 0.146f, 1.202f,  0.128f), // P5: mid-lower chest
                    new(side * 0.172f, 1.106f,  0.055f), // P6: lower ribcage (well below armpit)
                    new(side * 0.178f, 1.070f, -0.035f), // P7: side waist under arm
                    new(side * 0.138f, 1.058f, -0.134f), // P8: bottom-side leather tab anchor inside Satchel
                };

                // Outward surface-normal hint at each control point (in Ashfall local space)
                Vector3[] outHints = {
                    new(0f, 0.3f, -1f),
                    new(side * 0.15f, 0.90f, -0.40f),
                    new(side * 0.18f, 0.98f,  0.05f),
                    new(side * 0.15f, 0.65f,  0.75f),
                    new(side * 0.12f, 0.10f,  0.99f),
                    new(side * 0.22f, -0.05f, 0.97f),
                    new(side * 0.72f, -0.12f, 0.68f),
                    new(side * 0.98f, -0.10f, -0.12f),
                    new(side * 0.4f,  0f,    -0.9f),
                };

                var centers = new Vector3[segs + 1];
                var normals = new Vector3[segs + 1];
                var weights = new BoneWeight[segs + 1];

                for (int i = 0; i <= segs; i++)
                {
                    float t = i / (float)segs;
                    centers[i] = SampleCatmullRom(ctrl, t);
                    normals[i] = SampleCatmullRom(outHints, t).normalized;
                }

                // Project onto torso surface with smooth +0.008m inner-face clearance (padded thickness = 0.014m)
                for (int i = 0; i <= segs; i++)
                {
                    float t = i / (float)segs;
                    // Smooth anchor blending so P0/P8 stay welded inside Satchel
                    float fitWeight = 1f;
                    if (t < 0.14f) fitWeight = Mathf.SmoothStep(0f, 1f, t / 0.14f);
                    else if (t > 0.86f) fitWeight = Mathf.SmoothStep(0f, 1f, (1f - t) / 0.14f);

                    Vector3 fitted = FitToTorso(centers[i], normals[i], 0.011f);
                    centers[i] = Vector3.Lerp(centers[i], fitted, fitWeight);
                }

                // Gentle Laplacian smoothing (keep endpoints fixed) so strap silhouette is silky-smooth
                for (int pass = 0; pass < 3; pass++)
                {
                    var tmp = (Vector3[])centers.Clone();
                    for (int i = 1; i < segs; i++)
                        tmp[i] = centers[i] * 0.5f + (centers[i - 1] + centers[i + 1]) * 0.25f;
                    centers = tmp;
                }

                for (int i = 0; i <= segs; i++)
                    weights[i] = ComputeWeights(centers[i], i / (float)segs);

                // Compute smooth cross-section frames (tangent, normal/out, binormal/width)
                var tangents = new Vector3[segs + 1];
                var outs = new Vector3[segs + 1];
                var rights = new Vector3[segs + 1];
                float[] vCoord = new float[segs + 1];
                float totalLen = 0f;

                for (int i = 0; i <= segs; i++)
                {
                    Vector3 tan = (i == 0 ? centers[1] - centers[0] :
                                   i == segs ? centers[segs] - centers[segs - 1] :
                                   centers[i + 1] - centers[i - 1]).normalized;
                    tangents[i] = tan;

                    // Project outward hint perpendicular to tangent
                    Vector3 nrm = (normals[i] - tan * Vector3.Dot(normals[i], tan)).normalized;
                    Vector3 rgt = Vector3.Cross(nrm, tan).normalized;
                    if (Vector3.Dot(rgt, Vector3.right * side) < 0f && i > segs / 4 && i < segs * 3 / 4)
                    {
                        // Keep consistent winding around the strap
                    }
                    outs[i] = nrm;
                    rights[i] = rgt;
                    if (i > 0) totalLen += Vector3.Distance(centers[i - 1], centers[i]);
                    vCoord[i] = totalLen;
                }

                // 6-point rounded rectangular ribbon cross-section (flat back, beveled outer edges)
                int ringSize = 6;
                int baseStart = outVerts.Count;
                for (int i = 0; i <= segs; i++)
                {
                    float t = i / (float)segs;
                    // Sleeker vintage strap profile matching the new rucksack proportions
                    float width = Mathf.Lerp(0.039f, 0.028f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.42f, 0.78f, t)));
                    float thick = Mathf.Lerp(0.011f, 0.008f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.42f, 0.78f, t)));
                    float hw = width * 0.5f;
                    float ht = thick * 0.5f;

                    // Ring offsets in (right, out) plane
                    Vector2[] profile = {
                        new(-hw,      -ht * 0.65f),
                        new( hw,      -ht * 0.65f),
                        new( hw,       ht * 0.45f),
                        new( hw * 0.7f, ht),
                        new(-hw * 0.7f, ht),
                        new(-hw,       ht * 0.45f),
                    };
                    Vector2[] pNorms = {
                        new(-0.7f, -0.7f),
                        new( 0.7f, -0.7f),
                        new( 0.9f,  0.4f),
                        new( 0.25f, 0.97f),
                        new(-0.25f, 0.97f),
                        new(-0.9f,  0.4f),
                    };
                    // Map directly into Satchel_Albedo.png UV_LEATHER strip (u: 0.765..0.885, v: 0.06..0.46) with stitched outer face
                    float[] uProf = { 0.765f, 0.885f, 0.885f, 0.865f, 0.785f, 0.765f };
                    float vStrap = Mathf.Lerp(0.06f, 0.46f, Mathf.PingPong(vCoord[i] * 1.4f, 1f));

                    for (int k = 0; k < ringSize; k++)
                    {
                        Vector3 lp = centers[i] + rights[i] * profile[k].x + outs[i] * profile[k].y;
                        Vector3 ln = (rights[i] * pNorms[k].x + outs[i] * pNorms[k].y).normalized;
                        AddVertex(lp, ln, new Vector2(uProf[k], vStrap), weights[i]);
                    }
                }

                for (int i = 0; i < segs; i++)
                {
                    int r0 = baseStart + i * ringSize;
                    int r1 = baseStart + (i + 1) * ringSize;
                    for (int k = 0; k < ringSize; k++)
                    {
                        int kNext = (k + 1) % ringSize;
                        // Ensure outward-facing winding
                        strapTris.Add(r0 + k);
                        strapTris.Add(r0 + kNext);
                        strapTris.Add(r1 + kNext);

                        strapTris.Add(r0 + k);
                        strapTris.Add(r1 + kNext);
                        strapTris.Add(r1 + k);
                    }
                }

                // Add metallic chest adjustment buckle around t ≈ 0.56 (y ≈ 1.24 on front chest)
                int bIdx = Mathf.RoundToInt(segs * 0.56f);
                Vector3 bc = centers[bIdx];
                Vector3 bTan = tangents[bIdx];
                Vector3 bOut = outs[bIdx];
                Vector3 bRgt = rights[bIdx];
                BoneWeight bW = weights[bIdx];

                float bwHalf = 0.022f;
                float bhHalf = 0.014f;
                float btHalf = 0.009f;
                float bar = 0.0045f;

                void AddBuckleBox(Vector3 localOffset, Vector3 size)
                {
                    Vector3 hx = bRgt * (size.x * 0.5f);
                    Vector3 hy = bTan * (size.y * 0.5f);
                    Vector3 hz = bOut * (size.z * 0.5f);
                    Vector3 c = bc + bRgt * localOffset.x + bTan * localOffset.y + bOut * localOffset.z;

                    Vector3[] dirs = { bRgt, -bRgt, bTan, -bTan, bOut, -bOut };
                    foreach (var n in dirs)
                    {
                        Vector3 u = n == bRgt || n == -bRgt ? hy : hx;
                        Vector3 v = n == bTan || n == -bTan ? hz : (n == bRgt || n == -bRgt ? hz : hy);
                        Vector3 ext = n == bRgt || n == -bRgt ? hx : (n == bTan || n == -bTan ? hy : hz);
                        Vector3 fc = c + (Vector3.Dot(n, ext) >= 0 ? ext : -ext);
                        if (Vector3.Dot(Vector3.Cross(u, v), n) < 0) v = -v;
                        int s0 = outVerts.Count;
                        // Map directly into Satchel_Albedo.png UV_BRASS region (u: 0.92..0.97, v: 0.08..0.44)
                        AddVertex(fc - u - v, n, new Vector2(0.92f, 0.08f), bW);
                        AddVertex(fc + u - v, n, new Vector2(0.97f, 0.08f), bW);
                        AddVertex(fc + u + v, n, new Vector2(0.97f, 0.44f), bW);
                        AddVertex(fc - u + v, n, new Vector2(0.92f, 0.44f), bW);
                        buckleTris.Add(s0); buckleTris.Add(s0 + 1); buckleTris.Add(s0 + 2);
                        buckleTris.Add(s0); buckleTris.Add(s0 + 2); buckleTris.Add(s0 + 3);
                    }
                }

                // 4-bar rectangular buckle frame hugging the strap
                AddBuckleBox(new Vector3(0f,  bhHalf - bar * 0.5f, 0.001f), new Vector3(bwHalf * 2f, bar, btHalf * 2f));
                AddBuckleBox(new Vector3(0f, -bhHalf + bar * 0.5f, 0.001f), new Vector3(bwHalf * 2f, bar, btHalf * 2f));
                AddBuckleBox(new Vector3(-bwHalf + bar * 0.5f, 0f, 0.001f), new Vector3(bar, bhHalf * 2f, btHalf * 2f));
                AddBuckleBox(new Vector3( bwHalf - bar * 0.5f, 0f, 0.001f), new Vector3(bar, bhHalf * 2f, btHalf * 2f));
            }
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(colGo);
            UnityEngine.Object.DestroyImmediate(torsoMesh);
            UnityEngine.Object.DestroyImmediate(baked);
        }

        // Clear existing asset in place so GUID is preserved and vertex/UV/bone buffers are replaced cleanly
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(AssetPath);
        if (mesh == null)
        {
            mesh = new Mesh { name = "BackpackStraps" };
            AssetDatabase.CreateAsset(mesh, AssetPath);
        }
        else
        {
            mesh.Clear();
            mesh.name = "BackpackStraps";
        }
        mesh.SetVertices(outVerts);
        mesh.SetNormals(outNorms);
        mesh.SetUVs(0, outUVs);
        mesh.boneWeights = outWeights.ToArray();
        mesh.bindposes = bindposes;
        mesh.subMeshCount = 2;
        mesh.SetTriangles(strapTris, 0);
        mesh.SetTriangles(buckleTris, 1);
        mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        AssetDatabase.SaveAssets();

        // Attach as LAST child of Player/Ashfall so Body stays first SkinnedMeshRenderer!
        var strapsTr = ashfall.Find("BackpackStraps");
        var strapsGo = strapsTr ? strapsTr.gameObject : new GameObject("BackpackStraps");
        strapsGo.transform.SetParent(ashfall, false);
        strapsGo.transform.localPosition = Vector3.zero;
        strapsGo.transform.localRotation = Quaternion.identity;
        strapsGo.transform.localScale = Vector3.one;
        strapsGo.transform.SetAsLastSibling();

        var smr = strapsGo.GetComponent<SkinnedMeshRenderer>();
        if (!smr) smr = strapsGo.AddComponent<SkinnedMeshRenderer>();
        smr.sharedMesh = mesh;
        smr.bones = bones;
        smr.rootBone = body.rootBone;
        smr.localBounds = body.localBounds;
        smr.shadowCastingMode = body.shadowCastingMode;
        smr.receiveShadows = body.receiveShadows;

        var matSatchel = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Data/Chapter01/Materials/Veil_Satchel.mat");
        smr.sharedMaterials = new[] { matSatchel, matSatchel };

        EditorUtility.SetDirty(strapsGo);
        EditorSceneManager.MarkSceneDirty(active);

        var firstSmr = ashfall.GetComponentInChildren<SkinnedMeshRenderer>();
        return $"BackpackStraps built: verts={mesh.vertexCount} strapTris={strapTris.Count / 3} buckleTris={buckleTris.Count / 3} | firstSMR={firstSmr.name} | assetSaved={AssetDatabase.Contains(mesh)}";
    }

    private static Vector3 SampleCatmullRom(Vector3[] pts, float t)
    {
        int n = pts.Length;
        float f = Mathf.Clamp01(t) * (n - 1);
        int i = Mathf.Min(Mathf.FloorToInt(f), n - 2);
        float u = f - i;

        Vector3 p0 = pts[Mathf.Max(0, i - 1)];
        Vector3 p1 = pts[i];
        Vector3 p2 = pts[i + 1];
        Vector3 p3 = pts[Mathf.Min(n - 1, i + 2)];

        float u2 = u * u;
        float u3 = u2 * u;
        return 0.5f * (
            (2f * p1) +
            (-p0 + p2) * u +
            (2f * p0 - 5f * p1 + 4f * p2 - p3) * u2 +
            (-p0 + 3f * p1 - 3f * p2 + p3) * u3
        );
    }
}
