using Unity.Netcode;
using UnityEngine;

public class MovingPlatformHandler : NetworkBehaviour
{
    private PlayerMovement movement;

    void Awake()
    {
        // Cache the movement script on the player
        movement = GetComponent<PlayerMovement>();
    }

    private void OnCollisionEnter(Collision collision)
    {
        // Only the Server is allowed to re-parent NetworkObjects
        if (!IsServer) return;

        if (collision.gameObject.CompareTag("MovingPlatform"))
        {
            // Set the platform as the parent (Server-side)
            // Netcode will automatically sync this parent change to all clients
            transform.SetParent(collision.transform);
        }
    }

    private void OnCollisionStay(Collision collision)
    {
        // Velocity updates can be handled by the Owner for better responsiveness
        if (!IsOwner) return;

        if (collision.gameObject.CompareTag("MovingPlatform"))
        {
            if (collision.rigidbody != null)
            {
                // Pass velocity to the movement script to maintain physics 'wake' state
                movement.SetPlatformVelocity(collision.rigidbody.linearVelocity);
            }
        }
    }

    private void OnCollisionExit(Collision collision)
    {
        // Only the Server is allowed to re-parent NetworkObjects
        if (!IsServer) return;

        if (collision.gameObject.CompareTag("MovingPlatform"))
        {
            // Remove parent on the server
            transform.SetParent(null);
            
            // Re-sort the player back into the main scene 
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(
                gameObject, 
                UnityEngine.SceneManagement.SceneManager.GetActiveScene()
            );
            
            // Reset velocity (This should be done via an RPC if not the owner, 
            // but since we're on the server, we call a method that the Owner Update() will see)
            ResetVelocityRpc();
        }
    }

    [Rpc(SendTo.Owner)]
    private void ResetVelocityRpc()
    {
        movement.SetPlatformVelocity(Vector3.zero);
    }
}