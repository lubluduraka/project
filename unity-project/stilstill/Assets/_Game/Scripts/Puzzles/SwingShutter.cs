using MistAndEcho.Core;

namespace MistAndEcho.Puzzles
{
    // One instance per take; no static timer, saved countdown or implicit retry.
    public sealed class SwingShutter
    {
        public const double Delay = 10d;
        public const double CountAt = 8d;
        public double Elapsed { get; private set; }
        public bool Counted { get; private set; }
        public bool Arrived { get; private set; }
        public bool Fired => Elapsed >= Delay;
        public string Result => !Fired ? null : Arrived ? SwingPhotoStates.Together : SwingPhotoStates.Late;

        // Sample contact at the start of the active frame. A callback after the shutter cannot win.
        public void Step(float seconds, bool inSeat, bool blocked)
        {
            if (blocked || Fired || !float.IsFinite(seconds) || seconds <= 0) return;
            Arrived |= inSeat;
            double next = System.Math.Min(Delay, Elapsed + seconds);
            if (Delay - next < .000001d) next = Delay;
            else if (System.Math.Abs(next - CountAt) < .000001d) next = CountAt;
            if (!Arrived && Elapsed < CountAt && next >= CountAt) Counted = true;
            Elapsed = next;
        }

        public static string PhotoKey(GameStateManager progress) => progress?.swingPhotoState switch
        {
            SwingPhotoStates.Together => "T_Photo_Swing_Together",
            SwingPhotoStates.Late => "T_Photo_Swing_Late",
            _ => "T_Photo_Swing_Skipped"
        };
    }
}
