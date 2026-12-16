using UnityEngine;

/// <summary>
/// One purchasable part (for example "Sport Cockpit", level 2).
/// Bonuses are absolute for that tier: 0.12 means +12%. A vehicle only ever has
/// one part equipped per slot, so they are not added up across levels.
/// </summary>
[CreateAssetMenu(menuName = "Demolition Derby/Vehicle Part")]
public class VehiclePartData : ScriptableObject
{
    public PartType type;
    [Range(1, 3)] public int level = 1;
    public string displayName = "Stock Part";

    [Tooltip("Price in cents. 1000 = $10.00")]
    public int priceCents;

    [Header("Stat bonuses (0.1 = +10%, negative = penalty)")]
    public float speedBonus;
    public float strengthBonus;
    public float handlingBonus;

    [Header("Real model (optional)")]
    [Tooltip("Drag a model prefab here to replace the placeholder shape. Leave empty to keep the placeholder.")]
    public GameObject modelPrefab;
    [Tooltip("Nudge the model if it doesn't line up. Cockpit and Body: relative to the car's origin. Wheels: relative to the wheel center.")]
    public Vector3 modelOffset;
    [Tooltip("Rotation fix in degrees, for models exported facing the wrong way.")]
    public Vector3 modelRotation;
    [Tooltip("Scale fix if the model imported too big or too small.")]
    public Vector3 modelScale = Vector3.one;
    [Tooltip("Hides every object inside the model whose name starts with this text. Kenney cars include their own wheels: type 'wheel' to hide them, because the Wheels part supplies the wheels. Leave empty to hide nothing.")]
    public string hideChildrenStartingWith;

    [Header("Placeholder look (used only when there is no model)")]
    public Color tint = Color.gray;
    [Tooltip("Multiplies the placeholder's original scale. Not applied to the Body, to keep its collider unchanged.")]
    public Vector3 visualScale = Vector3.one;
    [Tooltip("Hide the placeholder shape even when this part has no model yet. Useful while waiting for a model.")]
    public bool hidePlaceholderWithoutModel;
}
