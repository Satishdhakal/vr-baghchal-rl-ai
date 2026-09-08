using Baghchal.Core;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Baghchal.Unity
{
    /// <summary>
    /// Makes one goat token grabbable — by hand up close or by pointing a
    /// controller ray at it — and turns a release into a Baghchal move.
    /// Decides nothing about legality itself: it works out which node the
    /// player dropped on, hands the corresponding Move to GameController, and
    /// snaps back if the engine rejects it.
    /// </summary>
    [RequireComponent(typeof(PieceView))]
    public sealed class GoatGrabHandler : MonoBehaviour
    {
        private GameController _game;
        private PieceSpawner _spawner;
        private PieceView _view;
        private XRGrabInteractable _grab;
        private Rigidbody _body;
        private Collider _collider;

        private float _snapRadiusFraction;
        private Vector3 _positionBeforeGrab;

        internal void Initialize(GameController game, PieceSpawner spawner, float snapRadiusFraction)
        {
            _game = game;
            _spawner = spawner;
            _snapRadiusFraction = snapRadiusFraction;
            _view = GetComponent<PieceView>();
            _collider = GetComponent<Collider>();

            _body = GetComponent<Rigidbody>();
            if (_body == null) _body = gameObject.AddComponent<Rigidbody>();
            _body.useGravity = false;
            _body.isKinematic = true;

            _grab = GetComponent<XRGrabInteractable>();
            if (_grab == null) _grab = gameObject.AddComponent<XRGrabInteractable>();

            // Instantaneous tracking keeps the token glued to the ray/hand,
            // which reads far better than physics following for a board game.
            _grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
            _grab.trackRotation = false;
            _grab.throwOnDetach = false;
            _grab.useDynamicAttach = true;

            _grab.selectEntered.AddListener(OnGrabbed);
            _grab.selectExited.AddListener(OnReleased);
        }

        private void OnDestroy()
        {
            if (_grab == null) return;
            _grab.selectEntered.RemoveListener(OnGrabbed);
            _grab.selectExited.RemoveListener(OnReleased);
        }

        private void OnGrabbed(SelectEnterEventArgs args)
        {
            _positionBeforeGrab = transform.position;
        }

        private void OnReleased(SelectExitEventArgs args)
        {
            Vector3 dropPoint = ResolveDropPoint(args);

            if (!TryBuildMove(dropPoint, out Move move))
            {
                SnapBack();
                return;
            }

            // Claim the placement before the move is applied, so the spawner
            // moves this token onto the board rather than some other one
            // still sitting in the reserve pile.
            if (move.Type == MoveType.PlaceGoat)
                _spawner.NotifyPendingPlacement(_view);

            if (!_game.TryPlayerMove(move))
            {
                _spawner.NotifyPendingPlacement(null);
                SnapBack();
            }

            // On success GameController has already told PieceSpawner where
            // this token belongs, so there is nothing to position here.
        }

        /// <summary>
        /// Where the player meant to drop the piece. When released from a
        /// controller ray, that is the point on the board being pointed at —
        /// far more precise than the token's own floating position. Falls
        /// back to the token itself for a direct hand grab.
        /// </summary>
        private Vector3 ResolveDropPoint(SelectExitEventArgs args)
        {
            Transform interactor = args.interactorObject?.transform;
            if (interactor == null) return transform.position;

            // The grabbed token sits on the ray and would be hit first.
            bool colliderWasEnabled = _collider != null && _collider.enabled;
            if (colliderWasEnabled) _collider.enabled = false;

            bool hitSomething = Physics.Raycast(
                interactor.position, interactor.forward, out RaycastHit hit, 20f, ~0, QueryTriggerInteraction.Ignore);

            if (colliderWasEnabled) _collider.enabled = true;

            return hitSomething ? hit.point : transform.position;
        }

        private bool TryBuildMove(Vector3 dropPoint, out Move move)
        {
            move = default;
            if (_game == null || !_game.IsPlayerTurn) return false;

            int target = _spawner.NearestNode(dropPoint, _spawner.NodeSpacing * _snapRadiusFraction);
            if (target < 0) return false;

            GameState state = _game.State;

            if (state.Phase == GamePhase.Placement)
            {
                if (_view.CurrentNode >= 0) return false; // already on the board
                move = Move.PlaceGoat(target);
                return true;
            }

            if (_view.CurrentNode < 0) return false; // shouldn't happen after placement
            move = Move.MoveGoat(_view.CurrentNode, target);
            return true;
        }

        private void SnapBack()
        {
            transform.position = _view.CurrentNode >= 0
                ? _spawner.RestingPositionFor(_view.CurrentNode)
                : _positionBeforeGrab;
        }
    }
}
