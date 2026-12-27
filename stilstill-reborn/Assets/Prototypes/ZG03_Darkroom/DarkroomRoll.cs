using System;

namespace Veil.Darkroom
{
    public enum PrintStage { Empty, Exposed, Developing, Ready, Collected }
    public enum Station { Reference, Lamp, FilmA, FilmB, FilmC, Ring, Frame, Tray, Exit }

    [Serializable]
    public sealed class DarkroomRoll
    {
        public const string Id = "idea.zg03.solved";
        public const float Seconds = 3f;
        public bool closed, safeLight, remembered, inspected;
        public int negative, print, focus = 1;
        public PrintStage stage;
        public float elapsed;
        public string solved = "";

        public bool Expose(bool echo)
        {
            if (stage != PrintStage.Empty || !closed || !safeLight || !echo ||
                negative < 1 || negative > 3 || focus != 4) return false;
            print = negative; // A physical sheet no longer follows the negative or Q.
            stage = PrintStage.Exposed;
            return true;
        }

        public bool StartBath()
        {
            if (stage != PrintStage.Exposed) return false;
            stage = PrintStage.Developing;
            elapsed = 0;
            return true;
        }

        public void Advance(float dt)
        {
            if (stage != PrintStage.Developing) return;
            elapsed = Math.Min(Seconds, elapsed + dt);
            if (elapsed >= Seconds) stage = PrintStage.Ready;
        }

        public bool Discard()
        {
            if (stage != PrintStage.Ready || print == 2) return false;
            stage = PrintStage.Empty;
            print = negative = 0;
            elapsed = 0;
            return true;
        }

        public bool Inspect(bool echo)
        {
            if (stage != PrintStage.Ready || print != 2 || !echo) return false;
            inspected = true;
            return true;
        }

        public bool Take(bool echo)
        {
            if (!inspected || echo || stage != PrintStage.Ready || print != 2) return false;
            stage = PrintStage.Collected;
            solved = Id;
            return true;
        }

        public bool Valid()
        {
            if (negative < 0 || negative > 3 || focus < 1 || focus > 5 ||
                !Enum.IsDefined(typeof(PrintStage), stage)) return false;
            if (stage == PrintStage.Empty ? print != 0 : (print < 1 || print > 3 || negative != print)) return false;
            if (inspected && (print != 2 || stage < PrintStage.Ready)) return false;
            return stage == PrintStage.Collected ? inspected && solved == Id : string.IsNullOrEmpty(solved);
        }
    }
}
