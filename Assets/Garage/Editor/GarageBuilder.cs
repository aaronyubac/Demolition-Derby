using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Editor tools for the garage system. Menu: Tools > Demolition Derby
///  1. Create Default Part Catalog
///  2. Add Customization To Selected Car Prefab
///  3. Build Garage UI
/// </summary>
public static class GarageBuilder
{
    const string PartsFolder = "Assets/Garage/Parts";
    const string ResourcesFolder = "Assets/Garage/Resources";

    static readonly Color PanelColor = new Color(0f, 0f, 0f, 0.75f);
    static readonly Color ButtonColor = new Color(0.2f, 0.2f, 0.28f, 1f);

    // ------------------------------------------------------------ 1. Catalog

    [MenuItem("Tools/Demolition Derby/Create Default Part Catalog")]
    static void CreateCatalog()
    {
        EnsureFolder("Assets/Garage", "Parts");
        EnsureFolder("Assets/Garage", "Resources");

        var catalog = LoadOrCreate<PartCatalog>(ResourcesFolder + "/PartCatalog.asset");

        // Cockpit: mostly speed, a little strength
        catalog.cockpits = new[]
        {
            Part("Cockpit1", PartType.Cockpit, 1, "Stock Cockpit",   0,    0f,     0f,    0f, new Color(0.55f, 0.6f, 0.65f),  Vector3.one),
            Part("Cockpit2", PartType.Cockpit, 2, "Sport Cockpit",   1000, 0.12f,  0.04f, 0f, new Color(0.2f, 0.5f, 0.9f),    new Vector3(1f, 1.1f, 1f)),
            Part("Cockpit3", PartType.Cockpit, 3, "Racing Cockpit",  2500, 0.25f,  0.08f, 0f, new Color(0.9f, 0.7f, 0.15f),   new Vector3(1f, 1.2f, 1.05f)),
        };

        // Body: mostly strength, a small speed penalty
        catalog.bodies = new[]
        {
            Part("Body1", PartType.Body, 1, "Stock Body",      0,    0f,     0f,    0f, new Color(0.5f, 0.5f, 0.55f),   Vector3.one),
            Part("Body2", PartType.Body, 2, "Reinforced Body", 1000, -0.03f, 0.30f, 0f, new Color(0.75f, 0.3f, 0.25f),   Vector3.one),
            Part("Body3", PartType.Body, 3, "Armored Body",    2500, -0.06f, 0.60f, 0f, new Color(0.25f, 0.27f, 0.3f),   Vector3.one),
        };

        // Wheels: handling only
        catalog.wheels = new[]
        {
            Part("Wheels1", PartType.Wheels, 1, "Stock Wheels",  0,    0f, 0f, 0f,    new Color(0.12f, 0.12f, 0.12f),  Vector3.one),
            Part("Wheels2", PartType.Wheels, 2, "Grip Wheels",   1000, 0f, 0f, 0.15f, new Color(0.1f, 0.35f, 0.15f),   new Vector3(1f, 1.3f, 1f)),
            Part("Wheels3", PartType.Wheels, 3, "Racing Wheels", 2500, 0f, 0f, 0.30f, new Color(0.7f, 0.1f, 0.1f),     new Vector3(1f, 1.6f, 1f)),
        };

        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssets();
        Selection.activeObject = catalog;
        Debug.Log("Part catalog created in " + ResourcesFolder + ". Tune prices and bonuses in the part assets in " + PartsFolder + ".");
    }

    static VehiclePartData Part(string file, PartType type, int level, string displayName, int priceCents,
                                float speed, float strength, float handling, Color tint, Vector3 scale)
    {
        var part = LoadOrCreate<VehiclePartData>($"{PartsFolder}/{file}.asset");
        part.type = type;
        part.level = level;
        part.displayName = displayName;
        part.priceCents = priceCents;
        part.speedBonus = speed;
        part.strengthBonus = strength;
        part.handlingBonus = handling;
        part.tint = tint;
        part.visualScale = scale;
        EditorUtility.SetDirty(part);
        return part;
    }

    static T LoadOrCreate<T>(string path) where T : ScriptableObject
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
        }
        return asset;
    }

    static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder($"{parent}/{name}"))
            AssetDatabase.CreateFolder(parent, name);
    }

    // ------------------------------------------------------ 2. Car prefab setup

    [MenuItem("Tools/Demolition Derby/Add Customization To Selected Car Prefab")]
    static void AddCustomizationToPrefab()
    {
        string path = AssetDatabase.GetAssetPath(Selection.activeObject);
        if (string.IsNullOrEmpty(path) || !path.EndsWith(".prefab"))
        {
            EditorUtility.DisplayDialog("Select the Car prefab",
                "Click the Car prefab in the Project window first, then run this again.", "OK");
            return;
        }

        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var body = root.transform.Find("Body");
            var cockpit = root.transform.Find("Cockpit");

            if (cockpit == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "Cockpit";
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = new Vector3(0f, 1.2f, -0.3f);
                go.transform.localScale = new Vector3(1.6f, 0.6f, 1.8f);
                Object.DestroyImmediate(go.GetComponent<Collider>()); // visual only, keeps the physics unchanged
                cockpit = go.transform;
            }

            var wheels = new List<Renderer>();
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
                if (r.transform.parent != null && r.transform.parent.name.EndsWith("_Mesh"))
                    wheels.Add(r);

            if (wheels.Count != 4)
                Debug.LogWarning($"Expected 4 wheel visuals under objects named *_Mesh but found {wheels.Count}. Check the wheel hierarchy.");
            if (body == null)
                Debug.LogWarning("No child named 'Body' found, so the body tint won't be applied.");

            var customizer = root.GetComponent<VehicleCustomizer>();
            if (customizer == null) customizer = root.AddComponent<VehicleCustomizer>();

            customizer.body = body != null ? body.GetComponent<Renderer>() : null;
            customizer.cockpit = cockpit.GetComponent<Renderer>();
            customizer.wheels = wheels.ToArray();

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Debug.Log("Customization added to " + path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // ------------------------------------------------------------ 3. Garage UI

    [MenuItem("Tools/Demolition Derby/Build Garage UI")]
    static void BuildGarageUI()
    {
        var previewCustomizer = Object.FindAnyObjectByType<VehicleCustomizer>();
        if (previewCustomizer == null)
        {
            EditorUtility.DisplayDialog("Add the car first",
                "Drag the Car prefab into this scene at Position (0, 0, 0), then run this again.", "OK");
            return;
        }

        EnsureEventSystem();
        var canvas = CreateCanvas("GarageUI");

        var rootRt = CreateRect("Garage", canvas.transform);
        Stretch(rootRt);
        var ui = rootRt.gameObject.AddComponent<GarageUI>();
        ui.previewCar = previewCustomizer;

        var previewObject = new GameObject("GaragePreview");
        Undo.RegisterCreatedObjectUndo(previewObject, "Create GaragePreview");
        var preview = previewObject.AddComponent<GaragePreview>();
        preview.car = previewCustomizer.transform;

        // ---- Top bar and buttons
        ui.moneyText = CreateLabel(rootRt, "Money", "$0.00", 56, TextAlignmentOptions.TopRight);
        Place(ui.moneyText.rectTransform, new Vector2(1f, 1f), new Vector2(-40f, -30f), new Vector2(600f, 80f));

        ui.garageTabButton = CreateButton(rootRt, "GarageTab", "Garage", new Vector2(0f, 1f), new Vector2(40f, -30f), new Vector2(260f, 80f), 38f);
        ui.shopTabButton = CreateButton(rootRt, "ShopTab", "Shop", new Vector2(0f, 1f), new Vector2(320f, -30f), new Vector2(260f, 80f), 38f);
        ui.backButton = CreateButton(rootRt, "BackButton", "Back", new Vector2(0f, 0f), new Vector2(40f, 40f), new Vector2(300f, 90f), 40f);
        ui.startRaceButton = CreateButton(rootRt, "StartRaceButton", "Start Race", new Vector2(1f, 0f), new Vector2(-40f, 40f), new Vector2(520f, 100f), 46f);

        // ---- Content area on the right (the car shows on the left)
        var content = CreateRect("Content", rootRt);
        Place(content, new Vector2(1f, 0.5f), new Vector2(-40f, 0f), new Vector2(900f, 760f));

        var garagePanel = CreatePanel(content, "GaragePanel");
        var summary = CreateLabel(garagePanel, "Summary", "", 40, TextAlignmentOptions.TopLeft);
        Stretch(summary.rectTransform);
        summary.rectTransform.offsetMin = new Vector2(30f, 30f);
        summary.rectTransform.offsetMax = new Vector2(-30f, -30f);
        ui.vehicleSummaryText = summary;
        ui.garagePanel = garagePanel.gameObject;

        var shopPanel = CreatePanel(content, "ShopPanel");
        ui.cockpitRow = CreateShopRow(shopPanel, "CockpitRow", "COCKPIT", 0);
        ui.bodyRow = CreateShopRow(shopPanel, "BodyRow", "BODY", 1);
        ui.wheelsRow = CreateShopRow(shopPanel, "WheelsRow", "WHEELS", 2);
        ui.shopPanel = shopPanel.gameObject;
        shopPanel.gameObject.SetActive(false);

        EditorUtility.SetDirty(ui);
        EditorUtility.SetDirty(preview);
        EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
        Selection.activeGameObject = canvas.gameObject;
        Debug.Log("Garage UI created. Save the scene (Ctrl+S).");
    }

    static GarageUI.ShopRow CreateShopRow(Transform parent, string name, string title, int index)
    {
        var rt = CreateRect(name, parent);
        Place(rt, new Vector2(0.5f, 1f), new Vector2(0f, -10f - index * 245f), new Vector2(860f, 235f));
        var background = rt.gameObject.AddComponent<Image>();
        background.color = new Color(0.15f, 0.15f, 0.2f, 0.95f);

        var row = new GarageUI.ShopRow();

        row.titleText = CreateLabel(rt, "Title", title, 38, TextAlignmentOptions.TopLeft);
        Place(row.titleText.rectTransform, new Vector2(0f, 1f), new Vector2(20f, -15f), new Vector2(820f, 50f));

        row.infoText = CreateLabel(rt, "Info", "", 30, TextAlignmentOptions.TopLeft);
        Place(row.infoText.rectTransform, new Vector2(0f, 1f), new Vector2(20f, -70f), new Vector2(820f, 100f));

        row.buyButton = CreateButton(rt, "BuyButton", "Upgrade", new Vector2(1f, 0f), new Vector2(-20f, 15f), new Vector2(420f, 70f), 32f);
        row.buyButtonText = row.buyButton.GetComponentInChildren<TMP_Text>();
        return row;
    }

    // ---------------------------------------------------------------- Helpers

    static void EnsureEventSystem()
    {
        var existing = Object.FindAnyObjectByType<EventSystem>();
        if (existing == null)
        {
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            Undo.RegisterCreatedObjectUndo(go, "Create EventSystem");
            return;
        }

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

    static Button CreateButton(Transform parent, string name, string label, Vector2 anchor, Vector2 position, Vector2 size, float fontSize)
    {
        var rt = CreateRect(name, parent);
        Place(rt, anchor, position, size);

        var image = rt.gameObject.AddComponent<Image>();
        image.color = ButtonColor;
        var button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = image;

        var text = CreateLabel(rt, "Label", label, fontSize, TextAlignmentOptions.Center);
        Stretch(text.rectTransform);
        return button;
    }
}
