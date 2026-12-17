using UnityEngine;

/// <summary>
/// When this car is wrecked, an orange Point Light flickers on it like a fire, then slowly dies down.
/// Goes on the Car prefab root. The light is created at runtime, so nothing else needs setting up.
/// </summary>
[RequireComponent(typeof(VehicleDeath))]
public class WreckGlow : MonoBehaviour
{
    [SerializeField] Color color = new Color(1f, 0.45f, 0.1f);
    [SerializeField] float range = 14f;

    [Tooltip("Brightest the fire gets. Unity's render pipeline dims lights with distance, so large numbers are normal.")]
    [SerializeField] float maxIntensity = 40f;

    [SerializeField] float flickerSpeed = 9f;

    [Tooltip("Seconds the fire takes to die down completely.")]
    [SerializeField] float burnTime = 12f;

    [SerializeField] Vector3 localOffset = new Vector3(0f, 1.2f, 0f);

    VehicleDeath death;
    Light fire;
    float burned;
    bool burning;

    void Awake()
    {
        death = GetComponent<VehicleDeath>();

        var go = new GameObject("WreckGlow");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = localOffset;

        fire = go.AddComponent<Light>();
        fire.type = LightType.Point;
        fire.color = color;
        fire.range = range;
        fire.intensity = 0f;
        fire.shadows = LightShadows.None;
        fire.enabled = false;
    }

    void OnEnable()
    {
        VehicleDeath.Wrecked += OnWrecked;
    }

    void OnDisable()
    {
        VehicleDeath.Wrecked -= OnWrecked;
    }

    void OnWrecked(VehicleDeath car)
    {
        if (car != death) return;
        burning = true;
        burned = 0f;
        fire.enabled = true;
    }

    void Update()
    {
        if (!burning) return;

        burned += Time.deltaTime;
        float fade = Mathf.Clamp01(1f - burned / burnTime);

        // Perlin noise gives a smooth, uneven flicker
        float flicker = Mathf.Lerp(0.55f, 1f, Mathf.PerlinNoise(Time.time * flickerSpeed, GetInstanceSeed()));
        fire.intensity = maxIntensity * fade * flicker;

        if (fade <= 0f)
        {
            burning = false;
            fire.enabled = false;
        }
    }

    // Different cars flicker out of step with each other
    float GetInstanceSeed()
    {
        return (transform.position.x + transform.position.z) * 0.37f;
    }
}
