#if UNITY_EDITOR
using MistAndEcho.Core;
using MistAndEcho.Puzzles;
using NUnit.Framework;

namespace MistAndEcho.Tests.EditMode
{
    public sealed class Task45CellarEditModeTests
    {
        [Test]
        public void SavedStepsDoNotRepeatOrResetTheWater()
        {
            var s=new GameStateManager();
            Assert.AreEqual(6,CellarPumpPuzzle.SavedWater(s));
            s.Solve(CellarPumpPuzzle.Closed);
            Assert.AreEqual(6,CellarPumpPuzzle.SavedWater(s));
            s.Solve(CellarPumpPuzzle.Steps);
            Assert.AreEqual(3,CellarPumpPuzzle.SavedWater(s));
            s.Solve(StoryFactIds.CellarDrained);
            Assert.AreEqual(1,CellarPumpPuzzle.SavedWater(s));
        }
    }
}
#endif
