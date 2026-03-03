using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI; // Required for Image
using System.Collections; // Required for Coroutines

public class MeleeSystem : NetworkBehaviour
{
    [Header("Combat Settings")]
    public float attackRange = 3f;
    public int damageAmount = 20;
    public float knockbackStrength = 20f;
    public float attackRate = 0.5f;
    private float nextAttackTime;

    [Header("References")]
    public LayerMask playerLayer;
    public Camera playerCam;
    public Image hitMarkerImage;

    void Update()
    {
        // Only the owner of this player object can trigger an attack
        if (!IsOwner) return;

        if (Mouse.current.leftButton.wasPressedThisFrame && Time.time >= nextAttackTime)
        {
            // Trigger visual swing (Local only)
            GetComponentInChildren<MeleeVisuals>()?.TriggerAttackVisuals();
            
            Attack();
            nextAttackTime = Time.time + attackRate;
        }
    }

    private void Attack()
    {
        RaycastHit hit;
        // Perform a raycast to see if we hit another player
        if (Physics.Raycast(playerCam.transform.position, playerCam.transform.forward, out hit, attackRange, playerLayer))
        {
            if (hit.collider.TryGetComponent<PlayerMovement>(out var victim))
            {
                // 1. Local hit feedback (Instant response for the attacker)
                if (hitMarkerImage != null) StartCoroutine(FlashHitMarker());

                // 2. Calculate knockback direction
                Vector3 knockbackDir = (hit.transform.position - transform.position).normalized;
                knockbackDir.y = 0.5f; // Add a slight upward lift to the knockback

                // 3. FIX: Call the new Unified RPC system name
                // This tells the server to deduct health and apply forces to the victim
                victim.RequestDamageRpc(damageAmount, knockbackDir * knockbackStrength);
            }
        }
    }

    // Handles the brief visual flash of the hitmarker UI
    private IEnumerator FlashHitMarker()
    {
        hitMarkerImage.enabled = true;
        yield return new WaitForSeconds(0.1f);
        hitMarkerImage.enabled = false;
    }
}