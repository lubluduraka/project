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
    public static void VeilPlay()
    {
        Veil();
        // В Awake глава читает сохранение. Сначала запускаем пустую сцену и назначаем тестовый слот.
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SessionState.SetBool("Reborn.Veil", true);
        SessionState.SetBool(Flag, true);
        EditorApplication.delayCall += () => EditorApplication.delayCall += () => EditorApplication.EnterPlaymode();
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
        bool LetterVisible()
        {
            var joinery = c.envelope.transform.parent.Find("StopJoinery");
            foreach (var filter in joinery.GetComponentsInChildren<MeshFilter>())
            {
                if (!filter.GetComponent<Renderer>().enabled || filter.name.EndsWith("StopSlats")) continue;
                var mesh = filter.sharedMesh;
                var vertices = mesh.vertices;
                if (mesh.triangles.Any(i => (filter.transform.TransformPoint(vertices[i]) - c.envelope.transform.position).sqrMagnitude < .04f)) return true;
            }
            return false;
        }
        // A player can pass the stop and already be inside the nursery before pressing E.
        Place(4.5f,51.83f);
        float early = Time.time + .3f;
        while(Time.time < early) yield return null;
        Check(!c.IsNoteOpen && !c.state.HasStoryFlag("LetterRead"), "Письмо прочитано без E");
        Keys(Key.E);
        early = Time.time + .2f;
        while(Time.time < early) yield return null;
        Check(c.IsNoteOpen, "Не удалось достать письмо в доме");
        Keys(Key.Escape);
        while (c.IsNoteOpen) yield return null;
        Keys();
        float settle = Time.time + .35f;
        while(Time.time < settle) yield return null;
        Check(c.state.HasStoryFlag("EnteredHouse") && c.echoController.qUnlocked, "Потерян вход в дом при позднем осмотре");
        Check(c.dialogueManager.Text.Contains("Найди дом"), "Реплика о письме прервана");
        var testSlot = MistAndEcho.UI.CheckpointSaveProbe.TestSavePath;
        Check(!string.IsNullOrEmpty(testSlot) && System.IO.File.Exists(testSlot), "Нет тестовой контрольной точки");
        System.IO.File.Delete(testSlot);
        scene = UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(Chapter01Builder.ScenePath);
        while (!scene.isDone || Time.timeSinceLevelLoad < .35f) yield return null;
        c = Object.FindAnyObjectByType<ChapterOneController>();
        camera = Camera.main.GetComponent<SimpleFollowCamera>();
        player = c.mover.transform;
        cc = player.GetComponent<CharacterController>();
        Check(!LetterVisible() && !c.envelope.CanInteract(), "Конверт остался на скамейке при старте");
        Check(c.mover.IsGrounded, "Герой не на земле: " + player.position);
        Check(!c.echoController.qUnlocked, "Q уже открыта при старте: " + string.Join(", ", c.state.storyFlags));
        Check(!c.state.HasStoryFlag("LetterRead") && c.currentObjective.Contains("Tab") &&
              c.currentObjective.Contains("[E]") && !c.currentObjective.Contains("скамейк"), "Неверная подсказка у остановки");
        var spawn = player.position;
        Keys(Key.E);
        float until = Time.time + .2f;
        while(Time.time < until) yield return null;
        Check(c.IsNoteOpen && c.state.HasStoryFlag("LetterRead") && !c.sensor.IsApproaching &&
              Vector3.Distance(spawn, player.position) < .1f, "Письмо должно открыться с места по E");
        Keys(UnityEngine.InputSystem.Key.Escape);
        while(c.IsNoteOpen) yield return null;
        Check(!c.envelope.CanInteract() && c.dialogueManager.Speaker == "Даниэль", "Конверт не забрали");
        Check(!LetterVisible(), "Бумага или печать осталась на скамейке");
        Keys();
        camera.yaw = 90;
        Keys(Key.W);
        until = Time.time + 2.1f;
        while(Time.time<until) yield return null;
        Keys();
        Check(player.position.x > -.55f, "Stuck at stop after E: " + player.position);
        Debug.Log("STOP EXIT PASS " + player.position);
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
        Check(ReferenceEquals(c.sensor.CurrentTarget, c.echoCabinet) && c.sensor.TryInteract(), "Нет ручки при Q");
        Keys();
        while(c.sensor.IsApproaching) yield return null;
        Check(!c.echoCabinet.isOpened && !c.echoCabinet.batteryPickup.activeSelf, "Early release opened drawer");
        Keys(Key.Q);
        until = Time.time + .32f;
        while(Time.time<until) yield return null;
        Check(c.sensor.TryInteract(), "Cannot retry Q");
        while(c.sensor.IsApproaching) yield return null;
        Check(c.echoCabinet.isOpened, "Не открыть тумбу");
        Keys();
        Place(4.75f,51.78f);
        until=Time.time+.35f;
        while(Time.time<until) yield return null;
        Check(!c.echoController.IsEchoActive && c.echoCabinet.batteryPickup.activeSelf && c.sensor.TryInteract(), "Батарейка после Q");
        while(c.sensor.IsApproaching) yield return null;
        Check(c.inventory.HasItem(c.batteryItem), "Подбор батарейки");
        Place(9.6f,49.12f);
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
        Place(9.6f,49.12f);
        until=Time.time+.28f;
        while(Time.time<until) yield return null;
        Check(ReferenceEquals(c.sensor.CurrentTarget,c.radio) && c.sensor.TryInteract(), "Radio after drawing");
        while(c.sensor.IsApproaching) yield return null;
        Check(c.radio.isPowered && !c.inventory.HasItem("battery") && c.state.collectedIds.Contains("battery"), "Battery not installed");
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
        while(!c.state.HasStoryFlag("NoraFinished")) yield return null;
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
        Check(!LetterVisible(), "Письмо вернулось после загрузки");
        var failures = new System.Collections.Generic.List<string>();
        Keys(Key.Q);
        until=Time.time+.35f;
        while(Time.time<until) yield return null;
        Check(c.echoController.IsEchoActive, "Мировой Q не включился");
        if (c.echoCabinet.drawingPickup.activeSelf || c.echoCabinet.batteryPickup.activeSelf) failures.Add("respawn after Q");
        Keys();
        var mugs = c.loreItems.Single(x=>x.loreId=="L03");
        mugs.Interact(null);
        if(c.dialogueManager.Speaker != "Даниэль" || !c.dialogueManager.Text.Contains("кружк") || c.state.loreFlags.Count != 6) failures.Add("lost reinspection");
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
            foreach (var (x, side) in new[] { (.45f, 1), (.5f, 0), (.55f, 2) })
            {
                var click = new MouseState { position = new Vector2(Screen.width * x, Screen.height * .5f) };
                InputSystem.QueueStateEvent(mouse, click.WithButton(MouseButton.Left));
                until = Time.time + .1f;
                while (Time.time < until) yield return null;
                Check(book.Current == NotebookSpread.Garden && book.ZoomSide == side, "Неверная страница после ЛКМ: " + side);
                InputSystem.QueueStateEvent(mouse, click.WithButton(MouseButton.Left, false));
                until = Time.time + .05f;
                while (Time.time < until) yield return null;
            }
            Keys(Key.A);
            until = Time.time + .1f;
            while (Time.time < until) yield return null;
            Check(book.ZoomSide == 1 && book.Current == NotebookSpread.Garden, "A не вернула левую страницу");
            Keys(Key.D);
            until = Time.time + .1f;
            while (Time.time < until) yield return null;
            Check(book.ZoomSide == 2 && book.CanEcho, "D не вернула страницу качелей");
            Keys(Key.Escape);
            until = Time.time + .1f;
            while (Time.time < until) yield return null;
            Keys();
        }
        finally { InputSystem.RemoveDevice(mouse); }
        Check(c.IsNotebookOpen && book.ZoomSide == 0, "Esc не снял приближение");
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
        var savedBook = MistAndEcho.Core.SaveSystem.Read(c.state.currentScene);
        Check(savedBook != null && savedBook.notebookPlace == "Garden", "Закладка не записана при закрытии");
        Check(failures.Count == 0, string.Join(", ",failures));
        Debug.Log("VEIL PLAY PASS");
    }

    public static void Veil()
    {
        EditorSceneManager.OpenScene(Chapter01Builder.ScenePath);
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
        Walk(new(1,16), new(-9,16), new(-9,21), new(-12.4f,21));
        Walk(new(-9,21), new(-9,26), new(-17,28), new(-17,42), new(-5,43), new(6,42));
        Walk(new(6,42), new(15,39), new(19,43), new(19,47), new(15,53), new(14,46), new(11,42), new(6,42));
        Debug.Log("VEIL SCENE PASS");
    }
}
