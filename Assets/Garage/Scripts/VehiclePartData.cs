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

    [Header("Placeholder look (replace with real models later)")]
    public Color tint = Color.gray;
    [Tooltip("Multiplies the part's original scale. Not applied to the Body, to keep its collider unchanged.")]
    public Vector3 visualScale = Vector3.one;
}
