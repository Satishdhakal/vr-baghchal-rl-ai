using Baghchal.Core;
using UnityEngine;

namespace Baghchal.Unity
{
    /// <summary>
    /// Marks a spawned piece GameObject with the PieceType it represents and
    /// which logical node it currently visually occupies (-1 while unplaced,
    /// e.g. a goat still in reserve). Presentation-only bookkeeping — the
    /// authoritative occupant data lives in GameState.
    /// </summary>
    public sealed class PieceView : MonoBehaviour
    {
        public PieceType PieceType;
        public int CurrentNode = -1;
    }
}
