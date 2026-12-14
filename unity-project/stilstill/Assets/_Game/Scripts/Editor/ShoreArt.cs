using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
using System.IO;
using V=UnityEngine.Vector3;

public class ShoreArt
{
    const string root="Assets/_Game/";
    static Color Hex(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;}
    static Material Mat(string n,string hex,string tex="",float tile=1,float smooth=.17f){
        string path=root+"Art/Materials/M_"+n+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
        m.SetColor("_BaseColor",Hex(hex));m.SetFloat("_Smoothness",smooth);
        if(tex!=""){
          var t=AssetDatabase.LoadAssetAtPath<Texture2D>(root+"Art/Textures/Shore/"+tex);
          if(!t)throw new System.Exception(tex);
          m.SetTexture("_BaseMap",t);m.SetTextureScale("_BaseMap",Vector2.one*tile);
        }
        EditorUtility.SetDirty(m);
        return m;
    }
    const string folder=root+"Art/Textures/Shore/";
    static Texture2D Tex(string n)=>AssetDatabase.LoadAssetAtPath<Texture2D>(folder+n);
    static void Pbr(string n,string col,string file){
        var m=Mat(n,col,file+"_Diffuse.jpg");
        m.SetTexture("_BumpMap",Tex(file+"_nor_gl.jpg"));m.EnableKeyword("_NORMALMAP");m.enableInstancing=true;
    }
    static void Materials(){
        foreach(var p in AssetDatabase.FindAssets("t:Texture",new[]{folder.TrimEnd('/')})){
            var imp=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(p));
            imp.maxTextureSize=1024;imp.anisoLevel=8;
            if(imp.assetPath.Contains("nor_gl")) imp.textureType=TextureImporterType.NormalMap;
            imp.SaveAndReimport();
        }
        foreach(var m in new[]{Mat("RyeStraw","AB9369"),Mat("RyeSedge","776F46")}){m.SetFloat("_Cull",0);m.enableInstancing=true;}
        Pbr("RyeCliff","B3B7BF","rock_face_02");Pbr("RyeMoss","B4AEA2","rock_moss_set_02");
        Pbr("RyeOak","C4B5A5","weathered_brown_planks");Pbr("RyeTar","79716D","weathered_brown_planks");
        Mat("RyeSkin","F1CEB4");Mat("RyeInk","161521");Mat("RyeHair","25212B");
        Mat("RyeWool","414653","T_Twill.png",2);
        Mat("RyeLeather","393035","T_Hide.png",3,.2f);
        Mat("RyeScarf","79524D","T_Rib.png",1.3f);
        Mat("RyeBrass","C3995E").SetFloat("_Metallic",.36f);
        Mat("RyePants","303441","T_Twill.png",2);
        Mat("RyeIris","528383");Mat("RyeLip","8A554E");Mat("RyeLocks","39323B");Mat("RyeStitch","82796D");
        AssetDatabase.SaveAssets();
    }
    static void Shot(Camera c,string name,V eye,V look,int w=960,int h=540,float fov=47){
        c.transform.position=eye;c.transform.LookAt(look);c.fieldOfView=fov;
        var rt=RenderTexture.GetTemporary(w,h,24);
        c.targetTexture=rt;c.Render();c.Render();RenderTexture.active=rt;
        var t=new Texture2D(w,h,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,w,h),0,0);t.Apply();
        File.WriteAllBytes("Logs/"+name+".png",t.EncodeToPNG());c.targetTexture=null;RenderTexture.active=null;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(t);
    }
    static Material Special(string name,string shader){
        var path=root+"Art/Materials/M_"+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(Shader.Find("MistAndEcho/"+shader));AssetDatabase.CreateAsset(m,path);}
        EditorUtility.SetDirty(m);return m;
    }
    static void Record(Object o){if(PrefabUtility.IsPartOfPrefabInstance(o))PrefabUtility.RecordPrefabInstancePropertyModifications(o);}
    static float H(float z)=>Mathf.Clamp(z-12,0,66)*.16f;
    static float X(float z)=>z<12||z>192?0:6*Mathf.Sin((z-12)*Mathf.PI/45);
    static void Dress(){
        if(GameObject.Find("Shore • coastline")){Debug.LogWarning("ShoreArt.Dress skipped: scene already dressed");return;}
        var ground=Special("ShoreGround","Shore Ground");
        ground.SetTexture("_Beach",Tex("rock_ground_Diffuse.jpg"));ground.SetTexture("_Moor",Tex("rocky_terrain_Diffuse.jpg"));
        ground.SetTexture("_Bump",Tex("rock_ground_nor_gl.jpg"));ground.SetTexture("_FieldNormal",Tex("rocky_terrain_nor_gl.jpg"));
        ground.SetFloat("_Photo",1);ground.SetFloat("_Gain",.98f);
        var sky=Special("DecemberSky","December Sky");
        sky.SetTexture("_Sky",Tex("overcast_soil_puresky_hdri.hdr"));sky.SetFloat("_CloudMix",.69f);sky.SetFloat("_Exposure",.64f);
        RenderSettings.skybox=sky;Camera.main.clearFlags=CameraClearFlags.Skybox;
        Camera.main.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().antialiasing=UnityEngine.Rendering.Universal.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        var water=Special("Tide","Tide");
        var oak=AssetDatabase.LoadAssetAtPath<Material>(root+"Art/Materials/M_RyeOak.mat");
        var cliff=AssetDatabase.LoadAssetAtPath<Material>(root+"Art/Materials/M_RyeCliff.mat");
        cliff.SetFloat("_Cull",0);EditorUtility.SetDirty(cliff);
        var art=new GameObject("Shore • coastline").transform;
        GameObject Add(string n,V pos,float yaw,float scale,Transform parent=null,bool prop=false){
            var path=root+(prop?"Prefabs/Props/PF_"+n+".prefab":"Art/Models/Environment/SM_"+n+".fbx");
            var obj=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path),parent?parent:art);
            obj.transform.SetPositionAndRotation(pos,Quaternion.Euler(0,yaw,0));obj.transform.localScale=V.one*scale;Record(obj.transform);
            foreach(var col in obj.GetComponentsInChildren<Collider>()){col.enabled=false;Record(col);}
            return obj;
        }
        var man=GameObject.Find("Fisherman").transform;
        foreach(Transform t in man)if(t.GetComponent<Renderer>())t.GetComponent<Renderer>().enabled=false;
        Add("Fisherman",man.position,163,1,man,true);
        var scare=Add("Scarecrow",new V(X(21)-2.9f,H(21),21),180,1,null,true);
        Add("BurnedHouseRuin",new V(-9,H(34)-.48f,34),155,.82f,null,true);
        Random.InitState(500);
        string Stone()=>new[]{"Moss08","Moss11","Moss12","Moss13"}[Random.Range(0,4)];
        foreach(var r in Object.FindObjectsByType<MeshRenderer>()){
            if(r.transform.IsChildOf(art))continue;
            var t=r.transform;var p=t.position;string n=r.name;
            var a=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(r);
            if(n=="Surf") r.enabled=false;
            else if(n=="Coals"){t.localScale=new V(.08f,.18f,.08f);t.position-=V.up*.24f;}
            else if(n=="Low tide") r.sharedMaterial=water;
            else if(a.Contains("SM_WoodPlanks")||a.Contains("SM_FenceSection")||n=="Back boards"||n=="Rafter"||n=="Shed wall"||n=="Log"||n=="Lintel"||n=="Front upright")r.sharedMaterials=r.sharedMaterials.Select(m=>oak).ToArray();
            else if(n=="Shingle"||n=="Moor"||n=="Rise") r.sharedMaterial=ground;
            else if(n=="Cart track"||n=="Scarecrow"||n=="Sack"||n=="Sleeves"||n=="Coat"||n=="Brim")r.enabled=false;
            else if(a.Contains("SM_BoatWreck")){
                r.enabled=false;var o=Add("WreckHull",p-V.up*.15f,-28,1.42f);o.transform.Rotate(0,0,13);Record(o.transform);
            }else if(a.Contains("SM_Crow")){
                var perch=scare.GetComponentsInChildren<Transform>().FirstOrDefault(v=>v.name=="CrowPerch");
                if(perch){t.position=perch.position;Record(t);}
            }else if(a.Contains("SM_Rock_")){
                r.enabled=false;
                float size=t.lossyScale.x;
                if(size>=3){
                    var k=Mathf.Sign(p.x);
                    Add("Moss11",p+new V(3*k,-1,0),t.eulerAngles.y,7+size*.36f);
                    Add("Cliff",p-new V(2*k,1.3f,0),k*-90+Random.Range(-24,24),size*.32f);
                }
                else Add(Stone(),new V(p.x,p.y-.06f*size,p.z),t.eulerAngles.y,size*.85f);
            }else if(a.Contains("SM_GrassTuft")){
                r.enabled=false;Add("CoastSedge_"+Random.Range(1,4),p,t.eulerAngles.y,t.lossyScale.x);
            }
            Record(r);
        }
        for(int i=0;i<280;i++){
            float z=Random.Range(1f,197f),off=(i%2==0?1:-1)*Random.Range(2f,11f);
            for(int j=0;j<4;j++){
                float s=z+Random.Range(-.9f,.9f);
                Add("CoastSedge_"+Random.Range(1,4),new V(X(s)+off+Random.Range(-.54f,.54f),H(s)-.036f,s),Random.Range(0,360),Random.Range(.63f,1.65f));
            }
        }
        for(int i=0;i<120;i++){
            float z=Random.Range(-6f,45f);
            Add(Stone(),new V(X(z)+Random.Range(-6f,6f),H(z)-.024f,z),i*65,.05f+Random.value*.13f);
        }
        var orbit=Object.FindAnyObjectByType<Unity.Cinemachine.CinemachineOrbitalFollow>();
        orbit.VerticalAxis.Value=orbit.VerticalAxis.Center=6;orbit.Radius=4.2f;Record(orbit);
        var composer=orbit.GetComponent<Unity.Cinemachine.CinemachineRotationComposer>();
        var comp=composer.Composition;comp.ScreenPosition=new Vector2(0,.04f);composer.Composition=comp;Record(composer);
        var ctrl=new SerializedObject(Object.FindAnyObjectByType<MistAndEcho.Player.ThirdPersonCameraController>());
        ctrl.FindProperty("baseFov").floatValue=48;ctrl.FindProperty("sprintFov").floatValue=53;ctrl.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
    }
    static void Pose(){
        var player=GameObject.Find("Player");
        var anim=player.GetComponentInChildren<Animator>();
        var stand=anim.runtimeAnimatorController.animationClips.First(x=>x.name.EndsWith("Idle"));
        stand.SampleAnimation(anim.gameObject,.2f);
    }
    static void VerifyShots(){
        var c=Camera.main;
        Shot(c,"verify_sea",new V(0,3.2f,8),new V(-3,.2f,-35),960,540,52);
        Shot(c,"verify_sea_angle",new V(10,2.4f,5),new V(-6,.6f,-14),960,540,50);
        Shot(c,"verify_back_mid",new V(0,12.2f,95),new V(0,4.5f,20),960,540,50);
        Shot(c,"verify_back_camp",new V(0,12.4f,185),new V(0,10.5f,100),960,540,50);
        Shot(c,"verify_road_right",new V(1,2.38f,13),new V(9.5f,5.2f,48),960,540,26);
        Shot(c,"verify_campfire",new V(-.6f,11.75f,193.8f),new V(-2.5f,10.8f,196),960,540,42);
        Shot(c,"verify_ruin",new V(-2.5f,4.2f,23),new V(-9,4.6f,34),960,540,45);
        Shot(c,"verify_gate",new V(-1.5f,12.2f,204),new V(-4,11.8f,224),960,540,48);
    }
    public static void InspectCurrentScene(){
        EditorSceneManager.OpenScene(root+"Scenes/Zone_01_Shore.unity");
        var art=GameObject.Find("Shore • coastline");
        Debug.Log("INSPECT art root present: "+(art!=null)+" count="+GameObject.FindObjectsByType<GameObject>().Count(g=>g.name=="Shore • coastline"));
        if(art)foreach(var r in art.GetComponentsInChildren<MeshRenderer>()){
            var p=r.transform.position;string n=r.transform.root==r.transform?r.name:r.name;
            var pr=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(r);
            if((pr.Contains("SM_Cliff")||pr.Contains("SM_Moss11"))&&p.x>4&&p.z>25&&p.z<115)
                Debug.Log("INSPECT cliff "+System.IO.Path.GetFileName(pr)+" pos="+p+" minY="+r.bounds.min.y+" ground="+H(p.z)+" size="+r.bounds.size);
            if(pr.Contains("BurnedHouseRuin")){
                var mf=r.GetComponent<MeshFilter>();
                Debug.Log("INSPECT ruin "+r.name+" uv="+(mf&&mf.sharedMesh&&mf.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0))+" mats="+string.Join(",",r.sharedMaterials.Select(m=>m?m.name:"null")));
            }
        }
        foreach(var g in AssetDatabase.FindAssets("t:Texture2D",new[]{folder.TrimEnd('/')})){
            var t=AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(g));
            Debug.Log("INSPECT tex "+t.name+" "+t.width+"x"+t.height);
        }
        Pose();VerifyShots();
    }
    static Material M(string n)=>AssetDatabase.LoadAssetAtPath<Material>(root+"Art/Materials/M_"+n+".mat");
    public static void PolishPass3(){
        EditorSceneManager.OpenScene(root+"Scenes/Zone_01_Shore.unity");
        var art=GameObject.Find("Shore \u2022 coastline").transform;
        var tar=M("RyeTar");var moss=M("RyeMoss");
        // 1. ruin materials
        foreach(var r in art.GetComponentsInChildren<MeshRenderer>()){
            var pr=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(r);
            if(!pr.Contains("BurnedHouseRuin"))continue;
            var mf=r.GetComponent<MeshFilter>();
            Debug.Log("P3 ruin uv="+mf.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0)+" size="+r.bounds.size);
            r.sharedMaterials=r.sharedMaterials.Select(m=>m.name=="M_GroundMuted"?moss:(m.name=="M_TimberDark"||m.name=="M_ShadowCool")?tar:m).ToArray();
            Record(r);
        }
        // 2. seal right cliff base
        foreach(var r in art.GetComponentsInChildren<MeshRenderer>()){
            var pr=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(r);var t=r.transform.root==r.transform?r.transform:null;
            var inst=PrefabUtility.GetOutermostPrefabInstanceRoot(r.gameObject);if(!inst)continue;t=inst.transform;var p=t.position;
            if(p.x<=15||p.z<34||p.z>72)continue;
            if(pr.Contains("SM_Moss11")&&r.bounds.size.x>10){t.position=new V(p.x,H(p.z)-3.35f,p.z);Record(t);}
            else if(pr.Contains("SM_Cliff")){t.position=new V(p.x,H(p.z)-3.65f,p.z);Record(t);}
        }
        var plug=art.Find("RightCliffPlug");
        if(!plug){
            plug=((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(root+"Art/Models/Environment/SM_Moss11.fbx"),art)).transform;plug.name="RightCliffPlug";
        }
        plug.position=new V(20.5f,H(52)-2.6f,52);plug.rotation=Quaternion.Euler(0,35,0);plug.localScale=V.one*7.5f;
        foreach(var c in plug.GetComponentsInChildren<Collider>())c.enabled=false;
        Record(plug);
        // 3. campfire
        var camp=Object.FindObjectsByType<Transform>().First(x=>x.name.Contains("Fisherman's camp"));
        var C=new V(-2.5f,10.56f,196f);
        var logs=camp.GetComponentsInChildren<MeshRenderer>().Where(x=>x.name=="Log"&&new Vector2(x.transform.position.x-C.x,x.transform.position.z-C.z).magnitude<2).OrderBy(x=>x.transform.GetSiblingIndex()).ToList();
        var coals=camp.GetComponentsInChildren<MeshRenderer>().Where(x=>x.name=="Coals"&&new Vector2(x.transform.position.x-C.x,x.transform.position.z-C.z).magnitude<2).OrderBy(x=>x.transform.GetSiblingIndex()).ToList();
        Debug.Log("P3 campfire logs="+logs.Count+" coals="+coals.Count);
        float[] az={18,92,158,235,312};float[] rad={.22f,.18f,.26f,.2f,.28f};float[] hh={.09f,.12f,.07f,.14f,.1f};float[] pit={14,20,11,22,16};float[] rol={-12,8,-5,14,-9};
        for(int i=0;i<logs.Count;i++){
            var t=logs[i].transform;
            if(i<5){
                float a=az[i]*Mathf.Deg2Rad;
                t.position=C+new V(Mathf.Cos(a)*rad[i],hh[i],Mathf.Sin(a)*rad[i]);
                t.rotation=Quaternion.Euler(pit[i],az[i]+90+(i*17)%30,rol[i]);
                t.localScale=new V(.095f+.005f*i,.09f+.004f*i,.68f+.05f*i);
                logs[i].enabled=true;logs[i].sharedMaterial=tar;
            }else if(i<7){
                t.position=C+(i==5?new V(.48f,.055f,-.35f):new V(.55f,.055f,-.22f));
                t.rotation=Quaternion.Euler(i==5?2:0,i==5?64:41,0);t.localScale=new V(.1f,.1f,.78f);
                logs[i].enabled=true;logs[i].sharedMaterial=tar;
            }else{logs[i].enabled=false;foreach(var c in logs[i].GetComponents<Collider>())c.enabled=false;}
        }
        Random.InitState(703);
        for(int i=0;i<coals.Count;i++){
            float a=Random.Range(0f,6.28f),rr=Random.Range(.04f,.21f);
            var t=coals[i].transform;
            t.position=C+new V(Mathf.Cos(a)*rr,Random.Range(.015f,.06f),Mathf.Sin(a)*rr);
            t.rotation=Quaternion.Euler(Random.Range(-15f,15f),Random.Range(0,360f),Random.Range(-15f,15f));
            t.localScale=new V(Random.Range(.1f,.16f),Random.Range(.04f,.075f),Random.Range(.09f,.15f));
        }
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        var cam=Camera.main;Pose();
        var fill=new GameObject("Overcast").AddComponent<Light>();fill.type=LightType.Directional;fill.intensity=1.4f;fill.transform.rotation=Quaternion.Euler(26,153,0);
        Shot(cam,"realBack",new V(0,1.87f,-4.2f),new V(0,1.32f,0));Shot(cam,"road",new V(1,2.38f,13),new V(2,3.3f,21));Shot(cam,"fish",new V(-1,11.98f,193),new V(-1.25f,11.62f,197));
        Shot(cam,"ryeYoung",new V(.26f,1.66f,1.32f),new V(0,1.49f,0),680,630,33);
        VerifyShots();
        Object.DestroyImmediate(fill.gameObject);
    }
    public static void MergeShoreWithTask08(){
        EditorSceneManager.OpenScene(root+"Scenes/Zone_01_Shore.unity");
        var man=GameObject.Find("Fisherman");
        if(man)foreach(var t in man.GetComponentsInChildren<Transform>(true).Where(x=>x!=man.transform&&x.name.Contains("PF_Fisherman")).ToArray())Object.DestroyImmediate(t.gameObject);
        var art=GameObject.Find("Shore \u2022 coastline");
        if(art)foreach(var t in art.GetComponentsInChildren<Transform>(true).Where(x=>x!=art.transform&&x.name.Contains("PF_Scarecrow")).ToArray())Object.DestroyImmediate(t.gameObject);
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        var m=typeof(MistAndEcho.Editor.IntegrateModelsAndPuzzlesTool).GetMethod("IntegrateShoreScene",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
        m.Invoke(null,null);
        Camera.main.clearFlags=CameraClearFlags.Skybox;
        Pose();
        var fill=new GameObject("Overcast").AddComponent<Light>();fill.type=LightType.Directional;fill.intensity=1.4f;fill.transform.rotation=Quaternion.Euler(26,153,0);
        VerifyShots();
        Shot(Camera.main,"road",new V(1,2.38f,13),new V(2,3.3f,21));
        Object.DestroyImmediate(fill.gameObject);
    }
    public static void OpenShore(){EditorSceneManager.OpenScene(root+"Scenes/Zone_01_Shore.unity");}
    public static void Check(){

        
        EditorSceneManager.OpenScene(root+"Scenes/Zone_01_Shore.unity");
        Dress(); EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene()); var c=Camera.main;
        var player=GameObject.Find("Player");
        var anim=player.GetComponentInChildren<Animator>();
        var clips=anim.runtimeAnimatorController.animationClips;
        var stand=clips.First(x=>x.name.EndsWith("Idle"));
        stand.SampleAnimation(anim.gameObject,.2f);
        Shot(c,"realBack",new V(0,1.87f,-4.2f),new V(0,1.32f,0));Shot(c,"road",new V(1,2.38f,13),new V(2,3.3f,21));Shot(c,"fish",new V(-1,11.98f,193),new V(-1.25f,11.62f,197));var fill=new GameObject("Overcast").AddComponent<Light>();fill.type=LightType.Directional;fill.intensity=1.4f;fill.transform.rotation=Quaternion.Euler(26,153,0);
        Shot(c,"ryeYoung",new V(.26f,1.66f,1.32f),new V(0,1.49f,0),680,630,33);
        Shot(c,"ryeLook",new V(.95f,1.31f,3.8f),new V(0,.96f,0),480,640,34);
        Shot(c,"ryeBack",new V(.45f,1.86f,-4f),new V(.4f,1.12f,0));
    }
}