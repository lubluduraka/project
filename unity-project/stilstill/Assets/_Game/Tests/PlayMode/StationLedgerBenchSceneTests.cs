#if UNITY_EDITOR
using System.Collections;
using MistAndEcho.Core;
using MistAndEcho.Localization;
using MistAndEcho.Puzzles;
using MistAndEcho.Narrative;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MistAndEcho.Tests.PlayMode
{
    public sealed class StationLedgerBenchSceneTests
    {
        [UnityTest]
        public IEnumerator BenchOpensLocalisedOrderAndRestoresUI()
        {
            const string path="Assets/_Game/Dev/StationLedgerBench/TASK30_StationLedgerBench.unity";
            var op=EditorSceneManager.LoadSceneAsyncInPlayMode(path,new LoadSceneParameters(LoadSceneMode.Additive));yield return op;
            var scene=SceneManager.GetSceneByPath(path);Assert.IsTrue(scene.isLoaded);
            try {
                StationLedgerBenchInput h=null;foreach(var o in scene.GetRootGameObjects())if(o.TryGetComponent(out h))break;
                Assert.IsNotNull(h);var s=h.stand;Assert.IsNotNull(s.standStrings);Assert.IsNotNull(s.GetComponent<BoxCollider>());
                foreach(var name in new[]{"Anchor","Seagull","Shell","Volna"}) Assert.IsNotNull(s.transform.Find("Folder_"+name));
                Assert.IsTrue(s.standStrings.TryGet("station.ledger.order28.back","ru",out var ru));StringAssert.Contains("сдачи",ru);
                Assert.IsTrue(s.standStrings.TryGet("station.ledger.order28.back","en",out var en));StringAssert.Contains("change",en);
                s.Interact(null);s.SelectFolder(StationLedgerStand.Folder.Volna);s.Flip();s.MoveToWindow(true);
                Assert.IsTrue(s.VisibleImprint);Assert.IsTrue(h.Session.Solved(StoryFactIds.Ledger));s.Close();
                Assert.IsFalse(UIOverlayGate.IsLocked(h.channel));
            }finally{SceneManager.UnloadSceneAsync(scene);}
            yield return null;
        }
    }
}
#endif
