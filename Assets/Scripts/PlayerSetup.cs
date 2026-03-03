using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;
using TMPro; // Include this if using TextMeshPro

public class PlayerSetup : NetworkBehaviour
{
    [Header("UI References (Auto-Assigned)")]
    private Image reticleImage;
    private Slider healthSlider;
    private TextMeshProUGUI healthText; // Optional: change to 'Text' if not using TMP

    private PlayerMovement movement;

    public override void OnNetworkSpawn()
    {
        movement = GetComponent<PlayerMovement>();

        // We only setup UI and local logic for the owner of this player object
        if (IsOwner)
        {
            SetupUI();
            
            // Subscribe to health changes to update UI automatically
            movement.Health.OnValueChanged += OnHealthChanged;
            
            // Initialize UI with starting health
            UpdateHealthUI(movement.Health.Value);

            // Hide the Network Menu if it's still visible
            GameObject menu = GameObject.Find("NetworkMenu");
            if (menu != null) menu.SetActive(false);
        }
    }

    private void SetupUI()
    {
        // Find Reticle
        GameObject reticleObj = GameObject.Find("Reticle");
        if (reticleObj != null && reticleObj.TryGetComponent<Image>(out Image rImg))
        {
            movement.reticleImage = rImg;
        }

        // Find Health Slider
        GameObject sliderObj = GameObject.Find("HealthSlider");
        if (sliderObj != null && sliderObj.TryGetComponent<Slider>(out Slider sld))
        {
            healthSlider = sld;
        }

        // Find Health Text
        GameObject textObj = GameObject.Find("HealthText");
        if (textObj != null && textObj.TryGetComponent<TextMeshProUGUI>(out TextMeshProUGUI txt))
        {
            healthText = txt;
        }

        // Inside PlayerSetup.cs -> SetupUI()
        GameObject hitmarkerObj = GameObject.Find("Hitmarker");
        if (hitmarkerObj != null && hitmarkerObj.TryGetComponent<Image>(out Image hImg))
        {
            GetComponentInChildren<MeleeSystem>().hitMarkerImage = hImg;
        }
    }

    private void OnHealthChanged(int previousValue, int newValue)
    {
        UpdateHealthUI(newValue);
    }

    private void UpdateHealthUI(int currentHealth)
    {
        if (healthSlider != null) healthSlider.value = currentHealth;
        if (healthText != null) healthText.text = $"HP: {currentHealth}";
    }

    public override void OnNetworkDespawn()
    {
        if (IsOwner && movement != null)
        {
            // Unsubscribe to avoid memory leaks
            movement.Health.OnValueChanged -= OnHealthChanged;
        }
    }
}