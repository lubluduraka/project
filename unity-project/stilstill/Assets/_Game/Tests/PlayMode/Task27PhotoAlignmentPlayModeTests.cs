#if UNITY_EDITOR
using System.Collections;
using MistAndEcho.Narrative;
using MistAndEcho.Puzzles;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace MistAndEcho.Tests.PlayMode
{
    public sealed class Task27PhotoAlignmentPlayModeTests:EpisodeFixture
    {
        [UnityTest]
        public IEnumerator NoHalfOrChildPhotoCanOpenThenWrongViewEscapeAndExactlyOneSuccess()
        {
            var asset=Read<GameObject>("Prefabs/Expansion/House/PF_PhotoAlignment.prefab");
            var puzzle=Object.Instantiate(asset,root.transform).GetComponent<PhotoAlignmentPuzzle>();
            puzzle.Bind(state,pocket,overlay);
            int count=0;puzzle.onAligned.AddListener(()=>count++);
            state.RecordSwingPhoto("Together");Assert.IsFalse(puzzle.Open());
            pocket.AddItem(Item("Photo_Ashwick_A"));Assert.IsFalse(puzzle.Open());
            pocket.AddItem(Item("Photo_Ashwick_B"));Assert.IsTrue(puzzle.Open());
            yield return null;
            Assert.IsTrue(puzzle.OnTop);Assert.IsFalse(puzzle.Align());
            puzzle.Flip();Assert.IsFalse(puzzle.Align());puzzle.Close();
            Assert.IsFalse(UIOverlayGate.IsLocked(overlay));Assert.IsTrue(puzzle.Open());
            puzzle.Choose(PhotoAlignmentPuzzle.Frame.Swallow);
            Assert.IsFalse(puzzle.Align());Assert.AreEqual("ep27.window",puzzle.Message);
            puzzle.Flip();puzzle.Hint();Assert.IsFalse(puzzle.IsSolved);
            Assert.IsTrue(puzzle.Align());Assert.AreEqual(1,count);
            Assert.IsTrue(puzzle.Open());Assert.IsFalse(puzzle.Align());
            puzzle.gameObject.SetActive(false);
            Assert.IsFalse(UIOverlayGate.IsLocked(overlay));
            Assert.AreEqual(1,count);CollectionAssert.AreEqual(new[]{"Photo_Ashwick_Full"},pocket.ExportIds());
        }
    }
}
#endif
