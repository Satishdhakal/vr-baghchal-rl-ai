using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public enum PieceType { Tiger, Goat }

[RequireComponent(typeof(Rigidbody))]
public class BaghchalPiece : MonoBehaviour
{
    public PieceType pieceType;

    [HideInInspector] public BaghchalNode currentNode;

    private XRGrabInteractable _grab;
    private Rigidbody _rb;
    private Vector3 _homePosition;

    void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _rb.useGravity = false;
        _rb.isKinematic = true;

        // Add collider if none exists (fbx may not have one)
        if (GetComponentInChildren<Collider>() == null)
        {
            var col = gameObject.AddComponent<SphereCollider>();
            col.radius = 0.01f;
        }

        _grab = GetComponent<XRGrabInteractable>();
        if (_grab == null)
            _grab = gameObject.AddComponent<XRGrabInteractable>();

        _grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
        _grab.trackRotation = false;
        _grab.throwOnDetach = false;
        _grab.enabled = false;

        _grab.selectEntered.AddListener(args => BoardManager.Instance.OnPieceGrabbed(this));
        _grab.selectExited.AddListener(args => BoardManager.Instance.OnPieceReleased(this));
    }

    void Start()
    {
        _homePosition = transform.position;
    }

    public void PlaceOnNode(BaghchalNode node)
    {
        if (currentNode != null)
            currentNode.occupant = null;

        currentNode = node;
        node.occupant = this;

        transform.position = node.transform.position;
        transform.rotation = Quaternion.identity;
        _rb.isKinematic = true;

        _homePosition = transform.position;
    }

    public void ReturnHome()
    {
        transform.position = _homePosition;
        _rb.isKinematic = true;
    }

    public void SetInteractable(bool on)
    {
        if (_grab != null)
            _grab.enabled = on;
    }
}
