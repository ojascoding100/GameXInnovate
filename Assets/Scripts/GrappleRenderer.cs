using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class GrappleRenderer : NetworkBehaviour
{
    private LineRenderer lineRenderer;
    public Transform gunTip;
    
    // Sync the grapple point so other clients can draw the rope
    private NetworkVariable<Vector3> syncedGrapplePoint = new NetworkVariable<Vector3>(
        Vector3.zero, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    private NetworkVariable<bool> isGrappling = new NetworkVariable<bool>(
        false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    void Awake()
    {
        lineRenderer = GetComponent<LineRenderer>();
        lineRenderer.positionCount = 0; // Start hidden
    }

    // This is called by your PlayerMovement script
    public void SetGrapplePoint(Vector3 point, bool active)
    {
        if (!IsOwner) return;
        syncedGrapplePoint.Value = point;
        isGrappling.Value = active;
    }

    void LateUpdate()
    {
        // Both the owner and observers draw the line based on the synced variables
        if (isGrappling.Value)
        {
            DrawRope();
        }
        else
        {
            lineRenderer.positionCount = 0;
        }
    }

    void DrawRope()
    {
        lineRenderer.positionCount = 2;
        lineRenderer.SetPosition(0, gunTip.position);
        lineRenderer.SetPosition(1, syncedGrapplePoint.Value);
    }
}