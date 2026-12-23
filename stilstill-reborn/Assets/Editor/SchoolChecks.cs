using System.Collections;
using System.Collections.Generic;
using System.Linq;
using MistAndEcho.Core;
using MistAndEcho.Narrative;
using MistAndEcho.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static MistAndEcho.Narrative.SchoolClue;

public static partial class RebornChecks
{
    public static void School()
    {
        EditorSceneManager.OpenScene(Chapter01Builder.ScenePath);
        var root = GameObject.Find("03_SchoolHill");
        Check(root && !GameObject.Find("East ridge - school silhouette"), "Нет доступного корпуса школы");
        var c = Object.FindAnyObjectByType<ChapterOneController>();
        var s = c.school;
        Check(s && s.chapter == c && s.squeak && s.gateSound && s.pickup && s.radioNoise, "School references");
        Check(c.inventory.catalog.Any(i => i.itemId == "school_token") && c.inventory.catalog.Any(i => i.itemId == "school_register"), "Школьные улики не подключены к инвентарю");
        Check(root.GetComponentsInChildren<MeshFilter>().Count(m => m.name == "Desk") == 14, "Потеряны парты");
        Check(!s.desk.activeSelf && s.desk.GetComponentsInChildren<MeshFilter>(true).Count(m => m.name == "Desk") == 1, "Лишняя парта вне Q");
        Check(root.GetComponentsInChildren<SchoolPoint>().Select(p => p.clue).Distinct().Count() == 13, "Missing point");
        Check(s.reflection.GetComponentsInChildren<Collider>(true).Length == 0, "UnstableEcho solid");
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            Check(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0, t.name);
        Physics.SyncTransforms();
        for (int i = 0; i <= 380; ++i)
        {
            float x = 55 + .1f*i;
            Check(Physics.Linecast(new(x,5.25f,64), new(x,5.25f,66), ~0, QueryTriggerInteraction.Ignore), "North escape at " + x);
        }
        foreach (float x in new[] {55f,93f})
            for (float z=15.1f; z<65; z+=.2f)
            {
                if (x==55 && z is >25.85f and <32.15f) continue;
                Check(Physics.Linecast(new(x-1,5.45f,z),new(x+1,5.45f,z),~0,QueryTriggerInteraction.Ignore), "Side escape " + x + ", " + z);
            }
        var issues = new List<string>();
        int checkedProps = 0;
        var boxes = root.GetComponentsInChildren<BoxCollider>().Where(b => !b.isTrigger).ToArray();
        foreach (var f in root.GetComponentsInChildren<MeshFilter>().Where(f => f.name is "Desk" or "Chair" or "FacultyTable" or "Bench" or "Radiator" or "TrophyCase" or "Roadster" or "Swings"))
        {
            var bounds = f.GetComponent<Renderer>().bounds;
            var foot = new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
            Check(Physics.Raycast(foot+Vector3.up*.08f,Vector3.down,out var h,.115f,~0,QueryTriggerInteraction.Ignore) && Mathf.Abs(h.point.y-foot.y)<.035f,"Unsupported " + f.name + " " + foot);
            foreach (var other in boxes)
            {
                if (other.transform == f.transform || other.name is "School foundation" or "Class oak floor" or "Lino floor") continue;
                if (!bounds.Intersects(other.bounds)) continue;
                if (Physics.ComputePenetration(f.GetComponent<BoxCollider>(),f.transform.position,f.transform.rotation,other,other.transform.position,other.transform.rotation,out _,out float d))
                    if (d >= .004f) issues.Add($"Overlap {f.name} {foot} with {other.name} {other.bounds.center}, depth {d}");
            }
            checkedProps++;
        }
        Check(issues.Count==0,string.Join("; ",issues));
        Debug.Log($"SCHOOL SCENE PASS: {checkedProps} grounded, enclosed court, 14+1 desks");
    }

    public static void SchoolPlay()
    {
        School();
        SessionState.SetBool("Reborn.School", true);
        VeilPlay();
    }

    // RebornPlayChecks drives one MoveNext per frame, so flatten nested walks explicitly.
    static IEnumerator SchoolRun()
    {
        var stack = new Stack<IEnumerator>();
        stack.Push(ExerciseSchool());
        while (stack.Count > 0)
        {
            var current = stack.Peek();
            if (!current.MoveNext()) stack.Pop();
            else if (current.Current is IEnumerator child) stack.Push(child);
            else yield return null;
        }
    }

    static IEnumerator ExerciseSchool()
    {
        var saved = new GameStateManager { currentScene = "Chapter01_Veil" };
        foreach (var flag in new[]{"IntroSeen","LetterRead","EnteredVillage","EnteredHouse","QUnlocked","EchoCabinetOpened","RadioPowered","NoraStarted","NoraFinished","Chapter1Complete","Chapter2Active"}) saved.SetStoryFlag(flag);
        saved.itemIds.Add("alice_drawing");
        SaveSystem.Write(saved);
        var scene = SceneManager.LoadSceneAsync(0);
        while (!scene.isDone || Time.timeSinceLevelLoad < .42f) yield return null;
        ChapterOneController c = null;
        Transform player = null;
        SimpleFollowCamera cam = null;
        void Bind()
        {
            c = Object.FindAnyObjectByType<ChapterOneController>();
            player = c.mover.transform;
            cam = Camera.main.GetComponent<SimpleFollowCamera>();
        }
        Bind();
        bool Has(string key) => c.state.HasStoryFlag(key);
        void Place(float x, float y, float z, float yaw)
        {
            var cc = player.GetComponent<CharacterController>();
            cc.enabled = false;
            player.SetPositionAndRotation(new(x,y,z),Quaternion.Euler(0,yaw,0));
            cc.enabled = true;
            cam.yaw = yaw;
            c.mover.ResetVelocity();
            Physics.SyncTransforms();
        }
        IEnumerator Wait(float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end) yield return null;
        }
        IEnumerator Reload(string where)
        {
            Keys(Key.F9);
            while (c) yield return null;
            Keys();
            while (Time.timeSinceLevelLoad < .52f) yield return null;
            Bind();
            Check(c.state.schoolCheckpoint == where && c.mover.IsGrounded, "Bad reload " + c.state.schoolCheckpoint + " " + player.position);
            Check(Vector3.Distance(player.position, SchoolChapter.Restore(where).point) < .3f, "Spawn " + player.position);
            Debug.Log("SCHOOL reload PASS: " + where + " " + player.position);
        }
        float metres = 0;
        IEnumerator Walk(params Vector2[] path)
        {
            foreach (var point in path)
            {
                Vector2 Target() => point-new Vector2(player.position.x,player.position.z);
                float end = Time.time + Target().magnitude + 3;
                while (Target().magnitude > .19f)
                {
                    var d = Target();
                    Check(Time.time < end,"Blocked " + player.position + " toward " + point);
                    cam.yaw = Mathf.Atan2(d.x,d.y)*Mathf.Rad2Deg;
                    Keys(Key.W,Key.LeftShift);
                    var old = player.position;
                    yield return null;
                    metres += Vector3.Distance(old,player.position);
                }
            }
            Keys();
            yield return Wait(.34f);
            Check(c.mover.IsGrounded,"Not grounded at " + player.position);
        }
        IEnumerator Use(SchoolClue id,float yaw,bool q = true)
        {
            cam.yaw = yaw;
            player.rotation = Quaternion.Euler(0,yaw,0);
            Keys(q ? new[]{Key.Q} : new Key[0]);
            yield return Wait(.37f);
            Check(c.sensor.CurrentTarget is SchoolPoint point && point.clue == id, $"Cannot target {id} from {player.position}, got {c.sensor.CurrentTarget}");
            Keys(q ? new[]{Key.Q,Key.E} : new[]{Key.E});
            yield return Wait(.09f);
            Check(c.sensor.IsApproaching,"No E input: " + id);
            Keys(q ? new[]{Key.Q} : new Key[0]);
            while(c.sensor.IsApproaching) yield return null;
            Keys();
            yield return Wait(.25f);
            Debug.Log("SCHOOL E " + id + " " + player.position);
        }
        Place(25.8f,.16f,29,90);
        yield return Wait(.4f);
        Keys(Key.Q); yield return Wait(.17f); Keys(); yield return Wait(5.83f);
        yield return Walk(new Vector2(34.15f,29),new(42,29),new(57,29),new(61,30),new(67,31.9f),new(71,35),new(71,42),new(71,55),new(71,61),new(72.08f,63.4f));
        Check(Has("SchoolEntered") && Has("BridgeCrossed"),"Arrival");
        yield return Use(Bolt,0);
        Check(!Has("SchoolGateOpen"),"Early Q5");
        yield return Walk(new Vector2(71,61),new(71,50.2f),new(77.18f,50.2f),new(77.18f,51.58f));
        yield return Use(SchoolClue.Register,0);
        Check(!Has("AliceConfirmed"),"Early journal");
        yield return Walk(new Vector2(77.18f,50.2f),new(71,50.2f),new(71,41.55f),new(62,41.5f),new(61.91f,42.38f));
        yield return Use(Drawing,0);
        Check(Has("SchoolSignature"),"Drawing");
        yield return Walk(new Vector2(62,41.6f),new(66.3f,41.6f),new(66.3f,44.82f),new(64.16f,44.82f),new(64.16f,49.75f));
        Keys(Key.Q); yield return Wait(.31f); Check(c.school.desk.activeSelf,"No seat");
        Keys(Key.Q,Key.E); yield return Wait(.13f); Keys(); yield return Wait(.6f);
        Check(!Has("SchoolTokenRecovered") && !c.school.desk.activeSelf,"Early release gave token");
        yield return Use(Desk,-90);
        Check(Has("SchoolTokenRecovered") && c.inventory.HasItem("school_token"),"Drawer");
        yield return Use(Desk,-90);
        Check(Has("SchoolSurname"),"Name");
        yield return Walk(new Vector2(64.15f,49.75f),new(64.15f,54.89f),new(62.49f,55.25f));
        yield return Use(Board,0);
        Check(Has("SchoolClass"),"Number");
        yield return Walk(new Vector2(62.49f,54.77f),new(71,54.71f),new(71,50.23f),new(77.18f,50.23f),new(77.18f,51.58f));
        yield return Use(SchoolClue.Register,0);
        Check(Has("AliceConfirmed") && c.inventory.HasItem("school_register"),"Q4");
        yield return Reload("staff");
        Check(c.inventory.HasItem("school_register") && c.inventory.HasItem("school_token"),"Lost evidence");
        float start = Time.unscaledTime;
        var radioLines = new HashSet<string>();
        while (!Has("CampDestinationKnown") && Time.unscaledTime - start < 25)
        {
            if (!string.IsNullOrEmpty(c.dialogueManager.Text)) radioLines.Add(c.dialogueManager.Text);
            yield return null;
        }
        Check(Has("CampDestinationKnown") && radioLines.Count == 4,"Radio did not resume");
        yield return Walk(new Vector2(77.18f,50.18f),new(71,50.2f),new(71,60.46f),new(66.83f,60.46f),new(66.83f,58.74f));
        yield return Use(Notice,180);
        Check(Has("SchoolSwallow"),"Notice");
        yield return Walk(new Vector2(66.83f,61),new(72.09f,63.4f));
        yield return Use(Bolt,0);
        Check(Has("SchoolGateOpen") && c.state.loreFlags.Count == 0,"Q5 required extras");
        yield return Wait(1.6f);
        Check(!Physics.Linecast(new(71,5.25f,64), new(71,5.25f,66), ~0, QueryTriggerInteraction.Ignore), "Gate open only after reload");
        yield return Reload("trail");
        Check(Has("SchoolGateOpen") && !c.school.bolt.activeSelf && c.inventory.HasItem("school_register") && c.inventory.HasItem("school_token"),"Gate reset");
        yield return Walk(new Vector2(71,67),new(71,72),new(75,77),new(87,79),new(96,87),new(107,90),new(118,87),new(129,91),new(134,91));
        Check(Has("Chapter4Active") && Has("SchoolTrail") && Has("Chapter3Complete"), "No transition");
        start = Time.unscaledTime;
        while (!Has("SchoolClarity") && Time.unscaledTime-start < 14) yield return null;
        Check(Has("SchoolClarity"),"Sister line missing");
        yield return Reload("camp");
        yield return Walk(new Vector2(129,91),new(118,87),new(107,90),new(96,87),new(87,79),new(75,77),new(71,72),new(71,62),new(71,42),new(76,42),new(76,44.8f),new(81.25f,44.8f),new(81.25f,50.22f),new(71,50.22f),new(71,36));
        yield return Walk(new Vector2(81,33),new(81,24),new(74,22),new(66,22),new(56.56f,26),new(56.56f,29),new(45,29),new(34.1f,29));
        cam.yaw=-90;Keys(Key.Q);yield return Wait(.23f);Keys();yield return Wait(5.83f);
        yield return Walk(new Vector2(25.6f,29),new(19,29),new(13,30),new(6,33));
        Debug.Log("SCHOOL continuous PASS " + metres + " m, no optional lore, both ways");
        c.SaveCheckpoint();
        yield return Reload("square");
        Check(Has("SchoolGateOpen") && c.inventory.HasItem("school_register"),"Lost school after backtracking");
        foreach (var (clue,x,z,yaw,inside) in new[]{(Mitten,61f,22.58f,0,false),(Team,79,18.93f,180,false),(Bike,70,19.65f,180,false),(Pencil,75.31f,41.4f,180,true),(Duty,78.122f,51.64f,0,true),(Reflection,83.17f,41.46f,207,true)})
        {
            Place(x,inside?4.76f:4.54f,z,yaw);
            yield return Wait(.32f);
            var count=c.state.storyFlags.Count;
            yield return Use(clue,yaw,clue==Reflection);
            Check(c.state.storyFlags.Count==count && c.state.HasLoreFlag("Lore_L"+(13+(int)clue-(int)Mitten)),"Lore changed story or missing " + clue);
        }
        yield return Reload("hall");
        Check(c.state.loreFlags.Count==6 && new NotebookContent(c.state,c.inventory).Pages().Contains(NotebookSpread.SchoolNotes),"Lore save");
        Debug.Log("SCHOOL L13-18 and saves PASS");
        // Replay the real interaction sensor against an empty chapter checkpoint for each order.
        foreach (var order in new[]{"DBC","DCB","BDC","BCD","CDB","CBD"})
        {
            saved.SetStoryFlag("BridgeCrossed");
            saved.SetStoryFlag("SchoolYard");
            saved.SetStoryFlag("SchoolEntered");
            saved.schoolCheckpoint = "hall";
            SaveSystem.Write(saved);
            yield return Reload("hall");
            foreach (var code in order)
            {
                if (code == 'D')
                {
                    Place(64.16f,4.76f,49.75f,-90);
                    yield return Use(Desk,-90);
                    yield return Use(Desk,-90);
                }
                else if (code == 'B')
                {
                    Place(62.49f,4.76f,55.25f,0);
                    yield return Use(Board,0);
                }
                else
                {
                    Place(61.91f,4.76f,42.38f,0);
                    yield return Use(Drawing,0);
                }
                Place(77.18f,4.76f,51.58f,0);
                yield return Wait(.34f);
                Check(!c.echoController.IsEchoActive && c.sensor.CurrentTarget is SchoolPoint sheet && sheet.clue==Duty,
                      "Only the duty sheet should be available without Q: " + c.sensor.CurrentTarget);
                yield return Use(SchoolClue.Register,0);
                Check(Has("AliceConfirmed") == (code == order[2]), "Anchor order " + order + " at " + code);
            }
            Check(c.inventory.HasItem("school_register") && c.inventory.HasItem("school_token"), "Incomplete Q4");
            Debug.Log("SCHOOL order PASS " + order);
        }
    }
}
