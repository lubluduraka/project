#if UNITY_EDITOR
using System.Collections;
using MistAndEcho.Core;
using MistAndEcho.Narrative;
using MistAndEcho.Puzzles;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace MistAndEcho.Tests.PlayMode
{
    public sealed class Task30StationLedgerHandoffTests : EpisodeFixture
    {
        [UnityTest]
        public IEnumerator FalseFoldersLightAndCancelAreIndependentOfTheEbb()
        {
            var s=root.AddComponent<StationLedgerStand>();s.Bind(state,overlay);int n=0;s.onFirstRead.AddListener(()=>n++);
            for(int i=0;i<3;i++){s.Interact(null);s.SelectFolder((StationLedgerStand.Folder)i);s.Flip();s.MoveToWindow(true);
                Assert.IsFalse(s.VisibleImprint);s.Close();Assert.IsFalse(UIOverlayGate.IsLocked(overlay));yield return null;}
            s.Open();s.SelectFolder(StationLedgerStand.Folder.Volna);s.MoveToWindow(true);
            Assert.IsFalse(s.VisibleImprint);s.Flip();Assert.IsFalse(s.VisibleImprint);s.MoveToWindow(true);
            Assert.IsTrue(s.VisibleImprint);s.MoveToWindow(false);s.MoveToWindow(true);Assert.AreEqual(1,n);
            Assert.IsTrue(state.Solved(StoryFactIds.Ledger));Assert.IsFalse(state.Solved(StoryFactIds.Ebb));s.enabled=false;
            Assert.IsFalse(UIOverlayGate.IsLocked(overlay));
        }
        [Test] public void KeeperCopyAfterBypassNeverRewritesStationHistory()
        {
            state.Solve(StoryFactIds.Ebb);var s=root.AddComponent<StationLedgerStand>();s.keeperCopy=true;s.Bind(state,overlay);
            Assert.IsTrue(s.Open());s.SelectFolder(StationLedgerStand.Folder.Anchor);s.Flip();s.MoveToWindow(true);
            Assert.IsTrue(s.VisibleImprint);Assert.IsFalse(state.Solved(StoryFactIds.Ledger));Assert.IsTrue(state.Solved(StoryFactIds.Ebb));
        }
    }
}
#endif
