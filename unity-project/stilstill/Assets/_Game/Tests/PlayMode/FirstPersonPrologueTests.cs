#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using MistAndEcho.Core;
using MistAndEcho.Narrative;
using MistAndEcho.Shore;
using MistAndEcho.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Beat = MistAndEcho.Shore.PrologueShipwreckSequence.Beat;

namespace MistAndEcho.Tests.PlayMode
{
    public class FirstPersonPrologueTests
    {
        TemporaryCheckpointSlot slot;
        readonly InputTestFixture input = new();
        Keyboard keys;
        float delta, scale, volume;
        string language;

        [SetUp] public void Setup()
        {
            slot = new TemporaryCheckpointSlot();
            input.Setup();
            keys = InputSystem.AddDevice<Keyboard>();
            language = Localization.LocalizationService.CurrentLanguage;
            volume = AudioListener.volume;
            delta = Time.captureDeltaTime;
            scale = Time.timeScale;
            Time.captureDeltaTime = .2f;
            Time.timeScale = 1;
            UIOverlayGate.ResetAll();
        }

        [UnityTearDown] public IEnumerator Cleanup()
        {
            try
            {
                Time.timeScale = 1;
                var empty = SceneManager.CreateScene("Cleanup Rye"+System.Guid.NewGuid().ToString("N"));
                SceneManager.SetActiveScene(empty);
                foreach (var name in new[]{"Prologue_Cabin", SceneLoader.Shore, "MainMenu"})
                    if (SceneManager.GetSceneByName(name).isLoaded) yield return SceneManager.UnloadSceneAsync(name);
            }
            finally
            {
                UIOverlayGate.ResetAll();
                input.TearDown();
                Time.captureDeltaTime = delta;
                Time.timeScale = scale;
                AudioListener.volume=volume;
                Localization.LocalizationService.SetLanguage(language,false);
                slot.Dispose();
            }
        }

        static IEnumerator Menu(bool resume = false)
        {
            Time.captureDeltaTime=0;
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var menu = Object.FindAnyObjectByType<MainMenuUI>();
            if (resume) menu.OnContinueClicked(); else menu.OnNewGameClicked();
            float deadline = Time.realtimeSinceStartup + 40;
            while (SceneLoader.IsLoading && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsFalse(SceneLoader.IsLoading);
            Time.captureDeltaTime=.2f;
            yield return null;
            Assert.IsTrue(SceneManager.GetSceneByName(SceneLoader.Shore).isLoaded);
        }

        [Test] public void ShipwreckPrefab_SerializesClothingForPlayerBuilds()
        {
            var prefab=UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Game/Prefabs/Props/PF_PrologueShipwreck.prefab");
            var stage=prefab.GetComponentInChildren<ShipwreckStage>(true);
            using var data=new UnityEditor.SerializedObject(stage);
            var assets=data.FindProperty("art.assets");
            Assert.NotNull(assets,"The player must not depend on editor-only asset lookups");
            Assert.AreEqual(4,assets.arraySize);
            for(int i=0;i<assets.arraySize;i++) Assert.IsNotNull(assets.GetArrayElementAtIndex(i).objectReferenceValue);
        }

        [UnityTest] public IEnumerator RouteAndResources()
        {
            yield return Menu();
            var wreck = Object.FindAnyObjectByType<PrologueShipwreckSequence>();
            Assert.IsNotNull(wreck, "New game should open below deck, not on the old shore");
            Assert.AreEqual(Beat.Cabin, wreck.Current);
            Assert.IsTrue(Application.CanStreamedLevelBeLoaded("Prologue_Cabin"));
            var saved = SaveSystem.Read(SceneLoader.Shore);
            Assert.IsEmpty(saved.itemIds);
            Assert.AreEqual("shore.prologue", saved.questStepId);
            Assert.AreEqual(1,Camera.allCamerasCount);
            Assert.AreEqual(1,Object.FindObjectsByType<AudioListener>().Count(x=>x.isActiveAndEnabled));
        }

        [UnityTest] public IEnumerator IdleAndPause()
        {
            yield return Menu();
            var wreck = Object.FindAnyObjectByType<PrologueShipwreckSequence>();
            Assert.IsNotNull(wreck);
            for(int i=0;i<640 && wreck && wreck.Current!=Beat.Listen;i++) yield return null;
            Assert.IsTrue(wreck && wreck.Current==Beat.Listen,"Idle rescue missed the pause");
            Time.timeScale=0;
            var start=wreck.Elapsed;
            yield return null; yield return null;
            Assert.AreEqual(start,wreck.Elapsed);
            Time.timeScale=1;
            for(int i=0;i<35;i++) yield return null;
            Assert.AreEqual(Beat.Listen,wreck.Current);
            for(int i=0;i<20 && wreck.Current!=Beat.Reply;i++) yield return null;
            Assert.AreEqual(Beat.Reply,wreck.Current);
            Assert.AreEqual(0,wreck.Knocks);
            for(int i=0;i<620 && !Object.FindAnyObjectByType<CabinSequence>();i++) yield return null;
            Assert.IsNotNull(Object.FindAnyObjectByType<CabinSequence>());
            Assert.IsTrue(SaveSystem.Read(SceneLoader.Shore).Solved(StoryFactIds.Rescued));
            yield return WakeUp();
        }

        IEnumerator WakeUp()
        {
            var seq=Object.FindAnyObjectByType<CabinSequence>();
            for(int i=0;i<80 && seq.Phase!=CabinPhase.Conversation;i++) yield return null;
            for(int i=0;i<8;i++)
            {
                if(seq.Line=="swallow")
                {
                    yield return new WaitForSeconds(2.5f);
                    Take("FirstSip-");
                    var mug=seq.transform.Find("Enamel mug");
                    Assert.Greater(Vector3.Angle(mug.up,Vector3.up),5f,"The cup must tilt during the sip");
                    yield return new WaitForSeconds(.95f);
                    Assert.Less(Vector3.Angle(mug.up,Vector3.up),2f);
                    Take("AfterSip-");
                }
                yield return Tap();
            }
            Assert.AreEqual(CabinPhase.Choice,seq.Phase);
            yield return Tap(Key.Digit2);
            for(int i=0;i<6;i++) yield return Tap();
            yield return new WaitForSeconds(2.4f);
            Assert.AreEqual(CabinPhase.Walking,seq.Phase);
            Assert.AreEqual(1,Camera.allCamerasCount);
            Assert.AreEqual(1,Object.FindObjectsByType<AudioListener>().Count(x=>x.isActiveAndEnabled));
        }

        static void Take(string name)
        {
            if (System.Environment.GetEnvironmentVariable("MIST_CAPTURE") != "1") return;
            var cam = Camera.allCameras.First(c=>c.enabled);
            foreach(int height in new[]{270,360})
            {
                int width=height*16/9;
                var old=RenderTexture.active;
                var dest=cam.targetTexture;
                var rt=RenderTexture.GetTemporary(width,height,24);
                var texture=new Texture2D(width,height,TextureFormat.RGB24,false);
                try{
                    cam.targetTexture=rt; cam.Render(); RenderTexture.active=rt;
                    texture.ReadPixels(new Rect(0,0,width,height),0,0); texture.Apply();
                    System.IO.Directory.CreateDirectory("Frames");
                    System.IO.File.WriteAllBytes("Frames/"+name+height+".png",texture.EncodeToPNG());
                } finally {cam.targetTexture=dest;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);Object.Destroy(texture);}
            }
        }

        IEnumerator WalkTo(float x,float z)
        {
            var body=Object.FindAnyObjectByType<CabinPreview>().GetComponentInChildren<CharacterController>();
            var view=body.GetComponentInParent<CabinPreview>().GetComponentInChildren<Camera>().transform;
            var goal=new Vector2(x,z);
            Time.captureDeltaTime=.05f;
            for(int i=0;i<171;i++)
            {
                var p=body.transform.position;
                Assert.Greater(p.y,-.78f,"Fell through the walkway at "+p);
                var direction=goal-new Vector2(p.x,p.z);
                if(direction.magnitude<.16f) break;
                var angle=Mathf.DeltaAngle(view.eulerAngles.y,Mathf.Atan2(direction.x,direction.y)*Mathf.Rad2Deg);
                Key key=Mathf.Abs(angle)<45?Key.W:Mathf.Abs(angle)>135?Key.S:angle>0?Key.D:Key.A;
                InputSystem.QueueStateEvent(keys,new KeyboardState(key));
                yield return null;
            }
            InputSystem.QueueStateEvent(keys,new KeyboardState());
            for(int i=0;i<6;i++) yield return null;
            var end=body.transform.position;
            Assert.Less(Vector2.Distance(goal,new Vector2(end.x,end.z)),.35f,$"Blocked going to {goal} at {end}");
            Time.captureDeltaTime=.2f;
        }

        [Test] public void PreviousShoreSlotKeepsItsRoute()
        {
            var old=Evening();
            old.questStepId="shore.open";
            Assert.False(PrologueRun.ShouldEnter(old,true));
            Assert.True(PrologueRun.ShouldEnter(null,true));
            Assert.False(PrologueRun.ShouldEnter(null,false));
        }

        [UnityTest] public IEnumerator WalkFromLetterToLampsWithoutMemoryOrSound()
        {
            var run=new GameStateManager {currentScene=SceneLoader.Shore,questStepId="shore.prologue"};
            run.Solve(StoryFactIds.Rescued);
            run.Solve(StoryFactIds.CabinAwake);
            SaveSystem.Write(run);
            yield return Menu(true); yield return Ready();
            Localization.LocalizationService.SetLanguage("ru",false);
            AudioListener.volume=0;
            Assert.AreEqual("ru",Localization.LocalizationService.CurrentLanguage);
            yield return LetterToLamps();
        }

        IEnumerator LetterToLamps()
        {
            var seq=Object.FindAnyObjectByType<CabinSequence>();
            yield return WalkTo(-.25f,1.51f); yield return Tap();
            Assert.AreEqual(CabinObject.Letter,seq.Focus);
            foreach(string code in new[]{"en","ru"})
            {
                Localization.LocalizationService.SetLanguage(code,false);
                yield return null;
                Assert.AreEqual(Localization.LocalizationService.GetText("note.burned_letter_1.body"),GameObject.Find("Letter ink").GetComponent<TMPro.TMP_Text>().text);
            }
            yield return new WaitForSeconds(.97f); Take("Letter-");
            for(int i=0;i<4;i++) yield return Tap();
            Assert.True(seq.EveningReady);
            yield return Tap(Key.F);
            for(int i=0;i<20;i++) {if(i is 0 or 6 or 11 or 18 or 19) Take("Kitchen"+i+"-"); yield return Tap();}
            Assert.IsNotNull(GameObject.Find("Watch • shed"));
            bool gated=GameObject.Find("Front guard");
            var weather=seq.GetComponents<AudioSource>().Single(source=>source.loop);
            Assert.True(weather.isPlaying);
            Assert.NotNull(weather.outputAudioMixerGroup,"Rain must respect ambience settings");
            yield return Tap(Key.Escape);
            Assert.AreEqual(0,Time.timeScale);
            Assert.False(weather.isPlaying,"Storm should pause with the cabin");
            yield return Tap(Key.Escape);
            yield return null;
            Assert.AreEqual(1,Time.timeScale);
            yield return WalkTo(-1.3f,1.6f); yield return WalkTo(.12f,1.76f);
            yield return Tap(); Assert.True(SaveSystem.Read(SceneLoader.Shore).Solved(StoryFactIds.RoundStarted));
            yield return WalkTo(-1.94f,1.69f); yield return WalkTo(-1.95f,3.8f);
            yield return WalkTo(-1.95f,9.52f); yield return WalkTo(-6,9.56f);
            yield return Tap(); Assert.True(SaveSystem.Read(SceneLoader.Shore).Solved(EveningRound.Oil));
            yield return WalkTo(-6,13.68f); yield return Tap();
            yield return new WaitForSeconds(1.7f); yield return Tap();
            yield return new WaitForSeconds(1.7f); yield return Tap();
            yield return WalkTo(-6,9.5f); yield return Tap();
            Assert.True(SaveSystem.Read(SceneLoader.Shore).Solved(EveningRound.Returned));
            yield return WalkTo(3.9f,9.65f);
            for(int i=0;i<4;i++) yield return Tap();
            yield return new WaitForSeconds(1.4f); yield return Tap();
            Assert.True(SaveSystem.Read(SceneLoader.Shore).Solved(EveningRound.Wet));

            Assert.True(gated,"Gate should stay closed until taking the shelf kit");
        }

        [Test] public void PlatesResetAndSignalIsNotAKey()
        {
            var run = Evening();
            var puzzle = new EveningRound(run);
            Assert.False(puzzle.Ignite());
            Assert.False(puzzle.Lift(2));
            run.Solve("shore.lanterns_prepared");
            run.Solve("shore.wet_flint");
            Assert.True(puzzle.Lift(2));
            Assert.False(puzzle.Lift(1));
            Assert.AreEqual(0,puzzle.Count);
            Assert.False(puzzle.Lift(0));
            foreach(var index in new[]{2,0,1}) Assert.True(puzzle.Lift(index));
            Assert.True(puzzle.Ignite());
            SaveSystem.Write(run);
            var restored=SaveSystem.Read(SceneLoader.Shore);
            puzzle = new EveningRound(restored);
            Assert.False(puzzle.Ignite());
            Assert.True(puzzle.Reply());
            Assert.False(puzzle.Reply());
            Assert.False(restored.Solved(StoryFactIds.MorningKeyGiven));
            Assert.AreEqual(2,restored.itemIds.Count);
        }

        static GameStateManager Evening()
        {
            var state = new GameStateManager { currentScene=SceneLoader.Shore, questStepId="shore.prologue" };
            state.Solve(StoryFactIds.Rescued);
            state.Solve(StoryFactIds.CabinAwake);
            state.Solve(StoryFactIds.LetterPart1);
            state.itemIds.AddRange(new[]{"BurnedLetter_Part1","ColdLighter"});
            state.collectedIds.AddRange(state.itemIds);
            state.Solve(StoryFactIds.RoundStarted);
            return state;
        }

        static IEnumerator Ready()
        {
            float end = Time.realtimeSinceStartup+30;
            while(!Object.FindAnyObjectByType<CabinSequence>() && Time.realtimeSinceStartup<end) yield return null;
            Assert.IsNotNull(Object.FindAnyObjectByType<CabinSequence>(),"Checkpoint must restore the cabin, not the legacy shore");
            yield return null;
        }

        IEnumerator Tap(Key key=Key.E)
        {
            InputSystem.QueueStateEvent(keys,new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(keys,new KeyboardState());
            yield return null;
        }

        [UnityTest] public IEnumerator EditorSkip_Opening_StopsAtShingleAndKeepsPlayerInput()
        {
            yield return Menu();
            var wreck = Object.FindAnyObjectByType<PrologueShipwreckSequence>();
            yield return Tap(Key.F12);
            Assert.AreEqual(Beat.Shingle, wreck.Current);
            yield return Tap(Key.F12);
            Assert.AreEqual(Beat.Shingle, wreck.Current);
            yield return Tap(Key.Space);
            Assert.AreEqual(Beat.Lift, wreck.Current);
            Assert.False(SaveSystem.Read(SceneLoader.Shore).Solved(StoryFactIds.Rescued));
        }

        [UnityTest] public IEnumerator EditorSkip_WakeUp_StopsAtChoiceThenReturnsControl()
        {
            var run = new GameStateManager { currentScene=SceneLoader.Shore, questStepId="shore.prologue" };
            run.Solve(StoryFactIds.Rescued);
            SaveSystem.Write(run);
            yield return Menu(true);
            yield return Ready();
            var cabin = Object.FindAnyObjectByType<CabinSequence>();
            yield return Tap(Key.F12);
            Assert.AreEqual(CabinPhase.Choice, cabin.Phase);
            yield return Tap(Key.F12);
            Assert.AreEqual(CabinPhase.Choice, cabin.Phase);
            yield return Tap(Key.Digit1);
            yield return Tap(Key.F12);
            Assert.AreEqual(CabinPhase.Walking, cabin.Phase);
            Assert.False(SaveSystem.Read(SceneLoader.Shore).Solved(StoryFactIds.LetterPart1));
        }

        [UnityTest] public IEnumerator EditorSkip_Dinner_StopsAtNightWithoutGrantingKey()
        {
            var run = Evening();
            foreach (var fact in new[]{StoryFactIds.CrateFound,StoryFactIds.FlounderPhoto,StoryFactIds.LanternsLit,StoryFactIds.BoatReplied}) run.Solve(fact);
            SaveSystem.Write(run);
            yield return Menu(true);
            yield return Ready();
            var body = Object.FindAnyObjectByType<CabinPreview>().GetComponentInChildren<CharacterController>();
            body.enabled=false; body.transform.position=new Vector3(-1.95f,.035f,4); body.enabled=true;
            yield return null; yield return null;
            yield return Tap(Key.F12);
            var saved = SaveSystem.Read(SceneLoader.Shore);
            Assert.True(saved.Solved(StoryFactIds.SupperDone));
            Assert.False(saved.Solved(StoryFactIds.NightWindows));
            Assert.False(saved.itemIds.Contains(GameStateManager.ShoreKey));
            Assert.False(body.GetComponent<MistAndEcho.Player.ThirdPersonMover>().IsSequenceLocked);
            yield return WalkTo(0,-1.1f);
            yield return Tap(); yield return Tap(Key.F12);
            yield return WalkTo(.994f,-.87f); yield return Tap(); yield return Tap(Key.F12);
            Assert.True(SaveSystem.Read(SceneLoader.Shore).Solved(StoryFactIds.NightWindows));
            Assert.False(SaveSystem.Read(SceneLoader.Shore).Solved(StoryFactIds.MorningKeyGiven));
        }

        [UnityTest] public IEnumerator RoundAndContinue()
        {
            var run = Evening();
            SaveSystem.Write(run);
            yield return Menu(true);
            yield return Ready();
            Assert.IsNotNull(GameObject.Find("Watch • shed"));
            Take("Pier-");
            var body=Object.FindAnyObjectByType<CabinPreview>().GetComponentInChildren<CharacterController>();
            var camera=body.GetComponentInParent<CabinPreview>().GetComponentInChildren<Camera>();
            void Set(Vector3 p){ body.enabled=false; body.transform.position=p; body.enabled=true; }
            Set(new Vector3(-6,-.47f,9.3f)); yield return null;
            Take("Shed-");yield return Tap(Key.Q); yield return null; Take("Past-");
            yield return Tap(); Assert.True(SaveSystem.Read(SceneLoader.Shore).Solved(EveningRound.Oil));
            Set(new Vector3(-6,-.47f,13.7f));yield return null; Take("Crate-"); yield return Tap();
            yield return new WaitForSeconds(2); Take("Photo-"); yield return Tap();
            yield return new WaitForSeconds(2); Take("Back-");yield return Tap();
            Assert.True(SaveSystem.Read(SceneLoader.Shore).Solved(StoryFactIds.CrateFound));
            Set(new Vector3(-6,-.47f,9.3f));yield return null;yield return Tap();
            Set(new Vector3(3.9f,-.47f,10.05f));yield return null; Take("Rack-");
            for(int i=0;i<4;i++)yield return Tap();
            yield return new WaitForSeconds(1.25f); Take("Flint-");yield return Tap();
            yield return Tap(Key.Q); yield return null; Take("Numbers-");
            foreach(float x in new[]{.745f,-.745f,0}) { Set(new Vector3(3.9f+x,-.47f,10.05f)); yield return null; yield return Tap(); }
            yield return Tap(); yield return new WaitForSeconds(4.85f); Take("Lit-");
            Assert.True(SaveSystem.Read(SceneLoader.Shore).Solved(StoryFactIds.LanternsLit));
            yield return Menu(true); yield return Ready();
            Assert.False(SaveSystem.Read(SceneLoader.Shore).Solved(StoryFactIds.BoatReplied));
            body=Object.FindAnyObjectByType<CabinPreview>().GetComponentInChildren<CharacterController>();
            camera=body.GetComponentInParent<CabinPreview>().GetComponentInChildren<Camera>();
            yield return Tap(); yield return new WaitForSeconds(1); Take("Mirror-"); yield return Tap();
            yield return new WaitForSeconds(1); yield return Tap();
            int flashes=0; bool previous=false;
            var signal=body.transform.parent.Find("Launch beyond the spit");
            for(int f=0;f<61;f++) { bool on=signal.gameObject.activeSelf; if(on&&!previous) { flashes++; Take("Signal-"); } previous=on; yield return null; }
            Assert.AreEqual(3,flashes);
            Assert.True(SaveSystem.Read(SceneLoader.Shore).Solved(StoryFactIds.BoatReplied));
            camera.transform.LookAt(new Vector3(1.73f,1.4f,3)); Take("Home-");
            Assert.AreEqual(2,Object.FindObjectsByType<MistAndEcho.Puzzles.MemoryAnchor>().Count(a=>a.mode==MistAndEcho.Puzzles.MemoryAnchorMode.Local));
            Assert.IsFalse(SaveSystem.Read(SceneLoader.Shore).itemIds.Contains(GameStateManager.ShoreKey));
        }

        private IEnumerator PlayDinner(CabinPreview cabin, string language, bool askAll)
        {
            var mouse = Mouse.current ?? InputSystem.AddDevice<Mouse>();
            var view = cabin.GetComponentInChildren<Camera>().transform;
            var mug = cabin.transform.Find("Enamel mug");
            var caption = cabin.transform.Find("Cabin UI/Caption/Text").GetComponent<TMPro.TMP_Text>();
            string Text(string key) => MistAndEcho.Localization.LocalizationService.GetText("watch." + key);
            IEnumerator Tap(Key key = Key.E, float delay = .3f)
            {
                yield return new WaitForSeconds(delay);
                InputSystem.QueueStateEvent(keys, new KeyboardState(key));
                yield return null;
                InputSystem.QueueStateEvent(keys, new KeyboardState());
                yield return null;
            }
            Take("Meal-");
            Assert.That(caption.text, Does.Contain(Text("281")));
            for (int i=0; i<15; ++i) yield return Tap(delay: i==3 ? 1.65f : .3f);
            if (askAll)
                for (int i=0; i<4; ++i)
                {
                    yield return Tap((Key)((int)Key.Digit1+i));
                    for (int j=0; j<(i<2 ? 2 : 4); ++j) yield return Tap();
                }
            yield return Tap();
            yield return Tap(delay: 2.3f);
            yield return Tap();
            yield return new WaitForSeconds(.3f);
            InputSystem.QueueStateEvent(keys, new KeyboardState(Key.E)); // hold from 347
            yield return null;
            yield return null; // Caption is rendered in LateUpdate after the input frame.
            Assert.That(caption.text, Does.Contain(Text("351")));
            Take("SixthWinter-");
            var rest = mug.position;
            yield return new WaitForSeconds(1.2f);
            Assert.That(caption.text, Does.Contain(Text("351")), "Unfocused E skipped the gesture");
            Assert.AreEqual(rest, mug.position);
            var target = mug.Find("Enamel stripe").position + Vector3.up*.08f;
            var angles = Quaternion.LookRotation(target-view.position).eulerAngles;
            var delta = new Vector2(Mathf.DeltaAngle(view.eulerAngles.y, angles.y),
                -Mathf.DeltaAngle(view.eulerAngles.x, angles.x))/.098f;
            InputSystem.QueueDeltaStateEvent(mouse.delta, delta);
            InputSystem.QueueStateEvent(keys, new KeyboardState(Key.E));
            yield return new WaitForSeconds(.65f);
            Assert.AreEqual(rest, mug.position);
            Assert.That(caption.text, Does.Contain(language=="ru" ? "Придвинуть кружку" : "Pull the mug closer"));
            InputSystem.QueueStateEvent(keys, new KeyboardState());
            yield return null;
            InputSystem.QueueDeltaStateEvent(mouse.delta, -delta);
            InputSystem.QueueStateEvent(keys, new KeyboardState(Key.E));
            yield return null;
            InputSystem.QueueStateEvent(keys, new KeyboardState());
            yield return null;
            Assert.That(caption.text, Does.Not.Contain(Text("pullMug")));
            Assert.That(caption.text, Does.Contain(Text("351")));
            InputSystem.QueueDeltaStateEvent(mouse.delta, delta);
            yield return new WaitForSeconds(.5f);
            var overlay = UnityEditor.AssetDatabase.LoadAssetAtPath<BoolEventChannelSO>(
                "Assets/_Game/ScriptableObjects/Events/OnUIOverlayToggled.asset");
            Assert.True(UIOverlayGate.Acquire(overlay, this));
            InputSystem.onAfterUpdate += ReleaseOverlay;
            void ReleaseOverlay()
            {
                if (InputState.currentUpdateType != InputUpdateType.Dynamic) return;
                InputSystem.onAfterUpdate -= ReleaseOverlay;
                UIOverlayGate.Release(overlay, this);
            }
            InputSystem.QueueStateEvent(keys, new KeyboardState(Key.E));
            yield return null;
            InputSystem.onAfterUpdate -= ReleaseOverlay;
            Assert.False(UIOverlayGate.IsLocked(overlay));
            Assert.AreEqual(Time.frameCount, UIOverlayGate.GetLastReleaseFrame(overlay));
            InputSystem.QueueStateEvent(keys, new KeyboardState());
            yield return new WaitForSeconds(.55f);
            Assert.That(caption.text, Does.Contain(Text("351")));
            Time.timeScale = 0;
            InputSystem.QueueStateEvent(keys, new KeyboardState(Key.E));
            yield return null;
            InputSystem.QueueStateEvent(keys, new KeyboardState());
            yield return null;
            Time.timeScale = 1;
            yield return new WaitForSeconds(1);
            Assert.AreEqual(rest, mug.position);
            yield return Tap();
            yield return Tap();
            Assert.That(caption.text, Does.Not.Contain(Text("355")));
            yield return new WaitForSeconds(1.7f);
            Take("Grip-");
            Assert.Greater(Vector3.Distance(rest, mug.position), .1f);
            Assert.That(caption.text, Does.Contain(Text("355")));
            yield return Tap();
            Assert.That(caption.text, Does.Contain(Text("357")));
            yield return Tap();
            Assert.That(caption.text, Does.Contain(Text("quiet")));
            Assert.IsFalse(SaveSystem.Read(SceneLoader.Shore).Solved(StoryFactIds.SupperDone));
            yield return Tap(delay: 1.7f);
        }

        [UnityTest] public IEnumerator MinimalAndFull([ValueSource(nameof(Paths))] bool full)
        {
            var run=Evening();
            foreach(var fact in new[]{StoryFactIds.CrateFound,StoryFactIds.FlounderPhoto,StoryFactIds.LanternsLit,StoryFactIds.BoatReplied}) run.Solve(fact);
            SaveSystem.Write(run);
            yield return Menu(true);
            yield return Ready();
            var body=Object.FindAnyObjectByType<CabinPreview>().GetComponentInChildren<CharacterController>();
            void Set(float x,float z,float y=.035f) { body.enabled=false; body.transform.position=new Vector3(x,y,z); body.enabled=true; }
            Set(-1.95f,4);yield return null;yield return null;Take("Meal-");
            var language=full?"en":"ru";
            Localization.LocalizationService.SetLanguage(language,false);
            yield return null; yield return null;
            yield return PlayDinner(Object.FindAnyObjectByType<CabinPreview>(),language,full);
            Assert.True(SaveSystem.Read(SceneLoader.Shore).Solved(StoryFactIds.SupperDone));
            yield return NightToTitle(full);
        }

        IEnumerator NightToTitle(bool full)
        {
            var body=Object.FindAnyObjectByType<CabinPreview>().GetComponentInChildren<CharacterController>();
            if(full)
            {
                yield return WalkTo(-1.25f,1.52f);
                yield return WalkTo(-1.95f,1.65f);
                yield return WalkTo(-1.92f, 3.8f);
            }
            else yield return WalkTo(0,-1.1f);
            yield return Tap();yield return new WaitForSeconds(2.71f);
            for(int i=0;i<9;i++)
            {
                if(i==5){yield return new WaitForSeconds(.75f);Take(full?"Porch-":"Bed-"); yield return new WaitForSeconds(1.3f);}
                yield return Tap();
            }
            yield return WalkTo(.994f,-.87f);yield return null; Take("Chair-");yield return Tap();
            yield return new WaitForSeconds(4f); Take("Grass-"); yield return new WaitForSeconds(2.5f); Take("Dream-");
            for(int i=0;i<5;i++){yield return new WaitForSeconds(.55f);yield return Tap();}
            yield return new WaitForSeconds(2.9f);Take("Morning-");
            var saved=SaveSystem.Read(SceneLoader.Shore);
            Assert.IsTrue(saved.Solved(StoryFactIds.NightWindows));
            Assert.IsFalse(saved.swingPhotoRecorded);
            yield return Tap(); yield return new WaitForSeconds(2.28f); Take("Slippers-"); yield return new WaitForSeconds(1.31f);
            yield return WalkTo(-1.25f,1.52f);
            yield return WalkTo(-1.95f,1.65f);
            yield return WalkTo(-1.95f,3.8f);
            yield return WalkTo(-1.95f,9.52f);
            yield return WalkTo(-3.7f,9.44f);
            yield return Tap();yield return null;Take("Parting-");
            for(int i=0;i<13;i++) {if(i==5) Take("Key-");yield return Tap();}
            saved=SaveSystem.Read(SceneLoader.Shore);
            Assert.IsTrue(saved.Solved(StoryFactIds.MorningKeyGiven));
            Assert.IsTrue(saved.Solved("shore.bread_taken"));
            CollectionAssert.AreEquivalent(new[]{"BurnedLetter_Part1","ColdLighter","Key_ShoreGate"},saved.itemIds);
            yield return WalkTo(-1.95f,9.42f);
            yield return WalkTo(-1.95f,3.83f);
            yield return WalkTo(-5.65f,3.82f); yield return null;
            Assert.IsTrue(SaveSystem.Read(SceneLoader.Shore).Solved(StoryFactIds.TitleShown));
            yield return new WaitForSeconds(.65f); Take("Trail-");
            var ttl=GameObject.Find("MIST & ECHO"); Assert.IsNotNull(ttl);
            Assert.True(ttl.activeInHierarchy);
            Assert.Greater(ttl.GetComponent<TMPro.TMP_Text>().alpha,.9f);
            Time.captureDeltaTime=0;
            var end=Time.realtimeSinceStartup+35;
            while((SceneManager.GetSceneByName("Prologue_Cabin").isLoaded || SceneLoader.IsLoading) && Time.realtimeSinceStartup<end) yield return null;
            Assert.IsFalse(SceneManager.GetSceneByName("Prologue_Cabin").isLoaded);
            Assert.AreEqual(SceneLoader.Shore,SceneManager.GetActiveScene().name);
            Assert.IsTrue(Object.FindAnyObjectByType<QuestManager>().pocket.HasItem(GameStateManager.ShoreKey));
            yield return Menu(true);
            Assert.IsNull(Object.FindAnyObjectByType<PrologueRun>());
            Assert.IsTrue(Object.FindAnyObjectByType<QuestManager>().pocket.HasItem(GameStateManager.ShoreKey));
        }
        [UnityTest] public IEnumerator FreshGame_WalksToTitleWithoutRestoresOrTeleports()
        {
            yield return Menu();
            var wreck = Object.FindAnyObjectByType<PrologueShipwreckSequence>();
            Assert.IsNotNull(wreck);
            for(int i=0; i<880 && !Object.FindAnyObjectByType<CabinSequence>(); ++i)
            {
                if(wreck && wreck.Current==Beat.Cabin && wreck.Elapsed>34.3f && wreck.Elapsed<34.6f) Take("Wave-");
                if(wreck && wreck.Current==Beat.Shingle && wreck.Elapsed>2.9f && wreck.Elapsed<3.2f) Take("Shore-");
                yield return null;
            }
            yield return Ready();
            yield return WakeUp();
            Localization.LocalizationService.SetLanguage("ru",false);
            yield return LetterToLamps();
            // Look directly down the pier before stepping across the three plates.
            var mouse=InputSystem.AddDevice<Mouse>();
            var eyes=Object.FindAnyObjectByType<CabinPreview>().GetComponentInChildren<Camera>().transform;
            InputSystem.QueueDeltaStateEvent(mouse.delta,new Vector2(Mathf.DeltaAngle(eyes.eulerAngles.y,0)/.125f,0));
            yield return null; yield return null;
            foreach(float x in new[]{.745f,-.745f,0})
            {
                yield return WalkTo(3.9f+x,10.05f);
                yield return Tap();
            }
            yield return Tap(); yield return new WaitForSeconds(4.85f);
            Assert.True(SaveSystem.Read(SceneLoader.Shore).Solved(StoryFactIds.LanternsLit));
            yield return Tap(); yield return new WaitForSeconds(1); yield return Tap();
            yield return new WaitForSeconds(1); yield return Tap();
            yield return new WaitForSeconds(12);
            Assert.True(SaveSystem.Read(SceneLoader.Shore).Solved(StoryFactIds.BoatReplied));
            yield return WalkTo(-1.95f,9.52f);
            // Crossing the porch threshold locks movement and seats Rye at the table.
            var cabin=Object.FindAnyObjectByType<CabinPreview>();
            var body=cabin.GetComponentInChildren<CharacterController>();
            var view=cabin.GetComponentInChildren<Camera>().transform;
            Time.captureDeltaTime=.05f;
            for(int i=0;i<100 && !cabin.GetComponentInChildren<SupperTableLayout>();i++)
            {
                var dir=new Vector3(-1.95f,0,4)-body.transform.position;
                var angle=Mathf.DeltaAngle(view.eulerAngles.y,Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg);
                var key=Mathf.Abs(angle)<45?Key.W:Mathf.Abs(angle)>135?Key.S:angle>0?Key.D:Key.A;
                InputSystem.QueueStateEvent(keys,new KeyboardState(key));
                yield return null;
            }
            InputSystem.QueueStateEvent(keys,new KeyboardState());
            Time.captureDeltaTime=.2f;
            yield return null;
            Assert.IsNotNull(cabin.GetComponentInChildren<SupperTableLayout>(),"Could not re-enter cabin");
            yield return PlayDinner(cabin,"ru",false);
            yield return NightToTitle(false);
        }

        static readonly bool[] Paths = {false,true};

        [Test] public void MorningFollowsDreamWithoutRecordingGardenPhoto()
        {
            var state = new GameStateManager();
            state.Solve(StoryFactIds.SupperDone);
            state.Solve(StoryFactIds.NightWindows);
            Assert.AreEqual("night_complete",state.prologueStage);
            Assert.IsFalse(state.swingPhotoRecorded);
        }
    }
}
#endif
