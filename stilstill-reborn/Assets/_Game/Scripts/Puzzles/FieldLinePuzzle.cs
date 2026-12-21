namespace MistAndEcho.Puzzles
{
    public static class FieldLinePuzzle
    {
        public static bool RoutesToOutput(int afterDitch, int afterCart, int afterRidge, int output)
        {
            const int source = 2;
            if (afterDitch != 4 - source) return false;
            int leftSwap = afterDitch == 3 ? 3 : 3 - afterDitch;
            return afterCart == leftSwap && afterRidge == 4 - afterCart &&
                output == afterRidge && output == 3;
        }

    }
}
