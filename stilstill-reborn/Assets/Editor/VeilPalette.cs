using System;
using UnityEngine;
using UnityEditor;
using R = RuralRoadBlockoutPreview;
using Object = UnityEngine.Object;

public static partial class Chapter01Builder
{
    static Material wood, dark, floor, roof, stone, metal, brass, plaster, wallpaper, paper, bulb, quilt,
        echo, echoEdge, coat, glass, window, rust, rope, ink, blue, field, grass, bark, smoke, film, river,
        sign, fabric, rug, warmGlass, boards, tile;

    // Сохраняем GUID при повторной сборке. Префаб и атлас Ashfall остаются исходными.
    static T Bake<T>(T value, string path) where T : Object
    {
        value.name = System.IO.Path.GetFileNameWithoutExtension(path);
        var saved = AssetDatabase.LoadAssetAtPath<T>(path);
        if (!saved)
        {
            AssetDatabase.CreateAsset(value, path);
            return value;
        }
        EditorUtility.CopySerialized(value, saved);
        EditorUtility.SetDirty(saved);
        Object.DestroyImmediate(value);
        return saved;
    }

    static Material Paint(string key, string tint, Texture texture = null, float repeats = 0, float glow = 0, string shader = "VeilMatte")
    {
        var mat = new Material(Shader.Find("Stilstill/" + shader));
        if (mat.HasProperty("_Color")) mat.color = Hex(tint);
        if (texture) mat.mainTexture = AssetDatabase.Contains(texture) ? texture : Bake(texture, $"{artDir}/{key}.asset");
        if (shader == "VeilMatte") { mat.SetFloat("_Tiles",repeats); mat.SetFloat("_Glow",glow); }
        return Bake(mat,$"{matDir}/Veil_{key}.mat");
    }

    static Texture2D Pattern(Func<int,int,float> sample, float grain = .09f, int n = 128)
    {
        var tex = new Texture2D(n,n,TextureFormat.RGBA32,false) {filterMode = FilterMode.Point};
        var rng = new System.Random(1419);
        var pix = new Color[n*n];
        for (int y=0;y<n;y++) for (int x=0;x<n;x++)
        {
            float v = sample(x,y) + grain*((float)rng.NextDouble()*2-1);
            pix[y*n+x] = new Color(v,v,v,1);
        }
        tex.SetPixels(pix);
        tex.Apply();
        return tex;
    }

    static float Patina(int x, int y) => .58f + .27f*Mathf.PerlinNoise(x*.047f,y*.036f) + .21f*Mathf.PerlinNoise(x*.21f,y*.16f);

    static void MakePalette()
    {
        var wear = Bake(Pattern(Patina),artDir+"/Patina.asset");
        var grain = Bake(Pattern((x,y) => Patina(x,y)*(.86f+.22f*Mathf.PerlinNoise(x*.4f,y*.025f))*(x%16==0?.62f:1)),artDir+"/Timber.asset");
        wood = Paint("Wood","#907761",grain,.64f);
        dark = Paint("WoodDark","#514335",grain,.55f);
        bark = Paint("Bark","#544E45",grain,.9f);
        boards = Paint("Boards","#91877A",Pattern((x,y)=>Patina(x,y)*(y%16==0?.36f:y%16==1?1.13f:1)*(x==(y/16*37)%128?.58f:1)),.53f);
        floor = Paint("FloorWood","#85634C",boards.mainTexture,.63f);
        roof = Paint("Roof","#DADDE0",R.MakeRoofTex(128,128,406),.37f);
        stone = Paint("Stone","#DBDADB",R.MakeStoneTex(128,128,145),.46f);
        tile = Paint("Cobbles","#807B72",Pattern((x,y)=>{
            int a=(x+16*(y/16%2))%32, b=y%16;
            int d=Mathf.Min(Mathf.Min(a,31-a),Mathf.Min(b,15-b));
            return Patina(x,y)*(d==0?.45f:d==1?1.1f:.94f) * (.8f+.38f*Mathf.PerlinNoise((x+16*(y/16%2))/32,y/16*.74f));
        }),.57f);
        metal = Paint("Metal","#727471",wear,.9f);
        brass = Paint("Battery","#D1A056",wear,1);
        plaster = Paint("Plaster","#B3AB9B",wear,.48f);
        wallpaper = Paint("Interior","#988A7B",Pattern((x,y)=>{
            float u = (x+y/32*16)%32-16, v=y%32-16;
            return Patina(x,y)*(Mathf.Abs(u)+Mathf.Abs(v)*.6f<4 || (Mathf.Abs(u)-5)*(Mathf.Abs(u)-5)+(v+3)*(v+3)<6 ? .56f : x%16==0?.83f:1);
        }),.55f);
        paper = Paint("Paper","#E4DCC3",wear,0,.12f);
        bulb = Paint("LampGlow","#FFCD88",null,0,1.02f);
        quilt = Paint("Patchwork","#B39376",Pattern((x,y)=>Patina(x,y)*((x/16+y/16)%2==0?.67f:1)*(x%16<2||y%16<2?.7f:1)),.77f);
        rug = Paint("Carpet","#996250",Pattern((x,y)=>{
            int edge=Mathf.Min(Mathf.Min(x,127-x),Mathf.Min(y,127-y));
            int d=Mathf.Abs(x%32-16)+Mathf.Abs(y%32-16);
            return (edge<3||edge==13||d==8?.96f:edge<15||d<5||d>23?.4f:.71f);
        }));
        echo = Paint("EchoGhost","#B7C7C01C",shader:"VeilEcho");
        echoEdge = Paint("EchoEdge","#CFDCCC64",shader:"VeilEcho");
        coat = Paint("Ashfall","#FFFFFF",AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Characters/Ashfall/Ashfall.mat").mainTexture,0,.23f);
        glass = Paint("Glass","#292C31",wear,.55f);
        window = Paint("Daylight","#86919F",wear,.4f,.43f);
        warmGlass = Paint("Lamplight","#C9A67A",wear,.54f,.42f);
        rust = Paint("Oxide","#934738",wear,1);
        rope = Paint("Cord","#AE9771",wear,2);
        ink = Paint("Crow","#1D1D22",wear);
        blue = Paint("SwallowRibbon","#7693AC",wear,.95f);
        field = Paint("Ground","#FFFFFF",Pattern((x,y) => Patina(x,y) + (Mathf.PerlinNoise(x*.26f,y*.33f)>.74f?.25f:0),.16f));
        grass = Paint("Straw","#F8F3DE",R.MakeGrassTuftTex(48,32,808),shader:"RetroCutout");
        smoke = Paint("Smoke","#FFFFFF",R.MakeSmokeTex(32,64,909),shader:"RetroCutout");
        river = Paint("Stream","#526468",Pattern((x,y)=>.58f+.4f*Mathf.PerlinNoise(x*.04f,y*.55f),.045f),.23f);
        sign = Paint("Enamel","#405055",wear,.92f);
        fabric = Paint("Linen","#CCC0AD",Pattern((x,y)=>Patina(x,y)*(.84f+.15f*Mathf.Cos(x*.39f))),.82f);
        film = Paint("Film","#FFFFFF",shader:"VeilFilm");
    }

    static Transform Group(string name, Transform parent, Vector3 pos, float yaw=0)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent,false);
        t.localPosition = pos;
        t.localRotation = Quaternion.Euler(0,yaw,0);
        return t;
    }

    static GameObject Trim(Transform t, Material m, Vector3 p, Vector3 size, float z=0, float x=0, string name="Trim") =>
        Box(name,p,size,m,t,false,Quaternion.Euler(x,0,z));

    static void Beam(Transform parent, Material mat, Vector3 a, Vector3 b, float w, bool solid=false)
    {
        Box("Beam",(a+b)*.5f,new(w,w,(b-a).magnitude),mat,parent,solid,Quaternion.LookRotation(b-a));
    }
}
