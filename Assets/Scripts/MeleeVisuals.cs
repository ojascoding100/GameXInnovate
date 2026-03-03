using Unity.Netcode;
using UnityEngine;

public class MeleeVisuals : NetworkBehaviour
{
    [Header("Animation Settings")]
    public Transform weaponAnchor;
    public Vector3 punchOffset = new Vector3(0, 0, 0.5f);
    public float speed = 10f;

    [Header("FX")]
    public ParticleSystem slashEffect;

    private Vector3 originalPos;
    private bool isVisualizing;

    void Start()
    {
        if (weaponAnchor != null) originalPos = weaponAnchor.localPosition;
    }

    // Called by MeleeSystem.cs
    public void TriggerAttackVisuals()
    {
        // 1. Show it to ourselves immediately
        PlayLocalAttack();

        // 2. Tell the server to tell everyone else
        TriggerAttackServerRpc();
    }

    [ServerRpc]
    private void TriggerAttackServerRpc()
    {
        TriggerAttackClientRpc();
    }

    [ClientRpc]
    private void TriggerAttackClientRpc()
    {
        // Don't play it again if we are the one who started it (already played locally)
        if (!IsOwner) PlayLocalAttack();
    }

    private void PlayLocalAttack()
    {
        StopAllCoroutines();
        StartCoroutine(PunchAnimation());
        if (slashEffect != null) slashEffect.Play();
    }

    private System.Collections.IEnumerator PunchAnimation()
    {
        float t = 0;
        // Move Forward
        while (t < 1f)
        {
            t += Time.deltaTime * speed;
            weaponAnchor.localPosition = Vector3.Lerp(originalPos, originalPos + punchOffset, t);
            yield return null;
        }
        // Move Back
        while (t > 0f)
        {
            t -= Time.deltaTime * speed;
            weaponAnchor.localPosition = Vector3.Lerp(originalPos, originalPos + punchOffset, t);
            yield return null;
        }
        weaponAnchor.localPosition = originalPos;
    }
}