using System.Collections.Generic;

namespace Baghchal.Core
{
    /// <summary>
    /// The single authoritative source of legal Baghchal moves. Nothing else
    /// in the engine invents a move; UI, AI, and tests all ask here.
    /// </summary>
    public static class MoveGenerator
    {
        public static List<Move> GenerateLegalMoves(GameState state)
        {
            var moves = new List<Move>();
            GenerateLegalMoves(state, moves);
            return moves;
        }

        /// <summary>
        /// Fills a caller-supplied list, clearing it first. Search reuses one
        /// list per depth rather than allocating at every node, which matters
        /// once it is visiting tens of thousands of positions per move.
        /// </summary>
        public static void GenerateLegalMoves(GameState state, List<Move> moves)
        {
            moves.Clear();
            if (state.Result != GameResult.InProgress)
                return;

            if (state.CurrentPlayer == Player.Goat)
            {
                if (state.Phase == GamePhase.Placement)
                    AddGoatPlacements(state, moves);
                else
                    AddGoatMoves(state, moves);
            }
            else
            {
                AddTigerMoves(state, moves);
            }
        }

        public static bool IsLegal(GameState state, Move move) => GenerateLegalMoves(state).Contains(move);

        /// <summary>
        /// True if any tiger on the board has a normal move or a capture
        /// available, independent of whose turn it currently is. Used for
        /// goat-win detection.
        /// </summary>
        public static bool HasAnyLegalTigerMove(GameState state)
        {
            for (int node = 0; node < BoardTopology.NodeCount; node++)
            {
                if (state[node] != PieceType.Tiger) continue;

                foreach (int neighbor in BoardTopology.Neighbors[node])
                {
                    if (state[neighbor] == PieceType.None)
                        return true;
                }

                foreach (var option in BoardTopology.CaptureOptions[node])
                {
                    if (state[option.Over] == PieceType.Goat && state[option.To] == PieceType.None)
                        return true;
                }
            }

            return false;
        }

        private static void AddGoatPlacements(GameState state, List<Move> moves)
        {
            for (int node = 0; node < BoardTopology.NodeCount; node++)
            {
                if (state[node] == PieceType.None)
                    moves.Add(Move.PlaceGoat(node));
            }
        }

        private static void AddGoatMoves(GameState state, List<Move> moves)
        {
            for (int node = 0; node < BoardTopology.NodeCount; node++)
            {
                if (state[node] != PieceType.Goat) continue;

                foreach (int neighbor in BoardTopology.Neighbors[node])
                {
                    if (state[neighbor] == PieceType.None)
                        moves.Add(Move.MoveGoat(node, neighbor));
                }
            }
        }

        private static void AddTigerMoves(GameState state, List<Move> moves)
        {
            for (int node = 0; node < BoardTopology.NodeCount; node++)
            {
                if (state[node] != PieceType.Tiger) continue;

                foreach (int neighbor in BoardTopology.Neighbors[node])
                {
                    if (state[neighbor] == PieceType.None)
                        moves.Add(Move.MoveTiger(node, neighbor));
                }

                foreach (var option in BoardTopology.CaptureOptions[node])
                {
                    if (state[option.Over] == PieceType.Goat && state[option.To] == PieceType.None)
                        moves.Add(Move.CaptureTiger(node, option.Over, option.To));
                }
            }
        }
    }
}
