namespace Baghchal.Core
{
    /// <summary>
    /// Determines whether a position is already won by either side. Kept
    /// separate from MoveGenerator so win/loss rules can evolve (e.g. a
    /// repetition rule) without touching raw move enumeration.
    /// </summary>
    public static class WinConditionChecker
    {
        public static GameResult Evaluate(GameState state)
        {
            if (state.GoatsCaptured >= state.GoatsNeededToWin)
                return GameResult.TigerWin;

            if (!MoveGenerator.HasAnyLegalTigerMove(state))
                return GameResult.GoatWin;

            return GameResult.InProgress;
        }
    }
}
