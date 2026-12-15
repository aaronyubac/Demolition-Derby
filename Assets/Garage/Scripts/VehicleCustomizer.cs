using UnityEngine;

/// <summary>
/// Sits on the Car prefab root. Applies a loadout: changes the look of the cockpit,
/// body and wheels, and the car's speed, strength (health) and handling.
/// The references are filled in by Tools > Demolition Derby > Add Customization To Selected Car Prefab.
/// </summary>
public class VehicleCustomizer : MonoBehaviour
{
    [Header("Visual parts")]
    public Renderer cockpit;
    public Renderer body;
    public Renderer[] wheels;

    Vector3 cockpitBaseScale = Vector3.one;
    Vector3[] wheelBaseScales;
    bool captured;

    void CaptureBaseScales()
    {
        if (captured) return;
        captured = true;

        if (cockpit != null) cockpitBaseScale = cockpit.transform.localScale;

        wheelBaseScales = new Vector3[wheels.Length];
        for (int i = 0; i < wheels.Length; i++)
            if (wheels[i] != null) wheelBaseScales[i] = wheels[i].transform.localScale;
    }

    public VehicleStats Apply(VehicleLoadout loadout)
    {
        CaptureBaseScales();

        var catalog = PartCatalog.Instance;
        if (catalog == null)
        {
            Debug.LogWarning("No PartCatalog found. Run Tools > Demolition Derby > Create Default Part Catalog.");
            return new VehicleStats { speed = 1f, strength = 1f, handling = 1f };
        }

        var stats = catalog.Evaluate(loadout);

        var cockpitPart = catalog.Get(PartType.Cockpit, loadout.cockpitLevel);
        var bodyPart = catalog.Get(PartType.Body, loadout.bodyLevel);
        var wheelPart = catalog.Get(PartType.Wheels, loadout.wheelsLevel);

        ApplyLook(cockpit, cockpitPart, cockpitBaseScale, true);
        ApplyLook(body, bodyPart, Vector3.one, false);
        for (int i = 0; i < wheels.Length; i++)
            ApplyLook(wheels[i], wheelPart, wheelBaseScales[i], true);

        if (TryGetComponent(out VehicleController vehicle))
            vehicle.ApplyStats(stats.speed, stats.handling);

        if (TryGetComponent(out Health health))
            health.SetMaxHealth(health.BaseMaxHealth * stats.strength);

        return stats;
    }

    static void ApplyLook(Renderer target, VehiclePartData part, Vector3 baseScale, bool applyScale)
    {
        if (target == null || part == null) return;

        target.material.color = part.tint;
        if (applyScale)
            target.transform.localScale = Vector3.Scale(baseScale, part.visualScale);
    }
}
