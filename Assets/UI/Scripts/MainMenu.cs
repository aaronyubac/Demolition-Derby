using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Title screen: Play loads the game scene, Quit exits.</summary>
public class MainMenu : MonoBehaviour
{
    public Button playButton;
    public Button quitButton;

    [Tooltip("Name of the scene to load. It must be added in Build Profiles / Build Settings.")]
    public string gameSceneName = "VehicleTest";

    void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        playButton.onClick.AddListener(Play);
        quitButton.onClick.AddListener(Quit);
    }

    void Play()
    {
        SceneManager.LoadScene(gameSceneName);
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
