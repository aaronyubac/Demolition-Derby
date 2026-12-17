using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Turns the open scene into a night scene lit by the moon.
/// Menu: Tools > Demolition Derby > Lighting and Camera > Make Scene Night (Moonlight)
///
/// - The Directional Light becomes the moon: dim, cool blue-white, low in the sky.
/// - The sky becomes a dark night sky, and the moon shows up as a small disc where the light comes from.
/// - Ambient light is dark blue, and a thin dark fog is added.
/// Run it in each scene you want at night (ArenaMap, and VehicleTest if you like), then save the scene.
/// Edit the numbers below and run it again to change the look.
/// </summary>
public static class NightSceneBuilder
{
    // ---- Change these, then run the menu item again ----
    static readonly Color MoonColor = new Color(0.62f, 0.72f, 1f);        // cool blue-white
    const float MoonIntensity = 0.45f;                                    // 1 is bright day. Raise it if the arena is too dark to play.
    static readonly Vector3 MoonAngle = new Vector3(38f, -35f, 0f);       // X = how high (bigger = higher), Y = which way it shines from
    static readonly Color AmbientColor = new Color(0.07f, 0.09f, 0.18f);  // the dark blue glow that fills the shadows
    static readonly Color FogColor = new Color(0.04f, 0.06f, 0.12f);
    const float FogDensity = 0.006f;                                      // 0 = no fog
    const float MoonSize = 0.06f;                                         // size of the moon disc in the sky (0 = hidden)
    const float SkyBrightness = 0.35f;                                    // overall brightness of the sky

    [MenuItem("Tools/Demolition Derby/Lighting and Camera/Make Scene Night (Moonlight)")]
    static void MakeNight()
    {
        var scene = SceneManager.GetActiveScene();

        // Find the Directional Light: the scene's sun if it has one, otherwise the first Directional Light
        Light moon = RenderSettings.sun;
        if (moon == null || moon.type != LightType.Directional)
        {
            moon = null;
            foreach (var l in Object.FindObjectsByType<Light>())
                if (l.type == LightType.Directional) { moon = l; break; }
        }

        if (moon == null)
        {
            var go = new GameObject("Moon Light");
            Undo.RegisterCreatedObjectUndo(go, "Create moon");
            moon = go.AddComponent<Light>();
            moon.type = LightType.Directional;
        }

        Undo.RecordObject(moon, "Moonlight");
        Undo.RecordObject(moon.transform, "Moonlight");
        moon.gameObject.name = "Moon Light";
        moon.type = LightType.Directional;
        moon.color = MoonColor;
        moon.intensity = MoonIntensity;
        moon.shadows = LightShadows.Soft;
        moon.shadowStrength = 0.85f;
        moon.transform.rotation = Quaternion.Euler(MoonAngle);

        // The night sky. This sky shader draws a disc where the Directional Light comes from, which becomes the moon.
        var sky = MakeSkyMaterial();
        RenderSettings.skybox = sky;
        RenderSettings.sun = moon;

        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = AmbientColor;

        RenderSettings.fog = FogDensity > 0f;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = FogColor;
        RenderSettings.fogDensity = FogDensity;

        DynamicGI.UpdateEnvironment();
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();

        Debug.Log("Scene is now night with moonlight. Save the scene. If any camera shows a flat color instead of the sky, " +
                  "set its Environment > Background Type to Skybox.");
    }

    static Material MakeSkyMaterial()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Lighting")) AssetDatabase.CreateFolder("Assets", "Lighting");

        const string path = "Assets/Lighting/NightSky.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            var shader = Shader.Find("Skybox/Procedural");
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }

        material.SetFloat("_SunSize", MoonSize);
        material.SetFloat("_SunSizeConvergence", 8f);
        material.SetFloat("_AtmosphereThickness", 0.35f);
        material.SetColor("_SkyTint", new Color(0.12f, 0.16f, 0.38f));
        material.SetColor("_GroundColor", new Color(0.03f, 0.04f, 0.08f));
        material.SetFloat("_Exposure", SkyBrightness);
        EditorUtility.SetDirty(material);
        return material;
    }
}
