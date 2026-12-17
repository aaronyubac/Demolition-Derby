using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Editor tools for the audio system (Tools > Demolition Derby > Audio).
///   Create Audio Library          - makes the AudioLibrary asset and fills empty slots (from Assets/Audio/Sounds, else placeholders)
///   Assign Game Sounds To Library - same, but replaces clips that are already assigned
///   Add Car Sounds To Selected Prefab - adds EngineSound and CollisionSound to the selected Car prefab
///   Add Music Toggle To Selected Canvas - adds a "Music: On/Off" button to the selected Canvas
/// </summary>
public static class AudioBuilder
{
    const string LibraryPath = "Assets/Audio/Resources/AudioLibrary.asset";
    const string PlaceholderFolder = "Assets/Audio/Placeholders";
    const string SoundsFolder = "Assets/Audio/Sounds";

    // ---------------------------------------------------------------- library

    [MenuItem("Tools/Demolition Derby/Audio/Create Audio Library")]
    static void CreateLibrary()
    {
        FillLibrary(false);
    }

    [MenuItem("Tools/Demolition Derby/Audio/Assign Game Sounds To Library (replaces clips)")]
    static void AssignGameSounds()
    {
        FillLibrary(true);
    }

    static void FillLibrary(bool replace)
    {
        EnsureFolder("Assets", "Audio");
        EnsureFolder("Assets/Audio", "Resources");

        var library = AssetDatabase.LoadAssetAtPath<AudioLibrary>(LibraryPath);
        if (library == null)
        {
            library = ScriptableObject.CreateInstance<AudioLibrary>();
            AssetDatabase.CreateAsset(library, LibraryPath);
        }

        // Each slot takes the file from Assets/Audio/Sounds if it is there, otherwise a placeholder.
        // Without "replace", slots that already have a clip are left alone.
        library.music = Pick(library.music, replace, "Green_amp_Gray.mp3", "music_loop.wav");
        library.engineLoop = Pick(library.engineLoop, replace, "engine-loop-1-normalized.wav", "engine_loop.wav");
        library.driftClip = Pick(library.driftClip, replace, "car-drift-sfx.wav", null);
        library.crashBody1Clip = Pick(library.crashBody1Clip, replace, "impactPlate_light_003.ogg", "crash_1.wav");
        library.crashBody2Clip = Pick(library.crashBody2Clip, replace, "impactPlate_medium_003.ogg", "crash_1.wav");
        library.crashBody3Clip = Pick(library.crashBody3Clip, replace, "impactPlate_heavy_000.ogg", "crash_2.wav");
        library.eliminatedClip = Pick(library.eliminatedClip, replace, "explosionCrunch_000.ogg", "eliminated.wav");
        library.firstPlaceClip = Pick(library.firstPlaceClip, replace, "668436__david819__win.mp3", "place_1.wav");
        library.secondPlaceClip = Pick(library.secondPlaceClip, replace, "668436__david819__win.mp3", "place_2.wav");
        library.thirdPlaceClip = Pick(library.thirdPlaceClip, replace, "668436__david819__win.mp3", "place_3.wav");
        library.didNotPlaceClip = Pick(library.didNotPlaceClip, replace, "435199__lilmati__game-over-02-terminal.wav", "did_not_place.wav");

        // Music streams from disk (it is five minutes long). Crashes are made mono so they can be placed in 3D.
        SetImport(library.music, true, false);
        SetImport(library.crashBody1Clip, false, true);
        SetImport(library.crashBody2Clip, false, true);
        SetImport(library.crashBody3Clip, false, true);
        SetImport(library.eliminatedClip, false, true);

        EditorUtility.SetDirty(library);
        AssetDatabase.SaveAssets();
        Selection.activeObject = library;
        EditorGUIUtility.PingObject(library);
        Debug.Log("Audio library ready at " + LibraryPath);
    }

    static AudioClip Pick(AudioClip current, bool replace, string soundFile, string placeholderFile)
    {
        if (current != null && !replace) return current;

        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{SoundsFolder}/{soundFile}");
        if (clip == null && placeholderFile != null)
            clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PlaceholderFolder}/{placeholderFile}");

        if (clip == null)
        {
            Debug.LogWarning($"Sound not found: {SoundsFolder}/{soundFile}");
            return current;   // keep whatever was there
        }
        return clip;
    }

    static void SetImport(AudioClip clip, bool stream, bool forceMono)
    {
        if (clip == null) return;
        var importer = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip)) as AudioImporter;
        if (importer == null) return;

        var settings = importer.defaultSampleSettings;
        bool changed = false;

        if (stream && settings.loadType != AudioClipLoadType.Streaming)
        {
            settings.loadType = AudioClipLoadType.Streaming;
            importer.defaultSampleSettings = settings;
            changed = true;
        }

        if (forceMono && !importer.forceToMono)
        {
            importer.forceToMono = true;
            changed = true;
        }

        if (changed) importer.SaveAndReimport();
    }

    // ---------------------------------------------------------------- car prefab

    [MenuItem("Tools/Demolition Derby/Audio/Add Car Sounds To Selected Prefab")]
    static void AddCarSounds()
    {
        int done = 0;

        foreach (var obj in Selection.objects)
        {
            string path = AssetDatabase.GetAssetPath(obj);
            if (string.IsNullOrEmpty(path) || !path.EndsWith(".prefab")) continue;

            var contents = PrefabUtility.LoadPrefabContents(path);

            if (contents.GetComponent<EngineSound>() == null) contents.AddComponent<EngineSound>();
            if (contents.GetComponent<CollisionSound>() == null) contents.AddComponent<CollisionSound>();

            PrefabUtility.SaveAsPrefabAsset(contents, path);
            PrefabUtility.UnloadPrefabContents(contents);
            done++;
            Debug.Log("Added EngineSound and CollisionSound to " + path);
        }

        if (done == 0)
            EditorUtility.DisplayDialog("Add Car Sounds",
                "Select the Car prefab in the Project window first (not an instance in the scene).", "OK");
    }

    // ---------------------------------------------------------------- music toggle button

    [MenuItem("Tools/Demolition Derby/Audio/Add Music Toggle To Selected Canvas")]
    static void AddMusicToggle()
    {
        var canvasObject = Selection.activeGameObject;
        if (canvasObject == null || canvasObject.GetComponentInParent<Canvas>() == null)
        {
            EditorUtility.DisplayDialog("Add Music Toggle",
                "Select a Canvas (or something inside one) in the Hierarchy first.", "OK");
            return;
        }

        var parent = canvasObject.GetComponentInParent<Canvas>().transform;

        var go = new GameObject("MusicToggleButton", typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(go, "Add Music Toggle");
        go.transform.SetParent(parent, false);

        // Top center of the screen, out of the way of the health bar and money
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -20f);
        rt.sizeDelta = new Vector2(260f, 60f);

        var image = go.AddComponent<Image>();
        image.color = new Color(0.2f, 0.2f, 0.28f, 1f);
        var button = go.AddComponent<Button>();
        button.targetGraphic = image;

        var labelObject = new GameObject("Label", typeof(RectTransform));
        labelObject.transform.SetParent(go.transform, false);
        var labelRect = (RectTransform)labelObject.transform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;

        var label = labelObject.AddComponent<TextMeshProUGUI>();
        label.text = "Music: On";
        label.fontSize = 28;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;
        label.raycastTarget = false;

        var toggle = go.AddComponent<MusicToggle>();
        toggle.label = label;

        Selection.activeGameObject = go;
        Debug.Log("Music toggle added. Save the scene.");
    }

    static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder($"{parent}/{name}"))
            AssetDatabase.CreateFolder(parent, name);
    }
}
