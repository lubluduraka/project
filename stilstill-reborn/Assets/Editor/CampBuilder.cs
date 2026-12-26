using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using MistAndEcho.Evidence;
using MistAndEcho.Narrative;
using Object=UnityEngine.Object;

public static partial class Chapter01Builder
{
    [MenuItem("Tools/Mist & Echo/Camp/Build chapter IV")]
    public static void BuildCamp()
    {
        if(EditorSceneManager.GetActiveScene().isDirty && !Application.isBatchMode &&
           !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        var scene=EditorSceneManager.OpenScene(ScenePath);
        var old=GameObject.Find("04_Camp");
        if(old)Object.DestroyImmediate(old);
        new CampSite().Build();
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new Exception("Camp scene save failed");
        AssetDatabase.SaveAssets();
        Debug.Log("CAMP BUILD PASS");
    }
    sealed partial class CampSite
    {
        const string folder=AssetDir+"/Camp";
        readonly Transform root=new GameObject("04_Camp").transform;
        readonly List<Light> lights=new();
        readonly List<Bounds> blocked=new();
        readonly List<(Vector2,Vector2)> roads=new();
        readonly Dictionary<string,Material> materials=new();
        CampChapter c;
        Material M(string key)
        {
            if(materials.TryGetValue(key,out var mat))return mat;
            mat=AssetDatabase.LoadAssetAtPath<Material>(matDir+"/Veil_"+key+".mat");
            if(!mat)throw new Exception("Missing Veil_"+key);
            return materials[key]=mat;
        }
        Transform Group(string name,Vector3 position,Transform parent=null)
        {
            var tr=new GameObject(name).transform;
            tr.SetParent(parent?parent:root,false);tr.localPosition=position;return tr;
        }
        GameObject Part(string name,string mat,Vector3 pos,Vector3 size,bool solid=false,Transform parent=null,Vector3 rot=default,PrimitiveType type=PrimitiveType.Cube)
        {
            var go=GameObject.CreatePrimitive(type);
            go.name=name;
            go.transform.SetParent(parent?parent:root,false);
            go.transform.localPosition=pos;go.transform.localScale=size;go.transform.localRotation=Quaternion.Euler(rot);
            go.GetComponent<Renderer>().sharedMaterial=M(mat);
            if(!solid)Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }
        void Beam(Vector3 a,Vector3 b,float w,string mat="Wood",Transform parent=null)
        {
            var g=Part("Beam",mat,(a+b)*.5f,new(w,w,(b-a).magnitude),false,parent);
            g.transform.localRotation=Quaternion.LookRotation(b-a,Mathf.Abs((b-a).normalized.y)>.99f?Vector3.right:Vector3.up);
        }
        void Rail(float x,float z,float X,float Z,bool rope=true)
        {
            var a=new Vector3(x,1.7f,z);var b=new Vector3(X,1.7f,Z);
            var barrier=Group("Rail", (a+b)*.5f+Vector3.up*.63f);
            barrier.rotation=Quaternion.LookRotation(b-a);
            barrier.gameObject.AddComponent<BoxCollider>().size=new(.16f,1.3f,(a-b).magnitude+.12f);
            int steps=Mathf.CeilToInt((a-b).magnitude/3.6f);
            for(int i=0;i<=steps;i++)
            {
                var h=Vector3.Lerp(a,b,(float)i/steps);
                Part("Post","Bark",h+Vector3.up*.59f,new(.14f,1.18f,.14f));
                if(i==steps)continue;
                var end=Vector3.Lerp(a,b,(i+1f)/steps);
                if(rope)
                {
                    Vector3 middle=(h+end)*.5f+Vector3.up*.75f;
                    Beam(h+Vector3.up,middle,.047f,"Cord");Beam(middle,end+Vector3.up,.047f,"Cord");
                }
                else for(int j=0;j<2;j++)Beam(h+Vector3.up*(.45f+j*.55f),end+Vector3.up*(.45f+j*.55f),.1f,"Boards");
            }
        }
        void Road(float x,float z,float X,float Z,float width=3)
        {
            var a=new Vector3(x,1.711f,z);var b=new Vector3(X,1.711f,Z);
            // The same polylines drive vertex tint, grass clearance and tree exclusions.
            roads.Add((new(x,z),new(X,Z)));
        }
        void Point(string id,string label,float x,float y,float z,float width=.55f)
        {
            var tr=Group("Contact "+id,new(x,y,z));
            var p=tr.gameObject.AddComponent<CampPoint>();p.id=id;p.prompt=label;p.camp=c;
            var col=tr.gameObject.AddComponent<BoxCollider>();col.isTrigger=true;
            col.size=new(width,.68f,.42f);
        }
        void Lamp(float x,float y,float z,bool cool=false)
        {
            var pos=new Vector3(x,y,z);
            Part("Shade","Oxide",pos+Vector3.up*.11f,new(.56f,.049f,.56f),false,null,default,PrimitiveType.Cylinder);
            Part("Bulb","LampGlow",pos,new(.21f,.18f,.21f),false,null,default,PrimitiveType.Sphere);
            var l=Group("Light",pos-Vector3.up*.14f).gameObject.AddComponent<Light>();
            l.type=LightType.Point;l.range=cool?11:6;l.intensity=cool?3:2.1f;
            l.color=cool?new(.67f,.8f,1):new(1,.71f,.4f);lights.Add(l);
        }
        void Cabin(float x,float z,bool open=false)
        {
            blocked.Add(new Bounds(new(x,2,z),new(19,15,18)));
            float gap=open?3.7f:1.55f;
            Part("Rear","Boards",new(x,3.44f,z+5),new(12,3.48f,.16f),true);
            Part("Floor","FloorWood",new(x,1.72f,z),new(12,.08f,10),true);
            for(int i=-1;i<=1;i+=2)
            {
                Part("Side","Boards",new(x+i*6,3.44f,z),new(.16f,3.48f,10),true);
                Part("Front","WoodDark",new(x+i*(3+gap/2),3.44f,z-5),new(6-gap,3.48f,.16f),true);
                for(float dx=gap+.12f;dx<6;dx+=.34f)
                    Part("Cladding","Boards",new(x+i*dx,3.45f,z-5.095f),new(.30f,3.45f,.08f));
                if(!open)
                {
                    Part("Pane","Glass",new(x+i*3.9f,3.43f,z-5.18f),new(2.2f,1.45f,.07f));
                    for(int j=-1;j<=1;j++)
                    {
                        Part("Frame","Wood",new(x+i*3.9f+j*1.1f,3.43f,z-5.25f),new(.08f,1.59f,.11f));
                        Part("Frame","Wood",new(x+i*3.9f,3.43f+j*.75f,z-5.25f),new(2.27f,.08f,.1f));
                    }
                }
                Part("Roof","Roof",new(x+i*3.25f,6.12f,z),new(7,.22f,11.4f),true,null,new(0,0,-i*18));
                Beam(new(x,7.19f,z-5.65f),new(x+i*6.6f,5.02f,z-5.65f),.19f,"Bark");
            }
            Part("Lintel","Bark",new(x,4.96f,z-5),new(12,.42f,.25f),true);
            for(int k=-1;k<=1;k+=2)for(int j=0;j<10;j++)Part("Gable","WoodDark",new(x,5.24f+.19f*j,z+k*5),new(11.9f-j*1.16f,.2f,.17f));
        }
        void Canopy(float x,float z,float w,float depth)
        {
            blocked.Add(new Bounds(new(x,2,z),new(w+6,10,depth+6)));
            for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2)
                Part("Post","Bark",new(x+i*(w*.5f-.35f),3.25f,z+j*(depth*.5f-.35f)),new(.19f,3.1f,.19f),true);
            Part("Canopy","Roof",new(x,4.92f,z),new(w,.17f,depth),true,null,new(4,0,0));
            Beam(new(x-w/2,4.65f,z),new(x+w/2,4.65f,z),.17f);
        }
        void Table(float x,float z,float w=3,float height=.85f)
        {
            Part("Top","Boards",new(x,1.7f+height,z),new(w,.1f,1),true);
            for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2)
                Part("Foot","WoodDark",new(x+i*(w/2-.14f),1.7f+height/2,z+j*.39f),new(.1f,height,.1f),true);
        }
        public void Build()
        {
            EnsureFolder(folder);
            c=root.gameObject.AddComponent<CampChapter>();
            c.chapter=Object.FindAnyObjectByType<ChapterOneController>();
            c.chapter.camp=c;
            c.items=new EvidenceItemSO[4];int k=0;
            foreach(var pair in new[]{("mikkel_whistle","Свистулька с буквой M"),("evac_tape","Кассета дежурного"),("south_channel_map","Схема отводного канала"),("mail_register_copy","Копия почтового журнала · Вест, Мара")})
            {
                var item=ScriptableObject.CreateInstance<EvidenceItemSO>();
                item.itemId=pair.Item1;item.title=pair.Item2;item.description=pair.Item2;item.isKeyItem=true;
                item.category=EvidenceCategory.KeyItem;
                item=Bake(item,folder+"/"+pair.Item1+".asset");
                if(!c.chapter.inventory.catalog.Contains(item))c.chapter.inventory.catalog=c.chapter.inventory.catalog.Append(item).ToArray();
                c.items[k++]=item;
            }
            EditorUtility.SetDirty(c.chapter.inventory);
            var boundary=GameObject.Find("Camp boundary");
            if(!boundary||!boundary.TryGetComponent<BoxCollider>(out var fence) || !GameObject.Find("@Camp"))
                throw new Exception("Check school seam and @Camp");
            var seam=fence.transform.TransformPoint(fence.center);
            var extent=Vector3.Scale(fence.size,fence.transform.lossyScale)*.5f;
            if(Vector3.Distance(seam,new(139,2.4f,91))>.2f || extent.z<5 || extent.x>.3f)
                throw new Exception("School boundary moved: "+seam+" size "+fence.size);
            Debug.Log("CAMP seam "+new Bounds(seam,extent*2)+" @Camp "+GameObject.Find("@Camp").transform.position);
            Terrain();
            Buildings();
            Dock();
            Echoes();
            Forest();
            CoverGround(); Horizon(); Dressing();
            c.lamps=lights.ToArray();
            Physics.SyncTransforms();
            if(!Physics.Raycast(new(139,3,91),Vector3.down,2))throw new Exception("No ground at school seam");
            fence.enabled=false;
            EditorUtility.SetDirty(fence);
            c.motes=Enumerable.Range(0,16).Select(i=>Part("Mote","LampGlow",new(0,-10,0),Vector3.one*.034f).transform).ToArray();
        }
        void Terrain()
        {
            void Land(float x,float z,float X,float Z,string mat="Ground")
            {
                Part("Permanent ground",mat,new((x+X)/2,.65f,(z+Z)/2),new(X-x,2.1f,Z-z),true);
            }
            Land(136,82,190,204);Land(190,127,229,204);Land(229,143,235,204);
            Land(229,136.7f,235,139.3f,"FloorWood");
            Land(248.2f,133,260,144,"Boards");Land(251,144,276,195);
            Land(235,181,251,185,"Boards");
            Part("Lake","Stream",new(253,.25f,132),new(160,.05f,163));
            // No continuous dry bank between 7 and 8. The only other crossing is the barred footpath.
            Rail(136,82,190,82);Rail(136,82,136,85);Rail(136,97,136,204);
            Rail(136,204,235,204);Rail(190,82,190,127);Rail(190,127,229,127);
            Rail(229,127,229,136.7f);Rail(229,139.3f,229,143);Rail(229,143,235,143);
            Rail(229,136.7f,235,136.7f);Rail(229,139.3f,235,139.3f);
            Rail(235,143,235,181);Rail(235,185,235,204);
            Rail(235,181,251,181,false);Rail(235,185,251,185,false);
            Rail(251,144,251,181);Rail(251,185,251,195);Rail(251,195,276,195);
            Rail(276,144,276,195);Rail(260,144,276,144);
            Rail(248.2f,133,260,133);Rail(248.2f,133,248.2f,136.7f);Rail(248.2f,139.3f,248.2f,144);
            Rail(248.2f,144,255,144,false);Rail(258,144,260,144,false);Rail(260,133,260,144);
            Road(136,91,150,91);Road(150,91,162,103);Road(162,103,166,117);Road(166,117,181,128);
            Road(181,128,203,144);Road(203,144,221,158);Road(181,128,169,132,2);
            Road(169,132,167,152,2);Road(167,152,163,166,2);Road(163,166,190,178,2);
            Road(221,158,190,178);Road(190,178,231,182);Road(221,158,231,179);Road(221,158,227,138);
            Road(227,138,229,138,2);Road(227,138,227,178,2);
            Road(256,145,263,171);Road(263,171,267,183);Road(251,183,267,183);

        }
        void Buildings()
        {
            Cabin(190,185);Cabin(221,168);Cabin(206,193);
            Canopy(221,158,5,3);
            Lamp(221,4.27f,157.5f);
            Part("Noticeboard","Bark",new(221,3.04f,158.6f),new(3.55f,1.9f,.19f),true);
            for(int i=-1;i<=1;i+=2)Part("Stand","Wood",new(221+i*1.52f,2.77f,158.68f),new(.16f,2.14f,.13f),true);
            for(int i=0;i<4;i++)
            {
                float x=219.86f+i*.75f;
                Part("Wet list","Paper",new(x,3.15f,158.48f),new(.65f,1.02f,.025f),false,null,new(0,0,i*2-3));
                for(int j=0;j<7;j++) Part("Name","WoodDark",new(x,3.54f-j*.096f,158.46f),new(.32f+.075f*((i+j)%3),.015f,.009f));
                Part("Pin","Oxide",new(x,3.6f,158.44f),Vector3.one*.047f);
            }
            Point("board","Списки эвакуации",221,2.94f,158.27f,2.8f);
            Part("Pole","Metal",new(215,5.7f,158),new(.1f,8,.1f),true);
            Part("Flag","Rags",new(215.8f,8.7f,158),new(1.6f,.87f,.035f));
            Table(190,183.6f);
            Lamp(190,4.5f,183);
            Part("Folder","Coat",new(190,2.625f,183.46f),new(.96f,.055f,.58f));
            c.blotter=Group("Blotter slide",new(190,2.668f,183.43f));
            Part("Blotter","Paper",Vector3.zero,new(.87f,.02f,.52f),false,c.blotter);
            Part("Clip","Metal",new(190,2.69f,183.2f),new(.35f,.04f,.05f));
            Point("A","Вытянуть промокашку",190,2.72f,183.05f);
            for(int i=-1;i<=1;i+=2)
            for(int j=0;j<2;j++)
            {
                Table(190+i*3.8f,183+j*4,2.5f);
                Table(190+i*3.8f+.2f*j,181.85f+j*4,2,.42f);
            }
            Part("Partition","Boards",new(221,3.4f,170),new(.12f,3.4f,6),true);
            for(int i=0;i<2;i++)
            {
                float x=217.2f+i*1.55f;
                for(int j=0;j<2;j++)
                {
                    Part("Bunk","Wood",new(x,2.13f+j*1.39f,169),new(1.25f,.19f,2.35f),true);
                    Part("Mattress","Linen",new(x,2.27f+j*1.39f,169),new(1.2f,.15f,2.22f));
                }
                for(int h=-1;h<=1;h+=2)for(int l=-1;l<=1;l+=2)
                    Part("Bedpost","WoodDark",new(x+h*.59f,2.86f,169+l*1.08f),new(.09f,2.32f,.09f),true);
                var tag=Part("Tag","Paper",new(x,2.14f,167.79f),new(.39f,.17f,.025f));
                if(i==0)c.bunkTag=tag.transform;
            }
            Point("L22","Повернуть бирку",217.2f,2.36f,167.61f);
            Table(224,169,2);Lamp(221,4.65f,166.5f);
            Part("Compass","Metal",new(224,2.65f,168.83f),new(.24f,.05f,.24f),false,null,default,PrimitiveType.Cylinder);
            Beam(new(223.95f,2.71f,168.81f),new(224.05f,2.71f,168.86f),.03f,"Oxide");
            Point("L23","Постучать по компасу",224,2.7f,168.46f);
            for(int i=-1;i<=1;i+=2)
            {
                Beam(new(223,3.37f,162.79f),new(223+i*.4f,3.59f,162.79f),.045f,"Paper");
                Beam(new(223,3.37f,162.79f),new(223+i*.15f,3.19f,162.79f),.045f,"Paper");
            }
            Canopy(231,183,7.4f,7);
            Lamp(231,4.33f,183);
            for(int i=0;i<13;i++)
            {
                float t=i*6.283f/13;
                Part("Hearth","Stone",new(230+Mathf.Sin(t),1.87f,183+Mathf.Cos(t)),new(.44f,.33f,.34f),true,null,new(0,t*57,0));
            }
            for(int i=-1;i<=1;i+=2) Beam(new(229.45f,1.93f,183+.4f*i),new(230.55f,1.93f,183-.4f*i),.18f,"Bark");
            Table(233,183,2.3f,.48f);Table(229,185,2);
            c.looseBoard=Group("Loose plank",new(233,2.24f,182.91f));
            Part("Plank","Wood",new(0,0,-.24f),new(2.28f,.05f,.48f),false,c.looseBoard);
            for(int j=-1;j<=1;j+=2)Part("Nail","Metal",new(j, .03f,-.08f),new(.038f,.014f,.038f),false,c.looseBoard);
            c.whistle=Part("Whistle","Metal",new(233,1.83f,182.27f),new(.25f,.11f,.1f));
            c.whistle.SetActive(false);
            Point("M","Поднять свистульку · M",233,2.12f,182.19f);
            Point("B","Приподнять доску",233,2.35f,182.43f);
            Part("Mug","Metal",new(229,2.74f,184.8f),new(.23f,.14f,.23f),false,null,default,PrimitiveType.Cylinder);
            Part("Note","Paper",new(229,2.61f,184.84f),new(.42f,.02f,.29f));
            Point("L24","Осмотреть кружку",229,2.7f,184.45f);
            Part("Marker","Bark",new(175,3.5f,131.8f),new(.52f,3.6f,.5f),true);
            Part("Weathered sign","Boards",new(175,3.15f,131.48f),new(1.74f,.64f,.14f),true);
            Point("L19","Прочитать табличку",175,3.1f,131.22f);
            Part("Lookout","FloorWood",new(168,1.73f,152),new(6,.12f,6),true);
            Rail(165,149,165,155,false);Rail(171,149,171,155,false);
            for(int i=-1;i<=1;i+=2)
                Part("Lens","Metal",new(170.5f,2.9f,152+i*.13f),new(.22f,.28f,.22f),false,null,new(0,0,90),PrimitiveType.Cylinder);
            Beam(new(170.5f,1.79f,152),new(170.5f,2.94f,152),.09f,"Metal");
            Point("L20","Посмотреть в бинокль",170.21f,2.9f,152);
            Table(185,178,2);
            Part("Sink","Enamel",new(184.61f,2.69f,178),new(.76f,.19f,.6f));
            Part("Box","Metal",new(185.49f,2.78f,178),new(.64f,.35f,.6f));
            Point("L21","Открыть короб",185.5f,2.8f,177.43f);
        }
    }
}
