using Baghchal.Core;

namespace Baghchal.AI
{
    /// <summary>
    /// Scores a position from the tiger's point of view: positive favours
    /// tigers, negative favours goats. Hand-tuned rather than learned — the
    /// terms encode the handful of ideas that decide most Baghchal games.
    /// </summary>
    public static class PositionEvaluator
    {
        public const int TigerWinScore = 100_000;
        public const int GoatWinScore = -100_000;

        private const int PerGoatCaptured = 300;

        /// <summary>Each move a tiger has available.</summary>
        private const int PerTigerMove = 6;

        /// <summary>Extra penalty for a tiger with nothing to do — goats win by making all four immobile.</summary>
        private const int PerTrappedTiger = -140;

        /// <summary>A goat that could be jumped right now is close to being lost outright.</summary>
        private const int PerThreatenedGoat = 55;

        /// <summary>Occupying a well-connected node is worth more than a corner.</summary>
        private const int PerTigerConnection = 3;
        private const int PerGoatConnection = -2;

        /// <summary>Goats standing next to each other cover one another against jumps.</summary>
        private const int PerGoatSupport = -4;

        public static int Evaluate(GameState state)
        {
            if (state.Result == GameResult.TigerWin) return TigerWinScore;
            if (state.Result == GameResult.GoatWin) return GoatWinScore;

            int score = state.GoatsCaptured * PerGoatCaptured;

            for (int node = 0; node < BoardTopology.NodeCount; node++)
            {
                PieceType piece = state[node];
                if (piece == PieceType.None) continue;

                var neighbors = BoardTopology.Neighbors[node];

                if (piece == PieceType.Tiger)
                {
                    int moveCount = 0;

                    foreach (int neighbor in neighbors)
                        if (state[neighbor] == PieceType.None) moveCount++;

                    foreach (var option in BoardTopology.CaptureOptions[node])
                    {
                        if (state[option.Over] == PieceType.Goat && state[option.To] == PieceType.None)
                        {
                            moveCount++;
                            score += PerThreatenedGoat;
                        }
                    }

                    score += moveCount * PerTigerMove;
                    if (moveCount == 0) score += PerTrappedTiger;
                    score += neighbors.Count * PerTigerConnection;
                }
                else
                {
                    score += neighbors.Count * PerGoatConnection;

                    foreach (int neighbor in neighbors)
                        if (state[neighbor] == PieceType.Goat) score += PerGoatSupport;
                }
            }

            return score;
        }
    }
}
