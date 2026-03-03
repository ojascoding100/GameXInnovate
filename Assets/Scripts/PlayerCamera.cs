using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCamera : NetworkBehaviour
{
    [Header("Settings")]
    public float mouseSensitivity = 25f;
    public Transform playerBody;
    public Camera actualCamera; // Drag the 'Main Camera' child here

    private float xRotation = 0f;

    public override void OnNetworkSpawn()
    {
        if (!IsOwner)
        {
            // If actualCamera isn't assigned, try to find it in children
            if (actualCamera == null) actualCamera = GetComponentInChildren<Camera>();

            if (actualCamera != null)
            {
                actualCamera.enabled = false;
                if (actualCamera.TryGetComponent<AudioListener>(out AudioListener listener))
                {
                    listener.enabled = false;
                }
            }
            return;
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        if (!IsOwner) return;

        // Get mouse delta
        Vector2 mouseDelta = Mouse.current.delta.ReadValue() * mouseSensitivity * Time.deltaTime;

        float mouseX = mouseDelta.x;
        float mouseY = mouseDelta.y;

        // Vertical rotation (Look Up/Down)
        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -90f, 90f);

        // Apply Vertical rotation to this Pivot
        transform.localRotation = Quaternion.Euler(xRotation, 0f, 0f); 

        // Apply Horizontal rotation to the Player Body
        if (playerBody != null)
        {
            playerBody.Rotate(Vector3.up * mouseX);
        }
    }
}