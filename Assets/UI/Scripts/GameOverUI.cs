using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Shows the race result (place and prize money) when GameManager's state changes.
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

    [Tooltip("The scene the second button goes to. Use Garage to send the player to the shop.")]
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
        var manager = GameManager.Instance;
        int place = manager != null ? manager.PlayerPlace : 0;
        int payout = manager != null ? manager.PayoutCents : 0;

        string headline = pendingState == GameManager.GameState.Won ? "YOU WIN!" : "YOU'RE WRECKED";
        string prize = payout > 0 ? $"+{PlayerProfile.FormatMoney(payout)}" : "no prize";

        titleText.text = $"{headline}\n<size=50%>{Ordinal(place)} place   {prize}</size>";

        panel.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    static string Ordinal(int n)
    {
        if (n % 100 >= 11 && n % 100 <= 13) return n + "th";
        switch (n % 10)
        {
            case 1: return n + "st";
            case 2: return n + "nd";
            case 3: return n + "rd";
            default: return n + "th";
        }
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
