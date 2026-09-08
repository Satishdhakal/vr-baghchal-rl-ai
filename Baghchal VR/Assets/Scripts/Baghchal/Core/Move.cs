using System;

namespace Baghchal.Core
{
    /// <summary>
    /// A single, self-contained Baghchal move. Carries everything needed to
    /// apply it to a GameState without touching any Unity object.
    /// </summary>
    public readonly struct Move : IEquatable<Move>
    {
        public const int NoNode = -1;

        public MoveType Type { get; }
        public int From { get; }
        public int To { get; }

        /// <summary>The goat's node when Type == CaptureTiger; NoNode otherwise.</summary>
        public int CapturedNode { get; }

        private Move(MoveType type, int from, int to, int capturedNode)
        {
            Type = type;
            From = from;
            To = to;
            CapturedNode = capturedNode;
        }

        public static Move PlaceGoat(int to) =>
            new Move(MoveType.PlaceGoat, NoNode, to, NoNode);

        public static Move MoveGoat(int from, int to) =>
            new Move(MoveType.MoveGoat, from, to, NoNode);

        public static Move MoveTiger(int from, int to) =>
            new Move(MoveType.MoveTiger, from, to, NoNode);

        public static Move CaptureTiger(int from, int over, int to) =>
            new Move(MoveType.CaptureTiger, from, to, over);

        public bool IsCapture => Type == MoveType.CaptureTiger;

        public bool Equals(Move other) =>
            Type == other.Type && From == other.From && To == other.To && CapturedNode == other.CapturedNode;

        public override bool Equals(object obj) => obj is Move other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(Type, From, To, CapturedNode);

        public override string ToString() => Type switch
        {
            MoveType.PlaceGoat => $"PlaceGoat(-> {To})",
            MoveType.MoveGoat => $"MoveGoat({From} -> {To})",
            MoveType.MoveTiger => $"MoveTiger({From} -> {To})",
            MoveType.CaptureTiger => $"CaptureTiger({From} -> {To}, over {CapturedNode})",
            _ => "Move(?)"
        };
    }
}
