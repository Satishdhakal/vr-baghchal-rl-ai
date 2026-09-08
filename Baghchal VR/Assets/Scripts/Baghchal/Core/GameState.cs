using System;

namespace Baghchal.Core
{
    /// <summary>
    /// Complete, self-contained Baghchal position: board contents, goats
    /// remaining to place, goats captured, whose turn it is, and the result.
    /// No references to Unity objects, so it can be cloned and simulated
    /// many times over for MCTS.
    /// </summary>
    public sealed class GameState
    {
        public const int TotalGoats = 20;

        /// <summary>Standard Baghchal: tigers win at five captured goats.</summary>
        public const int DefaultGoatsNeededToWin = 5;

        private readonly PieceType[] _board;

        public int GoatsToPlace { get; private set; }
        public int GoatsCaptured { get; private set; }
        public Player CurrentPlayer { get; private set; }
        public GameResult Result { get; private set; }

        /// <summary>
        /// How many goats the tigers must capture to win. Carried on the state
        /// rather than being a global constant so it stays deterministic
        /// through Clone, and so the rule can be varied per game.
        /// </summary>
        public int GoatsNeededToWin { get; private set; }

        public GamePhase Phase => GoatsToPlace > 0 ? GamePhase.Placement : GamePhase.Movement;

        public PieceType this[int node] => _board[node];

        /// <summary>
        /// Zobrist hash of this position, maintained incrementally as moves are
        /// applied and undone. Equal hashes mean equal positions (barring the
        /// vanishingly rare collision), which is what the transposition table
        /// and repetition detection rely on.
        /// </summary>
        public ulong Hash { get; private set; }

        private GameState(PieceType[] board, int goatsToPlace, int goatsCaptured, Player currentPlayer, GameResult result, int goatsNeededToWin)
        {
            _board = board;
            GoatsToPlace = goatsToPlace;
            GoatsCaptured = goatsCaptured;
            CurrentPlayer = currentPlayer;
            Result = result;
            GoatsNeededToWin = goatsNeededToWin;
            Hash = Zobrist.Compute(this);
        }

        public static GameState CreateInitial(int goatsNeededToWin = DefaultGoatsNeededToWin)
        {
            var board = new PieceType[BoardTopology.NodeCount];
            foreach (int corner in BoardTopology.TigerStartNodes)
                board[corner] = PieceType.Tiger;

            return new GameState(board, TotalGoats, 0, Player.Goat, GameResult.InProgress, goatsNeededToWin);
        }

        /// <summary>
        /// Builds an arbitrary position directly, for tests and for setting
        /// up specific training/analysis scenarios. Result is derived, not
        /// trusted from the caller.
        /// </summary>
        public static GameState FromPosition(PieceType[] board, int goatsToPlace, int goatsCaptured, Player currentPlayer,
            int goatsNeededToWin = DefaultGoatsNeededToWin)
        {
            if (board.Length != BoardTopology.NodeCount)
                throw new ArgumentException($"Board must have exactly {BoardTopology.NodeCount} nodes.", nameof(board));

            var copy = new PieceType[BoardTopology.NodeCount];
            Array.Copy(board, copy, board.Length);

            var state = new GameState(copy, goatsToPlace, goatsCaptured, currentPlayer, GameResult.InProgress, goatsNeededToWin);
            state.Result = WinConditionChecker.Evaluate(state);
            return state;
        }

        public GameState Clone()
        {
            var boardCopy = new PieceType[_board.Length];
            Array.Copy(_board, boardCopy, _board.Length);
            return new GameState(boardCopy, GoatsToPlace, GoatsCaptured, CurrentPlayer, Result, GoatsNeededToWin);
        }

        /// <summary>
        /// Mutates this state by applying the given move. Trusts that the
        /// move is legal for this position — callers taking moves from
        /// outside the engine (UI, network, an external AI) must validate
        /// with MoveGenerator.IsLegal first; the engine itself never calls
        /// this with anything but its own generated moves.
        /// </summary>
        public MoveUndo ApplyMove(Move move)
        {
            var undo = new MoveUndo(move, Result, Hash);

            switch (move.Type)
            {
                case MoveType.PlaceGoat:
                    SetSquare(move.To, PieceType.Goat);
                    SetGoatsToPlace(GoatsToPlace - 1);
                    break;

                case MoveType.MoveGoat:
                    SetSquare(move.From, PieceType.None);
                    SetSquare(move.To, PieceType.Goat);
                    break;

                case MoveType.MoveTiger:
                    SetSquare(move.From, PieceType.None);
                    SetSquare(move.To, PieceType.Tiger);
                    break;

                case MoveType.CaptureTiger:
                    SetSquare(move.From, PieceType.None);
                    SetSquare(move.CapturedNode, PieceType.None);
                    SetSquare(move.To, PieceType.Tiger);
                    SetGoatsCaptured(GoatsCaptured + 1);
                    break;
            }

            // Every move currently ends the turn. A future rule variant that
            // lets a tiger chain captures in one turn changes this one line
            // rather than restructuring ApplyMove.
            TogglePlayer();

            Result = WinConditionChecker.Evaluate(this);
            return undo;
        }

        /// <summary>
        /// Reverses the matching ApplyMove, restoring the position exactly.
        /// Search uses this instead of cloning: at tens of thousands of nodes
        /// per move, allocating a fresh board each time dominates the cost.
        /// Undos must be applied in reverse order, innermost first.
        /// </summary>
        public void UndoMove(MoveUndo undo)
        {
            Move move = undo.Move;

            switch (move.Type)
            {
                case MoveType.PlaceGoat:
                    SetSquare(move.To, PieceType.None);
                    SetGoatsToPlace(GoatsToPlace + 1);
                    break;

                case MoveType.MoveGoat:
                    SetSquare(move.To, PieceType.None);
                    SetSquare(move.From, PieceType.Goat);
                    break;

                case MoveType.MoveTiger:
                    SetSquare(move.To, PieceType.None);
                    SetSquare(move.From, PieceType.Tiger);
                    break;

                case MoveType.CaptureTiger:
                    SetSquare(move.To, PieceType.None);
                    SetSquare(move.CapturedNode, PieceType.Goat);
                    SetSquare(move.From, PieceType.Tiger);
                    SetGoatsCaptured(GoatsCaptured - 1);
                    break;
            }

            TogglePlayer();
            Result = undo.PreviousResult;
            Hash = undo.PreviousHash;
        }

        private void SetSquare(int node, PieceType piece)
        {
            Hash ^= Zobrist.Piece[node, (int)_board[node]];
            _board[node] = piece;
            Hash ^= Zobrist.Piece[node, (int)piece];
        }

        private void SetGoatsToPlace(int value)
        {
            Hash ^= Zobrist.GoatsToPlace[GoatsToPlace];
            GoatsToPlace = value;
            Hash ^= Zobrist.GoatsToPlace[value];
        }

        private void SetGoatsCaptured(int value)
        {
            Hash ^= Zobrist.GoatsCaptured[Zobrist.Clamp(GoatsCaptured)];
            GoatsCaptured = value;
            Hash ^= Zobrist.GoatsCaptured[Zobrist.Clamp(value)];
        }

        private void TogglePlayer()
        {
            CurrentPlayer = CurrentPlayer == Player.Goat ? Player.Tiger : Player.Goat;
            Hash ^= Zobrist.SideToMove;
        }
    }
}
