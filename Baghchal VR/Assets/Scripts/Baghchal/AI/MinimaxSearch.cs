using System;
using System.Collections.Generic;
using System.Diagnostics;
using Baghchal.Core;


namespace Baghchal.AI
{
    /// <summary>
    /// Alpha-beta search with iterative deepening, a transposition table and
    /// move ordering. Scores are always from the tiger's point of view, so
    /// tigers maximise and goats minimise.
    ///
    /// Iterative deepening is what makes the time budget meaningful: the
    /// search completes depth 1, then 2, then 3, keeping the best move from
    /// the last finished depth. It can be stopped at any moment and still
    /// return a sensible answer, and each pass leaves behind table entries
    /// that make the next pass much faster than searching deep directly.
    /// </summary>
    public sealed class MinimaxSearch
    {
        private const int Infinity = 1_000_000;
        private const int MaxPly = 64;

        private readonly int _maxDepth;
        private readonly int _timeBudgetMs;
        private readonly Random _random;
        private readonly TranspositionTable _table;

        // Reused across the whole search so no allocation happens per node.
        private readonly List<Move>[] _moveLists = new List<Move>[MaxPly];
        private readonly int[][] _orderScores = new int[MaxPly][];
        private readonly Move[,] _killers = new Move[MaxPly, 2];
        private readonly bool[,] _killerSet = new bool[MaxPly, 2];
        private readonly int[,] _history = new int[BoardTopology.NodeCount + 1, BoardTopology.NodeCount];

        private Stopwatch _clock;
        private bool _stopped;

        /// <summary>Nodes visited during the last search. Useful for tuning.</summary>
        public int NodesSearched { get; private set; }

        /// <summary>Deepest ply fully completed during the last search.</summary>
        public int DepthReached { get; private set; }

        /// <param name="maxDepth">Hard ceiling on iterative deepening.</param>
        /// <param name="seed">Fixes tie-breaking so a position always yields the same move.</param>
        /// <param name="timeBudgetMs">Stop once this much time has been spent. The depth actually reached varies with the position.</param>
        public MinimaxSearch(int maxDepth = 12, int seed = 0, int timeBudgetMs = 600)
        {
            if (maxDepth < 1) throw new ArgumentOutOfRangeException(nameof(maxDepth));

            _maxDepth = Math.Min(maxDepth, MaxPly - 2);
            _timeBudgetMs = Math.Max(1, timeBudgetMs);
            _random = new Random(seed);
            _table = new TranspositionTable();

            for (int i = 0; i < MaxPly; i++)
            {
                _moveLists[i] = new List<Move>(48);
                _orderScores[i] = new int[48];
            }
        }

        /// <summary>
        /// Picks a move for whoever is to play. Returns false when the game is
        /// already over or the side to move has no legal moves.
        /// </summary>
        public bool TrySelectMove(GameState state, out Move best)
        {
            best = default;

            var rootMoves = new List<Move>();
            MoveGenerator.GenerateLegalMoves(state, rootMoves);
            if (rootMoves.Count == 0) return false;

            NodesSearched = 0;
            DepthReached = 0;
            _stopped = false;
            Array.Clear(_history, 0, _history.Length);
            Array.Clear(_killerSet, 0, _killerSet.Length);
            _clock = Stopwatch.StartNew();

            bool maximizing = state.CurrentPlayer == Player.Tiger;
            Move bestSoFar = rootMoves[0];
            bool haveResult = false;

            for (int depth = 1; depth <= _maxDepth; depth++)
            {
                Move bestThisDepth = default;
                bool foundThisDepth = false;
                int bestScore = maximizing ? -Infinity : Infinity;
                var tied = new List<Move>();

                // Search the previous iteration's best move first: it is the
                // most likely to be best again, and a good first move makes
                // everything after it cheap to refute.
                OrderRootMoves(rootMoves, haveResult ? bestSoFar : default, haveResult);

                foreach (Move move in rootMoves)
                {
                    MoveUndo undo = state.ApplyMove(move);
                    int score = Search(state, depth - 1, -Infinity, Infinity, 1);
                    state.UndoMove(undo);

                    if (_stopped) break;

                    bool better = maximizing ? score > bestScore : score < bestScore;
                    if (better || !foundThisDepth)
                    {
                        bestScore = score;
                        bestThisDepth = move;
                        foundThisDepth = true;
                        tied.Clear();
                        tied.Add(move);
                    }
                    else if (score == bestScore)
                    {
                        tied.Add(move);
                    }
                }

                // A depth cut short mid-way has only seen some moves, so its
                // answer is not trustworthy — keep the last completed depth.
                if (_stopped) break;

                if (foundThisDepth)
                {
                    bestSoFar = tied.Count > 1 ? tied[_random.Next(tied.Count)] : bestThisDepth;
                    haveResult = true;
                    DepthReached = depth;
                }

                // A forced result is not going to change by looking deeper.
                if (Math.Abs(bestScore) >= PositionEvaluator.TigerWinScore) break;
                if (OutOfTime()) break;
            }

            best = bestSoFar;
            return true;
        }

        private int Search(GameState state, int depth, int alpha, int beta, int ply)
        {
            if ((NodesSearched++ & 1023) == 0 && OutOfTime()) _stopped = true;
            if (_stopped) return PositionEvaluator.Evaluate(state);

            if (state.Result != GameResult.InProgress)
                return AdjustForMateDistance(PositionEvaluator.Evaluate(state), ply);

            if (depth <= 0)
                return PositionEvaluator.Evaluate(state);

            int originalAlpha = alpha;
            ulong hash = state.Hash;

            bool hasTableMove = false;
            Move tableMove = default;

            if (_table.TryGet(hash, out int storedScore, out int storedDepth, out ScoreBound storedBound,
                              out Move storedMove, out bool storedHasMove))
            {
                hasTableMove = storedHasMove;
                tableMove = storedMove;

                if (storedDepth >= depth)
                {
                    switch (storedBound)
                    {
                        case ScoreBound.Exact:
                            return storedScore;
                        case ScoreBound.LowerBound:
                            if (storedScore > alpha) alpha = storedScore;
                            break;
                        case ScoreBound.UpperBound:
                            if (storedScore < beta) beta = storedScore;
                            break;
                    }
                    if (alpha >= beta) return storedScore;
                }
            }

            List<Move> moves = _moveLists[ply];
            MoveGenerator.GenerateLegalMoves(state, moves);
            if (moves.Count == 0)
                return AdjustForMateDistance(PositionEvaluator.Evaluate(state), ply);

            OrderMoves(moves, tableMove, hasTableMove, ply, _orderScores[ply]);

            bool maximizing = state.CurrentPlayer == Player.Tiger;
            int best = maximizing ? -Infinity : Infinity;
            Move bestMove = moves[0];

            foreach (Move move in moves)
            {
                MoveUndo undo = state.ApplyMove(move);
                int score = Search(state, depth - 1, alpha, beta, ply + 1);
                state.UndoMove(undo);

                if (_stopped) return best;

                if (maximizing)
                {
                    if (score > best) { best = score; bestMove = move; }
                    if (best > alpha) alpha = best;
                }
                else
                {
                    if (score < best) { best = score; bestMove = move; }
                    if (best < beta) beta = best;
                }

                if (alpha >= beta)
                {
                    RecordCutoff(move, ply, depth);
                    break;
                }
            }

            ScoreBound bound = best <= originalAlpha ? ScoreBound.UpperBound
                             : best >= beta ? ScoreBound.LowerBound
                             : ScoreBound.Exact;
            _table.Store(hash, best, depth, bound, bestMove, true);

            return best;
        }

        /// <summary>
        /// Prefers a win found sooner and a loss postponed, so the engine
        /// actually finishes won games instead of shuffling on an equal score.
        /// </summary>
        private static int AdjustForMateDistance(int score, int ply)
        {
            if (score >= PositionEvaluator.TigerWinScore) return score - ply;
            if (score <= PositionEvaluator.GoatWinScore) return score + ply;
            return score;
        }

        private void OrderRootMoves(List<Move> moves, Move preferred, bool hasPreferred)
        {
            if (!hasPreferred) return;
            int index = moves.IndexOf(preferred);
            if (index <= 0) return;
            (moves[0], moves[index]) = (moves[index], moves[0]);
        }

        /// <summary>
        /// Sorts moves so the most promising go first. Alpha-beta's savings
        /// depend almost entirely on this: a good ordering can cut the tree
        /// searched by an order of magnitude at the same depth.
        /// </summary>
        private void OrderMoves(List<Move> moves, Move tableMove, bool hasTableMove, int ply, int[] scores)
        {
            if (moves.Count < 2 || moves.Count > scores.Length) return;

            for (int i = 0; i < moves.Count; i++)
                scores[i] = ScoreMove(moves[i], tableMove, hasTableMove, ply);

            // Insertion sort: the lists are short (rarely over 30 moves) so
            // this beats a comparison-delegate sort and allocates nothing.
            for (int i = 1; i < moves.Count; i++)
            {
                Move move = moves[i];
                int score = scores[i];
                int j = i - 1;
                while (j >= 0 && scores[j] < score)
                {
                    moves[j + 1] = moves[j];
                    scores[j + 1] = scores[j];
                    j--;
                }
                moves[j + 1] = move;
                scores[j + 1] = score;
            }
        }

        private int ScoreMove(Move move, Move tableMove, bool hasTableMove, int ply)
        {
            if (hasTableMove && move.Equals(tableMove)) return 1_000_000;
            if (move.IsCapture) return 500_000;

            if (_killerSet[ply, 0] && move.Equals(_killers[ply, 0])) return 400_000;
            if (_killerSet[ply, 1] && move.Equals(_killers[ply, 1])) return 300_000;

            return _history[HistoryFrom(move), move.To];
        }

        /// <summary>
        /// Remembers moves that caused a cutoff so siblings elsewhere in the
        /// tree try them early. Killers are per-ply; history is global and
        /// weighted by depth, since a cutoff found deeper is worth more.
        /// </summary>
        private void RecordCutoff(Move move, int ply, int depth)
        {
            if (move.IsCapture) return; // captures already sort near the top

            if (!(_killerSet[ply, 0] && move.Equals(_killers[ply, 0])))
            {
                _killers[ply, 1] = _killers[ply, 0];
                _killerSet[ply, 1] = _killerSet[ply, 0];
                _killers[ply, 0] = move;
                _killerSet[ply, 0] = true;
            }

            _history[HistoryFrom(move), move.To] += depth * depth;
        }

        /// <summary>Placements have no origin, so they share a dedicated row.</summary>
        private static int HistoryFrom(Move move) =>
            move.From == Move.NoNode ? BoardTopology.NodeCount : move.From;

        private bool OutOfTime() => _clock.ElapsedMilliseconds >= _timeBudgetMs;
    }
}
