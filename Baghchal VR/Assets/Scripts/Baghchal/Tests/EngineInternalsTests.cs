using System.Collections.Generic;
using Baghchal.Core;
using NUnit.Framework;

namespace Baghchal.Core.Tests
{
    /// <summary>
    /// Covers the hashing and make/unmake machinery the search depends on.
    /// A bug in either corrupts search results silently rather than throwing,
    /// so these are worth testing directly.
    /// </summary>
    public class EngineInternalsTests
    {
        [Test]
        public void HashMatchesAFullRecomputeAfterEveryMove()
        {
            var state = GameState.CreateInitial();
            var rng = new System.Random(7);

            for (int ply = 0; ply < 60 && state.Result == GameResult.InProgress; ply++)
            {
                var moves = MoveGenerator.GenerateLegalMoves(state);
                if (moves.Count == 0) break;

                state.ApplyMove(moves[rng.Next(moves.Count)]);

                Assert.AreEqual(Zobrist.Compute(state), state.Hash,
                    $"Incremental hash drifted from a full recompute at ply {ply}.");
            }
        }

        [Test]
        public void UndoRestoresTheExactPosition()
        {
            var state = GameState.CreateInitial();
            var rng = new System.Random(11);

            for (int ply = 0; ply < 40 && state.Result == GameResult.InProgress; ply++)
            {
                var moves = MoveGenerator.GenerateLegalMoves(state);
                if (moves.Count == 0) break;

                Move move = moves[rng.Next(moves.Count)];

                string boardBefore = Describe(state);
                ulong hashBefore = state.Hash;
                int toPlaceBefore = state.GoatsToPlace;
                int capturedBefore = state.GoatsCaptured;
                Player playerBefore = state.CurrentPlayer;
                GameResult resultBefore = state.Result;

                MoveUndo undo = state.ApplyMove(move);
                state.UndoMove(undo);

                Assert.AreEqual(boardBefore, Describe(state), $"Board differs after undoing {move}.");
                Assert.AreEqual(hashBefore, state.Hash, $"Hash differs after undoing {move}.");
                Assert.AreEqual(toPlaceBefore, state.GoatsToPlace);
                Assert.AreEqual(capturedBefore, state.GoatsCaptured);
                Assert.AreEqual(playerBefore, state.CurrentPlayer);
                Assert.AreEqual(resultBefore, state.Result);

                state.ApplyMove(move); // actually play it and continue
            }
        }

        [Test]
        public void UndoUnwindsADeepSequence()
        {
            var state = GameState.CreateInitial();
            string original = Describe(state);
            ulong originalHash = state.Hash;

            var undos = new Stack<MoveUndo>();
            var rng = new System.Random(23);

            for (int i = 0; i < 25 && state.Result == GameResult.InProgress; i++)
            {
                var moves = MoveGenerator.GenerateLegalMoves(state);
                if (moves.Count == 0) break;
                undos.Push(state.ApplyMove(moves[rng.Next(moves.Count)]));
            }

            while (undos.Count > 0) state.UndoMove(undos.Pop());

            Assert.AreEqual(original, Describe(state));
            Assert.AreEqual(originalHash, state.Hash);
        }

        [Test]
        public void TranspositionsReachTheSameHash()
        {
            // Same two goats placed in the opposite order, with the tiger
            // making the same reply, must be the identical position.
            var a = GameState.CreateInitial();
            a.ApplyMove(Move.PlaceGoat(12));
            a.ApplyMove(Move.MoveTiger(0, 1));
            a.ApplyMove(Move.PlaceGoat(17));

            var b = GameState.CreateInitial();
            b.ApplyMove(Move.PlaceGoat(17));
            b.ApplyMove(Move.MoveTiger(0, 1));
            b.ApplyMove(Move.PlaceGoat(12));

            Assert.AreEqual(a.Hash, b.Hash, "Transposed positions should hash the same.");
        }

        [Test]
        public void DifferentCaptureCountsHashDifferently()
        {
            var board = new PieceType[BoardTopology.NodeCount];
            board[0] = PieceType.Tiger;
            board[12] = PieceType.Goat;

            var fewer = GameState.FromPosition(board, 0, 1, Player.Goat);
            var more = GameState.FromPosition(board, 0, 3, Player.Goat);

            Assert.AreNotEqual(fewer.Hash, more.Hash,
                "Positions differing only in captured count must not collide.");
        }

        [Test]
        public void SideToMoveChangesTheHash()
        {
            var board = new PieceType[BoardTopology.NodeCount];
            board[0] = PieceType.Tiger;
            board[12] = PieceType.Goat;

            var goatToMove = GameState.FromPosition(board, 0, 0, Player.Goat);
            var tigerToMove = GameState.FromPosition(board, 0, 0, Player.Tiger);

            Assert.AreNotEqual(goatToMove.Hash, tigerToMove.Hash);
        }

        [Test]
        public void GenerateIntoACallerSuppliedListMatchesTheAllocatingVersion()
        {
            var state = GameState.CreateInitial();
            state.ApplyMove(Move.PlaceGoat(12));

            var reused = new List<Move> { Move.PlaceGoat(0) }; // deliberately dirty
            MoveGenerator.GenerateLegalMoves(state, reused);

            CollectionAssert.AreEqual(MoveGenerator.GenerateLegalMoves(state), reused);
        }

        private static string Describe(GameState state)
        {
            var sb = new System.Text.StringBuilder(BoardTopology.NodeCount);
            for (int i = 0; i < BoardTopology.NodeCount; i++) sb.Append((int)state[i]);
            return sb.ToString();
        }
    }
}
