using Unity.Netcode;
using UnityEngine;

public class NetworkMovingPlatform : NetworkBehaviour
{
    public Transform[] waypoints;
    public float speed = 3f;
    private int targetIndex = 0;

    void FixedUpdate()
    {
        if (!IsServer) return; // Server dictates movement

        if (waypoints.Length == 0) return;

        Transform target = waypoints[targetIndex];
        transform.position = Vector3.MoveTowards(transform.position, target.position, speed * Time.fixedDeltaTime);

        if (Vector3.Distance(transform.position, target.position) < 0.1f)
        {
            targetIndex = (targetIndex + 1) % waypoints.Length;
        }
    }
}