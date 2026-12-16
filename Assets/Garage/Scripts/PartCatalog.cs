using UnityEngine;

/// <summary>Final multipliers for a vehicle. 1 = stock.</summary>
public struct VehicleStats
{
    public float speed;
    public float strength;
    public float handling;
}

/// <summary>
/// Holds the nine parts (3 per slot, index 0 = level 1).
/// Create it with Tools > Demolition Derby > Create Default Part Catalog.
/// It lives in a Resources folder so any scene can load it without references.
/// </summary>
[CreateAssetMenu(menuName = "Demolition Derby/Part Catalog")]
public class PartCatalog : ScriptableObject
{
    public const int MaxLevel = 3;

    public VehiclePartData[] cockpits = new VehiclePartData[MaxLevel];
    public VehiclePartData[] bodies = new VehiclePartData[MaxLevel];
    public VehiclePartData[] wheels = new VehiclePartData[MaxLevel];

    static PartCatalog cached;

    public static PartCatalog Instance
    {
        get
        {
            if (cached == null) cached = Resources.Load<PartCatalog>("PartCatalog");
            return cached;
        }
    }

    public VehiclePartData Get(PartType type, int level)
    {
        VehiclePartData[] list;
        switch (type)
        {
            case PartType.Cockpit: list = cockpits; break;
            case PartType.Body: list = bodies; break;
            default: list = wheels; break;
        }

        int index = Mathf.Clamp(level, 1, MaxLevel) - 1;
        if (list == null || index >= list.Length) return null;
        return list[index];
    }

    public VehicleStats Evaluate(VehicleLoadout loadout)
    {
        var stats = new VehicleStats { speed = 1f, strength = 1f, handling = 1f };
        AddPart(ref stats, Get(PartType.Cockpit, loadout.cockpitLevel));
        AddPart(ref stats, Get(PartType.Body, loadout.bodyLevel));
        AddPart(ref stats, Get(PartType.Wheels, loadout.wheelsLevel));
        return stats;
    }

    static void AddPart(ref VehicleStats stats, VehiclePartData part)
    {
        if (part == null) return;
        stats.speed += part.speedBonus;
        stats.strength += part.strengthBonus;
        stats.handling += part.handlingBonus;
    }
}
