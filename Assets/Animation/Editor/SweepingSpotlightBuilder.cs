using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds one LED par-can stage spotlight on top of each light tower.
/// Menu: Tools > Demolition Derby > Lighting and Camera > Add Sweeping Spotlights To Light Towers
///
/// - The lamp is a black round can with a yoke bracket and a face of 19 small glowing LEDs (1 + 6 + 12).
/// - A thin, soft blue beam shines out of EACH LED, like the reference picture, and lands in a glowing pool on the ground.
/// - One real blue Spot Light lights the ground and the cars.
/// - Each lamp faces OUTSIDE the arena and sweeps left and right (Animation Clip + Animator Controller).
/// Everything is built from simple shapes, so the par_light.fbx file is no longer used.
/// Running it again replaces the old spotlights and the old beacons.
/// </summary>
public static class SweepingSpotlightBuilder
{
    const string AnimationFolder = "Assets/Animation";
    const string SpotlightName = "SweepingSpotlight";
    const string OldBeaconName = "RotatingBeacon";

    // ---- Change these, then run the menu item again ----

    // The lamp
    const float LampScale = 1f;                                     // 1 = a lamp about 1.7 m across. 2 = twice as big.
    const float LedRingInner = 0.30f;                               // ring of 6 LEDs, distance from the middle (metres at LampScale 1)
    const float LedRingOuter = 0.58f;                               // ring of 12 LEDs
    const float LedSize = 0.18f;                                    // width of each LED
    static readonly Color LedGlow = new Color(0.30f, 0.75f, 1f);    // the colour of the LED dots

    // The beams (one per LED)
    static readonly Color BeamColor = new Color(0.25f, 0.5f, 1f);   // blue
    const float BeamSpread = 4f;                                    // how much each single beam widens, in degrees (half angle)
    const float BeamFan = 9f;                                       // how far the outer beams lean away from the middle one, in degrees
    const float ShaftOpacity = 0.07f;                               // how solid each beam looks (0 = invisible). Raise it for stronger beams.
    const float PoolOpacity = 0.10f;                                // brightness of the glowing circle where each beam hits the ground
    const float MaxBeamLength = 60f;                                // beams that never reach the ground stop here, in metres
    const float GroundY = 0f;                                       // height of the ground

    // The real light
    const float SpotAngle = 75f;                                    // width of the light that falls on the ground, in degrees
    const float LightStrength = 0.6f;                               // brightness. Raise it if the light looks weak.

    // The sweep
    const float SweepHalfAngle = 50f;                               // swings this far left and this far right of straight out from its corner
    const float OutsideAimDistance = 35f;                           // how far outside the tower (on the ground) the beam is aimed, in metres
    const float SecondsPerSweep = 6f;                               // time for one full left-right-left swing

    // Layout of the lamp (metres at LampScale 1)
    const float CanRadius = 0.8f;
    const float CanLength = 1.0f;
    const float FaceZ = 0.58f;                                      // the LED face sits this far in front of the middle of the can
    const float YokeDrop = 1.05f;                                   // distance from the middle of the can down to the tower top

    [MenuItem("Tools/Demolition Derby/Lighting and Camera/Add Sweeping Spotlights To Light Towers")]
    static void AddSpotlights()
    {
        var scene = SceneManager.GetActiveScene();

        var towers = new List<Transform>();
        foreach (var root in scene.GetRootGameObjects())
            CollectTowers(root.transform, towers);

        if (towers.Count == 0)
        {
            EditorUtility.DisplayDialog("Add Spotlights",
                "No objects named LightTower_... were found in the open scene. Open the arena scene first.", "OK");
            return;
        }

        EnsureFolder("Assets", "Animation");
        EnsureFolder(AnimationFolder, "Materials");
        EnsureFolder(AnimationFolder, "Meshes");
        EnsureFolder(AnimationFolder, "Textures");

        var controller = BuildAnimatorController(BuildClip());

        var shaftTexture = MakeTexture("BeamSoft", false);
        var poolTexture = MakeTexture("BeamPool", true);
        var shaftMaterial = MakeMaterial("SpotlightBeam", "Sprites/Default",
            new Color(BeamColor.r, BeamColor.g, BeamColor.b, ShaftOpacity), shaftTexture);
        var poolMaterial = MakeMaterial("SpotlightPool", "Sprites/Default",
            new Color(BeamColor.r, BeamColor.g, BeamColor.b, PoolOpacity), poolTexture);

        var blackMaterial = MakeMaterial("SpotlightBlackMetal", "Universal Render Pipeline/Lit", new Color(0.05f, 0.05f, 0.06f, 1f), null);
        if (blackMaterial.HasProperty("_Metallic")) blackMaterial.SetFloat("_Metallic", 0.6f);
        if (blackMaterial.HasProperty("_Smoothness")) blackMaterial.SetFloat("_Smoothness", 0.5f);

        var faceMaterial = MakeMaterial("SpotlightFace", "Universal Render Pipeline/Lit", new Color(0.02f, 0.02f, 0.03f, 1f), null);
        if (faceMaterial.HasProperty("_Smoothness")) faceMaterial.SetFloat("_Smoothness", 0.85f);

        var ledMaterial = MakeMaterial("SpotlightLED", "Universal Render Pipeline/Lit", LedGlow, null);
        if (ledMaterial.HasProperty("_EmissionColor"))
        {
            ledMaterial.EnableKeyword("_EMISSION");
            ledMaterial.SetColor("_EmissionColor", LedGlow * 3f);
            ledMaterial.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }

        var leds = LedLayout();

        // The arena center is the middle of the four towers, down at ground level
        Vector3 center = Vector3.zero;
        foreach (var tower in towers) center += tower.position;
        center /= towers.Count;
        center.y = 0f;

        int index = 0;
        foreach (var tower in towers)
        {
            // Remove the old beacon and any spotlight from an earlier run
            DestroyChild(tower, OldBeaconName);
            DestroyChild(tower, SpotlightName);

            // The very top of the tower: the yoke stands on it
            Vector3 top = tower.position + Vector3.up * 10f;
            var renderers = tower.GetComponentsInChildren<Renderer>();
            if (renderers.Length > 0)
            {
                var bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
                top = new Vector3(bounds.center.x, bounds.max.y + YokeDrop * LampScale, bounds.center.z);
            }

            // Which way is outside? Straight away from the arena center, along the line through this tower.
            Vector3 flatOutward = new Vector3(top.x, 0f, top.z) - center;
            flatOutward.y = 0f;
            if (flatOutward.sqrMagnitude < 0.01f) flatOutward = Vector3.forward;

            // The lamp is aimed at a point on the ground outside the tower, and tilts down to reach it
            float height = Mathf.Max(1f, top.y - GroundY);
            float pitchDown = Mathf.Clamp(Mathf.Atan2(height, OutsideAimDistance) * Mathf.Rad2Deg, 8f, 70f);
            float aimDistance = Mathf.Sqrt(height * height + OutsideAimDistance * OutsideAimDistance);

            // Root: sits on the tower and faces outside. It never moves.
            var rootObject = new GameObject(SpotlightName);
            Undo.RegisterCreatedObjectUndo(rootObject, "Add sweeping spotlight");
            rootObject.transform.SetParent(tower, true);
            rootObject.transform.position = top;
            rootObject.transform.rotation = Quaternion.LookRotation(flatOutward.normalized, Vector3.up);

            // If the tower is scaled, cancel it out so the lamp is built in true metres
            Vector3 s = tower.lossyScale;
            rootObject.transform.localScale = new Vector3(
                1f / Mathf.Max(0.0001f, s.x), 1f / Mathf.Max(0.0001f, s.y), 1f / Mathf.Max(0.0001f, s.z));

            // Pivot: the Animator swings this left and right
            var pivot = new GameObject("SweepPivot");
            pivot.transform.SetParent(rootObject.transform, false);
            var animator = pivot.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;

            BuildYoke(pivot.transform, blackMaterial);

            // Head: the can. It tilts down toward the ground.
            var head = new GameObject("Head");
            head.transform.SetParent(pivot.transform, false);
            head.transform.localRotation = Quaternion.Euler(pitchDown, 0f, 0f);

            BuildCan(head.transform, leds, blackMaterial, faceMaterial, ledMaterial);

            // The real light, in front of the LED face
            var lightObject = new GameObject("BlueLight");
            lightObject.transform.SetParent(head.transform, false);
            lightObject.transform.localPosition = new Vector3(0f, 0f, (FaceZ + 0.05f) * LampScale);
            var spot = lightObject.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = BeamColor;
            spot.spotAngle = SpotAngle;
            spot.innerSpotAngle = SpotAngle * 0.5f;
            spot.range = aimDistance * 1.6f;
            // Light fades with the square of distance, so a far target needs a big number
            spot.intensity = Mathf.Max(200f, LightStrength * aimDistance * aimDistance);
            spot.shadows = LightShadows.None;

            BuildBeams(head.transform, tower.name + "_" + index, leds, shaftMaterial, poolMaterial);
            index++;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        Debug.Log($"Added LED par-can spotlights to {towers.Count} towers, facing outside the arena (arena center {center}). Save the scene.");
    }

    // ---------------------------------------------------------------- the lamp

    // 19 LEDs: one in the middle, a ring of 6, and a ring of 12
    static List<Vector2> LedLayout()
    {
        var list = new List<Vector2> { Vector2.zero };

        for (int i = 0; i < 6; i++)
        {
            float a = Mathf.PI * 2f * i / 6f;
            list.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * LedRingInner * LampScale);
        }

        for (int i = 0; i < 12; i++)
        {
            float a = Mathf.PI * 2f * (i + 0.5f) / 12f;
            list.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * LedRingOuter * LampScale);
        }

        return list;
    }

    // The U-shaped bracket the can swings in. It turns with the sweep, but does not tilt.
    static void BuildYoke(Transform pivot, Material metal)
    {
        var yoke = new GameObject("Yoke");
        yoke.transform.SetParent(pivot, false);
        float k = LampScale;

        Part(yoke.transform, "ArmLeft", PrimitiveType.Cube, new Vector3(-0.98f, -0.5f, 0f) * k, Vector3.zero, new Vector3(0.1f, 1.1f, 0.2f) * k, metal);
        Part(yoke.transform, "ArmRight", PrimitiveType.Cube, new Vector3(0.98f, -0.5f, 0f) * k, Vector3.zero, new Vector3(0.1f, 1.1f, 0.2f) * k, metal);
        Part(yoke.transform, "BaseBar", PrimitiveType.Cube, new Vector3(0f, -1.0f, 0f) * k, Vector3.zero, new Vector3(2.06f, 0.1f, 0.2f) * k, metal);
        Part(yoke.transform, "BasePlate", PrimitiveType.Cylinder, new Vector3(0f, -1.0f, 0f) * k, Vector3.zero, new Vector3(0.6f, 0.05f, 0.6f) * k, metal);
        Part(yoke.transform, "KnobLeft", PrimitiveType.Cylinder, new Vector3(-1.07f, 0f, 0f) * k, new Vector3(0f, 0f, 90f), new Vector3(0.26f, 0.04f, 0.26f) * k, metal);
        Part(yoke.transform, "KnobRight", PrimitiveType.Cylinder, new Vector3(1.07f, 0f, 0f) * k, new Vector3(0f, 0f, 90f), new Vector3(0.26f, 0.04f, 0.26f) * k, metal);
    }

    // The round can: +Z is the way the light shines
    static void BuildCan(Transform head, List<Vector2> leds, Material metal, Material face, Material led)
    {
        var can = new GameObject("Lamp");
        can.transform.SetParent(head, false);
        float k = LampScale;
        var along = new Vector3(90f, 0f, 0f);   // turns a cylinder so its length runs along Z

        // Body, rear cap and front ring
        Part(can.transform, "Body", PrimitiveType.Cylinder, Vector3.zero, along,
            new Vector3(CanRadius * 2f, CanLength * 0.5f, CanRadius * 2f) * k, metal);
        Part(can.transform, "RearCap", PrimitiveType.Cylinder, new Vector3(0f, 0f, -0.62f) * k, along, new Vector3(1.2f, 0.125f, 1.2f) * k, metal);
        Part(can.transform, "FrontRing", PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.5f) * k, along, new Vector3(1.7f, 0.07f, 1.7f) * k, metal);

        // Cooling ribs around the can
        const int ribs = 18;
        for (int i = 0; i < ribs; i++)
        {
            float a = Mathf.PI * 2f * i / ribs;
            Vector3 pos = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.82f + new Vector3(0f, 0f, -0.05f);
            Part(can.transform, "Rib" + i, PrimitiveType.Cube, pos * k, new Vector3(0f, 0f, a * Mathf.Rad2Deg),
                new Vector3(0.12f, 0.07f, 0.6f) * k, metal);
        }

        // Dark glass face with the LEDs on it
        Part(can.transform, "Face", PrimitiveType.Cylinder, new Vector3(0f, 0f, FaceZ) * k, along, new Vector3(1.5f, 0.01f, 1.5f) * k, face);

        foreach (var p in leds)
        {
            var dot = Part(can.transform, "LED", PrimitiveType.Cylinder, new Vector3(p.x, p.y, (FaceZ + 0.015f) * k), along,
                new Vector3(LedSize, 0.01f, LedSize) * k, led);
            dot.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    static GameObject Part(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 euler, Vector3 scale, Material material)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());   // looks only, no physics
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localRotation = Quaternion.Euler(euler);
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = material;
        return go;
    }

    // ---------------------------------------------------------------- the beams

    class MeshData
    {
        public readonly List<Vector3> Vertices = new List<Vector3>();
        public readonly List<Vector2> Uvs = new List<Vector2>();
        public readonly List<Color> Colors = new List<Color>();
        public readonly List<int> Triangles = new List<int>();

        // Corners go: start-left, start-right, end-right, end-left
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color ca, Color cb, Color cc, Color cd)
        {
            int start = Vertices.Count;
            Vertices.Add(a); Vertices.Add(b); Vertices.Add(c); Vertices.Add(d);
            Uvs.Add(new Vector2(0f, 0f)); Uvs.Add(new Vector2(1f, 0f)); Uvs.Add(new Vector2(1f, 1f)); Uvs.Add(new Vector2(0f, 1f));
            Colors.Add(ca); Colors.Add(cb); Colors.Add(cc); Colors.Add(cd);
            Triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
        }
    }

    // One thin soft beam from each LED. Each beam is three crossed strips, so it looks round from every side.
    // Where a beam reaches the ground there is a glowing oval.
    static void BuildBeams(Transform head, string meshName, List<Vector2> leds, Material shaftMaterial, Material poolMaterial)
    {
        var shafts = new MeshData();
        var pools = new MeshData();

        float tanFan = Mathf.Tan(BeamFan * Mathf.Deg2Rad);
        float startHalf = LedSize * LampScale * 0.5f;
        var nearColor = new Color(1f, 1f, 1f, 1f);      // bright next to the lamp
        var farColor = new Color(1f, 1f, 1f, 0.3f);     // fainter far away
        var white = Color.white;

        foreach (var led in leds)
        {
            // Beams lean outward the further the LED is from the middle
            float lean = LedRingOuter * LampScale;
            Vector3 localDirection = new Vector3(led.x / lean * tanFan, led.y / lean * tanFan, 1f).normalized;

            Vector3 origin = head.TransformPoint(new Vector3(led.x, led.y, (FaceZ + 0.03f) * LampScale));
            Vector3 direction = head.TransformDirection(localDirection).normalized;

            // Follow the beam down to the ground
            float length = MaxBeamLength;
            bool reachesGround = false;
            if (direction.y < -0.02f)
            {
                float t = (origin.y - GroundY) / -direction.y;
                if (t < MaxBeamLength) { length = t; reachesGround = true; }
            }

            Vector3 end = origin + direction * length;
            float endHalf = Mathf.Max(0.3f, Mathf.Tan(BeamSpread * Mathf.Deg2Rad) * length);

            Vector3 side1 = Vector3.Cross(direction, Vector3.up);
            if (side1.sqrMagnitude < 0.0001f) side1 = Vector3.right;
            side1.Normalize();
            Vector3 side2 = Vector3.Cross(direction, side1).normalized;

            for (int k = 0; k < 3; k++)
            {
                float a = k * Mathf.PI / 3f;
                Vector3 axis = Mathf.Cos(a) * side1 + Mathf.Sin(a) * side2;
                shafts.Quad(
                    head.InverseTransformPoint(origin - axis * startHalf),
                    head.InverseTransformPoint(origin + axis * startHalf),
                    head.InverseTransformPoint(end + axis * endHalf),
                    head.InverseTransformPoint(end - axis * endHalf),
                    nearColor, nearColor, farColor, farColor);
            }

            if (reachesGround)
            {
                // The oval is stretched along the beam, because the beam hits the ground at a slant
                Vector3 flat = new Vector3(direction.x, 0f, direction.z).normalized;
                Vector3 across = Vector3.Cross(Vector3.up, flat);
                float radius = Mathf.Max(1.2f, endHalf * 0.9f);
                float stretch = Mathf.Min(3f, 1f / Mathf.Max(0.3f, -direction.y));
                Vector3 c = end + Vector3.up * 0.03f;
                Vector3 r = across * radius;
                Vector3 f = flat * radius * stretch;

                pools.Quad(
                    head.InverseTransformPoint(c - r - f),
                    head.InverseTransformPoint(c + r - f),
                    head.InverseTransformPoint(c + r + f),
                    head.InverseTransformPoint(c - r + f),
                    white, white, white, white);
            }
        }

        AddMeshObject(head, "BeamShafts", SaveMesh(meshName + "_Shafts", shafts), shaftMaterial);
        AddMeshObject(head, "BeamPools", SaveMesh(meshName + "_Pools", pools), poolMaterial);
    }

    static void AddMeshObject(Transform parent, string name, Mesh mesh, Material material)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var meshRenderer = go.AddComponent<MeshRenderer>();
        meshRenderer.sharedMaterial = material;
        meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        meshRenderer.receiveShadows = false;
    }

    static Mesh SaveMesh(string name, MeshData data)
    {
        string path = $"{AnimationFolder}/Meshes/Spotlight_{Sanitize(name)}.asset";

        var built = new Mesh { name = "Spotlight_" + Sanitize(name) };
        built.SetVertices(data.Vertices);
        built.SetUVs(0, data.Uvs);
        built.SetColors(data.Colors);
        built.SetTriangles(data.Triangles, 0);
        built.RecalculateBounds();

        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(built, path);
            return built;
        }

        EditorUtility.CopySerialized(built, existing);
        Object.DestroyImmediate(built);
        EditorUtility.SetDirty(existing);
        return existing;
    }

    static string Sanitize(string name)
    {
        foreach (char bad in System.IO.Path.GetInvalidFileNameChars()) name = name.Replace(bad, '_');
        return name.Replace(' ', '_');
    }

    // ---------------------------------------------------------------- animation assets

    static AnimationClip BuildClip()
    {
        string path = $"{AnimationFolder}/SpotlightSweep.anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            clip = new AnimationClip { name = "SpotlightSweep" };
            AssetDatabase.CreateAsset(clip, path);
        }

        clip.frameRate = 60f;

        // Left, then right, then back to the left. Flat tangents make it slow down at each end and join smoothly when it loops.
        var curve = new AnimationCurve(
            new Keyframe(0f, -SweepHalfAngle, 0f, 0f),
            new Keyframe(SecondsPerSweep * 0.5f, SweepHalfAngle, 0f, 0f),
            new Keyframe(SecondsPerSweep, -SweepHalfAngle, 0f, 0f));

        var binding = EditorCurveBinding.FloatCurve("", typeof(Transform), "localEulerAnglesRaw.y");
        AnimationUtility.SetEditorCurve(clip, binding, curve);

        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        EditorUtility.SetDirty(clip);
        return clip;
    }

    static AnimatorController BuildAnimatorController(AnimationClip clip)
    {
        string path = $"{AnimationFolder}/SpotlightSweep.controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (controller == null)
            controller = AnimatorController.CreateAnimatorControllerAtPath(path);

        var stateMachine = controller.layers[0].stateMachine;

        AnimatorState sweep = null;
        foreach (var child in stateMachine.states)
            if (child.state.name == "Sweep") sweep = child.state;
        if (sweep == null) sweep = stateMachine.AddState("Sweep");

        sweep.motion = clip;
        stateMachine.defaultState = sweep;

        EditorUtility.SetDirty(controller);
        return controller;
    }

    // ---------------------------------------------------------------- textures and materials

    // A soft-edged texture. Beam: bright down the middle, fading to the sides. Pool: a soft round spot.
    static Texture2D MakeTexture(string name, bool round)
    {
        string path = $"{AnimationFolder}/Textures/{name}.asset";
        int width = 64;
        int height = round ? 64 : 4;

        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        bool isNew = texture == null || texture.width != width || texture.height != height;
        if (isNew)
        {
            if (texture != null) AssetDatabase.DeleteAsset(path);
            texture = new Texture2D(width, height, TextureFormat.RGBA32, true);
        }

        var pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float u = (x + 0.5f) / width * 2f - 1f;     // -1 to 1 across
                float alpha;
                if (round)
                {
                    float v = (y + 0.5f) / height * 2f - 1f;
                    float d = Mathf.Sqrt(u * u + v * v);
                    alpha = Smooth(Mathf.Clamp01((1f - d) / 0.55f));
                }
                else
                {
                    alpha = Smooth(Mathf.Clamp01((1f - Mathf.Abs(u)) / 0.6f));
                }
                pixels[y * width + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
            }
        }

        texture.SetPixels32(pixels);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        texture.Apply(true, false);

        if (isNew) AssetDatabase.CreateAsset(texture, path);
        else EditorUtility.SetDirty(texture);
        return texture;
    }

    static float Smooth(float t)
    {
        return t * t * (3f - 2f * t);
    }

    static Material MakeMaterial(string name, string shaderName, Color color, Texture texture)
    {
        string path = $"{AnimationFolder}/Materials/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);

        if (material == null)
        {
            var shader = Shader.Find(shaderName);
            if (shader == null) shader = Shader.Find("Sprites/Default");
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }

        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        if (texture != null)
        {
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
        }
        EditorUtility.SetDirty(material);
        return material;
    }

    // ---------------------------------------------------------------- helpers

    static void DestroyChild(Transform parent, string name)
    {
        var child = parent.Find(name);
        if (child != null) Undo.DestroyObjectImmediate(child.gameObject);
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
