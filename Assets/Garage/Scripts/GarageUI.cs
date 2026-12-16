using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// The garage and shop screen. The Garage tab shows the current vehicle and its stats;
/// the Shop tab lets the player buy the next level of each part.
/// </summary>
public class GarageUI : MonoBehaviour
{
    [Serializable]
    public class ShopRow
    {
        public TMP_Text titleText;
        public TMP_Text infoText;
        public Button buyButton;
        public TMP_Text buyButtonText;
    }

    [Header("Top bar")]
    public TMP_Text moneyText;
    public Button garageTabButton;
    public Button shopTabButton;
    public Button startRaceButton;
    public Button backButton;

    [Header("Panels")]
    public GameObject garagePanel;
    public GameObject shopPanel;

    [Header("Garage tab")]
    public TMP_Text vehicleSummaryText;

    [Header("Shop tab")]
    public ShopRow cockpitRow;
    public ShopRow bodyRow;
    public ShopRow wheelsRow;

    [Header("Preview")]
    public VehicleCustomizer previewCar;

    [Header("Scenes")]
    public string raceSceneName = "VehicleTest";
    public string menuSceneName = "MainMenu";

    void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        garageTabButton.onClick.AddListener(() => ShowTab(false));
        shopTabButton.onClick.AddListener(() => ShowTab(true));
        startRaceButton.onClick.AddListener(() => SceneManager.LoadScene(raceSceneName));
        backButton.onClick.AddListener(() => SceneManager.LoadScene(menuSceneName));

        cockpitRow.buyButton.onClick.AddListener(() => Buy(PartType.Cockpit));
        bodyRow.buyButton.onClick.AddListener(() => Buy(PartType.Body));
        wheelsRow.buyButton.onClick.AddListener(() => Buy(PartType.Wheels));

        PlayerProfile.Changed += Refresh;

        ShowTab(false);
        Refresh();
    }

    void OnDestroy()
    {
        PlayerProfile.Changed -= Refresh;
    }

       void Update()
    {
        // Testing shortcut: F1 gives $10. Debug.isDebugBuild is true in the editor
        // and in development builds, and false in release builds.
        if (Debug.isDebugBuild && Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame)
            PlayerProfile.AddMoney(1000);
    }

    void ShowTab(bool showShop)
    {
        garagePanel.SetActive(!showShop);
        shopPanel.SetActive(showShop);
    }

    void Buy(PartType type)
    {
        PlayerProfile.TryUpgrade(PartCatalog.Instance, type); // fires Changed, which refreshes the screen
    }

    void Refresh()
    {
        var catalog = PartCatalog.Instance;
        if (catalog == null)
        {
            vehicleSummaryText.text = "No part catalog found.\nRun Tools > Demolition Derby > Create Default Part Catalog.";
            return;
        }

        var loadout = PlayerProfile.Loadout;
        moneyText.text = PlayerProfile.FormatMoney(PlayerProfile.MoneyCents);

        VehicleStats stats = previewCar != null ? previewCar.Apply(loadout) : catalog.Evaluate(loadout);

        var cockpit = catalog.Get(PartType.Cockpit, loadout.cockpitLevel);
        var body = catalog.Get(PartType.Body, loadout.bodyLevel);
        var wheels = catalog.Get(PartType.Wheels, loadout.wheelsLevel);

        vehicleSummaryText.text =
            "<b>YOUR VEHICLE</b>\n\n" +
            $"Cockpit:  {NameOf(cockpit)}  (Lv {loadout.cockpitLevel}/{PartCatalog.MaxLevel})\n" +
            $"Body:  {NameOf(body)}  (Lv {loadout.bodyLevel}/{PartCatalog.MaxLevel})\n" +
            $"Wheels:  {NameOf(wheels)}  (Lv {loadout.wheelsLevel}/{PartCatalog.MaxLevel})\n\n" +
            "<b>STATS</b>\n\n" +
            $"Speed:  {Percent(stats.speed)}\n" +
            $"Strength:  {Percent(stats.strength)}\n" +
            $"Handling:  {Percent(stats.handling)}";

        RefreshRow(cockpitRow, catalog, loadout, PartType.Cockpit, "COCKPIT");
        RefreshRow(bodyRow, catalog, loadout, PartType.Body, "BODY");
        RefreshRow(wheelsRow, catalog, loadout, PartType.Wheels, "WHEELS");
    }

    void RefreshRow(ShopRow row, PartCatalog catalog, VehicleLoadout loadout, PartType type, string title)
    {
        int level = loadout.GetLevel(type);
        var current = catalog.Get(type, level);
        row.titleText.text = $"{title}   Level {level}/{PartCatalog.MaxLevel}";

        if (level >= PartCatalog.MaxLevel)
        {
            row.infoText.text = $"{NameOf(current)}\nFully upgraded";
            row.buyButton.interactable = false;
            row.buyButtonText.text = "MAX";
            return;
        }

        var next = catalog.Get(type, level + 1);
        row.infoText.text = $"{NameOf(current)}  >  {NameOf(next)}\n{DescribeChange(current, next)}";

        int price = next != null ? next.priceCents : 0;
        bool canAfford = PlayerProfile.MoneyCents >= price;
        row.buyButton.interactable = canAfford;
        row.buyButtonText.text = canAfford
            ? $"Upgrade  {PlayerProfile.FormatMoney(price)}"
            : $"Need  {PlayerProfile.FormatMoney(price)}";
    }

    static string NameOf(VehiclePartData part)
    {
        return part != null ? part.displayName : "-";
    }

    static string Percent(float multiplier)
    {
        return $"{Mathf.RoundToInt(multiplier * 100f)}%";
    }

    static string DescribeChange(VehiclePartData from, VehiclePartData to)
    {
        if (from == null || to == null) return "";

        var changes = new List<string>();
        AddDelta(changes, "Speed", to.speedBonus - from.speedBonus);
        AddDelta(changes, "Strength", to.strengthBonus - from.strengthBonus);
        AddDelta(changes, "Handling", to.handlingBonus - from.handlingBonus);
        return changes.Count > 0 ? string.Join(", ", changes) : "No stat change";
    }

    static void AddDelta(List<string> list, string label, float delta)
    {
        int percent = Mathf.RoundToInt(delta * 100f);
        if (percent == 0) return;
        list.Add($"{label} {(percent > 0 ? "+" : "")}{percent}%");
    }
}
