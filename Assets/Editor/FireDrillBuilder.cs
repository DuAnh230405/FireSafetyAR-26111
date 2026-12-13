// Đặt file này trong thư mục Assets/Editor (tạo thư mục nếu chưa có).
// Menu: Tools > Fire Drill > 1. Build prefabs  và  2. Set up scenario 1 in open scene
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class FireDrillBuilder
{
    const string PrefabDir  = "Assets/Prefabs";
    const string MatDir     = "Assets/Prefabs/Materials";
    const string ThirdParty = "Assets/ThirdParty";

    // ---------------------------------------------------------------- 1. Prefabs
    [MenuItem("Tools/Fire Drill/1. Build prefabs")]
    public static void BuildPrefabs()
    {
        EnsureFolder("Assets", "Prefabs");
        EnsureFolder(PrefabDir, "Materials");

        Texture2D soft = SoftTexture();
        Material fireMat  = ParticleMaterial("FireParticle",  true,  soft);
        Material smokeMat = ParticleMaterial("SmokeParticle", false, soft);

        SavePrefab(BuildFire(fireMat),             "Prefab_Fire");
        SavePrefab(BuildSmoke(smokeMat, 1f),       "Prefab_Smoke");
        SavePrefab(BuildSmoke(smokeMat, 0.55f),    "Prefab_SmokeSmall");
        // keyword in file name, target size (m), measure height?, height of the bottom (m), placeholder colour
        SavePrefab(BuildModel("exit",         "Prefab_ExitSign",     0.45f, false, 1.6f, new Color(0.1f, 0.7f, 0.3f)), "Prefab_ExitSign");
        SavePrefab(BuildModel("extinguisher", "Prefab_Extinguisher", 0.50f, true,  0f,   new Color(0.8f, 0.1f, 0.1f)), "Prefab_Extinguisher");

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[FireDrill] Done: 5 prefabs in " + PrefabDir);
    }

    static GameObject BuildModel(string keyword, string rootName, float target, bool byHeight, float bottomY, Color placeholder)
    {
        var root = new GameObject(rootName);
        GameObject src = FindModel(keyword);
        GameObject child;
        if (src != null)
        {
            child = PrefabUtility.InstantiatePrefab(src) as GameObject;
            if (child == null) child = UnityEngine.Object.Instantiate(src);
            child.name = src.name;
            Debug.Log($"[FireDrill] {rootName}: using model '{AssetDatabase.GetAssetPath(src)}'");
        }
        else
        {
            Debug.LogWarning($"[FireDrill] {rootName}: no model with '{keyword}' in its file name under {ThirdParty}. Using a coloured placeholder.");
            child = GameObject.CreatePrimitive(byHeight ? PrimitiveType.Cylinder : PrimitiveType.Cube);
            UnityEngine.Object.DestroyImmediate(child.GetComponent<Collider>());
            child.transform.localScale = byHeight ? new Vector3(0.3f, 0.5f, 0.3f) : new Vector3(1f, 0.45f, 0.08f);
            child.GetComponent<Renderer>().sharedMaterial = LitMaterial(rootName + "_Placeholder", placeholder);
        }
        child.transform.SetParent(root.transform, false);

        // Scale to real size, then stand it on y = bottomY, centred on the pivot
        Bounds b = GetBounds(child);
        float size = byHeight ? b.size.y : Mathf.Max(b.size.x, b.size.z);
        if (size > 0.0001f) child.transform.localScale *= target / size;
        b = GetBounds(child);
        child.transform.position += new Vector3(-b.center.x, bottomY - b.min.y, -b.center.z);
        return root;
    }

    static GameObject FindModel(string keyword)
    {
        if (!AssetDatabase.IsValidFolder(ThirdParty)) return null;
        foreach (string guid in AssetDatabase.FindAssets("t:GameObject", new[] { ThirdParty }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!Path.GetFileName(path).ToLowerInvariant().Contains(keyword)) continue;
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (go != null && go.GetComponentsInChildren<Renderer>(true).Length > 0) return go;
        }
        return null;
    }

    static GameObject BuildFire(Material mat)
    {
        var root = new GameObject("Prefab_Fire");
        ParticleSystem ps = AddEmitter(root, "Flames", mat);
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
        main.startSpeed    = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
        main.startSize     = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
        main.startColor    = new Color(1f, 0.75f, 0.3f);
        main.maxParticles  = 300;
        var em = ps.emission; em.rateOverTime = 60f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 12f; sh.radius = 0.3f;
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(new Color(1f, 0.9f, 0.4f), 0f), new GradientColorKey(new Color(1f, 0.45f, 0.1f), 0.5f), new GradientColorKey(new Color(0.6f, 0.1f, 0.05f), 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var sz = ps.sizeOverLifetime; sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));

        var lightGo = new GameObject("FireLight");
        lightGo.transform.SetParent(root.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 0.5f, 0f);
        var l = lightGo.AddComponent<Light>();
        l.type = LightType.Point; l.color = new Color(1f, 0.55f, 0.2f); l.range = 3f; l.intensity = 2f;
        return root;
    }

    static GameObject BuildSmoke(Material mat, float scale)
    {
        var root = new GameObject(scale < 1f ? "Prefab_SmokeSmall" : "Prefab_Smoke");
        ParticleSystem ps = AddEmitter(root, "Smoke", mat);
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(3f, 5f);
        main.startSpeed    = new ParticleSystem.MinMaxCurve(0.15f, 0.4f);
        main.startSize     = new ParticleSystem.MinMaxCurve(0.8f * scale, 1.5f * scale);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor    = new Color(0.22f, 0.22f, 0.22f, 0.85f);
        main.maxParticles  = 200;
        var em = ps.emission; em.rateOverTime = 30f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 25f; sh.radius = 0.8f * scale;
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(new Color(0.30f, 0.30f, 0.30f), 0f), new GradientColorKey(new Color(0.15f, 0.15f, 0.15f), 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.15f), new GradientAlphaKey(0.6f, 0.7f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var sz = ps.sizeOverLifetime; sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.6f));
        var rot = ps.rotationOverLifetime; rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
        return root;
    }

    static ParticleSystem AddEmitter(GameObject root, string name, Material mat)
    {
        var go = new GameObject(name);
        go.transform.SetParent(root.transform, false);
        go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f); // emit upwards
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
        return ps;
    }

    // ---------------------------------------------------------------- 2. Scene
    [MenuItem("Tools/Fire Drill/2. Set up scenario 1 in open scene")]
    public static void SetupScene()
    {
        var layout = UnityEngine.Object.FindFirstObjectByType<DrillLayout>(FindObjectsInactive.Include);
        if (layout == null) layout = new GameObject("DrillManager").AddComponent<DrillLayout>();

        // AR Raycast Manager on the XR Origin (found by type name, so this file compiles without AR references)
        Type rayType    = Type.GetType("UnityEngine.XR.ARFoundation.ARRaycastManager, Unity.XR.ARFoundation");
        Type originType = Type.GetType("Unity.XR.CoreUtils.XROrigin, Unity.XR.CoreUtils");
        Component ray = rayType != null ? UnityEngine.Object.FindFirstObjectByType(rayType) as Component : null;
        if (ray == null && rayType != null && originType != null)
        {
            var origin = UnityEngine.Object.FindFirstObjectByType(originType) as Component;
            if (origin != null) { ray = origin.gameObject.AddComponent(rayType); Debug.Log("[FireDrill] Added ARRaycastManager to " + origin.name); }
        }
        if (ray == null) Debug.LogError("[FireDrill] No XR Origin / ARRaycastManager found in this scene. Open the AR scene first.");
        if (Camera.main == null) Debug.LogError("[FireDrill] No camera tagged MainCamera found.");

        var so = new SerializedObject(layout);
        so.FindProperty("raycastManager").objectReferenceValue = ray;
        so.FindProperty("arCamera").objectReferenceValue = Camera.main;
        so.FindProperty("layoutScale").floatValue = 0.5f;

        var data = new (string n, string prefab, Vector2 off, float r)[]
        {
            ("Fire_F1",      "Prefab_Fire",         new Vector2(-2.0f, 3.0f), 1.0f),
            ("Smoke_S1",     "Prefab_Smoke",        new Vector2(-1.2f, 1.8f), 1.0f),
            ("Exit_A",       "Prefab_ExitSign",     new Vector2(-2.5f, 3.8f), 0.8f),
            ("Smoke_S2",     "Prefab_SmokeSmall",   new Vector2( 1.2f, 2.0f), 0.6f),
            ("Extinguisher", "Prefab_Extinguisher", new Vector2( 0.8f, 0.5f), 0.0f),
            ("Exit_B",       "Prefab_ExitSign",     new Vector2( 2.5f, 3.8f), 0.8f),
        };
        var items = so.FindProperty("items");
        items.arraySize = data.Length;
        for (int i = 0; i < data.Length; i++)
        {
            var e = items.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("name").stringValue = data[i].n;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/{data[i].prefab}.prefab");
            if (prefab == null) Debug.LogError($"[FireDrill] Missing {data[i].prefab}. Run '1. Build prefabs' first.");
            e.FindPropertyRelative("prefab").objectReferenceValue = prefab;
            e.FindPropertyRelative("offset").vector2Value = data[i].off;
            e.FindPropertyRelative("radius").floatValue = data[i].r;
        }
        so.ApplyModifiedProperties();

        // Turn off the template's own tap-to-place: the spawner and the trigger that calls it
        foreach (var mb in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (mb == null) continue;
            string tn = mb.GetType().Name;
            if ((tn == "ObjectSpawner" || tn == "ARInteractorSpawnTrigger") && mb.enabled)
            {
                mb.enabled = false;
                EditorUtility.SetDirty(mb);
                Debug.Log($"[FireDrill] Disabled the template {tn} on {mb.gameObject.name}");
            }
        }

        // Detect horizontal planes only (floor), not walls or the front of furniture
        Type planeType = Type.GetType("UnityEngine.XR.ARFoundation.ARPlaneManager, Unity.XR.ARFoundation");
        var planeMgr = planeType != null ? UnityEngine.Object.FindFirstObjectByType(planeType) as Component : null;
        if (planeMgr != null)
        {
            var pso = new SerializedObject(planeMgr);
            var mode = pso.FindProperty("m_DetectionMode");
            if (mode != null) { mode.intValue = 1; pso.ApplyModifiedProperties(); Debug.Log("[FireDrill] AR Plane Manager set to Horizontal planes only"); }
        }

        EditorSceneManager.MarkSceneDirty(layout.gameObject.scene);
        Selection.activeGameObject = layout.gameObject;
        Debug.Log("[FireDrill] Scenario 1 is set up on " + layout.name + ". Save the scene with Ctrl+S / Cmd+S.");
    }

    // ---------------------------------------------------------------- helpers
    static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder($"{parent}/{name}")) AssetDatabase.CreateFolder(parent, name);
    }

    static Bounds GetBounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        Bounds b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static void SavePrefab(GameObject root, string name)
    {
        PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabDir}/{name}.prefab");
        UnityEngine.Object.DestroyImmediate(root);
    }

    static Texture2D SoftTexture()
    {
        string path = MatDir + "/SoftParticle.png";
        var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (existing != null) return existing;
        var t = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f)) / 32f;
                float a = Mathf.Clamp01(1f - d);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        File.WriteAllBytes(path, t.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = false;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material ParticleMaterial(string name, bool additive, Texture2D tex)
    {
        string path = $"{MatDir}/{name}.mat";
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
        else mat.shader = shader;
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
        mat.SetFloat("_Surface", 1f);                 // transparent
        mat.SetFloat("_Blend", additive ? 2f : 0f);   // additive for fire, alpha for smoke
        mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
        mat.SetFloat("_ZWrite", 0f);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Material LitMaterial(string name, Color c)
    {
        string path = $"{MatDir}/{name}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.color = c;
        EditorUtility.SetDirty(mat);
        return mat;
    }
}
