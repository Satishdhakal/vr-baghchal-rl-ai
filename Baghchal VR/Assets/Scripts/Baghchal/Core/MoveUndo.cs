namespace Baghchal.Core
{
    /// <summary>
    /// Everything needed to reverse one ApplyMove. The board changes are all
    /// recoverable from the Move itself, so only the two values that are not —
    /// the previous result and hash — have to be carried.
    /// </summary>
    public readonly struct MoveUndo
    {
        public Move Move { get; }
        public GameResult PreviousResult { get; }
        public ulong PreviousHash { get; }

        public MoveUndo(Move move, GameResult previousResult, ulong previousHash)
        {
            Move = move;
            PreviousResult = previousResult;
            PreviousHash = previousHash;
        }
    }
}
