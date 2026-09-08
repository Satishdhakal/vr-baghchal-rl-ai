using System.Collections.Generic;
using Baghchal.Core;
using UnityEngine;

namespace Baghchal.Unity
{
    /// <summary>
    /// Presentation-only piece spawner and synchronizer. Instantiates Tiger
    /// and Goat GameObjects to match a GameState and repositions them as
    /// moves are applied. Holds no rules of its own — everything here is
    /// driven by GameState/Move data produced by Baghchal.Core.
    /// </summary>
    public sealed class PieceSpawner : MonoBehaviour
    {
        [SerializeField] private BoardController _board;
        [SerializeField] private GameObject _tigerPrefab;
        [SerializeField] private GameObject _goatPrefab;
        [SerializeField] private Transform _tigerContainer;
        [SerializeField] private Transform _goatReserve;
        [SerializeField] private Renderer _boardSurface;

        [Tooltip("Piece sizes are set as a fraction of the distance between adjacent nodes (measured at spawn time), not an absolute size. BoardRoot's scale silently multiplies any child's size unless compensated for, and this keeps pieces proportionate even if the board is ever rescaled.")]
        [SerializeField] private float _tigerSizeFraction = 0.7f;
        [SerializeField] private float _goatSizeFraction = 0.55f;
        [SerializeField] private float _reserveSpacingFraction = 0.75f;

        [Tooltip("Tiny gap between a piece and the board, as a fraction of node spacing. The tokens are flat, so resting them exactly on the surface would make them z-fight with the board texture.")]
        [SerializeField] private float _surfaceLiftFraction = 0.02f;

        private readonly PieceView[] _onBoard = new PieceView[BoardTopology.NodeCount];
        private readonly List<PieceView> _reserveGoats = new();
        private float _nodeSpacing;
        private PieceView _pendingPlacement;

        /// <summary>All goats still waiting to be placed, nearest-first in spawn order.</summary>
        public IReadOnlyList<PieceView> ReserveGoats => _reserveGoats;

        /// <summary>
        /// Spawns 4 tigers at their starting corners and 20 goats waiting in
        /// reserve, matching a freshly-created GameState. Called by
        /// GameController rather than from Start, so game startup happens in
        /// one known order.
        /// </summary>
        public void SpawnInitialPieces()
        {
            _nodeSpacing = ComputeNodeSpacing();

            foreach (int corner in BoardTopology.TigerStartNodes)
                SpawnOnBoard(_tigerPrefab, PieceType.Tiger, corner);

            for (int i = 0; i < GameState.TotalGoats; i++)
                SpawnReserveGoat(i);
        }

        /// <summary>
        /// Names the specific reserve token the next PlaceGoat move should
        /// consume. Without this the spawner would move an arbitrary reserve
        /// goat onto the board rather than the one the player actually
        /// dragged there.
        /// </summary>
        public void NotifyPendingPlacement(PieceView view) => _pendingPlacement = view;

        private float ComputeNodeSpacing()
        {
            int a = BoardTopology.TigerStartNodes[0];
            int b = BoardTopology.Neighbors[a][0];
            return Vector3.Distance(_board.GetNodeTransform(a).position, _board.GetNodeTransform(b).position);
        }

        /// <summary>
        /// Where a piece standing on a node should sit: the node's horizontal
        /// position, but always at the board's surface height. The hand-placed
        /// nodes vary in height by a noticeable fraction of the board's width,
        /// so taking their Y directly would leave pieces at uneven heights.
        /// </summary>
        private Vector3 PlacementPosition(int node)
        {
            Vector3 nodePosition = _board.GetNodeTransform(node).position;
            return new Vector3(nodePosition.x, BoardSurfaceY, nodePosition.z);
        }

        private float BoardSurfaceY =>
            _boardSurface.bounds.center.y + _boardSurface.bounds.extents.y + _nodeSpacing * _surfaceLiftFraction;

        /// <summary>Distance between adjacent nodes; the natural unit for snap tolerances.</summary>
        public float NodeSpacing => _nodeSpacing;

        public PieceView PieceAt(int node) => _onBoard[node];

        /// <summary>Where a piece should visually rest for a given node. Used by input handling to snap a dragged piece.</summary>
        public Vector3 RestingPositionFor(int node) => PlacementPosition(node);

        /// <summary>
        /// The node nearest the given world point, ignoring height, or -1 if
        /// nothing is within maxDistance.
        /// </summary>
        public int NearestNode(Vector3 worldPoint, float maxDistance)
        {
            int best = -1;
            float bestSqr = maxDistance * maxDistance;

            for (int node = 0; node < BoardTopology.NodeCount; node++)
            {
                Vector3 delta = _board.GetNodeTransform(node).position - worldPoint;
                delta.y = 0f;

                if (delta.sqrMagnitude < bestSqr)
                {
                    bestSqr = delta.sqrMagnitude;
                    best = node;
                }
            }

            return best;
        }

        /// <summary>Moves/removes visuals to match a move already applied to GameState.</summary>
        public void ApplyVisualMove(Move move)
        {
            switch (move.Type)
            {
                case MoveType.PlaceGoat:
                    PlaceOnNode(TakeReserveGoat(), move.To);
                    break;

                case MoveType.MoveGoat:
                case MoveType.MoveTiger:
                    PlaceOnNode(TakeFromBoard(move.From), move.To);
                    break;

                case MoveType.CaptureTiger:
                    Destroy(TakeFromBoard(move.CapturedNode).gameObject);
                    PlaceOnNode(TakeFromBoard(move.From), move.To);
                    break;
            }
        }

        private void SpawnOnBoard(GameObject prefab, PieceType type, int node)
        {
            Vector3 position = PlacementPosition(node);
            var instance = Instantiate(prefab, position, Quaternion.identity, _tigerContainer);
            NormalizePiece(instance.transform, _nodeSpacing * _tigerSizeFraction);
            SitOnBoardSurface(instance.transform, position);
            var view = instance.GetComponent<PieceView>();
            view.PieceType = type;
            _onBoard[node] = view;
            view.CurrentNode = node;
        }

        private void SpawnReserveGoat(int index)
        {
            float spacing = _nodeSpacing * _reserveSpacingFraction;
            var offset = new Vector3((index % 5) * spacing, 0f, (index / 5) * spacing);
            Vector3 target = _goatReserve.position + offset;
            var instance = Instantiate(_goatPrefab, target, Quaternion.identity, _goatReserve);
            NormalizePiece(instance.transform, _nodeSpacing * _goatSizeFraction);
            SitOnBoardSurface(instance.transform, target);
            var view = instance.GetComponent<PieceView>();
            view.PieceType = PieceType.Goat;
            view.CurrentNode = -1;
            _reserveGoats.Add(view);
        }

        /// <summary>
        /// Forces a piece upright and sized to targetMaxDimension in world
        /// space, regardless of the arbitrary rotation/scale (including
        /// negative scale) baked into the source prefab, and regardless of
        /// the container's non-uniform scale. Measures actual rendered
        /// bounds rather than trusting transform values, so it works for any
        /// model whatever units it was authored in.
        /// </summary>
        private static void NormalizePiece(Transform t, float targetMaxDimension)
        {
            // Align to the parent's axes, not the world's. BoardRoot is rotated,
            // and a child whose world rotation is forced upright would no longer
            // have its localScale axes lined up with the parent's scale axes,
            // which silently distorts the mesh.
            t.localRotation = Quaternion.identity;
            SetWorldScale(t, Vector3.one);

            if (!TryGetWorldBounds(t, out Bounds bounds)) return;

            float maxDimension = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            if (maxDimension <= Mathf.Epsilon) return;

            SetWorldScale(t, Vector3.one * (targetMaxDimension / maxDimension));
        }

        /// <summary>Rests the piece's base at the given point rather than centring its pivot there.</summary>
        private static void SitOnBoardSurface(Transform t, Vector3 surfacePoint)
        {
            if (!TryGetWorldBounds(t, out Bounds bounds)) return;
            t.position += new Vector3(0f, surfacePoint.y - (bounds.center.y - bounds.extents.y), 0f);
        }

        private static bool TryGetWorldBounds(Transform t, out Bounds bounds)
        {
            var renderers = t.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                bounds = default;
                return false;
            }

            bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);

            return true;
        }

        /// <summary>
        /// Sets localScale so the resulting world-space size equals
        /// targetWorldScale, cancelling out the parent hierarchy's scale.
        /// Uses absolute values so a prefab authored with negative scale
        /// (which would render inside-out) comes out correct.
        /// </summary>
        private static void SetWorldScale(Transform t, Vector3 targetWorldScale)
        {
            Vector3 parentLossyScale = t.parent != null ? t.parent.lossyScale : Vector3.one;
            t.localScale = new Vector3(
                targetWorldScale.x / Mathf.Abs(parentLossyScale.x),
                targetWorldScale.y / Mathf.Abs(parentLossyScale.y),
                targetWorldScale.z / Mathf.Abs(parentLossyScale.z));
        }

        /// <summary>
        /// The token to move onto the board for a PlaceGoat: whichever one
        /// the player dragged if that was recorded, otherwise the next in
        /// reserve (used when a move comes from code rather than a drag).
        /// </summary>
        private PieceView TakeReserveGoat()
        {
            PieceView view = _pendingPlacement != null && _reserveGoats.Contains(_pendingPlacement)
                ? _pendingPlacement
                : _reserveGoats[0];

            _pendingPlacement = null;
            _reserveGoats.Remove(view);
            return view;
        }

        private PieceView TakeFromBoard(int node)
        {
            PieceView view = _onBoard[node];
            _onBoard[node] = null;
            return view;
        }

        private void PlaceOnNode(PieceView view, int node)
        {
            Vector3 position = PlacementPosition(node);
            view.transform.position = position;
            SitOnBoardSurface(view.transform, position);
            view.CurrentNode = node;
            _onBoard[node] = view;
        }
    }
}
