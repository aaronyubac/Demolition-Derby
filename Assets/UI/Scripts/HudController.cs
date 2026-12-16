using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// In-game HUD: player health bar, speed, and bots remaining.
/// The player is the car that has a VehicleController but no BotController.
/// </summary>
public class HudController : MonoBehaviour
{
    public Slider healthBar;
    public Image healthFill;
    public TMP_Text healthText;
    public TMP_Text speedText;
    public TMP_Text botsText;

    Health playerHealth;
    Rigidbody playerRb;

    void Start()
    {
        FindPlayer();
    }

    void FindPlayer()
    {
        foreach (var vehicle in FindObjectsByType<VehicleController>())
        {
            if (vehicle.TryGetComponent<BotController>(out _)) continue;

            playerHealth = vehicle.GetComponent<Health>();
            playerRb = vehicle.GetComponent<Rigidbody>();
            return;
        }
    }

    void Update()
    {
        if (playerHealth == null || playerRb == null)
        {
            FindPlayer();
            if (playerHealth == null || playerRb == null) return;
        }

        float max = playerHealth.MaxHealth;
        float fraction = max > 0f ? playerHealth.CurrentHealth / max : 0f;

        healthBar.value = fraction;
        healthFill.color = Color.Lerp(Color.red, Color.green, fraction);
        healthText.text = $"{Mathf.CeilToInt(playerHealth.CurrentHealth)} / {Mathf.CeilToInt(max)}";

        speedText.text = $"{Mathf.RoundToInt(playerRb.linearVelocity.magnitude * 3.6f)} km/h";

        if (GameManager.Instance != null)
            botsText.text = $"Bots left: {GameManager.Instance.BotsAlive}";
    }
}
