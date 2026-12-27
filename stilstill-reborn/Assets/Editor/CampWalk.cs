using System.Collections;
using System.IO;
using MistAndEcho.Core;
using MistAndEcho.Narrative;
using MistAndEcho.Player;
using MistAndEcho.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public static partial class RebornChecks
{
    // Run in a separate editor process. The Play runner uses a disposable save slot.
    public static void CampWalk()
    {
        SessionState.SetBool("Reborn.CampWalk",true);
        if(Application.isBatchMode){CampPlay();return;}
        double ready=EditorApplication.timeSinceStartup+4;
        void OnceReady()
        {
            if(EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.timeSinceStartup<ready)return;
            EditorApplication.update-=OnceReady;
            CampPlay();
        }
        EditorApplication.update+=OnceReady;
    }
    static IEnumerator WalkFromSchool()
    {
        var slot=new GameStateManager {currentScene="Chapter01_Veil",schoolCheckpoint="gate"};
        foreach(string flag in new[]{"IntroSeen","LetterRead","EnteredVillage","EnteredHouse","QUnlocked","EchoCabinetOpened",
            "RadioPowered","NoraStarted","NoraFinished","Chapter1Complete","Chapter2Active","QMailRecovered","BridgeCrossed","SchoolGateOpen",
            "CampDestinationKnown","SchoolTokenRecovered","SchoolDrawerOpened","SchoolSwallow","AliceConfirmed","SchoolYard",
            "SchoolEntered","SchoolClass","SchoolSurname","SchoolSignature"})
            slot.SetStoryFlag(flag);
        slot.itemIds.AddRange(new[]{"alice_drawing","school_token","school_register"});
        slot.Solve("Q5_SchoolGate");
        SaveSystem.Write(slot);
        MainMenuSession.SkipMenuOnNextLoad=true;
        while(Time.frameCount<4 || !Application.isPlaying)yield return null;
        yield return null;
        var load=SceneManager.LoadSceneAsync(Chapter01Builder.ScenePath);
        Check(load!=null,"Could not load chapter scene");
        while(!load.isDone || Time.timeSinceLevelLoad<.7f)yield return null;
        var c=Object.FindAnyObjectByType<ChapterOneController>();
        var ch=c.camp;
        var s=c.state;
        var actor=c.mover.transform;
        var cam=Camera.main.GetComponent<SimpleFollowCamera>();
        Time.captureFramerate=Application.isBatchMode?30:15;
        if(!Application.isBatchMode)
        {
            Application.runInBackground=true;
            cam.lockCursorInPlay=false;
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
        }
        bool Has(string f)=>s.HasStoryFlag(f);
        var previous=actor.position;
        float metres=0,largest=0,start=Time.time;
        int frame=Time.frameCount;
        bool sister=false,yes=false;
        string speech="",lastLine="";
        void Trace(string label)=>Debug.Log($"WALK {Time.time-start:F1}s / {metres:F1}m {actor.position} {label}");
        void Observe()
        {
            if(Time.frameCount==frame)return;
            int frames=Time.frameCount-frame;
            float step=Vector3.Distance(previous,actor.position);
            Check(step<.42f+.18f*frames && c.mover.enabled && actor.GetComponent<CharacterController>().enabled,
                $"Discontinuity from {previous} to {actor.position} over {frames} frames");
            largest=Mathf.Max(largest,step/frames);
            metres+=step;previous=actor.position;frame=Time.frameCount;
            if(lastLine!=c.dialogueManager.Text)
            {
                lastLine=c.dialogueManager.Text;
                if(lastLine=="У меня была сестра.")sister=true;
                if(sister && lastLine=="Да.")yes=true;
                if(!string.IsNullOrEmpty(lastLine))Trace("subtitle "+lastLine);
            }
            if(speech!=s.campRadioScene){speech=s.campRadioScene;Trace("voice "+speech);}
        }
        IEnumerator Wait(float duration)
        {
            float until=Time.time+duration;
            while(Time.time<until){Observe();yield return null;}
            Observe();
        }
        IEnumerator Tap(Key k)
        {
            Keys(k);yield return Wait(.10f);Keys();yield return Wait(.13f);
        }
        IEnumerator Walk(params (float x,float z)[] route)
        {
            foreach(var (x,z) in route)
            {
                float best=float.MaxValue,last=Time.time;
                while(true)
                {
                    Observe();
                    var delta=new Vector2(x-actor.position.x,z-actor.position.z);
                    float dist=delta.magnitude;
                    if(dist<.19f)break;
                    if(dist<best-.04f){best=dist;last=Time.time;}
                    Check(Time.time-last<3,$"Blocked at {actor.position}, going to {x},{z}, objective {c.currentObjective}");
                    cam.yaw=Mathf.Atan2(delta.x,delta.y)*Mathf.Rad2Deg;
                    Keys(Key.W);yield return null;
                }
                Keys();yield return Wait(.22f);Trace("walk");
            }
        }
        IEnumerator Face(float yaw,float pitch=12)
        {
            cam.yaw=yaw;cam.pitch=pitch;yield return Wait(.42f);
        }
        IEnumerator Use(string id,float seconds,bool echo=false)
        {
            Keys(echo?new[]{Key.Q}:new Key[0]);yield return Wait(.38f);
            var point=c.sensor.CurrentTarget as CampPoint;
            Check(point && point.id==id,$"Expected {id}, saw {(point?point.id:"none")} at {actor.position} voice={s.campRadioScene}");
            Trace("E "+id);
            Keys(echo?new[]{Key.Q,Key.E}:new[]{Key.E});yield return Wait(.15f);
            float limit=Time.time+4;
            while(c.sensor.IsApproaching && Time.time<limit)yield return Wait(.04f);
            if(id=="ring")
            {
                yield return Wait(1.9f);
                Trace("raising "+c.currentObjective);
                yield return Shot("06a-raising");
                seconds-=1.9f+(Application.isBatchMode?0:.26f);
            }
            yield return Wait(seconds);Keys();yield return Wait(.25f);
        }
        IEnumerator Shot(string name)
        {
            if(Application.isBatchMode)yield break;
            string folder=Path.GetFullPath("Logs/CampWalk");
            Directory.CreateDirectory(folder);
            string file=Path.Combine(folder,name+".png");
            ScreenCapture.CaptureScreenshot(file);
            yield return Wait(.23f);Trace("capture "+name+" "+Screen.width+"x"+Screen.height);
        }
        Check(Vector3.Distance(previous,new(71,4.48f,62.3f))<.32f && !Has("Chapter4Active"),"Bad school start");
        Trace("school gate");yield return Shot("01-school");
        yield return Walk((71,67),(71,72),(75,77),(87,79),(96,87),(107,90),(118,87),(129,91),(134,91));
        Check(sister && yes && Has("SchoolClarity"),"School dialogue interrupted");
        Trace("school dialogue PASS");
        Check(Has("SchoolTrail") && Has("Chapter4Active"),"School handover");
        yield return Walk((150,91),(162,103),(166,117),(181,128));
        yield return Shot("02-trail");Check(!c.dialogueManager.IsDialogueActive,"Stale forest dialogue");
        yield return Walk((203,144),(217,154),(221,155),(221,156.7f));
        yield return Face(0,5);yield return Use("board",.3f);
        yield return Wait(28);Check(Has("CampBoardRead"),"Noticeboard");
        yield return Walk((221,155),(217,155),(216,161),(206,167),(190,178),(190,181.6f));
        yield return Face(0);yield return Use("A",9,true);Check(ch.Count==1,"Dining");
        yield return Walk((190,178),(206,176),(222,177),(233,178),(233,181));
        yield return Face(0,15);yield return Use("B",12,true);Check(ch.Count==2,"Fire");
        yield return Use("M",.9f);Check(Has("MikkelWhistleRecovered"),"Whistle");
        yield return Walk((233,178),(228,175),(228,162),(227,138),(232.2f,138.6f));
        yield return Face(180,17);yield return Use("C",11,true);Check(ch.Count==3,"Pier");
        yield return Walk((227,138),(221,155),(221,156.7f));
        yield return Face(0,5);yield return Use("board",.3f);
        Check(ch.BoardOpen,"Open Q6");yield return Shot("03-board");
        int focus=0;
        IEnumerator Select(int index,int taps=1)
        {
            while(focus!=index)
            {
                int dir=(index-focus+9)%9<=4?1:-1;
                yield return Tap(dir>0?Key.D:Key.A);focus=(focus+dir+9)%9;
            }
            for(int i=0;i<taps;i++)yield return Tap(Key.E);
        }
        IEnumerator Compare()
        {
            yield return Select(8,0);
            Trace("Q6 "+s.campBoardSlots+" "+s.campBoardLinks);
            Keys(Key.Q,Key.E);yield return Wait(1);Keys();yield return Wait(12.4f);
        }
        // Discovery ABC. Deliberately put the correct AC pair one cell too far right.
        yield return Select(1);yield return Select(3);
        yield return Select(0);yield return Select(4);
        yield return Select(2);yield return Select(5);
        yield return Select(6,2);yield return Select(7);yield return Compare();
        Check(s.campTrayPair=="ACK" && s.campAttempts==1,"Wrong pair recovery "+s.campTrayPair);
        yield return Shot("04-retry");
        yield return Select(0);yield return Select(3);
        yield return Select(1);yield return Select(5);
        yield return Select(7,2);yield return Select(8,0);
        Check(s.campBoardSlots=="ACB" && s.campBoardLinks=="KU","Pair reinsert");
        yield return Shot("05-ready");
        yield return Compare();
        Check(Has("CampSequenceSolved") && !Has("DockUnlocked"),"Q6 completion");
        yield return Wait(31);Check(Has("DockUnlocked"),"Memory");
        yield return Walk((221,155),(227,138),(233.22f,138.12f));
        yield return Face(75,8);
        float ring=Time.time;
        yield return Use("ring",3.68f,true);
        Check(!ch.stops.activeSelf,"No crossing");
        yield return Face(90,9);
        Check(!c.dialogueManager.IsDialogueActive,"Stale subtitle over Q7");
        Trace("ready "+c.currentObjective);
        yield return Shot("06-span");
        yield return Walk((249.4f,138));
        Check(Has("BoathouseReached") && c.mover.IsGrounded,"Landing");
        Trace("landed "+c.currentObjective);
        Trace($"Q7 PASS ring through landing {Time.time-ring:F2}s");
        yield return Walk((251,138),(253.5f,141.12f));
        yield return Face(0,10);yield return Use("lock",2.3f,true);
        Check(Has("CampLockerOpen"),"Locker");
        yield return Walk((253.5f,140.8f),(252.79f,141.25f));yield return Face(0,24);
        yield return Use("map",.8f);Check(ch.gate.gameObject.activeSelf,"Gate early");
        yield return Walk((252.8f,140.7f),(253.48f,141.28f));yield return Face(0,4);
        yield return Use("tape",1);Check(!ch.gate.gameObject.activeSelf,"Gate");
        yield return Walk((253.5f,140.7f),(256.5f,141),(256.5f,147),(263,171),(267,182));
        yield return Face(0,6);yield return Shot("07-station");
        for(int i=0;i<60 && !s.noraGlitchPending;i++) yield return Wait(1);
        yield return Wait(1);
        Check(s.noraGlitchPending && !Has("Chapter4Complete"),"Manual name");
        yield return Tap(Key.E);yield return Wait(11);
        Check(Has("Chapter5Ready") && Has("NoraNameRestored"),"No handover to V");
        yield return Walk((267,185));yield return Face(0);yield return Use("copy",.9f);
        Check(c.inventory.HasItem("mail_register_copy"),"Station register");
        Trace($"CAMP WALK PASS school to station, max step {largest:F3}m/frame");
    }
}
