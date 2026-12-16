using UnityEngine;

/// <summary>
/// Turns a Car prefab instance into a display model for the garage:
/// no driving, no physics, no camera, slowly spinning on a turntable.
/// </summary>
public class GaragePreview : MonoBehaviour
{
    public Transform car;
    public float spinSpeed = 25f;

    void Start()
    {
        if (car == null) return;

        foreach (var cam in car.GetComponentsInChildren<Camera>(true))
            cam.gameObject.SetActive(false);

        foreach (var script in car.GetComponents<MonoBehaviour>())
        {
            if (script is VehicleCustomizer) continue;
            script.enabled = false;
        }

        if (car.TryGetComponent(out Rigidbody rb))
            rb.isKinematic = true;

        foreach (var col in car.GetComponentsInChildren<Collider>())
            col.enabled = false;
    }

    void Update()
    {
        if (car != null)
            car.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
    }
}
