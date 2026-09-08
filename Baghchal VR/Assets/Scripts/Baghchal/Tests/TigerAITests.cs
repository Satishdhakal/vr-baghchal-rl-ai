using Baghchal.AI;
using Baghchal.Core;
using NUnit.Framework;

namespace Baghchal.Core.Tests
{
    public class TigerAITests
    {
        private static GameState Position(int[] tigers, int[] goats, int goatsToPlace, int goatsCaptured, Player toMove)
        {
            var board = new PieceType[BoardTopology.NodeCount];
            foreach (int t in tigers) board[t] = PieceType.Tiger;
            foreach (int g in goats) board[g] = PieceType.Goat;
            return GameState.FromPosition(board, goatsToPlace, goatsCaptured, toMove);
        }

        [Test]
        public void TigerTakesAFreeCapture()
        {
            // Tiger at 0, goat at 1, landing 2 empty. The other tigers are
            // parked far away with nothing to do.
            var state = Position(
                tigers: new[] { 0, 20, 24, 19 },
                goats: new[] { 1 },
                goatsToPlace: 0, goatsCaptured: 0, Player.Tiger);

            var ai = new MinimaxSearch(maxDepth: 3);
            Assert.IsTrue(ai.TrySelectMove(state, out Move move));

            Assert.AreEqual(MoveType.CaptureTiger, move.Type, $"Expected a capture, got {move}.");
            Assert.AreEqual(1, move.CapturedNode);
        }

        [Test]
        public void TigerTakesTheWinningFifthCapture()
        {
            var state = Position(
                tigers: new[] { 0, 20, 24, 19 },
                goats: new[] { 1 },
                goatsToPlace: 0, goatsCaptured: 4, Player.Tiger);

            var ai = new MinimaxSearch(maxDepth: 3);
            Assert.IsTrue(ai.TrySelectMove(state, out Move move));

            var next = state.Clone();
            next.ApplyMove(move);
            Assert.AreEqual(GameResult.TigerWin, next.Result);
        }

        [Test]
        public void AlwaysReturnsALegalMove()
        {
            var state = GameState.CreateInitial();
            var ai = new MinimaxSearch(maxDepth: 2);

            // Play a full game out; every move either side makes must be legal.
            for (int ply = 0; ply < 200 && state.Result == GameResult.InProgress; ply++)
            {
                if (!ai.TrySelectMove(state, out Move move)) break;

                Assert.IsTrue(MoveGenerator.IsLegal(state, move),
                    $"AI produced an illegal move {move} at ply {ply}.");
                state.ApplyMove(move);
            }
        }

        [Test]
        public void ReturnsFalseWhenGameIsAlreadyOver()
        {
            var state = Position(
                tigers: new[] { 0, 4, 20, 24 },
                goats: new int[0],
                goatsToPlace: 0, goatsCaptured: 5, Player.Tiger);

            Assert.AreEqual(GameResult.TigerWin, state.Result);

            var ai = new MinimaxSearch(maxDepth: 2);
            Assert.IsFalse(ai.TrySelectMove(state, out _));
        }

        [Test]
        public void SearchIsDeterministicForAGivenSeed()
        {
            var state = GameState.CreateInitial();
            state.ApplyMove(Move.PlaceGoat(12));

            var first = new MinimaxSearch(maxDepth: 3, seed: 42);
            var second = new MinimaxSearch(maxDepth: 3, seed: 42);

            Assert.IsTrue(first.TrySelectMove(state, out Move a));
            Assert.IsTrue(second.TrySelectMove(state, out Move b));
            Assert.AreEqual(a, b);
        }

        [Test]
        public void EvaluatorScoresTigerWinAboveGoatWin()
        {
            var tigerWin = Position(
                tigers: new[] { 0, 4, 20, 24 },
                goats: new int[0],
                goatsToPlace: 0, goatsCaptured: 5, Player.Goat);

            Assert.AreEqual(PositionEvaluator.TigerWinScore, PositionEvaluator.Evaluate(tigerWin));
        }

        [Test]
        public void EvaluatorPrefersMoreCapturedGoats()
        {
            var fewer = Position(new[] { 0, 4, 20, 24 }, new[] { 12 }, 0, 1, Player.Tiger);
            var more = Position(new[] { 0, 4, 20, 24 }, new[] { 12 }, 0, 3, Player.Tiger);

            Assert.Greater(PositionEvaluator.Evaluate(more), PositionEvaluator.Evaluate(fewer));
        }
    }
}
