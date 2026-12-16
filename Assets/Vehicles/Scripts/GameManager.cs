using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Tracks the cars in a race, decides when it ends, and works out the player's finishing place.
/// Place = the number of cars still running when the player finishes (the last car alive is 1st).
/// Prize money is paid out through PlayerProfile.
/// </summary>
public class GameManager : MonoBehaviour
{
    public enum GameState { Playing, Won, Lost }

    [Header("Options")]
    [SerializeField] bool allowRestart = true;       // press R after the match ends
    [SerializeField] bool showDebugBanner = true;    // placeholder text until the UI exists

    [Header("Events (hook UI, audio, etc. here)")]
    public UnityEvent onWin;
    public UnityEvent onLose;

    public static GameManager Instance { get; private set; }

    public GameState State { get; private set; } = GameState.Playing;
    public int BotsAlive => botsAlive.Count;

    /// <summary>The player's finishing place (1 = winner). Valid once the match is over.</summary>
    public int PlayerPlace { get; private set; }

    /// <summary>Prize money paid for that place, in cents. Valid once the match is over.</summary>
    public int PayoutCents { get; private set; }

    public event Action<GameState> StateChanged;

    readonly HashSet<VehicleDeath> botsAlive = new HashSet<VehicleDeath>();
    VehicleDeath player;
    GUIStyle bannerStyle;

    void Awake()
    {
        Instance = this;
    }

    void OnEnable()
    {
        VehicleDeath.Wrecked += OnCarWrecked;
    }

    void OnDisable()
    {
        VehicleDeath.Wrecked -= OnCarWrecked;
    }

    void Start()
    {
        foreach (var car in FindObjectsByType<VehicleDeath>())
            Register(car);
    }

    /// <summary>Call this for cars that are spawned after the match starts.</summary>
    public void Register(VehicleDeath car)
    {
        // A car with a BotController is a bot. Anything else is the player.
        if (car.TryGetComponent<BotController>(out _))
            botsAlive.Add(car);
        else
            player = car;
    }

    void OnCarWrecked(VehicleDeath car)
    {
        if (State != GameState.Playing) return;

        if (car == player)
        {
            // Every bot still running finishes ahead of the player
            PlayerPlace = botsAlive.Count + 1;
            SetState(GameState.Lost);
        }
        else if (botsAlive.Remove(car) && botsAlive.Count == 0)
        {
            PlayerPlace = 1;
            SetState(GameState.Won);
        }
    }

    void SetState(GameState newState)
    {
        State = newState;

        // Pay out before anyone is told, so the UI can show the prize
        PayoutCents = PlayerProfile.PayoutForPlace(PlayerPlace);
        PlayerProfile.AddMoney(PayoutCents);

        StateChanged?.Invoke(newState);

        if (newState == GameState.Won) onWin?.Invoke();
        if (newState == GameState.Lost) onLose?.Invoke();
    }

    void Update()
    {
        if (State == GameState.Playing || !allowRestart) return;

        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void OnGUI()
    {
        if (!showDebugBanner) return;

        if (bannerStyle == null)
        {
            bannerStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 36,
                fontStyle = FontStyle.Bold
            };
            bannerStyle.normal.textColor = Color.white;
        }

        if (State == GameState.Playing)
        {
            GUI.Label(new Rect(10, 10, 300, 30), $"Bots left: {BotsAlive}");
            return;
        }

        string text = State == GameState.Won ? "YOU WIN!" : "YOU'RE WRECKED";
        if (allowRestart) text += "\nPress R to restart";
        GUI.Label(new Rect(0, 0, Screen.width, Screen.height), text, bannerStyle);
    }
}
