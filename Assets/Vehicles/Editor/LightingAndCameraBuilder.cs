using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Editor tools (Tools > Demolition Derby > Lighting and Camera).
///   Add Spotlights To Light Towers   - puts a Spot Light on every light tower in the open scene, aimed at the arena center
///   Add Effects To Selected Car Prefab - adds CameraEffects and WreckGlow to the Car prefab
/// </summary>
public static class LightingAndCameraBuilder
{
    const string SpotlightName = "TowerSpotlight";

    // ---------------------------------------------------------------- tower spotlights

    [MenuItem("Tools/Demolition Derby/Lighting and Camera/Add Spotlights To Light Towers")]
    static void AddTowerSpotlights()
    {
        var scene = SceneManager.GetActiveScene();

        // Find every tower: an object named LightTower_something whose parent is not also a tower
        var towers = new List<Transform>();
        foreach (var root in scene.GetRootGameObjects())
            CollectTowers(root.transform, towers);

        if (towers.Count == 0)
        {
            EditorUtility.DisplayDialog("Add Spotlights",
                "No objects named LightTower_... were found in the open scene. Open the arena scene first.", "OK");
            return;
        }

        // The arena center is the middle of the towers, down at ground level
        Vector3 center = Vector3.zero;
        foreach (var tower in towers) center += tower.position;
        center /= towers.Count;
        center.y = 0f;

        int added = 0;
        foreach (var tower in towers)
        {
            // Light_Bank is the lamp panel at the top. If it is missing, use the tower itself.
            Transform bank = FindDeep(tower, "Light_Bank");
            Transform mount = bank != null ? bank : tower;

            Vector3 position = mount.position;
            var bankRenderer = mount.GetComponentInChildren<Renderer>();
            if (bankRenderer != null) position = bankRenderer.bounds.center;

            // Replace a spotlight from an earlier run, so running this twice doesn't double the lights
            var old = mount.Find(SpotlightName);
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

            var go = new GameObject(SpotlightName);
            Undo.RegisterCreatedObjectUndo(go, "Add tower spotlight");
            go.transform.SetParent(mount, true);
            go.transform.position = position;
            go.transform.rotation = Quaternion.LookRotation((center - position).normalized);

            float distance = Vector3.Distance(position, center);

            var spot = go.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(1f, 0.95f, 0.8f);
            spot.range = distance * 1.6f;
            spot.spotAngle = 85f;
            spot.innerSpotAngle = 55f;
            // Light fades with the square of distance, so a far tower needs a big number
            spot.intensity = Mathf.Max(60f, 0.5f * distance * distance);
            spot.shadows = LightShadows.None;
            added++;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"Added {added} tower spotlights, aimed at {center}. Save the scene. " +
                  "If they look too bright or too dim, change Intensity on the TowerSpotlight objects.");
    }

    static void CollectTowers(Transform t, List<Transform> found)
    {
        bool isTower = t.name.StartsWith("LightTower_");
        if (isTower)
        {
            found.Add(t);
            return;   // don't look inside a tower for more towers
        }

        foreach (Transform child in t) CollectTowers(child, found);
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

    // ---------------------------------------------------------------- car prefab

    [MenuItem("Tools/Demolition Derby/Lighting and Camera/Add Effects To Selected Car Prefab")]
    static void AddCarEffects()
    {
        int done = 0;

        foreach (var obj in Selection.objects)
        {
            string path = AssetDatabase.GetAssetPath(obj);
            if (string.IsNullOrEmpty(path) || !path.EndsWith(".prefab")) continue;

            var contents = PrefabUtility.LoadPrefabContents(path);

            if (contents.GetComponent<CameraEffects>() == null) contents.AddComponent<CameraEffects>();
            if (contents.GetComponent<WreckGlow>() == null) contents.AddComponent<WreckGlow>();

            PrefabUtility.SaveAsPrefabAsset(contents, path);
            PrefabUtility.UnloadPrefabContents(contents);
            done++;
            Debug.Log("Added CameraEffects and WreckGlow to " + path);
        }

        if (done == 0)
            EditorUtility.DisplayDialog("Add Effects",
                "Select the Car prefab in the Project window first (not an instance in the scene).", "OK");
    }
}
