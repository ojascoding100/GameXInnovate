using UnityEngine;

public class Checkpoint : MonoBehaviour
{
    [Header("Shader Settings")]
    [ColorUsage(true, true)] // Enables HDR color picker in Inspector
    public Color activeColor = Color.green * 2.0f; // Multiplied for HDR glow
    [ColorUsage(true, true)]
    public Color inactiveColor = Color.red * 1.5f;

    private MeshRenderer meshRenderer;
    private Material instanceMaterial;

    private void Start()
    {
        meshRenderer = GetComponent<MeshRenderer>();
        
        if (meshRenderer != null)
        {
            // Create a material instance so we don't change the color for ALL checkpoints at once
            instanceMaterial = meshRenderer.material;
            instanceMaterial.SetColor("_GlowColor", inactiveColor);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            var movement = other.GetComponent<PlayerMovement>();
            
            // Only trigger if it's the local player (the one who 'owns' the movement)
            if (movement != null && movement.IsOwner)
            {
                // 1. Update the player's respawn coordinate
                movement.defaultRespawnPos = transform.position + new Vector3(0, 2f, 0);
                
                // 2. Visual Feedback: Update the Shader property
                if (instanceMaterial != null)
                {
                    instanceMaterial.SetColor("_GlowColor", activeColor);
                }
                
                Debug.Log("Checkpoint Saved!");
            }
        }
    }

    private void OnDestroy()
    {
        // Clean up the instantiated material when the object is destroyed
        if (instanceMaterial != null)
        {
            Destroy(instanceMaterial);
        }
    }
}