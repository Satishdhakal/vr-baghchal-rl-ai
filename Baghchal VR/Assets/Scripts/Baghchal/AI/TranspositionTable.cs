using Baghchal.Core;

namespace Baghchal.AI
{
    /// <summary>How a stored score relates to the true value of the position.</summary>
    public enum ScoreBound
    {
        /// <summary>The search completed without cutoff — the score is exact.</summary>
        Exact,

        /// <summary>A beta cutoff: the true value is at least this high.</summary>
        LowerBound,

        /// <summary>No move beat alpha: the true value is at most this high.</summary>
        UpperBound
    }

    /// <summary>
    /// Caches results for positions already searched. Baghchal transposes
    /// heavily — the same position arises from many different move orders —
    /// so this both skips repeated work and, just as importantly, supplies a
    /// best-move hint that makes alpha-beta prune far more aggressively.
    ///
    /// Fixed-size and always-replace: simple, allocation-free after
    /// construction, and good enough at this scale.
    /// </summary>
    public sealed class TranspositionTable
    {
        private struct Entry
        {
            public ulong Hash;
            public int Score;
            public short Depth;
            public ScoreBound Bound;
            public Move BestMove;
            public bool HasMove;
        }

        private readonly Entry[] _entries;
        private readonly ulong _mask;

        /// <param name="sizeInEntries">Rounded down to a power of two so indexing is a mask rather than a modulo.</param>
        public TranspositionTable(int sizeInEntries = 1 << 18)
        {
            int size = 1;
            while (size * 2 <= sizeInEntries) size *= 2;
            _entries = new Entry[size];
            _mask = (ulong)(size - 1);
        }

        public void Clear() => System.Array.Clear(_entries, 0, _entries.Length);

        public bool TryGet(ulong hash, out int score, out int depth, out ScoreBound bound, out Move bestMove, out bool hasMove)
        {
            ref Entry entry = ref _entries[hash & _mask];

            score = entry.Score;
            depth = entry.Depth;
            bound = entry.Bound;
            bestMove = entry.BestMove;
            hasMove = entry.HasMove;

            return entry.Hash == hash && hash != 0UL;
        }

        public void Store(ulong hash, int score, int depth, ScoreBound bound, Move bestMove, bool hasMove)
        {
            ref Entry entry = ref _entries[hash & _mask];

            // Prefer deeper results for the same position; otherwise overwrite,
            // which keeps recent (and so most relevant) work in the table.
            if (entry.Hash == hash && entry.Depth > depth) return;

            entry.Hash = hash;
            entry.Score = score;
            entry.Depth = (short)depth;
            entry.Bound = bound;
            entry.BestMove = bestMove;
            entry.HasMove = hasMove;
        }
    }
}
