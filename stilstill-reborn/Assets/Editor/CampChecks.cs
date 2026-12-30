using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using MistAndEcho.Core;
using MistAndEcho.Narrative;
using MistAndEcho.Player;

public static partial class RebornChecks
{
    public static void BuildCamp() => Chapter01Builder.BuildCamp();
    public static void Camp()
    {
        EditorSceneManager.OpenScene(Chapter01Builder.ScenePath);
        var c=Object.FindAnyObjectByType<ChapterOneController>();
        Check(c && c.camp && c.camp.name=="04_Camp" && c.camp.chapter==c,"Camp root");
        Check(!GameObject.Find("Camp boundary").GetComponent<Collider>().enabled,"Camp boundary");
        Check(c.camp.planks.Length==32 && !c.camp.plankRoot.activeSelf && c.camp.stops.activeSelf,"Gap");
        var points=c.camp.GetComponentsInChildren<CampPoint>().ToDictionary(p=>p.id);
        foreach(var id in new[]{"A","C","B","M","board","ring","back","lock","deck","map","tape","copy","shortcut","L19","L20","L21","L22","L23","L24"})
            Check(points.ContainsKey(id),"Missing "+id);
        foreach(var item in c.camp.items)
            Check(c.inventory.catalog.Count(i=>i==item)==1,"Catalog "+item);
        Physics.SyncTransforms();
        CheckCampDressing(c.camp);
        foreach(var pos in new[]{new Vector3(139,3,91),new(221,3,156),new(233.8f,3,138),new(249.5f,3,138),new(263,3,171)})
            Check(Physics.Raycast(pos,Vector3.down,2),"No floor "+pos);
        Check(!Physics.Raycast(new(241.6f,3,138),Vector3.down,2),"Gap is solid");
        Check(c.camp.gate.GetComponent<BoxCollider>() && c.camp.shortcut.GetComponent<BoxCollider>(),"Missing barriers");
        int passes=0,total=0;
        foreach(var order in new[]{"ABC","ACB","BAC","BCA","CAB","CBA"})
        foreach(var l in "KUR")foreach(var r in "KUR")
        {
            string links=""+l+r;
            var state=new GameStateManager{campBoardSlots=order,campBoardLinks=links};
            state.SetStoryFlag("MikkelWhistleRecovered");state.itemIds.Add("mikkel_whistle");
            if(CampChapter.Validate(order,links)==""){passes++;Check(order=="ACB" && links=="KU","False result");}
            else
            {
                CampChapter.Reject(state);
                string expected=order switch {"ABC"=>"A--","CAB"=>"--B","BCA"=>"-C-","ACB"=>"ACB",_=>"---"};
                Check(state.campBoardSlots==expected,"Lost fixed card "+order);
                if(order=="BAC"||order=="CBA")Check(state.campTrayPair.StartsWith(order=="BAC"?"AC":"CB"),"Lost pair");
                if(order=="ACB")Check(state.campBoardLinks==(l=='K'?"K":"-")+(r=='U'?"U":"-"),"Lost link");
                Check(state.itemIds.Count==1 && state.HasStoryFlag("MikkelWhistleRecovered"),"Lost M");
            }
            total++;
        }
        Check(total==54 && passes==1,"Unique solution");
        foreach(var id in new[]{"alice","gather","hand","go","boardA","boardC","t0","t1","t2","t3","t4","name","forgot","write","thirteen"})
        {
            var audio=Resources.Load<AudioClip>("CampAudio/ru/"+id);
            Check(audio && audio.channels==1 && audio.length>.3f,"Audio "+id);
        }
        Debug.Log("CAMP SCENE PASS / 54 combinations, 1 solution, pairs retained, 19 points, static floors, RU voices");
    }
    static void CheckCampDressing(CampChapter camp)
    {
        var parts=camp.transform.Cast<Transform>().ToArray();
        var floors=parts.Where(t=>t.name=="Floor").Select(t=>t.GetComponent<Collider>().bounds).ToArray();
        Check(floors.Length==3,"Missing camp cabin");
        foreach(var floor in floors)
        {
            var area=floor;
            area.Expand(new Vector3(2,4,2));
            foreach(var tree in parts.Where(t=>t.name is "Ridge" or "Camp spruce"))
                Check(!area.Contains(tree.position),"Tree in cabin: "+tree.position);
            foreach(float dx in new[]{-1f,0f,1f})
            {
                var start=floor.center+new Vector3(dx,1.3f,-6);
                bool solid=Physics.Raycast(start,Vector3.forward,2,~0,QueryTriggerInteraction.Ignore);
                Check(solid==(floor.center.z>190),"Wrong cabin access at "+start);
            }
        }
        var entrance=camp.GetComponentsInChildren<Veil.Darkroom.DarkroomEntrance>().Single();
        Check(entrance.left && entrance.right && entrance.barrier && entrance.barrier.enabled,"Missing working photo doors");
        foreach(var pivot in new[]{entrance.left,entrance.right})
            Check(pivot.childCount==14 && pivot.Find("Door leaf") && pivot.Find("Handle") && pivot.Find("Inner panel"),"Incomplete door leaf: "+pivot.name+" "+pivot.childCount);
        var edge=camp.transform.Find("Forest apron");
        Check(edge,"Missing camp edge");
        var coast=edge.GetComponent<MeshFilter>().sharedMesh;
        Check(coast.vertices.Where(p=>p.z>90 && p.z<127 && p.x>=229).Count(p=>p.y < .24f)>=36,
            "The forest apron ends above the lake viewed from the pier");
        foreach(var t in parts.Where(t=>t.name is "Camp spruce" or "Ridge"))
            Check(t.GetComponent<CapsuleCollider>() && Physics.CheckSphere(t.position+Vector3.up,.06f,~0,QueryTriggerInteraction.Ignore),"Non-solid trunk "+t.position);
        for(int i=0;i<3;i++)
        {
            var p=new Vector3(148+9*i,2.77f,85+4*i);
            foreach(var dir in new[]{Vector3.forward,Vector3.back,Vector3.left,Vector3.right})
                Check(Physics.RaycastAll(p+dir*4,-dir,1.5f,~0,QueryTriggerInteraction.Ignore).Any(hit=>hit.collider.name=="Closed lodge"),"Lodge wall "+p+" "+dir);
        }
        foreach(int sign in new[]{-1,1}){
            Check(Physics.CheckSphere(new(142,2.4f,91+sign*3.61f),.1f),"Fence gap");
            Check(Physics.CheckSphere(new(140,2.4f,91+sign*2.16f),.1f),"Open gate collision");
        }
        Check(!Physics.SphereCast(new(134,2.65f,91),.37f,Vector3.right,out _,10,~0,QueryTriggerInteraction.Ignore),"Camp entry obstructed");
        Check(entrance.camp==camp && entrance.interior && entrance.outdoorSun &&
              entrance.GetComponent<BoxCollider>().isTrigger && entrance.transform.parent.Find("Photo club · lettering") &&
              !entrance.transform.parent.Find("Crossbar"),"Photo club entrance");
        var labels=camp.GetComponentsInChildren<TextMesh>();
        Check(labels.Length==6,"Missing camp notices");
        foreach(var text in labels)
        {
            var ink=text.GetComponent<Renderer>().sharedMaterial;
            Check(ink && ink.shader.name=="Stilstill/Camp/Ink" && ink.mainTexture==text.font.material.mainTexture,
                "Missing world-space ink or atlas: "+text.name);
        }
        var fixtures=parts.Where(t=>t.name=="industrial_wall_lamp").ToArray();
        Check(fixtures.Length==camp.lamps.Length && fixtures.Length>0,"Unpaired camp lights");
        foreach(var fixture in fixtures)
        {
            // Director stages hide the old station and tower fixtures, but their anchors must still match.
            var centre=fixture.GetComponentInChildren<Renderer>(true).bounds.center;
            Check(camp.lamps.Count(l=>l && Vector3.Distance(l.transform.position,centre-fixture.forward*.266f)<.03f)==1,
                "Light not in front of fixture: "+centre);
        }
    }
    public static void CampPlay()
    {
        Camp();
        SessionState.SetBool("Reborn.Camp",true);
        VeilPlay();
    }
    static IEnumerator CampRun()
    {
        var stack=new Stack<IEnumerator>();
        bool walk=SessionState.GetBool("Reborn.CampWalk",false);
        SessionState.EraseBool("Reborn.CampWalk");
        bool route=SessionState.GetBool("Reborn.Route",false);
        SessionState.EraseBool("Reborn.Route");
        stack.Push(route ? Journey() : walk ? WalkFromSchool() : ExerciseCamp());
        while(stack.Count>0)
        {
            var top=stack.Peek();
            if(!top.MoveNext())stack.Pop();
            else if(top.Current is IEnumerator child)stack.Push(child);
            else yield return null;
        }
    }
    static void CampShot(string id)
    {
        var camera=Camera.main;
        var old=camera.targetTexture;
        var active=RenderTexture.active;
        var rt=RenderTexture.GetTemporary(1440,810,24);
        var pixels=new Texture2D(1440,810,TextureFormat.RGB24,false);
        try
        {
            camera.targetTexture=rt;
            camera.Render();
            RenderTexture.active=rt;
            pixels.ReadPixels(new(0,0,1440,810),0,0);pixels.Apply();
            Directory.CreateDirectory("Logs/Camp");
            File.WriteAllBytes("Logs/Camp/"+id+".png",pixels.EncodeToPNG());
            Debug.Log("CAMP shot "+id);
        }
        finally
        {
            camera.targetTexture=old; RenderTexture.active=active;
            RenderTexture.ReleaseTemporary(rt);Object.Destroy(pixels);
        }
    }
    static IEnumerator ExerciseCamp()
    {
        var save=new GameStateManager{currentScene="Chapter01_Veil",schoolCheckpoint="camp",campTrailSeconds=38};
        foreach(var f in new[]{"IntroSeen","LetterRead","EnteredVillage","EnteredHouse","QUnlocked","EchoCabinetOpened","RadioPowered","NoraStarted","NoraFinished","Chapter1Complete","Chapter2Active","BridgeCrossed","SchoolTrail","SchoolGateOpen","SchoolClarity","CampDestinationKnown","SchoolTokenRecovered","SchoolDrawerOpened","SchoolSwallow","AliceConfirmed","Chapter3Complete","Chapter4Active","SchoolYard","SchoolEntered"})
            save.SetStoryFlag(f);
        save.itemIds.AddRange(new[]{"alice_drawing","school_token","school_register"});
        SaveSystem.Write(save);
        var scene=SceneManager.LoadSceneAsync(Chapter01Builder.ScenePath);
        while(!scene.isDone || Time.timeSinceLevelLoad<.5f)yield return null;
        ChapterOneController c=null;
        CampChapter camp=null;
        GameStateManager s=null;
        Transform player=null;
        SimpleFollowCamera cam=null;
        void Bind()
        {
            c=Object.FindAnyObjectByType<ChapterOneController>();camp=c.camp;s=c.state;
            cam=Camera.main.GetComponent<SimpleFollowCamera>();player=c.mover.transform;
            Time.captureFramerate=30;
        }
        Bind();
        bool Has(string key)=>s.HasStoryFlag(key);
        IEnumerator Wait(float time)
        {
            float end=Time.time+time;
            while(Time.time<end)yield return null;
        }
        IEnumerator Press(Key key)
        {
            Keys(key);yield return Wait(.1f);Keys();yield return Wait(.12f);
        }
        IEnumerator Load(string expected)
        {
            yield return Press(Key.F5);
            Keys(Key.F9);
            float limit=Time.realtimeSinceStartup+20;
            while(c){Check(Time.realtimeSinceStartup<limit,"F9 blocked "+expected);yield return null;}
            Keys();
            while(Time.timeSinceLevelLoad<.58f) yield return null;
            Bind();
            Check(s.campCheckpoint==expected && c.mover.IsGrounded,"Reload "+expected+" got "+s.campCheckpoint+" "+player.position);
            Debug.Log("CAMP F5/F9 "+expected+" "+player.position+" "+s.campRadioScene+" "+s.campRadioStep);
        }
        IEnumerator Place(float x,float z,float yaw=0,float pitch=12)
        {
            var cc=player.GetComponent<CharacterController>();cc.enabled=false;
            player.SetPositionAndRotation(new(x,1.88f,z),Quaternion.Euler(0,yaw,0));cc.enabled=true;
            cam.yaw=yaw;cam.pitch=pitch;c.mover.ResetVelocity();Physics.SyncTransforms();
            Keys();yield return Wait(.49f);
            Check(c.mover.IsGrounded,"Ground "+player.position);
        }
        IEnumerator Use(string id,float seconds,bool echo=false,string shot=null)
        {
            Keys(echo?new[]{Key.Q}:new Key[0]);yield return Wait(.37f);
            Check(c.sensor.CurrentTarget is CampPoint p && p.id==id,"Target "+id+" from "+player.position+" got "+c.sensor.CurrentTarget+" "+s.campRadioScene);
            Keys(echo?new[]{Key.Q,Key.E}:new[]{Key.E});yield return Wait(.15f);
            float deadline=Time.time+4;
            while(c.sensor.IsApproaching && Time.time<deadline)yield return null;
            if(shot!=null){yield return Wait(2.4f);CampShot(shot);seconds-=2.4f;}
            yield return Wait(seconds);
            Keys();yield return Wait(.3f);
            Debug.Log("CAMP interaction "+id+" "+player.position+" "+s.campRadioScene);
        }
        IEnumerator Walk(float x,float z)
        {
            var target=new Vector2(x,z);float limit=Time.time+24;
            while(true)
            {
                var d=target-new Vector2(player.position.x,player.position.z);
                if(d.magnitude<.21f)break;
                Check(Time.time<limit,"Stuck "+player.position+" toward "+target);
                cam.yaw=Mathf.Atan2(d.x,d.y)*Mathf.Rad2Deg;
                Keys(Key.W);yield return null;
            }
            Keys();yield return Wait(.3f);
        }
        Check(Vector3.Distance(player.position,new(134,1.83f,91))<.32f,"Legacy camp "+player.position);
        yield return Walk(143,91);
        Debug.Log("CAMP old checkpoint + boundary PASS");
        yield return Walk(150,91); yield return Walk(162,103);
        yield return Walk(166,117); yield return Walk(181,128);
        yield return Walk(184,130); cam.yaw=54;cam.pitch=7;yield return Wait(.6f);CampShot("01-Trail");
        yield return Walk(203,144); yield return Walk(217,154);
        yield return Walk(221,155); cam.yaw=0;cam.pitch=5;yield return Wait(.6f);CampShot("02-Board");
        yield return Walk(221,156.7f);
        Check(Has("CampEntered") && c.mover.IsGrounded,"Trail to board");
        Debug.Log("CAMP walk from legacy save to noticeboard PASS");
        yield return Use("board",.3f);
        var spoken=camp.GetComponentsInChildren<AudioSource>().FirstOrDefault(src=>src.clip && src.clip.name=="kids");
        Check(spoken,"No list voice");
        float audioUntil=Time.realtimeSinceStartup+2;
        while(spoken.timeSamples==0 && Time.realtimeSinceStartup<audioUntil)yield return null;
        Check(spoken.timeSamples>0,"List voice did not start");
        Debug.Log("CAMP list audio PASS samples="+spoken.timeSamples);
        yield return Wait(28);
        Check(Has("CampBoardRead"),"List");
        yield return Place(190,181.6f);
        var blotterAtRest=camp.blotter.localPosition;
        yield return Use("A",.34f,true);
        Check(camp.blotter.localPosition==blotterAtRest,"Blotter did not reset");
        Check(camp.Count==0,"Early A");
        yield return Press(Key.T);
        Check(c.echoController.inputMode==EchoInputMode.Toggle,"Toggle mode");
        yield return Press(Key.Q);
        yield return Use("A",9,false,"03-Dining");
        yield return Press(Key.Q);yield return Press(Key.T);
        Check(c.echoController.inputMode==EchoInputMode.Hold && !c.echoController.IsEchoActive,"Back to Hold");
        Debug.Log("CAMP A Hold cancellation and Toggle PASS");
        Check(camp.Count==1,"A");
        yield return Place(232.2f,138.65f,180,17);
        yield return Use("C",11,true,"04-Pier");
        Check(camp.Count==2,"C");
        yield return Load("pier");
        Check(camp.Count==2,"Lost evidence");
        yield return Place(233,181,0,15);
        yield return Use("B",12,true,"05-Fire");
        Check(camp.Count==3 && camp.whistle.activeSelf && !Has("MikkelWhistleRecovered"),"B / M drop");
        yield return Load("camp_board");
        yield return Place(233,181,0,21);
        yield return Use("M",.9f);
        Check(c.inventory.HasItem("mikkel_whistle"),"M");
        yield return Place(221,156.7f);
        yield return Use("board",.3f);
        Check(camp.BoardOpen,"Open board");
        yield return Press(Key.Tab);Check(c.IsNotebookOpen,"Board tab");
        yield return Press(Key.Tab);Check(camp.BoardOpen,"Return board");
        IEnumerator Move(int count)
        {
            for(int i=0;i<Mathf.Abs(count);i++)yield return Press(count<0?Key.A:Key.D);
        }
        for(int i=0;i<3;i++)
        {
            if(i!=0)yield return Move(-2);
            yield return Press(Key.E);yield return Move(3);yield return Press(Key.E);
        }
        yield return Move(1);yield return Press(Key.E);
        yield return Move(1);yield return Press(Key.E);yield return Press(Key.E);yield return Move(1);

        yield return Wait(.3f);
        Check(s.campBoardSlots=="ACB" && s.campBoardLinks=="KU","Board input "+s.campBoardSlots+" "+s.campBoardLinks);
        Keys(Key.Q,Key.E);yield return Wait(1);Keys();yield return Wait(13);
        Check(Has("CampSequenceSolved") && !Has("DockUnlocked"),"Memory gate");
        yield return Load("camp_solved");
        yield return Wait(31);
        Check(Has("DockUnlocked") && Has("CampNotAbandonedHeard"),"Q7 unavailable");
        Debug.Log("CAMP Q6 PASS: manual ACB + KU, restored memory");
        yield return Place(233.22f,138.12f,75,8);
        yield return Use("ring",4,true);
        Check(!camp.stops.activeSelf,"No span");
        cam.yaw=90;cam.pitch=10;yield return Wait(.6f);CampShot("06-Span");
        yield return Walk(241.6f,138);
        yield return Press(Key.Tab);Check(c.IsNotebookOpen,"Tab");
        yield return Wait(20);Check(!camp.stops.activeSelf,"Tab expired crossing");
        yield return Press(Key.Tab);
        yield return Wait(1);
        yield return Walk(249.4f,138);
        Check(Has("BoathouseReached") && c.mover.IsGrounded,"Landing "+player.position+" closed="+camp.stops.activeSelf);
        yield return Place(250.7f,138,52,10);CampShot("07-Shed");
        yield return Place(253.5f,141.12f);
        yield return Use("lock",2.3f,true);
        Check(Has("CampLockerOpen"),"Lock");
        yield return Load("boathouse");
        yield return Place(252.79f,141.25f,0,24);
        yield return Use("map",.8f);
        Check(Has("StationRouteOpen") && camp.gate.gameObject.activeSelf,"Early gate");
        yield return Load("boathouse");
        yield return Place(253.48f,141.28f,0,4);
        yield return Use("tape",1);
        Check(s.Solved("Q7_BoathouseTape") && !camp.gate.gameObject.activeSelf,"Tape");
        yield return Wait(9);yield return Load("boathouse");
        Check(s.campTapeStep>0,"Tape step");
        yield return Place(256.5f,142.3f);yield return Walk(256.5f,147);
        yield return Walk(263,171);
        yield return Wait(60);
        Check(s.noraGlitchPending && !Has("NoraNameRestored"),"No pause "+s.campRadioScene);
        yield return Press(Key.Tab);yield return Wait(2);yield return Press(Key.Tab);
        yield return Load("station_road");
        yield return Wait(15);
        Check(s.noraGlitchPending && !Has("Chapter4Complete"),"Auto answer");
        yield return Press(Key.E);yield return Wait(11);
        yield return Walk(267,182);
        Check(Has("Chapter5Ready") && s.loreFlags.Count==0,"0/6");
        yield return Place(254,183,-90,8);CampShot("08-Gate");
        yield return Place(251.62f,183,-90);yield return Use("shortcut",1);
        Check(Has("CampShortcutOpen"),"Shortcut");
        yield return Walk(233,182);
        Check(Has("Chapter5Ready") && !camp.Speaking,"Backtrack");
        yield return Place(267,185.1f);
        yield return Use("copy",.9f);
        Check(c.inventory.HasItem("mail_register_copy") && !Has("QMailRecovered"),"Mail copy");
        var before=s.storyFlags.ToArray();
        foreach(var entry in new[]{("L19",175f,129.88f,0f),("L20",169f,152f,90f),("L21",185.5f,176f,0f),
            ("L22",217.2f,166.2f,0f),("L23",224f,167.1f,0f),("L24",229f,183.17f,0f)})
        {
            yield return Place(entry.Item2,entry.Item3,entry.Item4,16);
            yield return Use(entry.Item1,1.35f,entry.Item1=="L22");
            Check(s.HasLoreFlag("Lore_"+entry.Item1),"Missing "+entry.Item1);
            if(entry.Item1=="L23")yield return Wait(7);
        }
        Check(s.loreFlags.Count==6 && before.SequenceEqual(s.storyFlags),"Lore modified story");
        yield return Load("camp_solved");
        Check(s.loreFlags.Count==6 && c.inventory.HasItem("mail_register_copy"),"Lost items");
        yield return Press(Key.Tab);yield return Wait(1);
        for(int i=0;i<12;i++){yield return Press(Key.D);yield return Wait(.4f);}
        yield return Press(Key.Tab);
        Debug.Log("CAMP lore 6/6 PASS, copy of mail register, notebook");
        yield return Place(250.12f,138.3f,-80);
        yield return Use("back",4,true);
        yield return Walk(234,138);
        Check(c.mover.IsGrounded && player.position.x<235,"Reverse passage");
        yield return Wait(11);
        foreach(var east in new[]{false,true})
        foreach(float x in new[]{238.25f,241.6f,244.95f})
        {
            if(east)yield return Place(250.12f,138.3f,-80);
            else yield return Place(233.22f,138.12f,75);
            yield return Use(east?"back":"ring",4,true);
            yield return Place(x,138,east?-90:90);
            yield return Wait(21);
            bool right=x>241.65f || x>=241.55f && east;
            Check((right?player.position.x>=248.2f:player.position.x<=235) && player.position.y>1.5f && c.mover.IsGrounded && camp.DockIdle,
                "Rescue "+east+" x="+x+" ended "+player.position);
        }
        Debug.Log("CAMP reverse and 6 rescue paths PASS");
        yield return Place(134,91,-90);
        yield return Walk(129,91);
        Check(Has("Chapter5Ready") && !camp.Speaking,"Back to school");
        // Exercise all discovery orders with the real input sensor. Only placement between contacts is accelerated.
        int cases=0;
        foreach(var order in new[]{"ABC","ACB","BAC","BCA","CAB","CBA"})
        for(int pickup=order.IndexOf('B');pickup<3;pickup++)
        {
            s.campSeenOrder="";
            foreach(var fact in new[]{"CampDiningSeen","CampPierSeen","CampFireSeen","MikkelWhistleRecovered","MikkelWhistleExposed"})
                s.storyFlags.Remove(fact);
            c.inventory.RemoveItem(camp.items[0]);
            for(int step=0;step<3;step++)
            {
                char id=order[step];
                if(id=='A')yield return Place(190,181.6f);
                if(id=='B')yield return Place(233,181,0,15);
                if(id=='C')yield return Place(232.2f,138.65f,180,17);
                yield return Use(id.ToString(),id=='A'?9:id=='B'?12:11,true);
                Check(camp.Count==step+1,"Anchor "+order+" "+step);
                if(step==pickup)
                {
                    yield return Place(233,181,0,21);
                    yield return Use("M",.9f);
                }
                Check(Has("MikkelWhistleRecovered")==(step>=pickup),"Pickup order "+order);
            }
            Check(s.campSeenOrder==order && c.inventory.HasItem("mikkel_whistle"),"Missing "+order);
            cases++;
        }
        Check(cases==12,"Missing discovery cases");
        Debug.Log("CAMP discovery PASS all 6 orders, 12 M pickup cases");
        Debug.Log("CAMP PLAY PASS 0/6, Q7, Tab, F9, tape, manual E, gate 9 and return to 6");
    }
}