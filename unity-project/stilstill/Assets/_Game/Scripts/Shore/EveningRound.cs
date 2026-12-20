using MistAndEcho.Core;

namespace MistAndEcho.Shore
{
    // An unfinished plate combination resets on reload. Completed physical work persists.
    public sealed class EveningRound
    {
        public const string Oil="shore.kerosene", Returned="shore.crate_returned",
            Prepared="shore.lanterns_prepared", Wet="shore.wet_flint";
        readonly GameStateManager state;
        static readonly int[] Order = { 2, 0, 1 };
        public int Count { get; private set; }
        public bool Lit => state.Solved(StoryFactIds.LanternsLit);
        public bool Answered => state.Solved(StoryFactIds.BoatReplied);

        public EveningRound(GameStateManager progress)
        {
            state = progress;
            if (Lit) Count = 3;
        }

        public bool Raised(int index)
        {
            int position = System.Array.IndexOf(Order,index);
            return position>=0 && position<Count;
        }

        public bool Lift(int index)
        {
            if (Count==3 || !state.Solved(Prepared) || !state.Solved(Wet)) return false;
            bool correct = Order[Count] == index;
            Count = correct ? Count+1 : 0;
            return correct;
        }

        public bool Ignite() => Count==3 && state.Solve(StoryFactIds.LanternsLit);
        public bool Reply() => Lit && state.Solve(StoryFactIds.BoatReplied);
    }
}
