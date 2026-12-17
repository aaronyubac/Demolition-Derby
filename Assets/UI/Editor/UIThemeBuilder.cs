using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

/// <summary>
/// Gives the open scene's menus a cartoon "demolition derby" look: a chunky comic font, rounded outlined buttons,
/// hazard-stripe tape, and a livelier title screen. It restyles the menus that are already there, so nothing is rewired.
/// Menu: Tools > Demolition Derby > Apply Cartoon UI Theme To Open Scene
/// Run it once in each scene that has UI: MainMenu, Garage, and the arena (HUD, pause, game over). Then save the scene.
/// Running it again is safe. It rebuilds its own decorations (everything named Deco_...).
/// </summary>
public static class UIThemeBuilder
{
    const string ThemeFolder = "Assets/UI/Theme";
    const string FontFile = "Assets/UI/Fonts/LuckiestGuy-Regular.ttf";

    // ---- Colors. Change these and run it again. ----
    static readonly Color Ink = new Color(0.03f, 0.02f, 0.08f);          // outlines
    static readonly Color Yellow = new Color(1f, 0.83f, 0.12f);
    static readonly Color Orange = new Color(1f, 0.55f, 0.08f);
    static readonly Color Green = new Color(0.22f, 0.78f, 0.3f);
    static readonly Color Red = new Color(0.92f, 0.22f, 0.25f);
    static readonly Color Blue = new Color(0.2f, 0.5f, 0.95f);
    static readonly Color Purple = new Color(0.58f, 0.36f, 0.95f);
    static readonly Color Teal = new Color(0.12f, 0.7f, 0.72f);
    static readonly Color CardColor = new Color(0.06f, 0.07f, 0.19f, 0.97f);

    class Theme
    {
        public Sprite Box, Stripes, Gradient, Glow;
        public TMP_FontAsset Font;
        public Material TextMaterial;
    }

    [MenuItem("Tools/Demolition Derby/Apply Cartoon UI Theme To Open Scene")]
    static void Apply()
    {
        var scene = SceneManager.GetActiveScene();

        var canvases = new List<Canvas>();
        foreach (var root in scene.GetRootGameObjects())
            canvases.AddRange(root.GetComponentsInChildren<Canvas>(true));

        if (canvases.Count == 0)
        {
            EditorUtility.DisplayDialog("Cartoon UI", "No Canvas found in the open scene. Open MainMenu, Garage or the arena scene first.", "OK");
            return;
        }

        var theme = BuildTheme();

        foreach (var canvas in canvases)
        {
            ClearDecor(canvas.transform);
            StyleButtons(canvas, theme);
            StyleTexts(canvas, theme);
            StylePanels(canvas, theme);
            StyleHud(canvas, theme);
            StyleOverlays(canvas, theme);
            StyleMainMenu(canvas, theme);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("Cartoon UI theme applied to " + scene.name + ". Save the scene (Ctrl+S).");
    }

    // ---------------------------------------------------------------- the theme assets

    static Theme BuildTheme()
    {
        if (!AssetDatabase.IsValidFolder(ThemeFolder)) AssetDatabase.CreateFolder("Assets/UI", "Theme");

        var theme = new Theme();

        // Rounded box (nine-sliced, so it stretches without distorting the corners)
        theme.Box = MakeSprite("RoundedBox", 128, 128, 40, false, (x, y) =>
        {
            float px = x + 0.5f - 64f, py = y + 0.5f - 64f;
            float qx = Mathf.Abs(px) - 28f, qy = Mathf.Abs(py) - 28f;
            float d = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - 36f;
            return new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d));
        });

        // Yellow and black hazard stripes that tile sideways
        theme.Stripes = MakeSprite("HazardStripes", 64, 64, 0, true, (x, y) =>
            ((x + y) % 64) < 32 ? new Color(1f, 0.82f, 0.1f) : new Color(0.1f, 0.1f, 0.12f));

        // Night-sky gradient for the title screen
        theme.Gradient = MakeSprite("NightGradient", 4, 256, 0, false, (x, y) =>
            Color.Lerp(new Color(0.03f, 0.04f, 0.12f), new Color(0.2f, 0.06f, 0.3f), y / 255f));

        // Soft glow behind the title
        theme.Glow = MakeSprite("SoftGlow", 256, 256, 0, false, (x, y) =>
        {
            float dx = (x + 0.5f - 128f) / 128f, dy = (y + 0.5f - 128f) / 128f;
            float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
            return new Color(1f, 1f, 1f, a * a);
        });

        theme.Font = GetFont();
        if (theme.Font != null) theme.TextMaterial = GetTextMaterial(theme.Font);
        else Debug.LogWarning("Could not create the font asset, so the normal font is kept. Check that " + FontFile + " is in the project.");

        return theme;
    }

    static Sprite MakeSprite(string name, int width, int height, int border, bool tiled, System.Func<int, int, Color> pixel)
    {
        string path = $"{ThemeFolder}/{name}.png";
        var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (existing != null) return existing;

        var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        var pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                pixels[y * width + x] = pixel(x, y);
        tex.SetPixels32(pixels);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 100f;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.filterMode = FilterMode.Bilinear;
        importer.wrapMode = tiled ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.spriteBorder = new Vector4(border, border, border, border);

        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static TMP_FontAsset GetFont()
    {
        string path = ThemeFolder + "/LuckiestGuy SDF.asset";
        var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (asset != null) return asset;

        var font = AssetDatabase.LoadAssetAtPath<Font>(FontFile);
        if (font == null) return null;

        try
        {
            asset = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024);
            if (asset == null) return null;

            asset.name = "LuckiestGuy SDF";
            AssetDatabase.CreateAsset(asset, path);

            if (asset.atlasTextures != null && asset.atlasTextures.Length > 0 && asset.atlasTextures[0] != null)
            {
                asset.atlasTextures[0].name = "LuckiestGuy Atlas";
                AssetDatabase.AddObjectToAsset(asset.atlasTextures[0], asset);
            }
            if (asset.material != null)
            {
                asset.material.name = "LuckiestGuy Material";
                AssetDatabase.AddObjectToAsset(asset.material, asset);
            }

            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            return asset;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("Font asset could not be created: " + e.Message);
            return null;
        }
    }

    // A copy of the font's material with a thick dark outline and a hard drop shadow
    static Material GetTextMaterial(TMP_FontAsset font)
    {
        string path = ThemeFolder + "/LuckiestGuy Outline.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(font.material) { name = "LuckiestGuy Outline" };
            AssetDatabase.CreateAsset(material, path);
        }

        material.EnableKeyword("OUTLINE_ON");
        material.SetFloat("_OutlineWidth", 0.22f);
        material.SetFloat("_OutlineSoftness", 0f);
        material.SetColor("_OutlineColor", Ink);

        material.EnableKeyword("UNDERLAY_ON");
        material.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.7f));
        material.SetFloat("_UnderlayOffsetX", 0.4f);
        material.SetFloat("_UnderlayOffsetY", -0.4f);
        material.SetFloat("_UnderlayDilate", 0.3f);
        material.SetFloat("_UnderlaySoftness", 0.1f);

        EditorUtility.SetDirty(material);
        return material;
    }

    // ---------------------------------------------------------------- buttons

    static void StyleButtons(Canvas canvas, Theme theme)
    {
        foreach (var button in canvas.GetComponentsInChildren<Button>(true))
        {
            var image = button.targetGraphic as Image;
            if (image == null) image = button.GetComponent<Image>();
            if (image == null) continue;

            var label = button.GetComponentInChildren<TMP_Text>(true);
            string text = label != null ? label.text : "";

            image.sprite = theme.Box;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1f;
            image.color = ButtonColorFor(button.name, text);

            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = new Color(0.92f, 0.92f, 0.92f, 1f);
            colors.highlightedColor = Color.white;
            colors.selectedColor = new Color(0.92f, 0.92f, 0.92f, 1f);
            colors.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
            colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.7f);
            colors.fadeDuration = 0.06f;
            button.colors = colors;

            SetEffects(button.gameObject, Ink, new Vector2(4f, 4f), new Color(0f, 0f, 0f, 0.5f), new Vector2(0f, -10f));

            if (button.GetComponent<UIButtonPop>() == null) button.gameObject.AddComponent<UIButtonPop>();

            EditorUtility.SetDirty(button);
        }
    }

    static Color ButtonColorFor(string buttonName, string label)
    {
        string s = (buttonName + " " + label).ToLowerInvariant();
        if (s.Contains("quit")) return Red;
        if (s.Contains("music")) return Teal;
        if (s.Contains("restart")) return Orange;
        if (s.Contains("menu") || s.Contains("back")) return Blue;
        if (s.Contains("garage") || s.Contains("shop")) return Purple;
        if (s.Contains("play") || s.Contains("start") || s.Contains("resume")) return Green;
        return Orange;
    }

    // ---------------------------------------------------------------- text

    static void StyleTexts(Canvas canvas, Theme theme)
    {
        foreach (var tmp in canvas.GetComponentsInChildren<TMP_Text>(true))
        {
            if (tmp.GetComponentInParent<Button>(true) != null)
            {
                StyleHeading(tmp, theme, Color.white);
                continue;
            }

            switch (tmp.name)
            {
                case "Title":
                    bool inRow = tmp.transform.parent != null && tmp.transform.parent.name.EndsWith("Row");
                    StyleHeading(tmp, theme, inRow ? new Color(1f, 0.78f, 0.25f) : Yellow);
                    break;
                case "Money": StyleHeading(tmp, theme, new Color(0.55f, 1f, 0.45f)); break;
                case "SpeedText": StyleHeading(tmp, theme, new Color(1f, 0.92f, 0.35f)); break;
                case "BotsText": StyleHeading(tmp, theme, new Color(1f, 0.72f, 0.28f)); break;
                case "HealthText": StyleHeading(tmp, theme, Color.white); break;
                case "Info":
                case "Summary":
                    tmp.color = new Color(0.92f, 0.95f, 1f);   // readable body text keeps the normal font
                    EditorUtility.SetDirty(tmp);
                    break;
                default:
                    if (tmp.fontSize >= 40f) StyleHeading(tmp, theme, Color.white);
                    break;
            }
        }
    }

    static void StyleHeading(TMP_Text tmp, Theme theme, Color color)
    {
        float max = tmp.enableAutoSizing ? tmp.fontSizeMax : tmp.fontSize;

        if (theme.Font != null)
        {
            tmp.font = theme.Font;
            if (theme.TextMaterial != null) tmp.fontSharedMaterial = theme.TextMaterial;
        }

        tmp.color = color;
        tmp.fontStyle = FontStyles.Normal;
        tmp.characterSpacing = 3f;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMax = max;
        tmp.fontSizeMin = Mathf.Max(12f, max * 0.35f);
        EditorUtility.SetDirty(tmp);
    }

    // ---------------------------------------------------------------- panels, HUD, overlays

    static void StylePanels(Canvas canvas, Theme theme)
    {
        foreach (var image in canvas.GetComponentsInChildren<Image>(true))
        {
            if (image.GetComponent<Button>() != null) continue;

            if (image.name == "GaragePanel" || image.name == "ShopPanel")
            {
                image.sprite = theme.Box;
                image.type = Image.Type.Sliced;
                image.color = new Color(0.05f, 0.06f, 0.17f, 0.88f);
                SetEffects(image.gameObject, Yellow, new Vector2(4f, 4f), new Color(0f, 0f, 0f, 0.5f), new Vector2(0f, -10f));
                EditorUtility.SetDirty(image);
            }
            else if (image.name.EndsWith("Row"))
            {
                image.sprite = theme.Box;
                image.type = Image.Type.Sliced;
                image.color = new Color(0.17f, 0.2f, 0.45f, 0.95f);
                SetEffects(image.gameObject, Ink, new Vector2(3f, 3f), new Color(0f, 0f, 0f, 0f), Vector2.zero);
                EditorUtility.SetDirty(image);
            }
        }
    }

    static void StyleHud(Canvas canvas, Theme theme)
    {
        foreach (var hud in canvas.GetComponentsInChildren<HudController>(true))
        {
            if (hud.healthBar != null)
            {
                var background = hud.healthBar.GetComponent<Image>();
                if (background != null)
                {
                    background.sprite = theme.Box;
                    background.type = Image.Type.Sliced;
                    background.color = new Color(0f, 0f, 0f, 0.7f);
                    SetEffects(background.gameObject, Ink, new Vector2(3f, 3f), new Color(0f, 0f, 0f, 0.4f), new Vector2(0f, -6f));
                    EditorUtility.SetDirty(background);
                }
            }

            if (hud.healthFill != null)
            {
                hud.healthFill.sprite = theme.Box;
                hud.healthFill.type = Image.Type.Sliced;
                EditorUtility.SetDirty(hud.healthFill);
            }
        }
    }

    // The Pause and Game Over screens: dim the game and put the content on a card with hazard tape
    static void StyleOverlays(Canvas canvas, Theme theme)
    {
        foreach (var pause in canvas.GetComponentsInChildren<PauseMenu>(true))
            if (pause.panel != null) StyleOverlay(pause.panel.transform, theme, new Vector2(1150f, 720f), new Vector2(0f, 30f));

        foreach (var over in canvas.GetComponentsInChildren<GameOverUI>(true))
            if (over.panel != null) StyleOverlay(over.panel.transform, theme, new Vector2(1300f, 720f), new Vector2(0f, 10f));
    }

    static void StyleOverlay(Transform panel, Theme theme, Vector2 size, Vector2 position)
    {
        var dim = panel.GetComponent<Image>();
        if (dim != null)
        {
            dim.color = new Color(0f, 0.01f, 0.05f, 0.72f);
            EditorUtility.SetDirty(dim);
        }

        var card = NewImage("Deco_Card", panel, theme.Box, CardColor, Image.Type.Sliced);
        Place(card.rectTransform, new Vector2(0.5f, 0.5f), position, size);
        SetEffects(card.gameObject, Yellow, new Vector2(6f, 6f), new Color(0f, 0f, 0f, 0.55f), new Vector2(0f, -14f));

        AddTape(card.transform, theme, true, 26f, new Vector2(-72f, 26f));
        AddTape(card.transform, theme, false, 26f, new Vector2(-72f, 26f));

        card.transform.SetAsFirstSibling();
    }

    static void AddTape(Transform parent, Theme theme, bool top, float inset, Vector2 size)
    {
        var tape = NewImage(top ? "Deco_TapeTop" : "Deco_TapeBottom", parent, theme.Stripes, Color.white, Image.Type.Tiled);
        var rt = tape.rectTransform;
        float y = top ? 1f : 0f;
        rt.anchorMin = new Vector2(0f, y);
        rt.anchorMax = new Vector2(1f, y);
        rt.pivot = new Vector2(0.5f, y);
        rt.sizeDelta = size;
        rt.anchoredPosition = new Vector2(0f, top ? -inset : inset);
    }

    // ---------------------------------------------------------------- the title screen

    static void StyleMainMenu(Canvas canvas, Theme theme)
    {
        var menu = canvas.GetComponentInChildren<MainMenu>(true);
        if (menu == null) return;

        var background = FindDeep(canvas.transform, "Background");
        if (background == null) background = menu.transform;

        // Night-sky gradient instead of a flat grey
        var backgroundImage = background.GetComponent<Image>();
        if (backgroundImage != null)
        {
            backgroundImage.sprite = theme.Gradient;
            backgroundImage.type = Image.Type.Simple;
            backgroundImage.color = Color.white;
            EditorUtility.SetDirty(backgroundImage);
        }

        // Glow behind the title
        var glow = NewImage("Deco_Glow", background, theme.Glow, new Color(1f, 0.45f, 0.1f, 0.5f), Image.Type.Simple);
        Place(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 230f), new Vector2(1900f, 800f));
        glow.transform.SetAsFirstSibling();

        // Marching hazard tape along the top and the bottom
        MakeScrollingTape(background, theme, true, 40f);
        MakeScrollingTape(background, theme, false, -40f);

        // Title: tilted, pulsing, yellow
        var title = FindDeep(background, "Title") as RectTransform;
        if (title != null)
        {
            title.anchoredPosition = new Vector2(0f, 250f);
            title.localRotation = Quaternion.Euler(0f, 0f, -3f);
            if (title.GetComponent<UIPulse>() == null) title.gameObject.AddComponent<UIPulse>();
            var titleText = title.GetComponent<TMP_Text>();
            if (titleText != null) StyleHeading(titleText, theme, Yellow);
        }

        // Tagline
        var tagline = NewText("Deco_Tagline", background, "SMASH  -  CRASH  -  SURVIVE", 54f, Orange, TextAlignmentOptions.Center);
        Place(tagline.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 128f), new Vector2(1400f, 80f));
        StyleHeading(tagline, theme, Orange);

        // Bigger buttons
        if (menu.playButton != null)
        {
            var rt = (RectTransform)menu.playButton.transform;
            rt.anchoredPosition = new Vector2(0f, 10f);
            rt.sizeDelta = new Vector2(540f, 112f);
        }
        if (menu.quitButton != null)
        {
            var rt = (RectTransform)menu.quitButton.transform;
            rt.anchoredPosition = new Vector2(0f, -120f);
            rt.sizeDelta = new Vector2(400f, 86f);
        }

        // The music button sits just under the top tape, in the corner
        var music = canvas.GetComponentInChildren<MusicToggle>(true);
        if (music != null)
        {
            var rt = (RectTransform)music.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-40f, -100f);
            rt.sizeDelta = new Vector2(320f, 72f);
        }

        // Controls reminder
        var controls = NewText("Deco_Controls", background, "WASD  DRIVE      SPACE  BRAKE      M  MUSIC      ESC  PAUSE", 30f,
            new Color(0.78f, 0.84f, 1f, 0.9f), TextAlignmentOptions.Center);
        Place(controls.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 100f), new Vector2(1800f, 50f));
    }

    static void MakeScrollingTape(Transform parent, Theme theme, bool top, float speed)
    {
        var tape = NewImage(top ? "Deco_TapeTop" : "Deco_TapeBottom", parent, theme.Stripes, Color.white, Image.Type.Tiled);
        var rt = tape.rectTransform;
        float y = top ? 1f : 0f;
        rt.anchorMin = new Vector2(0f, y);
        rt.anchorMax = new Vector2(1f, y);
        rt.pivot = new Vector2(0.5f, y);
        rt.sizeDelta = new Vector2(256f, 64f);      // 128 wider on each side, so it can slide
        rt.anchoredPosition = Vector2.zero;
        var scroll = tape.gameObject.AddComponent<UIStripeScroll>();
        scroll.speed = speed;

        var edge = NewImage(top ? "Deco_EdgeTop" : "Deco_EdgeBottom", parent, null, Ink, Image.Type.Simple);
        var er = edge.rectTransform;
        er.anchorMin = new Vector2(0f, y);
        er.anchorMax = new Vector2(1f, y);
        er.pivot = new Vector2(0.5f, y);
        er.sizeDelta = new Vector2(0f, 10f);
        er.anchoredPosition = new Vector2(0f, top ? -64f : 64f);
    }

    // ---------------------------------------------------------------- helpers

    static Image NewImage(string name, Transform parent, Sprite sprite, Color color, Image.Type type)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.type = type;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    static TMP_Text NewText(string name, Transform parent, string text, float size, Color color, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = align;
        tmp.raycastTarget = false;
        return tmp;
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

    // A dark outline (and an optional drop shadow) around a UI image
    static void SetEffects(GameObject go, Color outlineColor, Vector2 outlineDistance, Color shadowColor, Vector2 shadowOffset)
    {
        Outline outline = null;
        Shadow shadow = null;
        foreach (var effect in go.GetComponents<Shadow>())
        {
            if (effect is Outline) outline = (Outline)effect;
            else shadow = effect;
        }

        if (outline == null) outline = go.AddComponent<Outline>();
        outline.effectColor = outlineColor;
        outline.effectDistance = outlineDistance;
        outline.useGraphicAlpha = false;

        if (shadowColor.a > 0f)
        {
            if (shadow == null) shadow = go.AddComponent<Shadow>();
            shadow.effectColor = shadowColor;
            shadow.effectDistance = shadowOffset;
            shadow.useGraphicAlpha = false;
        }
        else if (shadow != null)
        {
            Object.DestroyImmediate(shadow);
        }
    }

    static Transform FindDeep(Transform parent, string name)
    {
        foreach (Transform child in parent)
        {
            if (child.name == name) return child;
            var deeper = FindDeep(child, name);
            if (deeper != null) return deeper;
        }
        return null;
    }

    static void ClearDecor(Transform root)
    {
        var found = new List<GameObject>();
        CollectDecor(root, found);
        foreach (var go in found)
            if (go != null) Object.DestroyImmediate(go);
    }

    static void CollectDecor(Transform parent, List<GameObject> found)
    {
        foreach (Transform child in parent)
        {
            if (child.name.StartsWith("Deco_")) found.Add(child.gameObject);
            else CollectDecor(child, found);
        }
    }
}
