using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Shows a win or lose screen when GameManager's state changes.
/// Put this on an object that stays active; the panel child is what gets hidden.
/// </summary>
public class GameOverUI : MonoBehaviour
{
    public GameObject panel;
    public TMP_Text titleText;
    public Button restartButton;
    public Button menuButton;

    [Tooltip("Seconds to wait before the screen appears, so the player sees the final hit.")]
    public float showDelay = 1.5f;
    public string menuSceneName = "MainMenu";

    GameManager.GameState pendingState;

    void Start()
    {
        panel.SetActive(false);
        restartButton.onClick.AddListener(Restart);
        menuButton.onClick.AddListener(GoToMenu);

        if (GameManager.Instance != null)
            GameManager.Instance.StateChanged += OnStateChanged;
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.StateChanged -= OnStateChanged;
    }

    void OnStateChanged(GameManager.GameState state)
    {
        if (state == GameManager.GameState.Playing) return;
        pendingState = state;
        Invoke(nameof(Show), showDelay);
    }

    void Show()
    {
        titleText.text = pendingState == GameManager.GameState.Won ? "YOU WIN!" : "YOU'RE WRECKED";
        panel.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void GoToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(menuSceneName);
    }
}
