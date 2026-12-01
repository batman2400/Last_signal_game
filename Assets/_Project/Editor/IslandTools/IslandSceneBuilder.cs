using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds the island terrain, vegetation, rocks and zone markers for
/// Assets/_Project/Scenes/IslandVerticalSlice.unity.
///
/// Everything this builder creates lives under a single root ("IslandGenerated")
/// plus the requested <c>*_N</c> marker objects which are parented into the
/// existing zone GameObjects. Re-running it deletes and rebuilds only its own
/// output; the greybox corridor, its colliders and its scripts are never touched.
/// </summary>
public static class IslandSceneBuilder
{
    // ---------------------------------------------------------------------
    // Paths
    // ---------------------------------------------------------------------
    const string ScenePath = "Assets/_Project/Scenes/IslandVerticalSlice.unity";
    const string GenFolder = "Assets/_Project/Island";
    const string MatFolder = "Assets/_Project/Island/Materials";
    const string TerrainPath = "Assets/_Project/Island/IslandTerrain.asset";
    const string TerrainMatPath = "Assets/_Project/Island/Materials/Island_TerrainLit.mat";
    const string ReportPath = "Assets/_Project/Island/REPORT.md";

    // ---------------------------------------------------------------------
    // World layout (world units). The greybox corridor runs along +Z.
    // ---------------------------------------------------------------------
    const float WorldSize = 420f;         // terrain square, metres
    const float WorldCenterX = 0f;
    const float WorldCenterZ = 45f;
    const int HeightRes = 513;
    const int AlphaRes = 512;
    const int DetailRes = 256;

    // Greybox footprint that must stay flat and clear of vegetation.
    const float PadMinX = -26f;
    const float PadMaxX = 26f;
    const float PadMinZ = -18f;
    const float PadMaxZ = 112f;

    const int TreeTarget = 8000;
    const int Seed = 20261201;

    const float SwampX = -70f;
    const float SwampZ = 20f;
    const float UniversityX = 0f;
    const float UniversityZ = 132f;
    const float OceanBoundaryZ = -158f;

    // ---------------------------------------------------------------------
    // Asset lists (all URP-safe, verified in STEP 0)
    // ---------------------------------------------------------------------
    static readonly string[] TerrainLayerPaths =
    {
        "Assets/TerrainDemoScene_URP/Terrain/Layers/Grass_A.terrainlayer",
        "Assets/TerrainDemoScene_URP/Terrain/Layers/Grass_Moss_A.terrainlayer",
        "Assets/TerrainDemoScene_URP/Terrain/Layers/Grass_Soil_A.terrainlayer",
        "Assets/TerrainDemoScene_URP/Terrain/Layers/Black_Sand_A.terrainlayer",
    };

    // Terrain trees (LODGroup + billboard last LOD, no Rigidbody).
    static readonly string[] TreePaths =
    {
        "Assets/TerrainDemoScene_URP/Prefabs/Trees/Conifer/Conifer.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Trees/Cypress/Cypress_Forest_Desktop.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Trees/Pines/Pine_A/Pine_A.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Trees/Pines/Pine_B/Pine_B.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Trees/Pines/Pine_C/Pine_C.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Trees/Pines/Pine_D/Pine_D.prefab",
    };

    static readonly float[] TreeWeights = { 0.20f, 0.12f, 0.22f, 0.20f, 0.14f, 0.12f };

    // Toby grass detail prototypes.
    static readonly string[] DetailGrassPaths =
    {
        "Assets/Toby Fredson/The Toby Foliage Engine/(TTFE)_Demo/Prefabs/Prefabs_Vegetation/Vegetation_Plants/VP_Grass/GrassMedium_A.prefab",
        "Assets/Toby Fredson/The Toby Foliage Engine/(TTFE)_Demo/Prefabs/Prefabs_Vegetation/Vegetation_Plants/VP_Grass/GrassMedium_B.prefab",
        "Assets/Toby Fredson/The Toby Foliage Engine/(TTFE)_Demo/Prefabs/Prefabs_Vegetation/Vegetation_Plants/VP_Grass/GrassMedium_D.prefab",
        "Assets/Toby Fredson/The Toby Foliage Engine/(TTFE)_Demo/Prefabs/Prefabs_Vegetation/Vegetation_Plants/VP_Grass/GrassShort_A.prefab",
        "Assets/Toby Fredson/The Toby Foliage Engine/(TTFE)_Demo/Prefabs/Prefabs_Vegetation/Vegetation_Plants/VP_Grass/GrassShort_B.prefab",
        "Assets/Toby Fredson/The Toby Foliage Engine/(TTFE)_Demo/Prefabs/Prefabs_Vegetation/Vegetation_Plants/VP_Grass/GrassShort_C.prefab",
        "Assets/Toby Fredson/The Toby Foliage Engine/(TTFE)_Demo/Prefabs/Prefabs_Vegetation/Vegetation_Plants/VP_Grass/GrassShort_D.prefab",
        "Assets/Toby Fredson/The Toby Foliage Engine/(TTFE)_Demo/Prefabs/Prefabs_Vegetation/Vegetation_Plants/VP_Grass/GrassBig_A.prefab",
        "Assets/Toby Fredson/The Toby Foliage Engine/(TTFE)_Demo/Prefabs/Prefabs_Vegetation/Vegetation_Plants/VP_Grass/GrassBig_B.prefab",
        "Assets/Toby Fredson/The Toby Foliage Engine/(TTFE)_Demo/Prefabs/Prefabs_Vegetation/Vegetation_Plants/VP_GrassSingle/Grass_Single_B.prefab",
        "Assets/Toby Fredson/The Toby Foliage Engine/(TTFE)_Demo/Prefabs/Prefabs_Vegetation/Vegetation_Plants/VP_GrassSingle/Grass_Single_C2.prefab",
        "Assets/Toby Fredson/The Toby Foliage Engine/(TTFE)_Demo/Prefabs/Prefabs_Vegetation/Vegetation_Plants/VP_GrassSingle/Grass_Single_E.prefab",
        "Assets/Toby Fredson/The Toby Foliage Engine/(TTFE)_Demo/Prefabs/Prefabs_Vegetation/Vegetation_Plants/VP_GrassSingle/Grass_Single_X.prefab",
    };

    // TerrainDemoScene_URP ferns (Toby has none) - terrain detail prototypes.
    static readonly string[] DetailFernPaths =
    {
        "Assets/TerrainDemoScene_URP/Prefabs/Details/Fern_A.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Details/Fern_B.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Details/Fern_C.prefab",
    };

    static readonly string[] ShrubPaths =
    {
        "Assets/Toby Fredson/The Toby Foliage Engine/(TTFE)_Demo/Prefabs/Prefabs_Vegetation/Vegetation_Trees/VTSpecies_Shrub/ShrubBush_B.prefab",
        "Assets/Toby Fredson/The Toby Foliage Engine/(TTFE)_Demo/Prefabs/Prefabs_Vegetation/Vegetation_Trees/VTSpecies_Shrub/ShrubBush_C.prefab",
        "Assets/Toby Fredson/The Toby Foliage Engine/(TTFE)_Demo/Prefabs/Prefabs_Vegetation/Vegetation_Trees/VTSpecies_Shrub/ShrubTree_C.prefab",
        "Assets/Toby Fredson/The Toby Foliage Engine/(TTFE)_Demo/Prefabs/Prefabs_Vegetation/Vegetation_Trees/VTSpecies_Shrub/ShrubTree(NR)_D.prefab",
    };

    static readonly string[] FlowerPaths =
    {
        "Assets/Toby Fredson/The Toby Foliage Engine/(TTFE)_Demo/Prefabs/Prefabs_Vegetation/Vegetation_Plants/VP_Flowers/FlowersWTTFE-A.prefab",
        "Assets/Toby Fredson/The Toby Foliage Engine/(TTFE)_Demo/Prefabs/Prefabs_Vegetation/Vegetation_Plants/VP_Flowers/FlowersWTTFE-B.prefab",
        "Assets/Toby Fredson/The Toby Foliage Engine/(TTFE)_Demo/Prefabs/Prefabs_Vegetation/Vegetation_Plants/VP_Flowers/FlowersWTTFE-C.prefab",
        "Assets/Toby Fredson/The Toby Foliage Engine/(TTFE)_Demo/Prefabs/Prefabs_Vegetation/Vegetation_Plants/VP_Flowers/FlowersWTTFE-D.prefab",
        "Assets/Toby Fredson/The Toby Foliage Engine/(TTFE)_Demo/Prefabs/Prefabs_Vegetation/Vegetation_Plants/VP_Flowers/FlowersWTTFE-E.prefab",
        "Assets/Toby Fredson/The Toby Foliage Engine/(TTFE)_Demo/Prefabs/Prefabs_Vegetation/Vegetation_Plants/VP_Flowers/FlowersWTTFE-F.prefab",
    };

    static readonly string[] RockPaths =
    {
        "Assets/TerrainDemoScene_URP/Prefabs/Rocks/Rock_A_01.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Rocks/Rock_A_02.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Rocks/Rock_B_01.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Rocks/Rock_B_02.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Rocks/Rock_C_01.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Rocks/Rock_C_02.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Rocks/Rock_D.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Rocks/Rock_Overgrown_A.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Rocks/Rock_Overgrown_B.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Rocks/Rock_Overgrown_C.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Rocks/Rock_Overgrown_D.prefab",
        "Assets/Toby Fredson/The Toby Foliage Engine/(TTFE)_Demo/Prefabs/Prefabs_Static/RocksTTFEL_A.prefab",
        "Assets/Toby Fredson/The Toby Foliage Engine/(TTFE)_Demo/Prefabs/Prefabs_Static/RocksTTFEL_B.prefab",
        "Assets/Toby Fredson/The Toby Foliage Engine/(TTFE)_Demo/Prefabs/Prefabs_Static/RocksTTFEL_C.prefab",
        "Assets/Toby Fredson/The Toby Foliage Engine/(TTFE)_Demo/Prefabs/Prefabs_Static/RocksTTFEL_D.prefab",
        "Assets/Toby Fredson/The Toby Foliage Engine/(TTFE)_Demo/Prefabs/Prefabs_Static/RocksTTFEL_E.prefab",
        "Assets/Toby Fredson/The Toby Foliage Engine/(TTFE)_Demo/Prefabs/Prefabs_Static/RocksTTFEL_F.prefab",
        "Assets/Toby Fredson/The Toby Foliage Engine/(TTFE)_Demo/Prefabs/Prefabs_Static/RocksTTFEL_G.prefab",
    };

    static readonly string[] CliffPaths =
    {
        "Assets/Toby Fredson/The Toby Foliage Engine/(TTFE)_Demo/Prefabs/Prefabs_Static/CliffRockTTFEL_A.prefab",
        "Assets/Toby Fredson/The Toby Foliage Engine/(TTFE)_Demo/Prefabs/Prefabs_Static/CliffRockTTFEL_B.prefab",
        "Assets/Toby Fredson/The Toby Foliage Engine/(TTFE)_Demo/Prefabs/Prefabs_Static/CliffRockTTFEL_A Grass.prefab",
        "Assets/Toby Fredson/The Toby Foliage Engine/(TTFE)_Demo/Prefabs/Prefabs_Static/CliffRockTTFEL_B Grass.prefab",
    };

    // ---------------------------------------------------------------------
    // Runtime state
    // ---------------------------------------------------------------------
    static Terrain terrain;
    static TerrainData data;
    static float[,] heights;
    static readonly System.Random rng = new System.Random(Seed);
    static readonly List<string> log = new List<string>();
    static readonly Dictionary<string, int> counts = new Dictionary<string, int>();

    // ---------------------------------------------------------------------
    // Menu entries
    // ---------------------------------------------------------------------
    [MenuItem("LastSignal/Build Island Terrain, Vegetation & Zone Markers")]
    public static void Build()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("[Island] Exit Play Mode before building.");
            return;
        }

        try
        {
            EditorUtility.DisplayProgressBar("Last Signal", "Opening island scene", 0.02f);
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.IsValid() || !scene.isLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EditorSceneManager.SetActiveScene(scene);

            PrepareAssets();

            EditorUtility.DisplayProgressBar("Last Signal", "Sculpting island", 0.15f);
            BuildTerrain();

            EditorUtility.DisplayProgressBar("Last Signal", "Painting terrain layers", 0.35f);
            PaintAlphamaps();

            EditorUtility.DisplayProgressBar("Last Signal", "Planting terrain trees", 0.5f);
            PlantTrees();

            EditorUtility.DisplayProgressBar("Last Signal", "Scattering details", 0.65f);
            PaintDetails();

            EditorUtility.DisplayProgressBar("Last Signal", "Scattering props", 0.78f);
            ScatterProps();

            EditorUtility.DisplayProgressBar("Last Signal", "Placing zone markers", 0.9f);
            PlaceZoneMarkers();

            EditorUtility.DisplayProgressBar("Last Signal", "Saving", 0.96f);
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            WriteReport();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[Island] Build complete.\n" + string.Join("\n", log.ToArray()));
        }
        catch (Exception e)
        {
            Debug.LogError("[Island] Build failed: " + e);
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }

    [MenuItem("LastSignal/Report Island Tree Counts")]
    public static void ReportOnly()
    {
        var td = AssetDatabase.LoadAssetAtPath<TerrainData>(TerrainPath);
        if (td == null)
        {
            Debug.LogError("[Island] No terrain at " + TerrainPath);
            return;
        }
        Debug.Log("[Island] treeInstances = " + td.treeInstances.Length +
                  ", treePrototypes = " + td.treePrototypes.Length +
                  ", detailPrototypes = " + td.detailPrototypes.Length);
    }

    // ---------------------------------------------------------------------
    // Asset preparation
    // ---------------------------------------------------------------------
    static void PrepareAssets()
    {
        EnsureFolder("Assets/_Project/Island");
        EnsureFolder("Assets/_Project/Island/Materials");
        DeleteGeneratedObjects();
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        string leaf = Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent))
            EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, leaf);
    }

    static void DeleteGeneratedObjects()
    {
        var existing = GameObject.Find("IslandGenerated");
        while (existing != null)
        {
            UnityEngine.Object.DestroyImmediate(existing);
            existing = GameObject.Find("IslandGenerated");
        }

        foreach (var name in MarkerNames)
        {
            var go = GameObject.Find(name);
            if (go != null)
                UnityEngine.Object.DestroyImmediate(go);
        }
        foreach (var name in new[] { "OceanBoundary", "UniversityAnchor" })
        {
            var go = GameObject.Find(name);
            if (go != null)
                UnityEngine.Object.DestroyImmediate(go);
        }
        foreach (var name in PlaceholderNames)
        {
            var go = GameObject.Find(name);
            if (go != null)
                UnityEngine.Object.DestroyImmediate(go);
        }
    }

    static T Load<T>(string path) where T : UnityEngine.Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null)
            Debug.LogWarning("[Island] Missing asset: " + path);
        return asset;
    }

    // ---------------------------------------------------------------------
    // Terrain
    // ---------------------------------------------------------------------
    static void BuildTerrain()
    {
        var world = GameObject.Find("World");
        if (world == null)
        {
            var worldGo = new GameObject("World");
            world = worldGo;
        }

        data = new TerrainData();
        data.heightmapResolution = HeightRes;
        data.size = new Vector3(WorldSize, 70f, WorldSize);
        data.alphamapResolution = AlphaRes;
        data.baseMapResolution = 1024;
        data.SetDetailResolution(DetailRes, 16);

        Sculpt();

        DeleteAsset(TerrainPath);
        AssetDatabase.CreateAsset(data, TerrainPath);

        var layers = new List<TerrainLayer>();
        foreach (var p in TerrainLayerPaths)
        {
            var layer = Load<TerrainLayer>(p);
            if (layer != null)
                layers.Add(layer);
        }
        data.terrainLayers = layers.ToArray();
        if (layers.Count != TerrainLayerPaths.Length)
            Debug.LogWarning("[Island] Only " + layers.Count + "/" + TerrainLayerPaths.Length + " terrain layers loaded.");

        var root = new GameObject("IslandGenerated");
        root.transform.SetParent(world.transform, false);

        var terrainGo = Terrain.CreateTerrainGameObject(data);
        terrainGo.name = "IslandTerrain";
        terrainGo.transform.SetParent(root.transform, false);
        terrainGo.transform.position = new Vector3(WorldCenterX - WorldSize * 0.5f, 0f, WorldCenterZ - WorldSize * 0.5f);

        terrain = terrainGo.GetComponent<Terrain>();
        terrain.heightmapPixelError = 5f;
        terrain.basemapDistance = 300f;
        terrain.drawInstanced = true;
        terrain.drawTreesAndFoliage = true;
        terrain.treeDistance = 400f;
        terrain.treeBillboardDistance = 120f;
        terrain.treeCrossFadeLength = 12f;
        terrain.treeMaximumFullLODCount = 250;
        terrain.detailObjectDistance = 90f;
        terrain.detailObjectDensity = 0.8f;

        GameObjectUtility.SetStaticEditorFlags(terrainGo,
            StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic |
            StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);

        var shader = Shader.Find("Universal Render Pipeline/Terrain/Lit");
        if (shader != null)
        {
            DeleteAsset(TerrainMatPath);
            var mat = new Material(shader) { name = "Island_TerrainLit" };
            AssetDatabase.CreateAsset(mat, TerrainMatPath);
            terrain.materialTemplate = mat;
        }
        else
        {
            Debug.LogWarning("[Island] URP Terrain/Lit shader not found - terrain will use the default material.");
        }

        log.Add(string.Format(CultureInfo.InvariantCulture,
            "Terrain: {0}x{0} m at ({1}, {2}), height {3} m, layers {4}, trees {5}, details {6}",
            WorldSize, WorldCenterX, WorldCenterZ, data.size.y, layers.Count,
            data.treePrototypes.Length, data.detailPrototypes.Length));
    }

    static void DeleteAsset(string path)
    {
        if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path) != null)
            AssetDatabase.DeleteAsset(path);
    }

    static void Sculpt()
    {
        int res = data.heightmapResolution;
        heights = new float[res, res];

        for (int y = 0; y < res; y++)
        {
            for (int x = 0; x < res; x++)
            {
                float wx = WorldCenterX - WorldSize * 0.5f + (x / (float)(res - 1)) * WorldSize;
                float wz = WorldCenterZ - WorldSize * 0.5f + (y / (float)(res - 1)) * WorldSize;
                heights[y, x] = HeightAt(wx, wz) / data.size.y;
            }
        }

        data.SetHeights(0, 0, heights);
    }

    static float HeightAt(float wx, float wz)
    {
        float d = Vector2.Distance(new Vector2(wx, wz), new Vector2(WorldCenterX, WorldCenterZ));

        float hills = (Mathf.PerlinNoise(wx * 0.011f + 11.3f, wz * 0.011f + 7.7f) - 0.5f) * 22f;
        hills += (Mathf.PerlinNoise(wx * 0.038f + 3.1f, wz * 0.038f + 9.4f) - 0.5f) * 5f;
        hills += (Mathf.PerlinNoise(wx * 0.09f + 21.7f, wz * 0.09f + 1.9f) - 0.5f) * 1.4f;

        float h = 2.2f + Mathf.Max(0f, hills);

        // East ridge so the island reads as a ridge line behind the corridor.
        float ridge = Mathf.Exp(-Mathf.Pow((wx - 120f) / 46f, 2f)) * 16f;
        h += ridge * Mathf.Clamp01((wz + 60f) / 160f);

        // South-west swamp basin: shallow, flat, above the water line.
        float swampD = Vector2.Distance(new Vector2(wx, wz), new Vector2(SwampX, SwampZ));
        float swamp = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(22f, 56f, swampD));
        h = Mathf.Lerp(h, Mathf.Min(h, 1.25f), swamp * 0.9f);

        // Keep the greybox corridor dead flat.
        float pad = RectMask(wx, wz, PadMinX, PadMaxX, PadMinZ, PadMaxZ, 26f);
        h = Mathf.Lerp(h, 0f, pad);

        // Flat pad reserved for the UniversityAnchor (no building yet).
        h = FlattenTo(h, wx, wz, UniversityX, UniversityZ, 24f, 0.02f);

        // Coast: everything past 150 m slides down to the beach shelf.
        float coast = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(148f, 196f, d));
        h = Mathf.Lerp(h, 0.03f, coast);

        return Mathf.Max(h, 0f);
    }

    static float RectMask(float x, float z, float minX, float maxX, float minZ, float maxZ, float fade)
    {
        float dx = Mathf.Max(Mathf.Max(minX - x, x - maxX), 0f);
        float dz = Mathf.Max(Mathf.Max(minZ - z, z - maxZ), 0f);
        float d = Mathf.Sqrt(dx * dx + dz * dz);
        return 1f - Mathf.SmoothStep(0f, fade, d);
    }

    static float FlattenTo(float height, float x, float z, float cx, float cz, float radius, float target)
    {
        float d = Vector2.Distance(new Vector2(x, z), new Vector2(cx, cz));
        if (d >= radius)
            return height;
        float influence = 1f - d / radius;
        return Mathf.Lerp(height, target, influence * influence);
    }

    /// <summary>Flat area kept clear for the UniversityAnchor pad.</summary>
    static bool InUniversityPad(float wx, float wz)
    {
        return Vector2.Distance(new Vector2(wx, wz), new Vector2(UniversityX, UniversityZ)) < 26f;
    }

    static float SampleHeight(float wx, float wz)
    {
        float u = Mathf.Clamp01((wx - (WorldCenterX - WorldSize * 0.5f)) / WorldSize);
        float v = Mathf.Clamp01((wz - (WorldCenterZ - WorldSize * 0.5f)) / WorldSize);
        int res = data.heightmapResolution;
        float fx = u * (res - 1);
        float fy = v * (res - 1);
        int x0 = Mathf.Clamp(Mathf.FloorToInt(fx), 0, res - 1);
        int y0 = Mathf.Clamp(Mathf.FloorToInt(fy), 0, res - 1);
        int x1 = Mathf.Clamp(x0 + 1, 0, res - 1);
        int y1 = Mathf.Clamp(y0 + 1, 0, res - 1);
        float tx = fx - x0;
        float ty = fy - y0;
        float a = Mathf.Lerp(heights[y0, x0], heights[y0, x1], tx);
        float b = Mathf.Lerp(heights[y1, x0], heights[y1, x1], tx);
        return Mathf.Lerp(a, b, ty) * data.size.y;
    }

    static float SlopeAt(float wx, float wz)
    {
        const float e = 1.5f;
        float hL = SampleHeight(wx - e, wz);
        float hR = SampleHeight(wx + e, wz);
        float hD = SampleHeight(wx, wz - e);
        float hU = SampleHeight(wx, wz + e);
        float dx = (hR - hL) / (2f * e);
        float dz = (hU - hD) / (2f * e);
        return 1f - 1f / Mathf.Sqrt(1f + dx * dx + dz * dz); // 0 flat .. ~1 vertical
    }

    // ---------------------------------------------------------------------
    // Alphamaps (4 URP terrain layers - the URP Terrain Lit limit)
    // ---------------------------------------------------------------------
    static void PaintAlphamaps()
    {
        int w = data.alphamapWidth;
        int h = data.alphamapHeight;
        var map = new float[h, w, 4];

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float wx = Mathf.Lerp(WorldCenterX - WorldSize * 0.5f, WorldCenterX + WorldSize * 0.5f, x / (float)(w - 1));
                float wz = Mathf.Lerp(WorldCenterZ - WorldSize * 0.5f, WorldCenterZ + WorldSize * 0.5f, y / (float)(h - 1));

                float slope = SlopeAt(wx, wz);
                float height = SampleHeight(wx, wz);
                float dist = Vector2.Distance(new Vector2(wx, wz), new Vector2(WorldCenterX, WorldCenterZ));
                float noise = Mathf.PerlinNoise(wx * 0.05f + 4.2f, wz * 0.05f + 8.8f);

                // 0 Grass_A, 1 Grass_Moss_A (swamp), 2 Grass_Soil_A (dirt paths/slopes), 3 Black_Sand_A (beach)
                map[y, x, 0] = 0f;
                map[y, x, 1] = 0f;
                map[y, x, 2] = 0f;
                map[y, x, 3] = 0f;

                bool beach = dist > 150f && height < 1.4f;
                if (beach)
                {
                    map[y, x, 3] = 1f;
                    continue;
                }

                // The corridor dirt path: a 5 m wide strip down the middle of the slice.
                float path = PathMask(wx, wz);
                // Bare soil on anything that is too steep to hold grass.
                float soil = Mathf.Clamp01((slope - 0.16f) / 0.2f);
                soil = Mathf.Max(soil, path);

                float swampD = Vector2.Distance(new Vector2(wx, wz), new Vector2(SwampX, SwampZ));
                float swamp = (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(26f, 58f, swampD))) *
                              Mathf.Clamp01((3.5f - height) / 2.5f);
                swamp = Mathf.Max(swamp, Mathf.Clamp01((noise - 0.55f) * 2.5f) * 0.55f * (1f - soil));

                float moss = Mathf.Clamp01(swamp);
                float grass = Mathf.Max(0f, 1f - soil - moss);

                map[y, x, 0] = grass;
                map[y, x, 1] = moss;
                map[y, x, 2] = soil;

                float sum = grass + moss + soil;
                if (sum > 0f)
                {
                    map[y, x, 0] /= sum;
                    map[y, x, 1] /= sum;
                    map[y, x, 2] /= sum;
                }
                else
                {
                    map[y, x, 0] = 1f;
                }
            }
        }

        data.SetAlphamaps(0, 0, map);
    }

    /// <summary>1 on the dirt path that runs down the greybox corridor, 0 elsewhere.</summary>
    static float PathMask(float wx, float wz)
    {
        float lateral = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.4f, 5.2f, Mathf.Abs(wx)));
        float along = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(PadMinZ - 2f, PadMinZ + 10f, wz)) *
                      (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(PadMaxZ - 8f, PadMaxZ + 2f, wz)));
        return lateral * along;
    }

    // ---------------------------------------------------------------------
    // Terrain trees
    // ---------------------------------------------------------------------
    static void PlantTrees()
    {
        var protos = new List<TreePrototype>();
        var prefabs = new List<GameObject>();
        foreach (var p in TreePaths)
        {
            var go = Load<GameObject>(p);
            if (go == null)
                continue;
            prefabs.Add(go);
            protos.Add(new TreePrototype { prefab = go, bendFactor = 0.15f });
        }

        if (protos.Count < 3)
        {
            Debug.LogError("[Island] Only " + protos.Count + " tree prototypes found - aborting tree planting.");
            log.Add("ABORT: only " + protos.Count + " tree prototypes");
            return;
        }

        data.treePrototypes = protos.ToArray();
        data.RefreshPrototypes();

        var instances = new List<TreeInstance>(TreeTarget);
        int attempts = 0;
        int maxAttempts = TreeTarget * 60;

        while (instances.Count < TreeTarget && attempts < maxAttempts)
        {
            attempts++;
            float wx = Mathf.Lerp(WorldCenterX - WorldSize * 0.5f + 8f, WorldCenterX + WorldSize * 0.5f - 8f, (float)rng.NextDouble());
            float wz = Mathf.Lerp(WorldCenterZ - WorldSize * 0.5f + 8f, WorldCenterZ + WorldSize * 0.5f - 8f, (float)rng.NextDouble());

            float dist = Vector2.Distance(new Vector2(wx, wz), new Vector2(WorldCenterX, WorldCenterZ));
            if (dist > 188f)
                continue;

            // Keep the greybox corridor and a 12 m verge clear.
            if (RectMask(wx, wz, PadMinX, PadMaxX, PadMinZ, PadMaxZ, 12f) > 0.05f)
                continue;

            if (InUniversityPad(wx, wz))
                continue;

            float height = SampleHeight(wx, wz);
            if (height < 0.8f)
                continue;
            if (SlopeAt(wx, wz) > 0.42f)
                continue;

            int proto = Mathf.Clamp(PickWeighted(TreeWeights), 0, prefabs.Count - 1);
            var inst = new TreeInstance
            {
                position = new Vector3(
                    (wx - (WorldCenterX - WorldSize * 0.5f)) / WorldSize,
                    0f,
                    (wz - (WorldCenterZ - WorldSize * 0.5f)) / WorldSize),
                widthScale = 0.8f + (float)rng.NextDouble() * 0.5f,
                heightScale = 0.8f + (float)rng.NextDouble() * 0.55f,
                rotation = (float)rng.NextDouble() * Mathf.PI * 2f,
                color = Color.Lerp(new Color(0.86f, 0.94f, 0.8f), new Color(1f, 1f, 0.92f), (float)rng.NextDouble()),
                lightmapColor = Color.white,
                prototypeIndex = proto,
            };
            instances.Add(inst);
        }

        data.treeInstances = instances.ToArray();
        counts["trees"] = instances.Count;
        log.Add(string.Format(CultureInfo.InvariantCulture,
            "Trees: {0} instances from {1} prototypes (limit 60000) - attempts {2}",
            instances.Count, protos.Count, attempts));
    }

    static int PickWeighted(float[] weights)
    {
        float total = 0f;
        for (int i = 0; i < weights.Length; i++)
            total += weights[i];
        float r = (float)rng.NextDouble() * total;
        for (int i = 0; i < weights.Length; i++)
        {
            r -= weights[i];
            if (r <= 0f)
                return i;
        }
        return weights.Length - 1;
    }

    // ---------------------------------------------------------------------
    // Terrain detail (grass + ferns)
    // ---------------------------------------------------------------------
    static void PaintDetails()
    {
        var protos = new List<DetailPrototype>();
        EnsureFolder("Assets/_Project/Island/Details");
        foreach (var p in DetailGrassPaths)
        {
            var go = GetDetailPrefab(p);
            if (go == null)
                continue;
            protos.Add(MakeDetail(go, 0.55f, 1.05f, 0.55f, 1.15f));
        }
        foreach (var p in DetailFernPaths)
        {
            var go = GetDetailPrefab(p);
            if (go == null)
                continue;
            protos.Add(MakeDetail(go, 0.8f, 1.2f, 0.8f, 1.25f));
        }

        // Unity terrains support at most 16 detail prototypes.
        if (protos.Count > 16)
            protos.RemoveRange(16, protos.Count - 16);

        data.detailPrototypes = protos.ToArray();
        data.RefreshPrototypes();

        int res = data.detailWidth;
        var layers = new int[protos.Count][,];
        for (int i = 0; i < protos.Count; i++)
            layers[i] = new int[res, res];

        for (int y = 0; y < res; y++)
        {
            for (int x = 0; x < res; x++)
            {
                float wx = Mathf.Lerp(WorldCenterX - WorldSize * 0.5f, WorldCenterX + WorldSize * 0.5f, x / (float)(res - 1));
                float wz = Mathf.Lerp(WorldCenterZ - WorldSize * 0.5f, WorldCenterZ + WorldSize * 0.5f, y / (float)(res - 1));

                if (RectMask(wx, wz, PadMinX - 4f, PadMaxX + 4f, PadMinZ - 4f, PadMaxZ + 4f, 10f) > 0.15f)
                    continue;

                if (InUniversityPad(wx, wz))
                    continue;

                float height = SampleHeight(wx, wz);
                if (height < 0.9f)
                    continue;
                if (SlopeAt(wx, wz) > 0.30f)
                    continue;

                float dist = Vector2.Distance(new Vector2(wx, wz), new Vector2(WorldCenterX, WorldCenterZ));
                if (dist > 172f)
                    continue;

                float noise = Mathf.PerlinNoise(wx * 0.06f + 2.3f, wz * 0.06f + 5.1f);
                float density = Mathf.Lerp(4f, 12f, noise);

                // Ferns only in the damp jungle band (13..15 in the prototype list).
                int mossLayer = 1 + Mathf.Abs((int)Mathf.Floor(noise * 11f)) % Mathf.Max(1, protos.Count - 3);
                int fineLayer = 4 + Mathf.Abs((int)Mathf.Floor(noise * 97f)) % 4;
                int layer = noise > 0.62f ? mossLayer : (noise > 0.3f ? fineLayer : 0);

                int fernCount = protos.Count - DetailFernPaths.Length;
                int fernBase = Mathf.Max(0, fernCount);
                bool jungle = wz > 30f && wz < 100f && Mathf.Abs(wx) < 60f;
                if (jungle && fernBase < protos.Count && rng.NextDouble() < 0.18)
                    layer = fernBase + rng.Next(0, protos.Count - fernBase);
                else
                    layer = Mathf.Clamp(layer, 0, Mathf.Max(0, fernBase - 1));

                layers[layer][y, x] = Mathf.RoundToInt(density);
            }
        }

        for (int i = 0; i < protos.Count; i++)
            data.SetDetailLayer(0, 0, i, layers[i]);

        counts["detailPrototypes"] = protos.Count;
        log.Add("Detail prototypes: " + protos.Count + " (" + DetailGrassPaths.Length + " Toby grass + " + DetailFernPaths.Length + " TerrainDemoScene ferns)");
    }

    /// <summary>
    /// Returns a prefab that can actually be used as a Terrain detail prototype.
    /// Toby grass/flower prefabs are LOD hierarchies whose root has no MeshFilter,
    /// so the terrain engine would render nothing. For those we bake a flat
    /// single-mesh prefab from the LOD0 mesh and keep it under _Project.
    /// </summary>
    static GameObject GetDetailPrefab(string sourcePath)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
        if (src == null)
        {
            Debug.LogWarning("[Island] Missing detail prefab: " + sourcePath);
            return null;
        }

        var rootFilter = src.GetComponent<MeshFilter>();
        if (rootFilter != null && rootFilter.sharedMesh != null)
            return src;

        Mesh mesh = null;
        Material material = null;

        var lodGroup = src.GetComponent<LODGroup>();
        if (lodGroup != null)
        {
            var lods = lodGroup.GetLODs();
            if (lods.Length > 0 && lods[0].renderers != null)
            {
                foreach (var r in lods[0].renderers)
                {
                    if (r == null)
                        continue;
                    var mf = r.GetComponent<MeshFilter>();
                    if (mf != null && mf.sharedMesh != null)
                    {
                        mesh = mf.sharedMesh;
                        var mr = r.GetComponent<MeshRenderer>();
                        if (mr != null)
                            material = mr.sharedMaterial;
                        break;
                    }
                }
            }
        }

        if (mesh == null)
        {
            foreach (var mf in src.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null)
                    continue;
                mesh = mf.sharedMesh;
                var mr = mf.GetComponent<MeshRenderer>();
                if (mr != null)
                    material = mr.sharedMaterial;
                break;
            }
        }

        if (mesh == null)
        {
            Debug.LogWarning("[Island] Could not find a mesh inside " + sourcePath);
            return null;
        }

        string name = Path.GetFileNameWithoutExtension(sourcePath);
        string outPath = "Assets/_Project/Island/Details/" + name + "_Detail.prefab";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(outPath);
        if (existing != null)
            return existing;

        var go = new GameObject(name + "_Detail");
        var filter = go.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, outPath);
        UnityEngine.Object.DestroyImmediate(go);
        return prefab;
    }

    static DetailPrototype MakeDetail(GameObject prefab, float minW, float maxW, float minH, float maxH)
    {
        return new DetailPrototype
        {
            prototype = prefab,
            usePrototypeMesh = true,
            renderMode = DetailRenderMode.Grass,
            useInstancing = true,
            minWidth = minW,
            maxWidth = maxW,
            minHeight = minH,
            maxHeight = maxH,
            noiseSpread = 0.4f,
            healthyColor = new Color(0.84f, 0.92f, 0.7f),
            dryColor = new Color(0.78f, 0.72f, 0.42f),
        };
    }

    // ---------------------------------------------------------------------
    // Scattered prefabs: shrubs, flowers, rocks, cliffs
    // ---------------------------------------------------------------------
    static void ScatterProps()
    {
        var root = GameObject.Find("IslandGenerated").transform;
        var veg = NewChild(root, "IslandVegetation");
        var shrubRoot = NewChild(veg.transform, "Shrubs");
        var flowerRoot = NewChild(veg.transform, "Flowers");
        var rockRoot = NewChild(veg.transform, "Rocks");
        var cliffRoot = NewChild(veg.transform, "Cliffs");

        int shrubs = Scatter(shrubRoot.transform, ShrubPaths, 260, 0.75f, 1.35f, 4f, 175f, 0.28f, true);
        int flowers = Scatter(flowerRoot.transform, FlowerPaths, 320, 0.6f, 1.1f, 4f, 160f, 0.22f, true);
        int rocks = Scatter(rockRoot.transform, RockPaths, 200, 0.6f, 1.8f, 4f, 190f, 0.9f, false);
        int cliffs = ScatterCliffs(cliffRoot.transform);

        counts["shrubs"] = shrubs;
        counts["flowers"] = flowers;
        counts["rocks"] = rocks;
        counts["cliffs"] = cliffs;

        log.Add("Scattered props: shrubs " + shrubs + ", flowers " + flowers +
                ", rocks " + rocks + ", cliff formations " + cliffs);
    }

    static Transform NewChild(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    static int Scatter(Transform parent, string[] paths, int count, float minScale, float maxScale,
                       float clearance, float maxDist, float slopeLimit, bool needsGrass)
    {
        var prefabs = new List<GameObject>();
        foreach (var p in paths)
        {
            var go = Load<GameObject>(p);
            if (go != null)
                prefabs.Add(go);
        }
        if (prefabs.Count == 0)
            return 0;

        int placed = 0;
        int attempts = 0;
        while (placed < count && attempts < count * 40)
        {
            attempts++;
            float wx = Mathf.Lerp(WorldCenterX - WorldSize * 0.5f + 6f, WorldCenterX + WorldSize * 0.5f - 6f, (float)rng.NextDouble());
            float wz = Mathf.Lerp(WorldCenterZ - WorldSize * 0.5f + 6f, WorldCenterZ + WorldSize * 0.5f - 6f, (float)rng.NextDouble());

            if (RectMask(wx, wz, PadMinX - clearance, PadMaxX + clearance, PadMinZ - clearance, PadMaxZ + clearance, 10f) > 0.1f)
                continue;

            if (InUniversityPad(wx, wz))
                continue;

            float height = SampleHeight(wx, wz);
            if (height < 0.5f)
                continue;

            float dist = Vector2.Distance(new Vector2(wx, wz), new Vector2(WorldCenterX, WorldCenterZ));
            if (dist > maxDist)
                continue;
            if (SlopeAt(wx, wz) > slopeLimit)
                continue;
            if (needsGrass && height > 26f)
                continue;

            var prefab = prefabs[rng.Next(prefabs.Count)];
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            if (inst == null)
                continue;

            float s = Mathf.Lerp(minScale, maxScale, (float)rng.NextDouble());
            inst.transform.position = new Vector3(wx, height, wz);
            inst.transform.rotation = Quaternion.Euler(
                RandomRange(-4f, 4f),
                (float)rng.NextDouble() * 360f,
                RandomRange(-4f, 4f));
            inst.transform.localScale = Vector3.one * s;
            inst.name = prefab.name + "_" + placed.ToString("000");
            placed++;
        }
        return placed;
    }

    static int ScatterCliffs(Transform parent)
    {
        var prefabs = new List<GameObject>();
        foreach (var p in CliffPaths)
        {
            var go = Load<GameObject>(p);
            if (go != null)
                prefabs.Add(go);
        }
        if (prefabs.Count == 0)
            return 0;

        int placed = 0;
        for (int i = 0; i < 36; i++)
        {
            float angle = (i / 36f) * Mathf.PI * 2f + RandomRange(-0.09f, 0.09f);
            float radius = RandomRange(148f, 186f);
            float wx = WorldCenterX + Mathf.Cos(angle) * radius;
            float wz = WorldCenterZ + Mathf.Sin(angle) * radius;

            float height = SampleHeight(wx, wz);
            var prefab = prefabs[rng.Next(prefabs.Count)];
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            if (inst == null)
                continue;

            float s = Mathf.Lerp(0.9f, 2.1f, (float)rng.NextDouble());
            inst.transform.position = new Vector3(wx, height - 1.5f, wz);
            inst.transform.rotation = Quaternion.Euler(0f, angle * Mathf.Rad2Deg + 90f + RandomRange(-25f, 25f), 0f);
            inst.transform.localScale = new Vector3(s, s * RandomRange(0.8f, 1.2f), s);
            inst.name = prefab.name + "_" + i.ToString("00");
            placed++;
        }
        return placed;
    }

    static float RandomRange(float min, float max)
    {
        return min + (float)rng.NextDouble() * (max - min);
    }

    // ---------------------------------------------------------------------
    // Zone markers + labelled placeholders
    // ---------------------------------------------------------------------
    static readonly string[] MarkerNames =
    {
        "GuardPost_1", "GuardPost_2", "GuardPost_3",
        "FoodBunker_1", "FoodBunker_2",
        "ArmyCamp", "CrashPlane_1", "CrashPlane_2", "WeaponCenter",
    };

    static readonly string[] PlaceholderNames =
    {
        "PLACEHOLDER_GuardPost_1", "PLACEHOLDER_GuardPost_2", "PLACEHOLDER_GuardPost_3",
        "PLACEHOLDER_FoodBunker_1", "PLACEHOLDER_FoodBunker_2",
        "PLACEHOLDER_ArmyCamp", "PLACEHOLDER_CrashPlane_1", "PLACEHOLDER_CrashPlane_2",
        "PLACEHOLDER_WeaponCenter",
    };

    sealed class MarkerSpec
    {
        public string name;
        public string parentZone;
        public Vector3 position;
        public Color color;
        public Vector3 size;
        public PrimitiveType shape;
    }

    static readonly MarkerSpec[] Markers =
    {
        new MarkerSpec { name = "CrashPlane_1",  parentZone = "Zone1_CrashSite",       position = new Vector3(-13f, 0f, 8f),   color = new Color(0.55f, 0.57f, 0.60f), size = new Vector3(9f, 2.2f, 3.2f),  shape = PrimitiveType.Cube },
        new MarkerSpec { name = "GuardPost_1",   parentZone = "Zone2_GuardPost",       position = new Vector3(14.5f, 0f, 15f), color = new Color(0.35f, 0.45f, 0.25f), size = new Vector3(2.4f, 2.8f, 2.4f), shape = PrimitiveType.Cube },
        new MarkerSpec { name = "GuardPost_2",   parentZone = "Zone3_JungleCamp",      position = new Vector3(17.5f, 0f, 63f), color = new Color(0.35f, 0.45f, 0.25f), size = new Vector3(2.4f, 2.8f, 2.4f), shape = PrimitiveType.Cube },
        new MarkerSpec { name = "GuardPost_3",   parentZone = "Zone4_UniversityComms", position = new Vector3(-19f, 0f, 92f),  color = new Color(0.35f, 0.45f, 0.25f), size = new Vector3(2.4f, 2.8f, 2.4f), shape = PrimitiveType.Cube },
        new MarkerSpec { name = "FoodBunker_1",  parentZone = "Zone2_GuardPost",       position = new Vector3(13f, 0f, 40f),   color = new Color(0.55f, 0.40f, 0.18f), size = new Vector3(3.6f, 1.8f, 3.6f), shape = PrimitiveType.Cube },
        new MarkerSpec { name = "FoodBunker_2",  parentZone = "Zone3_JungleCamp",      position = new Vector3(-11f, 0f, 76f),  color = new Color(0.55f, 0.40f, 0.18f), size = new Vector3(3.6f, 1.8f, 3.6f), shape = PrimitiveType.Cube },
        new MarkerSpec { name = "ArmyCamp",      parentZone = "Zone3_JungleCamp",      position = new Vector3(-15f, 0f, 57f),  color = new Color(0.30f, 0.42f, 0.22f), size = new Vector3(11f, 2.6f, 11f),   shape = PrimitiveType.Cube },
        new MarkerSpec { name = "WeaponCenter",  parentZone = "Zone4_UniversityComms", position = new Vector3(24f, 0f, 99f),   color = new Color(0.48f, 0.20f, 0.20f), size = new Vector3(9f, 3.2f, 9f),    shape = PrimitiveType.Cube },
        new MarkerSpec { name = "CrashPlane_2",  parentZone = null,                   position = new Vector3(74f, 0f, 158f),  color = new Color(0.55f, 0.57f, 0.60f), size = new Vector3(12f, 2.6f, 4f),   shape = PrimitiveType.Cube },
    };

    static void PlaceZoneMarkers()
    {
        var world = GameObject.Find("World").transform;
        var markerRoot = NewChild(world, "ZoneMarkers");
        int placed = 0;

        foreach (var spec in Markers)
        {
            Transform parent = markerRoot;
            if (!string.IsNullOrEmpty(spec.parentZone))
            {
                var zone = GameObject.Find(spec.parentZone);
                if (zone != null)
                    parent = zone.transform;
            }

            Vector3 pos = spec.position;
            pos.y = SampleHeight(pos.x, pos.z);

            var marker = new GameObject(spec.name);
            marker.transform.SetParent(parent, false);
            marker.transform.position = pos;

            var mat = GetPlaceholderMaterial(spec.name, spec.color);

            var placeholder = new GameObject("PLACEHOLDER_" + spec.name);
            placeholder.transform.SetParent(marker.transform, false);
            placeholder.transform.localPosition = new Vector3(0f, spec.size.y * 0.5f, 0f);

            var primitive = GameObject.CreatePrimitive(spec.shape);
            primitive.name = "PlaceholderMesh";
            primitive.transform.SetParent(placeholder.transform, false);
            primitive.transform.localScale = spec.size;
            var collider = primitive.GetComponent<Collider>();
            if (collider != null)
                UnityEngine.Object.DestroyImmediate(collider);
            var renderer = primitive.GetComponent<Renderer>();
            if (renderer != null)
                renderer.sharedMaterial = mat;

            var label = new GameObject("Label");
            label.transform.SetParent(marker.transform, false);
            label.transform.localPosition = new Vector3(0f, spec.size.y + 0.9f, 0f);
            var text = label.AddComponent<TextMesh>();
            text.text = spec.name;
            text.fontSize = 48;
            text.characterSize = 0.12f;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = new Color(1f, 0.95f, 0.75f);

            placed++;
        }

        PlaceSpecAnchors(markerRoot);

        log.Add("Zone markers placed: " + placed + " (" + string.Join(", ", MarkerNames) + ")");
    }

    /// <summary>
    /// Empty anchors only - no geometry, no colliders. They mark where the
    /// OceanBoundary volume and the Act 2 university building will be added later.
    /// </summary>
    static void PlaceSpecAnchors(Transform markerRoot)
    {
        var university = new GameObject("UniversityAnchor");
        university.transform.SetParent(markerRoot, false);
        university.transform.position = new Vector3(UniversityX, SampleHeight(UniversityX, UniversityZ), UniversityZ);

        var ocean = new GameObject("OceanBoundary");
        ocean.transform.SetParent(markerRoot, false);
        ocean.transform.position = new Vector3(WorldCenterX, SampleHeight(WorldCenterX, OceanBoundaryZ), OceanBoundaryZ);

        log.Add("Spec anchors (empty, no geometry/colliders): UniversityAnchor at (0, " +
                UniversityZ.ToString("0", CultureInfo.InvariantCulture) + "), OceanBoundary at (0, " +
                OceanBoundaryZ.ToString("0", CultureInfo.InvariantCulture) + ")");
    }

    static Material GetPlaceholderMaterial(string markerName, Color color)
    {
        string safe = markerName.Replace("_", "");
        string path = MatFolder + "/Placeholder_" + safe + ".mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null)
            return existing;

        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Universal Render Pipeline/Unlit");

        var mat = new Material(shader) { name = "Placeholder_" + safe };
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Smoothness", 0.15f);
        mat.SetFloat("_Metallic", 0.05f);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    // ---------------------------------------------------------------------
    // Report
    // ---------------------------------------------------------------------
    static void WriteReport()
    {
        var sb = new StringBuilder();
        sb.AppendLine("# Island terrain build report");
        sb.AppendLine();
        sb.AppendLine("Generated by `Assets/_Project/Editor/IslandSceneBuilder.cs`.");
        sb.AppendLine();
        sb.AppendLine("## Counts");
        sb.AppendLine();
        sb.AppendLine("| Item | Count |");
        sb.AppendLine("|---|---|");
        foreach (var kv in counts)
            sb.AppendLine("| " + kv.Key + " | " + kv.Value + " |");
        sb.AppendLine("| terrain tree instances | " + data.treeInstances.Length + " |");
        sb.AppendLine("| terrain tree prototypes | " + data.treePrototypes.Length + " |");
        sb.AppendLine("| terrain detail prototypes | " + data.detailPrototypes.Length + " |");
        sb.AppendLine("| terrain layers | " + data.terrainLayers.Length + " |");
        sb.AppendLine();
        sb.AppendLine("Tree budget: " + data.treeInstances.Length + " / 60000.");
        sb.AppendLine();
        sb.AppendLine("## Notes");
        sb.AppendLine();
        foreach (var l in log)
            sb.AppendLine("- " + l);

        File.WriteAllText(ReportPath, sb.ToString());
    }
}
