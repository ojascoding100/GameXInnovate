using Unity.Netcode;
using UnityEngine;

public class NetworkSpinningObstacle : NetworkBehaviour
{
    public Vector3 rotationAxis = Vector3.up;
    public float rpm = 30f;
    public float knockbackStrength = 15f;

    void Update()
    {
        // Rotation is constant; doing this locally on all clients is efficient.
        // If precise synchronization is needed, use a NetworkTransform component.
        transform.Rotate(rotationAxis * (rpm * 6 * Time.deltaTime));
    }

    private void OnCollisionEnter(Collision collision)
    {
        // Only the Server should calculate and trigger knockback to maintain authority
        if (!IsServer) return;

        if (collision.gameObject.CompareTag("Player"))
        {
            var player = collision.gameObject.GetComponent<PlayerMovement>();
            if (player != null)
            {
                // Calculate direction away from the center of the obstacle
                Vector3 dir = (collision.transform.position - transform.position).normalized;
                
                // FIX: Updated to the new Unified RPC name
                // This sends the command to the specific client owning that player
                player.ApplyKnockbackRpc(dir * knockbackStrength + Vector3.up * 5f);
                
                Debug.Log($"[Obstacle] Applied Unified RPC knockback to {collision.gameObject.name}");
            }
        }
    }
}