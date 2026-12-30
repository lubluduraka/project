using System.Linq;
using MistAndEcho.Evidence;
using MistAndEcho.Interaction;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using MistAndEcho.Narrative;
using MistAndEcho.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class RebornChecks
{
    static readonly Vector2[] CourtLoop = new Vector2[]{new(-5.4f,31),new(-4,28.25f),new(.86f,28.25f),new(.86f,24.8f),new(-1.3f,18),
            new(.4f,14.4f),new(4.1f,15.2f),new(5.5f,16),new(9.3f,16),new(9.4f,24),new(10.3f,26.6f),new(11.9f,27.15f),
            new(12.4f,27),new(12.4f,33),new(1,33),new(-3.5f,31),new(-5.4f,31)};

    public static void VeilPlay()
    {
        Veil();
        // В Awake глава читает сохранение. Сначала запускаем пустую сцену и назначаем тестовый слот.
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SessionState.SetBool("Reborn.Veil", true);
        SessionState.SetBool(Flag, true);
        Enter();
    }

    static System.Collections.IEnumerator ExerciseVillage()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(Chapter01Builder.ScenePath);
        while (!scene.isDone || Time.timeSinceLevelLoad < .35f) yield return null;
        var c = Object.FindAnyObjectByType<ChapterOneController>();
        var camera = Camera.main.GetComponent<SimpleFollowCamera>();
        var player = c.mover.transform;
        var cc = player.GetComponent<CharacterController>();
        void Place(float x, float z, float yaw=0)
        {
            cc.enabled = false;
            player.SetPositionAndRotation(new(x,z>44?.2f:.11f,z),Quaternion.Euler(0,yaw,0));
            cc.enabled = true;
            camera.yaw = yaw;
            c.mover.ResetVelocity();
            Physics.SyncTransforms();
        }
        Check(c.mover.IsGrounded, "Герой не на земле: " + player.position);
        Check(!c.echoController.qUnlocked, "Q уже открыта при старте: " + string.Join(", ", c.state.storyFlags));
        Check(!MistAndEcho.Core.SaveSystem.HasSave("Chapter01_Veil"), "Expected a fresh test slot");
        float departure = Time.time + 14;
        while(Time.time < departure && c.departingBus.gameObject.activeSelf) yield return null;
        Check(!c.departingBus.gameObject.activeSelf, "The bus treats an idle player at spawn as a roadblock");
        Keys(Key.F9);
        float loadDeadline = Time.realtimeSinceStartup + .6f;
        while (Time.realtimeSinceStartup < loadDeadline) yield return null;
        Keys();
        Check(c, "F9 without a readable checkpoint restarted the chapter");
        Place(-1.68f,GameObject.Find("01_BusStop").transform.position.z+1.7f,-90);
        float until = Time.time+.35f;
        while(Time.time<until) yield return null;
        void CheckView(Transform item)
        {
            var lens = Camera.main;
            var mark = lens.WorldToViewportPoint(item.position);
            var body = lens.WorldToViewportPoint(player.position + Vector3.up * .86f);
            Check(mark.z > 0 && mark.y is > .13f and < .88f && mark.x is > .1f and < .9f && Mathf.Abs(body.x - mark.x) > .085f,
                $"{item.name} hidden behind Daniel: {mark} vs {body}");
        }
        CheckView(c.envelope.transform);
        Check(c.sensor.TryInteract(), "Конверт недоступен");
        while(c.sensor.IsApproaching) yield return null;
        Check(c.IsNoteOpen && c.state.HasStoryFlag("LetterRead"), "Письмо не открылось: " + player.position);
        Check(!c.envelope.gameObject.activeSelf && c.Find<ReturnStage>().letter.All(p => p && !p.activeSelf), "Envelope stayed on bench");
        Keys(UnityEngine.InputSystem.Key.Escape);
        while(c.IsNoteOpen) yield return null;
        Keys();
        yield return null;
        Keys(Key.S);
        until=Time.time+2.5f;
        while(Time.time<until && player.position.x<0) yield return null;
        Keys();
        Debug.Log("STOP EXIT " + player.position);
        Check(player.position.x>=0, "Не выйти на дорогу после письма: " + player.position);
        // Настоящий контроллер с камерой: коллизии на поворотах не видны из одних лучей.
        Place(CourtLoop[0].x,CourtLoop[0].y);
        Keys(Key.W);
        foreach(var point in CourtLoop.Skip(1))
        {
            until=Time.time+10;
            while(true)
            {
                var delta=point-new Vector2(player.position.x,player.position.z);
                if(delta.magnitude<.21f) break;
                Check(Time.time<until,"Застревание во дворе: "+player.position+" → "+point);
                camera.yaw=Mathf.Atan2(delta.x,delta.y)*Mathf.Rad2Deg;
                yield return null;
            }
        }
        Keys();
        Debug.Log("COURTS PLAY PASS");
        Place(23,29,90);
        yield return null;
        Keys(Key.W);
        until=Time.time+3.4f;
        while(Time.time<until) yield return null;
        Keys();
        Check(player.position.x>26 && player.position.x<27.2f && player.position.y>-.25f,
            "Не дойти до обрыва или можно пройти по воде: "+player.position);
        Debug.Log("BRIDGE PLAY PASS "+player.position);
        Place(2,10);
        until=Time.time+.22f;
        while(Time.time<until) yield return null;
        Check(c.state.HasStoryFlag("EnteredVillage"), "Вход в посёлок");
        Place(6,45.4f);
        until=Time.time+.23f;
        while(Time.time<until) yield return null;
        Check(c.state.HasStoryFlag("EnteredHouse"), "Вход в дом");
        Place(4.5f,51.83f);
        until=Time.time+.23f;
        while(Time.time<until) yield return null;
        Check(c.echoController.qUnlocked && !c.echoCabinet.CanInteract(), "Тумба до Q");
        Keys(UnityEngine.InputSystem.Key.Q);
        until=Time.time+.35f;
        while(Time.time<until) yield return null;
        CheckView(c.echoCabinet.transform);
        until = Time.time + 2.2f;
        while(Time.time<until) yield return null;
        var swallow = GameObject.Find("FoldedSwallow");
        Check(swallow && swallow.GetComponent<MemoryForm>().Shown > .9f && c.state.HasStoryFlag("PaperSwallow") &&
              !c.state.HasStoryFlag("AliceNameKnown"), "First Echo must reach the chest without revealing her name");
        Check(ReferenceEquals(c.sensor.CurrentTarget, c.echoCabinet) && c.sensor.TryInteract(), "Нет ручки при Q");
        Keys();
        while(c.sensor.IsApproaching) yield return null;
        Check(!c.echoCabinet.isOpened && !c.echoCabinet.batteryPickup.activeSelf, "Early release opened drawer");
        Keys(Key.Q);
        until = Time.time + .32f;
        while(Time.time<until) yield return null;
        Vector3 landing = c.echoCabinet.drawingPickup.transform.position;
        Check(c.sensor.TryInteract(), "Cannot retry Q");
        while(c.sensor.IsApproaching) yield return null;
        Check(c.echoCabinet.isOpened, "Не открыть тумбу");
        Keys();
        Place(4.75f,51.78f);
        until=Time.time+.48f;
        while(Time.time<until) yield return null;
        Check(Vector3.Distance(c.echoCabinet.drawingPickup.transform.position, landing) < .005f,
            "Letting go of Q stranded the drawing in mid-air");
        Check(!c.echoController.IsEchoActive && c.echoCabinet.batteryPickup.activeSelf && c.sensor.TryInteract(), "Батарейка после Q");
        while(c.sensor.IsApproaching) yield return null;
        Check(c.inventory.HasItem(c.batteryItem), "Подбор батарейки");
        Place(8.65f,51.25f,-90);
        until=Time.time+.3f;
        while(Time.time<until) yield return null;
        Check(c.sensor.CurrentTarget is HomeObservation coat && coat.name=="WinterCoat" && c.sensor.TryInteract(), "Куртка недоступна со стороны комнаты");
        while(c.sensor.IsApproaching) yield return null;
        Check(c.state.HasStoryFlag("CoatSeen"), "Осмотр куртки не сработал");
        Place(7.5f,46.9f,90);
        until=Time.time+.28f;
        while(Time.time<until) yield return null;
        Check(ReferenceEquals(c.sensor.CurrentTarget, c.radio) && c.sensor.TryInteract(), "Нет доступа к рации");
        while(c.sensor.IsApproaching) yield return null;
        Check(!c.radio.isPowered, "Radio skipped the drawing");
        Check(!c.state.HasStoryFlag("AliceNameKnown"), "Name before picking up paper");
        Keys(Key.F9);
        while(c) yield return null;
        Keys();
        while(Time.timeSinceLevelLoad < .4f) yield return null;
        c = Object.FindAnyObjectByType<ChapterOneController>();
        camera = Camera.main.GetComponent<SimpleFollowCamera>();
        player = c.mover.transform;
        cc = player.GetComponent<CharacterController>();
        Check(player.position.z > 50 && c.inventory.HasItem("battery") && !c.echoCabinet.batteryPickup.activeSelf && c.echoCabinet.drawingPickup.activeSelf, "Battery checkpoint");
        Place(4.15f,51.78f);
        until=Time.time+.35f;
        while(Time.time<until) yield return null;
        Check(c.sensor.CurrentTarget is EvidencePickupInteractable && c.sensor.TryInteract(), "Drawing not reachable");
        while(c.sensor.IsApproaching) yield return null;
        Check(c.inventory.HasItem("alice_drawing") && c.state.HasStoryFlag("AliceNameKnown"), "Name not learned");
        Place(7.5f,46.9f,90);
        until=Time.time+.28f;
        while(Time.time<until) yield return null;
        Check(ReferenceEquals(c.sensor.CurrentTarget,c.radio) && c.sensor.TryInteract(), "Radio after drawing");
        while(c.sensor.IsApproaching) yield return null;
        Check(c.radio.isPowered && !c.inventory.HasItem("battery") && c.state.collectedIds.Contains("battery"), "Battery not installed");
        // Reload the call before leaving the room, not just after crossing the square trigger.
        Keys(Key.F9);
        while(c) yield return null;
        Keys();
        while(Time.timeSinceLevelLoad < .4f) yield return null;
        c = Object.FindAnyObjectByType<ChapterOneController>();
        camera = Camera.main.GetComponent<SimpleFollowCamera>();
        player = c.mover.transform;
        cc = player.GetComponent<CharacterController>();
        Check(c.radio.isPowered && c.mover.IsGrounded && Vector2.Distance(new(player.position.x,player.position.z),new(7.5f,46.9f))<.12f && player.forward.x>.95f,
            "Загрузка должна вернуть героя перед рацией: " + player.position);
        Debug.Log("RADIO CHECKPOINT PASS " + player.position);
        Place(6,38.5f,180);
        until=Time.time+.25f;
        while(Time.time<until) yield return null;
        Check(!c.state.HasStoryFlag("Chapter1Complete"), "Глава завершилась до конца разговора");
        Keys(Key.Tab);
        until=Time.time+.2f;
        while(Time.time<until) yield return null;
        Check(!c.IsNotebookOpen, "Блокнот перекрыл разговор");
        Keys(Key.F5);
        until=Time.time+.2f;
        while(Time.time<until) yield return null;
        Keys(Key.F9);
        while(c) yield return null;
        Keys();
        while (Time.timeSinceLevelLoad < .4f) yield return null;
        c = Object.FindAnyObjectByType<ChapterOneController>();
        camera = Camera.main.GetComponent<SimpleFollowCamera>();
        player = c.mover.transform;
        cc = player.GetComponent<CharacterController>();
        Check(c.radio.isPowered && c.state.HasStoryFlag("NoraStarted") && !c.state.HasStoryFlag("NoraFinished"), "Не восстановлен звонок");
        Check(!c.echoCabinet.drawingPickup.activeSelf && c.inventory.HasItem("alice_drawing"), "Lost paper after call restart");
        while(Time.timeSinceLevelLoad < 2.85f) yield return null;
        Check(c.dialogueManager.Text.Contains("помех"), "Static shorter than 3 s");
        while(Time.timeSinceLevelLoad < 3.35f) yield return null;
        Check(c.dialogueManager.Text.Contains("приехал"), "No Nora after static");
        var routeLines=new System.Collections.Generic.HashSet<string>();
        while(!c.state.HasStoryFlag("NoraFinished"))
        {
            if(c.school && c.school.VoiceSource.clip) routeLines.Add(c.school.VoiceSource.clip.name);
            yield return null;
        }
        if (c.school)
        {
            Check(routeLines.SetEquals(new[]{"NoraArrival","NoraIntro"}),"School route voice mismatch");
            Debug.Log("SCHOOL AUDIO house directions PASS"); // the hill and the registers belong to the post office now
        }
        Check(c.state.HasStoryFlag("Chapter1Complete"), "Потерян ранний выход на площадь");
        while(c.IsTitleCardActive) yield return null;
        Check(c.state.HasStoryFlag("Chapter2Active") && c.state.loreFlags.Count == 0, "Chapter II without lore");
        Place(6,45.4f);
        until=Time.time+.25f;
        while(Time.time<until) yield return null;
        Place(6,38.5f,180);
        until=Time.time+.25f;
        while(Time.time<until) yield return null;
        Check(!c.IsTitleCardActive, "Repeated title");
        Debug.Log("G01 STORY PASS");
        // Сначала проходим без лора, затем возвращаемся за каждой записью.
        var visits = new (string id, float x, float z, float yaw)[] {
            ("L01", -8.78f,18.2f,-90), ("L02", -13,20.1f,-90),
            ("L03", 4.33f,47.1f,-90), ("L04", 3.35f,46.08f,180),
            ("L05", 16.68f,47.28f,0), ("L06", 1.65f,48.72f,-140)
        };
        foreach(var v in visits)
        {
            Place(v.x,v.z,v.yaw);
            if(v.id=="L02") Keys(UnityEngine.InputSystem.Key.Q);
            else Keys();
            until=Time.time+.31f;
            while(Time.time<until) yield return null;
            Check(c.sensor.CurrentTarget is LoreInspectable item && item.loreId==v.id && c.sensor.TryInteract(), "Недоступна находка " + v.id);
            while(c.sensor.IsApproaching) yield return null;
            Check(c.state.HasLoreFlag("Lore_"+v.id), "Нет записи " + v.id + " с позиции " + player.position);
            Debug.Log("VEIL LORE PASS " + v.id);
        }
        Check(!c.loreItems.Single(x=>x.loreId=="L06").gameObject.activeSelf, "Список остался в мире");
        Place(16.68f,45.4f);
        var swing = Object.FindObjectsByType<EchoTrace>().Single(t=>t.id=="home_swing");
        var seat = c.loreItems.Single(x=>x.loreId=="L05").transform;
        Keys(Key.Q);
        until=Time.time+2.6f;
        while(Time.time<until)
        {
            if (swing.forms[0].Shown > .4f)
                Check(Quaternion.Angle(seat.parent.rotation, swing.moving.rotation) < .05f, "Swing slipped away from the child");
            yield return null;
        }
        Check(swing.forms[0].Shown > 1 && GameObject.Find("LostSeat").GetComponent<Renderer>().enabled, "Garden memory incomplete");
        var rain = GameObject.Find("AutumnDrizzle").GetComponent<ParticleSystem>();
        Check(rain.main.simulationSpeed < .16f && rain.emission.rateOverTime.constant < 130, "Rain did not pause in the Echo");
        Check(GameObject.Find("Wind").GetComponent<AudioSource>().volume < .025f, "Rain still audible in Q");
        Keys();
        until=Time.time+1.5f;
        while(Time.time<until) yield return null;
        Check(!GameObject.Find("LostSeat").GetComponent<Renderer>().enabled, "Second seat never faded");
        Check(rain.main.simulationSpeed > .94f && rain.emission.rateOverTime.constant > 850, "Rain did not resume");
        Place(3.35f,46.08f,180);
        Keys(Key.Q);
        until = Time.time + .36f;
        while(Time.time<until) yield return null;
        Check(c.sensor.TryInteract(), "Photo unreachable in echo");
        while(c.sensor.IsApproaching) yield return null;
        Check(c.dialogueManager.Text.Contains("контур") && c.state.loreFlags.Count == 6, "No second figure");
        Keys(Key.F5);
        until=Time.time+.2f;
        while(Time.time<until) yield return null;
        Keys(Key.F9);
        while(c) yield return null;
        Keys();
        while(Time.timeSinceLevelLoad < .4f) yield return null;
        c = Object.FindAnyObjectByType<ChapterOneController>();
        Check(!c.echoCabinet.drawingPickup.activeSelf && !c.loreItems.Single(x=>x.loreId=="L06").gameObject.activeSelf, "Загрузка вернула вклейки в мир");
        Check(c.inventory.HasItem("alice_drawing") && c.state.loreFlags.Count == 6, "Не восстановлены находки");
        var failures = new System.Collections.Generic.List<string>();
        Keys(Key.Q);
        until=Time.time+.35f;
        while(Time.time<until) yield return null;
        Check(c.echoController.IsEchoActive, "Мировой Q не включился");
        if (c.echoCabinet.drawingPickup.activeSelf || c.echoCabinet.batteryPickup.activeSelf) failures.Add("respawn after Q");
        Keys();
        var mugs = c.loreItems.Single(x=>x.loreId=="L03");
        mugs.Interact(null);
        if(c.dialogueManager.Text != mugs.body || c.state.loreFlags.Count != 6) failures.Add("lost reinspection");
        c.dialogueManager.ShowTransientSubtitle("Reading test", duration:.65f);
        Keys(Key.Tab);
        while(!c.IsNotebookOpen) yield return null;
        Check(c.mover.IsInputPaused && c.sensor.IsPausedByOverlay, "Мир не заблокирован");
        var book = (NotebookReader)typeof(ChapterOneController).GetField("reader",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(c);
        foreach (var (key, expected) in new[] {
            (Key.Digit2, NotebookSpread.Arrival), (Key.D, NotebookSpread.Marks),
            (Key.LeftArrow, NotebookSpread.Marks), (Key.A, NotebookSpread.Arrival),
            (Key.RightArrow, NotebookSpread.Arrival),
            (Key.Enter, NotebookSpread.Arrival), (Key.D, NotebookSpread.Marks),
            (Key.D, NotebookSpread.Home), (Key.D, NotebookSpread.Kitchen), (Key.D, NotebookSpread.Garden) })
        {
            Keys(key);
            until = Time.time + .1f;
            while (Time.time < until) yield return null;
            Check(book.Current == expected && book.ZoomSide == 0, "Unexpected page after " + key);
            Keys();
            yield return null;
        }
        var mouse = InputSystem.AddDevice<Mouse>();
        try
        {
            foreach (var x in new[] { .45f, .5f, .55f })
            {
                var click = new MouseState { position = new Vector2(Screen.width * x, Screen.height * .5f) };
                InputSystem.QueueStateEvent(mouse, click.WithButton(MouseButton.Left));
                until = Time.time + .1f;
                while (Time.time < until) yield return null;
                Check(book.Current == NotebookSpread.Garden && book.ZoomSide == 0, "ЛКМ не должен включать приближение");
                InputSystem.QueueStateEvent(mouse, click.WithButton(MouseButton.Left, false));
                until = Time.time + .05f;
                while (Time.time < until) yield return null;
            }
        }
        finally { InputSystem.RemoveDevice(mouse); }
        Check(c.IsNotebookOpen && book.ZoomSide == 0, "Блокнот должен оставаться на полном развороте");
        until = Time.unscaledTime + .8f;
        while(Time.unscaledTime < until) yield return null;
        Keys(Key.Q);
        until=Time.time+.45f;
        while(Time.time<until) yield return null;
        Check(!c.echoController.IsEchoActive, "Q с бумаги попал в мир");
        var before = c.mover.transform.position;
        Keys(Key.Q,Key.D,Key.I);
        while(c.IsNotebookOpen) yield return null;
        Keys(Key.Q,Key.D);
        until=Time.time+.2f;
        while(Time.time<until) yield return null;
        Check(!c.echoController.IsEchoActive && !c.mover.IsInputPaused && !c.sensor.IsPausedByOverlay, "Залип Q или блокировка");
        if (!c.dialogueManager.IsDialogueActive || c.dialogueManager.Text != "Reading test") failures.Add("lost subtitle");
        if (Vector3.ProjectOnPlane(c.mover.transform.position-before,Vector3.up).magnitude > .01f) failures.Add("held D moved the player after closing the book");
        Keys(Key.W, Key.D);
        until = Time.time + .2f;
        while (Time.time < until) yield return null;
        Check(c.mover.CurrentHorizontalSpeed > .1f, "Удержание D после блокнота заблокировало W");
        Keys();
        until = Time.time + .4f;
        while (Time.time < until) yield return null;
        Keys(Key.D);
        until = Time.time + .2f;
        while (Time.time < until) yield return null;
        Check(c.mover.CurrentHorizontalSpeed > .1f, "Повторное нажатие D не двигает героя");
        Keys();
        Check(failures.Count == 0, string.Join(", ",failures));
        camera = Camera.main.GetComponent<SimpleFollowCamera>();
        player = c.mover.transform;
        cc = player.GetComponent<CharacterController>();
        Place(25.8f,29,90);
        // The road to the school is named at the post office. Until then the creek stays a creek.
        Keys(Key.Q);
        until=Time.time+.6f; while(Time.time<until) yield return null;
        Keys();
        Check(!GameObject.Find("EchoSpan"),"Мост поднялся до почты");
        until=Time.time+.6f; while(Time.time<until) yield return null;
        c.state.SetStoryFlag("QMailRecovered");
        Keys(Key.Q);
        until=Time.time+.12f; while(Time.time<until) yield return null;
        Keys();
        var span=GameObject.Find("EchoSpan");
        Check(span && !span.GetComponent<BoxCollider>().enabled,"Q не запустила сборку или открыла проход раньше времени");
        until=Time.time+3.46f; while(Time.time<until) yield return null;
        Check(Quaternion.Angle(Camera.main.transform.rotation,Quaternion.Euler(camera.pitch,camera.yaw,0)) < .1f,"Bridge changed player camera rotation");
        var boards=span.GetComponentsInChildren<Renderer>().Where(r=>r.transform.localScale.z>2 && r.name=="Trim")
            .OrderBy(r=>r.transform.localPosition.x).ToArray();
        Check(boards.Length==16 && boards[0].enabled && !boards[15].enabled &&
            boards[0].transform.position.y>-.25f && GameObject.Find("SpanGuards"),"Доски должны подниматься от игрока");
        var rails=span.GetComponentsInChildren<Renderer>().Where(r=>r.name=="Trim" && Mathf.Abs(r.transform.localPosition.z)>1).ToArray();
        until=Time.time+1.85f; while(Time.time<until) yield return null;
        Check(rails.Length==10 && rails.All(r=>!r.enabled),"Перила появились до укладки настила");
        until=Time.time+.85f; while(Time.time<until) yield return null;
        var beams=rails.Where(r=>r.transform.localScale.x>.2f).ToArray();
        Check(beams.Length==6 && beams.All(r=>r.enabled && r.transform.localScale.x<3.77f &&
            Mathf.Approximately(r.transform.localScale.x,beams[0].transform.localScale.x) &&
            Mathf.Approximately(r.transform.localPosition.x,beams[0].transform.localPosition.x)),
            "Перила должны расти параллельно с одинаковой скоростью");
        Check(span.GetComponent<BoxCollider>().enabled && !GameObject.Find("SpanGuards"),"Нет прохода после сборки");
        Keys(Key.W);
        until=Time.time+4; while(player.position.x<28.9f && Time.time<until) yield return null;
        Check(player.position.x>=28.9f,"Не выйти на пролёт: "+player.position);
        Keys();
        until=Time.time+12;
        bool sawRetreat=false;
        while(span.activeSelf && Time.time<until)
        {
            var retreatPosition=player.position;
            int frame=Time.frameCount;
            while(Time.frameCount==frame) yield return null;
            Check(Vector3.Distance(retreatPosition,player.position)<.4f,"Резкий перенос с моста");
            if (span.GetComponent<BoxCollider>().enabled && boards[15].transform.position.y<-.18f)
            {
                sawRetreat=true;
                Check(boards[0].transform.position.y>-.25f && player.position.y>-.3f,"Нет опоры под игроком");
            }
        }
        Check(sawRetreat && !span.activeSelf && GameObject.Find("SpanGuards") && player.position.x<26.8f &&
            cc.isGrounded && !c.state.HasStoryFlag("BridgeCrossed"),"Отголосок не вывел героя к исходному берегу");
        Keys(Key.Q);
        until=Time.time+.12f; while(Time.time<until) yield return null;
        Keys(Key.W);
        until=Time.time+11; while(player.position.x<34 && Time.time<until) yield return null;
        Keys();
        until=Time.time+.35f; while(Time.time<until) yield return null;
        Check(c.state.HasStoryFlag("BridgeCrossed") && player.position.x>=33.5f && cc.isGrounded,"Нет перехода на берег: "+player.position);
        Keys(Key.F9);
        while(c) yield return null;
        Keys();
        while(Time.timeSinceLevelLoad<.5f) yield return null;
        c=Object.FindAnyObjectByType<ChapterOneController>();
        Check(c.state.HasStoryFlag("BridgeCrossed") && c.mover.transform.position.x>=33.5f,"Загрузка потеряла восточный берег: "+c.mover.transform.position);
        Keys(Key.Q);
        until=Time.time+.15f; while(Time.time<until) yield return null;
        Keys();
        until=Time.time+3.45f; while(Time.time<until) yield return null;
        span=GameObject.Find("EchoSpan");
        Check(span,"Мост не восстанавливается с востока");
        boards=span.GetComponentsInChildren<Renderer>().Where(r=>r.transform.localScale.z>2 && r.name=="Trim")
            .OrderBy(r=>r.transform.localPosition.x).ToArray();
        Check(boards.Length==16 && !boards[0].enabled && boards[15].enabled,
            "При возвращении первые доски должны подниматься с востока");
        until=Time.time+3;
        while(!span.GetComponent<BoxCollider>().enabled && Time.time<until) yield return null;
        player=c.mover.transform;
        cc=player.GetComponent<CharacterController>();
        camera=Camera.main.GetComponent<SimpleFollowCamera>();
        Place(29.95f,29.45f,-90);
        until=Time.time+13;
        while(span.activeSelf && Time.time<until)
        {
            var previousPosition=player.position;
            int frame=Time.frameCount;
            while(Time.frameCount==frame) yield return null;
            Check(Vector3.Distance(previousPosition,player.position)<.4f,"Резкий перенос на восточный берег");
        }
        Check(!span.activeSelf && player.position.x>31.7f && cc.isGrounded,"Нет безопасного выхода на восток");
        Debug.Log("WATER BRIDGE PLAY PASS "+c.mover.transform.position);
        Debug.Log("VEIL PLAY PASS");
    }

    public static void Veil()
    {
        var scene = EditorSceneManager.OpenScene(Chapter01Builder.ScenePath);
        Check(scene.buildIndex == 0, "Вейл должен открываться первой сценой игры");
        Check(!AssetDatabase.GetDependencies(scene.path).Any(p => p.StartsWith("Assets/Scenes/VeilTest1/")),
            "Игровая глава зависит от тестовых ресурсов или слота сохранения");
        Check(GameObject.Find("04_LindHouse/Rabbit/Mended Hare") && !GameObject.Find("StoneBed"),
            "Потеряны обновления дома Линд или площади");
        var chapter = Object.FindAnyObjectByType<ChapterOneController>();
        var hero = chapter.mover.GetComponentInChildren<AshfallAnimation>();
        Check(hero && hero.GetComponent<Animator>().runtimeAnimatorController, "Нет игрового Ashfall с анимациями");
        var body = hero.GetComponentInChildren<SkinnedMeshRenderer>();
        var world = GameObject.Find("Veil_Environment");
        var floor = GameObject.Find("House_Floor").GetComponent<Renderer>().sharedMaterial;
        Check(body.sharedMaterial.mainTexture && floor.mainTexture && body.sharedMaterial.shader == floor.shader, "Разные материалы освещения героя и дома");
        foreach (var filter in world.GetComponentsInChildren<MeshFilter>(true))
        {
            Check(filter.sharedMesh && AssetDatabase.Contains(filter.sharedMesh), "Не сохранена сетка " + filter.name);
            var mat = filter.GetComponent<Renderer>().sharedMaterial;
            Check(mat && mat.shader.isSupported && !ShaderUtil.ShaderHasError(mat.shader), "Ошибка материала " + filter.name);
        }
        var meadow = GameObject.Find("VeilMeadow").GetComponent<MeshFilter>().sharedMesh;
        var ground = meadow.colors32;
        Check(ground.Any(v => v.a < 10) && ground.Any(v => v.a > 200), "Потеряна маска мокрых колей");
        var plants = GameObject.Find("WildGrass").GetComponent<MeshFilter>().sharedMesh;
        var roots = plants.vertices;
        var wind = plants.colors32;
        Check(wind.Any(v => v.a == 0) && wind.Any(v => v.a > 0), "Ветер должен гнуть верхушки, а не корни");
        for (int i=0; i<roots.Length; i++)
        {
            var p=roots[i];
            if (wind[i].a != 0) continue;
            Check(!(p.x > .1f && p.x < 11.9f && p.z > 44.6f && p.z < 54.4f), "Трава в доме: " + p);
        }
        var film = Camera.main.GetComponent<VeilFilm>();
        Check(film && film.film && !ShaderUtil.ShaderHasError(film.film.shader), "Ошибка шейдера камеры");
        Check(chapter.loreItems.Select(l => l.loreId).Distinct().Count() == 6, "Потеряны находки");
        var cabinet = chapter.echoCabinet;
        foreach (bool on in new[] {false, true, false})
        {
            cabinet.echoObject.ApplyState(on);
            Check(cabinet.gameObject.activeInHierarchy == on && cabinet.GetComponent<Collider>().enabled == on, "Ручка Q1");
            Check(chapter.loreItems.All(x => x.isActiveAndEnabled), "Слой Q отключил осмотр находок");
        }
        Physics.SyncTransforms();
        var start=GameObject.Find("Spawn_BusStop").transform.position;
        Check(start.z < -145 && Vector3.Distance(start,chapter.mover.transform.position)<.2f &&
              Vector3.Distance(start,GameObject.Find("01_BusStop").transform.position)<.2f,"Старт и остановка должны находиться за лесом");
        void Walk(params Vector2[] points)
        {
            for (int i = 1; i < points.Length; i++)
            {
                var a = points[i-1]; var b = points[i];
                int count = Mathf.CeilToInt(Vector2.Distance(a,b) * 5);
                for (int j = 0; j <= count; j++)
                {
                    var p = Vector2.Lerp(a,b,j/(float)count);
                    var foot = new Vector3(p.x,0,p.y);
                    Check(Physics.Raycast(foot + Vector3.up * .32f, Vector3.down, .65f, ~0, QueryTriggerInteraction.Ignore), "Разрыв пути " + p);
                    foreach (var obstacle in Physics.OverlapCapsule(foot+Vector3.up*.62f, foot+Vector3.up*1.44f, .35f, ~0, QueryTriggerInteraction.Ignore))
                        Check(obstacle.transform == chapter.mover.transform, "Перекрыт путь " + p + ": " + obstacle.name);
                }
            }
        }
        var surface=GameObject.Find("VeilMeadow").GetComponent<MeshCollider>();
        float distance=0;
        for(int track=-1;track<=1;track++){
            Vector3 last=start;
            for(float z=start.z;z<=-27;z+=.5f){
                float x=Chapter01Builder.Lane(z)+track*.87f;
                Check(surface.Raycast(new Ray(new Vector3(x,9,z),Vector3.down),out var hit,12), "Разрыв дороги: "+z);
                Check(hit.normal.y>.84f,"Слишком крутой склон: "+z);
                foreach(var obstacle in Physics.OverlapCapsule(hit.point+Vector3.up*.54f,hit.point+Vector3.up*1.42f,.36f,~0,QueryTriggerInteraction.Ignore))
                    Check(obstacle.transform==chapter.mover.transform,"Дорога перекрыта: "+z+" "+obstacle.name);
                if(track==0)distance+=Vector3.Distance(last,hit.point);
                last=hit.point;
            }
        }
        Debug.Log("FOREST LENGTH "+distance);
        Walk(new(0,-27), new(1,-17), new(4,-4), new(1,18), new(1,33), new(6,42), new(6,44), new(6,46), new(5.5f,48), new(5.5f,51), new(4.5f,52.4f));
        Walk(new(5.5f,48.5f), new(8,48.5f), new(9.6f,49.8f));
        Walk(new(5.5f,48.5f), new(7.5f,48.5f), new(7.5f,46.9f), new(8.15f,46.9f));
        Walk(new(5.72f,42.1f), new(5.72f,45.7f));
        var arch = GameObject.Find("MarketArch").transform;
        Check(Mathf.Abs(arch.position.x-.86f)<.05f && arch.GetComponentsInChildren<Light>().Length==1, "Арка или фонарь смещены");
        Check(Physics.Linecast(new(-1.85f,.85f,24),new(-1.85f,.85f,25.5f),out var fence,~0,QueryTriggerInteraction.Ignore) && fence.collider.name=="West fence extension", "Разрыв западной ограды");
        var closet = GameObject.Find("WinterCoat").transform;
        Check(closet.forward.x>.99f && closet.GetComponent<HomeObservation>(), "Шкаф не обращён в гостиную");
        var table = GameObject.Find("Living_Table").transform;
        var sofa = GameObject.Find("Sofa").transform;
        Check(Mathf.Abs(table.position.z-sofa.position.z)<.1f && table.position.x<sofa.position.x && Vector3.Distance(table.position,chapter.radio.transform.position)<.5f, "Столик и рация перед диваном");
        Walk(new(1,30), new(6.43f,30.28f), new(4,33));
        Walk(new(1,16), new(-9,16), new(-9,21), new(-12.4f,21));
        Walk(new(-9,21), new(-9,26), new(-17,28), new(-17,42), new(-5,43), new(6,42));
        Walk(new(6,42), new(15,39), new(19,43), new(19,47), new(15,53), new(14,46), new(13,43), new(11,42), new(6,42));
        Check(GameObject.Find("MarketArch"), "Нет арки у двора");
        var loop = CourtLoop;
        float length=0;
        for(int i=1;i<loop.Length;i++) length+=Vector2.Distance(loop[i-1],loop[i]);
        Check(length>=60 && length<=80,"Длина петли: "+length);
        Walk(loop);
        Walk(loop.Reverse().ToArray());
        Walk(new(6,42),new(4,36),new(4,33),new(12.4f,33));
        Debug.Log("COURTS LOOP PASS "+length);
        Walk(new(12.4f,33),new(14,30),new(18,29),new(22,29),new(24.25f,29));
        Check(Physics.Raycast(new Vector3(24.25f,1,29),Vector3.down,out var bankHit,2,~0,QueryTriggerInteraction.Ignore)
            && bankHit.point.y<-.12f && bankHit.normal.y>.9f,"Нет пологого спуска к воде");
        Check(GameObject.Find("BrokenBridge"),"У спуска нет моста");
        for(int i=0;i<=80;i++){
            float z=25+i*.1f;
            Check(Physics.Raycast(new Vector3(23,.6f,z),Vector3.right,4.7f,~0,QueryTriggerInteraction.Ignore),
                "Обход ограды у моста: "+z);
        }
        foreach(float x in new[]{25.3f,26.5f,31.7f,33.4f})
            Check(Physics.Raycast(new Vector3(x,1,29),Vector3.down,out var deck,1.3f) && deck.collider.name=="BridgeDeck","Нет настила: "+x);
        Check(!Physics.Raycast(new Vector3(29,1,29),Vector3.down,1.5f),"Обвалённый пролёт проходим");
        Check(!Physics.Raycast(new Vector3(23,.7f,29),Vector3.right,3.4f),"Вход на мост перекрыт");
        Debug.Log("BROKEN BRIDGE PASS");
        Debug.Log("WEST BANK PASS");
        Debug.Log("VEIL SCENE PASS");
    }
}
