using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Puts a rotating beacon of light on top of every light tower in the open scene.
/// Menu: Tools > Demolition Derby > Lighting and Camera > Add Rotating Beacons To Light Towers
///
/// Each beacon is a small glowing lamp with two opposite beams (a Spot Light plus a see-through light bar each).
/// It is turned by a real Animation Clip (BeaconSpin) played by an Animator Controller, so it uses Unity's animation system.
/// Running it again replaces the old beacons instead of adding more.
/// </summary>
public static class BeaconBuilder
{
    const string AnimationFolder = "Assets/Animation";
    const string BeaconName = "RotatingBeacon";

    // Change these, then run the menu item again
    const float SecondsPerTurn = 4f;
    const float HousingDiameter = 1.4f;
    const float BeamLength = 30f;
    const float BeamWidth = 1.0f;
    const float BeamPitchDown = 8f;      // degrees the beam points below horizontal
    const float LightRange = 90f;
    const float LightIntensity = 1500f;
    const float SpotAngle = 30f;

    [MenuItem("Tools/Demolition Derby/Lighting and Camera/Add Rotating Beacons To Light Towers")]
    static void AddBeacons()
    {
        var scene = SceneManager.GetActiveScene();

        var towers = new List<Transform>();
        foreach (var root in scene.GetRootGameObjects())
            CollectTowers(root.transform, towers);

        if (towers.Count == 0)
        {
            EditorUtility.DisplayDialog("Add Beacons",
                "No objects named LightTower_... were found in the open scene. Open the arena scene first.", "OK");
            return;
        }

        EnsureFolder("Assets", "Animation");
        EnsureFolder(AnimationFolder, "Materials");

        var controller = BuildAnimatorController(BuildClip());

        var housingMaterial = MakeMaterial("BeaconHousing", new Color(1f, 0.75f, 0.2f, 1f), false);
        var beamMaterial = MakeMaterial("BeaconBeam", new Color(1f, 0.8f, 0.3f, 0.28f), true);

        foreach (var tower in towers)
        {
            // Replace a beacon from an earlier run
            var old = tower.Find(BeaconName);
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

            // The very top of the tower
            Vector3 top = tower.position + Vector3.up * 10f;
            var renderers = tower.GetComponentsInChildren<Renderer>();
            if (renderers.Length > 0)
            {
                var bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
                top = new Vector3(bounds.center.x, bounds.max.y + HousingDiameter * 0.6f, bounds.center.z);
            }

            // The pivot is what the animation turns
            var pivot = new GameObject(BeaconName);
            Undo.RegisterCreatedObjectUndo(pivot, "Add beacon");
            pivot.transform.SetParent(tower, true);
            pivot.transform.position = top;
            pivot.transform.rotation = Quaternion.identity;

            var animator = pivot.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;

            // The glowing lamp in the middle
            var housing = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            housing.name = "Housing";
            Object.DestroyImmediate(housing.GetComponent<Collider>());
            housing.transform.SetParent(pivot.transform, false);
            housing.transform.localScale = Vector3.one * HousingDiameter;
            housing.GetComponent<Renderer>().sharedMaterial = housingMaterial;

            // Two beams, opposite each other
            BuildBeam(pivot.transform, "BeamA", 0f, beamMaterial);
            BuildBeam(pivot.transform, "BeamB", 180f, beamMaterial);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        Debug.Log($"Added rotating beacons to {towers.Count} towers. Save the scene. " +
                  "If the beams are too bright or too dim, change Intensity on the Light inside each BeamA / BeamB.");
    }

    static void BuildBeam(Transform pivot, string name, float yaw, Material beamMaterial)
    {
        var beam = new GameObject(name);
        beam.transform.SetParent(pivot, false);
        beam.transform.localRotation = Quaternion.Euler(BeamPitchDown, yaw, 0f);

        // The real light that lights the ground and buildings
        var lightObject = new GameObject("Light");
        lightObject.transform.SetParent(beam.transform, false);
        var spot = lightObject.AddComponent<Light>();
        spot.type = LightType.Spot;
        spot.color = new Color(1f, 0.8f, 0.4f);
        spot.range = LightRange;
        spot.spotAngle = SpotAngle;
        spot.innerSpotAngle = SpotAngle * 0.6f;
        spot.intensity = LightIntensity;
        spot.shadows = LightShadows.None;

        // A see-through bar so the beam can be seen in the air
        var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bar.name = "BeamVisual";
        Object.DestroyImmediate(bar.GetComponent<Collider>());
        bar.transform.SetParent(beam.transform, false);
        bar.transform.localPosition = new Vector3(0f, 0f, HousingDiameter * 0.5f + BeamLength * 0.5f);
        bar.transform.localScale = new Vector3(BeamWidth, BeamWidth, BeamLength);

        var barRenderer = bar.GetComponent<Renderer>();
        barRenderer.sharedMaterial = beamMaterial;
        barRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        barRenderer.receiveShadows = false;
    }

    // ---------------------------------------------------------------- animation assets

    static AnimationClip BuildClip()
    {
        string path = $"{AnimationFolder}/BeaconSpin.anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            clip = new AnimationClip { name = "BeaconSpin" };
            AssetDatabase.CreateAsset(clip, path);
        }

        clip.frameRate = 60f;

        // One full turn around the vertical axis at a steady speed
        var binding = EditorCurveBinding.FloatCurve("", typeof(Transform), "localEulerAnglesRaw.y");
        AnimationUtility.SetEditorCurve(clip, binding, AnimationCurve.Linear(0f, 0f, SecondsPerTurn, 360f));

        // Start over again when it ends
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        EditorUtility.SetDirty(clip);
        return clip;
    }

    static AnimatorController BuildAnimatorController(AnimationClip clip)
    {
        string path = $"{AnimationFolder}/BeaconSpin.controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (controller == null)
            controller = AnimatorController.CreateAnimatorControllerAtPath(path);

        var stateMachine = controller.layers[0].stateMachine;

        AnimatorState spin = null;
        foreach (var child in stateMachine.states)
            if (child.state.name == "Spin") spin = child.state;
        if (spin == null) spin = stateMachine.AddState("Spin");

        spin.motion = clip;
        stateMachine.defaultState = spin;

        EditorUtility.SetDirty(controller);
        return controller;
    }

    // ---------------------------------------------------------------- helpers

    static Material MakeMaterial(string name, Color color, bool seeThrough)
    {
        string path = $"{AnimationFolder}/Materials/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);

        if (material == null)
        {
            // Sprites/Default is see-through and unlit, and works in every render pipeline.
            // The URP Unlit shader suits the solid lamp.
            Shader shader = seeThrough
                ? Shader.Find("Sprites/Default")
                : Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");

            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }

        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        EditorUtility.SetDirty(material);
        return material;
    }

    static void CollectTowers(Transform t, List<Transform> found)
    {
        if (t.name.StartsWith("LightTower_"))
        {
            found.Add(t);
            return;   // don't look inside a tower for more towers
        }

        foreach (Transform child in t) CollectTowers(child, found);
    }

    static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder($"{parent}/{name}"))
            AssetDatabase.CreateFolder(parent, name);
    }
}
