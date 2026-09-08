using System.Collections.Generic;

namespace Baghchal.Core
{
    /// <summary>One possible tiger capture jump originating from a given node.</summary>
    public readonly struct CaptureOption
    {
        public readonly int Over;
        public readonly int To;

        public CaptureOption(int over, int to)
        {
            Over = over;
            To = to;
        }
    }

    /// <summary>
    /// Explicit, hardcoded representation of the 25-node Baghchal board graph
    /// (the traditional Alquerque-style grid: full horizontal/vertical lines,
    /// plus diagonals at every node where row + col is even).
    ///
    /// Node indices correspond to a 5x5 grid, index = row * 5 + col, row/col
    /// in 0..4, row 0 = top, col 0 = left. This matches the scene's
    /// Node_00 .. Node_24 naming directly (Node_00 = index 0, Node_24 = index 24).
    ///
    /// This data was generated once from that (row, col) geometry and verified
    /// for edge symmetry and expected degree distribution (corners = 3,
    /// center/inner-diamond = 8, outer edge-midpoints = 5), then hardcoded
    /// below. Nothing at runtime computes connectivity from coordinates.
    /// </summary>
    public static class BoardTopology
    {
        public const int NodeCount = 25;

        public static readonly int[] TigerStartNodes = { 0, 4, 20, 24 };

        public static readonly IReadOnlyList<int>[] Neighbors =
        {
            /*  0 */ new[] { 1, 5, 6 },
            /*  1 */ new[] { 0, 2, 6 },
            /*  2 */ new[] { 1, 3, 6, 7, 8 },
            /*  3 */ new[] { 2, 4, 8 },
            /*  4 */ new[] { 3, 8, 9 },
            /*  5 */ new[] { 0, 6, 10 },
            /*  6 */ new[] { 0, 1, 2, 5, 7, 10, 11, 12 },
            /*  7 */ new[] { 2, 6, 8, 12 },
            /*  8 */ new[] { 2, 3, 4, 7, 9, 12, 13, 14 },
            /*  9 */ new[] { 4, 8, 14 },
            /* 10 */ new[] { 5, 6, 11, 15, 16 },
            /* 11 */ new[] { 6, 10, 12, 16 },
            /* 12 */ new[] { 6, 7, 8, 11, 13, 16, 17, 18 },
            /* 13 */ new[] { 8, 12, 14, 18 },
            /* 14 */ new[] { 8, 9, 13, 18, 19 },
            /* 15 */ new[] { 10, 16, 20 },
            /* 16 */ new[] { 10, 11, 12, 15, 17, 20, 21, 22 },
            /* 17 */ new[] { 12, 16, 18, 22 },
            /* 18 */ new[] { 12, 13, 14, 17, 19, 22, 23, 24 },
            /* 19 */ new[] { 14, 18, 24 },
            /* 20 */ new[] { 15, 16, 21 },
            /* 21 */ new[] { 16, 20, 22 },
            /* 22 */ new[] { 16, 17, 18, 21, 23 },
            /* 23 */ new[] { 18, 22, 24 },
            /* 24 */ new[] { 18, 19, 23 },
        };

        /// <summary>
        /// For each node, the set of (over, landing) pairs a tiger standing
        /// there could jump through. A pair is only a legal capture at
        /// runtime if "over" currently holds a goat and "to" is empty.
        /// </summary>
        public static readonly IReadOnlyList<CaptureOption>[] CaptureOptions =
        {
            /*  0 */ new[] { new CaptureOption(1, 2), new CaptureOption(5, 10), new CaptureOption(6, 12) },
            /*  1 */ new[] { new CaptureOption(2, 3), new CaptureOption(6, 11) },
            /*  2 */ new[] { new CaptureOption(1, 0), new CaptureOption(3, 4), new CaptureOption(6, 10), new CaptureOption(7, 12), new CaptureOption(8, 14) },
            /*  3 */ new[] { new CaptureOption(2, 1), new CaptureOption(8, 13) },
            /*  4 */ new[] { new CaptureOption(3, 2), new CaptureOption(8, 12), new CaptureOption(9, 14) },
            /*  5 */ new[] { new CaptureOption(6, 7), new CaptureOption(10, 15) },
            /*  6 */ new[] { new CaptureOption(7, 8), new CaptureOption(11, 16), new CaptureOption(12, 18) },
            /*  7 */ new[] { new CaptureOption(6, 5), new CaptureOption(8, 9), new CaptureOption(12, 17) },
            /*  8 */ new[] { new CaptureOption(7, 6), new CaptureOption(12, 16), new CaptureOption(13, 18) },
            /*  9 */ new[] { new CaptureOption(8, 7), new CaptureOption(14, 19) },
            /* 10 */ new[] { new CaptureOption(5, 0), new CaptureOption(6, 2), new CaptureOption(11, 12), new CaptureOption(15, 20), new CaptureOption(16, 22) },
            /* 11 */ new[] { new CaptureOption(6, 1), new CaptureOption(12, 13), new CaptureOption(16, 21) },
            /* 12 */ new[] { new CaptureOption(6, 0), new CaptureOption(7, 2), new CaptureOption(8, 4), new CaptureOption(11, 10), new CaptureOption(13, 14), new CaptureOption(16, 20), new CaptureOption(17, 22), new CaptureOption(18, 24) },
            /* 13 */ new[] { new CaptureOption(8, 3), new CaptureOption(12, 11), new CaptureOption(18, 23) },
            /* 14 */ new[] { new CaptureOption(8, 2), new CaptureOption(9, 4), new CaptureOption(13, 12), new CaptureOption(18, 22), new CaptureOption(19, 24) },
            /* 15 */ new[] { new CaptureOption(10, 5), new CaptureOption(16, 17) },
            /* 16 */ new[] { new CaptureOption(11, 6), new CaptureOption(12, 8), new CaptureOption(17, 18) },
            /* 17 */ new[] { new CaptureOption(12, 7), new CaptureOption(16, 15), new CaptureOption(18, 19) },
            /* 18 */ new[] { new CaptureOption(12, 6), new CaptureOption(13, 8), new CaptureOption(17, 16) },
            /* 19 */ new[] { new CaptureOption(14, 9), new CaptureOption(18, 17) },
            /* 20 */ new[] { new CaptureOption(15, 10), new CaptureOption(16, 12), new CaptureOption(21, 22) },
            /* 21 */ new[] { new CaptureOption(16, 11), new CaptureOption(22, 23) },
            /* 22 */ new[] { new CaptureOption(16, 10), new CaptureOption(17, 12), new CaptureOption(18, 14), new CaptureOption(21, 20), new CaptureOption(23, 24) },
            /* 23 */ new[] { new CaptureOption(18, 13), new CaptureOption(22, 21) },
            /* 24 */ new[] { new CaptureOption(18, 12), new CaptureOption(19, 14), new CaptureOption(23, 22) },
        };
    }
}
