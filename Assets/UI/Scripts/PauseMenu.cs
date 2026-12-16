using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Esc toggles the pause menu. Put this on an object that stays active;
/// the panel child is what gets hidden.
/// </summary>
public class PauseMenu : MonoBehaviour
{
    public GameObject panel;
    public Button resumeButton;
    public Button restartButton;
    public Button menuButton;
    public string menuSceneName = "MainMenu";

    bool paused;

    void Start()
    {
        Time.timeScale = 1f;
        panel.SetActive(false);

        resumeButton.onClick.AddListener(Resume);
        restartButton.onClick.AddListener(Restart);
        menuButton.onClick.AddListener(GoToMenu);
    }

    void OnDestroy()
    {
        // Never leave the game frozen when the scene changes
        Time.timeScale = 1f;
    }

    void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;

        if (paused) Resume();
        else if (CanPause()) Pause();
    }

    bool CanPause()
    {
        // No pausing once the match is over
        return GameManager.Instance == null || GameManager.Instance.State == GameManager.GameState.Playing;
    }

    void Pause()
    {
        paused = true;
        Time.timeScale = 0f;
        panel.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void Resume()
    {
        paused = false;
        Time.timeScale = 1f;
        panel.SetActive(false);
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
