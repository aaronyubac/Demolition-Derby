using System;
using UnityEngine;

/// <summary>
/// The player's money and equipped parts. Lives only in memory, so everything
/// resets every time the game is launched.
/// Money is stored in cents so $2.50 is exact (250).
/// </summary>
public static class PlayerProfile
{
    public static int MoneyCents { get; private set; }
    public static VehicleLoadout Loadout { get; private set; } = new VehicleLoadout();

    /// <summary>Raised whenever money or the loadout changes.</summary>
    public static event Action Changed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetForNewSession()
    {
        MoneyCents = 0;
        Loadout = new VehicleLoadout();
        Changed = null;
    }

    /// <summary>1st = $10.00, 2nd = $5.00, 3rd = $2.50, everyone else nothing.</summary>
    public static int PayoutForPlace(int place)
    {
        switch (place)
        {
            case 1: return 1000;
            case 2: return 500;
            case 3: return 250;
            default: return 0;
        }
    }

    public static void AddMoney(int cents)
    {
        if (cents == 0) return;
        MoneyCents += cents;
        Changed?.Invoke();
    }

    /// <summary>Buys the next level of a part if the player can afford it.</summary>
    public static bool TryUpgrade(PartCatalog catalog, PartType type)
    {
        int level = Loadout.GetLevel(type);
        if (catalog == null || level >= PartCatalog.MaxLevel) return false;

        var next = catalog.Get(type, level + 1);
        if (next == null || MoneyCents < next.priceCents) return false;

        MoneyCents -= next.priceCents;
        Loadout.SetLevel(type, level + 1);
        Changed?.Invoke();
        return true;
    }

    public static string FormatMoney(int cents)
    {
        return $"${cents / 100}.{cents % 100:00}";
    }
}
