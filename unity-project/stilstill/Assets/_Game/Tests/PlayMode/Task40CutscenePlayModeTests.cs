#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using MistAndEcho.Shore;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MistAndEcho.Tests.PlayMode
{
    public sealed class Task40CutscenePlayModeTests
    {
        static readonly string[] Languages = { "RU", "EN" };
        readonly InputTestFixture input = new();
        Keyboard keyboard;
        Scene previous, empty;
        float delta, scale, volume;
        bool paused;

        [SetUp]
        public void SetUp()
        {
            input.Setup();
            keyboard = InputSystem.AddDevice<Keyboard>();
            previous = SceneManager.GetActiveScene();
            empty = SceneManager.CreateScene("Empty prologue preview");
            SceneManager.SetActiveScene(empty);
            delta = Time.captureDeltaTime;
            scale = Time.timeScale;
            paused = AudioListener.pause;
            volume = AudioListener.volume;
            Time.timeScale = 1;
            Time.captureDeltaTime = .2f;
            AudioListener.volume = 0;
        }

        [UnityTearDown]
        public IEnumerator Clean()
        {
            SceneManager.SetActiveScene(previous);
            var location = SceneManager.GetSceneByName("Prologue_Cabin");
            if (location.isLoaded) yield return SceneManager.UnloadSceneAsync(location);
            yield return SceneManager.UnloadSceneAsync(empty);
            Time.captureDeltaTime = delta;
            Time.timeScale = scale;
            AudioListener.pause = paused;
            AudioListener.volume = volume;
            input.TearDown();
        }

        IEnumerator Tap(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        [UnityTest]
        public IEnumerator CabinLocation_DirectPlayAllowsLookingAndReachingPorch()
        {
            // In the Editor an opened scene becomes active before Start, as opposed to a preloaded location.
            var mouse=InputSystem.AddDevice<Mouse>();
            var scene=EditorSceneManager.LoadSceneInPlayMode("Assets/_Game/Scenes/Prologue_Cabin.unity",
                new LoadSceneParameters(LoadSceneMode.Additive));
            while (!scene.isLoaded) yield return null;
            SceneManager.SetActiveScene(scene);
            yield return null;
            var room=scene.GetRootGameObjects()[0].GetComponent<CabinPreview>();
            Assert.IsNotNull(room);
            var sequence=room.GetComponent<CabinSequence>();
            Assert.IsNotNull(sequence);
            var view=room.GetComponentInChildren<Camera>().transform;
            for (int i=0;i<3;i++) sequence.Tick(4);
            yield return null;
            var heading=view.forward;
            InputSystem.QueueDeltaStateEvent(mouse.delta,new Vector2(640,0));
            yield return null;
            yield return null;
            Assert.That(Vector3.Angle(heading,view.forward),Is.InRange(8f,15f));
            for (int i=0;i<8;i++) sequence.Advance();
            sequence.Choose(false);
            for (int i=0;i<6;i++) sequence.Advance();
            sequence.Tick(2);
            yield return null;
            var player=room.GetComponentInChildren<CharacterController>();
            player.enabled=false;
            player.transform.position=new(-1.95f,.045f,1.95f);
            player.enabled=true;
            Time.captureDeltaTime=1f/60;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W));
            for(int i=0;i<182 && player.transform.position.z<3.94f;i++) yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return null;
            Assert.That(player.transform.position.z,Is.InRange(3.9f,4.65f));
            var rain=room.transform.Find("Rain").GetComponentsInChildren<ParticleSystem>();
            Assert.IsNotEmpty(rain);
            foreach(var emitter in rain)
            {
                var p=emitter.transform.position;
                var area=emitter.shape.scale;
                Assert.IsTrue(p.z-area.y*.5f>3 || Mathf.Abs(p.x)-area.x*.5f>3);
            }
            var date=room.transform.Find("April").GetComponent<TMP_Text>();
            Assert.AreEqual("17 Апреля",date.text);
            var before=view.forward;
            InputSystem.QueueDeltaStateEvent(mouse.delta,new Vector2(640,0));
            yield return null;
            yield return null;
            Assert.Greater(Vector3.Angle(before,view.forward),50);
            player.enabled=false;
            player.transform.position=new(.52f,.06f,3.55f);
            player.enabled=true;
            InputSystem.QueueDeltaStateEvent(mouse.delta,new Vector2(800,-160));
            yield return null;
            yield return null;
            Assert.Less(view.forward.z,-.85f);
            yield return Tap(Key.E);
            Assert.AreEqual(CabinPhase.Walking,sequence.Phase,"Cannot inspect the lighter through the wall");
        }

        static void Readable(CabinPreview room,string path)
        {
            var text=room.transform.Find(path).GetComponent<TMP_Text>();
            Assert.IsTrue(text.isActiveAndEnabled,path);
            text.ForceMeshUpdate();
            Assert.IsFalse(text.isTextOverflowing,path);
            Assert.Greater(text.textInfo.characterCount,10);
            var camera=room.GetComponentInChildren<Camera>();
            Assert.Greater(Vector3.Dot(text.transform.forward,camera.transform.forward),.85f);
            var corners=new Vector3[4];
            text.rectTransform.GetWorldCorners(corners);
            foreach (var corner in corners)
            {
                var p=camera.WorldToViewportPoint(corner);
                Assert.Greater(p.z,camera.nearClipPlane,path);
                Assert.That(p.x,Is.InRange(.02f,.98f),path);
                Assert.That(p.y,Is.InRange(.19f,.99f),path);
            }
        }

        readonly List<Vector3> samples=new();
        MeshFilter[] hands;

        void CheckBlade(Transform room)
        {
            var knife=room.Find("Peeling knife");
            var potato=room.Find("Rye’s first potato");
            var tip=knife.TransformPoint(.119f,0,.01f);
            float nearest=float.MaxValue;
            potato.GetComponent<MeshFilter>().sharedMesh.GetVertices(samples);
            foreach (var vertex in samples)
                nearest=Mathf.Min(nearest,Vector3.Distance(tip,potato.TransformPoint(vertex)));
            Assert.Less(nearest,.0045f,"Cutting edge lifted off skin");
            ClearOfBlade(knife);
        }

        void ClearOfBlade(Transform knife)
        {
            var board=knife.parent.Find("Breadboard").GetComponent<Renderer>().bounds;
            float end=knife.Find("Steel").GetComponent<MeshFilter>().sharedMesh.bounds.max.x;
            foreach (var palm in hands)
            {
                var m=knife.worldToLocalMatrix*palm.transform.localToWorldMatrix;
                palm.sharedMesh.GetVertices(samples);
                foreach (var vertex in samples)
                {
                    if (board.Contains(palm.transform.TransformPoint(vertex)+Vector3.up*.0005f))
                        Assert.Fail(palm.name+" sank into the cutting board");
                    var p=m.MultiplyPoint3x4(vertex);
                    if (p.x>.05f && p.x<end && Mathf.Abs(p.y)<.0025f && Mathf.Abs(p.z)<.014f)
                        Assert.Fail(knife.name+" at "+knife.position.ToString("F4")+" "+palm.name+" crossed the cutting plane at "+p.ToString("F4"));
                }
            }
        }

        [UnityTest]
        public IEnumerator RescueThroughSupper_KeepsCameraAndRestoresLanguage([ValueSource(nameof(Languages))] string previewLanguage)
        {
            var language = LocalizationService.CurrentLanguage;
            var table = LocalizationService.ActiveStringTable;
            Assert.True(EditorApplication.ExecuteMenuItem("Tools/Mist & Echo/Prologue/Play 38-40 " + previewLanguage));
            var wreck = Object.FindAnyObjectByType<PrologueShipwreckSequence>();
            Assert.IsNotNull(wreck);
            Assert.AreEqual(previewLanguage.ToLowerInvariant(), LocalizationService.CurrentLanguage);
            for (int i = 0; i < 640 && wreck && wreck.isActiveAndEnabled; ++i)
            {
                yield return null;
                if(i==128)
                {
                    var preloaded=SceneManager.GetSceneByName("Prologue_Cabin");
                    Assert.True(preloaded.isLoaded);
                    Assert.False(preloaded.GetRootGameObjects()[0].activeSelf);
                }
                Assert.AreEqual(1, Camera.allCamerasCount, "Expected continuous camera coverage");
            }
            var room = Object.FindAnyObjectByType<CabinPreview>();
            Assert.IsNotNull(room);
            Assert.AreEqual("Prologue_Cabin",room.gameObject.scene.name);
            var sequence = room.GetComponent<CabinSequence>();
            for (int i = 0; i < 80 && sequence.Phase != CabinPhase.Conversation; ++i)
                yield return null;
            Assert.AreEqual(CabinPhase.Conversation, sequence.Phase);
            for (int i = 0; i < 8; ++i) yield return Tap(Key.E);
            Assert.AreEqual(CabinPhase.Choice, sequence.Phase);
            yield return Tap(Key.Digit2);
            for (int i = 0; i < 6; ++i) yield return Tap(Key.E);
            for (int i = 0; i < 16 && sequence.Phase != CabinPhase.Walking; ++i)
                yield return null;
            Assert.AreEqual(CabinPhase.Walking, sequence.Phase);
            yield return Tap(Key.F);
            Assert.True(sequence.enabled, "Supper must wait for the letter");
            sequence.Inspect(CabinObject.Letter);
            yield return new WaitForSeconds(.95f);
            Readable(room,"Burned fragment/Letter ink");
            yield return Tap(Key.E);
            Assert.AreEqual("back",sequence.Line);
            Assert.IsNull(room.GetComponentInChildren<NoteReaderUI>(true));
            for (int i = 0; i < 3; ++i) yield return Tap(Key.E);
            Assert.True(sequence.EveningReady);
            Time.captureDeltaTime=1f/60;
            yield return Tap(Key.F);
            Assert.False(sequence.enabled);

            hands=System.Array.FindAll(room.GetComponentsInChildren<MeshFilter>(),
                f=>f.name is "Palm L" or "Palm R" or "Fisherman • right hand" or "Fisherman • left hand");
            Assert.AreEqual(4,hands.Length);
            var details=room.GetComponentsInChildren<MeshFilter>();
            var neck=System.Array.Find(room.GetComponentsInChildren<Transform>(),t=>t.name=="Neck");
            Assert.IsNotNull(neck);
            foreach(var name in new[]{"WatchCap","SeaBeard","Whiskers"})
            {
                var part=System.Array.Find(details,f=>f.name==name);
                Assert.IsNotNull(part,name);
                Assert.True(part.transform.IsChildOf(neck),name+" must follow the head");
                Assert.That(Vector3.Distance(part.GetComponent<Renderer>().bounds.center,neck.position),Is.LessThan(.33f));
            }
            var cap=System.Array.Find(details,f=>f.name=="WatchCap");
            Assert.IsTrue(cap.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0),"Missing knit coordinates");
            foreach(var name in new[]{"StoveDoor","Tackle","ClockFace","Burner","LampCage","Watch binding","Radio grille","Button"})
                Assert.IsTrue(System.Array.Exists(details,f=>f.name==name && f.sharedMesh!=null),name);
            var caption = room.transform.Find("Cabin UI/Caption/Text").GetComponent<TMP_Text>();
            var eye = room.GetComponentInChildren<Camera>();
            string[] lines = {
                "peel", "trade", "pot", "ankle", "roof", "stones", "debt", "price", "button",
                "deal", "help", "call", "son", "fog", "path", "fall", "knock", "book", "log", "chart",
                "window", "hull", "print", "half", "wet"
            };
            foreach (var line in lines)
            {
                if(line=="peel")
                    for (int i=0;i<190;i++)
                    {
                        yield return null;
                        CheckBlade(room.transform);
                    }
                if(line=="trade")
                {
                    var leftPalm=System.Array.Find(hands,h=>h.name=="Palm L").transform;
                    var rightPalm=System.Array.Find(hands,h=>h.name=="Palm R").transform;
                    var offered=room.transform.Find("Paring knife");
                    var forearms=System.Array.FindAll(leftPalm.parent.GetComponentsInChildren<MeshFilter>(),
                        m=>m.name=="Forearm");
                    Assert.AreEqual(2,forearms.Length);
                    var lastLeft=leftPalm.rotation;
                    var lastRight=rightPalm.rotation;
                    for (int i=0;i<263;i++)
                    {
                        yield return null;
                        // Arms are created right then left; the sleeve's local +Y runs elbow to cuff.
                        Assert.Less(Vector3.Angle(forearms[0].transform.up,rightPalm.forward),24.1f,"Right wrist kink");
                        Assert.Less(Vector3.Angle(forearms[1].transform.up,leftPalm.forward),24.1f,"Left wrist kink");
                        Assert.Less(Quaternion.Angle(lastLeft,leftPalm.rotation),6f,"Left wrist snapped");
                        Assert.Less(Quaternion.Angle(lastRight,rightPalm.rotation),6f,"Right wrist snapped");
                        lastLeft=leftPalm.rotation;
                        lastRight=rightPalm.rotation;
                        if (i>90)
                        {
                            Assert.Greater(Vector3.Distance(leftPalm.position,rightPalm.position),.18f);
                            Assert.Greater(Vector3.Dot(rightPalm.forward,Vector3.forward),.65f,"Hand twisted across the forearm");
                        }
                        if (i>=154 && i<=166)
                        {
                            Assert.AreEqual(.855f,offered.position.y,.002f,"Pause on the offered knife");
                            foreach (var hand in hands)
                                Assert.Greater(Vector3.Distance(hand.transform.position,offered.position),.14f);
                        }
                        if (i==224) Assert.Greater(offered.position.y,.93f,"Knife was not picked up");
                        ClearOfBlade(room.transform.Find("Peeling knife"));
                        ClearOfBlade(room.transform.Find("Paring knife"));
                    }
                    Time.captureDeltaTime=.2f;
                }
                if(line is "pot" or "stones")
                {
                    var pot=room.transform.Find("Iron cooking pot");
                    var handle=pot.Find("Wood grip");
                    var hand=System.Array.Find(hands,m=>m.name=="Fisherman • left hand");
                    var sleeves=System.Array.FindAll(hand.transform.parent.GetComponentsInChildren<MeshFilter>(),
                        m=>m.name is "Forearm" or "Ribbed cuff");
                    Assert.IsNotEmpty(sleeves);
                    bool carrying=false;
                    Time.captureDeltaTime=1f/60;
                    for(int i=0;i<248;i++)
                    {
                        yield return null;
                        if(pot.position.y<.904f) continue;
                        carrying=true;
                        var m=pot.worldToLocalMatrix*hand.transform.localToWorldMatrix;
                        hand.sharedMesh.GetVertices(samples);
                        float nearest=float.MaxValue;
                        foreach(var p in samples)
                        {
                            var v=m.MultiplyPoint3x4(p)-handle.localPosition;
                            if(Mathf.Abs(v.z)>.048f) continue;
                            nearest=Mathf.Min(nearest,Mathf.Sqrt(v.x*v.x+v.y*v.y));
                        }
                        Assert.That(nearest,Is.InRange(.01445f,.0155f),"Keep the hand against the grip");
                        foreach(var part in sleeves)
                        {
                            var toPot=pot.worldToLocalMatrix*part.transform.localToWorldMatrix;
                            part.sharedMesh.GetVertices(samples);
                            foreach(var p in samples)
                            {
                                var v=toPot.MultiplyPoint3x4(p);
                                if(v.y>.22f || v.y<0 || v.x*v.x+v.z*v.z>.146f*.146f) continue;
                                Assert.Fail(part.name+" crossed the rim "+v.ToString("F4")+" on "+line+" frame "+i);
                            }
                        }
                    }
                    Assert.IsTrue(carrying);
                    if(line=="stones") Assert.AreEqual(.903f,pot.position.y,.001f);
                    Time.captureDeltaTime=.2f;
                }
                if(line=="print")
                {
                    var book=room.transform.Find("Watch log");
                    var cover=book.Find("Hinge/Front board");
                    var photo=room.transform.Find("The portrait");
                    Time.captureDeltaTime=1f/60;
                    bool betweenPages=false, free=false;
                    for(int i=0;i<80;i++)
                    {
                        yield return null;
                        Vector3 corner=photo.TransformPoint(-.087f,0,0);
                        Vector3 local=book.InverseTransformPoint(corner);
                        if (local.x>.12f) { free=true; continue; }
                        Assert.IsFalse(free,"The trailing edge went back into the book");
                        Assert.Greater(local.y,.015f,"The print sank into the pages");
                        Assert.Less(cover.InverseTransformPoint(corner).y,.012f,"The print cut through the cover");
                        betweenPages=true;
                    }
                    Assert.IsTrue(betweenPages && free);
                    Time.captureDeltaTime=.2f;
                }
                if(line=="half")
                {
                    yield return new WaitForSeconds(.8f);
                    caption.ForceMeshUpdate();
                    for(int i=0;i<caption.textInfo.characterCount;i++)
                    {
                        var ch=caption.textInfo.characterInfo[i];
                        if(ch.isVisible) Assert.Zero(ch.color.a,"Next appeared before the photograph finished turning");
                    }
                }
                yield return new WaitForSeconds(4);
                if(line=="log") Readable(room,"Watch log/The last legible entry");
                Assert.True(eye.isActiveAndEnabled);
                Assert.Less(eye.transform.position.sqrMagnitude, 2500f);
                Assert.True(caption.isActiveAndEnabled);
                caption.ForceMeshUpdate();
                Assert.False(caption.isTextOverflowing, line);
                var expected = LocalizationService.GetText("supper." + line);
                Assert.IsNotEmpty(expected);
                Assert.AreNotEqual("supper." + line, expected);
                if (line == "half")
                {
                    var print = room.transform.Find("The portrait");
                    var ink = print.GetComponentsInChildren<TextMeshPro>();
                    Assert.That(ink, Has.Length.EqualTo(2));
                    Assert.AreEqual(expected, ink[1].text);
                    foreach(var text in ink)
                    {
                        text.ForceMeshUpdate();
                        Assert.IsFalse(text.isTextOverflowing);
                    }
                    Assert.Greater(Vector3.Dot(print.forward, -eye.transform.forward), .85f);
                    var grip=room.transform.Find("Pinch");
                    var hand=grip.GetComponent<MeshFilter>().sharedMesh;
                    float back=float.PositiveInfinity,front=float.PositiveInfinity;
                    foreach(var vertex in hand.vertices)
                    {
                        var v=print.InverseTransformPoint(grip.TransformPoint(vertex));
                        if (v.y<-.066f || Mathf.Abs(v.x)>.087f) continue;
                        if(v.z<0) front=Mathf.Min(front,-v.z);
                        else back=Mathf.Min(back,v.z);
                    }
                    Assert.That(front,Is.InRange(.00065f,.0029f),"Thumb contact");
                    Assert.That(back,Is.InRange(.00065f,.0029f),"Index contact");
                }
                else StringAssert.Contains(expected, caption.text);
                if (line == "chart")
                {
                    var holes = System.Array.FindAll(room.GetComponentsInChildren<Transform>(), x => x.name == "Pinhole");
                    Assert.AreEqual(3, holes.Length);
                    foreach (var hole in holes)
                    {
                        Vector3 p = eye.WorldToViewportPoint(hole.position);
                        Assert.Greater(p.z, eye.nearClipPlane);
                        Assert.That(p.x, Is.InRange(.2f,.8f));
                        Assert.That(p.y, Is.InRange(.3f,.9f));
                    }
                }
                if (line == "print")
                {
                    var photo = room.transform.Find("The portrait/Flounder").GetComponent<Renderer>();
                    Assert.AreEqual("MistAndEcho/Prologue/SilverPrint",photo.sharedMaterial.shader.name);
                    Assert.Greater(photo.GetComponent<MeshFilter>().sharedMesh.vertexCount,10000);
                    Assert.IsTrue(photo.sharedMaterial.shader.isSupported);
                }
                yield return Tap(Key.E);
            }
            yield return null;
            for (int i=0; i<30 && room; i++) yield return null;
            Assert.True(room == null);
            Assert.AreEqual(language, LocalizationService.CurrentLanguage);
            Assert.AreSame(table, LocalizationService.ActiveStringTable);
        }
    }
}
#endif
