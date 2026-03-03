using UnityEngine;
using UnityEngine.InputSystem; // Required for the New Input System

public class BetterGravity : MonoBehaviour
{
    private Rigidbody rb;

    [Header("Gravity Settings")]
    [Tooltip("How much faster the player falls compared to regular gravity.")]
    [SerializeField] private float fallMultiplier = 2.5f; 
    
    [Tooltip("How much force is applied to pull the player down when they let go of Jump early.")]
    [SerializeField] private float lowJumpMultiplier = 2f; 

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    void FixedUpdate()
    {
        // 1. Snappy Falling
        // If the player is moving downwards (velocity.y < 0)
        if (rb.linearVelocity.y < 0)
        {
            // Apply extra force downwards to make the fall feel faster
            rb.AddForce(Vector3.down * fallMultiplier, ForceMode.Acceleration);
        }
        
        // 2. Variable Jump Height
        // If moving upwards but the Space key is NOT being held
        else if (rb.linearVelocity.y > 0 && !Keyboard.current.spaceKey.isPressed)
        {
            // Pull the player down faster to end the jump early
            rb.AddForce(Vector3.down * lowJumpMultiplier, ForceMode.Acceleration);
        }
    }
}