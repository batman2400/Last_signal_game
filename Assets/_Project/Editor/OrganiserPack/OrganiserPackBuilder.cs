#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// One-click builder for the organiser asset pack prefabs and the SpeedTrap pit variant.
/// Menu: Tools > Organiser Pack > Build All. Does not touch any scene.
/// </summary>
public static class OrganiserPackBuilder
{
    private const string Models = "Assets/_Project/Art/models";
    private const string PrefabDir = "Assets/_Project/Prefabs/OrganiserPack";
    private const string MatDir = "Assets/_Project/Materials/OrganiserPack";
    private static StringBuilder _log;

    [MenuItem("Tools/Organiser Pack/Build All")]
    public static void BuildAll()
    {
        _log = new StringBuilder();
        try
        {
            Directory.CreateDirectory(PrefabDir);
            Directory.CreateDirectory(MatDir);
            AssetDatabase.Refresh();

            ConfigureTextures();
            ConfigureModels();
            BuildCable();
            BuildRadio();
            BuildBridge();
            BuildCrate();
            BuildSpeedTrap();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Log("DONE");
        }
        catch (System.Exception e)
        {
            Log("ERROR: " + e);
        }

        File.WriteAllText("Temp/OrganiserPackBuild.log", _log.ToString());
        Debug.Log("[OrganiserPack]\n" + _log);
    }

    private static void Log(string s) { _log.AppendLine(s); }

    // ---------------------------------------------------------------- textures / models
    private static void ConfigureTextures()
    {
        string d = Models + "/power-cable/textures/";
        SetTex(d + "PowerCable_BaseColor.png", false, true, 1024);
        SetTex(d + "PowerCable_Normal.png", true, false, 1024);
        SetTex(d + "PowerCable_AO.png", false, false, 1024);
        SetTex(d + "PowerCable_MetallicSmooth.png", false, false, 1024);
    }

    private static void SetTex(string path, bool normal, bool srgb, int max)
    {
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) { Log("MISSING texture " + path); return; }
        ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        ti.sRGBTexture = srgb;
        ti.maxTextureSize = max;
        ti.mipmapEnabled = true;
        ti.alphaSource = TextureImporterAlphaSource.FromInput;
        ti.SaveAndReimport();
    }

    private static void ConfigureModels()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { Models + "/military-radio", Models + "/bridge", Models + "/power-cable" }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var mi = AssetImporter.GetAtPath(path) as ModelImporter;
            if (mi == null) continue;
            mi.isReadable = false;
            mi.importCameras = false;
            mi.importLights = false;
            mi.meshCompression = ModelImporterMeshCompression.Medium;
            mi.animationType = ModelImporterAnimationType.None;
            mi.SaveAndReimport();
        }
    }

    // ---------------------------------------------------------------- helpers
    private static Shader Lit => Shader.Find("Universal Render Pipeline/Lit");

    private static Material Flat(string name, Color c, float metallic, float smooth)
    {
        string path = MatDir + "/M_" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Lit); AssetDatabase.CreateAsset(m, path); }
        m.shader = Lit;
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Metallic", metallic);
        m.SetFloat("_Smoothness", smooth);
        EditorUtility.SetDirty(m);
        return m;
    }

    private static Texture2D Tex(string path) { return AssetDatabase.LoadAssetAtPath<Texture2D>(path); }

    private static Bounds RendererBounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        var b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        return b;
    }

    private static GameObject SavePrefab(GameObject go, string name)
    {
        string path = PrefabDir + "/" + name + ".prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        Log("PREFAB " + path);
        return prefab;
    }

    private static GameObject Inst(string modelPath)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        if (model == null) throw new System.Exception("Model not found: " + modelPath);
        var go = Object.Instantiate(model);
        go.name = Path.GetFileNameWithoutExtension(modelPath);
        go.transform.position = Vector3.zero;
        go.transform.rotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;
        return go;
    }

    private static void ApplyByName(GameObject root, Dictionary<string, Material> byName, Material fallback)
    {
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                string n = mats[i] != null ? mats[i].name : "";
                Material pick = fallback;
                foreach (var kv in byName)
                    if (n.ToLowerInvariant().Contains(kv.Key)) { pick = kv.Value; break; }
                mats[i] = pick;
            }
            r.sharedMaterials = mats;
        }
    }

    // ---------------------------------------------------------------- power cable
    private static void BuildCable()
    {
        string d = Models + "/power-cable/textures/";
        string matPath = MatDir + "/M_PowerCable.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null) { mat = new Material(Lit); AssetDatabase.CreateAsset(mat, matPath); }
        mat.shader = Lit;
        mat.SetTexture("_BaseMap", Tex(d + "PowerCable_BaseColor.png"));
        mat.SetColor("_BaseColor", Color.white);
        mat.SetTexture("_BumpMap", Tex(d + "PowerCable_Normal.png"));
        mat.SetFloat("_BumpScale", 1f);
        mat.SetTexture("_OcclusionMap", Tex(d + "PowerCable_AO.png"));
        mat.SetTexture("_MetallicGlossMap", Tex(d + "PowerCable_MetallicSmooth.png"));
        mat.SetFloat("_Smoothness", 1f);
        mat.SetFloat("_Metallic", 0f);
        mat.EnableKeyword("_NORMALMAP");
        mat.EnableKeyword("_OCCLUSIONMAP");
        mat.EnableKeyword("_METALLICSPECGLOSSMAP");
        EditorUtility.SetDirty(mat);

        var go = Inst(Models + "/power-cable/source/PowerCable_LOD.obj");
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            var arr = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < arr.Length; i++) arr[i] = mat;
            r.sharedMaterials = arr;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        var b = RendererBounds(go);
        Log("CABLE bounds size " + b.size + " centre " + b.center);
        var root = new GameObject("PF_PowerCable");
        go.name = "Model";
        go.transform.SetParent(root.transform, false);
        // sit on the ground: lift so the lowest point is y=0
        go.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);
        var bc = root.AddComponent<BoxCollider>();
        bc.center = new Vector3(0f, b.size.y * 0.5f, 0f);
        bc.size = b.size;
        SavePrefab(root, "PF_PowerCable");
    }

    // ---------------------------------------------------------------- military radio
    private static void BuildRadio()
    {
        string src = Models + "/military-radio/source/";
        var olive = Flat("RadioOlive", new Color(0.27f, 0.30f, 0.19f), 0.2f, 0.35f);
        var oliveDark = Flat("RadioOliveDark", new Color(0.20f, 0.23f, 0.14f), 0.3f, 0.3f);
        var metal = Flat("RadioMetal", new Color(0.35f, 0.36f, 0.35f), 0.8f, 0.45f);
        var black = Flat("RadioBlack", new Color(0.06f, 0.06f, 0.06f), 0.1f, 0.3f);
        var map = new Dictionary<string, Material>
        {
            { "corpus", oliveDark }, { "radio", olive }, { "ampfilter", olive },
            { "headphone", black }, { "telephone", black }, { "battery", black }
        };

        var root = new GameObject("PF_MilitaryRadio");
        var radio = Inst(src + "SM_Radio.fbx");
        radio.name = "Radio";
        ApplyByName(radio, map, olive);
        var rb0 = RendererBounds(radio);
        Log("RADIO raw bounds size " + rb0.size + " centre " + rb0.center + " min " + rb0.min);

        var parts = new List<GameObject> { radio };
        // Repairable component: battery pack kept as its own child so it can be "repaired"/swapped later.
        var battery = Inst(src + "SM_RadioBattery.fbx");
        battery.name = "Battery";
        ApplyByName(battery, map, black);
        Log("BATTERY raw bounds size " + RendererBounds(battery).size + " centre " + RendererBounds(battery).center);
        parts.Add(battery);

        foreach (var p in parts) p.transform.SetParent(root.transform, false);

        // Scale so the main set is desk-sized: longest horizontal side = 0.45 m.
        var rb = RendererBounds(radio);
        float longest = Mathf.Max(rb.size.x, rb.size.z);
        float scale = longest > 0.0001f ? 0.45f / longest : 1f;
        root.transform.localScale = Vector3.one * scale;
        var all = RendererBounds(root);
        Log("RADIO scale " + scale + " final size " + all.size + " min.y " + all.min.y);
        // Rest on y = 0, centred in xz.
        foreach (var p in parts) p.transform.position -= new Vector3(all.center.x, all.min.y, all.center.z);
        all = RendererBounds(root);

        var bc = root.AddComponent<BoxCollider>();
        bc.center = root.transform.InverseTransformPoint(all.center);
        bc.size = new Vector3(all.size.x / scale, all.size.y / scale, all.size.z / scale);
        SavePrefab(root, "PF_MilitaryRadio");
    }

    // ---------------------------------------------------------------- bridge
    private static void BuildBridge()
    {
        var wood = Flat("BridgeWood", new Color(0.36f, 0.25f, 0.15f), 0f, 0.15f);
        var metal = Flat("BridgeMetal", new Color(0.35f, 0.35f, 0.36f), 0.7f, 0.4f);
        var map = new Dictionary<string, Material> { { "bucket", metal }, { "bridge", wood } };

        var model = Inst(Models + "/bridge/source/Bridge.fbx");
        // Keep only the bridge mesh itself (the file is a small diorama with bucket, water and earth).
        var keep = new List<Transform>();
        foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
            if (t != model.transform) keep.Add(t);
        var names = new StringBuilder();
        foreach (var t in keep)
        {
            var r = t.GetComponent<Renderer>();
            if (r != null) names.Append(t.name + "(" + r.bounds.size.ToString("F2") + ") ");
        }
        Log("BRIDGE parts: " + names);
        foreach (var t in keep)
        {
            if (t == null) continue;
            string n = t.name.ToLowerInvariant();
            if (t.GetComponent<Renderer>() != null && n != "bridge")
                Object.DestroyImmediate(t.gameObject);
        }
        ApplyByName(model, map, wood);

        var pivot = new GameObject("Model");
        model.transform.SetParent(pivot.transform, false);
        var b = RendererBounds(pivot);
        Log("BRIDGE raw bounds size " + b.size + " centre " + b.center);

        // Make the long axis horizontal (Z) and the thinnest axis the deck thickness (Y).
        Vector3 s = b.size;
        if (s.y > Mathf.Max(s.x, s.z)) { pivot.transform.rotation = Quaternion.Euler(90f, 0f, 0f); b = RendererBounds(pivot); s = b.size; Log("BRIDGE rotated 90 about X"); }
        if (s.x > s.z) { pivot.transform.rotation = Quaternion.Euler(0f, 90f, 0f) * pivot.transform.rotation; b = RendererBounds(pivot); s = b.size; Log("BRIDGE rotated 90 about Y"); }

        float scale = 8f / Mathf.Max(0.0001f, s.z);
        pivot.transform.localScale = Vector3.one * scale;
        b = RendererBounds(pivot);
        Log("BRIDGE scale " + scale + " final size " + b.size + " min.y " + b.min.y);

        var root = new GameObject("PF_Bridge");
        pivot.transform.SetParent(root.transform, false);
        // Model origin sits below the deck: the walkable deck top is 0.74 m (pre-scale) above it. Put the deck top at y=0\r\n        // so the prefab origin is deck level (drop it in with the deck flush with the river banks).\r\n        pivot.transform.position -= new Vector3(b.center.x, 0.74f * scale, b.center.z);

        // Walkable: non-convex mesh colliders on the bridge mesh(es).
        foreach (var mf in pivot.GetComponentsInChildren<MeshFilter>(true))
        {
            var mc = mf.gameObject.AddComponent<MeshCollider>();
            mc.sharedMesh = mf.sharedMesh;
        }
        foreach (var smr in pivot.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            var mc = smr.gameObject.AddComponent<MeshCollider>();
            mc.sharedMesh = smr.sharedMesh;
        }
        SavePrefab(root, "PF_Bridge");
    }

    // ---------------------------------------------------------------- crate
    private static void BuildCrate()
    {
        string d = Models + "/wooden-crate-low-poly-pbr/textures/";
        string matPath = MatDir + "/M_WoodenCrate.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null) { mat = new Material(Lit); AssetDatabase.CreateAsset(mat, matPath); }
        mat.shader = Lit;
        mat.SetTexture("_BaseMap", Tex(d + "Crate_Albedo.png"));
        mat.SetTexture("_BumpMap", Tex(d + "Crate_Normal.png"));
        mat.SetTexture("_OcclusionMap", Tex(d + "Crate_AO.png"));
        mat.SetFloat("_Metallic", 0f);
        mat.SetFloat("_Smoothness", 0.2f);
        mat.EnableKeyword("_NORMALMAP");
        mat.EnableKeyword("_OCCLUSIONMAP");
        EditorUtility.SetDirty(mat);

        var go = Inst(Models + "/wooden-crate-low-poly-pbr/source/Crate_Extracted/Crate/Crate.fbx");
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            var arr = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < arr.Length; i++) arr[i] = mat;
            r.sharedMaterials = arr;
        }
        var b = RendererBounds(go);
        Log("CRATE raw bounds size " + b.size + " centre " + b.center);
        // Real-world crate ~0.6 m wide.
        float longest = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
        float scale = longest > 0.0001f ? 0.6f / longest : 1f;
        var root = new GameObject("PF_WoodenCrate");
        go.name = "Model";
        go.transform.SetParent(root.transform, false);
        go.transform.localScale = Vector3.one * scale;
        b = RendererBounds(go);
        go.transform.position -= new Vector3(b.center.x, b.min.y, b.center.z);
        b = RendererBounds(go);
        var bc = root.AddComponent<BoxCollider>();
        bc.center = b.center;
        bc.size = b.size;
        Log("CRATE scale " + scale + " final size " + b.size);
        SavePrefab(root, "PF_WoodenCrate");
    }

    // ---------------------------------------------------------------- speed trap variant
    private static void BuildSpeedTrap()
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Act1/TrapPit/PF_TrapPit1.prefab");
        if (src == null) { Log("MISSING PF_TrapPit1"); return; }
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
        inst.name = "PF_SpeedTrapPit";

        var old = inst.GetComponent<VietnameseTrap>();
        if (old != null) Undo.DestroyObjectImmediate(old);

        var st = inst.AddComponent<SpeedTrap>();
        var so = new SerializedObject(st);
        var leaf = inst.transform.Find("LeafCover");
        var stakes = inst.transform.Find("Spikes");
        if (leaf != null) so.FindProperty("leafCover").objectReferenceValue = leaf.gameObject;
        if (stakes != null) so.FindProperty("stakeTemplate").objectReferenceValue = stakes;
        so.ApplyModifiedPropertiesWithoutUndo();

        var col = inst.GetComponent<Collider>();
        if (col != null) col.isTrigger = true;

        string path = PrefabDir + "/PF_SpeedTrapPit.prefab";
        PrefabUtility.SaveAsPrefabAsset(inst, path);
        Object.DestroyImmediate(inst);
        Log("PREFAB (variant of PF_TrapPit1) " + path);
    }
}
#endif

