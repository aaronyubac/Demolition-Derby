using UnityEngine;

/// <summary>
/// Sits on the Car prefab root. Applies a loadout: changes the look of the cockpit,
/// body and wheels, and the car's speed, strength (health) and handling.
///
/// If a part has a Model Prefab, that model is spawned and the placeholder shape is hidden.
/// Otherwise the placeholder is tinted and scaled instead.
/// Spawned models are visual only: their colliders and rigidbodies are removed, so the
/// car's physics never changes.
/// </summary>
public class VehicleCustomizer : MonoBehaviour
{
    [Header("Placeholder shapes (assigned by the Garage tool)")]
    public Renderer cockpit;
    public Renderer body;
    public Renderer[] wheels;

    Vector3 cockpitBaseScale = Vector3.one;
    Vector3[] wheelBaseScales;

    Transform cockpitSlot;
    Transform bodySlot;
    Transform[] wheelSlots;

    GameObject cockpitModel;
    GameObject bodyModel;
    GameObject[] wheelModels;

    public int BodyLevel { get; private set; } = 1;

    bool captured;

    void Capture()
    {
        if (captured) return;
        captured = true;

        if (cockpit != null) cockpitBaseScale = cockpit.transform.localScale;

        wheelBaseScales = new Vector3[wheels.Length];
        wheelSlots = new Transform[wheels.Length];
        wheelModels = new GameObject[wheels.Length];

        // Cockpit and body models share the car's own coordinate space (origin at the floor, forward = +Z)
        cockpitSlot = MakeSlot("CockpitModel", transform);
        bodySlot = MakeSlot("BodyModel", transform);

        for (int i = 0; i < wheels.Length; i++)
        {
            if (wheels[i] == null) continue;
            wheelBaseScales[i] = wheels[i].transform.localScale;

            // Wheel models live under the wheel's "_Mesh" object, which follows the wheel collider
            wheelSlots[i] = MakeSlot("WheelModel", wheels[i].transform.parent);

            // Flip the left-hand wheels so the model's outer face points outward
            bool leftSide = transform.InverseTransformPoint(wheels[i].transform.position).x < 0f;
            if (leftSide) wheelSlots[i].localRotation = Quaternion.Euler(0f, 180f, 0f);
        }
    }

    static Transform MakeSlot(string name, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    public VehicleStats Apply(VehicleLoadout loadout)
    {
        Capture();

        var catalog = PartCatalog.Instance;
        if (catalog == null)
        {
            Debug.LogWarning("No PartCatalog found. Run Tools > Demolition Derby > Create Default Part Catalog.");
            return new VehicleStats { speed = 1f, strength = 1f, handling = 1f };
        }

        var stats = catalog.Evaluate(loadout);
        BodyLevel = loadout.bodyLevel;

        var cockpitPart = catalog.Get(PartType.Cockpit, loadout.cockpitLevel);
        var bodyPart = catalog.Get(PartType.Body, loadout.bodyLevel);
        var wheelPart = catalog.Get(PartType.Wheels, loadout.wheelsLevel);

        ApplyPart(cockpit, cockpitSlot, ref cockpitModel, cockpitPart, cockpitBaseScale, true);
        ApplyPart(body, bodySlot, ref bodyModel, bodyPart, Vector3.one, false);
        for (int i = 0; i < wheels.Length; i++)
            ApplyPart(wheels[i], wheelSlots[i], ref wheelModels[i], wheelPart, wheelBaseScales[i], true);

        if (TryGetComponent(out VehicleController vehicle))
            vehicle.ApplyStats(stats.speed, stats.handling);

        if (TryGetComponent(out Health health))
            health.SetMaxHealth(health.BaseMaxHealth * stats.strength);

        return stats;
    }

    static void ApplyPart(Renderer placeholder, Transform slot, ref GameObject spawned,
                          VehiclePartData part, Vector3 baseScale, bool scalePlaceholder)
    {
        // Remove the previously shown model, if any
        if (spawned != null)
        {
            Destroy(spawned);
            spawned = null;
        }

        bool hasModel = part != null && part.modelPrefab != null && slot != null;
        bool hidePlaceholder = hasModel || (part != null && part.hidePlaceholderWithoutModel);

        if (placeholder != null)
        {
            placeholder.enabled = !hidePlaceholder;

            if (!hasModel && part != null)
            {
                placeholder.material.color = part.tint;
                if (scalePlaceholder)
                    placeholder.transform.localScale = Vector3.Scale(baseScale, part.visualScale);
            }
        }

        if (!hasModel) return;

        var instance = Instantiate(part.modelPrefab, slot);

        // Visual only: never let a model change the car's physics
        foreach (var col in instance.GetComponentsInChildren<Collider>()) Destroy(col);
        foreach (var rb in instance.GetComponentsInChildren<Rigidbody>()) Destroy(rb);

        instance.transform.localPosition = part.modelOffset;
        instance.transform.localRotation = Quaternion.Euler(part.modelRotation);
        instance.transform.localScale = part.modelScale;

        // Hide parts of the model we don't want (for example the wheels built into a car body)
        if (!string.IsNullOrEmpty(part.hideChildrenStartingWith))
        {
            foreach (var child in instance.GetComponentsInChildren<Transform>(true))
            {
                if (child == instance.transform) continue;
                if (child.name.StartsWith(part.hideChildrenStartingWith, System.StringComparison.OrdinalIgnoreCase))
                    child.gameObject.SetActive(false);
            }
        }

        spawned = instance;
    }
}
