using UnityEngine;

/// <summary>Makes a UI element gently pulse in size and wobble, like a cartoon title. Works while paused.</summary>
public class UIPulse : MonoBehaviour
{
    public float scaleAmount = 0.035f;     // grows and shrinks by this much
    public float rotateAmount = 1.2f;      // wobbles this many degrees
    public float speed = 2f;               // pulses per few seconds

    Vector3 baseScale;
    Quaternion baseRotation;

    void Awake()
    {
        baseScale = transform.localScale;
        baseRotation = transform.localRotation;
    }

    void Update()
    {
        float t = Time.unscaledTime * speed;
        transform.localScale = baseScale * (1f + Mathf.Sin(t) * scaleAmount);
        transform.localRotation = baseRotation * Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.5f) * rotateAmount);
    }
}
