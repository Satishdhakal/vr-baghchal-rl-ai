namespace Baghchal.Core
{
    /// <summary>
    /// Fixed random keys for hashing a position into a single 64-bit value.
    /// Two positions that are identical in every respect that affects play
    /// hash the same, which is what lets the search recognise transpositions
    /// (the same position reached by different move orders) and detect
    /// repetition.
    ///
    /// The keys come from a seeded generator rather than Random with a time
    /// seed, so hashes are identical across runs and machines. That keeps
    /// searches reproducible and makes a saved table safe to reuse.
    /// </summary>
    public static class Zobrist
    {
        private const int PieceTypeCount = 3; // None, Goat, Tiger
        private const int CounterSlots = TotalGoatsPlusOne;
        private const int TotalGoatsPlusOne = GameState.TotalGoats + 1;

        /// <summary>Key per (node, piece type).</summary>
        public static readonly ulong[,] Piece = new ulong[BoardTopology.NodeCount, PieceTypeCount];

        /// <summary>XORed in when it is the tiger's turn.</summary>
        public static readonly ulong SideToMove;

        /// <summary>Key per remaining-goats-to-place count.</summary>
        public static readonly ulong[] GoatsToPlace = new ulong[CounterSlots];

        /// <summary>Key per captured-goat count.</summary>
        public static readonly ulong[] GoatsCaptured = new ulong[CounterSlots];

        static Zobrist()
        {
            var rng = new SplitMix64(0x9E3779B97F4A7C15UL);

            for (int node = 0; node < BoardTopology.NodeCount; node++)
                for (int piece = 0; piece < PieceTypeCount; piece++)
                    Piece[node, piece] = rng.Next();

            SideToMove = rng.Next();

            for (int i = 0; i < CounterSlots; i++) GoatsToPlace[i] = rng.Next();
            for (int i = 0; i < CounterSlots; i++) GoatsCaptured[i] = rng.Next();
        }

        /// <summary>Hashes a position from scratch. The search updates incrementally instead.</summary>
        public static ulong Compute(GameState state)
        {
            ulong hash = 0UL;

            for (int node = 0; node < BoardTopology.NodeCount; node++)
                hash ^= Piece[node, (int)state[node]];

            hash ^= GoatsToPlace[state.GoatsToPlace];
            hash ^= GoatsCaptured[Clamp(state.GoatsCaptured)];

            if (state.CurrentPlayer == Player.Tiger) hash ^= SideToMove;

            return hash;
        }

        /// <summary>
        /// A game configured to need more than 20 captures cannot happen (there
        /// are only 20 goats), but clamping keeps the lookup safe if the win
        /// threshold is ever set oddly.
        /// </summary>
        internal static int Clamp(int count) => count < 0 ? 0 : count >= CounterSlots ? CounterSlots - 1 : count;

        /// <summary>
        /// Small, fast, well-distributed generator. Used only to build the key
        /// tables once at startup, so quality matters more than speed.
        /// </summary>
        private struct SplitMix64
        {
            private ulong _state;

            public SplitMix64(ulong seed) => _state = seed;

            public ulong Next()
            {
                _state += 0x9E3779B97F4A7C15UL;
                ulong z = _state;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }
    }
}
