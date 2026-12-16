using System;
using UnityEngine;

public enum PartType { Cockpit, Body, Wheels }

/// <summary>Which level (1-3) of each part a vehicle has equipped.</summary>
[Serializable]
public class VehicleLoadout
{
    public int cockpitLevel = 1;
    public int bodyLevel = 1;
    public int wheelsLevel = 1;

    public float AverageLevel => (cockpitLevel + bodyLevel + wheelsLevel) / 3f;

    public int GetLevel(PartType type)
    {
        switch (type)
        {
            case PartType.Cockpit: return cockpitLevel;
            case PartType.Body: return bodyLevel;
            default: return wheelsLevel;
        }
    }

    public void SetLevel(PartType type, int level)
    {
        level = Mathf.Clamp(level, 1, PartCatalog.MaxLevel);
        switch (type)
        {
            case PartType.Cockpit: cockpitLevel = level; break;
            case PartType.Body: bodyLevel = level; break;
            default: wheelsLevel = level; break;
        }
    }

    /// <summary>A random loadout within one level of the given average. Used for bots.</summary>
    public static VehicleLoadout RandomNear(float averageLevel)
    {
        int center = Mathf.RoundToInt(averageLevel);
        int min = Mathf.Max(1, center - 1);
        int max = Mathf.Min(PartCatalog.MaxLevel, center + 1);

        return new VehicleLoadout
        {
            cockpitLevel = UnityEngine.Random.Range(min, max + 1),
            bodyLevel = UnityEngine.Random.Range(min, max + 1),
            wheelsLevel = UnityEngine.Random.Range(min, max + 1)
        };
    }
}
