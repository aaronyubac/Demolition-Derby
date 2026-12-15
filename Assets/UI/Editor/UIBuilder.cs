using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Editor tool that builds the game's UI hierarchy and wires up the scripts.
/// Menu: Tools > Demolition Derby
/// Requires TextMeshPro Essentials (Window > TextMeshPro > Import TMP Essential Resources).
/// </summary>
public static class UIBuilder
{
    static readonly Color PanelColor = new Color(0f, 0f, 0f, 0.75f);
    static readonly Color ButtonColor = new Color(0.2f, 0.2f, 0.28f, 1f);
    static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

    // ---------------------------------------------------------------- Game UI

    [MenuItem("Tools/Demolition Derby/Build Game UI (HUD, Pause, Game Over)")]
    static void BuildGameUI()
    {
        EnsureEventSystem();
        var canvas = CreateCanvas("GameUI");

        // ---- HUD
        var hudRoot = CreateRect("HUD", canvas.transform);
        Stretch(hudRoot);
        var hud = hudRoot.gameObject.AddComponent<HudController>();

        var bar = CreateBar(hudRoot, "HealthBar", out var fill);
        Place(bar.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(40f, 40f), new Vector2(520f, 36f));
        hud.healthBar = bar;
        hud.healthFill = fill;

        hud.healthText = CreateLabel(bar.transform, "HealthText", "100 / 100", 24, TextAlignmentOptions.Center);
        Stretch(hud.healthText.rectTransform);

        hud.speedText = CreateLabel(hudRoot, "SpeedText", "0 km/h", 44, TextAlignmentOptions.BottomRight);
        Place(hud.speedText.rectTransform, new Vector2(1f, 0f), new Vector2(-40f, 40f), new Vector2(500f, 70f));

        hud.botsText = CreateLabel(hudRoot, "BotsText", "Bots left: 0", 36, TextAlignmentOptions.TopLeft);
        Place(hud.botsText.rectTransform, new Vector2(0f, 1f), new Vector2(40f, -40f), new Vector2(600f, 60f));

        // ---- Game over (root stays active; panel child is toggled)
        var overRoot = CreateRect("GameOver", canvas.transform);
        Stretch(overRoot);
        var over = overRoot.gameObject.AddComponent<GameOverUI>();

        var overPanel = CreatePanel(overRoot, "Panel");
        over.panel = overPanel.gameObject;
        over.titleText = CreateLabel(overPanel, "Title", "YOU WIN!", 96, TextAlignmentOptions.Center);
        Place(over.titleText.rectTransform, Center, new Vector2(0f, 160f), new Vector2(1400f, 160f));
        over.restartButton = CreateButton(overPanel, "RestartButton", "Restart", new Vector2(0f, 0f));
        over.menuButton = CreateButton(overPanel, "MenuButton", "Main Menu", new Vector2(0f, -110f));

        // ---- Pause
        var pauseRoot = CreateRect("Pause", canvas.transform);
        Stretch(pauseRoot);
        var pause = pauseRoot.gameObject.AddComponent<PauseMenu>();

        var pausePanel = CreatePanel(pauseRoot, "Panel");
        pause.panel = pausePanel.gameObject;
        var pauseTitle = CreateLabel(pausePanel, "Title", "PAUSED", 96, TextAlignmentOptions.Center);
        Place(pauseTitle.rectTransform, Center, new Vector2(0f, 200f), new Vector2(1400f, 160f));
        pause.resumeButton = CreateButton(pausePanel, "ResumeButton", "Resume", new Vector2(0f, 60f));
        pause.restartButton = CreateButton(pausePanel, "RestartButton", "Restart", new Vector2(0f, -50f));
        pause.menuButton = CreateButton(pausePanel, "MenuButton", "Main Menu", new Vector2(0f, -160f));

        Finish(canvas.gameObject, hud, over, pause);
    }

    // -------------------------------------------------------------- Main menu

    [MenuItem("Tools/Demolition Derby/Build Main Menu UI")]
    static void BuildMainMenuUI()
    {
        EnsureEventSystem();
        var canvas = CreateCanvas("MenuUI");

        var root = CreateRect("MainMenu", canvas.transform);
        Stretch(root);
        var menu = root.gameObject.AddComponent<MainMenu>();

        var background = CreatePanel(root, "Background");
        background.GetComponent<Image>().color = new Color(0.08f, 0.08f, 0.1f, 1f);

        var title = CreateLabel(background, "Title", "DEMOLITION DERBY", 120, TextAlignmentOptions.Center);
        Place(title.rectTransform, Center, new Vector2(0f, 220f), new Vector2(1700f, 200f));

        menu.playButton = CreateButton(background, "PlayButton", "Play", new Vector2(0f, 20f));
        menu.quitButton = CreateButton(background, "QuitButton", "Quit", new Vector2(0f, -90f));

        Finish(canvas.gameObject, menu);
    }

    // ---------------------------------------------------------------- Helpers

    static void Finish(GameObject canvas, params Object[] touched)
    {
        foreach (var obj in touched) EditorUtility.SetDirty(obj);
        EditorSceneManager.MarkSceneDirty(canvas.scene);
        Selection.activeGameObject = canvas;
        Debug.Log($"{canvas.name} created. Save the scene (Ctrl+S).");
    }

    static void EnsureEventSystem()
    {
        var existing = Object.FindAnyObjectByType<EventSystem>();
        if (existing == null)
        {
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            Undo.RegisterCreatedObjectUndo(go, "Create EventSystem");
            return;
        }

        // The project uses the Input System package, so the old module won't receive clicks
        var legacy = existing.GetComponent<StandaloneInputModule>();
        if (legacy != null) Object.DestroyImmediate(legacy);
        if (existing.GetComponent<InputSystemUIInputModule>() == null)
            existing.gameObject.AddComponent<InputSystemUIInputModule>();
    }

    static Canvas CreateCanvas(string name)
    {
        var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(go, "Create " + name);

        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        return canvas;
    }

    static RectTransform CreateRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    // Anchors and pivot on the same point, positioned relative to it
    static void Place(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
    }

    static RectTransform CreatePanel(Transform parent, string name)
    {
        var rt = CreateRect(name, parent);
        Stretch(rt);
        var image = rt.gameObject.AddComponent<Image>();
        image.color = PanelColor;
        return rt;
    }

    static TMP_Text CreateLabel(Transform parent, string name, string text, float size, TextAlignmentOptions align)
    {
        var rt = CreateRect(name, parent);
        var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.alignment = align;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        return tmp;
    }

    static Button CreateButton(Transform parent, string name, string label, Vector2 position)
    {
        var rt = CreateRect(name, parent);
        Place(rt, Center, position, new Vector2(420f, 80f));

        var image = rt.gameObject.AddComponent<Image>();
        image.color = ButtonColor;
        var button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = image;

        var text = CreateLabel(rt, "Label", label, 40, TextAlignmentOptions.Center);
        Stretch(text.rectTransform);
        return button;
    }

    static Slider CreateBar(Transform parent, string name, out Image fill)
    {
        var root = CreateRect(name, parent);
        var background = root.gameObject.AddComponent<Image>();
        background.color = new Color(0f, 0f, 0f, 0.6f);

        var fillArea = CreateRect("Fill Area", root);
        Stretch(fillArea);

        var fillRect = CreateRect("Fill", fillArea);
        Stretch(fillRect);
        fill = fillRect.gameObject.AddComponent<Image>();
        fill.color = Color.green;

        var slider = root.gameObject.AddComponent<Slider>();
        slider.fillRect = fillRect;
        slider.targetGraphic = null;
        slider.transition = Selectable.Transition.None;
        slider.interactable = false;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;
        return slider;
    }
}
