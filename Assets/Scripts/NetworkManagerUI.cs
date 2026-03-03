using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;
using TMPro; // Required for TMP_InputField and TMP_Text

public class NetworkManagerUI : MonoBehaviour
{
    [Header("Buttons")]
    [SerializeField] private Button hostBtn;
    [SerializeField] private Button clientBtn;

    [Header("UI Panels & Groups")]
    [SerializeField] private GameObject menuPanel;    // The main background panel
    [SerializeField] private GameObject inputGroup;   // The group containing InputField and label

    [Header("Join Code Elements")]
    [SerializeField] private TMP_InputField joinCodeInput; // FIX: The box where you TYPE the code
    [SerializeField] private TMP_Text joinCodeDisplay;     // The label that SHOWS the host's code

    [Header("Relay Reference")]
    [SerializeField] private RelayManager relayManager;

    private void Awake()
    {
        // 1. HOST LOGIC
        hostBtn.onClick.AddListener(async () => {
            if (relayManager != null)
            {
                // Wait for the relay room to be created and get the code
                string code = await relayManager.CreateRelay();
                
                if (joinCodeDisplay != null) 
                {
                    joinCodeDisplay.text = "CODE: " + code;
                    joinCodeDisplay.gameObject.SetActive(true); // Ensure it stays visible
                }

                StartGameUI(true);
            }
        });

        // 2. CLIENT LOGIC
        clientBtn.onClick.AddListener(() => {
            if (relayManager != null && !string.IsNullOrEmpty(joinCodeInput.text))
            {
                relayManager.JoinRelay(joinCodeInput.text);
                StartGameUI(false);
            }
            else
            {
                Debug.LogWarning("Please enter a join code first!");
            }
        });
    }

    private void StartGameUI(bool isHost)
    {
        // Hide only the menu parts we don't need
        hostBtn.gameObject.SetActive(false);
        clientBtn.gameObject.SetActive(false);
        
        if (menuPanel != null) menuPanel.SetActive(false);
        if (inputGroup != null) inputGroup.SetActive(false);

        // If you are the client, you don't need to see the display code either
        if (!isHost && joinCodeDisplay != null)
        {
            joinCodeDisplay.gameObject.SetActive(false);
        }

        // Lock cursor for gameplay
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}