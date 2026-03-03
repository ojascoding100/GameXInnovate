using Unity.Netcode;
using UnityEngine;
using TMPro;

public class FinishLine : NetworkBehaviour
{
    private bool gameEnded = false;

    [Header("UI Reference")]
    public GameObject victoryPanel;
    public TextMeshProUGUI winnerText;

    private void OnTriggerEnter(Collider other)
    {
        if (gameEnded) return;

        if (other.CompareTag("Player"))
        {
            // Only the server should officially declare the end of the race
            if (!IsServer) return;

            gameEnded = true;
            ulong winnerId = other.GetComponent<NetworkObject>().OwnerClientId;
            DeclareWinnerClientRpc(winnerId);
        }
    }

    [ClientRpc]
    private void DeclareWinnerClientRpc(ulong winnerId)
    {
        // Stop the local player's movement or timer here if applicable
        DisplayVictory(winnerId);
    }

    private void DisplayVictory(ulong winnerId)
    {
        if (victoryPanel != null) victoryPanel.SetActive(true);
        
        if (winnerText != null)
        {
            // If it's you, say "You Won!", otherwise show Player ID
            if (NetworkManager.Singleton.LocalClientId == winnerId)
                winnerText.text = "YOU WON!";
            else
                winnerText.text = $"PLAYER {winnerId} WON!";
        }

        // Unlock cursor so they can click 'Restart' or 'Quit'
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}