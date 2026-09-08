using Baghchal.Core;
using UnityEngine;

namespace Baghchal.Unity
{
    /// <summary>
    /// Thin presentation-layer bridge between the pure Baghchal.Core rules
    /// engine and the manually-placed Node_00..Node_24 scene objects.
    /// Contains no rules of its own: it maps logical node indices to the
    /// existing Transforms so a future sync step can move piece GameObjects
    /// to match a GameState, e.g. "tiger moved 0 -> 5" becomes
    /// "move the Tiger GameObject to GetNodeTransform(5).position".
    ///
    /// Attach to BoardRoot. Node_00..Node_24 must be its direct children.
    /// </summary>
    public sealed class BoardController : MonoBehaviour
    {
        private const string NodeNameFormat = "Node_{0:D2}";

        private readonly Transform[] _nodeTransforms = new Transform[BoardTopology.NodeCount];

        public GameState State { get; private set; }

        public Transform GetNodeTransform(int logicalIndex) => _nodeTransforms[logicalIndex];

        private void Awake()
        {
            DiscoverNodes();
            State = GameState.CreateInitial();
        }

        private void DiscoverNodes()
        {
            for (int i = 0; i < BoardTopology.NodeCount; i++)
            {
                string nodeName = string.Format(NodeNameFormat, i);
                Transform nodeTransform = transform.Find(nodeName);

                if (nodeTransform == null)
                {
                    Debug.LogError($"[BoardController] Missing node '{nodeName}' under {name}. " +
                                    "Board mapping will be incomplete.", this);
                    continue;
                }

                var boardNode = nodeTransform.GetComponent<BoardNode>();
                if (boardNode == null)
                    boardNode = nodeTransform.gameObject.AddComponent<BoardNode>();

                boardNode.SetLogicalIndex(i);
                _nodeTransforms[i] = nodeTransform;
            }
        }
    }
}
