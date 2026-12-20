#if UNITY_EDITOR
using MistAndEcho.Puzzles;
using NUnit.Framework;
namespace MistAndEcho.Tests.EditMode
{
    public sealed class Task25AtticEditModeTests
    {
        [Test]
        public void TwoShortRapsThenOneLong()
        {
            float[] duration = new float[3];
            int pulses=-1; bool last=false;
            for(int i=0;i<800;i++)
            {
                bool on=AtticShutterExperiment.Lift(i/100f)>.05f;
                if(on && !last)pulses++;
                if(on)duration[pulses]+=.01f;
                last=on;
            }
            Assert.AreEqual(2,pulses);
            Assert.AreEqual(duration[0],duration[1],.035f);
            Assert.Greater(duration[2],duration[0]*3);
        }
    }
}
#endif
