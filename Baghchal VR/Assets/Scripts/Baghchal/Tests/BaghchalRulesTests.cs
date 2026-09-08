using System.Linq;
using NUnit.Framework;

namespace Baghchal.Core.Tests
{
    public class BaghchalRulesTests
    {
        // ── 1-3: Initial state ──────────────────────────────────────────────

        [Test]
        public void InitialState_HasCorrectStartingCounts()
        {
            var state = GameState.CreateInitial();

            Assert.AreEqual(20, state.GoatsToPlace);
            Assert.AreEqual(0, state.GoatsCaptured);
            Assert.AreEqual(Player.Goat, state.CurrentPlayer);
            Assert.AreEqual(GamePhase.Placement, state.Phase);
            Assert.AreEqual(GameResult.InProgress, state.Result);
        }

        [Test]
        public void InitialState_FourTigersAtTheFourCorners()
        {
            var state = GameState.CreateInitial();

            foreach (int corner in BoardTopology.TigerStartNodes)
                Assert.AreEqual(PieceType.Tiger, state[corner], $"Expected a tiger at node {corner}.");

            int tigerCount = Enumerable.Range(0, BoardTopology.NodeCount).Count(n => state[n] == PieceType.Tiger);
            Assert.AreEqual(4, tigerCount);
        }

        [Test]
        public void InitialState_NoGoatsOnBoard()
        {
            var state = GameState.CreateInitial();

            int goatCount = Enumerable.Range(0, BoardTopology.NodeCount).Count(n => state[n] == PieceType.Goat);
            Assert.AreEqual(0, goatCount);
            Assert.AreEqual(20, state.GoatsToPlace);
        }

        // ── 4-6: Goat placement ─────────────────────────────────────────────

        [Test]
        public void GoatCanBePlacedOnAnEmptyNode()
        {
            var state = GameState.CreateInitial();

            Assert.IsTrue(MoveGenerator.IsLegal(state, Move.PlaceGoat(12)));

            state.ApplyMove(Move.PlaceGoat(12));

            Assert.AreEqual(PieceType.Goat, state[12]);
            Assert.AreEqual(19, state.GoatsToPlace);
            Assert.AreEqual(Player.Tiger, state.CurrentPlayer);
        }

        [Test]
        public void GoatCannotBePlacedOnAnOccupiedNode()
        {
            var state = GameState.CreateInitial();

            Assert.IsFalse(MoveGenerator.IsLegal(state, Move.PlaceGoat(0))); // tiger sits here
        }

        [Test]
        public void GoatCannotMoveBeforeAllGoatsArePlaced()
        {
            // 19 goats placed, one left to place — still placement phase.
            var board = new PieceType[BoardTopology.NodeCount];
            board[0] = PieceType.Tiger;
            board[4] = PieceType.Tiger;
            board[20] = PieceType.Tiger;
            board[24] = PieceType.Tiger;
            int[] goatNodes = { 1, 2, 3, 5, 6, 7, 8, 9, 10, 11, 13, 14, 15, 16, 17, 18, 19, 21, 22 };
            foreach (int n in goatNodes) board[n] = PieceType.Goat;

            var state = GameState.FromPosition(board, goatsToPlace: 1, goatsCaptured: 0, Player.Goat);

            Assert.AreEqual(GamePhase.Placement, state.Phase);

            var moves = MoveGenerator.GenerateLegalMoves(state);
            Assert.IsTrue(moves.All(m => m.Type == MoveType.PlaceGoat));
            Assert.IsFalse(moves.Any(m => m.Type == MoveType.MoveGoat));
        }

        // ── 7-8: Goat movement ──────────────────────────────────────────────

        [Test]
        public void GoatCanMoveToAConnectedEmptyNodeAfterPlacementPhase()
        {
            var board = new PieceType[BoardTopology.NodeCount];
            board[0] = PieceType.Tiger;
            board[4] = PieceType.Tiger;
            board[20] = PieceType.Tiger;
            board[24] = PieceType.Tiger;
            board[12] = PieceType.Goat; // center, neighbor 13 is empty

            var state = GameState.FromPosition(board, goatsToPlace: 0, goatsCaptured: 0, Player.Goat);

            Assert.AreEqual(GamePhase.Movement, state.Phase);
            Assert.IsTrue(MoveGenerator.IsLegal(state, Move.MoveGoat(12, 13)));

            state.ApplyMove(Move.MoveGoat(12, 13));

            Assert.AreEqual(PieceType.None, state[12]);
            Assert.AreEqual(PieceType.Goat, state[13]);
        }

        [Test]
        public void GoatCannotMoveToAnOccupiedNode()
        {
            var board = new PieceType[BoardTopology.NodeCount];
            board[0] = PieceType.Tiger;
            board[4] = PieceType.Tiger;
            board[20] = PieceType.Tiger;
            board[24] = PieceType.Tiger;
            board[12] = PieceType.Goat;
            board[13] = PieceType.Goat; // occupies the neighbor

            var state = GameState.FromPosition(board, goatsToPlace: 0, goatsCaptured: 0, Player.Goat);

            Assert.IsFalse(MoveGenerator.IsLegal(state, Move.MoveGoat(12, 13)));
        }

        // ── 9: Tiger movement ────────────────────────────────────────────────

        [Test]
        public void TigerCanMoveToAConnectedEmptyNode()
        {
            var state = GameState.CreateInitial();
            state.ApplyMove(Move.PlaceGoat(2)); // switches turn to Tiger

            Assert.IsTrue(MoveGenerator.IsLegal(state, Move.MoveTiger(0, 1)));

            state.ApplyMove(Move.MoveTiger(0, 1));

            Assert.AreEqual(PieceType.None, state[0]);
            Assert.AreEqual(PieceType.Tiger, state[1]);
        }

        // ── 10-13: Tiger captures ───────────────────────────────────────────

        [Test]
        public void TigerCanCaptureAGoatWhenGeometryIsValid()
        {
            var board = new PieceType[BoardTopology.NodeCount];
            board[0] = PieceType.Tiger;
            board[1] = PieceType.Goat;
            // node 2 empty — straight-line capture

            var state = GameState.FromPosition(board, goatsToPlace: 0, goatsCaptured: 0, Player.Tiger);

            Assert.IsTrue(MoveGenerator.IsLegal(state, Move.CaptureTiger(0, 1, 2)));

            state.ApplyMove(Move.CaptureTiger(0, 1, 2));

            Assert.AreEqual(PieceType.None, state[0]);
            Assert.AreEqual(PieceType.None, state[1]); // goat removed
            Assert.AreEqual(PieceType.Tiger, state[2]);
            Assert.AreEqual(1, state.GoatsCaptured);
        }

        [Test]
        public void TigerCanCaptureDiagonally()
        {
            var board = new PieceType[BoardTopology.NodeCount];
            board[0] = PieceType.Tiger;
            board[6] = PieceType.Goat;   // diagonal neighbor of 0
            // node 12 (center) empty — diagonal capture landing

            var state = GameState.FromPosition(board, goatsToPlace: 0, goatsCaptured: 0, Player.Tiger);

            Assert.IsTrue(MoveGenerator.IsLegal(state, Move.CaptureTiger(0, 6, 12)));

            state.ApplyMove(Move.CaptureTiger(0, 6, 12));

            Assert.AreEqual(PieceType.None, state[6]);
            Assert.AreEqual(PieceType.Tiger, state[12]);
        }

        [Test]
        public void TigerCannotCaptureWhenDestinationIsOccupied()
        {
            var board = new PieceType[BoardTopology.NodeCount];
            board[0] = PieceType.Tiger;
            board[1] = PieceType.Goat;
            board[2] = PieceType.Tiger; // landing occupied

            var state = GameState.FromPosition(board, goatsToPlace: 0, goatsCaptured: 0, Player.Tiger);

            Assert.IsFalse(MoveGenerator.IsLegal(state, Move.CaptureTiger(0, 1, 2)));
        }

        [Test]
        public void TigerCannotCaptureWhenThereIsNoGoatBetween()
        {
            var board = new PieceType[BoardTopology.NodeCount];
            board[0] = PieceType.Tiger;
            // node 1 empty, node 2 empty — nothing to jump over

            var state = GameState.FromPosition(board, goatsToPlace: 0, goatsCaptured: 0, Player.Tiger);

            Assert.IsFalse(MoveGenerator.IsLegal(state, Move.CaptureTiger(0, 1, 2)));
        }

        // ── 14: Tiger win ────────────────────────────────────────────────────

        [Test]
        public void TigerWinsAfterCapturingFiveGoats()
        {
            var board = new PieceType[BoardTopology.NodeCount];
            board[0] = PieceType.Tiger;
            board[1] = PieceType.Goat;

            var state = GameState.FromPosition(board, goatsToPlace: 0, goatsCaptured: 4, Player.Tiger);
            Assert.AreEqual(GameResult.InProgress, state.Result);

            state.ApplyMove(Move.CaptureTiger(0, 1, 2));

            Assert.AreEqual(5, state.GoatsCaptured);
            Assert.AreEqual(GameResult.TigerWin, state.Result);
            Assert.IsEmpty(MoveGenerator.GenerateLegalMoves(state));
        }

        // ── 15: Goat win ─────────────────────────────────────────────────────

        [Test]
        public void GoatsWinWhenAllFourTigersHaveNoLegalMoves()
        {
            var board = new PieceType[BoardTopology.NodeCount];
            board[0] = PieceType.Tiger;
            board[4] = PieceType.Tiger;
            board[20] = PieceType.Tiger;
            board[24] = PieceType.Tiger;

            // Every corner's neighbors are goats (blocks normal moves), and
            // every possible capture landing is also occupied (blocks jumps).
            int[] ringGoats = { 1, 3, 5, 6, 8, 9, 15, 16, 18, 19, 21, 23 };
            int[] landingGoats = { 2, 10, 12, 14, 22 };
            foreach (int n in ringGoats) board[n] = PieceType.Goat;
            foreach (int n in landingGoats) board[n] = PieceType.Goat;

            var state = GameState.FromPosition(board, goatsToPlace: 3, goatsCaptured: 0, Player.Tiger);

            Assert.AreEqual(GameResult.GoatWin, state.Result);
            Assert.IsFalse(MoveGenerator.HasAnyLegalTigerMove(state));
            Assert.IsEmpty(MoveGenerator.GenerateLegalMoves(state));
        }

        // ── 16: Turn alternation ─────────────────────────────────────────────

        [Test]
        public void TurnsAlternateCorrectly()
        {
            var state = GameState.CreateInitial();

            Assert.AreEqual(Player.Goat, state.CurrentPlayer);
            state.ApplyMove(Move.PlaceGoat(2));
            Assert.AreEqual(Player.Tiger, state.CurrentPlayer);
            state.ApplyMove(Move.MoveTiger(0, 1));
            Assert.AreEqual(Player.Goat, state.CurrentPlayer);
            state.ApplyMove(Move.PlaceGoat(7));
            Assert.AreEqual(Player.Tiger, state.CurrentPlayer);
        }

        // ── 17: Illegal moves rejected ───────────────────────────────────────

        [Test]
        public void IllegalMovesAreRejectedByTheGenerator()
        {
            var state = GameState.CreateInitial();

            Assert.IsFalse(MoveGenerator.IsLegal(state, Move.PlaceGoat(0)));        // occupied
            Assert.IsFalse(MoveGenerator.IsLegal(state, Move.MoveGoat(1, 2)));      // no goats placed yet
            Assert.IsFalse(MoveGenerator.IsLegal(state, Move.MoveTiger(0, 12)));    // not adjacent
            Assert.IsFalse(MoveGenerator.IsLegal(state, Move.CaptureTiger(0, 1, 2))); // nothing to jump

            Assert.IsTrue(MoveGenerator.IsLegal(state, Move.PlaceGoat(12))); // control: this one is legal
        }

        // ── 18: Clone independence ──────────────────────────────────────────

        [Test]
        public void CloningDoesNotAffectTheOriginal()
        {
            var original = GameState.CreateInitial();
            var clone = original.Clone();

            clone.ApplyMove(Move.PlaceGoat(12));

            Assert.AreEqual(PieceType.None, original[12]);
            Assert.AreEqual(20, original.GoatsToPlace);
            Assert.AreEqual(Player.Goat, original.CurrentPlayer);

            Assert.AreEqual(PieceType.Goat, clone[12]);
            Assert.AreEqual(19, clone.GoatsToPlace);
            Assert.AreEqual(Player.Tiger, clone.CurrentPlayer);
        }

        // ── Realistic board-position scenarios ──────────────────────────────

        [Test]
        public void Scenario_MidPlacementPhase_OffersBothPlacementAndTigerCapture()
        {
            var board = new PieceType[BoardTopology.NodeCount];
            board[0] = PieceType.Tiger;
            board[4] = PieceType.Tiger;
            board[20] = PieceType.Tiger;
            board[24] = PieceType.Tiger;
            board[1] = PieceType.Goat;  // capturable by tiger at 0 (landing 2 is empty)
            board[12] = PieceType.Goat; // a goat safely in the center

            var state = GameState.FromPosition(board, goatsToPlace: 18, goatsCaptured: 0, Player.Tiger);

            var moves = MoveGenerator.GenerateLegalMoves(state);

            Assert.IsTrue(moves.Contains(Move.CaptureTiger(0, 1, 2)));
            Assert.IsTrue(moves.Contains(Move.MoveTiger(0, 5)));
            Assert.IsTrue(moves.Contains(Move.MoveTiger(0, 6)));
        }

        [Test]
        public void Scenario_LateMovementPhase_GoatAvoidsCaptureSquare()
        {
            // Goat at 13 could step to 8, but a tiger at 4 would then be able
            // to jump 8 -> 12 next turn; the generator should still offer the
            // move (it doesn't look ahead) — this documents current scope
            // rather than an AI-level "avoid the trap" behaviour.
            var board = new PieceType[BoardTopology.NodeCount];
            board[0] = PieceType.Tiger;
            board[4] = PieceType.Tiger;
            board[20] = PieceType.Tiger;
            board[24] = PieceType.Tiger;
            board[13] = PieceType.Goat;

            var state = GameState.FromPosition(board, goatsToPlace: 0, goatsCaptured: 0, Player.Goat);

            var moves = MoveGenerator.GenerateLegalMoves(state);

            Assert.IsTrue(moves.Contains(Move.MoveGoat(13, 8)));
            Assert.IsTrue(moves.Contains(Move.MoveGoat(13, 12)));
            Assert.IsTrue(moves.Contains(Move.MoveGoat(13, 14)));
            Assert.IsTrue(moves.Contains(Move.MoveGoat(13, 18)));
            Assert.AreEqual(4, moves.Count);
        }

        [Test]
        public void Scenario_ThreeTigersTrappedOneFree_GameIsStillInProgress()
        {
            var board = new PieceType[BoardTopology.NodeCount];
            board[0] = PieceType.Tiger;
            board[4] = PieceType.Tiger;
            board[20] = PieceType.Tiger;
            board[24] = PieceType.Tiger; // left free — neighbors 18, 19, 23 all empty

            int[] ringGoats = { 1, 3, 5, 6, 8, 9, 15, 16, 21 }; // only around 0, 4, 20
            int[] landingGoats = { 2, 10, 12, 14, 22 };
            foreach (int n in ringGoats) board[n] = PieceType.Goat;
            foreach (int n in landingGoats) board[n] = PieceType.Goat;

            var state = GameState.FromPosition(board, goatsToPlace: 6, goatsCaptured: 0, Player.Tiger);

            Assert.AreEqual(GameResult.InProgress, state.Result);
            Assert.IsTrue(MoveGenerator.IsLegal(state, Move.MoveTiger(24, 18)));
        }
    }
}
