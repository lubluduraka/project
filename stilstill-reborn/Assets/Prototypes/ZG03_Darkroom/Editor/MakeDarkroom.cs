using System;
using System.Linq;
using MistAndEcho.Core;
using MistAndEcho.Interaction;
using MistAndEcho.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using Veil.Darkroom;
using Object = UnityEngine.Object;

[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public static class MakeDarkroom
{
    const string Name="ZG03_Darkroom", D="Assets/Prototypes/"+Name+"/";
    static Transform root, group;
    static DarkroomPuzzle p;
    static DarkroomView view;
    static T Asset<T>(string path) where T:Object => AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new Exception(path);
    static Material Veil(string name) => Asset<Material>("Assets/_Game/Data/Chapter01/Materials/Veil_"+name+".mat");
    static Texture2D Image(string name)=>Asset<Texture2D>(D+"Art/"+name+".png");
    static T Keep<T>(T obj,string name) where T:Object
    {
        var old=AssetDatabase.LoadAssetAtPath<T>(D+name);
        if(old){EditorUtility.CopySerialized(obj,old); EditorUtility.SetDirty(old); Object.DestroyImmediate(obj);return old;}
        AssetDatabase.CreateAsset(obj,D+name);return obj;
    }
    static Color ColorOf(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;}
    static Material Mat(string name, string color, Material source=null,float emission=0,Texture tex=null)
    {
        var m=source?new Material(source):new Material(Shader.Find("Stilstill/VeilMatte"));
        m.name=name;m.color=ColorOf(color);m.SetFloat("_Glow",emission);
        if(tex)m.mainTexture=tex;
        return Keep(m,name+".mat");
    }
    static GameObject Group(string name,Transform parent=null)
    {var g=new GameObject(name);g.transform.SetParent(parent?parent:root,false);return g;}
    static GameObject Shape(string name,Material material,Vector3 position,Vector3 scale,PrimitiveType type=PrimitiveType.Cube,bool solid=false)
    {
        var o=GameObject.CreatePrimitive(type);o.name=name;o.transform.SetParent(group,false);o.transform.localPosition=position;o.transform.localScale=scale;
        o.GetComponent<Renderer>().sharedMaterial=material;
        if(!solid)Object.DestroyImmediate(o.GetComponent<Collider>());
        return o;
    }
    static Renderer Pic(string n, Material m,float x,float y,float z,float w,float h,float pitch=0,float roll=0)
    {
        var o=Shape(n,m,new(x,y,z),new(w,h,1),PrimitiveType.Quad);
        o.transform.localRotation=Quaternion.Euler(pitch,0,roll);
        return o.GetComponent<Renderer>();
    }
    static GameObject LightAt(string name,string hex,float power,float range,float x,float y,float z)
    {
        var o=Group(name,group);o.transform.localPosition=new(x,y,z);var l=o.AddComponent<Light>();l.type=LightType.Point;l.color=ColorOf(hex);l.intensity=power;l.range=range;l.renderMode=LightRenderMode.ForcePixel;return o;
    }
    static void Point(Station s,float x,float y,float z,float w,float h=.51f)
    {
        var o=Group("E · "+s,group);o.transform.localPosition=new(x,y,z);
        var c=o.AddComponent<BoxCollider>();c.isTrigger=true;c.size=new(w,h,.28f);
        var point=o.AddComponent<DarkroomPoint>();point.puzzle=p;point.station=s;
    }
    static void Player()
    {
        var overlay=Keep(ScriptableObject.CreateInstance<BoolEventChannelSO>(),"Overlay.asset");
        var prompts=Keep(ScriptableObject.CreateInstance<InteractionPromptEventChannelSO>(),"Prompts.asset");
        var player=Group("Daniel");player.tag="Player";player.transform.position=new(-.92f,.05f,-1.38f);
        var cc=player.AddComponent<CharacterController>();cc.minMoveDistance=0;cc.radius=.33f;cc.height=1.78f;cc.center=new(0,.89f,0);
        var hero=(GameObject)PrefabUtility.InstantiatePrefab(Asset<GameObject>("Assets/_Game/Characters/Ashfall/Ashfall.prefab"),player.transform);
        var body=hero.GetComponentInChildren<SkinnedMeshRenderer>();body.sharedMaterial=Veil("Ashfall");PrefabUtility.RecordPrefabInstancePropertyModifications(body);
        var cam=Group("Shoulder");cam.tag="MainCamera";var camera=cam.AddComponent<Camera>();camera.allowHDR=false;camera.allowMSAA=false;camera.nearClipPlane=.045f;camera.farClipPlane=65;camera.fieldOfView=57;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=ColorOf("adb9b4");
        cam.AddComponent<AudioListener>();p.film=cam.AddComponent<VeilFilm>();p.film.film=Veil("Film");
        var follow=cam.AddComponent<SimpleFollowCamera>();follow.target=player.transform;follow.overlay=overlay;follow.distance=1.77f;follow.targetOffset=new(.52f,1.52f,0);follow.pitch=10;
        cam.transform.rotation=Quaternion.Euler(10,0,0);cam.transform.position=player.transform.position+follow.targetOffset-cam.transform.forward*follow.distance;
        var controls=Asset<InputActionAsset>("Assets/_Game/Scripts/Player/PlayerInputActions.inputactions");
        var refs=AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(controls)).OfType<InputActionReference>();
        InputActionReference Bind(string key)=>refs.First(a=>a.action==controls.FindAction("Player/"+key,true));
        var mover=player.AddComponent<ThirdPersonMover>();mover.ConfigureInputActions(Bind("Move"),Bind("Sprint"),Bind("Interact"));mover.SetCameraTransform(cam.transform);mover.SetUIOverlayChannel(overlay);
        p.sensor=player.AddComponent<InteractionSensor>();p.sensor.SetPlayerMover(mover);p.sensor.SetCameraTransform(cam.transform);p.sensor.ConfigureChannels(overlay,prompts);p.sensor.SetDetectionParameters(1.82f,.24f,61,true);
        p.echo=player.AddComponent<MemoryFlashController>();p.echo.controls=controls;p.echo.echoModeEnabled=true;p.echo.qUnlocked=true;p.echo.overlay=overlay;p.echo.cooldown=0;
        p.effects=root.gameObject.AddComponent<AudioSource>();p.effects.playOnAwake=false;
        AudioClip Clip(string name)=>Asset<AudioClip>("Assets/_Game/Resources/"+name+".wav");
        p.click=Clip("Chapter01/RadioClick");p.paper=Clip("Notebook/Paper");p.wood=Clip("Chapter01/Drawer");p.tap=Clip("Chapter01/ClockTap");
    }
    public static void Build()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Rebuild this prototype only in a dedicated batch editor.");
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=ColorOf("918e87");RenderSettings.ambientEquatorColor=ColorOf("716e6e");RenderSettings.ambientGroundColor=ColorOf("60534b");RenderSettings.fog=false;
        root=new GameObject(Name).transform;p=root.gameObject.AddComponent<DarkroomPuzzle>();view=root.gameObject.AddComponent<DarkroomView>();view.puzzle=p;
        view.reference=Image("Print0");view.prints=new Texture2D[4];p.photos=new Material[4];p.selects=new GameObject[3];p.rejects=new GameObject[2];
        p.split=Keep(new Material(Shader.Find("Game/Darkroom/Split")){name="Split"},"Split.mat");
        for(int i=0;i<4;i++)
        {
            view.prints[i]=Image("Print"+(i+1));p.photos[i]=Mat("Print"+(i+1),"ffffff",null,.39f,view.prints[i]);
        }
        Player();Room();
        AssetDatabase.SaveAssets();
        var prefab=PrefabUtility.SaveAsPrefabAssetAndConnect(root.gameObject,D+Name+".prefab",InteractionMode.AutomatedAction);
        if(!prefab|| !EditorSceneManager.SaveScene(scene,D+Name+".unity"))throw new Exception("Save failed");
        PhotoPreflight.Check();Debug.Log("DARKROOM SCENE SAVED");
    }
    static void Room()
    {
        var kit=Object.Instantiate(Asset<GameObject>(D+"Joinery.fbx"),root,false);
        kit.name="Joinery";
        var finishes=new System.Collections.Generic.Dictionary<string,Material>();
        Material Finish(string id)
        {
            if(finishes.TryGetValue(id,out var m))return m;
            return finishes[id]=id switch {
                "Oak"=>Mat("Oak","ac9071",Veil("Wood"),0,Image("Larch")),
                "FloorWood"=>Mat("Plank","826b52",Veil("FloorWood"),0,Image("Plank")),
                "Bottle"=>Mat("Bottle","694128",Veil("Metal")),
                "Paint"=>Mat("Paint","526358",Veil("Metal")),
                "Safelight"=>Mat("Safelight","ff3c18",null,.94f),
                "Bakelite" or "Brass" or "Day" or "Developer" or "Ruby" or "Lens"=>Asset<Material>(D+id+".mat"),
                _=>Veil(id)
            };
        }
        foreach(var r in kit.GetComponentsInChildren<MeshRenderer>())r.sharedMaterials=r.sharedMaterials.Select(m=>Finish(m.name)).ToArray();
        GameObject Part(string name)=>kit.transform.Find(name).gameObject;
        p.dial=Part("Focus wheel").transform;
        if(Vector3.Distance(p.dial.position,new(.503f,1.394f,2.51f))>.01f)throw new Exception("Check FBX scale and axes");
        void Block(string name,Vector3 position,Vector3 size,GameObject owner=null)
        {
            var col=(owner?owner:Group(name)).AddComponent<BoxCollider>();col.center=position;col.size=size;
        }
        p.studioDoors=Part("Studio doors");
        Block("Door",new(0,1.5f,-3.49f),new(3.08f,3,.16f),p.studioDoors);
        Block("Floor",new(0,-.08f,0),new(9.65f,.16f,7.23f));
        Block("Rear",new(0,1.7f,3.44f),new(9.65f,3.4f,.22f));
        for(int i=-1;i<=1;i+=2){
            Block("Side",new(4.62f*i,1.72f,0),new(.28f,3.5f,7.17f));
            Block("Front",new(3.15f*i,1.72f,-3.42f),new(3.36f,3.5f,.22f));
        }
        Block("Print tables",new(1.91f,.492f,2.9f),new(4.84f,.984f,1.055f));
        Block("Light tables",new(-4.15f,.52f,-.32f),new(1.07f,1.045f,4.35f));
        Block("Archive",new(4.15f,1.3f,-.58f),new(.94f,2.6f,3.52f));
        Block("Cases",new(2.81f,.383f,-2.81f),new(2.12f,.767f,.76f));
        Block("Seat",new(-2.85f,.31f,-2.729f),new(.54f,.62f,.54f));
        Block("Head",new(1.31f,1.91f,2.77f),new(.56f,1.09f,.53f));
        Block("Stand",new(.51f,1.78f,3.12f),new(.32f,1.55f,.34f));
        group=Group("Practical lights").transform;
        LightAt("Paper light","e5b68f",.63f,4.2f,2.15f,2.18f,1.8f);
        LightAt("Transmitted light","d0d6d7",.89f,4.3f,-3.46f,1.8f,-.39f);
        p.whiteLight=Part("White bulb");group=p.whiteLight.transform;
        LightAt("Copy lamp","ffdeb0",1.04f,6.4f,-2.77f,2.22f,2.55f);
        p.lampOn=Part("Embers");group=p.lampOn.transform;
        LightAt("Safelight","ff3218",3.13f,6.6f,2.43f,2.07f,2.42f);
        LightAt("Safelight","f84221",1.99f,5.3f,-1.6f,2.1f,-1);
        p.lampOn.SetActive(false);
        p.lens=Part("Optics");p.lens.SetActive(false);p.loaded=Part("Carrier");p.loaded.SetActive(false);
        group=Group("Contact sheets").transform;
        p.lightStrip=LightAt("Exposure","ffe5c7",1.64f,1.56f,1.316f,1.37f,2.77f);p.lightStrip.SetActive(false);
        Pic("Canopy study",Mat("Reference","e5d8c6",null,.14f,view.reference),-2.85f,1.734f,3.195f,1.26f,.756f);
        Point(Station.Reference,-2.85f,1.35f,3.044f,1.53f,.94f);
        Point(Station.Lamp,-1.097f,1.34f,3.018f,.657f);
        Point(Station.Ring,.486f,1.295f,2.355f,.594f);
        Point(Station.Frame,1.411f,1.153f,2.359f,.71f);
        Point(Station.Tray,3.046f,1.166f,2.351f,1.145f);
        Material Tag(int i)=>Asset<Material>(D+"Tag"+i+".mat");
        Pic("Switch label",Tag(7),-1.159f,1.697f,3.289f,.557f,.12f);
        Pic("Ring",Tag(4),.422f,.778f,2.414f,.539f,.104f);
        Pic("Frame",Tag(5),1.436f,.778f,2.414f,.71f,.121f);
        Pic("Bath",Tag(6),3.04f,.78f,2.414f,.77f,.124f);
        p.projection=Pic("Projection",p.split,1.316f,1.052f,2.761f,.782f,.469f,90);p.projection.gameObject.SetActive(false);
        p.exposed=Pic("Exposed sheet",Veil("Paper"),1.295f,1.097f,2.721f,.779f,.469f,90,-5).gameObject;p.exposed.SetActive(false);
        p.bath=Pic("Immersed",p.photos[1],3.042f,1.074f,2.796f,.902f,.541f,90,-4);
        p.wet=p.bath.gameObject;p.wet.SetActive(false);
        for(int i=0;i<11;i++){
            float x=(i-5)*.753f;
            bool special=i==2||i==5||i==9;
            var pic=Pic("Drying "+i,i==9?p.photos[2]:i==5?p.photos[1]:i%3==0?Finish("Paper"):p.photos[i%2==0?0:2],x,2.565f+.018f*x*x-.188f,special?1.58f:1.559f,.557f,.3342f,0,i%2==0?-3:3);
            if(i==5){p.hanging=pic;p.souvenir=pic.gameObject;}
            if(i==2||i==9)p.rejects[i==2?0:1]=pic.gameObject;
            if(special)pic.gameObject.SetActive(false);
        }
        group=Group("Light boxes").transform;group.localRotation=Quaternion.Euler(0,-90,0);
        for(int i=0;i<3;i++){
            float x=-1.77f+i*1.45f;
            p.selects[i]=Part("Clip"+i);p.selects[i].SetActive(false);
            Pic("Negative",Asset<Material>(D+"Film"+i+".mat"),x,1.35f,4.111f,.832f,.4992f);
            Pic("Label",Tag(i+1),x,.909f,3.617f,.482f,.092f);
            Point(Station.FilmA+i,x,1.236f,3.619f,.96f);
        }
    }
}
