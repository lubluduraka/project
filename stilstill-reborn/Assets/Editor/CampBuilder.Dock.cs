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
    sealed partial class CampSite
    {
        Transform Ring(float x)
        {
            Part("Dock post","Bark",new(x,1.65f,138.94f),new(.28f,2.9f,.28f),true);
            var tr=Group("Mooring ring",new(x,2.87f,138.74f));
            Vector3 At(float t)=>new(.16f*Mathf.Cos(t),-.16f+.16f*Mathf.Sin(t),0);
            for(int i=0;i<12;i++)Beam(At(i*Mathf.PI/6),At((i+1)*Mathf.PI/6),.046f,"Metal",tr);
            return tr;
        }
        void Dock()
        {
            Point("C","Стереть ил с отметки",232.2f,2.46f,137.35f);
            Part("Gauge","Bark",new(232.2f,1.56f,137.01f),new(.25f,2.6f,.25f),true);
            Part("White notch","Paper",new(232.2f,2.45f,137.01f),new(.28f,.11f,.28f));
            c.silt=Part("Silt","Ground",new(232.2f,2.46f,137.16f),new(.28f,.16f,.03f)).transform;
            c.ring=Ring(234.52f);c.ringBack=Ring(248.84f);
            Point("ring","Закрепить кольцо",234.48f,2.73f,138.54f);
            Point("back","Закрепить кольцо",248.84f,2.73f,138.54f);
            c.plankRoot=Group("Anchored span",new(241.6f,1.7f,138)).gameObject;
            c.stops=Group("Water edge",Vector3.zero).gameObject;
            c.pathRails=Group("Side ropes",Vector3.zero).gameObject;
            c.reflection=Group("Reflected path",Vector3.zero).gameObject;
            c.planks=new Transform[32];
            for(int i=0;i<32;i++)
            {
                float off=(i-15.5f)*13.2f/32;
                var plank=Part("EchoAnchored","Boards",new(off,-.065f,0),new(.414f,.13f,2.52f),true,c.plankRoot.transform);
                c.planks[i]=plank.transform;
                Part("Edge","EchoEdge",new(.41f,.51f,0),new(.085f,.025f,1),false,plank.transform);
                Part("Reflected board","WoodDark",new(241.6f+off,.299f,138),new(.36f,.02f,2.4f),false,c.reflection.transform,new(0,Mathf.Sin(i)*3,0));
            }
            for(int i=-1;i<=1;i+=2)
            {
                var tr=Group("Stop",new(241.6f+i*6.59f,2,138),c.stops.transform);
                tr.gameObject.AddComponent<BoxCollider>().size=new(.12f,2.4f,2.8f);
                var edge=Group("Rail",new(241.6f,2,138+i*1.27f),c.pathRails.transform);
                edge.gameObject.AddComponent<BoxCollider>().size=new(13.45f,1.9f,.1f);
                for(int j=0;j<6;j++)
                {
                    float x=235+j*2.64f;
                    Part("Pile","Bark",new(x,1.17f,138+i*1.52f),new(.27f,2.3f+.55f*Mathf.Sin(j*3.5f+i),.29f),false,null,new(0,0,Mathf.Sin(j)*6));
                    Part("Broken boards","WoodDark",new(x,.97f,138+i*.76f),new(.33f,.12f,1.35f),false,null,new(25*i,j*16,9));
                }
            }
            c.plankRoot.SetActive(false);c.pathRails.SetActive(false);
            // East wall, open western gable and a service exit to the north.
            for(int i=0;i<10;i++)Part("East gable","WoodDark",new(259.7f,5.14f+i*.19f,138.5f),new(.22f,.22f,11.8f-i*1.12f));
            Part("East","Boards",new(259.7f,3.46f,138.5f),new(.22f,3.52f,10.8f),true);
            for(int i=-1;i<=1;i+=2)
            {
                Part("Shed roof","Roof",new(254.4f,6.12f,138.5f+i*2.92f),new(12,.21f,6.38f),true,null,new(19*i,0,0));
                Part("Door jamb","WoodDark",new(249.8f,3.47f,138+3.75f*i),new(.24f,3.54f,2.45f),true);
                Beam(new(248.44f,7.19f,138.5f),new(248.44f,5.1f,138.5f+i*6),.21f,"Wood");
                for(int j=0;j<8;j++) Part("Slat","Boards",new(249.62f,3.5f,138+i*(2.62f+j*.31f)),new(.18f,3.6f,.28f));
            }
            for(int j=0;j<10;j++)Part("Gable","WoodDark",new(249.67f,5.14f+.19f*j,138.5f),new(.2f,.22f,11.8f-j*1.12f));
            Part("South","Boards",new(254.65f,3.43f,133.12f),new(10.3f,3.48f,.22f),true);
            Part("North","Boards",new(252.42f,3.43f,143.84f),new(5.2f,3.48f,.23f),true);
            Part("North","Boards",new(259,3.43f,143.84f),new(2,3.48f,.23f),true);
            Lamp(249.12f,5.05f,138);
            for(int i=-1;i<=1;i+=2)
            {
                for(int j=0;j<5;j++)
                    Part("Hull","Wood",new(253.45f,1.91f+j*.15f,136+i*(.51f+j*.1f)),new(5.3f+j*.12f,.14f,.1f),false,null,new(-i*25,0,0));
                Beam(new(250.38f,2.76f,136),new(252.5f,2.61f,136+i*.99f),.13f,"Boards");
                Beam(new(257,1.78f,134+i*.27f),new(259.46f,4.02f,134+i*.27f),.1f);
            }
            Part("Boat","WoodDark",new(253.5f,2.02f,136),new(5.52f,.54f,1.35f),true);
            for(int j=0;j<4;j++)Part("Seat","Boards",new(251.8f+j*1.1f,2.46f,136),new(.35f,.08f,1.77f));
            for(int i=0;i<12;i++)Beam(new(252+i*.19f,4.84f,133.4f),new(251+i*.25f,2.4f,133.9f),.023f,"Cord");
            Part("Locker back","Metal",new(253,2.88f,143.49f),new(1.75f,2.34f,.14f),true);
            for(int i=-1;i<=1;i+=2)Part("Locker side","Metal",new(253+i*.86f,2.88f,143.16f),new(.1f,2.34f,.72f),true);
            for(int j=0;j<4;j++)Part("Shelf","Oxide",new(253,1.85f+.71f*j,143.16f),new(1.76f,.07f,.73f),true);
            c.locker=Group("Hinge",new(252.12f,2.87f,142.72f));
            Part("Locker door","Metal",new(.88f,0,0),new(1.77f,2.32f,.1f),true,c.locker);
            c.handle=Group("Handle",new(253.6f,2.87f,142.57f));
            Part("Grip","EchoEdge",new(-.13f,0,0),new(.34f,.07f,.08f),false,c.handle);
            c.handle.gameObject.SetActive(false);
            Point("lock","Повернуть ручку",253.55f,2.84f,142.45f);
            c.tape=Part("Tape","Coat",new(253.42f,3.42f,142.97f),new(.44f,.21f,.14f));
            c.map=Part("Chart","Paper",new(252.64f,2.62f,143.06f),new(.65f,.04f,.47f));
            Part("Deck","Metal",new(252.55f,3.48f,143.12f),new(.62f,.34f,.43f));
            Point("deck","Прослушать кассету",252.43f,3.49f,142.62f);
            Point("tape","Взять кассету",253.47f,3.32f,142.64f);
            Point("map","Развернуть схему",252.73f,2.62f,142.62f);
            c.gate=Part("Service gate","Boards",new(256.5f,2.88f,144),new(3,2.38f,.19f),true).transform;
            c.shortcut=Part("Shortcut","Boards",new(250,2.82f,183),new(.18f,2.23f,4),true).transform;
            // Keep the bolt on the station side, unreachable through the boards.
            Point("shortcut","Снять засов",250.35f,2.78f,183);
            Part("Intake","Stone",new(267,4,190),new(15,4.6f,5),true);
            Lamp(267,5.34f,187.11f,true);
            Table(267,186.72f,3);
            c.copy=Part("Mail register","Paper",new(267,2.64f,186.53f),new(.74f,.08f,.48f));
            Point("copy","Вест, Мара · взять копию журнала",267,2.75f,186.13f);
            for(int i=-1;i<=1;i+=2)Beam(new(307+i*2,0,109),new(307+i,15,109),.28f,"Metal");
            for(int i=0;i<5;i++)Beam(new(305.55f,3*i,109),new(308.45f,3*i+3,109),.16f,"Metal");
            Lamp(307,15,109,true);
            for(int i=0;i<17;i++) Part("Glint","Glass",new(306-i*2,.303f,109+i*.25f),new(.12f,.02f,1.4f+Mathf.Sin(i)*.67f));
        }
        Transform Person(Transform parent,Vector3 position,float h)
        {
            var actor=Group("Memory",position,parent);
            // Same silhouette and proportions as the school memory, no second actor rig.
            var source=h<1.5f ? c.chapter.school.windowChild : c.chapter.school.adult;
            var mesh=source.GetComponent<MeshFilter>().sharedMesh;
            var body=Group("Silhouette",Vector3.zero,actor);
            body.localScale=Vector3.one*(h/mesh.bounds.size.y);
            body.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            body.gameObject.AddComponent<MeshRenderer>().sharedMaterial=M("EchoGhost");
            return actor;
        }
        void Echoes()
        {
            var a=Group("Dining",new(190,1.76f,184.56f));
            var b=Group("Fire",new(232,1.72f,183.65f));
            var pier=Group("Pier",new(233.45f,1.72f,137.53f));
            var memory=Group("Memory on glass",new(221,1.72f,158.02f));
            Person(a,new(-.65f,0,0),1.81f);Person(a,new(.72f,0,.25f),1.74f);
            Part("Ledger","EchoEdge",new(0,.93f,-1.15f),new(.71f,.018f,.48f),false,a);
            c.figures=new[]{Person(b,new(0,0,0),1.36f),Person(b,Vector3.right,1.21f),Person(b,Vector3.left,1.25f),Person(pier,Vector3.zero,1.54f)};
            c.falling=Part("M","EchoEdge",Vector3.zero,new(.17f,.08f,.1f),false,b).transform;
            Person(b,new(1.43f,0,2.1f),1.69f);
            Person(pier,new(-2.51f,0,.2f),1.83f);
            c.paperPart=Part("Torn sheet","Paper",Vector3.zero,new(.38f,.19f,.03f),false,pier).transform;
            Part("School token","EchoEdge",new(.27f,.67f,-.15f),new(.09f,.12f,.04f),false,c.figures[3]);
            Person(memory,new(-.41f,0,0),1.57f);Person(memory,new(.29f,0,0),1.79f);
            void Drawing(Transform parent,bool head,bool tail)
            {
                void Stroke(float x,float y,float a,float b) =>
                    Beam(new(x,y,-.021f),new(a,b,-.021f),.014f,"Coat",parent);
                if(head)
                {
                    Stroke(-.24f,0,-.12f,.09f); Stroke(-.12f,.09f,.04f,0);
                    Stroke(-.24f,0,-.12f,-.09f);Stroke(-.12f,-.09f,.04f,0);
                    Stroke(-.16f,.01f,-.14f,.02f);
                }
                if(tail)
                {
                    Stroke(.04f,0,.16f,.08f);Stroke(.16f,.08f,.16f,-.08f);Stroke(.16f,-.08f,.04f,0);
                }
            }
            var sheet=Group("Fish",new(.02f,.99f,-1.15f),a);
            sheet.localRotation=Quaternion.Euler(76,0,0);
            Drawing(sheet,true,true);
            var scrap=Group("Scrap",new(.15f,.85f,-.2f),c.figures[0]);
            Part("List","Paper",new(.1f,0,0),new(.16f,.23f,.016f),false,scrap);
            Drawing(scrap,false,true);
            c.visions=new[]{a.gameObject,b.gameObject,pier.gameObject,memory.gameObject};
            foreach(var g in c.visions)g.SetActive(false);
        }
        void Forest()
        {
            var model=GameObject.Find("Spruce 4");
            if(!model)throw new Exception("Missing spruce");
            Physics.SyncTransforms();
            var rand=new System.Random(332);
            int planted=0;
            blocked.Add(new Bounds(new(166,2,152),new(14,10,14)));
            blocked.Add(new Bounds(new(193,2,140),new(5,10,5)));
            blocked.Add(new Bounds(new(228,2,139),new(17,10,15)));
            foreach(var point in root.GetComponentsInChildren<CampPoint>())blocked.Add(new Bounds(point.transform.position,Vector3.one*8));
            for(int j=0;j<800;j++)
            {
                float x=141+rand.Next(90),z=85+rand.Next(117);
                if(x>186 && z<132 || x>201 && x<229 && z>144 && z<189 || z<96 && x<152)continue;
                if(z>144 && z<156 && x>166)continue;
                var pos=new Vector3(x,2,z);
                if(blocked.Any(b=>b.Contains(pos)))continue;
                if(roads.Any(r=>{
                    var diff=new Vector2(x,z)-r.Item1;
                    var direction=r.Item2-r.Item1;
                    return (diff-direction*Mathf.Clamp01(Vector2.Dot(diff,direction)/direction.sqrMagnitude)).magnitude<4;
                }))continue;
                if(!Physics.Raycast(new(x,6,z),Vector3.down,out var hit,5,~0,QueryTriggerInteraction.Ignore) || hit.collider.name!="Permanent ground") continue;
                var pine=Object.Instantiate(model,root);
                pine.name="Camp spruce";
                pine.transform.position=hit.point;
                pine.transform.rotation=Quaternion.Euler(0,rand.Next(360),0);
                pine.transform.localScale*=.82f+(float)rand.NextDouble()*.48f;
                blocked.Add(new Bounds(pos,new(5,12,5)));
                planted++;
            }
            Debug.Log("CAMP grounded trees "+planted);
        }
    }
}