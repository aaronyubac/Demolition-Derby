using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Cartoon button feel: grows a little when the mouse is over it and squashes when pressed.
/// Uses unscaled time, so it also works in the pause menu.
/// </summary>
public class UIButtonPop : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    public float hoverScale = 1.08f;
    public float pressedScale = 0.94f;
    public float speed = 18f;

    bool hover;
    bool pressed;
    Vector3 baseScale = Vector3.one;

    void Awake() { baseScale = transform.localScale; }

    void OnDisable()
    {
        hover = false;
        pressed = false;
        transform.localScale = baseScale;
    }

    public void OnPointerEnter(PointerEventData e) { hover = true; }
    public void OnPointerExit(PointerEventData e) { hover = false; pressed = false; }
    public void OnPointerDown(PointerEventData e) { pressed = true; }
    public void OnPointerUp(PointerEventData e) { pressed = false; }

    void Update()
    {
        float target = pressed ? pressedScale : (hover ? hoverScale : 1f);
        transform.localScale = Vector3.Lerp(transform.localScale, baseScale * target, 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime));
    }
}
