using Unity.Netcode;
using UnityEngine;

public class KillZone : NetworkBehaviour
{
    [Header("Settings")]
    public Vector3 fallbackRespawnPos = new Vector3(0, 5, 0);

    private void OnTriggerEnter(Collider other)
    {
        // Only the Server should handle the logic for respawning logic in Netcode
        if (!IsServer) return;

        // Check if the object that fell is a Player
        if (other.CompareTag("Player"))
        {
            if (other.TryGetComponent<PlayerMovement>(out var player))
            {
                // We grab the specific respawn position currently stored on THAT player.
                Vector3 targetPosition = player.defaultRespawnPos;

                // FIX: Changed from RespawnClientRpc to the new Unified RPC name: RespawnRpc
                player.RespawnRpc(targetPosition);
                
                Debug.Log($"[KillZone] Sent {other.name} to checkpoint at {targetPosition}");
            }
            else
            {
                // Fallback logic for objects tagged Player but missing the script
                var networkObject = other.GetComponent<NetworkObject>();
                if (networkObject != null)
                {
                    // Move the transform directly on the server; Netcode will sync it.
                    other.transform.position = fallbackRespawnPos;
                }
            }
        }
    }
}