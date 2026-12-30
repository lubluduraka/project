using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;
using Object = UnityEngine.Object;

public static partial class Chapter01Builder
{
    // The old batch kept only submesh 0 of Boundary.fbx (two rails, no posts).
    // Reuse the stop's timber profile. Each joint has its own vertical, not a
    // rotated copy of a post that leans as much as the hill.
    static Mesh ForestRailMesh(Transform road, MeshCollider ground)
    {
        var wood = new List<CombineInstance>();
        var posts = new HashSet<Vector2Int>();
        var post = RoundedTimber(new Vector3(.134f,.135f,1.58f), .015f);
        var rail = RoundedTimber(new Vector3(.083f,.102f,1), .009f);
        void Post(Vector3 p)
        {
            var key = new Vector2Int(RoundToInt(p.x * 10),RoundToInt(p.z * 10));
            if (!posts.Add(key)) return;
            var lean = Quaternion.Euler(-90, 14*Sin(p.z), 1.35f*Sin(p.x));
            wood.Add(new CombineInstance { mesh=post, transform=Matrix4x4.TRS(p+Vector3.up*.39f,lean,Vector3.one) });
        }
        foreach (Transform limit in road)
        {
            if (limit.name != "ForestLimit" || limit.position.z < RoadStart-11) continue;
            float length = limit.GetComponent<BoxCollider>().size.z - .5f;
            int count = CeilToInt(length/2.5f);
            Vector3? last = null;
            for (int j=0; j<=count; j++)
            {
                var p = limit.position + limit.forward * (length*(j/(float)count-.5f));
                if (!ground.Raycast(new Ray(p+Vector3.up*30, Vector3.down),out var hit,45) || hit.point.y < -.57f)
                {
                    last = null;
                    continue;
                }
                p = hit.point;
                if (last.HasValue)
                {
                    Vector3 a=last.Value, delta=p-a;
                    Post(a); Post(p);
                    for(int i=0;i<2;i++)
                        wood.Add(new CombineInstance { mesh=rail, transform=Matrix4x4.TRS(
                            (a+p)*.5f+Vector3.up*(.44f+.51f*i), Quaternion.LookRotation(delta),new Vector3(1,1,delta.magnitude)) });
                }
                last = p;
            }
        }
        var mesh = new Mesh { indexFormat=UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.CombineMeshes(wood.ToArray());
        Object.DestroyImmediate(post);
        Object.DestroyImmediate(rail);
        return mesh;
    }

    // The last column of the eastern patch used to stop in mid-air at x=222.
    // Continue only its exposed edge down under the water, leaving the planted
    // crest, every tree root and the play surface at z=127 intact.
    static void TaperApron(Mesh soil)
    {
        var v=soil.vertices.ToList();
        if (v.Any(p=>p.x>=229 && p.z>90 && p.z<127)) return;
        var edge=Enumerable.Range(0,v.Count).Where(i=>v[i].x==222 && v[i].z>=83 && v[i].z<=127).OrderBy(i=>v[i].z).ToArray();
        if (edge.Length != 45) throw new System.InvalidOperationException("Camp east edge: "+edge.Length);
        var uv=soil.uv.ToList();var tint=soil.colors.ToList();var faces=soil.triangles.ToList();
        for (int j=1; j<=10; j++)
        {
            int previous=-1;
            foreach(int i in edge)
            {
                int a = j==1 ? i : v.Count-edge.Length;
                var p=v[i];
                p.x += j*.74f;
                float noise=PerlinNoise(p.x*.62f,p.z*.39f);
                float t=Clamp01(j*.1f + .115f*Sin(PI*j*.1f)*(2*noise-1));
                float height=SmoothStep(p.y,-.92f,t);
                p.y=height+.62f*(noise-.5f)*Sin(PI*t);
                int b=v.Count;
                v.Add(p); uv.Add(new Vector2(p.x,p.z)*.48f);
                tint.Add(Color.Lerp(tint[i],new Color(.25f,.245f,.205f,.48f),1-InverseLerp(.25f,1.85f,p.y)));
                if(previous>=0) faces.AddRange(new[]{ previous,a,b,previous,b,b-1 });
                previous=a;
            }
        }
        soil.SetVertices(v);soil.SetUVs(0,uv);soil.SetColors(tint);soil.SetTriangles(faces,0);
        soil.RecalculateBounds();soil.RecalculateNormals();
    }

    [MenuItem("Tools/Veil/Режиссёрская версия/Кромка воды и лесная ограда")]
    public static void RefreshBanks()
    {
        if (Application.isPlaying || UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != ScenePath)
            throw new System.InvalidOperationException("Open Veil in Edit Mode first");
        var road=GameObject.Find("SouthRoad").transform;
        var ground=GameObject.Find("VeilMeadow").GetComponent<MeshCollider>();
        var coast=GameObject.Find("Forest apron").GetComponent<MeshFilter>().sharedMesh;
        var fence=GameObject.Find("ForestRail_Veil_WoodDark").GetComponent<MeshFilter>().sharedMesh;
        var rails=ForestRailMesh(road,ground);
        if (rails.vertexCount<1000) throw new System.InvalidOperationException("Incomplete forest boundary");
        TaperApron(coast);
        EditorUtility.SetDirty(coast);
        AssetDatabase.SaveAssetIfDirty(coast);
        Bake(rails,AssetDatabase.GetAssetPath(fence));
        AssetDatabase.SaveAssetIfDirty(fence);
    }
}
