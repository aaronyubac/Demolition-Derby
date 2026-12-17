using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Plays the music and the one-off sound effects. It creates itself when the game starts
/// (no need to place it in a scene) and keeps playing between scenes.
///
/// - Music: loops, can be switched on and off (press M, or use a MusicToggle button).
/// - Elimination sound: whenever any car is wrecked.
/// - Result sound: when the race ends, by the player's place (1st, 2nd, 3rd, or did not place).
/// </summary>
public class AudioManager : MonoBehaviour
{
    const string MusicPrefKey = "MusicEnabled";

    public static AudioManager Instance { get; private set; }

    /// <summary>The loaded AudioLibrary, or null if it hasn't been created yet.</summary>
    public static AudioLibrary Library => Instance != null ? Instance.library : null;

    /// <summary>Raised whenever the music is switched on or off.</summary>
    public static event Action<bool> MusicChanged;

    static int musicEnabledCache = -1;

    public static bool MusicEnabled
    {
        get
        {
            if (musicEnabledCache < 0) musicEnabledCache = PlayerPrefs.GetInt(MusicPrefKey, 1);
            return musicEnabledCache == 1;
        }
    }

    public static void SetMusic(bool on)
    {
        musicEnabledCache = on ? 1 : 0;
        PlayerPrefs.SetInt(MusicPrefKey, musicEnabledCache);

        if (Instance != null) Instance.ApplyMusicState();
        MusicChanged?.Invoke(on);
    }

    public static void ToggleMusic()
    {
        SetMusic(!MusicEnabled);
    }

    AudioLibrary library;
    AudioSource musicSource;
    AudioSource sfxSource;
    GameManager hookedManager;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        if (AudioLibrary.Load() == null)
        {
            Debug.LogWarning("No AudioLibrary found, so there will be no sound. " +
                             "Run Tools > Demolition Derby > Audio > Create Audio Library.");
            return;
        }

        var go = new GameObject("AudioManager");
        DontDestroyOnLoad(go);
        go.AddComponent<AudioManager>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        library = AudioLibrary.Load();

        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.loop = true;
        musicSource.playOnAwake = false;
        musicSource.spatialBlend = 0f;
        musicSource.ignoreListenerPause = true;

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.spatialBlend = 0f;
    }

    void Start()
    {
        if (library != null && library.music != null)
        {
            musicSource.clip = library.music;
            musicSource.volume = library.musicVolume;
            musicSource.Play();
        }

        ApplyMusicState();
    }

    void OnEnable()
    {
        VehicleDeath.Wrecked += OnCarWrecked;
    }

    void OnDisable()
    {
        VehicleDeath.Wrecked -= OnCarWrecked;
        if (hookedManager != null) hookedManager.StateChanged -= OnRaceStateChanged;
        hookedManager = null;
    }

    void Update()
    {
        // M switches the music on and off
        if (Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame)
            ToggleMusic();

        // Each race scene has its own GameManager, so connect to the current one
        if (GameManager.Instance != hookedManager)
        {
            if (hookedManager != null) hookedManager.StateChanged -= OnRaceStateChanged;
            hookedManager = GameManager.Instance;
            if (hookedManager != null) hookedManager.StateChanged += OnRaceStateChanged;
        }
    }

    void ApplyMusicState()
    {
        // Muting (not stopping) keeps the track going, so it picks up where it was
        if (musicSource != null) musicSource.mute = !MusicEnabled;
    }

    // ------------------------------------------------------------------ events

    void OnCarWrecked(VehicleDeath car)
    {
        if (library == null || library.eliminatedClip == null || car == null) return;

        // Bots are heard from where they are. The player's own elimination is played flat.
        if (car.TryGetComponent<BotController>(out _))
            PlayAt(library.eliminatedClip, car.transform.position, library.eliminatedVolume);
        else
            Play2D(library.eliminatedClip, library.eliminatedVolume);
    }

    void OnRaceStateChanged(GameManager.GameState state)
    {
        if (library == null || state == GameManager.GameState.Playing || hookedManager == null) return;

        AudioClip clip;
        switch (hookedManager.PlayerPlace)
        {
            case 1: clip = library.firstPlaceClip; break;
            case 2: clip = library.secondPlaceClip; break;
            case 3: clip = library.thirdPlaceClip; break;
            default: clip = library.didNotPlaceClip; break;
        }

        StartCoroutine(PlayAfterDelay(clip, library.resultDelay, library.resultVolume));
    }

    IEnumerator PlayAfterDelay(AudioClip clip, float delay, float volume)
    {
        // Real time, so it still plays if the game is paused
        yield return new WaitForSecondsRealtime(delay);
        Play2D(clip, volume);
    }

    // ------------------------------------------------------------------ playing

    /// <summary>Plays a sound that isn't tied to a place in the world.</summary>
    public void Play2D(AudioClip clip, float volume = 1f)
    {
        if (clip == null) return;
        sfxSource.PlayOneShot(clip, volume);
    }

    /// <summary>Plays a sound at a position, so it gets quieter with distance.</summary>
    public void PlayAt(AudioClip clip, Vector3 position, float volume = 1f, float pitch = 1f)
    {
        if (clip == null) return;

        var go = new GameObject("SFX");
        go.transform.position = position;

        var source = go.AddComponent<AudioSource>();
        source.clip = clip;
        source.volume = volume;
        source.pitch = pitch;
        source.spatialBlend = 1f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 8f;
        source.maxDistance = 90f;
        source.Play();

        Destroy(go, clip.length / Mathf.Max(0.1f, pitch) + 0.2f);
    }
}
