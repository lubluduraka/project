#if UNITY_EDITOR
using MistAndEcho.Puzzles;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
namespace MistAndEcho.Tests.EditMode
{
    public sealed class Task27PhotoAlignmentEditModeTests
    {
        [TestCase(PhotoAlignmentPuzzle.Frame.Branch,false,false)]
        [TestCase(PhotoAlignmentPuzzle.Frame.Branch,true,false)]
        [TestCase(PhotoAlignmentPuzzle.Frame.Swallow,false,false)]
        [TestCase(PhotoAlignmentPuzzle.Frame.Swallow,true,true)]
        public void OnlyOneMatchingWindow(PhotoAlignmentPuzzle.Frame frame,bool flip,bool success)
        {
            Assert.AreEqual(success,PhotoAlignmentPuzzle.Match(frame,flip));
            var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Expansion/House/PF_PhotoAlignment.prefab");
            var puzzle=source.GetComponent<PhotoAlignmentPuzzle>();
            Assert.IsNotNull(puzzle.overlay);
            Assert.AreEqual("T_Photo_Ashwick_Full_Back",puzzle.view.reverse.texture.name);
        }
    }
}
#endif
