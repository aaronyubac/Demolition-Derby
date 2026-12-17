using UnityEngine;

/// <summary>Slides a striped band sideways so the hazard stripes keep marching. The band must be wider than the screen.</summary>
[RequireComponent(typeof(RectTransform))]
public class UIStripeScroll : MonoBehaviour
{
    public float speed = 40f;       // units per second. Negative runs the other way.
    public float period = 64f;      // width of one repeat of the stripe picture

    RectTransform rect;
    float startX;

    void Awake()
    {
        rect = (RectTransform)transform;
        startX = rect.anchoredPosition.x;
    }

    void Update()
    {
        float offset = Mathf.Repeat(Time.unscaledTime * speed, period);
        var p = rect.anchoredPosition;
        p.x = startX + offset - period * 0.5f;
        rect.anchoredPosition = p;
    }
}
