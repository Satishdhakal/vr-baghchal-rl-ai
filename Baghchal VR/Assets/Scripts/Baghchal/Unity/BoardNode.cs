using UnityEngine;

namespace Baghchal.Unity
{
    /// <summary>
    /// Identifies a single board intersection GameObject with its logical
    /// index into Baghchal.Core.BoardTopology. Pure mapping — holds no game
    /// rules, no occupant tracking, no highlight/visual state.
    /// </summary>
    public sealed class BoardNode : MonoBehaviour
    {
        [SerializeField] private int _logicalIndex = -1;

        public int LogicalIndex => _logicalIndex;

        internal void SetLogicalIndex(int index) => _logicalIndex = index;
    }
}
