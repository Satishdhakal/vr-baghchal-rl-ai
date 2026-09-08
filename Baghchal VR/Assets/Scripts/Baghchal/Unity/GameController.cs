using System;
using System.Collections;
using Baghchal.AI;
using Baghchal.Core;
using UnityEngine;

namespace Baghchal.Unity
{
    /// <summary>
    /// Drives a human-vs-AI game: the player is the goats, the AI is the
    /// tigers. Owns the authoritative GameState and is the only place that
    /// applies moves, so the rules engine and the visuals can never drift
    /// apart. Contains no rules of its own — it asks MoveGenerator what is
    /// legal and PositionEvaluator/MinimaxSearch what the tigers should do.
    /// </summary>
    public sealed class GameController : MonoBehaviour
    {
        [SerializeField] private BoardController _board;
        [SerializeField] private PieceSpawner _spawner;

        [Header("AI")]
        [Tooltip("Minimax search depth for the tigers. 3-4 plays reasonably and stays fast; higher gets slow on a Quest.")]
        [SerializeField] private int _aiDepth = 3;

        [Tooltip("Pause before the tigers move, so the player can see what happened.")]
        [SerializeField] private float _aiThinkingDelay = 0.8f;

        [Header("Input")]
        [Tooltip("How far from a node a drop still counts, as a multiple of the node spacing. Around 1 leaves no dead zones between intersections; lower it if drops feel too forgiving.")]
        [SerializeField] private float _snapRadiusFraction = 0.9f;

        [Header("Rules")]
        [Tooltip("Goats the tigers must capture to win. 5 is standard Baghchal; set to 20 to only lose once every goat is gone.")]
        [SerializeField] private int _goatsNeededForTigerWin = GameState.DefaultGoatsNeededToWin;

        private MinimaxSearch _tigerAI;
        private bool _aiTurnRunning;

        public GameState State { get; private set; }

        /// <summary>Raised after any move is applied, for UI/audio to react to.</summary>
        public event Action<Move> MoveApplied;

        /// <summary>Raised once when the game reaches a terminal position.</summary>
        public event Action<GameResult> GameEnded;

        public bool IsPlayerTurn =>
            State != null &&
            State.Result == GameResult.InProgress &&
            State.CurrentPlayer == Player.Goat &&
            !_aiTurnRunning;

        private void Awake()
        {
            _tigerAI = new MinimaxSearch(_aiDepth, Environment.TickCount);
        }

        private void Start()
        {
            State = GameState.CreateInitial(_goatsNeededForTigerWin);

            _spawner.SpawnInitialPieces();

            // Only goats are player-controlled; the tigers are the AI's.
            foreach (PieceView goat in _spawner.ReserveGoats)
                goat.gameObject.AddComponent<GoatGrabHandler>().Initialize(this, _spawner, _snapRadiusFraction);
        }

        /// <summary>
        /// Attempts the player's move. Returns false (changing nothing) if it
        /// isn't the player's turn or the move is illegal — the caller should
        /// then send the dragged piece back where it came from.
        /// </summary>
        public bool TryPlayerMove(Move move)
        {
            if (!IsPlayerTurn) return false;
            if (!MoveGenerator.IsLegal(State, move)) return false;

            Apply(move);

            if (State.Result == GameResult.InProgress)
                StartCoroutine(RunTigerTurn());

            return true;
        }

        private IEnumerator RunTigerTurn()
        {
            _aiTurnRunning = true;
            yield return new WaitForSeconds(_aiThinkingDelay);

            if (State.Result == GameResult.InProgress && State.CurrentPlayer == Player.Tiger)
            {
                if (_tigerAI.TrySelectMove(State, out Move move))
                    Apply(move);
            }

            _aiTurnRunning = false;
        }

        private void Apply(Move move)
        {
            State.ApplyMove(move);
            _spawner.ApplyVisualMove(move);

            MoveApplied?.Invoke(move);

            if (State.Result != GameResult.InProgress)
                GameEnded?.Invoke(State.Result);
        }
    }
}
