using UnityEngine;

public class GizmoExample : MonoBehaviour
{
    public float gizmoRadius = 0.5f;
    public Color gizmoColor = Color.yellow;
    public Transform targetObject;

    // Drawn when the object is selected
    private void OnDrawGizmosSelected()
    {
        // Set the color of the gizmo1
        Gizmos.color = gizmoColor;
        
        // Draw a sphere at this object's position
        Gizmos.DrawSphere(transform.position, gizmoRadius);

        // Draw a line to a target object if assigned
        if (targetObject != null)
        {
            Gizmos.DrawLine(transform.position, targetObject.position);
        }
    }
}