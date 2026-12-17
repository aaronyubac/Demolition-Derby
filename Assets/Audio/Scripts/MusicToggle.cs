using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Put this on a UI Button to make it turn the background music on and off.
/// The label (optional) shows "Music: On" or "Music: Off".
/// </summary>
[RequireComponent(typeof(Button))]
public class MusicToggle : MonoBehaviour
{
    public TMP_Text label;

    Button button;

    void OnEnable()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(OnClick);
        AudioManager.MusicChanged += Refresh;
        Refresh(AudioManager.MusicEnabled);
    }

    void OnDisable()
    {
        button.onClick.RemoveListener(OnClick);
        AudioManager.MusicChanged -= Refresh;
    }

    void OnClick()
    {
        AudioManager.ToggleMusic();
    }

    void Refresh(bool on)
    {
        if (label != null) label.text = on ? "Music: On" : "Music: Off";
    }
}
