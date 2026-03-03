using UnityEngine;

public class JumpPad : MonoBehaviour
{
    [Header("Settings")]
    public float launchForce = 25f; // Adjust this to change jump height
    public Color activeColor = Color.cyan;
    private Color originalColor;
    private MeshRenderer meshRenderer;

    private void Start()
    {
        meshRenderer = GetComponent<MeshRenderer>();
        if (meshRenderer != null) originalColor = meshRenderer.material.color;
    }

    private void OnTriggerEnter(Collider other)
    {
        // Check if it's the player
        if (other.CompareTag("Player"))
        {
            if (other.TryGetComponent<PlayerMovement>(out var movement))
            {
                // We call a new specialized method on the player
                movement.LaunchPlayer(Vector3.up * launchForce);
                
                // Visual Feedback
                if (meshRenderer != null) StartCoroutine(FlashColor());
            }
        }
    }

    private System.Collections.IEnumerator FlashColor()
    {
        meshRenderer.material.color = activeColor;
        yield return new WaitForSeconds(0.2f);
        meshRenderer.material.color = originalColor;
    }
}