using MistAndEcho.Core;
using MistAndEcho.Puzzles;
using NUnit.Framework;

namespace MistAndEcho.Tests.EditMode
{
    public sealed class Task24SwingEchoEditModeTests
    {
        [TestCase(30)]
        [TestCase(50)]
        [TestCase(60)]
        [TestCase(120)]
        public void TimedOnTheSecondTakeOnly(int hz)
        {
            var clock = new SwingShutter();
            for (int i = 0; i < hz * 8 - 1; i++) clock.Step(1f / hz, false, false);
            Assert.IsFalse(clock.Counted);
            clock.Step(240, true, true);
            Assert.IsFalse(clock.Arrived || clock.Counted);
            clock.Step(1f / hz, false, false);
            Assert.IsTrue(clock.Counted);
            for (int i = 0; i < hz * 2 - 1; i++) clock.Step(1f / hz, false, false);
            Assert.IsFalse(clock.Fired);
            clock.Step(1f / hz, false, false);
            Assert.AreEqual(SwingPhotoStates.Late, clock.Result);
            clock.Step(1, true, false);
            Assert.AreEqual(SwingPhotoStates.Late, clock.Result);
        }

        [Test]
        public void LegacyImageAndJarStayIndependent()
        {
            var run = new GameStateManager();
            Assert.AreEqual("T_Photo_Swing_Skipped", SwingShutter.PhotoKey(run));
            run.Solve(StoryFactIds.SwingJar);
            Assert.IsTrue(run.swingJarMemory);
            Assert.IsFalse(run.swingPhotoRecorded);
            Assert.IsTrue(run.RecordSwingPhoto(SwingPhotoStates.Missed));
            Assert.IsFalse(run.RecordSwingPhoto(SwingPhotoStates.Together));
            Assert.AreEqual("T_Photo_Swing_Skipped", SwingShutter.PhotoKey(run));
        }

        [Test]
        public void ContactBeforeAndAfterEightSeconds()
        {
            var early = new SwingShutter();
            early.Step(6, false, false);
            early.Step(.2f, true, false);
            early.Step(5, false, false);
            Assert.IsFalse(early.Counted);
            Assert.AreEqual(SwingPhotoStates.Together, early.Result);
            var lateRunner = new SwingShutter();
            lateRunner.Step(9.98f, false, false);
            Assert.IsTrue(lateRunner.Counted);
            lateRunner.Step(.03f, true, false);
            Assert.AreEqual(SwingPhotoStates.Together, lateRunner.Result);
        }
    }
}
