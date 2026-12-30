using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

public static partial class Chapter01Builder
{
    // The school backdrop predates the playable camp. Its gate, three houses and fences
    // are baked per material into Ridge, not separate scene transforms.
    internal static void CampApproach(Transform camp)
    {
        if(camp.Find("Forest apron"))return;
        const string dir="Assets/_Game/Data/Chapter01/Camp/";
        Mesh Save(Mesh mesh,string key)
        {
            string path=dir+key+".asset";
            mesh.name=key;
            var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(!old){AssetDatabase.CreateAsset(mesh,path);return mesh;}
            EditorUtility.CopySerialized(mesh,old);EditorUtility.SetDirty(old);Object.DestroyImmediate(mesh);return old;
        }
        var entry=new GameObject("Camp approach").transform;
        entry.SetParent(camp,false);
        void Block(string name,Vector3 centre,Vector3 size,float yaw=0)
        {
            var o=new GameObject(name);o.transform.SetParent(entry,false);
            o.transform.SetPositionAndRotation(centre,Quaternion.Euler(0,yaw,0));
            o.AddComponent<BoxCollider>().size=size;
        }
        for(int i=0;i<3;i++)Block("Closed lodge",new(147.9f+9*i,3.54f,85+4*i),new(6.69f,4.16f,5.27f));
        foreach(int s in new[]{-1,1})
        {
            Block("Timber railing",new(138.56f,2.4f,91+s*3.61f),new(9.3f,1.73f,.17f));
            Block("Gate jamb",new(139,3.51f,91+s*2.39f),new(.53f,4.17f,.51f));
            Block("Open gate leaf",new(140.127f,2.51f,91+s*2.16f),new(2.36f,1.72f,.3f),s*3);
            for(int j=0;j<5;j++)Block("Jetty pile",new(148+s*1.14f,3.18f,100.16f+j*2.204f),new(.17f,3.64f,.17f));
            foreach(int t in new[]{-1,1})Block("Tower leg",new(151+s*1.142f,3.38f,98+t*1.142f),new(.36f,3.79f,.36f));
        }
        // Rotate only complete leaf islands. Always derive them from the unmodified School asset.
        var ridge=GameObject.Find("03_SchoolHill/Ridge").transform;
        var source=AssetDatabase.LoadAllAssetsAtPath("Assets/_Game/Data/Chapter03/School.asset").OfType<Mesh>().ToArray();
        foreach(var pair in new[]{("Veil_Boards",576),("Veil_Wood",48),("Veil_WoodDark",96)})
        {
            var filter=ridge.Find(pair.Item1).GetComponent<MeshFilter>();
            var mesh=Object.Instantiate(source.Single(m=>m.name=="Ridge "+pair.Item1));
            var v=mesh.vertices;var n=mesh.normals;int count=0;
            for(int i=0;i<v.Length;i++)
            {
                var world=filter.transform.TransformPoint(v[i]);
                if(Mathf.Abs(world.x-139)>.28f || world.y>3.51f || Mathf.Abs(world.z-91)>2.31f)continue;
                int s=world.z<91?-1:1;
                var pivot=new Vector3(139,1.7f,91+s*2.27f);
                var turn=Quaternion.Euler(0,-s*87,0);
                v[i]=filter.transform.InverseTransformPoint(pivot+turn*(world-pivot));n[i]=turn*n[i];count++;
            }
            if(count!=pair.Item2)throw new Exception("School gate geometry changed: "+pair.Item1+" "+count);
            mesh.vertices=v;mesh.normals=n;mesh.RecalculateBounds();
            filter.sharedMesh=Save(mesh,"Gate_"+pair.Item1);EditorUtility.SetDirty(filter);
        }
        var trees=camp.Cast<Transform>().Where(t=>t.name is "Camp spruce" or "Ridge").ToArray();
        var pine=GameObject.Find("Spruce 4");
        // Keep low branches out of Daniel's shoulder camera, without changing the distant forest.
        var foliage=pine.GetComponentsInChildren<MeshFilter>().Single(f=>f.name=="Crown_4").sharedMesh;
        var timber=pine.GetComponentsInChildren<MeshFilter>().Single(f=>f.name=="Trunk_4").sharedMesh;
        foreach(var t in trees)
        {
            var p=t.position;
            bool intrudes=false;
            for(int i=0;i<3;i++)intrudes|=Mathf.Abs(p.x-148-9*i)<6.65f && Mathf.Abs(p.z-85-4*i)<5.91f;
            if(intrudes || Mathf.Abs(p.x-149)<3.9f && p.z>=98 && p.z<=110){Object.DestroyImmediate(t.gameObject);continue;}
            var trunk=t.gameObject.AddComponent<CapsuleCollider>();
            trunk.radius=.245f;trunk.height=6.4f;trunk.center=Vector3.up*3.04f;
        }
        // VeilNature generates 10 trunk sections and 7 roots, then 78 eight-vertex branches.
        // Each branch carries two six-vertex fans. Remove complete paired islands, never single triangles.
        const int baseVerts=10*18+7*10;
        if(timber.vertexCount!=baseVerts+78*8 || foliage.vertexCount!=78*12)throw new Exception("Unexpected spruce topology");
        float lowest=2.24f/trees.Where(t=>t).Min(t=>t.lossyScale.y);
        var low=new bool[78];var vertsOfCrown=foliage.vertices;
        for(int i=0;i<vertsOfCrown.Length;i++)if(vertsOfCrown[i].y<lowest)low[i/12]=true;
        Mesh Prune(Mesh original,int offset,int stride,string name)
        {
            var mesh=Object.Instantiate(original);
            var kept=mesh.triangles.Where(i=>i<offset || !low[(i-offset)/stride]).ToArray();
            mesh.SetTriangles(kept,0);return Save(mesh,name);
        }
        var crown=Prune(foliage,0,12,"CampCrown");var trunkMesh=Prune(timber,baseVerts,8,"CampTrunk");
        foreach(var tree in trees.Where(t=>t))
        foreach(var f in tree.GetComponentsInChildren<MeshFilter>())
        {
            if(f.name=="Crown_4")f.sharedMesh=crown;
            if(f.name=="Trunk_4")f.sharedMesh=trunkMesh;
        }

        // The camp plateau meets the old rectangular school water planes at (136,97)
        // and (136,82). Roll the ground up beyond the rail, then taper into the lake.
        var apron=new GameObject("Forest apron");apron.transform.SetParent(camp,false);
        var verts=new List<Vector3>();var uv=new List<Vector2>();var tint=new List<Color>();var faces=new List<int>();
        float Ground(float x,float z,float d)
        {
            float noise=Mathf.PerlinNoise(x*.086f,z*.086f);
            float ridge=Mathf.SmoothStep(0,1,Mathf.Clamp01((d+.1f)/8));
            return 1.696f+ridge*(1.6f+noise*6.4f+1.23f*Mathf.Sin(x*.4f+z*.28f))-Mathf.Max(0,d-15)*.85f;
        }
        void Patch(int x0,int z0,int w,int h,Func<float,float,float> distance)
        {
            for(int j=0;j<=h;j++)for(int i=0;i<=w;i++)
            {
                float x=x0+i,z=z0+j,d=distance(x,z);int k=verts.Count;
                float y=Ground(x,z,d);
                verts.Add(new(x,y,z));uv.Add(new(x*.48f,z*.48f));
                float a=Mathf.PerlinNoise(x*.49f,z*.49f);
                tint.Add(Color.Lerp(new Color(.19f,.205f,.139f,0),new Color(.43f,.38f,.26f,0),a));
                if(i*j>0)faces.AddRange(new[]{k-w-2,k-1,k,k-w-2,k,k-w-1});
                if(d<3 || d>16 || i%5!=0 || j%5!=0 || a<.44f)continue;
                var tree=Object.Instantiate(pine,apron.transform).transform;tree.name="Far spruce";
                tree.position=new(x,y-.51f,z);tree.localRotation=Quaternion.Euler(0,a*720,0);
                tree.localScale*=.76f+.47f*a;
            }
        }
        Patch(104,97,32,107,(x,z)=>Mathf.Min(136-x,z-97));
        Patch(104,204,131,32,(x,z)=>Mathf.Max(136-x,z-204));
        Patch(104,50,86,32,(x,z)=>Mathf.Min(82-z,Mathf.Max(0,x-110)));
        Patch(190,50,32,77,(x,z)=>Mathf.Max(82-z,Mathf.Min(x-190,127-z)));
        var soil=new Mesh{vertices=verts.ToArray(),uv=uv.ToArray(),colors=tint.ToArray(),triangles=faces.ToArray()};
        TaperApron(soil);
        soil.RecalculateNormals();apron.AddComponent<MeshFilter>().sharedMesh=Save(soil,"ForestApron");
        apron.AddComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(matDir+"/Veil_Ground.mat");
    }
}
