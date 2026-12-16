using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Builds the three cockpit models from simple shapes and saves them as prefabs
/// (cardboard brown box, blue plastic bin, gray metal garbage can):
///   Cockpit 1 = Paper Box, Cockpit 2 = Plastic Bin, Cockpit 3 = Garbage Can.
/// Menu: Tools > Demolition Derby > Create Cockpit Prefabs
///
/// Each prefab's origin is the bottom center of the cockpit and the slot window faces +Z (the front).
/// If Cockpit1/2/3 part assets already exist in Assets/Garage/Parts and have no model yet,
/// the prefabs are assigned to them automatically.
/// Running the menu item again rebuilds the prefabs in place, so references keep working.
/// </summary>
public static class CockpitBuilder
{
    const string ModelsFolder = "Assets/Garage/Models";
    const string PartsFolder = "Assets/Garage/Parts";

    // Where the cockpit sits on the car when it is first assigned. Tune these on the part assets afterwards.
    static readonly Vector3 DefaultOffset = new Vector3(0f, 1.0f, 0f);

    [MenuItem("Tools/Demolition Derby/Create Cockpit Prefabs")]
    static void CreateAll()
    {
        EnsureFolder("Assets/Garage", "Models");
        EnsureFolder(ModelsFolder, "Materials");
        EnsureFolder(ModelsFolder, "Meshes");

        // Paper box: cardboard brown
        var boxMain = MakeMaterial("CockpitCardboard", new Color(0.72f, 0.52f, 0.30f), 0.0f, 0.15f);
        var boxTrim = MakeMaterial("CockpitCardboardDark", new Color(0.58f, 0.40f, 0.22f), 0.0f, 0.15f);
        // Plastic bin: blue
        var binMain = MakeMaterial("CockpitBlueBin", new Color(0.20f, 0.45f, 0.85f), 0.0f, 0.55f);
        var binTrim = MakeMaterial("CockpitBlueBinDark", new Color(0.12f, 0.30f, 0.62f), 0.0f, 0.55f);
        // Garbage can: galvanized gray metal
        var canMain = MakeMaterial("CockpitGalvanized", new Color(0.62f, 0.65f, 0.68f), 0.6f, 0.5f);
        var canTrim = MakeMaterial("CockpitGalvanizedDark", new Color(0.40f, 0.43f, 0.46f), 0.6f, 0.45f);
        // Window slots on all three
        var window = MakeMaterial("CockpitWindow", new Color(0.04f, 0.04f, 0.05f), 0.0f, 0.1f);

        var box = BuildPaperBox(boxMain, boxTrim, window);
        var bin = BuildPlasticBin(binMain, binTrim, window);
        var can = BuildGarbageCan(canMain, canTrim, window);

        AssetDatabase.SaveAssets();
        AssignToParts(1, box);
        AssignToParts(2, bin);
        AssignToParts(3, can);
        AssetDatabase.SaveAssets();

        Selection.activeObject = can;
        Debug.Log("Cockpit prefabs saved to " + ModelsFolder);
    }

    // ---------------------------------------------------------------- Cockpit 1: paper box

    static GameObject BuildPaperBox(Material yellow, Material yellowDark, Material window)
    {
        var root = new GameObject("PaperBox");

        AddPrimitive(root.transform, PrimitiveType.Cube, "Box", new Vector3(0f, 0.4f, 0f),
                     Vector3.zero, new Vector3(0.9f, 0.8f, 0.9f), yellow);

        // Folded flaps on top, a little wider than the box
        AddPrimitive(root.transform, PrimitiveType.Cube, "Flaps", new Vector3(0f, 0.81f, 0f),
                     Vector3.zero, new Vector3(0.96f, 0.05f, 0.96f), yellowDark);

        // Slot window to see out of
        AddPrimitive(root.transform, PrimitiveType.Cube, "Window", new Vector3(0f, 0.55f, 0.45f),
                     Vector3.zero, new Vector3(0.5f, 0.12f, 0.05f), window);

        return SavePrefab(root, "CockpitPaperBox");
    }

    // ---------------------------------------------------------------- Cockpit 2: plastic bin

    static GameObject BuildPlasticBin(Material yellow, Material yellowDark, Material window)
    {
        // A square bin that is wider at the top than the bottom
        float bottomHalf = 0.38f, topHalf = 0.50f, height = 1.0f;
        float root2 = Mathf.Sqrt(2f); // a 4-sided shape's corner radius = half width x sqrt(2)

        var mesh = SaveMesh("BinBody",
            BuildFrustum(bottomHalf * root2, topHalf * root2, height, 4, false, 45f));

        var root = new GameObject("PlasticBin");
        AddMesh(root.transform, "Bin", mesh, Vector3.zero, yellow);

        // Lip around the top edge
        AddPrimitive(root.transform, PrimitiveType.Cube, "Lip", new Vector3(0f, height, 0f),
                     Vector3.zero, new Vector3(topHalf * 2f + 0.08f, 0.06f, topHalf * 2f + 0.08f), yellowDark);

        // Window sits on the sloped front face
        float t = 0.7f;
        float faceZ = Mathf.Lerp(bottomHalf, topHalf, t);
        float slope = Mathf.Atan((topHalf - bottomHalf) / height) * Mathf.Rad2Deg;
        AddPrimitive(root.transform, PrimitiveType.Cube, "Window", new Vector3(0f, height * t, faceZ),
                     new Vector3(slope, 0f, 0f), new Vector3(0.45f, 0.12f, 0.05f), window);

        return SavePrefab(root, "CockpitPlasticBin");
    }

    // ---------------------------------------------------------------- Cockpit 3: garbage can

    static GameObject BuildGarbageCan(Material yellow, Material yellowDark, Material window)
    {
        float bottomR = 0.38f, topR = 0.46f, height = 1.0f;

        var mesh = SaveMesh("GarbageCanBody", BuildFrustum(bottomR, topR, height, 28, true, 0f));

        var root = new GameObject("GarbageCan");
        AddMesh(root.transform, "Can", mesh, Vector3.zero, yellow);

        // Two ribs around the can
        foreach (float t in new[] { 0.3f, 0.65f })
        {
            float r = Mathf.Lerp(bottomR, topR, t) + 0.015f;
            AddPrimitive(root.transform, PrimitiveType.Cylinder, "Rib", new Vector3(0f, height * t, 0f),
                         Vector3.zero, new Vector3(r * 2f, 0.025f, r * 2f), yellowDark);
        }

        // Lid with a small knob
        AddPrimitive(root.transform, PrimitiveType.Cylinder, "Lid", new Vector3(0f, height + 0.03f, 0f),
                     Vector3.zero, new Vector3(topR * 2f + 0.1f, 0.03f, topR * 2f + 0.1f), yellowDark);
        AddPrimitive(root.transform, PrimitiveType.Sphere, "LidDome", new Vector3(0f, height + 0.06f, 0f),
                     Vector3.zero, new Vector3(0.7f, 0.2f, 0.7f), yellowDark);
        AddPrimitive(root.transform, PrimitiveType.Cylinder, "Knob", new Vector3(0f, height + 0.2f, 0f),
                     Vector3.zero, new Vector3(0.14f, 0.04f, 0.14f), yellowDark);

        // Side handle
        AddPrimitive(root.transform, PrimitiveType.Cube, "Handle", new Vector3(topR + 0.02f, 0.75f, 0f),
                     Vector3.zero, new Vector3(0.1f, 0.08f, 0.3f), yellowDark);

        // Window slot on the front
        float wt = 0.7f;
        float faceZ = Mathf.Lerp(bottomR, topR, wt);
        float slope = Mathf.Atan((topR - bottomR) / height) * Mathf.Rad2Deg;
        AddPrimitive(root.transform, PrimitiveType.Cube, "Window", new Vector3(0f, height * wt, faceZ),
                     new Vector3(slope, 0f, 0f), new Vector3(0.26f, 0.14f, 0.05f), window);

        return SavePrefab(root, "CockpitGarbageCan");
    }

    // ---------------------------------------------------------------- mesh

    /// <summary>
    /// A tapered tube (frustum) with the origin at the bottom center, closed top and bottom.
    /// smooth = true gives a round surface, false gives flat sides (use 4 segments for a square bin).
    /// </summary>
    static Mesh BuildFrustum(float bottomRadius, float topRadius, float height, int segments, bool smooth, float startAngleDeg)
    {
        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var triangles = new List<int>();

        float step = Mathf.PI * 2f / segments;
        float start = startAngleDeg * Mathf.Deg2Rad;
        float slopeY = bottomRadius - topRadius; // outward tilt of the side normals

        Vector3 Ring(int i, float radius, float y)
        {
            float a = start + step * i;
            return new Vector3(Mathf.Cos(a) * radius, y, Mathf.Sin(a) * radius);
        }

        Vector3 SideNormal(float angle)
        {
            return new Vector3(Mathf.Cos(angle) * height, slopeY, Mathf.Sin(angle) * height).normalized;
        }

        // Sides
        if (smooth)
        {
            for (int i = 0; i <= segments; i++)
            {
                float a = start + step * i;
                vertices.Add(Ring(i, bottomRadius, 0f));
                vertices.Add(Ring(i, topRadius, height));
                normals.Add(SideNormal(a));
                normals.Add(SideNormal(a));
            }
            for (int i = 0; i < segments; i++)
            {
                int b0 = i * 2, t0 = b0 + 1, b1 = b0 + 2, t1 = b0 + 3;
                triangles.AddRange(new[] { b0, t0, t1, b0, t1, b1 });
            }
        }
        else
        {
            for (int i = 0; i < segments; i++)
            {
                int first = vertices.Count;
                vertices.Add(Ring(i, bottomRadius, 0f));
                vertices.Add(Ring(i, topRadius, height));
                vertices.Add(Ring(i + 1, bottomRadius, 0f));
                vertices.Add(Ring(i + 1, topRadius, height));
                var n = SideNormal(start + step * (i + 0.5f));
                for (int k = 0; k < 4; k++) normals.Add(n);
                triangles.AddRange(new[] { first, first + 1, first + 3, first, first + 3, first + 2 });
            }
        }

        // Bottom and top caps
        AddCap(vertices, normals, triangles, segments, bottomRadius, 0f, start, step, false);
        AddCap(vertices, normals, triangles, segments, topRadius, height, start, step, true);

        var mesh = new Mesh();
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    static void AddCap(List<Vector3> vertices, List<Vector3> normals, List<int> triangles,
                       int segments, float radius, float y, float start, float step, bool top)
    {
        int center = vertices.Count;
        vertices.Add(new Vector3(0f, y, 0f));
        normals.Add(top ? Vector3.up : Vector3.down);

        for (int i = 0; i < segments; i++)
        {
            float a = start + step * i;
            vertices.Add(new Vector3(Mathf.Cos(a) * radius, y, Mathf.Sin(a) * radius));
            normals.Add(top ? Vector3.up : Vector3.down);
        }

        for (int i = 0; i < segments; i++)
        {
            int p0 = center + 1 + i;
            int p1 = center + 1 + (i + 1) % segments;
            if (top) triangles.AddRange(new[] { center, p1, p0 });
            else triangles.AddRange(new[] { center, p0, p1 });
        }
    }

    // Saves a mesh as an asset. If it already exists, the old one is updated in place.
    static Mesh SaveMesh(string name, Mesh built)
    {
        string path = $"{ModelsFolder}/Meshes/{name}.asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing == null)
        {
            built.name = name;
            AssetDatabase.CreateAsset(built, path);
            return built;
        }

        EditorUtility.CopySerialized(built, existing);
        Object.DestroyImmediate(built);
        EditorUtility.SetDirty(existing);
        return existing;
    }

    // ---------------------------------------------------------------- helpers

    static void AddPrimitive(Transform parent, PrimitiveType type, string name, Vector3 position,
                             Vector3 eulerAngles, Vector3 scale, Material material)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localRotation = Quaternion.Euler(eulerAngles);
        go.transform.localScale = scale;

        // Visual only: the car's physics box stays the same
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.GetComponent<Renderer>().sharedMaterial = material;
    }

    static void AddMesh(Transform parent, string name, Mesh mesh, Vector3 position, Material material)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = material;
    }

    static GameObject SavePrefab(GameObject root, string fileName)
    {
        string path = $"{ModelsFolder}/{fileName}.prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    // Puts the prefab on the cockpit part asset for that level, but only if it has no model yet
    static void AssignToParts(int level, GameObject prefab)
    {
        foreach (var guid in AssetDatabase.FindAssets("t:VehiclePartData", new[] { PartsFolder }))
        {
            var part = AssetDatabase.LoadAssetAtPath<VehiclePartData>(AssetDatabase.GUIDToAssetPath(guid));
            if (part == null || part.type != PartType.Cockpit || part.level != level) continue;
            if (part.modelPrefab != null) continue;

            part.modelPrefab = prefab;
            part.modelOffset = DefaultOffset;
            part.modelRotation = Vector3.zero;
            part.modelScale = Vector3.one;
            EditorUtility.SetDirty(part);
        }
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
