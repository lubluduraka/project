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
        // CopySerialized меняет данные на диске, но старые буферы могут остаться на видеокарте.
        if (saved is Mesh previous) previous.Clear(false);
        EditorUtility.CopySerialized(value, saved);
        if (saved is Mesh mesh) mesh.UploadMeshData(false);
        if (saved is Texture2D texture) texture.Apply();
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
        var tex = new Texture2D(n,n,TextureFormat.RGBA32,true) {filterMode=FilterMode.Trilinear, anisoLevel=4, mipMapBias=-.42f};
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

    static Texture2D WeatherMap()
    {
        // Периодическое поле без шва на горизонте.
        float Layer(float u,float v,float span)
        {
            float Noise(float x,float y) => Mathf.PerlinNoise(32+x*span,51+y*span);
            return Mathf.Lerp(Mathf.Lerp(Noise(u,v),Noise(u-1,v),u),Mathf.Lerp(Noise(u,v-1),Noise(u-1,v-1),u),v);
        }
        return Pattern((x,y)=>{
            float u=x/512f,v=y/512f;
            return .5f+1.6f*(Layer(u,v,6)*.52f+Layer(u,v,13)*.24f+Layer(u,v,27)*.14f+Layer(u,v,81)*.1f-.5f);
        },.018f,512);
    }

    static void Finish(Material m,float relief,float sheen,float rain=0,float flow=0)
    {
        m.SetFloat("_Relief",relief);
        m.SetFloat("_Sheen",sheen);
        m.SetFloat("_Rain",rain);
        m.SetFloat("_Flow",flow);
        EditorUtility.SetDirty(m);
    }

    static float Timber(int x,int y)
    {
        int row=y/32;
        int d=y%32;
        float wave=Mathf.PerlinNoise(x*.03f,y*.061f)*7;
        float fiber=Mathf.PerlinNoise(x*.054f,(y+wave)*.66f);
        float fade=.65f+.27f*Mathf.PerlinNoise(row*2.7f,.42f)+fiber*.25f;
        int joint=(x+row*79)%256;
        if(d<2 || joint==0) return .24f;
        if(d==2) return 1;
        if((joint==5 || joint==250) && (d==6 || d==26)) return .12f;
        return fade*Patina(x,y)*Mathf.Lerp(.66f,1,Mathf.Clamp01((32-d)*.16f));
    }

    static void MakePalette()
    {
        var wear = Bake(Pattern(Patina),artDir+"/Patina.asset");
        var grain = Bake(Pattern((x,y) => Timber(y,x),.047f,256),artDir+"/Timber.asset");
        wood = Paint("Wood","#907761",grain,.64f);
        dark = Paint("WoodDark","#514335",grain,.55f);
        bark = Paint("Bark","#706454",Pattern((x,y)=>{
            float split = Mathf.PerlinNoise(x*.25f+Mathf.Sin(y*.04f),y*.037f);
            return (.41f+.64f*split)*Patina(x,y);
        },.08f,256),0);
        boards = Paint("Boards","#A39C91",Pattern(Timber,.055f,256),.53f);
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
        field = Paint("Ground","#FFFFFF",Pattern((x,y) => Patina(x,y) + (Mathf.PerlinNoise(x*.17f,y*.21f)>.74f?.24f:0),.13f,256));
        grass = Paint("Straw","#FFFFFF",PlantAtlas(),shader:"VeilPlants");
        smoke = Paint("Smoke","#FFFFFF",R.MakeSmokeTex(32,64,909),shader:"RetroCutout");
        river = Paint("Stream","#57635D",Pattern((x,y)=>.4f+.58f*Mathf.PerlinNoise(x*.035f,y*.27f),.024f,256),.24f);
        sign = Paint("Enamel","#405055",wear,.92f);
        fabric = Paint("Linen","#CCC0AD",Pattern((x,y)=>Patina(x,y)*(.84f+.15f*Mathf.Cos(x*.39f))),.82f);
        Finish(wood,.013f,.05f); Finish(dark,.016f,.05f); Finish(boards,.021f,.06f);
        Finish(bark,.015f,0); Finish(floor,.009f,.19f); Finish(metal,.007f,.47f);
        Finish(brass,.004f,.56f); Finish(roof,.019f,.23f); Finish(stone,.032f,.07f);
        Finish(tile,.027f,.31f); Finish(glass,.002f,.62f); Finish(window,.002f,.27f);
        Finish(plaster,.008f,0); Finish(field,.018f,.035f,1); Finish(river,.045f,.8f,0,.37f);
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
