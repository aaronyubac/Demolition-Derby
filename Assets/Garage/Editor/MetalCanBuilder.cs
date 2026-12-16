using UnityEditor;
using UnityEngine;

/// <summary>
/// Builds the "Metal Can" body model from Unity primitives and saves it as a prefab.
/// Menu: Tools > Demolition Derby > Create Metal Can Prefab
///
/// The can lies on its side with its length along the car (+Z is the front).
/// The prefab's origin is the bottom center of the can.
/// </summary>
public static class MetalCanBuilder
{
    const string ModelsFolder = "Assets/Garage/Models";

    // Change these to resize the can, then run the menu item again
    const float Diameter = 1.4f;
    const float Length = 3.0f;

    [MenuItem("Tools/Demolition Derby/Create Metal Can Prefab")]
    static void Create()
    {
        EnsureFolder("Assets/Garage", "Models");
        EnsureFolder(ModelsFolder, "Materials");

        var metal = MakeMaterial("CanMetal", new Color(0.72f, 0.75f, 0.80f), 0.6f, 0.55f);
        var rim = MakeMaterial("CanRim", new Color(0.45f, 0.48f, 0.52f), 0.7f, 0.5f);
        var label = MakeMaterial("CanLabel", new Color(0.85f, 0.20f, 0.15f), 0.0f, 0.3f);

        float radius = Diameter / 2f;
        float halfLength = Length / 2f;

        var root = new GameObject("MetalCan");

        // A Unity cylinder is 2 units tall along its own Y axis, so scale Y = length / 2.
        // Rotating 90 degrees around X turns that axis to run along the car (Z).
        MakePart(root.transform, "Can", new Vector3(0f, radius, 0f),
                 new Vector3(Diameter, halfLength, Diameter), metal);

        MakePart(root.transform, "Label", new Vector3(0f, radius, 0f),
                 new Vector3(Diameter + 0.03f, 0.6f, Diameter + 0.03f), label);

                // Rims wrap the end of the can. They sit centered on the end, so they cover the can's
        // own end cap instead of sharing its plane (which caused the flickering wedges).
        MakePart(root.transform, "RimFront", new Vector3(0f, radius, halfLength),
                 new Vector3(Diameter + 0.1f, 0.03f, Diameter + 0.1f), rim);

        MakePart(root.transform, "RimBack", new Vector3(0f, radius, -halfLength),
                 new Vector3(Diameter + 0.1f, 0.03f, Diameter + 0.1f), rim);

        // A slightly smaller metal plate on top of each rim, standing proud of it
        MakePart(root.transform, "EndPlateFront", new Vector3(0f, radius, halfLength + 0.03f),
                 new Vector3(Diameter - 0.1f, 0.02f, Diameter - 0.1f), metal);

        MakePart(root.transform, "EndPlateBack", new Vector3(0f, radius, -(halfLength + 0.03f)),
                 new Vector3(Diameter - 0.1f, 0.02f, Diameter - 0.1f), metal);

        string path = ModelsFolder + "/MetalCan.prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);

        AssetDatabase.SaveAssets();
        Selection.activeObject = prefab;
        EditorGUIUtility.PingObject(prefab);
        Debug.Log("Metal can prefab saved to " + path);
    }

    static void MakePart(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        go.transform.localScale = scale;

        // Visual only: the car's physics box stays the same
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.GetComponent<Renderer>().sharedMaterial = material;
    }

    static Material MakeMaterial(string name, Color color, float metallic, float smoothness)
    {
        string path = $"{ModelsFolder}/Materials/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);

        if (material == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }

        material.SetColor("_BaseColor", color);
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(material);
        return material;
    }

    static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder($"{parent}/{name}"))
            AssetDatabase.CreateFolder(parent, name);
    }
}
