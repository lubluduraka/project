#if UNITY_EDITOR
using System.Collections;
using System.IO;
using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using MistAndEcho.Puzzles;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MistAndEcho.Tests.PlayMode
{
    public sealed class VisualLensCheck
    {
        private static IEnumerator Shot(string id)
        {
            yield return null;
            var cam = Camera.main;
            var last = cam.targetTexture;
            var buffer = RenderTexture.active;
            foreach (int h in new[] { 270,360 })
            {
                var rt = RenderTexture.GetTemporary(h*16/9,h,24,RenderTextureFormat.ARGB32);
                var img = new Texture2D(rt.width, h,TextureFormat.RGB24,false);
                try
                {
                    cam.targetTexture=rt; cam.Render();cam.Render();
                    RenderTexture.active=rt;
                    img.ReadPixels(new Rect(0,0,rt.width,h),0,0);
                    img.Apply();
                    var root=Application.temporaryCachePath;
                    File.WriteAllBytes(Path.Combine(root,"Bench-"+id+"-"+h+".png"),img.EncodeToPNG());
                }
                finally{cam.targetTexture=last;RenderTexture.active=buffer;RenderTexture.ReleaseTemporary(rt);Object.Destroy(img);}
            }
        }
        private static IEnumerator Finish(DialogueManager d)
        {
            var dl=d.CurrentSequence;
            Assert.IsNotNull(dl);
            int cap=dl.Lines.Count*3;
            while(d.CurrentSequence==dl && cap-->0){d.AdvanceOrComplete();yield return null;}
        }
        readonly UnityEngine.InputSystem.InputTestFixture devices = new();
        [SetUp]
        public void SetUpInput() => devices.Setup();

        [UnityTearDown]
        public IEnumerator UnloadRehearsal()
        {
            var scene = SceneManager.GetSceneByName("TASK24_SwingBench");
            if (scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
            devices.TearDown();
        }

        [UnityTest]
        public IEnumerator BenchViews()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Game/Dev/SwingBench/TASK24_SwingBench.unity",
                new LoadSceneParameters(LoadSceneMode.Additive));
            yield return null;yield return null;
            var b=Object.FindAnyObjectByType<SwingBench>();
            Assert.NotNull(b);
            yield return Shot("Idle");
            b.player.TriggerInteract();yield return null;
            yield return Shot("Jar");
            yield return Finish(b.dialogue);
            yield return Shot("Lift");
            yield return Finish(b.dialogue);
            b.swing.ChooseFirst(false);
            yield return new WaitForSeconds(.45f);
            yield return Shot("Released");
            yield return Finish(b.dialogue);
            yield return null;
            b.player.TriggerInteract();yield return null;
            Assert.AreEqual(SwingMemorySequence.Beat.Running,b.swing.Current);
            yield return Shot("Run");
            b.swing.AdvanceRun(10);
            yield return new WaitForSeconds(.43f);
            yield return Shot("Late");
            yield return Finish(b.dialogue);
            Assert.AreEqual(SwingMemorySequence.Beat.Done,b.swing.Current);
            yield return new WaitForSeconds(.77f);yield return Shot("Cold");
            b.Restart(); yield return null;
            b.player.TriggerInteract(); yield return null;
            yield return Finish(b.dialogue);yield return Finish(b.dialogue);
            Assert.IsTrue(b.swing.ChooseFirst(true));
            yield return new WaitForSeconds(.45f);yield return Shot("Held");
            yield return Finish(b.dialogue);yield return null;
            b.player.TriggerInteract(); yield return null;
            var cc=b.player.GetComponent<CharacterController>();cc.enabled=false;
            b.player.transform.position=b.swing.secondSeat.position;
            cc.enabled=true;Physics.SyncTransforms();
            b.swing.AdvanceRun(10);
            Assert.IsTrue(b.swing.Timer.Arrived);
            yield return new WaitForSeconds(.45f);yield return Shot("Together");
            yield return Finish(b.dialogue);
            Assert.AreEqual(SwingMemorySequence.Beat.Done,b.swing.Current);
        }
    }
}
#endif