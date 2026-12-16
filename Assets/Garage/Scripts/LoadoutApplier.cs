using UnityEngine;

/// <summary>
/// Put one of these in the race scene. When the race starts it gives the player
/// their purchased loadout and gives every bot a random one close to the player's level.
/// </summary>
public class LoadoutApplier : MonoBehaviour
{
    void Start()
    {
        float playerAverage = PlayerProfile.Loadout.AverageLevel;

        foreach (var customizer in FindObjectsByType<VehicleCustomizer>())
        {
            bool isBot = customizer.TryGetComponent<BotController>(out _);
            var loadout = isBot ? VehicleLoadout.RandomNear(playerAverage) : PlayerProfile.Loadout;
            customizer.Apply(loadout);
        }
    }
}
