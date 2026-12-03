using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Procedural island terrain generator for Last Signal.
///
/// Menu: Tools > Island > Generate Terrain
///
/// Produces a single 2000 x 2000 m island (height range 0..200 m, sea level 15 m,
/// north = +Z) in a NEW scene, with zones, pads, paths, river/ford, lagoon, cliffs,
/// 8 terrain layers, terrain trees, detail grass/ferns, rocks, water and a
/// top-down 2048 x 2048 map PNG.
///
/// Everything is generated from <see cref="seed"/>, so Regenerate with the same seed
/// reproduces the exact same island. Re-running deletes and rebuilds only the objects
/// and assets this tool owns (root "IslandTerrainGenerated" + files under
/// Assets/_Project/Terrain and Assets/_Project/Textures).
///
/// This file lives in Assets/_Project/Editor/IslandTools/ on purpose: that folder has
/// its own editor assembly definition (LastSignal.IslandTools), which keeps this tool
/// compiling even when another package breaks the default Assembly-CSharp-Editor.
/// </summary>
public partial class IslandTerrainGenerator : EditorWindow
{
    // ------------------------------------------------------------------
    // Paths (only ever write under Assets/_Project/)
    // ------------------------------------------------------------------
    const string RootName = "IslandTerrainGenerated";
    const string SceneMarkerName = "IslandGeneratedSceneMarker";
    const string SceneFolder = "Assets/_Project/Scenes/";
    const string DefaultScenePath = SceneFolder + "IslandTerrain_Generated.unity";
    const string TerrainFolder = "Assets/_Project/Terrain";
    const string LayerFolder = "Assets/_Project/Terrain/Layers";
    const string MatFolder = "Assets/_Project/Terrain/Materials";
    const string DetailFolder = "Assets/_Project/Terrain/Details";
    const string DetailMatFolder = "Assets/_Project/Terrain/Materials/Details";
    const string MeshFolder = "Assets/_Project/Terrain/Meshes";
    const string TexFolder = "Assets/_Project/Textures";
    const string TerrainDataPath = TerrainFolder + "/IslandTerrainData.asset";
    const string WaterShaderName = "LastSignal/Island Water";
    const string LegacyWaterMatPath = MatFolder + "/IslandWater.mat";
    const string OceanWaterMatPath = MatFolder + "/IslandWater_Ocean.mat";
    const string RiverWaterMatPath = MatFolder + "/IslandWater_River.mat";
    const string LagoonWaterMatPath = MatFolder + "/IslandWater_Lagoon.mat";
    const string SwampWaterMatPath = MatFolder + "/IslandWater_Swamp.mat";
    const string ReservoirWaterMatPath = MatFolder + "/IslandWater_Reservoir.mat";
    const float ReservoirCenterX = 700f;
    const float ReservoirCenterZ = 1500f;
    const float ReservoirRimRadius = 58f;
    const float ReservoirFloorRadius = 30f;
    const float ReservoirOuterRadius = 72f;
    const string PackWaterNormalPath = "Assets/TerrainDemoScene_URP/Prefabs/Water/Textures/Water_Normal.png";
    const string WaterNormalPath = TexFolder + "/IslandWaterNormal.png";
    const string MapPath = TexFolder + "/IslandMap.png";
    const string ReportPath = TerrainFolder + "/GENERATION_REPORT.md";

    // ------------------------------------------------------------------
    // Scene / output
    // ------------------------------------------------------------------
    [SerializeField] string scenePath = DefaultScenePath;
    [SerializeField] bool openSceneWhenDone = true;
    [SerializeField] bool renderMapAfterGenerate = true;

    // ------------------------------------------------------------------
    // Core shape
    // ------------------------------------------------------------------
    [SerializeField] int seed = 20261201;
    [SerializeField] float terrainSize = 2000f;
    [SerializeField] float terrainHeight = 290f;
    [SerializeField] int heightmapRes = 1025;
    [SerializeField] int alphamapRes = 2048;
    [SerializeField] int detailRes = 1024;
    [SerializeField] float seaLevel = 15f;

    [SerializeField] float islandRadius = 940f;
    [SerializeField] float coastlineNoise = 70f;
    [SerializeField] float beachWidth = 110f;
    [SerializeField] float beachShelfHeight = 18.5f;
    [SerializeField] float seaDropWidth = 14f;

    [SerializeField] float broadHillAmplitude = 12f;
    [SerializeField] float hillAmplitude = 22f;
    [SerializeField] float ridgeAmplitude = 34f;
    [SerializeField] float mountainHeight = 320f;
    [SerializeField] float mountainSummitRadius = 12f;
    [SerializeField] float mountainFalloff = 380f;
    [SerializeField] float mountainRidgeStrength = 1f;
    [SerializeField] float mountainMaxSlope = 47f;
    [SerializeField] bool summitLakeEnabled = true;

    // ------------------------------------------------------------------
    // Water
    // ------------------------------------------------------------------
    [SerializeField] float riverWidth = 14f;
    [SerializeField] float riverDepth = 1.4f;
    [SerializeField] float fordWidth = 20f;
    [SerializeField] float fordDepth = 0.35f;
    [SerializeField, Range(0.2f, 0.55f)] float riverWadingDepth = 0.38f;
    [SerializeField, Range(1f, 1.6f)] float riverSurfaceWidthScale = 1.2f;
    [SerializeField, Range(0.02f, 0.2f)] float riverSurfaceOffset = 0.08f;
    [SerializeField, Range(3f, 10f)] float deepPoolDepth = 6f;
    [SerializeField, Range(1.5f, 6f)] float waterfallDrop = 3f;
    [SerializeField] float lagoonFloor = 7.5f;

    // ------------------------------------------------------------------
    // Paths
    // ------------------------------------------------------------------
    [SerializeField] float mainTrailWidth = 5f;
    [SerializeField] float universityRoadWidth = 6f;
    [SerializeField] float secondaryTrailWidth = 4.5f;
    [SerializeField] float trailMaxGrade = 30f;
    [SerializeField] float roadMaxGrade = 15f;

    // ------------------------------------------------------------------
    // Vegetation / props
    // ------------------------------------------------------------------
    public enum ForestThickness { Low, Medium, High }
    [SerializeField] ForestThickness forestThickness = ForestThickness.Medium;
    [SerializeField] int treeTarget = 45000;
    [SerializeField] int treeLimit = 45000;
    [SerializeField] float treeSlopeLimit = 35f;
    [SerializeField] float treeMinSpacing = 2.25f;
    [SerializeField] int saplingClusterCount = 4500;
    [SerializeField] int understoryTarget = 6000;
    // Ground cover. Densities are target detail instances per square metre before the
    // global quality and per-region multipliers are applied.
    [SerializeField] float grassTargetDensity = 6.0f;
    [SerializeField] float dryGrassTargetDensity = 0.6f;
    [SerializeField] float heatherTargetDensity = 0.9f;
    [SerializeField] float fernTargetDensity = 4.5f;
    [SerializeField] float bushTargetDensity = 1.0f;
    [SerializeField] int maxPlantsPerCell = 8;
    [SerializeField] float beachExclusionHeight = 2.5f;
    [SerializeField] float beachExclusionCoastDist = 120f;
    [SerializeField] float detailSlopeLimit = 40f;
    [SerializeField, Range(0.1f, 2f)] float detailQuality = 1f;
    [SerializeField] float detailViewDistance = 150f;
    [SerializeField] int visibleDetailBudget = 220000;
    [SerializeField] int maxDetailInstances = 4500000;
    [SerializeField] int maxTrianglesBudget = 4500000;
    [SerializeField] int rockCount = 260;
    [SerializeField] int cliffRockCount = 44;

    [SerializeField] float coniferWeight = 0.05f;
    [SerializeField] float cypressWeight = 0.09f;
    [SerializeField] float pineAWeight = 0.08f;
    [SerializeField] float pineBWeight = 0.08f;
    [SerializeField] float pineCWeight = 0.08f;
    [SerializeField] float pineDWeight = 0.08f;
    [SerializeField] float shrubTreeCWeight = 0.25f;
    [SerializeField] float shrubTreeNRDWeight = 0.29f;

    [SerializeField, Range(10f, 60f)] float sunElevation = 28f;
    [SerializeField] bool fogEnabled = true;
    [SerializeField] float fogDensity = 0.00045f;
    [SerializeField] float exposure;
    [SerializeField, Range(0f, 1f)] float autumnAmount;
    [SerializeField, Range(1f, 2.5f)] float padFalloffMultiplier = 1.6f;

    // Regional vegetation mix. Tree values are density multipliers; the detail values are
    // per-region multipliers applied to the grass instance targets above.
    [SerializeField] float jungleTreeDensity = 1f;
    [SerializeField] float valleyTreeDensity = 0.25f;
    [SerializeField] float mountainTreeDensity = 0.25f;
    [SerializeField] float beachTreeDensity = 0.35f;
    [SerializeField] float jungleGrassDensity = 1f;
    [SerializeField] float valleyGrassDensity = 1f;
    [SerializeField] float beachGrassDensity = 0f;
    [SerializeField] float swampFernDensity = 1f;
    [SerializeField] float valleyMeadowDetailDensity = 1f;
    [SerializeField] float jungleFloorDetailDensity = 1f;
    [SerializeField] float forestEdgeDetailDensity = 1f;
    [SerializeField] float grassHeightLimit = 138f;
    [SerializeField] int flowerClusters = 8000;

    // ------------------------------------------------------------------
    // Map / optional override
    // ------------------------------------------------------------------
    [SerializeField] int mapResolution = 2048;
    [SerializeField] string islandMaskPath = "";

    // ------------------------------------------------------------------
    // UI state
    // ------------------------------------------------------------------
    [SerializeField] bool showOutput = true;
    [SerializeField] bool showShape = true;
    [SerializeField] bool showWater = false;
    [SerializeField] bool showPaths = false;
    [SerializeField] bool showVegetation = true;
    [SerializeField] bool showMap = false;
    Vector2 scroll;

    // ------------------------------------------------------------------
    // Runtime state (not serialized)
    // ------------------------------------------------------------------
    int res;
    float cellSize;
    float[,] heights;
    float computedDetailDensity;
    double generationElapsedSeconds;
    System.Diagnostics.Stopwatch generationWatch;

    float[] pathDist;
    float[] pathTarget;
    float[] pathHalf;
    float[] riverDist;
    float[] riverBed;
    float[] riverWater;
    float[] riverHalf;

    List<Vector2> riverSurfacePoints;
    List<float> riverSurfaceWater;
    List<float> riverSurfaceWidth;
    int riverWaterfallIndex = -1;
    int riverDeepPoolIndex = -1;
    float reservoirWaterLevel;
    float reservoirFloorHeight;
    bool layerOverlapCollapsed;

    System.Random rng;
    Texture2D maskTex;
    bool maskLoaded;

    readonly List<string> log = new List<string>();
    readonly List<string> warnings = new List<string>();
    readonly Dictionary<string, int> counts = new Dictionary<string, int>();
    readonly long[] layerWeightedCells = new long[LayerDefs.Length];
    readonly long[] layerDominantCells = new long[LayerDefs.Length];
    readonly long[] layerLandDominantCells = new long[LayerDefs.Length];
    readonly double[] layerWeightSums = new double[LayerDefs.Length];
    readonly double[] layerLandWeightSums = new double[LayerDefs.Length];
    long layerCellTotal;
    long landCellTotal;
    long landCellsBeyondWetBand;
    long wetSandFarViolations;
    float boundaryMinRadius;
    bool acceptanceFailed;
    readonly List<PadSpec> pads = new List<PadSpec>();
    readonly List<PathSpec> paths = new List<PathSpec>();
    readonly List<RiverPoint> river = new List<RiverPoint>();
    readonly List<Vector2> riverWadingCenters = new List<Vector2>();
    readonly List<MacroPoint> macro = new List<MacroPoint>();

    Transform root;
    Terrain terrain;
    TerrainData terrainData;
    Scene targetScene;
    bool usedTobyAsset;

    // ------------------------------------------------------------------
    // Data types
    // ------------------------------------------------------------------
    sealed class MacroPoint
    {
        public float x, z, height, sigma, weight;
    }

    sealed class PadSpec
    {
        public string name;
        public float x, z, height;
        public float radius;      // circle radius (0 => rectangular pad)
        public float halfX, halfZ; // rectangle half extents
        public float blend;
        public int priority;      // higher priority wins where pads overlap
    }

    sealed class PathSpec
    {
        public string name;
        public float width;
        public float maxGrade;
        public Vector2[] points;
    }

    sealed class RiverPoint
    {
        public Vector2 p;
        public float width;
        public float depth;
    }

    sealed class WaterProfile
    {
        public string materialName;
        public string materialPath;
        public Color shallow;
        public Color deep;
        public float depthDistance;
        public float flowSpeed;
        public Vector2 flowDirection;
        public float rippleScale;
        public float normalStrength;
        public float waveHeight;
        public float foamAmount;
        public float shoreDistance;
        public float transparency;
        public float normalTiling;
        public float refraction;
        public float fallbackDepth;
        public float bankFoam;
        public float specularStrength;
        public float reflectionStrength;
        public float reflectionRoughness;
        public int renderQueue;
    }

    sealed class LayerDef
    {
        public string name;
        public string source;
        public Color fallback;
        public bool lightSoil;      // re-map the diffuse to a warm, light bare-soil tone
        public bool remapDiffuse;   // re-map the diffuse into remapMin..remapMax
        public Color remapMin;
        public Color remapMax;
    }

    static readonly LayerDef[] LayerDefs =
    {
        new LayerDef
        {
            name = "Sand",
            source = "Assets/TerrainDemoScene_URP/Terrain/Layers/Black_Sand_A.terrainlayer",
            fallback = new Color(0.94f, 0.92f, 0.86f),
            remapDiffuse = true,
            remapMin = new Color(0.90f, 0.88f, 0.80f),
            remapMax = new Color(1.00f, 0.99f, 0.94f),
        },
        new LayerDef
        {
            name = "WetSand",
            source = "Assets/TerrainDemoScene_URP/Terrain/Layers/Pebbles_B.terrainlayer",
            fallback = new Color(0.78f, 0.80f, 0.74f),
            remapDiffuse = true,
            remapMin = new Color(0.74f, 0.76f, 0.70f),
            remapMax = new Color(0.90f, 0.92f, 0.86f),
        },
        new LayerDef { name = "JungleFloor", source = "Assets/TerrainDemoScene_URP/Terrain/Layers/Grass_Moss_A.terrainlayer", fallback = new Color(0.27f, 0.38f, 0.19f) },
        new LayerDef { name = "Grass",       source = "Assets/TerrainDemoScene_URP/Terrain/Layers/Grass_A.terrainlayer",       fallback = new Color(0.38f, 0.50f, 0.24f) },
        new LayerDef
        {
            name = "Dirt",
            source = "Assets/TerrainDemoScene_URP/Terrain/Layers/Grass_Soil_A.terrainlayer",
            fallback = new Color(0.54f, 0.44f, 0.26f),
            lightSoil = true,
            remapMin = new Color(0.32f, 0.25f, 0.15f),
            remapMax = new Color(1.00f, 0.90f, 0.68f),
        },
        new LayerDef { name = "Rock",        source = "Assets/TerrainDemoScene_URP/Terrain/Layers/Cliff_Mossy_E.terrainlayer", fallback = new Color(0.45f, 0.45f, 0.43f) },
        new LayerDef { name = "Mud",         source = "Assets/TerrainDemoScene_URP/Terrain/Layers/Tidal_Pools_B.terrainlayer", fallback = new Color(0.30f, 0.26f, 0.18f) },
        new LayerDef { name = "Grass_B",     source = "Assets/TerrainDemoScene_URP/Terrain/Layers/Grass_B.terrainlayer",       fallback = new Color(0.34f, 0.46f, 0.24f) },
    };

    static readonly string[] TreePaths =
    {
        "Assets/TerrainDemoScene_URP/Prefabs/Trees/Conifer/Conifer.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Trees/Cypress/Cypress_Forest_Desktop.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Trees/Pines/Pine_A/Pine_A.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Trees/Pines/Pine_B/Pine_B.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Trees/Pines/Pine_C/Pine_C.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Trees/Pines/Pine_D/Pine_D.prefab",
        "Assets/Toby Fredson/The Toby Foliage Engine/(TTFE)_Demo/Prefabs/Prefabs_Vegetation/Vegetation_Trees/VTSpecies_Shrub/ShrubTree_C.prefab",
        "Assets/Toby Fredson/The Toby Foliage Engine/(TTFE)_Demo/Prefabs/Prefabs_Vegetation/Vegetation_Trees/VTSpecies_Shrub/ShrubTree(NR)_D.prefab",
    };

    static readonly string[] TreeLabels =
    {
        "Conifer", "Cypress", "PineA", "PineB", "PineC", "PineD", "ShrubTree_C", "ShrubTree_NR_D"
    };

    const string TobyGrassFolder =
        "Assets/Toby Fredson/The Toby Foliage Engine/(TTFE)_Demo/Prefabs/Prefabs_Vegetation/Vegetation_Plants/VP_Grass/";
    const string TobyFlowerFolder =
        "Assets/Toby Fredson/The Toby Foliage Engine/(TTFE)_Demo/Prefabs/Prefabs_Vegetation/Vegetation_Plants/VP_Flowers/";

    // Fixed 16-prototype ground-cover set (Unity's detail-prototype limit). It combines
    // short, medium and tall grasses, warm dry grasses, clustered heather, ferns and bushes
    // from the Terrain Demo pack so the island reads like the reference scene at ground level.
    static readonly string[] DetailPrototypePaths =
    {
        "Assets/TerrainDemoScene_URP/Prefabs/Details/Grass_A.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Details/Grass_B.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Details/Grass_C.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Details/Grass_D.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Details/GrassDry_A.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Details/GrassDry_B.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Details/GrassDry_C.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Details/Heather_A.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Details/Heather_B.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Details/Fern_A.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Details/Fern_B.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Details/Fern_C.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Details/Bush_A.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Details/Bush_B.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Details/Bush_Twig.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Details/Shrub.prefab",
    };

    static readonly string[] UnderstoryPaths =
    {
        "Assets/Toby Fredson/The Toby Foliage Engine/(TTFE)_Demo/Prefabs/Prefabs_Vegetation/Vegetation_Trees/VTSpecies_Shrub/ShrubBush_B.prefab",
        "Assets/Toby Fredson/The Toby Foliage Engine/(TTFE)_Demo/Prefabs/Prefabs_Vegetation/Vegetation_Trees/VTSpecies_Shrub/ShrubBush_C.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Details/Bush_A.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Details/Bush_B.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Details/Bush_Twig.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Details/BushDry_A.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Details/BushDry_B.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Details/Heather_A.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Details/Heather_B.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Details/Fern_A.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Details/Fern_B.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Details/Fern_C.prefab",
    };

    // Flowers are prefab instances because the terrain detail-prototype budget is full.
    static readonly string[] FlowerPaths =
    {
        TobyFlowerFolder + "FlowersWTTFE-A.prefab",
        TobyFlowerFolder + "FlowersWTTFE-B.prefab",
        TobyFlowerFolder + "FlowersWTTFE-C.prefab",
        TobyFlowerFolder + "FlowersWTTFE-D.prefab",
        TobyFlowerFolder + "FlowersWTTFE-E.prefab",
        TobyFlowerFolder + "FlowersWTTFE-F.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Details/Bush_Red.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Foliage/Red_Bush/Red_Bush.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Details/Heather_A.prefab",
        "Assets/TerrainDemoScene_URP/Prefabs/Details/Heather_B.prefab",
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
    };

    const string TobyControllerPath =
        "Assets/Toby Fredson/The Toby Foliage Engine/(TTFE)_Core/Resources/(TTFE) GLOBAL CONTROLLER/(TTFE) GLOBAL CONTROLLER.prefab";

    // ------------------------------------------------------------------
    // Menu + window
    // ------------------------------------------------------------------
    [MenuItem("Tools/Island/Generate Terrain", false, 1)]
    public static void OpenWindow()
    {
        var window = GetWindow<IslandTerrainGenerator>(false, "Island Terrain", true);
        window.minSize = new Vector2(430f, 600f);
        window.Show();
    }

    [MenuItem("Tools/Island/Re-apply Grass and Meadow", false, 2)]
    static void ReapplyGrassAndMeadowMenu()
    {
        var window = GetWindow<IslandTerrainGenerator>(false, "Island Terrain", true);
        window.ReapplyGrassAndMeadow();
    }

    [MenuItem("Tools/Island/Debug Grass", false, 3)]
    static void DebugGrassMenu()
    {
        Scene scene = SceneManager.GetActiveScene();
        Terrain targetTerrain = FindGeneratedTerrain(scene);
        if (targetTerrain == null || targetTerrain.terrainData == null)
        {
            Debug.LogError("[Island] Debug Grass requires the generated island scene to be active.");
            return;
        }

        TerrainData data = targetTerrain.terrainData;
        DetailPrototype[] prototypes = data.detailPrototypes;
        int width = data.detailWidth;
        int height = data.detailHeight;
        Debug.Log("[Island] GRASS DEBUG: terrain=" + targetTerrain.name + ", detailResolution=" + width + "x" + height +
                  ", prototypes=" + (prototypes != null ? prototypes.Length : 0) + ".");
        if (prototypes == null)
            return;

        for (int i = 0; i < prototypes.Length; i++)
        {
            DetailPrototype prototype = prototypes[i];
            GameObject prefab = prototype != null ? prototype.prototype : null;
            MeshFilter filter = prefab != null ? prefab.GetComponent<MeshFilter>() : null;
            if (filter == null && prefab != null)
                filter = prefab.GetComponentInChildren<MeshFilter>(true);
            Mesh mesh = filter != null ? filter.sharedMesh : null;
            MeshRenderer renderer = prefab != null ? prefab.GetComponent<MeshRenderer>() : null;
            if (renderer == null && filter != null)
                renderer = filter.GetComponent<MeshRenderer>();
            Material material = renderer != null ? renderer.sharedMaterial : null;
            int[,] cells = data.GetDetailLayer(0, 0, width, height, i);
            int nonZeroCells = 0;
            int meshTris = mesh != null ? mesh.triangles.Length / 3 : 0;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (cells[y, x] > 0)
                        nonZeroCells++;
                }
            }

            string prefabPath = prefab != null ? AssetDatabase.GetAssetPath(prefab) : "<missing>";
            string materialPath = material != null ? AssetDatabase.GetAssetPath(material) : "<missing>";
            string shaderName = material != null && material.shader != null ? material.shader.name : "<missing>";
            Debug.Log("[Island] GRASS prototype=" + i + ", prefab=" + prefabPath + ", vertices=" +
                      (mesh != null ? mesh.vertexCount.ToString() : "<no mesh>") + ", material=" + materialPath +
                      ", shader=" + shaderName + ", renderMode=" + prototype.renderMode +
                      ", usePrototypeMesh=" + prototype.usePrototypeMesh + ", useInstancing=" + prototype.useInstancing +
                      ", materialInstancing=" + (material != null && material.enableInstancing) +
                      ", nonZeroCells=" + nonZeroCells + ".");
            if (nonZeroCells == 0)
                Debug.LogError("[Island] GRASS EMPTY prototype=" + i + " (" + prefabPath + ").");
        }
    }

    static Terrain FindGeneratedTerrain(Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded)
            return null;

        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            GameObject rootObject = roots[i];
            if (rootObject == null || rootObject.name != RootName)
                continue;
            return rootObject.GetComponentInChildren<Terrain>(true);
        }
        return null;
    }

    static void ExportPackDependencies()
    {
        const string outputPath = "Assets/_Project/Docs/PackDependencies.txt";
        var roots = new List<string>();
        if (File.Exists(DefaultScenePath))
            roots.Add(DefaultScenePath);

        string[] ownedFolders =
        {
            TerrainFolder,
            TexFolder,
            "Assets/_Project/Settings",
            "Assets/_Project/Shaders",
            "Assets/_Project/Materials/Weather"
        };
        foreach (string folder in ownedFolders)
        {
            if (!AssetDatabase.IsValidFolder(folder))
                continue;

            foreach (string guid in AssetDatabase.FindAssets(string.Empty, new[] { folder }))
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guid);
                if (!string.IsNullOrEmpty(assetPath) && File.Exists(assetPath))
                    roots.Add(assetPath);
            }
        }

        roots.AddRange(TreePaths);
        roots.AddRange(DetailPrototypePaths);
        roots.AddRange(UnderstoryPaths);
        roots.AddRange(FlowerPaths);
        roots.AddRange(RockPaths);
        roots.AddRange(CliffPaths);
        roots.Add(PackWaterNormalPath);
        roots.Add(TobyControllerPath);
        foreach (LayerDef layer in LayerDefs)
            roots.Add(layer.source);

        var existingRoots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string root in roots)
        {
            string normalizedRoot = root.Replace('\\', '/');
            if (File.Exists(normalizedRoot))
                existingRoots.Add(normalizedRoot);
        }
        roots = new List<string>(existingRoots);
        if (roots.Count == 0)
        {
            Debug.LogError("[Island] Cannot export dependencies: no generated island scene or owned assets were found.");
            return;
        }

        var dependencies = new HashSet<string>();
        foreach (string root in roots)
        {
            foreach (string dependency in AssetDatabase.GetDependencies(root, true))
                dependencies.Add(dependency.Replace('\\', '/'));
        }

        var packPaths = new List<string>();
        long terrainDemoBytes = 0;
        long tobyBytes = 0;
        foreach (string dependency in dependencies)
        {
            if (dependency.StartsWith("Assets/TerrainDemoScene_URP/", StringComparison.OrdinalIgnoreCase))
            {
                packPaths.Add(dependency);
                terrainDemoBytes += new FileInfo(dependency).Length;
            }
            else if (dependency.StartsWith("Assets/Toby Fredson/", StringComparison.OrdinalIgnoreCase))
            {
                packPaths.Add(dependency);
                tobyBytes += new FileInfo(dependency).Length;
            }
        }

        packPaths.Sort(StringComparer.OrdinalIgnoreCase);
        var report = new System.Text.StringBuilder();
        report.AppendLine("Island generated asset pack dependency closure");
        report.AppendLine("Generated: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
        report.AppendLine("Roots: " + roots.Count + " generated assets, configured generator sources, and the island scene when present.");
        report.AppendLine("Dependencies are recursive AssetDatabase.GetDependencies results. Copy each listed asset with its .meta file to preserve its GUID.");
        report.AppendLine();
        report.AppendLine("TerrainDemoScene_URP: " + packPaths.FindAll(p => p.StartsWith("Assets/TerrainDemoScene_URP/", StringComparison.OrdinalIgnoreCase)).Count +
                          " files, " + (terrainDemoBytes / (1024d * 1024d)).ToString("0.00", CultureInfo.InvariantCulture) + " MB");
        report.AppendLine("Toby Fredson: " + packPaths.FindAll(p => p.StartsWith("Assets/Toby Fredson/", StringComparison.OrdinalIgnoreCase)).Count +
                          " files, " + (tobyBytes / (1024d * 1024d)).ToString("0.00", CultureInfo.InvariantCulture) + " MB");
        report.AppendLine();
        report.AppendLine("Pack | Bytes | GUID | Asset path");
        foreach (string path in packPaths)
        {
            string packName = path.StartsWith("Assets/TerrainDemoScene_URP/", StringComparison.OrdinalIgnoreCase)
                ? "TerrainDemoScene_URP"
                : "Toby Fredson";
            long bytes = new FileInfo(path).Length;
            report.AppendLine(packName + " | " + bytes.ToString(CultureInfo.InvariantCulture) + " | " +
                              AssetDatabase.AssetPathToGUID(path) + " | " + path);
        }

        EnsureFolder("Assets/_Project/Docs");
        File.WriteAllText(outputPath, report.ToString());
        AssetDatabase.ImportAsset(outputPath);
        Debug.Log("[Island] Exported " + packPaths.Count + " pack dependencies to " + outputPath + ".");
    }

    void OnEnable()
    {
        if (string.IsNullOrEmpty(scenePath))
            scenePath = DefaultScenePath;
        if (heightmapRes < 33)
            heightmapRes = 1025;
    }

    void OnGUI()
    {
        EditorGUILayout.LabelField("Island Terrain Generator", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Generates a new 2 km island scene: terrain, zones, paths, river/ford, lagoon, cliffs, " +
            "layers, trees, grass, rocks, water, boundary and map PNG.\n" +
            "Output root: " + RootName + ".\n" +
            "Existing scenes are never edited; the tool writes a new scene and only touches files under Assets/_Project/.",
            MessageType.Info);

        scroll = EditorGUILayout.BeginScrollView(scroll);

        showOutput = EditorGUILayout.Foldout(showOutput, "Output", true);
        if (showOutput)
        {
            EditorGUI.indentLevel++;
            scenePath = EditorGUILayout.TextField("Scene Path (Assets/_Project/Scenes/)", scenePath);
            EditorGUILayout.HelpBox(
                "The target must be under Assets/_Project/Scenes/. An existing scene is only " +
                "rebuilt if it carries this tool's scene marker; any other scene is refused.",
                MessageType.None);
            openSceneWhenDone = EditorGUILayout.Toggle("Open Scene When Done", openSceneWhenDone);
            renderMapAfterGenerate = EditorGUILayout.Toggle("Render Map After Generate", renderMapAfterGenerate);
            EditorGUILayout.HelpBox("Water, full vegetation, rocks, atmosphere, clouds and Forest Day lighting are included in Generate.", MessageType.None);
            EditorGUI.indentLevel--;
        }

        showShape = EditorGUILayout.Foldout(showShape, "Terrain Shape", true);
        if (showShape)
        {
            EditorGUI.indentLevel++;
            seed = EditorGUILayout.IntField("Seed", seed);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Random Seed"))
                seed = UnityEngine.Random.Range(1, 1000000000);
            EditorGUILayout.EndHorizontal();
            terrainSize = EditorGUILayout.FloatField("Terrain Size (m)", terrainSize);
            terrainHeight = EditorGUILayout.FloatField("Terrain Height (m)", terrainHeight);
            heightmapRes = EditorGUILayout.IntPopup("Heightmap Res", heightmapRes,
                new[] { "513", "1025", "2049" }, new[] { 513, 1025, 2049 });
            alphamapRes = EditorGUILayout.IntPopup("Alphamap Res", alphamapRes,
                new[] { "512", "1024", "2048" }, new[] { 512, 1024, 2048 });
            detailRes = EditorGUILayout.IntPopup("Detail Res", detailRes,
                new[] { "512", "1024", "2048" }, new[] { 512, 1024, 2048 });
            seaLevel = EditorGUILayout.Slider("Sea Level (m)", seaLevel, 5f, 40f);
            islandRadius = EditorGUILayout.Slider("Island Radius (m)", islandRadius, 600f, 990f);
            coastlineNoise = EditorGUILayout.Slider("Coastline Noise (m)", coastlineNoise, 0f, 160f);
            beachWidth = EditorGUILayout.Slider("Beach Shelf Width (m)", beachWidth, 40f, 200f);
            seaDropWidth = EditorGUILayout.Slider("Underwater Drop (m)", seaDropWidth, 8f, 40f);
            broadHillAmplitude = EditorGUILayout.Slider("Broad Hills", broadHillAmplitude, 0f, 30f);
            hillAmplitude = EditorGUILayout.Slider("Hill Detail", hillAmplitude, 0f, 50f);
            ridgeAmplitude = EditorGUILayout.Slider("Ridge Detail", ridgeAmplitude, 0f, 70f);
            mountainHeight = EditorGUILayout.Slider("Mountain Peak (m)", mountainHeight, 150f, 400f);
            mountainSummitRadius = EditorGUILayout.Slider("Mountain Summit Radius (m)", mountainSummitRadius, 8f, 25f);
            mountainFalloff = EditorGUILayout.Slider("Mountain Falloff (m)", mountainFalloff, 200f, 550f);
            mountainRidgeStrength = EditorGUILayout.Slider("Mountain Ridge Strength", mountainRidgeStrength, 0.2f, 2f);
            mountainMaxSlope = EditorGUILayout.Slider("Mountain Max Slope (deg)", mountainMaxSlope, 35f, 55f);
            summitLakeEnabled = EditorGUILayout.Toggle("Summit Lake (Reservoir)", summitLakeEnabled);
            EditorGUILayout.HelpBox("The summit is a crater reservoir. The rim is raised to this height and the vertical terrain size grows with it.", MessageType.None);
            islandMaskPath = EditorGUILayout.TextField("Island Mask PNG (optional)", islandMaskPath);
            EditorGUILayout.HelpBox("Mask PNG: grayscale, white = land. Leave empty to use the procedural coastline.", MessageType.None);
            EditorGUI.indentLevel--;
        }

        showWater = EditorGUILayout.Foldout(showWater, "River, Ford and Lagoon", true);
        if (showWater)
        {
            EditorGUI.indentLevel++;
            riverWidth = EditorGUILayout.Slider("River Width (m)", riverWidth, 4f, 26f);
            riverDepth = EditorGUILayout.Slider("River Depth (m)", riverDepth, 0.6f, 3f);
            fordWidth = EditorGUILayout.Slider("Ford Width (m)", fordWidth, 10f, 40f);
            fordDepth = EditorGUILayout.Slider("Ford Depth (m)", fordDepth, 0.1f, 1f);
            riverWadingDepth = EditorGUILayout.Slider("Wading Sections Depth (m)", riverWadingDepth, 0.2f, 0.55f);
            riverSurfaceWidthScale = EditorGUILayout.Slider("River Surface Width", riverSurfaceWidthScale, 1f, 1.6f);
            riverSurfaceOffset = EditorGUILayout.Slider("River Surface Offset (m)", riverSurfaceOffset, 0.02f, 0.2f);
            deepPoolDepth = EditorGUILayout.Slider("Deep Pool Depth (m)", deepPoolDepth, 3f, 10f);
            waterfallDrop = EditorGUILayout.Slider("Waterfall Drop (m)", waterfallDrop, 1.5f, 6f);
            lagoonFloor = EditorGUILayout.Slider("Lagoon Floor (m)", lagoonFloor, 2f, 14f);
            EditorGUI.indentLevel--;
        }

        showPaths = EditorGUILayout.Foldout(showPaths, "Paths", true);
        if (showPaths)
        {
            EditorGUI.indentLevel++;
            mainTrailWidth = EditorGUILayout.Slider("Main Trail Width (m)", mainTrailWidth, 3f, 10f);
            universityRoadWidth = EditorGUILayout.Slider("University Road Width (m)", universityRoadWidth, 4f, 12f);
            secondaryTrailWidth = EditorGUILayout.Slider("Secondary Trail Width (m)", secondaryTrailWidth, 3f, 8f);
            trailMaxGrade = EditorGUILayout.Slider("Trail Max Grade (deg)", trailMaxGrade, 10f, 30f);
            roadMaxGrade = EditorGUILayout.Slider("Road Max Grade (deg)", roadMaxGrade, 6f, 15f);
            EditorGUI.indentLevel--;
        }

        showVegetation = EditorGUILayout.Foldout(showVegetation, "Vegetation and Rocks", true);
        if (showVegetation)
        {
            EditorGUI.indentLevel++;
            var nextThickness = (ForestThickness)EditorGUILayout.EnumPopup("Forest Thickness", forestThickness);
            if (nextThickness != forestThickness)
            {
                forestThickness = nextThickness;
                ApplyForestThicknessPreset(forestThickness);
            }
            treeLimit = EditorGUILayout.IntSlider("Tree Limit", treeLimit, 10000, 60000);
            treeTarget = EditorGUILayout.IntSlider("Tree Target", treeTarget, 4000, treeLimit);
            detailViewDistance = EditorGUILayout.Slider("Detail Distance (m)", detailViewDistance, 60f, 250f);
            maxPlantsPerCell = EditorGUILayout.IntSlider("Max Plants Per Cell", maxPlantsPerCell, 1, 24);
            maxTrianglesBudget = EditorGUILayout.IntSlider("Detail Triangle Budget", maxTrianglesBudget, 500000, 12000000);
            autumnAmount = EditorGUILayout.Slider("Autumn Amount", autumnAmount, 0f, 1f);
            treeMinSpacing = EditorGUILayout.Slider("Tree Min Spacing (m)", treeMinSpacing, 2f, 12f);
            treeSlopeLimit = EditorGUILayout.Slider("Tree Slope Limit (deg)", treeSlopeLimit, 20f, 35f);
            saplingClusterCount = EditorGUILayout.IntSlider("Sapling Clusters", saplingClusterCount, 0, 6000);
            understoryTarget = EditorGUILayout.IntSlider("Understory Target", understoryTarget, 0, 20000);
            EditorGUILayout.LabelField("Ground Cover (instances / m2)", EditorStyles.miniBoldLabel);
            grassTargetDensity = EditorGUILayout.Slider("Grass (A-D) / m2", grassTargetDensity, 0f, 10f);
            dryGrassTargetDensity = EditorGUILayout.Slider("Dry Grass / m2", dryGrassTargetDensity, 0f, 4f);
            heatherTargetDensity = EditorGUILayout.Slider("Heather / m2", heatherTargetDensity, 0f, 4f);
            fernTargetDensity = EditorGUILayout.Slider("Ferns / m2", fernTargetDensity, 0f, 4f);
            bushTargetDensity = EditorGUILayout.Slider("Bushes & Shrubs / m2", bushTargetDensity, 0f, 4f);
            detailQuality = EditorGUILayout.Slider("Quality Multiplier", detailQuality, 0.1f, 2f);
            detailViewDistance = EditorGUILayout.Slider("Detail View Distance (m)", detailViewDistance, 100f, 320f);
            visibleDetailBudget = EditorGUILayout.IntSlider("Visible Instance Budget", visibleDetailBudget, 50000, 1500000);
            maxDetailInstances = EditorGUILayout.IntSlider("Max Painted Instances", maxDetailInstances, 500000, 12000000);
            grassHeightLimit = EditorGUILayout.Slider("No Grass Above (m)", grassHeightLimit, 60f, 190f);
            flowerClusters = EditorGUILayout.IntSlider("Flower Clusters", flowerClusters, 0, 3000);
            padFalloffMultiplier = EditorGUILayout.Slider("Pad Falloff (1 = old)", padFalloffMultiplier, 1f, 2.5f);
            EditorGUILayout.HelpBox("Pad falloff changes apply only on the next full generation; pad cores stay unchanged.", MessageType.None);

            EditorGUILayout.LabelField("Tree Prototype Weights", EditorStyles.miniBoldLabel);
            coniferWeight = EditorGUILayout.Slider("Conifer", coniferWeight, 0f, 1f);
            cypressWeight = EditorGUILayout.Slider("Cypress", cypressWeight, 0f, 1f);
            pineAWeight = EditorGUILayout.Slider("Pine A", pineAWeight, 0f, 1f);
            pineBWeight = EditorGUILayout.Slider("Pine B", pineBWeight, 0f, 1f);
            pineCWeight = EditorGUILayout.Slider("Pine C", pineCWeight, 0f, 1f);
            pineDWeight = EditorGUILayout.Slider("Pine D", pineDWeight, 0f, 1f);
            shrubTreeCWeight = EditorGUILayout.Slider("Toby ShrubTree C", shrubTreeCWeight, 0f, 1f);
            shrubTreeNRDWeight = EditorGUILayout.Slider("Toby ShrubTree NR D", shrubTreeNRDWeight, 0f, 1f);

            EditorGUILayout.LabelField("Regional Mix", EditorStyles.miniBoldLabel);
            jungleTreeDensity = EditorGUILayout.Slider("Jungle Trees", jungleTreeDensity, 0f, 2f);
            valleyTreeDensity = EditorGUILayout.Slider("Valley Trees", valleyTreeDensity, 0f, 1f);
            mountainTreeDensity = EditorGUILayout.Slider("Mountain Trees", mountainTreeDensity, 0f, 1f);
            beachTreeDensity = EditorGUILayout.Slider("Beach Trees", beachTreeDensity, 0f, 1f);
            jungleGrassDensity = EditorGUILayout.Slider("Jungle Grass Mult", jungleGrassDensity, 0f, 2f);
            valleyGrassDensity = EditorGUILayout.Slider("Valley Grass Mult", valleyGrassDensity, 0f, 2f);
            beachGrassDensity = EditorGUILayout.Slider("Beach Grass Mult", beachGrassDensity, 0f, 1f);
            swampFernDensity = EditorGUILayout.Slider("Swamp Grass Mult", swampFernDensity, 0f, 2f);
            valleyMeadowDetailDensity = EditorGUILayout.Slider("Valley Meadow Extra", valleyMeadowDetailDensity, 0f, 2f);
            jungleFloorDetailDensity = EditorGUILayout.Slider("Jungle Floor Extra", jungleFloorDetailDensity, 0f, 2f);
            forestEdgeDetailDensity = EditorGUILayout.Slider("Forest Edge Extra", forestEdgeDetailDensity, 0f, 2f);

            EditorGUILayout.LabelField("Atmosphere", EditorStyles.miniBoldLabel);
            sunElevation = EditorGUILayout.Slider("Sun Elevation (deg)", sunElevation, 10f, 60f);
            fogEnabled = EditorGUILayout.Toggle("Fog", fogEnabled);
            EditorGUI.BeginDisabledGroup(!fogEnabled);
            fogDensity = EditorGUILayout.Slider("Fog Density", fogDensity, 0f, 0.01f);
            EditorGUI.EndDisabledGroup();
            exposure = EditorGUILayout.Slider("Post Exposure", exposure, -1f, 1f);

            EditorGUILayout.LabelField("Props", EditorStyles.miniBoldLabel);
            rockCount = EditorGUILayout.IntSlider("Rock Count", rockCount, 0, 900);
            cliffRockCount = EditorGUILayout.IntSlider("Cliff Rock Count", cliffRockCount, 0, 200);
            EditorGUI.indentLevel--;
        }

        showMap = EditorGUILayout.Foldout(showMap, "Map", true);
        if (showMap)
        {
            EditorGUI.indentLevel++;
            mapResolution = EditorGUILayout.IntPopup("Map Size", mapResolution,
                new[] { "1024", "2048", "4096" }, new[] { 1024, 2048, 4096 });
            EditorGUILayout.LabelField("Output", MapPath);
            EditorGUI.indentLevel--;
        }

        EditorGUILayout.EndScrollView();

        EditorGUILayout.Space();
        if (EditorApplication.isPlaying)
            EditorGUILayout.HelpBox("Exit Play Mode before generating.", MessageType.Warning);

        using (new EditorGUI.DisabledScope(EditorApplication.isPlaying))
        {
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Generate", GUILayout.Height(34f)))
                Generate();
            if (GUILayout.Button("Regenerate (new seed)", GUILayout.Height(34f)))
            {
                seed = UnityEngine.Random.Range(1, 1000000000);
                Generate();
            }
            if (GUILayout.Button("Render Map", GUILayout.Height(34f)))
                RenderMapFromDisk();
            EditorGUILayout.EndHorizontal();
        }

        if (terrainData != null)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Last Build", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Trees", counts.ContainsKey("trees") ? counts["trees"].ToString() : "-");
            EditorGUILayout.LabelField("Detail instances", counts.ContainsKey("detailInstances") ? counts["detailInstances"].ToString() : "-");
            EditorGUILayout.LabelField("Rocks", counts.ContainsKey("rocks") ? counts["rocks"].ToString() : "-");
            EditorGUILayout.LabelField("Layers", terrainData.terrainLayers != null ? terrainData.terrainLayers.Length.ToString() : "-");
        }
    }

    // ------------------------------------------------------------------
    // Layout: zones, pads, paths, river, macro control points
    // ------------------------------------------------------------------
    void BuildLayout()
    {
        pads.Clear();
        paths.Clear();
        river.Clear();
        riverWadingCenters.Clear();
        macro.Clear();

        // Zone pads (flat core, blended rim). Heights are the gameplay target heights.
        // BearClearing is pulled south-west and shrunk so its core and blend stay clear of the
        // University 150 x 150 m core at (1000, 1350). University has the higher priority.
        pads.Add(new PadSpec { name = "CrashSite", x = 400f, z = 350f, height = 27f, radius = 22f, blend = 26f });
        pads.Add(new PadSpec { name = "Swamp_GuardPost2", x = 650f, z = 620f, height = 24f, radius = 16f, blend = 24f });
        pads.Add(new PadSpec { name = "BlockedRoad", x = 720f, z = 780f, height = 35f, radius = 9f, blend = 16f });
        pads.Add(new PadSpec { name = "RiverFord_FoodBunker", x = 900f, z = 880f, height = 35f, radius = 21f, blend = 26f });
        pads.Add(new PadSpec { name = "Valley_ArmyCamp", x = 1200f, z = 900f, height = 40f, halfX = 60f, halfZ = 60f, blend = 45f });
        pads.Add(new PadSpec { name = "BearClearing", x = 930f, z = 1185f, height = 70f, radius = 24f, blend = 34f, priority = 4 });
        pads.Add(new PadSpec { name = "UniversityAnchor", x = 1000f, z = 1350f, height = 110f, halfX = 75f, halfZ = 75f, blend = 55f, priority = 10 });
        pads.Add(new PadSpec { name = "SecondCrashField", x = 1650f, z = 1050f, height = 22f, radius = 40f, blend = 34f });
        pads.Add(new PadSpec { name = "CannibalCamp_Cave", x = 1500f, z = 1500f, height = 65f, radius = 25f, blend = 24f });
        pads.Add(new PadSpec { name = "WeaponCenter", x = 1050f, z = 1700f, height = 60f, halfX = 50f, halfZ = 50f, blend = 60f });

        // Main route: crash -> swamp -> blocked road -> ford -> valley -> bear clearing.
        paths.Add(new PathSpec
        {
            name = "MainTrail",
            width = mainTrailWidth,
            maxGrade = trailMaxGrade,
            points = new[]
            {
                new Vector2(400f, 350f),
                new Vector2(455f, 408f),
                new Vector2(520f, 480f),
                new Vector2(585f, 555f),
                new Vector2(650f, 620f),
                new Vector2(688f, 700f),
                new Vector2(720f, 780f),
                new Vector2(795f, 832f),
                new Vector2(900f, 880f),
                new Vector2(1000f, 892f),
                new Vector2(1100f, 896f),
                new Vector2(1200f, 900f),
                // Return to the ford. The only river crossing on this route is the ford itself,
                // then the trail follows the east bank south to BearClearing.
                new Vector2(1100f, 890f),
                new Vector2(1000f, 885f),
                new Vector2(900f, 880f),
                new Vector2(918f, 965f),
                new Vector2(930f, 1075f),
                new Vector2(930f, 1185f),
            }
        });

        // University road: switchbacks south of the university hill to stay under 15 degrees.
        paths.Add(new PathSpec
        {
            name = "UniversityRoad",
            width = universityRoadWidth,
            maxGrade = roadMaxGrade,
            points = new[]
            {
                new Vector2(930f, 1185f),
                new Vector2(872f, 1230f),
                new Vector2(862f, 1330f),
                new Vector2(902f, 1420f),
                new Vector2(1000f, 1392f),
                new Vector2(1000f, 1350f),
            }
        });

        paths.Add(new PathSpec
        {
            name = "Valley_SecondCrash",
            width = secondaryTrailWidth,
            maxGrade = trailMaxGrade,
            points = new[]
            {
                new Vector2(1200f, 900f),
                new Vector2(1310f, 942f),
                new Vector2(1440f, 986f),
                new Vector2(1552f, 1024f),
                new Vector2(1650f, 1050f),
            }
        });

        paths.Add(new PathSpec
        {
            name = "Valley_CannibalCamp",
            width = secondaryTrailWidth,
            maxGrade = trailMaxGrade,
            points = new[]
            {
                // Cross at the ford and follow the south/east bank. The old direct route
                // cut the river near (1356, 1118), which is no longer allowed.
                new Vector2(1200f, 900f),
                new Vector2(1100f, 890f),
                new Vector2(1000f, 885f),
                new Vector2(900f, 880f),
                new Vector2(940f, 990f),
                new Vector2(1000f, 1120f),
                new Vector2(1110f, 1250f),
                new Vector2(1260f, 1370f),
                new Vector2(1390f, 1450f),
                new Vector2(1500f, 1500f),
            }
        });

        paths.Add(new PathSpec
        {
            name = "University_WeaponShortcut",
            width = secondaryTrailWidth,
            maxGrade = trailMaxGrade,
            points = new[]
            {
                new Vector2(1000f, 1350f),
                new Vector2(1042f, 1452f),
                new Vector2(1072f, 1566f),
                new Vector2(1058f, 1650f),
                new Vector2(1050f, 1700f),
            }
        });

        // River: mountain spring -> ford -> east -> lagoon. The coarse anchors below
        // describe the overall route; BuildRiverCourse() adds a seeded, low-frequency
        // meander, varied width/depth and a local widening at the ford.
        BuildRiverCourse();

        // Macro control points: gaussian-weighted blend of the gameplay heights.
        macro.Add(new MacroPoint { x = 400f, z = 350f, height = 27f, sigma = 190f, weight = 1f });
        macro.Add(new MacroPoint { x = 650f, z = 620f, height = 22f, sigma = 210f, weight = 1f });
        macro.Add(new MacroPoint { x = 720f, z = 780f, height = 35f, sigma = 160f, weight = 1f });
        macro.Add(new MacroPoint { x = 900f, z = 880f, height = 35f, sigma = 160f, weight = 1f });
        macro.Add(new MacroPoint { x = 1200f, z = 900f, height = 42f, sigma = 250f, weight = 1f });
        macro.Add(new MacroPoint { x = 930f, z = 1185f, height = 70f, sigma = 180f, weight = 1f });
        macro.Add(new MacroPoint { x = 1000f, z = 1350f, height = 118f, sigma = 210f, weight = 1.2f });
        // Broad mountain mass. The crater rim is sculpted later, above this, so the
        // river source just outside the crown is not lifted into a floating channel.
        macro.Add(new MacroPoint { x = 700f, z = 1500f, height = 188f, sigma = 210f, weight = 1.15f });
        macro.Add(new MacroPoint { x = 1650f, z = 1050f, height = 24f, sigma = 200f, weight = 1f });
        macro.Add(new MacroPoint { x = 1700f, z = 1250f, height = 8f, sigma = 180f, weight = 1f });
        macro.Add(new MacroPoint { x = 1500f, z = 1500f, height = 70f, sigma = 190f, weight = 1f });
        macro.Add(new MacroPoint { x = 1050f, z = 1700f, height = 60f, sigma = 240f, weight = 2.2f });
        macro.Add(new MacroPoint { x = 950f, z = 1850f, height = 50f, sigma = 260f, weight = 2f });
        macro.Add(new MacroPoint { x = 1000f, z = 1000f, height = 40f, sigma = 280f, weight = 0.8f });
        macro.Add(new MacroPoint { x = 1400f, z = 640f, height = 34f, sigma = 220f, weight = 0.9f });
        macro.Add(new MacroPoint { x = 560f, z = 1060f, height = 34f, sigma = 230f, weight = 0.9f });
        macro.Add(new MacroPoint { x = 1260f, z = 1660f, height = 70f, sigma = 200f, weight = 0.7f });
        macro.Add(new MacroPoint { x = 500f, z = 1700f, height = 60f, sigma = 220f, weight = 0.8f });
    }

    /// <summary>
    /// Builds the dense river course. The coarse anchors only describe the overall
    /// route; a seeded low-frequency lateral offset makes the channel meander, and
    /// width/depth are varied so slow pools alternate with narrow runs. The source,
    /// ford and lagoon end points are pinned so the gameplay route stays valid.
    /// </summary>
    void BuildRiverCourse()
    {
        var upper = new[]
        {
            new RiverPoint { p = new Vector2(760f, 1452f), width = riverWidth * 0.72f, depth = riverDepth * 0.55f },
            new RiverPoint { p = new Vector2(796f, 1340f), width = riverWidth * 0.88f, depth = riverDepth * 0.72f },
            new RiverPoint { p = new Vector2(826f, 1215f), width = riverWidth * 1.00f, depth = riverDepth * 0.95f },
            new RiverPoint { p = new Vector2(846f, 1090f), width = riverWidth * 0.92f, depth = riverDepth * 0.82f },
            new RiverPoint { p = new Vector2(868f, 985f), width = riverWidth * 1.04f, depth = riverDepth * 0.98f },
            new RiverPoint { p = new Vector2(900f, 880f), width = fordWidth, depth = fordDepth },
        };

        var lower = new[]
        {
            new RiverPoint { p = new Vector2(900f, 880f), width = fordWidth, depth = fordDepth },
            new RiverPoint { p = new Vector2(975f, 905f), width = riverWidth * 0.94f, depth = riverDepth * 0.88f },
            new RiverPoint { p = new Vector2(1065f, 975f), width = riverWidth * 1.14f, depth = riverDepth * 1.04f },
            new RiverPoint { p = new Vector2(1200f, 1055f), width = riverWidth * 1.30f, depth = riverDepth * 1.10f },
            new RiverPoint { p = new Vector2(1360f, 1125f), width = riverWidth * 1.12f, depth = riverDepth * 0.96f },
            new RiverPoint { p = new Vector2(1530f, 1190f), width = riverWidth * 1.48f, depth = riverDepth * 1.16f },
            new RiverPoint { p = new Vector2(1700f, 1250f), width = riverWidth * 1.70f, depth = riverDepth * 0.90f },
        };

        AppendRiverCourse(upper, 11, false, 19f, 8f, 0.63f);
        AppendRiverCourse(lower, 23, true, 25f, 10f, 0.57f);
    }

    void AppendRiverCourse(RiverPoint[] anchors, int salt, bool skipFirst, float bendA, float bendB,
        float wadingCenterT)
    {
        if (anchors == null || anchors.Length < 2)
            return;

        const float step = 3f;
        var basePts = new List<Vector2>();
        var baseWidth = new List<float>();
        var baseDepth = new List<float>();

        for (int i = 0; i < anchors.Length - 1; i++)
        {
            Vector2 a = anchors[i].p;
            Vector2 b = anchors[i + 1].p;
            float len = Vector2.Distance(a, b);
            int steps = Mathf.Max(2, Mathf.CeilToInt(len / step));
            for (int s = 0; s < steps; s++)
            {
                float t = s / (float)steps;
                basePts.Add(Vector2.Lerp(a, b, t));
                baseWidth.Add(Mathf.Lerp(anchors[i].width, anchors[i + 1].width, t));
                baseDepth.Add(Mathf.Lerp(anchors[i].depth, anchors[i + 1].depth, t));
            }
        }

        basePts.Add(anchors[anchors.Length - 1].p);
        baseWidth.Add(anchors[anchors.Length - 1].width);
        baseDepth.Add(anchors[anchors.Length - 1].depth);

        // Round the coarse anchor corners before displacing sideways.
        SmoothPointList(basePts, 2, 4);

        var cumulative = new float[basePts.Count];
        for (int i = 1; i < basePts.Count; i++)
            cumulative[i] = cumulative[i - 1] + Vector2.Distance(basePts[i - 1], basePts[i]);
        float total = Mathf.Max(0.001f, cumulative[cumulative.Length - 1]);

        float phaseA = Rand01(salt, 3, 503) * Mathf.PI * 2f;
        float phaseB = Rand01(salt, 7, 509) * Mathf.PI * 2f;
        float phaseFine = Rand01(salt, 11, 521) * Mathf.PI * 2f;
        float phaseWidth = Rand01(salt, 17, 541) * Mathf.PI * 2f;
        float phaseWidth2 = Rand01(salt, 19, 547) * Mathf.PI * 2f;
        float phaseDepth = Rand01(salt, 29, 557) * Mathf.PI * 2f;

        Vector2 ford = new Vector2(900f, 880f);
        int last = basePts.Count - 1;
        float closestWadingDelta = float.MaxValue;
        Vector2 wadingCenter = Vector2.zero;

        for (int i = 0; i < basePts.Count; i++)
        {
            Vector2 prev = basePts[Mathf.Max(0, i - 1)];
            Vector2 next = basePts[Mathf.Min(last, i + 1)];
            Vector2 dir = next - prev;
            if (dir.sqrMagnitude < 0.0001f)
                dir = Vector2.up;
            dir.Normalize();
            Vector2 side = new Vector2(-dir.y, dir.x);

            float t = cumulative[i] / total;
            float envelope = Smooth01(Mathf.Min(t / 0.14f, (1f - t) / 0.14f));
            float offset = envelope * (
                bendA * Mathf.Sin(t * Mathf.PI * 2f * 1.25f + phaseA) +
                bendB * Mathf.Sin(t * Mathf.PI * 2f * 2.60f + phaseB) +
                1.6f * Mathf.Sin(t * Mathf.PI * 2f * 5.30f + phaseFine));

            Vector2 point = basePts[i] + side * offset;

            float widthMod = 1f + 0.26f * Mathf.Sin(t * Mathf.PI * 2f * 1.05f + phaseWidth) +
                             0.10f * Mathf.Sin(t * Mathf.PI * 2f * 2.90f + phaseWidth2);
            float width = Mathf.Clamp(baseWidth[i] * widthMod, 4f, 16f);
            float depth = Mathf.Max(0.5f, baseDepth[i] *
                (0.86f + 0.24f * Mathf.Sin(t * Mathf.PI * 2f * 0.90f + phaseDepth)));

            // Blend two broad, marked wading reaches into the otherwise deeper channel.
            float wadingBlend = 1f - SmoothRange(0.018f, 0.055f, Mathf.Abs(t - wadingCenterT));
            depth = Mathf.Lerp(depth, riverWadingDepth, wadingBlend);

            // The ford is a locally widened, shallow gravel bar.
            float fordBlend = 1f - SmoothRange(14f, 46f, Vector2.Distance(point, ford));
            width = Mathf.Lerp(width, fordWidth, fordBlend);
            depth = Mathf.Lerp(depth, fordDepth, fordBlend);

            // Keep the exact anchors stable: source, ford and lagoon.
            if (i == 0 || i == last)
                point = basePts[i];

            float wadingDelta = Mathf.Abs(t - wadingCenterT);
            if (wadingDelta < closestWadingDelta)
            {
                closestWadingDelta = wadingDelta;
                wadingCenter = point;
            }

            if (skipFirst && i == 0)
                continue;

            river.Add(new RiverPoint { p = point, width = width, depth = depth });
        }

        if (closestWadingDelta < float.MaxValue)
            riverWadingCenters.Add(wadingCenter);
    }

    void SmoothPointList(List<Vector2> points, int passes, int radius)
    {
        if (points.Count < 3)
            return;

        for (int pass = 0; pass < passes; pass++)
        {
            var copy = new Vector2[points.Count];
            for (int i = 0; i < points.Count; i++)
            {
                if (i == 0 || i == points.Count - 1)
                {
                    copy[i] = points[i];
                    continue;
                }

                Vector2 sum = Vector2.zero;
                int count = 0;
                for (int k = -radius; k <= radius; k++)
                {
                    int j = Mathf.Clamp(i + k, 0, points.Count - 1);
                    sum += points[j];
                    count++;
                }
                copy[i] = sum / count;
            }

            for (int i = 0; i < points.Count; i++)
                points[i] = copy[i];
        }
    }

    // ------------------------------------------------------------------
    // Deterministic noise (seeded value noise + fBm + ridged)
    // ------------------------------------------------------------------
    uint Hash01(int x, int y, int salt)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393) + (uint)(y * 668265263) + (uint)(seed * 1442695041) + (uint)(salt * 2246822519u);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return h & 0x00FFFFFFu;
        }
    }

    float Rand01(int x, int y, int salt)
    {
        return Hash01(x, y, salt) / 16777215f;
    }

    float ValueNoise(float x, float y, int salt)
    {
        int xi = Mathf.FloorToInt(x);
        int yi = Mathf.FloorToInt(y);
        float fx = x - xi;
        float fy = y - yi;
        float u = fx * fx * (3f - 2f * fx);
        float v = fy * fy * (3f - 2f * fy);
        float a = Rand01(xi, yi, salt);
        float b = Rand01(xi + 1, yi, salt);
        float c = Rand01(xi, yi + 1, salt);
        float d = Rand01(xi + 1, yi + 1, salt);
        return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v) * 2f - 1f;
    }

    float Fbm(float x, float y, int octaves, int salt)
    {
        float sum = 0f, amp = 1f, norm = 0f;
        for (int i = 0; i < octaves; i++)
        {
            sum += ValueNoise(x, y, salt + i * 13) * amp;
            norm += amp;
            x = x * 2.03f + 17.1f;
            y = y * 2.01f + 9.7f;
            amp *= 0.5f;
        }
        return norm > 0f ? sum / norm : 0f;
    }

    float Ridged(float x, float y, int octaves, int salt)
    {
        float sum = 0f, amp = 1f, norm = 0f;
        for (int i = 0; i < octaves; i++)
        {
            float n = 1f - Mathf.Abs(ValueNoise(x, y, salt + i * 31));
            sum += n * n * amp;
            norm += amp;
            x = x * 2.07f + 5.3f;
            y = y * 1.99f + 12.9f;
            amp *= 0.5f;
        }
        return norm > 0f ? sum / norm : 0f;
    }

    // ------------------------------------------------------------------
    // Small math helpers
    // ------------------------------------------------------------------
    static float Smooth01(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * (3f - 2f * t);
    }

    static float InvLerp(float a, float b, float v)
    {
        if (Mathf.Abs(b - a) < 0.00001f)
            return v >= b ? 1f : 0f;
        return Mathf.Clamp01((v - a) / (b - a));
    }

    static float SmoothRange(float a, float b, float v)
    {
        return Smooth01(InvLerp(a, b, v));
    }

    /// <summary>1 inside the sector [degMin, degMax] (degrees, +Z north), with soft edges.</summary>
    static float Sector(float angleDeg, float degMin, float degMax, float feather)
    {
        float a = Mathf.Repeat(angleDeg, 360f);
        float mid = Mathf.Repeat((degMin + degMax) * 0.5f, 360f);
        float half = Mathf.Abs(Mathf.DeltaAngle(degMin, degMax)) * 0.5f;
        float d = Mathf.Abs(Mathf.DeltaAngle(mid, a));
        return 1f - SmoothRange(half - feather, half, d);
    }

    // ------------------------------------------------------------------
    // Height sampling
    // ------------------------------------------------------------------
    /// <summary>
    /// Height sampled from the final TerrainData after SetHeights(). Use this for anything
    /// placed as a world object (trees, markers, flowers, props) so it matches the rendered
    /// terrain exactly, including the 16-bit heightmap quantisation.
    /// </summary>
    float FinalHeight(float wx, float wz)
    {
        if (terrainData != null && terrainData.size.y > 0f)
            return terrainData.GetInterpolatedHeight(
                Mathf.Clamp01(wx / terrainSize), Mathf.Clamp01(wz / terrainSize));
        return HeightAt(wx, wz);
    }

    float HeightAt(float wx, float wz)
    {
        if (heights == null)
            return 0f;
        float fx = Mathf.Clamp(wx / terrainSize, 0f, 1f) * (res - 1);
        float fy = Mathf.Clamp(wz / terrainSize, 0f, 1f) * (res - 1);
        int x0 = Mathf.Clamp(Mathf.FloorToInt(fx), 0, res - 1);
        int y0 = Mathf.Clamp(Mathf.FloorToInt(fy), 0, res - 1);
        int x1 = Mathf.Clamp(x0 + 1, 0, res - 1);
        int y1 = Mathf.Clamp(y0 + 1, 0, res - 1);
        float tx = fx - x0;
        float ty = fy - y0;
        float a = Mathf.Lerp(heights[y0, x0], heights[y0, x1], tx);
        float b = Mathf.Lerp(heights[y1, x0], heights[y1, x1], tx);
        return Mathf.Lerp(a, b, ty);
    }

    float SlopeDegrees(float wx, float wz)
    {
        float e = Mathf.Max(1.5f, cellSize);
        float hl = HeightAt(wx - e, wz);
        float hr = HeightAt(wx + e, wz);
        float hd = HeightAt(wx, wz - e);
        float hu = HeightAt(wx, wz + e);
        float dx = (hr - hl) / (2f * e);
        float dz = (hu - hd) / (2f * e);
        return Mathf.Atan(Mathf.Sqrt(dx * dx + dz * dz)) * Mathf.Rad2Deg;
    }

    void SetHeight(int ix, int iz, float value)
    {
        heights[iz, ix] = Mathf.Clamp(value, 0f, terrainHeight);
    }

    // ------------------------------------------------------------------
    // Zone / mask helpers
    // ------------------------------------------------------------------
    float PadMaskAt(PadSpec pad, float wx, float wz, out float mask)
    {
        float m;
        if (pad.radius > 0f)
        {
            float d = Vector2.Distance(new Vector2(wx, wz), new Vector2(pad.x, pad.z));
            m = 1f - SmoothRange(pad.radius, pad.radius + pad.blend * padFalloffMultiplier, d);
        }
        else
        {
            float mx = 1f - SmoothRange(pad.halfX, pad.halfX + pad.blend * padFalloffMultiplier, Mathf.Abs(wx - pad.x));
            float mz = 1f - SmoothRange(pad.halfZ, pad.halfZ + pad.blend * padFalloffMultiplier, Mathf.Abs(wz - pad.z));
            m = mx * mz;
        }
        mask = m;
        return m;
    }

    float PadInfluence(float wx, float wz)
    {
        float best = 0f;
        for (int i = 0; i < pads.Count; i++)
        {
            float m;
            PadMaskAt(pads[i], wx, wz, out m);
            if (m > best)
                best = m;
        }
        return best;
    }

    /// <summary>
    /// 1 inside a pad core, falling to 0 over <paramref name="rim"/> metres outside it.
    /// Carving passes multiply by (1 - this) so river/lagoon edits never breach a flat pad.
    /// </summary>
    float PadCoreMask(float wx, float wz, float rim)
    {
        float best = 0f;
        for (int i = 0; i < pads.Count; i++)
        {
            var pad = pads[i];
            float d = 0f;
            if (pad.radius > 0f)
            {
                d = Vector2.Distance(new Vector2(wx, wz), new Vector2(pad.x, pad.z)) - pad.radius;
            }
            else
            {
                float dx = Mathf.Max(0f, Mathf.Abs(wx - pad.x) - pad.halfX);
                float dz = Mathf.Max(0f, Mathf.Abs(wz - pad.z) - pad.halfZ);
                d = Mathf.Sqrt(dx * dx + dz * dz);
            }
            float m = 1f - SmoothRange(0f, Mathf.Max(1f, rim), d);
            if (m > best)
                best = m;
        }
        return best;
    }

    PadSpec PadAt(float wx, float wz, out float mask)
    {
        PadSpec best = null;
        float bestMask = 0f;
        for (int i = 0; i < pads.Count; i++)
        {
            float m;
            PadMaskAt(pads[i], wx, wz, out m);
            if (m <= 0.0001f)
                continue;
            // The larger mask normally wins, but a higher-priority pad (the University)
            // takes over the overlap band so its core stays authoritative.
            if (m > bestMask || (best != null && pads[i].priority > best.priority && m > 0.25f))
            {
                bestMask = m;
                best = pads[i];
            }
        }
        mask = bestMask;
        return best;
    }

    /// <summary>Distance used for "keep clear of every pad" checks (negative inside a pad).</summary>
    float NearestPadClearance(float wx, float wz)
    {
        float best = float.MaxValue;
        for (int i = 0; i < pads.Count; i++)
        {
            var p = pads[i];
            float d = p.radius > 0f
                ? Vector2.Distance(new Vector2(wx, wz), new Vector2(p.x, p.z)) - p.radius
                : Mathf.Max(Mathf.Abs(wx - p.x) - p.halfX, Mathf.Abs(wz - p.z) - p.halfZ);
            if (d < best)
                best = d;
        }
        return best;
    }

    float SwampMask(float wx, float wz)
    {
        float d = Vector2.Distance(new Vector2(wx, wz), new Vector2(655f, 640f));
        return 1f - SmoothRange(70f, 210f, d);
    }

    float LagoonMask(float wx, float wz, float radius)
    {
        float d = Vector2.Distance(new Vector2(wx, wz), new Vector2(1700f, 1250f));
        return 1f - SmoothRange(radius, radius + 90f, d);
    }

    /// <summary>
    /// Signed distance to the procedural shoreline: negative inland, positive seaward.
    /// Used to keep Sand/WetSand in the beach band instead of painting low inland basins.
    /// </summary>
    float CoastDistance(float wx, float wz)
    {
        if (maskLoaded)
        {
            // The mask replaces the procedural coast; approximate its waterline by sampling.
            float land = SampleMask(wx, wz);
            return (land - 0.5f) * -160f;
        }
        float half = terrainSize * 0.5f;
        float d = Vector2.Distance(new Vector2(wx, wz), new Vector2(half, half));
        return d - CoastRadius(wx, wz);
    }

    // ------------------------------------------------------------------
    // Coastline radius as a function of angle (seeded, with regional lobes)
    // ------------------------------------------------------------------
    float CoastRadius(float wx, float wz)
    {
        float dx = wx - terrainSize * 0.5f;
        float dz = wz - terrainSize * 0.5f;
        float angle = Mathf.Atan2(dz, dx) * Mathf.Rad2Deg;
        float wave = Fbm(Mathf.Cos(angle * Mathf.Deg2Rad) * 2.1f + 11.3f,
                         Mathf.Sin(angle * Mathf.Deg2Rad) * 2.1f + 4.7f, 3, 101);
        float r = islandRadius + coastlineNoise * wave;

        // South-west lobe: keeps the crash site and swamp on land, beach nearby.
        r += 55f * Sector(angle, 195f, 260f, 25f);
        // North-east bay: brings the sea closer to the cannibal cliffs.
        r -= 135f * Sector(angle, 20f, 78f, 18f);
        // East lagoon inlet: sea reachable for the outlet channel.
        r -= 70f * Sector(angle, 2f, 22f, 10f);
        // North lobe: keeps the weapon centre inland.
        r += 30f * Sector(angle, 70f, 110f, 20f);

        return Mathf.Clamp(r, islandRadius * 0.62f, islandRadius * 1.12f);
    }

    float CliffSectorAmount(float wx, float wz)
    {
        float angle = Mathf.Atan2(wz - terrainSize * 0.5f, wx - terrainSize * 0.5f) * Mathf.Rad2Deg;
        return Sector(angle, 18f, 82f, 16f);
    }

    // ------------------------------------------------------------------
    // Generation entry point
    // ------------------------------------------------------------------
    void Generate()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("[Island] Exit Play Mode before generating the island.");
            return;
        }

        try
        {
            GenerateInternal();
        }
        catch (Exception e)
        {
            Debug.LogError("[Island] Generation failed: " + e);
            EditorUtility.ClearProgressBar();
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }

    void BackupExistingAssets()
    {
        string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
        string backupDir = "Assets/_Project/Terrain/Backups/" + stamp;
        string[] sources = {
            "Assets/_Project/Scenes/IslandTerrain_Generated.unity",
            "Assets/_Project/Terrain/IslandTerrainData.asset"
        };
        foreach (string src in sources)
        {
            if (File.Exists(src))
            {
                Directory.CreateDirectory(backupDir);
                File.Copy(src, Path.Combine(backupDir, Path.GetFileName(src)), true);
            }
        }
    }

    void ApplyForestThicknessPreset(ForestThickness preset)
    {
        detailViewDistance = 150f;
        if (preset == ForestThickness.Low)
        {
            treeLimit = 25000; treeTarget = 25000; understoryTarget = 3000;
            maxDetailInstances = 2500000; visibleDetailBudget = 130000;
            fernTargetDensity = 2.5f; grassTargetDensity = 4.0f;
        }
        else if (preset == ForestThickness.High)
        {
            treeLimit = 60000; treeTarget = 58000; understoryTarget = 9000;
            maxDetailInstances = 7000000; visibleDetailBudget = 340000;
            fernTargetDensity = 6.0f; grassTargetDensity = 8.0f;
        }
        else
        {
            treeLimit = 45000; treeTarget = 45000; understoryTarget = 6000;
            maxDetailInstances = 4500000; visibleDetailBudget = 220000;
            fernTargetDensity = 4.5f; grassTargetDensity = 6.0f;
        }
    }

    void GenerateInternal()
    {
        BackupExistingAssets();
        log.Clear();
        warnings.Clear();
        counts.Clear();
        Array.Clear(layerWeightedCells, 0, layerWeightedCells.Length);
        Array.Clear(layerDominantCells, 0, layerDominantCells.Length);
        Array.Clear(layerLandDominantCells, 0, layerLandDominantCells.Length);
        Array.Clear(layerWeightSums, 0, layerWeightSums.Length);
        Array.Clear(layerLandWeightSums, 0, layerLandWeightSums.Length);
        layerCellTotal = 0;
        landCellTotal = 0;
        landCellsBeyondWetBand = 0;
        wetSandFarViolations = 0;
        acceptanceFailed = false;
        usedTobyAsset = false;
        maskLoaded = false;
        generationWatch = System.Diagnostics.Stopwatch.StartNew();

        ValidateParameters();
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        EditorUtility.DisplayProgressBar("Island", "Preparing folders and scene", 0.02f);
        EnsureFolders();
        targetScene = OpenTargetScene();
        DeletePreviousRoot();

        rng = new System.Random(seed);
        LoadMaskTexture();
        BuildLayout();
        res = heightmapRes;
        cellSize = terrainSize / (res - 1);

        EditorUtility.DisplayProgressBar("Island", "Sculpting terrain", 0.05f);
        BuildHeightfield();

        EditorUtility.DisplayProgressBar("Island", "Raising the mountain reservoir", 0.2f);
        if (summitLakeEnabled)
            ApplyMountainReservoir();
        else
            ApplyNaturalMountainSummit();

        EditorUtility.DisplayProgressBar("Island", "Flattening zone pads", 0.22f);
        ApplyPads();

        EditorUtility.DisplayProgressBar("Island", "Carving river and ford", 0.32f);
        CarveRiver();

        EditorUtility.DisplayProgressBar("Island", "Carving lagoon", 0.35f);
        CarveLagoon();

        // River and lagoon carving can bleed into a pad rim. Re-flatten the pads before
        // the final path profile, which is the last terrain edit.
        EditorUtility.DisplayProgressBar("Island", "Re-flattening zone pads", 0.36f);
        ApplyPads();

        EditorUtility.DisplayProgressBar("Island", "Grading paths (final pass)", 0.38f);
        BuildPaths();

        EditorUtility.DisplayProgressBar("Island", "Writing terrain assets", 0.42f);
        CreateTerrainAssets();

        EditorUtility.DisplayProgressBar("Island", "Painting terrain layers", 0.46f);
        PaintAlphamaps();

        EditorUtility.DisplayProgressBar("Island", "Building water", 0.56f);
        CreateWater();

        EditorUtility.DisplayProgressBar("Island", "Placing zone markers", 0.60f);
        CreateMarkers();

        EditorUtility.DisplayProgressBar("Island", "Building ocean boundary", 0.63f);
        CreateOceanBoundary();

        EditorUtility.DisplayProgressBar("Island", "Planting trees, grass and flowers", 0.66f);
        PlantTrees();
        PlantUnderstory();
        PaintDetails();
        PlantFlowers();
        EnsureTobyController();

        EditorUtility.DisplayProgressBar("Island", "Scattering rocks and cliffs", 0.86f);
        ScatterRocks();

        EnsureSunLight();
        EnsureAtmosphere();
        ApplyForestDayToGeneratedScene(targetScene, root.gameObject, terrain);

        LogGenerationValidation();

        EditorUtility.DisplayProgressBar("Island", "Saving scene", 0.93f);
        if (terrainData != null)
        {
            EditorUtility.SetDirty(terrainData);
            AssetDatabase.SaveAssets();
        }
        EditorSceneManager.MarkSceneDirty(targetScene);
        EditorSceneManager.SaveScene(targetScene, scenePath);

        if (renderMapAfterGenerate)
        {
            EditorUtility.DisplayProgressBar("Island", "Rendering map", 0.95f);
            RenderMap(MapPath, mapResolution);
        }

        EditorUtility.DisplayProgressBar("Island", "Writing report", 0.98f);
        WriteReport();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        double generationElapsedSeconds = generationWatch != null ? generationWatch.Elapsed.TotalSeconds : -1d;
        if (generationWatch != null)
            generationWatch.Stop();
        double managedBytes = System.GC.GetTotalMemory(false);
        double estimatedAlphamapBytes = (double)alphamapRes * alphamapRes * LayerDefs.Length * 4d;
        log.Add(string.Format(CultureInfo.InvariantCulture,
            "Generation: elapsed {0:0.0} s, managed heap {1:0} MB after paint, alphamap {2} -> estimated paint array {3:0.0} MB (per-cell alpha data).",
            generationElapsedSeconds, managedBytes / 1048576.0, alphamapRes, estimatedAlphamapBytes / 1048576.0));

        Debug.Log("[Island] Generation complete.\n" + string.Join("\n", log.ToArray()));
        foreach (var w in warnings)
            Debug.LogWarning("[Island] " + w);
    }

    void ValidateParameters()
    {
        terrainSize = Mathf.Clamp(terrainSize, 500f, 4000f);
        // The summit crater has to clear the old 170 m plateau. Serialized windows
        // can still be holding that older peak, so generation lifts it.
        mountainHeight = Mathf.Max(mountainHeight, 250f);
        if (terrainHeight < mountainHeight + 24f)
            terrainHeight = mountainHeight + 24f;
        terrainHeight = Mathf.Clamp(terrainHeight, 50f, 600f);
        if (heightmapRes < 65)
            heightmapRes = 1025;
        heightmapRes = Mathf.Clamp(heightmapRes, 65, 4097);
        if (!Mathf.IsPowerOfTwo(alphamapRes))
            alphamapRes = 1024;
        if (!Mathf.IsPowerOfTwo(detailRes))
            detailRes = 1024;
        alphamapRes = Mathf.Clamp(alphamapRes, 64, 2048);
        detailRes = Mathf.Clamp(detailRes, 64, 2048);
        mapResolution = Mathf.Clamp(mapResolution, 256, 4096);
        seaLevel = Mathf.Clamp(seaLevel, 1f, terrainHeight - 20f);
        islandRadius = Mathf.Clamp(islandRadius, terrainSize * 0.3f, terrainSize * 0.49f);
        treeTarget = Mathf.Clamp(treeTarget, 0, 60000);
        treeSlopeLimit = Mathf.Clamp(treeSlopeLimit, 20f, 35f);
        coniferWeight = Mathf.Clamp01(coniferWeight);
        cypressWeight = Mathf.Clamp01(cypressWeight);
        pineAWeight = Mathf.Clamp01(pineAWeight);
        pineBWeight = Mathf.Clamp01(pineBWeight);
        pineCWeight = Mathf.Clamp01(pineCWeight);
        pineDWeight = Mathf.Clamp01(pineDWeight);
        shrubTreeCWeight = Mathf.Clamp01(shrubTreeCWeight);
        shrubTreeNRDWeight = Mathf.Clamp01(shrubTreeNRDWeight);
        saplingClusterCount = Mathf.Clamp(saplingClusterCount, 0, 6000);
        understoryTarget = Mathf.Clamp(understoryTarget, 0, 20000);
        sunElevation = Mathf.Clamp(sunElevation, 10f, 60f);
        fogDensity = Mathf.Clamp(fogDensity, 0f, 0.01f);
        exposure = Mathf.Clamp(exposure, -1f, 1f);
        grassTargetDensity = Mathf.Clamp(grassTargetDensity, 0f, 12f);
        dryGrassTargetDensity = Mathf.Clamp(dryGrassTargetDensity, 0f, 5f);
        heatherTargetDensity = Mathf.Clamp(heatherTargetDensity, 0f, 5f);
        fernTargetDensity = Mathf.Clamp(fernTargetDensity, 0f, 5f);
        bushTargetDensity = Mathf.Clamp(bushTargetDensity, 0f, 5f);
        detailQuality = Mathf.Clamp(detailQuality, 0.1f, 2f);
        detailViewDistance = Mathf.Clamp(detailViewDistance, 100f, 320f);
        visibleDetailBudget = Mathf.Clamp(visibleDetailBudget, 50000, 1500000);
        maxDetailInstances = Mathf.Clamp(maxDetailInstances, 500000, 12000000);
        flowerClusters = Mathf.Clamp(flowerClusters, 0, 3000);
        grassHeightLimit = Mathf.Clamp(grassHeightLimit, 40f, terrainHeight - 5f);
        jungleTreeDensity = Mathf.Clamp(jungleTreeDensity, 0f, 2f);
        valleyTreeDensity = Mathf.Clamp(valleyTreeDensity, 0f, 1f);
        mountainTreeDensity = Mathf.Clamp(mountainTreeDensity, 0f, 1f);
        beachTreeDensity = Mathf.Clamp(beachTreeDensity, 0f, 1f);
        jungleGrassDensity = Mathf.Clamp(jungleGrassDensity, 0f, 2f);
        valleyGrassDensity = Mathf.Clamp(valleyGrassDensity, 0f, 2f);
        beachGrassDensity = Mathf.Clamp(beachGrassDensity, 0f, 1f);
        swampFernDensity = Mathf.Clamp(swampFernDensity, 0f, 2f);
        valleyMeadowDetailDensity = Mathf.Clamp(valleyMeadowDetailDensity, 0f, 2f);
        jungleFloorDetailDensity = Mathf.Clamp(jungleFloorDetailDensity, 0f, 2f);
        forestEdgeDetailDensity = Mathf.Clamp(forestEdgeDetailDensity, 0f, 2f);
        if (string.IsNullOrEmpty(scenePath))
            scenePath = DefaultScenePath;
        scenePath = scenePath.Replace('\\', '/');
        if (!scenePath.StartsWith(SceneFolder, StringComparison.OrdinalIgnoreCase) ||
            !scenePath.EndsWith(".unity", StringComparison.OrdinalIgnoreCase))
        {
            warnings.Add("Scene path must live under " + SceneFolder + ". Using " + DefaultScenePath + ".");
            scenePath = DefaultScenePath;
        }
    }

    // ------------------------------------------------------------------
    // Folders / scene
    // ------------------------------------------------------------------
    static void EnsureFolders()
    {
        EnsureFolder("Assets/_Project");
        EnsureFolder("Assets/_Project/Scenes");
        EnsureFolder(TerrainFolder);
        EnsureFolder(LayerFolder);
        EnsureFolder(MatFolder);
        EnsureFolder(DetailFolder);
        EnsureFolder(MeshFolder);
        EnsureFolder(TexFolder);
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

    Scene OpenTargetScene()
    {
        Scene scene = SceneManager.GetSceneByPath(scenePath);
        if (scene.IsValid() && scene.isLoaded)
        {
            if (!SceneHasGeneratorMarker(scene))
                RefuseForeignScene();
            EditorSceneManager.SetActiveScene(scene);
            return scene;
        }

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) != null)
        {
            scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            if (!SceneHasGeneratorMarker(scene))
                RefuseForeignScene();
            return scene;
        }

        scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSceneManager.SaveScene(scene, scenePath);
        log.Add("Created new scene: " + scenePath);
        return scene;
    }

    static bool SceneHasGeneratorMarker(Scene scene)
    {
        if (!scene.IsValid())
            return false;
        foreach (var go in scene.GetRootGameObjects())
        {
            if (go != null && (go.name == RootName || go.name == SceneMarkerName))
                return true;
        }
        return false;
    }

    void RefuseForeignScene()
    {
        string message = "[Island] Refusing to overwrite '" + scenePath +
                         "': it is not a scene created by this generator. Choose a path under " +
                         SceneFolder + " that is new or carries the " + SceneMarkerName + " marker.";
        Debug.LogError(message);
        throw new InvalidOperationException(message);
    }

    void DeletePreviousRoot()
    {
        foreach (var go in targetScene.GetRootGameObjects())
        {
            if (go != null && (go.name == RootName || go.name == SceneMarkerName))
                UnityEngine.Object.DestroyImmediate(go);
        }
    }

    // ------------------------------------------------------------------
    // Optional island mask PNG
    // ------------------------------------------------------------------
    void LoadMaskTexture()
    {
        maskLoaded = false;
        if (string.IsNullOrEmpty(islandMaskPath))
            return;

        string path = islandMaskPath.Replace('\\', '/');
        if (!File.Exists(path))
        {
            warnings.Add("Island mask not found: " + path + " - using the procedural coastline.");
            return;
        }

        try
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!tex.LoadImage(File.ReadAllBytes(path)))
            {
                UnityEngine.Object.DestroyImmediate(tex);
                warnings.Add("Island mask could not be decoded: " + path);
                return;
            }
            maskTex = tex;
            maskLoaded = true;
            log.Add("Island mask: " + path + " (" + tex.width + "x" + tex.height + ")");
        }
        catch (Exception e)
        {
            warnings.Add("Island mask failed to load (" + e.Message + ") - using the procedural coastline.");
            maskLoaded = false;
        }
    }

    float SampleMask(float wx, float wz)
    {
        if (!maskLoaded || maskTex == null)
            return 1f;
        float u = Mathf.Clamp01(wx / terrainSize);
        float v = Mathf.Clamp01(wz / terrainSize);
        return maskTex.GetPixelBilinear(u, v).grayscale;
    }

    // ------------------------------------------------------------------
    // Heightfield
    // ------------------------------------------------------------------
    void BuildHeightfield()
    {
        heights = new float[res, res];
        float half = terrainSize * 0.5f;

        for (int z = 0; z < res; z++)
        {
            float wz = z * cellSize;
            for (int x = 0; x < res; x++)
            {
                float wx = x * cellSize;
                float h = MacroHeight(wx, wz) + DetailHeight(wx, wz);
                h = ApplySwamp(h, wx, wz);
                h = ApplyCoast(h, wx, wz);

                // A gentle bowl so the playable land never touches the terrain border.
                float edge = Mathf.Max(Mathf.Abs(wx - half), Mathf.Abs(wz - half)) / half;
                if (edge > 0.86f)
                    h = Mathf.Min(h, Mathf.Lerp(h, 0f, SmoothRange(0.86f, 0.99f, edge)));

                heights[z, x] = Mathf.Clamp(h, 0f, terrainHeight);
            }

            if ((z & 63) == 0)
                EditorUtility.DisplayProgressBar("Island", "Sculpting terrain", 0.05f + 0.15f * z / res);
        }
    }

    float MacroHeight(float wx, float wz)
    {
        float sum = 0f;
        float weight = 0f;
        for (int i = 0; i < macro.Count; i++)
        {
            var p = macro[i];
            float dx = wx - p.x;
            float dz = wz - p.z;
            float w = p.weight * Mathf.Exp(-(dx * dx + dz * dz) / (2f * p.sigma * p.sigma));
            sum += w * p.height;
            weight += w;
        }
        sum += 38f * 0.012f;
        weight += 0.012f;
        return weight > 0f ? sum / weight : 38f;
    }

    float DetailHeight(float wx, float wz)
    {
        float broad = Fbm(wx * 0.0018f, wz * 0.0018f, 3, 11) * broadHillAmplitude;
        float hills = Fbm(wx * 0.0085f, wz * 0.0085f, 4, 23) * hillAmplitude;
        float fine = Fbm(wx * 0.035f, wz * 0.035f, 3, 37) * 1.6f;

        float mountainD = Vector2.Distance(new Vector2(wx, wz), new Vector2(700f, 1500f));
        float mountainMask = 1f - SmoothRange(120f, 440f, mountainD);
        float ridge = Ridged(wx * 0.0055f, wz * 0.0055f, 5, 41) * ridgeAmplitude * mountainMask;

        float neD = Vector2.Distance(new Vector2(wx, wz), new Vector2(1260f, 1660f));
        float neMask = 1f - SmoothRange(90f, 380f, neD);
        ridge += Ridged(wx * 0.0072f + 5.1f, wz * 0.0072f + 3.4f, 4, 53) * ridgeAmplitude * 0.55f * neMask;

        // Short crown under the reservoir. ApplyMountainReservoir replaces the
        // inner disc with the rim and the lake floor.
        float summit = Mathf.Exp(-(mountainD * mountainD) / (2f * 78f * 78f)) * 28f;

        return broad + hills + fine + ridge + summit;
    }

    float ApplySwamp(float h, float wx, float wz)
    {
        float swamp = SwampMask(wx, wz);
        if (swamp <= 0.001f)
            return h;
        float floor = 20.3f + Fbm(wx * 0.03f, wz * 0.03f, 3, 71) * 1.1f;
        return Mathf.Lerp(h, floor, swamp * 0.92f);
    }

    float ApplyCoast(float h, float wx, float wz)
    {
        if (maskLoaded)
            return ApplyMaskCoast(h, wx, wz);

        float half = terrainSize * 0.5f;
        float d = Vector2.Distance(new Vector2(wx, wz), new Vector2(half, half));
        float radius = CoastRadius(wx, wz);
        float s = d - radius;
        float cliff = CliffSectorAmount(wx, wz);
        float waterline = seaLevel + 0.55f;
        float beach = beachWidth * (1f - 0.9f * cliff);

        if (s > -beach)
        {
            float shelf;
            if (s < -18f)
            {
                float t = Smooth01(InvLerp(-beach, -18f, s));
                shelf = Mathf.Lerp(Mathf.Min(h, 22f), beachShelfHeight, t);
            }
            else
            {
                shelf = Mathf.Lerp(beachShelfHeight, waterline, Smooth01(InvLerp(-18f, 0f, s)));
            }
            h = Mathf.Min(h, shelf);
        }

        if (s > 0f)
        {
            float t = Smooth01(InvLerp(0f, Mathf.Max(4f, seaDropWidth), s));
            h = Mathf.Min(h, Mathf.Lerp(waterline, 0f, t));
        }

        if (cliff > 0.01f)
        {
            float cut = Smooth01(InvLerp(-30f, 12f, s));
            h = Mathf.Lerp(h, Mathf.Lerp(h, 0f, cut), cliff);
        }

        return h;
    }

    float ApplyMaskCoast(float h, float wx, float wz)
    {
        float v = SampleMask(wx, wz);
        float waterline = seaLevel + 0.55f;
        if (v >= 0.64f)
            return h;

        if (v > 0.5f)
        {
            float t = Smooth01(InvLerp(0.5f, 0.64f, v));
            float shelf = Mathf.Lerp(waterline, Mathf.Min(h, 20f), t);
            return Mathf.Min(h, shelf);
        }

        if (v > 0.4f)
        {
            float t = Smooth01(InvLerp(0.4f, 0.5f, v));
            return Mathf.Lerp(0f, waterline, t);
        }

        return 0f;
    }

    /// <summary>
    /// Raises a steep crown on the summit and dishes a lake out of the top.
    /// The outer falloff ends before the river source, so the channel is not lifted.
    /// </summary>
    void ApplyNaturalMountainSummit()
    {
        float peak = Mathf.Min(mountainHeight, terrainHeight - 10f);
        float sigma = Mathf.Max(80f, mountainFalloff * 0.42f);
        for (int z = 0; z < res; z++)
        {
            float wz = z * cellSize;
            for (int x = 0; x < res; x++)
            {
                float wx = x * cellSize;
                float d = Vector2.Distance(new Vector2(wx, wz), new Vector2(ReservoirCenterX, ReservoirCenterZ));
                if (d > mountainFalloff)
                    continue;
                float angle = Mathf.Atan2(wz - ReservoirCenterZ, wx - ReservoirCenterX);
                float irregular = 1f + 0.18f * Mathf.Sin(angle * 3f + 0.7f) + 0.10f * Mathf.Cos(angle * 5f - 1.2f);
                float effD = Mathf.Max(0f, d - mountainSummitRadius * irregular);
                float falloff = Mathf.Exp(-(effD * effD) / (2f * sigma * sigma));
                float ridge = Ridged(wx * 0.0065f, wz * 0.0065f, 4, 41) * 24f * mountainRidgeStrength * (1f - SmoothRange(0f, 45f, d) * 0.4f);
                float target = Mathf.Lerp(heights[z, x], peak - 12f + ridge, falloff);
                SetHeight(x, z, Mathf.Clamp(Mathf.Max(heights[z, x], target), 0f, terrainHeight - 2f));
            }
        }
        // Gentle thermal-erosion slope-limiting pass on the mountain (excluding cliff sectors)
        float maxStep = Mathf.Tan(mountainMaxSlope * Mathf.Deg2Rad) * cellSize;
        for (int iter = 0; iter < 4; iter++)
        {
            for (int z = 1; z < res - 1; z++)
            {
                float wz = z * cellSize;
                for (int x = 1; x < res - 1; x++)
                {
                    float wx = x * cellSize;
                    if (Vector2.Distance(new Vector2(wx, wz), new Vector2(ReservoirCenterX, ReservoirCenterZ)) > mountainFalloff)
                        continue;
                    if (CliffSectorAmount(wx, wz) > 0.35f)
                        continue;
                    float h = heights[z, x];
                    float nMax = Mathf.Max(Mathf.Max(heights[z, x - 1], heights[z, x + 1]),
                                           Mathf.Max(heights[z - 1, x], heights[z + 1, x]));
                    float nMin = Mathf.Min(Mathf.Min(heights[z, x - 1], heights[z, x + 1]),
                                           Mathf.Min(heights[z - 1, x], heights[z + 1, x]));
                    if (h - nMin > maxStep)
                        heights[z, x] = nMin + maxStep;
                    else if (nMax - h > maxStep)
                        heights[z, x] = nMax - maxStep;
                }
            }
        }
        log.Add(string.Format(CultureInfo.InvariantCulture,
            "Natural mountain summit: peak {0:0.0} m, summit radius {1:0.0} m, falloff {2:0} m, max slope {3:0} deg.",
            peak, mountainSummitRadius, mountainFalloff, mountainMaxSlope));
    }

    void ApplyMountainReservoir()
    {
        float rim = mountainHeight;
        reservoirFloorHeight = rim - 42f;
        reservoirWaterLevel = reservoirFloorHeight + 24f;

        for (int z = 0; z < res; z++)
        {
            float wz = z * cellSize;
            for (int x = 0; x < res; x++)
            {
                float wx = x * cellSize;
                float distance = Vector2.Distance(new Vector2(wx, wz), new Vector2(ReservoirCenterX, ReservoirCenterZ));
                if (distance >= ReservoirOuterRadius)
                    continue;

                float existing = heights[z, x];
                float target;
                if (distance <= ReservoirFloorRadius)
                {
                    float ripple = Fbm(wx * 0.08f, wz * 0.08f, 2, 811) - 0.5f;
                    target = reservoirFloorHeight + ripple * 1.6f;
                }
                else if (distance <= ReservoirRimRadius)
                {
                    float t = Smooth01((distance - ReservoirFloorRadius) / (ReservoirRimRadius - ReservoirFloorRadius));
                    target = Mathf.Lerp(reservoirFloorHeight, rim, t);
                }
                else
                {
                    float t = Smooth01((distance - ReservoirRimRadius) / (ReservoirOuterRadius - ReservoirRimRadius));
                    target = Mathf.Lerp(rim, existing, t);
                    target = Mathf.Max(target, existing);
                }

                Vector2 toSource = new Vector2(760f - ReservoirCenterX, 1452f - ReservoirCenterZ).normalized;
                Vector2 rel = new Vector2(wx - ReservoirCenterX, wz - ReservoirCenterZ);
                float along = Vector2.Dot(rel, toSource);
                float perp = Mathf.Abs(rel.x * (-toSource.y) + rel.y * toSource.x);
                if (along > ReservoirFloorRadius * 0.6f && perp < 11f && distance <= ReservoirOuterRadius)
                {
                    float notchW = 1f - SmoothRange(3.5f, 11f, perp);
                    float spillTarget = Mathf.Lerp(reservoirWaterLevel - 1.4f, FinalHeight(760f, 1452f), SmoothRange(ReservoirRimRadius - 6f, ReservoirOuterRadius, distance));
                    target = Mathf.Lerp(target, Mathf.Min(target, spillTarget), notchW * 0.92f);
                }
                SetHeight(x, z, Mathf.Clamp(target, 0f, terrainHeight - 1f));
            }
        }

        log.Add(string.Format(CultureInfo.InvariantCulture,
            "Mountain reservoir: rim {0:0.0} m, floor {1:0.0} m, water {2:0.0} m, rim radius {3:0} m at ({4:0}, {5:0}).",
            rim, reservoirFloorHeight, reservoirWaterLevel, ReservoirRimRadius, ReservoirCenterX, ReservoirCenterZ));
    }

    bool InsideReservoir(float wx, float wz, float extraRadius = 0f)
    {
        if (reservoirWaterLevel <= 1f)
            return false;
        float distance = Vector2.Distance(new Vector2(wx, wz), new Vector2(ReservoirCenterX, ReservoirCenterZ));
        if (distance > ReservoirRimRadius + extraRadius)
            return false;
        return HeightAt(wx, wz) < reservoirWaterLevel + 0.35f || distance < ReservoirFloorRadius + 6f;
    }

    // ------------------------------------------------------------------
    // Pads
    // ------------------------------------------------------------------
    void ApplyPads()
    {
        for (int z = 0; z < res; z++)
        {
            float wz = z * cellSize;
            for (int x = 0; x < res; x++)
            {
                float wx = x * cellSize;
                float bestMask;
                PadSpec pad = PadAt(wx, wz, out bestMask);
                if (pad == null || bestMask <= 0.0001f)
                    continue;

                float m = Smooth01(bestMask);
                SetHeight(x, z, Mathf.Lerp(heights[z, x], pad.height, m));
            }
        }
    }

    // ------------------------------------------------------------------
    // Paths
    // ------------------------------------------------------------------
    void BuildPaths()
    {
        pathDist = new float[res * res];
        pathTarget = new float[res * res];
        pathHalf = new float[res * res];
        for (int i = 0; i < pathDist.Length; i++)
        {
            pathDist[i] = 100000f;
            pathTarget[i] = 0f;
            pathHalf[i] = 0f;
        }

        // Paths are the final terrain edit: build each grade-clamped profile from the
        // current heights (after pads, river and lagoon), write it into the corridor,
        // then polish the written surface until the as-built grade is inside the limit.
        for (int p = 0; p < paths.Count; p++)
        {
            var path = paths[p];
            List<Vector2> pts;
            List<float> hs;
            ResamplePath(path.points, 5f, out pts, out hs);
            if (pts.Count < 2)
                continue;

            for (int i = 0; i < hs.Count; i++)
                hs[i] = HeightAt(pts[i].x, pts[i].y);

            hs[0] = EndpointHeight(path.points[0], hs[0]);
            hs[hs.Count - 1] = EndpointHeight(path.points[path.points.Length - 1], hs[hs.Count - 1]);

            var pinned = new bool[pts.Count];
            SmoothProfile(hs, 2);
            SnapPathToPads(pts, hs, pinned);
            // Design to 85% of the limit so the as-built surface, bilinear sampling and
            // corridor blending keep a margin. Pinned pad samples stay at their pad height.
            float designGrade = path.maxGrade * 0.85f;
            ClampGrades(pts, hs, designGrade, pinned);

            for (int iter = 0; iter < 4; iter++)
            {
                for (int i = 0; i < pts.Count - 1; i++)
                    StampPathSegment(pts[i], hs[i], pts[i + 1], hs[i + 1], path.width);

                ApplyPathTargets();

                for (int i = 0; i < hs.Count; i++)
                    hs[i] = HeightAt(pts[i].x, pts[i].y);
                SmoothProfile(hs, 1);
                SnapPathToPads(pts, hs, pinned);
                ClampGrades(pts, hs, designGrade, pinned);
            }

            // Leave the final nearest-segment targets in place for alphamap painting.
            for (int i = 0; i < pts.Count - 1; i++)
                StampPathSegment(pts[i], hs[i], pts[i + 1], hs[i + 1], path.width);

            EditorUtility.DisplayProgressBar("Island", "Grading " + path.name, 0.38f + 0.03f * (p + 1) / paths.Count);
        }

        ApplyPathTargets();
    }

    float EndpointHeight(Vector2 point, float fallback)
    {
        for (int i = 0; i < pads.Count; i++)
        {
            var pad = pads[i];
            float m;
            PadMaskAt(pad, point.x, point.y, out m);
            if (m > 0.9f)
                return pad.height;
        }
        return fallback;
    }

    void SnapPathToPads(List<Vector2> pts, List<float> hs, bool[] pinned)
    {
        for (int i = 0; i < pts.Count; i++)
        {
            for (int p = 0; p < pads.Count; p++)
            {
                float m;
                PadMaskAt(pads[p], pts[i].x, pts[i].y, out m);
                if (m > 0.9f)
                {
                    hs[i] = pads[p].height;
                    pinned[i] = true;
                    break;
                }
            }
        }
    }

    void SmoothProfile(List<float> values, int radius)
    {
        if (values.Count < 3 || radius <= 0)
            return;
        var copy = new float[values.Count];
        for (int i = 0; i < values.Count; i++)
        {
            float sum = 0f;
            int n = 0;
            for (int k = -radius; k <= radius; k++)
            {
                int idx = Mathf.Clamp(i + k, 0, values.Count - 1);
                sum += values[idx];
                n++;
            }
            copy[i] = sum / n;
        }
        for (int i = 0; i < values.Count; i++)
            values[i] = copy[i];
    }

    void ApplyPathTargets()
    {
        for (int z = 0; z < res; z++)
        {
            float wz = z * cellSize;
            for (int x = 0; x < res; x++)
            {
                int i = z * res + x;
                float d = pathDist[i];
                if (d > 20f)
                    continue;
                float halfWidth = pathHalf[i];
                float m = 1f - SmoothRange(halfWidth * 0.8f, halfWidth + 5f, d);
                if (m <= 0.0001f)
                    continue;

                // Keep pad cores dead flat. They are already at their target height.
                float wx = x * cellSize;
                m *= 1f - PadCoreMask(wx, wz, 1.5f);
                if (m <= 0.0001f)
                    continue;

                SetHeight(x, z, Mathf.Lerp(heights[z, x], pathTarget[i], m));
            }
        }
    }

    void ResamplePath(Vector2[] points, float step, out List<Vector2> pts, out List<float> hs)
    {
        pts = new List<Vector2>(512);
        hs = new List<float>(512);
        if (points == null || points.Length < 2)
            return;

        pts.Add(points[0]);
        hs.Add(0f);

        for (int i = 0; i < points.Length - 1; i++)
        {
            Vector2 a = points[i];
            Vector2 b = points[i + 1];
            float segLen = Vector2.Distance(a, b);
            int steps = Mathf.Max(1, Mathf.CeilToInt(segLen / step));
            for (int s = 1; s <= steps; s++)
            {
                pts.Add(Vector2.Lerp(a, b, s / (float)steps));
                hs.Add(0f);
            }
        }
    }

    void ClampGrades(List<Vector2> pts, List<float> hs, float maxGradeDeg, bool[] pinned)
    {
        if (pts.Count < 2)
            return;

        float maxTan = Mathf.Tan(Mathf.Clamp(maxGradeDeg, 1f, 60f) * Mathf.Deg2Rad);
        int n = pts.Count;

        for (int iter = 0; iter < 200; iter++)
        {
            for (int i = 1; i < n; i++)
            {
                if (pinned != null && pinned[i])
                    continue;
                float maxDrop = maxTan * Vector2.Distance(pts[i - 1], pts[i]) + 0.001f;
                hs[i] = Mathf.Clamp(hs[i], hs[i - 1] - maxDrop, hs[i - 1] + maxDrop);
            }
            for (int i = n - 2; i >= 0; i--)
            {
                if (pinned != null && pinned[i])
                    continue;
                float maxDrop = maxTan * Vector2.Distance(pts[i], pts[i + 1]) + 0.001f;
                hs[i] = Mathf.Clamp(hs[i], hs[i + 1] - maxDrop, hs[i + 1] + maxDrop);
            }
        }
    }

    void StampPathSegment(Vector2 a, float ha, Vector2 b, float hb, float width)
    {
        StampSegment(a, ha, b, hb, width * 0.5f, 6f, pathDist, pathTarget, pathHalf, null);
    }

    void StampSegment(Vector2 a, float ha, Vector2 b, float hb, float halfWidth, float influenceExtra,
                      float[] dist, float[] target, float[] half, float[] extra,
                      float[] waterTarget = null, float wa = 0f, float wb = 0f)
    {
        Vector2 ab = b - a;
        float lenSq = ab.sqrMagnitude;
        float influence = halfWidth + influenceExtra;

        float minX = Mathf.Min(a.x, b.x) - influence;
        float maxX = Mathf.Max(a.x, b.x) + influence;
        float minZ = Mathf.Min(a.y, b.y) - influence;
        float maxZ = Mathf.Max(a.y, b.y) + influence;

        int x0 = Mathf.Clamp(Mathf.FloorToInt(minX / cellSize) - 1, 0, res - 1);
        int x1 = Mathf.Clamp(Mathf.CeilToInt(maxX / cellSize) + 1, 0, res - 1);
        int z0 = Mathf.Clamp(Mathf.FloorToInt(minZ / cellSize) - 1, 0, res - 1);
        int z1 = Mathf.Clamp(Mathf.CeilToInt(maxZ / cellSize) + 1, 0, res - 1);

        for (int z = z0; z <= z1; z++)
        {
            float wz = z * cellSize;
            for (int x = x0; x <= x1; x++)
            {
                float wx = x * cellSize;
                Vector2 p = new Vector2(wx, wz);
                float t = lenSq > 0.000001f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq) : 0f;
                Vector2 q = a + ab * t;
                float d = Vector2.Distance(p, q);
                if (d > influence)
                    continue;

                int i = z * res + x;
                if (d >= dist[i])
                    continue;

                dist[i] = d;
                target[i] = Mathf.Lerp(ha, hb, t);
                half[i] = halfWidth;
                if (waterTarget != null)
                    waterTarget[i] = Mathf.Lerp(wa, wb, t);
                if (extra != null)
                    extra[i] = t;
            }
        }
    }

    // ------------------------------------------------------------------
    // River (carved after the pads so the ford stays shallow)
    // ------------------------------------------------------------------
    void CarveRiver()
    {
        riverDist = new float[res * res];
        riverBed = new float[res * res];
        riverWater = new float[res * res];
        riverHalf = new float[res * res];
        for (int i = 0; i < riverDist.Length; i++)
        {
            riverDist[i] = 100000f;
            riverBed[i] = 0f;
            riverWater[i] = 0f;
            riverHalf[i] = 0f;
        }

        var pts = new List<Vector2>();
        var width = new List<float>();
        var depth = new List<float>();

        // Resample the river polyline, interpolating width/depth per point.
        for (int i = 0; i < river.Count - 1; i++)
        {
            Vector2 a = river[i].p;
            Vector2 b = river[i + 1].p;
            float len = Vector2.Distance(a, b);
            int steps = Mathf.Max(1, Mathf.CeilToInt(len / 4f));
            for (int s = 0; s < steps; s++)
            {
                float t = s / (float)steps;
                pts.Add(Vector2.Lerp(a, b, t));
                width.Add(Mathf.Lerp(river[i].width, river[i + 1].width, t));
                depth.Add(Mathf.Lerp(river[i].depth, river[i + 1].depth, t));
            }
        }
        pts.Add(river[river.Count - 1].p);
        width.Add(river[river.Count - 1].width);
        depth.Add(river[river.Count - 1].depth);

        var cumulativeDistance = new float[pts.Count];        for (int i = 1; i < pts.Count; i++)
            cumulativeDistance[i] = cumulativeDistance[i - 1] + Vector2.Distance(pts[i - 1], pts[i]);
        float totalRiverLength = cumulativeDistance[cumulativeDistance.Length - 1];
        float waterfallDistance = totalRiverLength * 0.60f;
        float deepPoolDistance = totalRiverLength * 0.68f;
        riverWaterfallIndex = FindNearestDistanceIndex(cumulativeDistance, waterfallDistance);
        riverDeepPoolIndex = FindNearestDistanceIndex(cumulativeDistance, deepPoolDistance);
        for (int i = 0; i < pts.Count; i++)
        {
            float poolBlend = 1f - SmoothRange(28f, 82f, Mathf.Abs(cumulativeDistance[i] - deepPoolDistance));
            width[i] *= 1f + 0.55f * poolBlend;
            depth[i] = Mathf.Lerp(depth[i], deepPoolDepth, poolBlend);
        }

        // Water surface follows the ground, then is forced downhill.
        var water = new List<float>(pts.Count);
        for (int i = 0; i < pts.Count; i++)
            water.Add(HeightAt(pts[i].x, pts[i].y) - 0.22f);

        for (int i = 1; i < water.Count; i++)
        {
            float maxDrop = 0.03f;
            water[i] = Mathf.Min(water[i], water[i - 1] - maxDrop);
        }
        SmoothList(water, 3);
        for (int i = 1; i < water.Count; i++)
            water[i] = Mathf.Min(water[i], water[i - 1] - 0.006f);

        int last = water.Count - 1;
        water[last] = seaLevel + 0.05f;
        for (int i = last - 1; i >= Mathf.Max(0, last - 8); i--)
            water[i] = Mathf.Lerp(water[i], water[last], (last - i) / 9f);
        for (int i = 0; i < water.Count; i++)
            water[i] = Mathf.Max(water[i], seaLevel + 0.03f);

        // The ford pad is deliberately not carved, so a water surface that follows the
        // pre-carve ground would be buried under the flat pad. Raise the water to a thin
        // film over the pad and slope it into the upstream/downstream channel.
        PadSpec fordPad = null;
        for (int p = 0; p < pads.Count; p++)
        {
            if (pads[p].name == "RiverFord_FoodBunker")
            {
                fordPad = pads[p];
                break;
            }
        }

        int fordIndex = 0;
        if (fordPad != null)
        {
            Vector2 ford = new Vector2(fordPad.x, fordPad.z);
            float best = float.MaxValue;
            for (int i = 0; i < pts.Count; i++)
            {
                float dd = Vector2.Distance(pts[i], ford);
                if (dd < best)
                {
                    best = dd;
                    fordIndex = i;
                }
            }

            var cumulative = new float[pts.Count];
            for (int i = 1; i < pts.Count; i++)
                cumulative[i] = cumulative[i - 1] + Vector2.Distance(pts[i - 1], pts[i]);

            // A thin sheet over the uncarved pad core. The pad is only 2.5 cm above
            // the water, so the ford stays shallow and does not float above its banks.
            float fordWater = fordPad.height + 0.025f;
            float coreEnd = fordPad.radius + 2f;
            for (int i = 0; i < pts.Count; i++)
            {
                float along = Mathf.Abs(cumulative[i] - cumulative[fordIndex]);
                float fordPool = 1f - SmoothRange(coreEnd, coreEnd + 8f, along);
                water[i] = Mathf.Lerp(water[i], Mathf.Max(water[i], fordWater), fordPool);
            }
        }

        riverWaterfallIndex = Mathf.Clamp(riverWaterfallIndex, 1, water.Count - 2);
        float waterfallTop = water[riverWaterfallIndex - 1];
        float waterfallFloor = seaLevel + 0.12f;
        float waterfallBottom = Mathf.Max(waterfallFloor,
            Mathf.Min(water[riverWaterfallIndex], waterfallTop - waterfallDrop));
        float downstreamOffset = waterfallBottom - water[riverWaterfallIndex];
        for (int i = riverWaterfallIndex; i < water.Count; i++)
            water[i] = Mathf.Max(waterfallFloor, water[i] + downstreamOffset);
        water[water.Count - 1] = seaLevel + 0.05f;

        for (int i = 0; i < pts.Count - 1; i++)
        {
            float hw = width[i] * 0.5f;
            StampSegment(pts[i], water[i] - depth[i], pts[i + 1], water[i + 1] - depth[i + 1],
                hw, 9f, riverDist, riverBed, riverHalf, null, riverWater, water[i], water[i + 1]);
        }

        for (int z = 0; z < res; z++)
        {
            for (int x = 0; x < res; x++)
            {
                int i = z * res + x;
                float d = riverDist[i];
                float hw = Mathf.Max(0.5f, riverHalf[i]);
                if (d > hw + 9f)
                    continue;

                float wx = x * cellSize;
                float wz = z * cellSize;
                float waterLevel = riverWater[i];
                float bed = riverBed[i];
                float centerDepth = Mathf.Max(0.08f, waterLevel - bed);
                float edgeDepth = Mathf.Max(0.06f, centerDepth * 0.32f);

                // Deeper centre, shallow gravel edge, then a smooth 9 m bank blend.
                float nd = Mathf.Clamp01(d / hw);
                float inner = 1f - SmoothRange(0.20f, 0.95f, nd);
                float target = Mathf.Lerp(waterLevel - edgeDepth, bed, inner);
                float bank = 1f - SmoothRange(hw * 0.92f, hw + 9f, d);
                // Never cut the river channel through a pad core (the ford pad in particular).
                float m = bank * (1f - PadCoreMask(wx, wz, 4f));
                if (m <= 0.0001f)
                    continue;

                float existing = heights[z, x];
                if (target >= existing)
                    continue;
                SetHeight(x, z, Mathf.Lerp(existing, target, m));
            }
        }

        riverSurfacePoints = pts;
        riverSurfaceWater = water;
        riverSurfaceWidth = width;

        float actualWaterfallDrop = water[riverWaterfallIndex - 1] - water[riverWaterfallIndex];
        log.Add(string.Format(CultureInfo.InvariantCulture,
            "River: {0} samples, mouth water {1:0.00} m (sea level + {2:0.00} m), ford width {3:0} m / depth {4:0.00} m, two wading reaches at {5:0.00} m depth, waterfall drop {6:0.00} m, deep pool depth {7:0.00} m.",
            pts.Count, water[water.Count - 1], water[water.Count - 1] - seaLevel, fordWidth, fordDepth, riverWadingDepth, actualWaterfallDrop, deepPoolDepth));
    }

    void SmoothList(List<float> values, int radius)
    {
        if (values.Count < 3)
            return;
        var copy = new float[values.Count];
        for (int i = 0; i < values.Count; i++)
        {
            float sum = 0f;
            int n = 0;
            for (int k = -radius; k <= radius; k++)
            {
                int idx = Mathf.Clamp(i + k, 0, values.Count - 1);
                sum += values[idx];
                n++;
            }
            copy[i] = sum / n;
        }
        for (int i = 0; i < values.Count; i++)
            values[i] = copy[i];
    }

    // ------------------------------------------------------------------
    // Lagoon + outlet channel
    // ------------------------------------------------------------------
    void CarveLagoon()
    {
        for (int z = 0; z < res; z++)
        {
            float wz = z * cellSize;
            for (int x = 0; x < res; x++)
            {
                float wx = x * cellSize;
                float basin = LagoonMask(wx, wz, 150f);
                float channel = SegmentMask(wx, wz, new Vector2(1790f, 1245f), new Vector2(1955f, 1272f), 46f);

                float m = Mathf.Max(basin, channel);
                if (m <= 0.001f)
                    continue;

                // Keep the lagoon out of every pad core and give SecondCrashField an
                // extra 30 m buffer so its approach and pad never get carved.
                float exclude = PadCoreMask(wx, wz, 12f);
                float secondCrash = Vector2.Distance(new Vector2(wx, wz), new Vector2(1650f, 1050f)) - 40f;
                exclude = Mathf.Max(exclude, 1f - SmoothRange(0f, 30f, secondCrash));
                m *= 1f - exclude;
                if (m <= 0.001f)
                    continue;

                float target = Mathf.Lerp(12f, lagoonFloor, Smooth01(basin));
                if (channel > basin)
                    target = Mathf.Lerp(12f, lagoonFloor, Smooth01(channel));
                SetHeight(x, z, Mathf.Lerp(heights[z, x], target, Smooth01(m)));
            }
        }

        log.Add("Lagoon carved at (1700, 1250), floor " + lagoonFloor.ToString("0.0", CultureInfo.InvariantCulture) + " m.");
    }

    float SegmentMask(float wx, float wz, Vector2 a, Vector2 b, float halfWidth)
    {
        Vector2 p = new Vector2(wx, wz);
        Vector2 ab = b - a;
        float t = ab.sqrMagnitude > 0.000001f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
        float d = Vector2.Distance(p, a + ab * t);
        return 1f - SmoothRange(halfWidth * 0.35f, halfWidth, d);
    }

    // ------------------------------------------------------------------
    // Layers + TerrainData + Terrain object
    // ------------------------------------------------------------------
    void CreateTerrainAssets()
    {
        EnsureFolder(TerrainFolder);
        EnsureFolder(LayerFolder);
        EnsureFolder(MatFolder);

        var layers = new TerrainLayer[LayerDefs.Length];
        for (int i = 0; i < LayerDefs.Length; i++)
            layers[i] = EnsureTerrainLayer(LayerDefs[i]);

        terrainData = new TerrainData();
        terrainData.heightmapResolution = res;
        terrainData.size = new Vector3(terrainSize, terrainHeight, terrainSize);
        terrainData.alphamapResolution = alphamapRes;
        terrainData.baseMapResolution = 1024;
        terrainData.SetDetailResolution(detailRes, 16);

        // Create the asset before assigning terrain layers so Unity serialises the TerrainData with
        // its layer list already in place. Assigning layers first can trigger the "TerrainData was
        // loaded without its alpha map textures" warning and risk falling back to layer 0.
        AssetDatabase.DeleteAsset(TerrainDataPath);
        AssetDatabase.CreateAsset(terrainData, TerrainDataPath);

        terrainData.terrainLayers = layers;
        terrainData.SetHeights(0, 0, NormalizedHeights());

        root = new GameObject(RootName).transform;

        // Scene ownership marker. A later Generate refuses any existing scene that lacks it.
        var sceneMarker = new GameObject(SceneMarkerName);
        sceneMarker.hideFlags = HideFlags.HideInHierarchy;

        var terrainGo = Terrain.CreateTerrainGameObject(terrainData);
        terrainGo.name = "IslandTerrain";
        terrainGo.transform.SetParent(root, false);
        terrainGo.transform.position = Vector3.zero;

        terrain = terrainGo.GetComponent<Terrain>();
        terrain.drawHeightmap = true;
        terrain.heightmapPixelError = 8f;
        terrain.basemapDistance = 1400f;
        terrain.drawInstanced = true;
        terrain.drawTreesAndFoliage = true;
        terrain.treeDistance = 600f;
        terrain.treeBillboardDistance = 200f;
        terrain.treeCrossFadeLength = 20f;
        terrain.treeMaximumFullLODCount = 500;
        terrain.detailObjectDistance = detailViewDistance;
        // The visible-instance budget is converted into a 0-1 density fraction after painting.
        terrain.detailObjectDensity = 1f;
        terrain.ignoreQualitySettings = true;

        var shader = Shader.Find("Universal Render Pipeline/Terrain/Lit");
        if (shader != null)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(TerrainFolder + "/IslandTerrainLit.mat");
            if (mat == null)
            {
                mat = new Material(shader) { name = "IslandTerrainLit" };
                AssetDatabase.CreateAsset(mat, TerrainFolder + "/IslandTerrainLit.mat");
            }
            // Match the demo's TerrainLit.mat: GPU instancing plus the instanced per-pixel normal
            // keyword, so the terrain material renders like the reference URP terrain.
            mat.enableInstancing = true;
            mat.EnableKeyword("_TERRAIN_INSTANCED_PERPIXEL_NORMAL");
            EditorUtility.SetDirty(mat);
            terrain.materialTemplate = mat;
        }
        else
        {
            warnings.Add("URP Terrain/Lit shader not found - the terrain will use Unity's default material.");
        }

        log.Add(string.Format(CultureInfo.InvariantCulture,
            "Terrain: {0:0} x {0:0} m, height {1:0} m, heightmap {2}, alphamap {3}, detail {4}, sea level {5:0} m.",
            terrainSize, terrainHeight, res, alphamapRes, detailRes, seaLevel));
    }

    float[,] NormalizedHeights()
    {
        var normalized = new float[res, res];
        for (int z = 0; z < res; z++)
        {
            for (int x = 0; x < res; x++)
            {
                float height = heights[z, x];
                if (float.IsNaN(height) || float.IsInfinity(height))
                    throw new InvalidOperationException("Non-finite terrain height at sample (" + x + ", " + z + ").");
                normalized[z, x] = Mathf.Clamp01(height / terrainHeight);
            }
        }
        return normalized;
    }

    TerrainLayer EnsureTerrainLayer(LayerDef def)
    {
        string path = LayerFolder + "/" + def.name + ".terrainlayer";
        var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
        if (layer == null)
        {
            layer = new TerrainLayer { name = def.name };
            AssetDatabase.CreateAsset(layer, path);
        }

        var src = AssetDatabase.LoadAssetAtPath<TerrainLayer>(def.source);
        if (src != null && src.diffuseTexture != null)
        {
            layer.diffuseTexture = src.diffuseTexture;
            layer.normalMapTexture = src.normalMapTexture;
            layer.maskMapTexture = src.maskMapTexture;
            layer.tileSize = src.tileSize;
            layer.tileOffset = src.tileOffset;
            layer.normalScale = src.normalScale;
            layer.metallic = src.metallic;
            layer.smoothness = src.smoothness;
            layer.specular = src.specular;
            layer.diffuseRemapMin = src.diffuseRemapMin;
            layer.diffuseRemapMax = src.diffuseRemapMax;
            layer.maskMapRemapMin = src.maskMapRemapMin;
            layer.maskMapRemapMax = src.maskMapRemapMax;

            // Soil and the beach sands are remapped. Black sand and pebble sources are
            // lifted into a white-sand and damp-sand range; soil becomes sunlit earth.
            if (def.lightSoil || def.remapDiffuse)
            {
                layer.diffuseRemapMin = new Vector4(def.remapMin.r, def.remapMin.g, def.remapMin.b, 0f);
                layer.diffuseRemapMax = new Vector4(def.remapMax.r, def.remapMax.g, def.remapMax.b, 1f);
            }
            if (def.name == "Sand")
            {
                layer.metallic = 0f;
                layer.smoothness = 0.16f;
            }
            else if (def.name == "WetSand")
            {
                layer.metallic = 0f;
                layer.smoothness = 0.28f;
            }
        }
        else
        {
            layer.diffuseTexture = EnsureSolidTexture(def.name, def.fallback);
            layer.tileSize = new Vector2(20f, 20f);
            warnings.Add("Terrain texture missing for layer '" + def.name + "' - using a flat placeholder colour.");
        }

        EditorUtility.SetDirty(layer);
        return layer;
    }

    Texture2D EnsureSolidTexture(string layerName, Color color)
    {
        string path = TexFolder + "/Layer_" + layerName + ".png";
        var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (existing != null)
            return existing;

        EnsureFolder(TexFolder);
        var tex = new Texture2D(8, 8, TextureFormat.RGBA32, false);
        var pixels = new Color32[64];
        Color32 c = color;
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = c;
        tex.SetPixels32(pixels);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);

        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    // ------------------------------------------------------------------
    // Terrain layer painting
    // ------------------------------------------------------------------
    readonly float[] weights = new float[LayerDefs.Length];

    void PaintAlphamaps()
    {
        int w = terrainData.alphamapWidth;
        int h = terrainData.alphamapHeight;
        var map = new float[h, w, LayerDefs.Length];
        layerCellTotal = (long)w * h;
        landCellTotal = 0;
        landCellsBeyondWetBand = 0;
        wetSandFarViolations = 0;
        int overlapCells = 0;
        Array.Clear(layerLandDominantCells, 0, layerLandDominantCells.Length);

        for (int z = 0; z < h; z++)
        {
            float wz = (z + 0.5f) / h * terrainSize;
            for (int x = 0; x < w; x++)
            {
                float wx = (x + 0.5f) / w * terrainSize;
                float cellHeight = HeightAt(wx, wz);
                LayerWeights(wx, wz);
                if (layerOverlapCollapsed)
                    overlapCells++;
                float sum = 0f;
                int dominant = 0;
                for (int l = 0; l < LayerDefs.Length; l++)
                {
                    float weight = weights[l];
                    if (float.IsNaN(weight) || float.IsInfinity(weight) || weight < 0f)
                        throw new InvalidOperationException("Invalid alphamap weight for " + LayerDefs[l].name + " at cell (" + x + ", " + z + ").");
                    map[z, x, l] = weight;
                    layerWeightSums[l] += weight;
                    sum += weight;
                    if (weight > 0.001f)
                        layerWeightedCells[l]++;
                    if (weight > weights[dominant])
                        dominant = l;
                }
                if (Mathf.Abs(sum - 1f) > 0.001f)
                    throw new InvalidOperationException("Alphamap weights do not sum to 1 at cell (" + x + ", " + z + "): " + sum.ToString("0.0000", CultureInfo.InvariantCulture));
                layerDominantCells[dominant]++;

                if (cellHeight > seaLevel)
                {
                    landCellTotal++;
                    layerLandDominantCells[dominant]++;
                    for (int l = 0; l < LayerDefs.Length; l++)
                        layerLandWeightSums[l] += weights[l];
                    if (-CoastDistance(wx, wz) > 30f)
                    {
                        landCellsBeyondWetBand++;
                        if (weights[1] > 0.1f)
                            wetSandFarViolations++;
                    }
                }
            }

            if ((z & 63) == 0)
                EditorUtility.DisplayProgressBar("Island", "Painting terrain layers", 0.46f + 0.1f * z / h);
        }

        terrainData.SetAlphamaps(0, 0, map);
        EditorUtility.SetDirty(terrainData);
        AssetDatabase.SaveAssets();
        log.Add("Alphamaps painted at " + w + "x" + h + " with " + LayerDefs.Length + " layers; weights sum to 1 per cell.");
        log.Add("Layer overlap resolve: " + overlapCells + " cells had more than 4 overlapping layers and were compacted to the strongest 4.");
        if (overlapCells > 0)
            log.Add("Beach sand is remapped to white; wet sand is a damp off-white strip at the waterline.");
    }

    void LayerWeights(float wx, float wz)
    {
        float height = HeightAt(wx, wz);
        float slope = SlopeDegrees(wx, wz);

        int ix = Mathf.Clamp(Mathf.RoundToInt(wx / cellSize), 0, res - 1);
        int iz = Mathf.Clamp(Mathf.RoundToInt(wz / cellSize), 0, res - 1);
        int idx = iz * res + ix;

        float pathDistance = pathDist != null && pathDist.Length > idx ? pathDist[idx] : 100000f;
        float pathHalfWidth = pathHalf != null && pathHalf.Length > idx ? pathHalf[idx] : 0f;
        float riverDistance = riverDist != null && riverDist.Length > idx ? riverDist[idx] : 100000f;
        float riverHalfWidth = riverHalf != null && riverHalf.Length > idx ? riverHalf[idx] : 0f;

        float swamp = SwampMask(wx, wz);
        float moisture = 0.5f + 0.5f * Fbm(wx * 0.006f, wz * 0.006f, 3, 77);
        float forestCover = ForestDensityMask(wx, wz);
        float nearRiver = riverHalfWidth > 0.01f
            ? 1f - SmoothRange(riverHalfWidth + 4f, riverHalfWidth + 28f, riverDistance)
            : 0f;

        // Occasional gravel/rock shelves just above the waterline. The noise masks keep
        // them patchy instead of painting a uniform strip along the whole river.
        float riverBankDirt = 0f;
        float riverBankRock = 0f;
        if (riverHalfWidth > 0.01f)
        {
            float hw = riverHalfWidth;
            float edgeBand = SmoothRange(hw * 0.55f, hw * 0.92f, riverDistance) *
                             (1f - SmoothRange(hw + 1.5f, hw + 6.5f, riverDistance));
            float gravel = SmoothRange(0.42f, 0.72f, Fbm(wx * 0.085f, wz * 0.085f, 2, 913));
            float rocky = SmoothRange(0.50f, 0.80f, Fbm(wx * 0.110f + 17f, wz * 0.110f - 9f, 2, 929));
            riverBankDirt = edgeBand * (0.30f + 0.55f * gravel);
            riverBankRock = edgeBand * rocky * 0.65f;
        }

        float greenRiverBank = riverHalfWidth > 0.01f
            ? SmoothRange(riverHalfWidth + 1f, riverHalfWidth + 5f, riverDistance) *
              (1f - SmoothRange(riverHalfWidth + 18f, riverHalfWidth + 36f, riverDistance))
            : 0f;
        riverBankDirt *= 1f - greenRiverBank * 0.85f;
        riverBankRock *= 1f - greenRiverBank * 0.65f;
        float altitudeRock = SmoothRange(mountainHeight - 62f, mountainHeight - 22f, height);
        float reservoirRock = 0f;
        float reservoirDistance = Vector2.Distance(new Vector2(wx, wz), new Vector2(ReservoirCenterX, ReservoirCenterZ));
        if (reservoirDistance < ReservoirOuterRadius)
            reservoirRock = 1f - SmoothRange(ReservoirFloorRadius * 0.4f, ReservoirRimRadius, reservoirDistance);
        float rock = Mathf.Max(
            Mathf.Max(SmoothRange(31f, 44f, slope), Mathf.Max(altitudeRock, reservoirRock)),
            riverBankRock);
        float mudRiver = (1f - SmoothRange(riverHalfWidth, riverHalfWidth + 6f, riverDistance)) * 0.55f;
        mudRiver *= 1f - greenRiverBank * 0.7f;
        float mud = Mathf.Max(swamp * 0.95f, mudRiver);
        mud *= 1f - rock * 0.6f;

        // Beach layers are coast-masked, not just height-masked, so low inland basins
        // do not turn into sand. Underwater cells are allowed to remain sand.
        float coast = CoastDistance(wx, wz);
        float inland = -coast;
        bool underwater = height < seaLevel;
        // White sand owns the beach. The blend into grass is a short band so sand and
        // grass do not sit on top of each other across the whole shelf.
        float sandBand = underwater ? 1f : 1f - SmoothRange(beachWidth * 0.78f, beachWidth * 1.05f, inland);
        float wetBand = 1f - SmoothRange(6f, 18f, Mathf.Max(0f, inland));
        float sand = sandBand;
        // WetSand wins the dominant test right at the waterline. Underwater cells stay Sand.
        float wet = underwater ? 0f : wetBand * 1.35f;

        float baseJungle = (1f - sand) * (1f - rock) * SmoothRange(0.32f, 0.78f, moisture * 0.75f + swamp * 0.35f);
        float mossNoise = 0.5f + 0.5f * Fbm(wx * 0.012f + 6f, wz * 0.012f - 11f, 3, seed + 643);
        float mossPatches = Mathf.Max(swamp, nearRiver * (0.32f + 0.28f * SmoothRange(0.25f, 0.8f, moisture)));
        mossPatches *= Mathf.Lerp(0.35f, 1f, SmoothRange(0.3f, 0.78f, mossNoise));
        float jungle = Mathf.Max(baseJungle, (1f - sand) * (1f - rock) * mossPatches * 0.44f);
        float grass = Mathf.Max(0.04f, (1f - sand) * (1f - rock) * (1f - jungle));

        float pathPaint = 1f - SmoothRange(pathHalfWidth * 0.95f, pathHalfWidth + 2.5f, pathDistance);

        // Bare soil is driven by two noise scales: fine ~10 m scuffs and broad ~60 m drifts.
        // Weighting the result toward meadows, clearings and canopy needle litter gives soft,
        // irregular light-brown patches instead of stripes. River banks stay green because the
        // thin damp edge below is much narrower than the green bank override.
        float soilFine = 0.5f + 0.5f * Fbm(wx * 0.095f + 3f, wz * 0.095f - 5f, 2, seed + 661);
        float soilBroad = 0.5f + 0.5f * Fbm(wx * 0.016f - 7f, wz * 0.016f + 9f, 3, seed + 662);
        float soilNoise = soilFine * 0.45f + soilBroad * 0.55f;
        float meadowContext = Mathf.Clamp01(Mathf.Max(ValleyMask(wx, wz) * 1.2f, 1f - ClearingMultiplier(wx, wz)));
        float soilPatch = SmoothRange(0.52f, 0.80f, soilNoise) * Mathf.Lerp(0.35f, 1f, meadowContext);
        float needleLitter = SmoothRange(0.42f, 0.78f, forestCover) * (1f - sand) * 0.18f;
        float campTrampling = (1f - ClearingMultiplier(wx, wz)) * 0.20f;
        float bareSlope = SmoothRange(18f, 30f, slope) * (1f - SmoothRange(30f, 38f, slope)) *
                          (1f - sand) * (1f - rock * 0.8f);
        float dirt = Mathf.Clamp01(
            pathPaint * 1.55f +
            campTrampling +
            soilPatch * 0.85f +
            needleLitter +
            bareSlope * 0.55f +
            riverBankDirt * (1f - riverBankRock));
        // The meadow stays a grass surface. Dirt is a soft patch, not a second full layer.
        if (ValleyMask(wx, wz) > 0.35f)
        {
            dirt = Mathf.Min(dirt, 0.32f);
            jungle *= 0.4f;
        }

        float rest = 1f - dirt;
        float grassTextureNoise = 0.5f + 0.5f * Fbm(wx * 0.018f, wz * 0.018f, 3, 947);
        float mossShare = SmoothRange(0.58f, 0.86f, grassTextureNoise) * (0.18f + 0.22f * moisture);
        float grassAShare = Mathf.Lerp(0.68f, 0.26f, SmoothRange(0.28f, 0.72f, grassTextureNoise));

        weights[0] = sand * rest;
        weights[1] = wet * rest;
        weights[2] = (jungle + grass * mossShare) * rest;
        weights[3] = grass * (1f - mossShare) * grassAShare * rest;
        weights[4] = dirt;
        weights[5] = rock * rest;
        weights[6] = mud * rest;
        weights[7] = grass * (1f - mossShare) * (1f - grassAShare) * rest;

        float riverBankPaint = greenRiverBank * (1f - SmoothRange(0.25f, 0.85f, pathPaint)) *
                               (1f - sand) * (1f - rock);
        if (riverBankPaint > 0f)
        {
            for (int i = 0; i < weights.Length; i++)
                weights[i] *= 1f - riverBankPaint;
            weights[2] += riverBankPaint * 0.16f;
            weights[3] += riverBankPaint * 0.52f;
            weights[7] += riverBankPaint * 0.32f;
        }

        float sum = 0f;
        for (int i = 0; i < weights.Length; i++)
        {
            if (float.IsNaN(weights[i]) || float.IsInfinity(weights[i]) || weights[i] < 0f)
                throw new InvalidOperationException("Invalid terrain layer weight for " + LayerDefs[i].name + " at world position (" + wx + ", " + wz + ").");
            sum += weights[i];
        }

        if (sum < 0.0001f)
        {
            for (int i = 0; i < weights.Length; i++)
                weights[i] = 0f;
            weights[3] = 1f;
            layerOverlapCollapsed = false;
            return;
        }

        for (int i = 0; i < weights.Length; i++)
            weights[i] /= sum;

        // On the open beach, sand and damp sand are the only layers. A grass or dirt
        // remainder here reads as two textures stacked on the same sand.
        float beachShare = weights[0] + weights[1];
        if (beachShare > 0.72f && inland < beachWidth)
        {
            float keep = Mathf.Clamp01((beachShare - 0.72f) / 0.2f);
            for (int i = 2; i < weights.Length; i++)
                weights[i] *= 1f - keep;
            float beachSum = 0f;
            for (int i = 0; i < weights.Length; i++)
                beachSum += weights[i];
            if (beachSum > 0.0001f)
            {
                for (int i = 0; i < weights.Length; i++)
                    weights[i] /= beachSum;
            }
        }

        ResolveLayerOverlaps();
    }

    /// <summary>
    /// URP terrain draws four layers per pass. More than four live weights on one cell
    /// show up as stacked, fighting textures, so anything below 3% or past the strongest
    /// four is dropped and the cell is renormalized.
    /// </summary>
    void ResolveLayerOverlaps()
    {
        layerOverlapCollapsed = false;
        int live = 0;
        for (int i = 0; i < weights.Length; i++)
        {
            if (weights[i] < 0.03f)
                weights[i] = 0f;
            else
                live++;
        }
        layerOverlapCollapsed = live > 4;

        while (live > 4)
        {
            int weakest = -1;
            float weakestWeight = float.MaxValue;
            for (int i = 0; i < weights.Length; i++)
            {
                if (weights[i] > 0f && weights[i] < weakestWeight)
                {
                    weakestWeight = weights[i];
                    weakest = i;
                }
            }
            if (weakest < 0)
                break;
            weights[weakest] = 0f;
            live--;
            layerOverlapCollapsed = true;
        }

        float sum = 0f;
        for (int i = 0; i < weights.Length; i++)
            sum += weights[i];
        if (sum < 0.0001f)
        {
            weights[3] = 1f;
            return;
        }
        for (int i = 0; i < weights.Length; i++)
            weights[i] /= sum;
    }

    // ------------------------------------------------------------------
    // Water
    // ------------------------------------------------------------------
    void CreateWater()
    {
        // Remove the old single flat water material from earlier generator versions.
        if (AssetDatabase.LoadAssetAtPath<Material>(LegacyWaterMatPath) != null)
            AssetDatabase.DeleteAsset(LegacyWaterMatPath);

        var normal = EnsureWaterNormal();
        bool sceneTextures = SupportsWaterSceneTexture(true);
        bool opaqueTexture = SupportsWaterSceneTexture(false);

        var oceanProfile = new WaterProfile
        {
            materialName = "IslandWater_Ocean",
            materialPath = OceanWaterMatPath,
            shallow = new Color(0.12f, 0.34f, 0.31f, 1f),
            deep = new Color(0.015f, 0.055f, 0.09f, 1f),
            depthDistance = 14f,
            flowSpeed = 0.035f,
            flowDirection = new Vector2(0.18f, 1f),
            rippleScale = 2.0f,
            normalStrength = 0.50f,
            waveHeight = 0.18f,
            foamAmount = 0.35f,
            shoreDistance = 1.8f,
            transparency = 0.92f,
            normalTiling = 240f,
            refraction = 0.16f,
            fallbackDepth = 8f,
            bankFoam = 0f,
            specularStrength = 0.85f,
            reflectionStrength = 0.60f,
            reflectionRoughness = 0.22f,
            renderQueue = (int)RenderQueue.Transparent,
        };

        var riverProfile = CreateRiverWaterProfile();

        var lagoonProfile = new WaterProfile
        {
            materialName = "IslandWater_Lagoon",
            materialPath = LagoonWaterMatPath,
            shallow = new Color(0.14f, 0.44f, 0.42f, 1f),
            deep = new Color(0.018f, 0.11f, 0.14f, 1f),
            depthDistance = 9f,
            flowSpeed = 0.012f,
            flowDirection = new Vector2(0.16f, 1f),
            rippleScale = 10f,
            normalStrength = 0.26f,
            waveHeight = 0.018f,
            foamAmount = 0.22f,
            shoreDistance = 1.6f,
            transparency = 0.91f,
            normalTiling = 28f,
            refraction = 0.12f,
            fallbackDepth = 5f,
            bankFoam = 0f,
            specularStrength = 0.80f,
            reflectionStrength = 0.82f,
            reflectionRoughness = 0.18f,
            renderQueue = (int)RenderQueue.Transparent + 5,
        };

        var swampProfile = new WaterProfile
        {
            materialName = "IslandWater_Swamp",
            materialPath = SwampWaterMatPath,
            shallow = new Color(0.08f, 0.13f, 0.07f, 1f),
            deep = new Color(0.02f, 0.035f, 0.025f, 1f),
            depthDistance = 1.4f,
            flowSpeed = 0.008f,
            flowDirection = new Vector2(0.20f, 1f),
            rippleScale = 9f,
            normalStrength = 0.12f,
            waveHeight = 0.006f,
            foamAmount = 0.08f,
            shoreDistance = 0.55f,
            transparency = 0.90f,
            normalTiling = 22f,
            refraction = 0.05f,
            fallbackDepth = 0.6f,
            bankFoam = 0f,
            specularStrength = 0.20f,
            reflectionStrength = 0.55f,
            reflectionRoughness = 0.30f,
            renderQueue = (int)RenderQueue.Transparent,
        };

        var reservoirProfile = new WaterProfile
        {
            materialName = "IslandWater_Reservoir",
            materialPath = ReservoirWaterMatPath,
            shallow = new Color(0.16f, 0.38f, 0.42f, 1f),
            deep = new Color(0.02f, 0.10f, 0.16f, 1f),
            depthDistance = 10f,
            flowSpeed = 0.004f,
            flowDirection = new Vector2(0.05f, 1f),
            rippleScale = 6f,
            normalStrength = 0.12f,
            waveHeight = 0.012f,
            foamAmount = 0.04f,
            shoreDistance = 1.4f,
            transparency = 0.9f,
            normalTiling = 18f,
            refraction = 0.06f,
            fallbackDepth = 12f,
            bankFoam = 0f,
            specularStrength = 0.7f,
            reflectionStrength = 0.82f,
            reflectionRoughness = 0.18f,
            renderQueue = (int)RenderQueue.Transparent + 8,
        };

        Material oceanMaterial = EnsureWaterMaterial(oceanProfile, normal, sceneTextures, opaqueTexture);
        Material riverMaterial = EnsureWaterMaterial(riverProfile, normal, sceneTextures, opaqueTexture);
        Material lagoonMaterial = EnsureWaterMaterial(lagoonProfile, normal, sceneTextures, opaqueTexture);
        Material swampMaterial = EnsureWaterMaterial(swampProfile, normal, sceneTextures, opaqueTexture);
        Material reservoirMaterial = EnsureWaterMaterial(reservoirProfile, normal, sceneTextures, opaqueTexture);

        var ocean = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ocean.name = "Ocean";
        ocean.transform.SetParent(root, false);
        ocean.transform.position = new Vector3(terrainSize * 0.5f, seaLevel, terrainSize * 0.5f);
        ocean.transform.localScale = new Vector3(terrainSize * 1.4f / 10f, 1f, terrainSize * 1.4f / 10f);
        var oceanCollider = ocean.GetComponent<Collider>();
        if (oceanCollider != null)
            UnityEngine.Object.DestroyImmediate(oceanCollider);
        SetupWaterRenderer(ocean, oceanMaterial);

        var swamp = GameObject.CreatePrimitive(PrimitiveType.Plane);
        swamp.name = "SwampWater";
        swamp.transform.SetParent(root, false);
        swamp.transform.position = new Vector3(655f, 19.4f, 640f);
        swamp.transform.localScale = new Vector3(34f, 1f, 34f);
        var swampCollider = swamp.GetComponent<Collider>();
        if (swampCollider != null)
            UnityEngine.Object.DestroyImmediate(swampCollider);
        SetupWaterRenderer(swamp, swampMaterial);

        BuildRiverSurface(riverMaterial);
        BuildLagoonSurface(lagoonMaterial);
        if (summitLakeEnabled)
        {
            BuildReservoirSurface(reservoirMaterial);
            BuildReservoirWaterfall(riverMaterial);
        }
        PlaceRiverBridgeBoulders();

        log.Add("Water: ocean plane at " + seaLevel.ToString("0.0", CultureInfo.InvariantCulture) +
                " m, swamp pond, widened river with waterfall and deep pool, irregular LagoonWater shoreline, summit reservoir. No water colliders.");
    }

    void SetupWaterRenderer(GameObject go, Material material)
    {
        var renderer = go.GetComponent<MeshRenderer>();
        if (renderer == null)
            return;
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    /// <summary>
    /// Reads the active URP asset's scene-texture support through reflection so this
    /// editor assembly does not need a compile-time URP reference (the project's
    /// LastSignal.IslandTools asmdef intentionally has no package references).
    /// </summary>
    static bool SupportsWaterSceneTexture(bool depth)
    {
        var pipeline = GraphicsSettings.currentRenderPipeline;
        if (pipeline == null)
            return false;
        string propertyName = depth ? "supportsCameraDepthTexture" : "supportsCameraOpaqueTexture";
        var property = pipeline.GetType().GetProperty(propertyName);
        if (property == null)
            return false;
        object value = property.GetValue(pipeline, null);
        return value is bool supported && supported;
    }

    Texture2D EnsureWaterNormal()
    {
        var packNormal = AssetDatabase.LoadAssetAtPath<Texture2D>(PackWaterNormalPath);
        if (packNormal != null)
            return packNormal;

        var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(WaterNormalPath);
        if (existing != null)
            return existing;

        EnsureFolder(TexFolder);
        const int size = 256;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, true, true);
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            float v = y / (float)size;
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size;
                float du = Mathf.Cos((u * 8f + v * 5f) * Mathf.PI * 2f) * 8f +
                           Mathf.Cos((u * -13f + v * 9f) * Mathf.PI * 2f) * 5f;
                float dv = Mathf.Cos((u * 8f + v * 5f) * Mathf.PI * 2f) * 5f +
                           Mathf.Cos((u * -13f + v * 9f) * Mathf.PI * 2f) * 9f;
                Vector3 n = new Vector3(-du * 0.035f, -dv * 0.035f, 1f).normalized;
                pixels[y * size + x] = new Color32(
                    (byte)Mathf.RoundToInt((n.x * 0.5f + 0.5f) * 255f),
                    (byte)Mathf.RoundToInt((n.y * 0.5f + 0.5f) * 255f),
                    (byte)Mathf.RoundToInt((n.z * 0.5f + 0.5f) * 255f),
                    255);
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        File.WriteAllBytes(WaterNormalPath, texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(WaterNormalPath);

        var importer = AssetImporter.GetAtPath(WaterNormalPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.NormalMap;
            importer.sRGBTexture = false;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Texture2D>(WaterNormalPath);
    }

    Material EnsureWaterMaterial(WaterProfile profile, Texture2D normal, bool sceneTextures, bool opaqueTexture)
    {
        var shader = Shader.Find(WaterShaderName);
        if (shader == null)
        {
            warnings.Add("Water shader '" + WaterShaderName + "' was not found - using URP Lit fallback.");
            shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("Universal Render Pipeline/Unlit");
        }

        if (shader == null)
        {
            warnings.Add("No URP water shader found - water will use the default material.");
            return null;
        }

        var mat = AssetDatabase.LoadAssetAtPath<Material>(profile.materialPath);
        if (mat == null || mat.shader != shader)
        {
            AssetDatabase.DeleteAsset(profile.materialPath);
            mat = new Material(shader) { name = profile.materialName };
            AssetDatabase.CreateAsset(mat, profile.materialPath);
        }

        if (shader.name == WaterShaderName)
        {
            mat.SetColor("_ShallowColor", profile.shallow);
            mat.SetColor("_DeepColor", profile.deep);
            mat.SetFloat("_DepthDistance", profile.depthDistance);
            mat.SetFloat("_FlowSpeed", profile.flowSpeed);
            mat.SetVector("_FlowDirection", new Vector4(profile.flowDirection.x, profile.flowDirection.y, 0f, 0f));
            mat.SetFloat("_RippleScale", profile.rippleScale);
            mat.SetFloat("_NormalStrength", profile.normalStrength);
            mat.SetFloat("_WaveHeight", profile.waveHeight);
            mat.SetFloat("_FoamAmount", profile.foamAmount);
            mat.SetFloat("_ShoreDistance", profile.shoreDistance);
            mat.SetFloat("_Transparency", profile.transparency);
            mat.SetFloat("_NormalTiling", profile.normalTiling);
            mat.SetFloat("_RefractionStrength", profile.refraction);
            mat.SetFloat("_FallbackDepth", profile.fallbackDepth);
            mat.SetFloat("_BankFoam", profile.bankFoam);
            mat.SetFloat("_SpecularStrength", profile.specularStrength);
            mat.SetFloat("_ReflectionStrength", profile.reflectionStrength);
            mat.SetFloat("_ReflectionRoughness", profile.reflectionRoughness);
            if (normal != null)
            {
                mat.SetTexture("_NormalMap", normal);
                mat.SetTexture("_NormalMap2", normal);
            }

            mat.renderQueue = profile.renderQueue;
            mat.SetShaderPassEnabled("ShadowCaster", false);

            if (sceneTextures)
            {
                mat.EnableKeyword("_ISLAND_SCENE_TEXTURES");
                mat.SetFloat("_UseSceneDepth", 1f);
            }
            else
            {
                mat.DisableKeyword("_ISLAND_SCENE_TEXTURES");
                mat.SetFloat("_UseSceneDepth", 0f);
            }

            if (sceneTextures && opaqueTexture && profile.refraction > 0.0001f)
            {
                mat.EnableKeyword("_ISLAND_REFRACTION");
                mat.SetFloat("_UseRefraction", 1f);
            }
            else
            {
                mat.DisableKeyword("_ISLAND_REFRACTION");
                mat.SetFloat("_UseRefraction", 0f);
            }
        }
        else
        {
            // URP Lit fallback: still transparent, but without flow/depth effects.
            mat.SetColor("_BaseColor", new Color(profile.shallow.r, profile.shallow.g, profile.shallow.b, profile.transparency));
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 0.9f);
            if (shader.name == "Universal Render Pipeline/Lit")
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_ZWrite", 0f);
                mat.SetFloat("_AlphaClip", 0f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.renderQueue = (int)RenderQueue.Transparent;
                mat.SetShaderPassEnabled("ShadowCaster", false);
            }
        }

        EditorUtility.SetDirty(mat);
        return mat;
    }

    void BuildRiverSurface(Material material)
    {
        if (riverSurfacePoints == null || riverSurfacePoints.Count < 2)
            return;
        if (riverSurfaceWater == null || riverSurfaceWidth == null ||
            riverSurfacePoints.Count != riverSurfaceWater.Count ||
            riverSurfacePoints.Count != riverSurfaceWidth.Count)
        {
            AcceptanceError("River water surface data is incomplete before the lagoon mouth.");
            return;
        }

        var pts = new List<Vector2>();
        var water = new List<float>();
        var width = new List<float>();

        for (int i = 0; i < riverSurfacePoints.Count; i++)
        {
            pts.Add(riverSurfacePoints[i]);
            water.Add(riverSurfaceWater[i]);
            width.Add(riverSurfaceWidth[i]);
        }

        if (pts.Count < 2)
            return;

        var verts = new List<Vector3>(pts.Count * 2);
        var uvs = new List<Vector2>(pts.Count * 2);
        var uvs1 = new List<Vector2>(pts.Count * 2);
        var tris = new List<int>((pts.Count - 1) * 6);
        float vCoord = 0f;
        float minWater = float.MaxValue;
        float maxWater = float.MinValue;

        for (int i = 0; i < pts.Count; i++)
        {
            Vector2 prev = pts[Mathf.Max(0, i - 1)];
            Vector2 next = pts[Mathf.Min(pts.Count - 1, i + 1)];
            Vector2 dir = (next - prev).normalized;
            if (dir.sqrMagnitude < 0.0001f)
                dir = Vector2.up;
            Vector2 unitSide = new Vector2(-dir.y, dir.x);

            // Fill the carved channel width while leaving its bank profile intact.
            float halfWidth = Mathf.Max(0.5f, width[i] * 0.5f * riverSurfaceWidthScale);
            Vector2 side = unitSide * halfWidth;

            float centerHeight = FinalHeight(pts[i].x, pts[i].y);
            float y = water[i] + riverSurfaceOffset;

            // If a lower real bank exists, keep the water just under it. Flat pad
            // areas (the ford) have no higher bank, so the thin sheet is preserved.
            float bankA = FinalHeight(pts[i].x + unitSide.x * (halfWidth + 1.6f),
                                      pts[i].y + unitSide.y * (halfWidth + 1.6f));
            float bankB = FinalHeight(pts[i].x - unitSide.x * (halfWidth + 1.6f),
                                      pts[i].y - unitSide.y * (halfWidth + 1.6f));
            float bankMin = Mathf.Min(bankA, bankB);
            if (bankMin > centerHeight + 0.25f && y > bankMin - 0.03f)
                y = bankMin - 0.03f;
            if (y < centerHeight + riverSurfaceOffset)
                y = centerHeight + riverSurfaceOffset;

            minWater = Mathf.Min(minWater, y);
            maxWater = Mathf.Max(maxWater, y);

            verts.Add(new Vector3(pts[i].x + side.x, y, pts[i].y + side.y));
            verts.Add(new Vector3(pts[i].x - side.x, y, pts[i].y - side.y));

            if (i > 0)
                vCoord += Vector2.Distance(pts[i - 1], pts[i]) / 8f;
            uvs.Add(new Vector2(0f, vCoord));
            uvs.Add(new Vector2(1f, vCoord));

            // UV1.x is the local water depth in metres. It lets the shader keep
            // shallow/deep colouring even when the depth texture is unavailable.
            float depth = Mathf.Max(0.02f, y - centerHeight);
            uvs1.Add(new Vector2(depth, 0f));
            uvs1.Add(new Vector2(depth, 0f));

            if (i > 0)
            {
                int b = (i - 1) * 2;
                tris.Add(b);
                tris.Add(b + 3);
                tris.Add(b + 1);
                tris.Add(b);
                tris.Add(b + 2);
                tris.Add(b + 3);
            }
        }

        var mesh = new Mesh { name = "RiverSurface" };
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetUVs(1, uvs1);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        string meshPath = MeshFolder + "/RiverSurface.asset";
        AssetDatabase.DeleteAsset(meshPath);
        AssetDatabase.CreateAsset(mesh, meshPath);

        var go = new GameObject("RiverWater");
        go.transform.SetParent(root, false);
        var filter = go.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;
        go.AddComponent<MeshRenderer>();
        SetupWaterRenderer(go, material);
        BuildRiverWaterfall(material, pts, water, width);

        log.Add(string.Format(CultureInfo.InvariantCulture,
            "River surface: {0} cross sections, {1} triangles, water {2:0.00}-{3:0.00} m.",
            pts.Count, tris.Count / 3, minWater, maxWater));
    }

    void BuildRiverWaterfall(Material material, List<Vector2> points, List<float> water, List<float> widths)
    {
        if (riverWaterfallIndex <= 0 || riverWaterfallIndex >= points.Count ||
            riverWaterfallIndex >= water.Count || riverWaterfallIndex >= widths.Count)
            return;

        float top = water[riverWaterfallIndex - 1] + riverSurfaceOffset;
        float bottom = water[riverWaterfallIndex] + riverSurfaceOffset;
        if (top - bottom < 0.35f)
        {
            warnings.Add("River waterfall was omitted because the generated drop is below 0.35 m.");
            return;
        }

        Vector2 previous = points[riverWaterfallIndex - 1];
        Vector2 next = points[Mathf.Min(points.Count - 1, riverWaterfallIndex + 1)];
        Vector2 direction = (next - previous).normalized;
        if (direction.sqrMagnitude < 0.0001f)
            return;
        Vector2 side = new Vector2(-direction.y, direction.x) *
                       (widths[riverWaterfallIndex] * 0.5f * riverSurfaceWidthScale);
        Vector2 center = points[riverWaterfallIndex];

        var mesh = new Mesh { name = "RiverWaterfallSurface" };
        mesh.vertices = new[]
        {
            new Vector3(center.x + side.x, top, center.y + side.y),
            new Vector3(center.x - side.x, top, center.y - side.y),
            new Vector3(center.x + side.x, bottom, center.y + side.y),
            new Vector3(center.x - side.x, bottom, center.y - side.y),
        };
        mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one };
        float depth = top - bottom;
        mesh.SetUVs(1, new List<Vector2>
        {
            new Vector2(depth, 0f), new Vector2(depth, 0f),
            new Vector2(depth, 0f), new Vector2(depth, 0f),
        });
        mesh.triangles = new[] { 0, 2, 1, 1, 2, 3 };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        Transform old = root.Find("RiverWaterfall");
        if (old != null)
            UnityEngine.Object.DestroyImmediate(old.gameObject);
        var waterfall = new GameObject("RiverWaterfall");
        waterfall.transform.SetParent(root, false);
        var filter = waterfall.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;
        waterfall.AddComponent<MeshRenderer>();
        SetupWaterRenderer(waterfall, material);
        log.Add(string.Format(CultureInfo.InvariantCulture,
            "River waterfall: {0:0.00} m drop at ({1:0.0}, {2:0.0}), channel width {3:0.0} m.",
            depth, center.x, center.y, side.magnitude * 2f));
    }

    void BuildReservoirWaterfall(Material material)
    {
        if (river == null || river.Count == 0 || reservoirWaterLevel <= 1f)
            return;

        Vector2 resCenter = new Vector2(ReservoirCenterX, ReservoirCenterZ);
        Vector2 head = river[0].p;
        Vector2 dir = (head - resCenter).normalized;
        Vector2 start = resCenter + dir * (ReservoirRimRadius - 4f);
        float topY = reservoirWaterLevel + 0.08f;
        float bottomY = FinalHeight(head.x, head.y) + riverSurfaceOffset + 0.25f;
        if (topY - bottomY < 1f)
            return;

        const int steps = 16;
        float width = Mathf.Max(8f, river[0].width * riverSurfaceWidthScale * 1.15f);
        Vector2 side = new Vector2(-dir.y, dir.x) * (width * 0.5f);

        var verts = new Vector3[(steps + 1) * 2];
        var uvs = new Vector2[(steps + 1) * 2];
        var uv1 = new List<Vector2>((steps + 1) * 2);
        var tris = new int[steps * 6];
        float vCoord = 0f;

        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            Vector2 p = Vector2.Lerp(start, head, t);
            // Smooth cascade curve + slight step ledges for realistic waterfall silhouette
            float curveT = t * t * (3f - 2f * t);
            float ledge = Mathf.Sin(t * Mathf.PI * 3f) * 1.2f * (1f - t);
            float y = Mathf.Lerp(topY, bottomY, curveT) + ledge;
            float groundY = FinalHeight(p.x, p.y);
            y = Mathf.Max(y, groundY + 0.35f * (1f - t));
            if (i == 0) y = topY;
            if (i == steps) y = bottomY;

            if (i > 0)
                vCoord += Vector2.Distance(Vector2.Lerp(start, head, (i - 1) / (float)steps), p) * 0.14f;

            verts[i * 2] = new Vector3(p.x + side.x, y, p.y + side.y);
            verts[i * 2 + 1] = new Vector3(p.x - side.x, y, p.y - side.y);
            uvs[i * 2] = new Vector2(0f, vCoord);
            uvs[i * 2 + 1] = new Vector2(1f, vCoord);
            float foamVal = Mathf.Clamp(3.5f + (topY - bottomY) * 0.04f, 1.5f, 8f);
            uv1.Add(new Vector2(foamVal, 1f));
            uv1.Add(new Vector2(foamVal, 1f));

            if (i < steps)
            {
                int b = i * 2;
                int ti = i * 6;
                tris[ti] = b; tris[ti + 1] = b + 2; tris[ti + 2] = b + 1;
                tris[ti + 3] = b + 1; tris[ti + 4] = b + 2; tris[ti + 5] = b + 3;
            }
        }

        var mesh = new Mesh { name = "ReservoirWaterfallSurface" };
        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.SetUVs(1, uv1);
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        Transform old = root.Find("ReservoirWaterfall");
        if (old != null)
            UnityEngine.Object.DestroyImmediate(old.gameObject);
        var go = new GameObject("ReservoirWaterfall");
        go.transform.SetParent(root, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>();
        SetupWaterRenderer(go, material);
        log.Add(string.Format(CultureInfo.InvariantCulture,
            "Reservoir waterfall: {0:0.0} m cascade from ({1:0.0}, {2:0.0}) to ({3:0.0}, {4:0.0}), width {5:0.0} m.",
            topY - bottomY, start.x, start.y, head.x, head.y, width));
    }

    void BuildReservoirSurface(Material material)
    {
        const int segments = 64;
        const int radialRings = 6;
        float surfaceHeight = reservoirWaterLevel;
        var shoreline = new float[segments];
        for (int i = 0; i < segments; i++)
        {
            float angle = i * Mathf.PI * 2f / segments;
            float radius = ReservoirFloorRadius;
            for (float distance = 8f; distance <= ReservoirRimRadius - 1f; distance += 1f)
            {
                float height = FinalHeight(
                    ReservoirCenterX + Mathf.Cos(angle) * distance,
                    ReservoirCenterZ + Mathf.Sin(angle) * distance);
                if (height >= surfaceHeight)
                {
                    radius = Mathf.Max(12f, distance - 1.2f);
                    break;
                }
                radius = distance;
            }
            shoreline[i] = radius;
        }

        var vertices = new List<Vector3>(1 + segments * radialRings);
        var uvs = new List<Vector2>(1 + segments * radialRings);
        var depthUvs = new List<Vector2>(1 + segments * radialRings);
        vertices.Add(new Vector3(ReservoirCenterX, surfaceHeight, ReservoirCenterZ));
        uvs.Add(new Vector2(0.5f, 0.5f));
        depthUvs.Add(new Vector2(Mathf.Max(0.02f, surfaceHeight - FinalHeight(ReservoirCenterX, ReservoirCenterZ)), 0f));

        for (int ring = 1; ring <= radialRings; ring++)
        {
            float ringFraction = ring / (float)radialRings;
            for (int i = 0; i < segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                float radius = shoreline[i] * ringFraction;
                float x = ReservoirCenterX + Mathf.Cos(angle) * radius;
                float z = ReservoirCenterZ + Mathf.Sin(angle) * radius;
                vertices.Add(new Vector3(x, surfaceHeight, z));
                uvs.Add(new Vector2(0.5f + (x - ReservoirCenterX) / 120f, 0.5f + (z - ReservoirCenterZ) / 120f));
                depthUvs.Add(new Vector2(Mathf.Max(0.02f, surfaceHeight - FinalHeight(x, z)), 0f));
            }
        }

        var triangles = new List<int>(segments * radialRings * 6);
        for (int i = 0; i < segments; i++)
        {
            int next = (i + 1) % segments;
            triangles.Add(0);
            triangles.Add(1 + next);
            triangles.Add(1 + i);
        }
        for (int ring = 1; ring < radialRings; ring++)
        {
            int innerStart = 1 + (ring - 1) * segments;
            int outerStart = 1 + ring * segments;
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                int inner = innerStart + i;
                int innerNext = innerStart + next;
                int outer = outerStart + i;
                int outerNext = outerStart + next;
                triangles.Add(inner);
                triangles.Add(outerNext);
                triangles.Add(outer);
                triangles.Add(inner);
                triangles.Add(innerNext);
                triangles.Add(outerNext);
            }
        }

        var mesh = new Mesh { name = "ReservoirWaterSurface" };
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetUVs(1, depthUvs);
        mesh.SetTriangles(triangles, 0);
        var normals = new Vector3[vertices.Count];
        for (int i = 0; i < normals.Length; i++)
            normals[i] = Vector3.up;
        mesh.normals = normals;
        mesh.RecalculateBounds();

        string meshPath = MeshFolder + "/ReservoirWaterSurface.asset";
        AssetDatabase.DeleteAsset(meshPath);
        AssetDatabase.CreateAsset(mesh, meshPath);
        var reservoir = new GameObject("ReservoirWater");
        reservoir.transform.SetParent(root, false);
        var filter = reservoir.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;
        reservoir.AddComponent<MeshRenderer>();
        SetupWaterRenderer(reservoir, material);
        log.Add(string.Format(CultureInfo.InvariantCulture,
            "Reservoir water surface at {0:0.00} m on the mountain crown.", surfaceHeight));
    }

    void BuildLagoonSurface(Material material)
    {
        const int segments = 96;
        const int radialRings = 8;
        const float centerX = 1700f;
        const float centerZ = 1250f;
        float surfaceHeight = seaLevel + 0.03f;
        var shoreline = new float[segments];
        for (int i = 0; i < segments; i++)
        {
            float angle = i * Mathf.PI * 2f / segments;
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            float radius = 240f;
            for (float distance = 30f; distance <= 240f; distance += 2f)
            {
                float height = FinalHeight(centerX + direction.x * distance,
                                           centerZ + direction.y * distance);
                if (height >= surfaceHeight)
                {
                    radius = Mathf.Max(25f, distance - 1.5f);
                    break;
                }
            }
            shoreline[i] = radius;
        }

        var vertices = new List<Vector3>(1 + segments * radialRings);
        var uvs = new List<Vector2>(1 + segments * radialRings);
        var depthUvs = new List<Vector2>(1 + segments * radialRings);
        vertices.Add(new Vector3(centerX, surfaceHeight, centerZ));
        uvs.Add(new Vector2(0.5f, 0.5f));
        depthUvs.Add(new Vector2(Mathf.Max(0.02f, surfaceHeight - FinalHeight(centerX, centerZ)), 0f));

        for (int ring = 1; ring <= radialRings; ring++)
        {
            float ringFraction = ring / (float)radialRings;
            for (int i = 0; i < segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                float radius = shoreline[i] * ringFraction;
                float x = centerX + Mathf.Cos(angle) * radius;
                float z = centerZ + Mathf.Sin(angle) * radius;
                vertices.Add(new Vector3(x, surfaceHeight, z));
                uvs.Add(new Vector2(0.5f + (x - centerX) / 500f, 0.5f + (z - centerZ) / 500f));
                depthUvs.Add(new Vector2(Mathf.Max(0.02f, surfaceHeight - FinalHeight(x, z)), 0f));
            }
        }

        var triangles = new List<int>(segments * radialRings * 6);
        for (int i = 0; i < segments; i++)
        {
            int next = (i + 1) % segments;
            triangles.Add(0);
            triangles.Add(1 + next);
            triangles.Add(1 + i);
        }
        for (int ring = 1; ring < radialRings; ring++)
        {
            int innerStart = 1 + (ring - 1) * segments;
            int outerStart = 1 + ring * segments;
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                int inner = innerStart + i;
                int innerNext = innerStart + next;
                int outer = outerStart + i;
                int outerNext = outerStart + next;
                triangles.Add(inner);
                triangles.Add(outerNext);
                triangles.Add(outer);
                triangles.Add(inner);
                triangles.Add(innerNext);
                triangles.Add(outerNext);
            }
        }

        var mesh = new Mesh { name = "LagoonWaterSurface" };
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetUVs(1, depthUvs);
        mesh.SetTriangles(triangles, 0);
        var normals = new Vector3[vertices.Count];
        for (int i = 0; i < normals.Length; i++)
            normals[i] = Vector3.up;
        mesh.normals = normals;
        mesh.RecalculateBounds();

        string meshPath = MeshFolder + "/LagoonWaterSurface.asset";
        AssetDatabase.DeleteAsset(meshPath);
        AssetDatabase.CreateAsset(mesh, meshPath);
        var lagoon = new GameObject("LagoonWater");
        lagoon.transform.SetParent(root, false);
        var filter = lagoon.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;
        lagoon.AddComponent<MeshRenderer>();
        SetupWaterRenderer(lagoon, material);
        log.Add("Lagoon shoreline: irregular 96-point waterline follows the carved basin; surface level " +
                surfaceHeight.ToString("0.00", CultureInfo.InvariantCulture) + " m.");
    }

    void PlaceRiverBridgeBoulders()
    {
        if (riverDeepPoolIndex < 0 || riverSurfacePoints == null || riverSurfaceWidth == null ||
            riverDeepPoolIndex >= riverSurfacePoints.Count || riverDeepPoolIndex >= riverSurfaceWidth.Count)
        {
            warnings.Add("Bridge boulders were not placed because the deep-pool center is unavailable.");
            return;
        }

        List<GameObject> prefabs = LoadPrefabList(RockPaths);
        if (prefabs.Count == 0)
        {
            warnings.Add("Bridge-pool boulders were not placed because no URP-safe rock prefab was available.");
            return;
        }

        var group = new GameObject("RiverBridgeBoulders");
        group.transform.SetParent(root, false);
        int placed = 0;
        for (int sideSign = -1; sideSign <= 1; sideSign += 2)
        {
            for (int bankIndex = -1; bankIndex <= 1; bankIndex += 2)
            {
                int sample = Mathf.Clamp(riverDeepPoolIndex + bankIndex * 4, 1, riverSurfacePoints.Count - 2);
                Vector2 before = riverSurfacePoints[sample - 1];
                Vector2 after = riverSurfacePoints[sample + 1];
                Vector2 direction = (after - before).normalized;
                if (direction.sqrMagnitude < 0.0001f)
                    continue;
                Vector2 side = new Vector2(-direction.y, direction.x);
                float halfWidth = riverSurfaceWidth[sample] * 0.5f * riverSurfaceWidthScale;
                Vector2 position = riverSurfacePoints[sample] + side * (sideSign * (halfWidth + 3f));
                float x = position.x;
                float z = position.y;
                if (x < 0f || z < 0f || x >= terrainSize || z >= terrainSize)
                    continue;

                int seedIndex = placed + 1;
                int prefabIndex = Mathf.Min(prefabs.Count - 1,
                    Mathf.FloorToInt(Rand01(seedIndex, sideSign, seed + 1703) * prefabs.Count));
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[prefabIndex], group.transform);
                if (instance == null)
                    continue;
                float scale = 2.2f + Rand01(seedIndex, bankIndex, seed + 1709) * 0.9f;
                instance.transform.position = new Vector3(x, FinalHeight(x, z) - 0.25f * scale, z);
                instance.transform.rotation = Quaternion.Euler(0f,
                    Rand01(seedIndex, sideSign, seed + 1721) * 360f, 0f);
                instance.transform.localScale = Vector3.one * scale;
                instance.name = "BridgeBankBoulder_" + (sideSign < 0 ? "Left_" : "Right_") +
                                (bankIndex < 0 ? "Upstream" : "Downstream");
                EnsureCollider(instance);
                placed++;
            }
        }

        counts["riverBridgeBoulders"] = placed;
        log.Add("Deep-pool bridge boulders: " + placed + " placed (two on each bank requested) around the deep pool.");
        if (placed != 4)
            warnings.Add("Only " + placed + " of 4 requested deep-pool bridge boulders could be placed.");
    }

    static int FindNearestDistanceIndex(float[] distances, float target)
    {
        if (distances == null || distances.Length == 0)
            return -1;
        int nearest = 0;
        float closest = Mathf.Abs(distances[0] - target);
        for (int i = 1; i < distances.Length; i++)
        {
            float delta = Mathf.Abs(distances[i] - target);
            if (delta < closest)
            {
                closest = delta;
                nearest = i;
            }
        }
        return nearest;
    }

    // ------------------------------------------------------------------
    // Zone markers
    // ------------------------------------------------------------------
    void CreateMarkers()
    {
        var markers = new GameObject("IslandMarkers");
        markers.transform.SetParent(root, false);

        AddMarker(markers.transform, "CrashSite", 400f, 350f);
        AddMarker(markers.transform, "Swamp_GuardPost2", 650f, 620f);
        AddMarker(markers.transform, "BlockedRoad", 720f, 780f);
        AddMarker(markers.transform, "BlockedRoadGate", 738f, 796f);
        AddMarker(markers.transform, "RiverFord_FoodBunker", 900f, 880f);
        AddMarker(markers.transform, "Valley_ArmyCamp", 1200f, 900f);
        AddMarker(markers.transform, "BearClearing", 930f, 1185f);
        AddMarker(markers.transform, "UniversityAnchor", 1000f, 1350f);
        AddMarker(markers.transform, "MountainPeak", ReservoirCenterX + ReservoirRimRadius, ReservoirCenterZ);
        AddMarker(markers.transform, "MountainReservoir", ReservoirCenterX, ReservoirCenterZ);
        AddMarker(markers.transform, "SecondCrashField", 1650f, 1050f);
        AddMarker(markers.transform, "Lagoon", 1700f, 1250f);
        AddMarker(markers.transform, "CannibalCamp_Cave", 1500f, 1500f);
        AddMarker(markers.transform, "CaveEntrance", 1566f, 1560f);
        AddMarker(markers.transform, "WeaponCenter", 1050f, 1700f);

        log.Add("Zone markers: 15 empty GameObjects under IslandMarkers (no geometry, no colliders). UniversityAnchor is empty on purpose. MountainPeak sits on the reservoir rim.");
    }

    void AddMarker(Transform parent, string name, float x, float z)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(x, FinalHeight(x, z), z);
    }

    // ------------------------------------------------------------------
    // Invisible ocean boundary
    // ------------------------------------------------------------------
    void CreateOceanBoundary()
    {
        var boundary = new GameObject("OceanBoundary");
        boundary.transform.SetParent(root, false);
        boundary.transform.position = Vector3.zero;

        const int segments = 72;
        float cx = terrainSize * 0.5f;
        float cz = terrainSize * 0.5f;
        float height = 90f;
        float thickness = 12f;
        boundaryMinRadius = float.MaxValue;

        for (int i = 0; i < segments; i++)
        {
            float angle = i / (float)segments * Mathf.PI * 2f;
            Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            float probeX = cx + dir.x * islandRadius;
            float probeZ = cz + dir.z * islandRadius;
            float radius = CoastRadius(probeX, probeZ) + 8f;
            boundaryMinRadius = Mathf.Min(boundaryMinRadius, radius);
            float segWidth = (2f * Mathf.PI * radius / segments) * 1.6f;

            var wall = new GameObject("Wall_" + i.ToString("00"));
            wall.transform.SetParent(boundary.transform, false);
            wall.transform.position = new Vector3(cx + dir.x * radius, seaLevel - height * 0.5f + 6f, cz + dir.z * radius);
            wall.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);

            var box = wall.AddComponent<BoxCollider>();
            box.size = new Vector3(segWidth, height, thickness);
            box.center = Vector3.zero;
        }

        float playerDistance = Vector2.Distance(new Vector2(400f, 350f), new Vector2(cx, cz));
        float playerAngle = Mathf.Atan2(350f - cz, 400f - cx);
        float playerWallRadius = CoastRadius(cx + Mathf.Cos(playerAngle) * islandRadius,
                                             cz + Mathf.Sin(playerAngle) * islandRadius) + 8f;
        float wallBottom = seaLevel - height + 6f;
        float wallTop = seaLevel + 6f;

        log.Add(string.Format(CultureInfo.InvariantCulture,
            "OceanBoundary: {0} invisible walls on a ring at shoreline + 8 m (12 m thick, so the inner face is " +
            "about 2 m seaward of the waterline; the beach stays walkable). Wall world Y band {1:0.0} to {2:0.0} m " +
            "(sea level {3:0.0} m), player start {4:0.0} m from centre vs {5:0.0} m local wall. " +
            "No water-surface colliders are added or changed.",
            segments, wallBottom, wallTop, seaLevel, playerDistance, playerWallRadius));

        if (playerWallRadius <= playerDistance + 5f)
            AcceptanceError("OceanBoundary local wall radius " + playerWallRadius.ToString("0.0", CultureInfo.InvariantCulture) +
                            " m is too close to the CrashSite player start (" + playerDistance.ToString("0.0", CultureInfo.InvariantCulture) + " m from centre).");
        if (boundaryMinRadius <= 0f)
            AcceptanceError("OceanBoundary did not produce a valid radius.");
    }

    // ------------------------------------------------------------------
    // Sun
    // ------------------------------------------------------------------
    void EnsureSunLight()
    {
        Light lightComponent = null;
        foreach (var go in targetScene.GetRootGameObjects())
        {
            foreach (var light in go.GetComponentsInChildren<Light>(true))
            {
                if (light.type == LightType.Directional)
                {
                    lightComponent = light;
                    break;
                }
            }
            if (lightComponent != null)
                break;
        }

        if (lightComponent == null)
        {
            var sun = new GameObject("IslandSun");
            sun.transform.SetParent(root, false);
            lightComponent = sun.AddComponent<Light>();
        }

        lightComponent.name = "IslandSun";
        lightComponent.type = LightType.Directional;
        lightComponent.transform.rotation = Quaternion.Euler(90f - sunElevation, -35f, 0f);
        lightComponent.useColorTemperature = true;
        lightComponent.colorTemperature = 5500f;
        lightComponent.color = new Color(1f, 0.945f, 0.88f);
        lightComponent.intensity = 4.2f;
        lightComponent.shadows = LightShadows.Soft;
        lightComponent.shadowStrength = 0.78f;
        RenderSettings.sun = lightComponent;
        log.Add("IslandSun assigned to RenderSettings.sun: elevation " + sunElevation.ToString("0.0", CultureInfo.InvariantCulture) +
                " deg, warm colour, soft shadows.");
    }

    static T AddVolumeComponent<T>(VolumeProfile profile) where T : VolumeComponent
    {
        var component = profile.Add<T>(true);
        if (component != null && !EditorUtility.IsPersistent(component))
            AssetDatabase.AddObjectToAsset(component, profile);
        return component;
    }

    void EnsureAtmosphere()
    {
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.76f, 0.90f);
        RenderSettings.ambientEquatorColor = new Color(0.55f, 0.56f, 0.44f);
        RenderSettings.ambientGroundColor = new Color(0.20f, 0.20f, 0.14f);
        RenderSettings.ambientIntensity = 1.05f;
        RenderSettings.reflectionIntensity = 1f;
        RenderSettings.fog = fogEnabled;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = fogDensity;
        RenderSettings.fogColor = new Color(0.86f, 0.92f, 0.98f);
    }

    void LogGenerationValidation()
    {
        if (terrainData == null || terrain == null || heights == null)
        {
            warnings.Add("Terrain validation skipped because TerrainData, Terrain, or the height array is missing.");
            return;
        }

        float min = float.MaxValue;
        float max = float.MinValue;
        double sum = 0d;
        for (int z = 0; z < res; z++)
        {
            for (int x = 0; x < res; x++)
            {
                float height = heights[z, x];
                if (float.IsNaN(height) || float.IsInfinity(height))
                    throw new InvalidOperationException("Final heightmap contains a non-finite value at (" + x + ", " + z + ").");
                min = Mathf.Min(min, height);
                max = Mathf.Max(max, height);
                sum += height;
            }
        }
        double mean = sum / ((double)res * res);
        log.Add(string.Format(CultureInfo.InvariantCulture,
            "Final heights: min {0:0.00} m ({1:0.0000}), max {2:0.00} m ({3:0.0000}), mean {4:0.00} m ({5:0.0000}).",
            min, min / terrainHeight, max, max / terrainHeight, mean, mean / terrainHeight));

        LogMarkerHeight("CrashSite", 400f, 350f);
        LogMarkerHeight("Swamp_GuardPost2", 650f, 620f);
        LogMarkerHeight("BlockedRoad", 720f, 780f);
        LogMarkerHeight("BlockedRoadGate", 738f, 796f);
        LogMarkerHeight("RiverFord_FoodBunker", 900f, 880f);
        LogMarkerHeight("Valley_ArmyCamp", 1200f, 900f);
        LogMarkerHeight("BearClearing", 930f, 1185f);
        LogMarkerHeight("UniversityAnchor", 1000f, 1350f);
        LogMarkerHeight("MountainPeak", ReservoirCenterX + ReservoirRimRadius, ReservoirCenterZ);
        LogMarkerHeight("MountainReservoir", ReservoirCenterX, ReservoirCenterZ);
        LogMarkerHeight("SecondCrashField", 1650f, 1050f);
        LogMarkerHeight("Lagoon", 1700f, 1250f);
        LogMarkerHeight("CannibalCamp_Cave", 1500f, 1500f);
        LogMarkerHeight("CaveEntrance", 1566f, 1560f);
        LogMarkerHeight("WeaponCenter", 1050f, 1700f);

        for (int i = 0; i < LayerDefs.Length; i++)
        {
            double nonzeroCellPercent = layerCellTotal > 0 ? 100d * layerWeightedCells[i] / layerCellTotal : 0d;
            double dominantPercent = layerCellTotal > 0 ? 100d * layerDominantCells[i] / layerCellTotal : 0d;
            double weightedCoverage = layerCellTotal > 0 ? 100d * layerWeightSums[i] / layerCellTotal : 0d;
            double landWeightedCoverage = landCellTotal > 0 ? 100d * layerLandWeightSums[i] / landCellTotal : 0d;
            log.Add(string.Format(CultureInfo.InvariantCulture,
                "Alphamap {0}: weighted coverage {1:0.00}% full / {2:0.00}% land; nonzero cells {3} ({4:0.00}%); dominant full {5:0.00}%.",
                LayerDefs[i].name, weightedCoverage, landWeightedCoverage, layerWeightedCells[i], nonzeroCellPercent, dominantPercent));
            if (layerWeightedCells[i] == 0)
                warnings.Add("Terrain layer '" + LayerDefs[i].name + "' has zero alphamap coverage.");
        }

        if (terrainData.terrainLayers == null || terrainData.terrainLayers.Length != LayerDefs.Length)
            warnings.Add("TerrainData should have exactly " + LayerDefs.Length + " assigned terrain layers.");

        int treeCount = terrainData.treeInstances != null ? terrainData.treeInstances.Length : 0;
        long detailInstances = counts.ContainsKey("detailInstances") ? counts["detailInstances"] : 0;
        log.Add("Vegetation validation: " + treeCount + " trees (limit 60000), " +
                terrainData.detailPrototypes.Length + " detail prototypes, " + detailInstances + " detail instances, " +
                (counts.ContainsKey("flowerInstances") ? counts["flowerInstances"] : 0) + " flower instances.");
        if (treeCount > 60000)
            warnings.Add("Tree instance count exceeds the 60000 PC budget.");
        if (terrainData.detailPrototypes.Length > 16)
            warnings.Add("Detail prototype count exceeds Unity's 16-prototype limit.");

        ValidateTreeGrounding();
        LogTreeRegions();
        ValidateVegetationExclusions();

        Vector3 expectedSize = new Vector3(terrainSize, terrainHeight, terrainSize);
        if ((terrainData.size - expectedSize).sqrMagnitude > 0.0001f ||
            Mathf.Abs(terrainSize - 2000f) > 0.01f)
            warnings.Add("Terrain size is " + terrainData.size + "; expected 2000 x " +
                         terrainHeight.ToString("0", CultureInfo.InvariantCulture) + " x 2000 m for this island.");
        if (terrainHeight + 0.5f < mountainHeight)
            warnings.Add("Terrain vertical size is shorter than the mountain rim, so the reservoir will be clipped.");
        if ((terrain.transform.position - Vector3.zero).sqrMagnitude > 0.0001f)
            warnings.Add("Terrain position is " + terrain.transform.position + "; markers and water expect the terrain origin at (0, 0, 0).");
        if (!terrain.enabled || !terrain.gameObject.activeInHierarchy)
            warnings.Add("Terrain GameObject or Terrain component is disabled.");
        if (SceneVisibilityManager.instance.IsHidden(terrain.gameObject))
            warnings.Add("Terrain is hidden by the Scene Visibility state.");
        if (!terrain.drawHeightmap || !terrain.drawInstanced || !terrain.drawTreesAndFoliage)
            warnings.Add("Terrain drawHeightmap, drawInstanced, and drawTreesAndFoliage must all be enabled.");
        if (terrain.basemapDistance < 1000f)
            warnings.Add("Terrain basemapDistance is below 1000 m; increase it for the 2 km island.");
        if (terrain.materialTemplate == null || terrain.materialTemplate.shader == null ||
            terrain.materialTemplate.shader.name != "Universal Render Pipeline/Terrain/Lit")
            warnings.Add("Terrain does not have the Universal Render Pipeline/Terrain/Lit material assigned.");

        log.Add("Terrain settings: drawHeightmap=" + terrain.drawHeightmap + ", drawInstanced=" + terrain.drawInstanced +
                ", pixelError=" + terrain.heightmapPixelError.ToString("0.0", CultureInfo.InvariantCulture) +
                ", basemapDistance=" + terrain.basemapDistance.ToString("0", CultureInfo.InvariantCulture) +
                ", drawTreesAndFoliage=" + terrain.drawTreesAndFoliage + ".");

        ValidatePathGrades();
        ValidatePads();
        ValidateRiverCrossings();
        ValidateLayerCoverage();
        LogMarkerTargets();

        if (acceptanceFailed)
            Debug.LogError("[Island] One or more terrain acceptance criteria failed. See the ACCEPTANCE lines above.");
    }

    void AcceptanceError(string message)
    {
        acceptanceFailed = true;
        warnings.Add("ACCEPTANCE: " + message);
        Debug.LogError("[Island] ACCEPTANCE FAIL: " + message);
    }

    void ValidatePathGrades()
    {
        foreach (var path in paths)
        {
            List<Vector2> pts;
            List<float> hs;
            ResamplePath(path.points, 5f, out pts, out hs);
            if (pts.Count < 2)
                continue;

            float maxSlope = 0f;
            double slopeSum = 0d;
            int overLimit = 0;
            int samples = 0;
            for (int i = 1; i < pts.Count; i++)
            {
                float run = Vector2.Distance(pts[i - 1], pts[i]);
                if (run < 0.5f)
                    continue;
                float rise = HeightAt(pts[i].x, pts[i].y) - HeightAt(pts[i - 1].x, pts[i - 1].y);
                float slope = Mathf.Atan2(Mathf.Abs(rise), run) * Mathf.Rad2Deg;
                maxSlope = Mathf.Max(maxSlope, slope);
                slopeSum += slope;
                samples++;
                if (slope > path.maxGrade + 0.05f)
                    overLimit++;
            }
            float meanSlope = samples > 0 ? (float)(slopeSum / samples) : 0f;
            log.Add(string.Format(CultureInfo.InvariantCulture,
                "Route {0}: max {1:0.00} deg, mean {2:0.00} deg, samples over {3:0} deg = {4} (of {5}).",
                path.name, maxSlope, meanSlope, path.maxGrade, overLimit, samples));

            if (overLimit > 0)
                AcceptanceError("Route " + path.name + " has " + overLimit + " samples over " +
                                path.maxGrade.ToString("0", CultureInfo.InvariantCulture) + " deg (max " +
                                maxSlope.ToString("0.00", CultureInfo.InvariantCulture) + " deg).");
        }
    }

    void ValidatePads()
    {
        foreach (var pad in pads)
        {
            float min = float.MaxValue;
            float max = float.MinValue;
            float step = 2f;
            if (pad.radius > 0f)
            {
                float r = pad.radius * 0.98f;
                for (float dz = -r; dz <= r; dz += step)
                for (float dx = -r; dx <= r; dx += step)
                {
                    if (dx * dx + dz * dz > r * r)
                        continue;
                    float h = HeightAt(pad.x + dx, pad.z + dz);
                    min = Mathf.Min(min, h);
                    max = Mathf.Max(max, h);
                }
            }
            else
            {
                for (float dz = -pad.halfZ * 0.98f; dz <= pad.halfZ * 0.98f; dz += step)
                for (float dx = -pad.halfX * 0.98f; dx <= pad.halfX * 0.98f; dx += step)
                {
                    float h = HeightAt(pad.x + dx, pad.z + dz);
                    min = Mathf.Min(min, h);
                    max = Mathf.Max(max, h);
                }
            }
            if (min == float.MaxValue)
            {
                min = HeightAt(pad.x, pad.z);
                max = min;
            }

            float range = max - min;
            float centre = HeightAt(pad.x, pad.z);
            float error = Mathf.Abs(centre - pad.height);
            log.Add(string.Format(CultureInfo.InvariantCulture,
                "Pad {0}: target {1:0.00} m, final {2:0.00} m, centre error {3:0.00} m, core range {4:0.00} m.",
                pad.name, pad.height, centre, error, range));

            if (range >= 0.5f)
                AcceptanceError("Pad " + pad.name + " core is not flat (range " + range.ToString("0.00", CultureInfo.InvariantCulture) + " m).");
            if (error > 1f)
                AcceptanceError("Pad " + pad.name + " centre is " + error.ToString("0.00", CultureInfo.InvariantCulture) + " m from its target.");
        }
    }

    void ValidateRiverCrossings()
    {
        Vector2 ford = new Vector2(900f, 880f);
        const float fordRadius = 60f;
        foreach (var path in paths)
        {
            int crossings = 0;
            for (int i = 0; i < path.points.Length - 1; i++)
            {
                Vector2 a = path.points[i];
                Vector2 b = path.points[i + 1];
                for (int j = 0; j < river.Count - 1; j++)
                {
                    Vector2 c = river[j].p;
                    Vector2 d = river[j + 1].p;
                    Vector2 hit;
                    if (!SegmentsIntersect(a, b, c, d, out hit))
                        continue;
                    if (Vector2.Distance(hit, ford) > fordRadius)
                        crossings++;
                }
            }
            log.Add("River crossings outside the ford for " + path.name + ": " + crossings + ".");
            if (crossings > 0)
                AcceptanceError("Route " + path.name + " crosses the river " + crossings + " time(s) outside the ford.");
        }
    }

    static bool SegmentsIntersect(Vector2 a, Vector2 b, Vector2 c, Vector2 d, out Vector2 hit)
    {
        hit = Vector2.zero;
        Vector2 r = b - a;
        Vector2 s = d - c;
        float denom = r.x * s.y - r.y * s.x;
        if (Mathf.Abs(denom) < 0.00001f)
            return false;
        Vector2 ca = c - a;
        float t = (ca.x * s.y - ca.y * s.x) / denom;
        float u = (ca.x * r.y - ca.y * r.x) / denom;
        if (t < 0f || t > 1f || u < 0f || u > 1f)
            return false;
        hit = a + r * t;
        return true;
    }

    void ValidateLayerCoverage()
    {
        if (landCellTotal <= 0)
        {
            AcceptanceError("Alphamap has no land cells above sea level.");
            return;
        }
        for (int i = 0; i < LayerDefs.Length; i++)
        {
            double landPercent = 100d * layerLandDominantCells[i] / landCellTotal;
            double landWeightedPercent = 100d * layerLandWeightSums[i] / landCellTotal;
            log.Add(string.Format(CultureInfo.InvariantCulture,
                "Land layer {0}: weighted {1:0.00}%, dominant {2:0.00}% ({3} dominant cells of {4}).",
                LayerDefs[i].name, landWeightedPercent, landPercent, layerLandDominantCells[i], landCellTotal));
            if (layerWeightedCells[i] == 0)
                warnings.Add("Terrain layer '" + LayerDefs[i].name + "' has zero alphamap coverage.");
        }

        double wetFarPercent = landCellsBeyondWetBand > 0
            ? 100d * wetSandFarViolations / landCellsBeyondWetBand
            : 0d;
        log.Add(string.Format(CultureInfo.InvariantCulture,
            "WetSand > 0.1 beyond 30 m of shoreline on land: {0} of {1} cells ({2:0.000}%), limit 1%.",
            wetSandFarViolations, landCellsBeyondWetBand, wetFarPercent));
        if (wetFarPercent >= 1d)
            AcceptanceError("WetSand covers " + wetFarPercent.ToString("0.000", CultureInfo.InvariantCulture) +
                            "% of land beyond 30 m from the shoreline (limit 1%).");

        int dirtIndex = LayerDefs.Length - 2;
        int mudIndex = LayerDefs.Length - 1;
        double soilLandCoverage = 100d * (layerLandWeightSums[dirtIndex] + layerLandWeightSums[mudIndex]) / landCellTotal;
        log.Add(string.Format(CultureInfo.InvariantCulture,
            "Bare soil (Dirt + Mud) on land: combined weighted coverage {0:0.00}%, dirt {1:0.00}%, mud {2:0.00}%.",
            soilLandCoverage, layerLandWeightSums[dirtIndex] * 100d / landCellTotal, layerLandWeightSums[mudIndex] * 100d / landCellTotal));
        if (soilLandCoverage < 4d)
            AcceptanceError("Bare soil (Dirt + Mud) covers " + soilLandCoverage.ToString("0.00", CultureInfo.InvariantCulture) +
                            "% of land, below the 4% minimum.");
    }

    void ValidateTreeGrounding()
    {
        var instances = terrainData.treeInstances;
        if (instances == null || instances.Length == 0)
        {
            log.Add("Tree grounding: no tree instances to validate.");
            return;
        }

        float min = float.MaxValue;
        float max = float.MinValue;
        double sum = 0d;
        double sumAbs = 0d;
        int below = 0;
        int above = 0;

        for (int i = 0; i < instances.Length; i++)
        {
            var instance = instances[i];
            float planted = instance.position.y * terrainData.size.y;
            float ground = terrainData.GetInterpolatedHeight(instance.position.x, instance.position.z);
            float error = planted - ground;

            min = Mathf.Min(min, error);
            max = Mathf.Max(max, error);
            sum += error;
            sumAbs += Mathf.Abs(error);
            if (error < -0.5f)
                below++;
            else if (error > 0.5f)
                above++;
        }

        float mean = (float)(sum / instances.Length);
        float meanAbs = (float)(sumAbs / instances.Length);
        log.Add(string.Format(CultureInfo.InvariantCulture,
            "Tree grounding: {0} instances, error min {1:+0.00;-0.00;0.00} m, max {2:+0.00;-0.00;0.00} m, " +
            "mean {3:+0.00;-0.00;0.00} m, mean |error| {4:0.00} m, more than 0.5 m below ground {5}, above ground {6}.",
            instances.Length, min, max, mean, meanAbs, below, above));

        if (below > 0 || above > 0)
            AcceptanceError("Tree grounding: " + below + " tree(s) more than 0.5 m below ground and " +
                            above + " more than 0.5 m above ground (max |error| " +
                            Mathf.Max(Mathf.Abs(min), Mathf.Abs(max)).ToString("0.00", CultureInfo.InvariantCulture) + " m).");
    }

    void LogTreeRegions()
    {
        var instances = terrainData.treeInstances;
        var regions = new[] { "jungle", "valley", "mountain", "swamp", "beach" };
        var prototypes = terrainData.treePrototypes;
        var mature = new int[regions.Length, prototypes.Length];
        var saplings = new int[regions.Length, prototypes.Length];
        if (instances != null)
        {
            for (int i = 0; i < instances.Length; i++)
            {
                var instance = instances[i];
                float wx = instance.position.x * terrainSize;
                float wz = instance.position.z * terrainSize;
                int region = Array.IndexOf(regions, TreeRegionName(wx, wz));
                int prototype = Mathf.Clamp(instance.prototypeIndex, 0, prototypes.Length - 1);
                bool sapling = instance.heightScale < 0.6f;
                if (sapling)
                    saplings[region, prototype]++;
                else
                    mature[region, prototype]++;
            }
        }

        for (int r = 0; r < regions.Length; r++)
        {
            int matureCount = 0;
            int saplingCount = 0;
            for (int p = 0; p < prototypes.Length; p++)
            {
                matureCount += mature[r, p];
                saplingCount += saplings[r, p];
                if (mature[r, p] > 0)
                    log.Add("Trees region=" + regions[r] + " age=mature prototype=" + prototypes[p].prefab.name + " count=" + mature[r, p] + ".");
                if (saplings[r, p] > 0)
                    log.Add("Trees region=" + regions[r] + " age=sapling prototype=" + prototypes[p].prefab.name + " count=" + saplings[r, p] + ".");
            }
            log.Add("Tree region " + regions[r] + ": mature " + matureCount + ", saplings " + saplingCount +
                    ", total " + (matureCount + saplingCount) + ".");
        }
        LogForestCoverage();
    }

    void LogForestCoverage()
    {
        const int grid = 256;
        float cell = terrainSize / grid;
        var treeCover = new bool[grid, grid];
        var instances = terrainData.treeInstances;
        for (int i = 0; i < instances.Length; i++)
        {
            float wx = instances[i].position.x * terrainSize;
            float wz = instances[i].position.z * terrainSize;
            float radius = Mathf.Max(3.5f, 4.5f * instances[i].widthScale);
            int cx = Mathf.RoundToInt(wx / cell);
            int cz = Mathf.RoundToInt(wz / cell);
            int steps = Mathf.CeilToInt(radius / cell) + 1;
            for (int dz = -steps; dz <= steps; dz++)
            for (int dx = -steps; dx <= steps; dx++)
            {
                int x = cx + dx;
                int z = cz + dz;
                if (x < 0 || z < 0 || x >= grid || z >= grid ||
                    dx * dx + dz * dz > (radius / cell) * (radius / cell))
                    continue;
                treeCover[z, x] = true;
            }
        }

        int land = 0, treeCovered = 0, meadows = 0, glades = 0;
        for (int z = 0; z < grid; z++)
        for (int x = 0; x < grid; x++)
        {
            float wx = (x + 0.5f) * cell;
            float wz = (z + 0.5f) * cell;
            float h = FinalHeight(wx, wz);
            if (h <= seaLevel)
                continue;
            land++;
            if (treeCover[z, x])
                treeCovered++;
            float canopy = ForestDensityMask(wx, wz);
            if (h < 100f && canopy < 0.28f)
                glades++;
            else if (h < grassHeightLimit && canopy < 0.44f &&
                     (ValleyMask(wx, wz) > 0.18f || ClearingMultiplier(wx, wz) < 0.55f))
                meadows++;
        }

        log.Add(string.Format(CultureInfo.InvariantCulture,
            "Land cover (256x256 estimate): tree canopy {0:0.00}%, meadow {1:0.00}%, glade {2:0.00}% of land; " +
            "meadow/glade classes use the seeded forest mask.",
            land > 0 ? 100f * treeCovered / land : 0f,
            land > 0 ? 100f * meadows / land : 0f,
            land > 0 ? 100f * glades / land : 0f));
    }

    void ValidateVegetationExclusions()
    {
        var rawTrees = terrainData.treeInstances;
        var validTrees = new List<TreeInstance>(rawTrees.Length);
        for (int i = 0; i < rawTrees.Length; i++)
        {
            float wx = rawTrees[i].position.x * terrainSize;
            float wz = rawTrees[i].position.z * terrainSize;
            if (TreeLocationAllowed(wx, wz))
                validTrees.Add(rawTrees[i]);
        }
        if (validTrees.Count != rawTrees.Length)
            terrainData.SetTreeInstances(validTrees.ToArray(), false);

        int treeViolations = 0;
        var trees = terrainData.treeInstances;
        for (int i = 0; i < trees.Length; i++)
        {
            float wx = trees[i].position.x * terrainSize;
            float wz = trees[i].position.z * terrainSize;
            if (!TreeLocationAllowed(wx, wz))
                treeViolations++;
        }

        int understoryViolations = 0;
        Transform understory = root != null ? root.Find("ForestUnderstory") : null;
        if (understory != null)
        {
            foreach (Transform item in understory)
            {
                Vector3 p = item.position;
                if (!UnderstoryLocationAllowed(p.x, p.z))
                    understoryViolations++;
            }
        }

        int flowerViolations = 0;
        Transform flowers = root != null ? root.Find("FlowerBushes") : null;
        if (flowers != null)
        {
            foreach (Transform item in flowers)
            {
                Vector3 p = item.position;
                if (!FlowerLocationAllowed(p.x, p.z))
                    flowerViolations++;
            }
        }

        int detailViolations = 0;
        int detailResolution = terrainData.detailWidth;
        for (int prototype = 0; prototype < terrainData.detailPrototypes.Length; prototype++)
        {
            int[,] detailMap = terrainData.GetDetailLayer(0, 0, detailResolution, detailResolution, prototype);
            for (int z = 0; z < detailResolution; z++)
            for (int x = 0; x < detailResolution; x++)
            {
                if (detailMap[z, x] == 0)
                    continue;
                float wx = (x + 0.5f) / detailResolution * terrainSize;
                float wz = (z + 0.5f) / detailResolution * terrainSize;
                if (!DetailLocationAllowed(wx, wz))
                    detailViolations++;
            }
        }

        log.Add("Vegetation exclusions: trees=" + treeViolations + ", understory=" + understoryViolations +
                ", flowers=" + flowerViolations + ", detail cells=" + detailViolations +
                " on prohibited paths/pads/water/slopes.");
        if (treeViolations > 0 || understoryViolations > 0 || flowerViolations > 0 || detailViolations > 0)
            AcceptanceError("Vegetation overlaps a prohibited path, pad, water area, or slope " +
                            "(trees=" + treeViolations + ", understory=" + understoryViolations +
                            ", flowers=" + flowerViolations + ", detail cells=" + detailViolations + ").");
    }

    bool TreeLocationAllowed(float wx, float wz)
    {
        float h = FinalHeight(wx, wz);
        if (h < seaLevel + 4.5f || h > 168f || SlopeDegrees(wx, wz) > treeSlopeLimit || PadInfluence(wx, wz) > 0.02f)
            return false;
        if (InsideReservoir(wx, wz))
            return false;
        int idx = IndexAt(wx, wz);
        if (pathDist != null && pathDist[idx] < pathHalf[idx] + 2.5f)
            return false;
        if (riverDist != null && riverDist[idx] < riverHalf[idx] + 2.5f)
            return false;
        if (SwampMask(wx, wz) > 0.3f && h < 20.9f)
            return false;
        return LagoonMask(wx, wz, 150f) <= 0.1f || h >= 19f;
    }

    bool DetailLocationAllowed(float wx, float wz)
    {
        if (IsDetailLocationForbidden(wx, wz))
            return false;
        LayerWeights(wx, wz);
        return weights[0] <= 0.05f && weights[1] <= 0.02f && weights[5] <= 0.05f &&
               weights[6] <= 0.05f && weights[4] <= 0.78f &&
               (weights[2] + weights[3] + weights[7]) >= 0.18f;
    }

    string TreeRegionName(float wx, float wz)
    {
        if (SwampMask(wx, wz) > 0.3f)
            return "swamp";
        float h = FinalHeight(wx, wz);
        if (h < seaLevel + 8f)
            return "beach";
        if (h >= 95f)
            return "mountain";
        if (ValleyMask(wx, wz) > 0.5f)
            return "valley";
        return "jungle";
    }

    void LogMarkerTargets()
    {
        log.Add("Marker targets (12 gameplay markers, target vs final):");
        LogMarkerTarget("CrashSite", 400f, 350f, 27f);
        LogMarkerTarget("Swamp_GuardPost2", 650f, 620f, 24f);
        LogMarkerTarget("BlockedRoad", 720f, 780f, 35f);
        LogMarkerTarget("RiverFord_FoodBunker", 900f, 880f, 35f);
        LogMarkerTarget("Valley_ArmyCamp", 1200f, 900f, 40f);
        LogMarkerTarget("BearClearing", 930f, 1185f, 70f);
        LogMarkerTarget("UniversityAnchor", 1000f, 1350f, 110f);
        LogMarkerTarget("SecondCrashField", 1650f, 1050f, 22f);
        LogMarkerTarget("CannibalCamp_Cave", 1500f, 1500f, 65f);
        LogMarkerTarget("CaveEntrance", 1566f, 1560f, float.NaN);
        LogMarkerTarget("WeaponCenter", 1050f, 1700f, 60f);
        LogMarkerTarget("MountainPeak", ReservoirCenterX + ReservoirRimRadius, ReservoirCenterZ, mountainHeight);
        LogMarkerTarget("MountainReservoir", ReservoirCenterX, ReservoirCenterZ, reservoirFloorHeight);
    }

    void LogMarkerTarget(string name, float x, float z, float target)
    {
        float final = FinalHeight(x, z);
        if (float.IsNaN(target))
        {
            log.Add(string.Format(CultureInfo.InvariantCulture,
                "  {0}: final {1:0.00} m (no design pad target).", name, final));
            return;
        }
        log.Add(string.Format(CultureInfo.InvariantCulture,
            "  {0}: target {1:0.0} m, final {2:0.00} m, delta {3:+0.00;-0.00;0.00} m.",
            name, target, final, final - target));
    }

    void LogMarkerHeight(string name, float x, float z)
    {
        log.Add(string.Format(CultureInfo.InvariantCulture,
            "Marker {0} at ({1:0}, {2:0}) height {3:0.00} m (normalized {4:0.0000}).",
            name, x, z, FinalHeight(x, z), FinalHeight(x, z) / terrainHeight));
    }

    // ------------------------------------------------------------------
    // Report
    // ------------------------------------------------------------------
    void WriteReport()
    {
        EnsureFolder(TerrainFolder);
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("# Island terrain generation report");
        sb.AppendLine();
        sb.AppendLine("Generated by `Tools > Island > Generate Terrain` on " +
                      DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + ".");
        sb.AppendLine();
        sb.AppendLine("## Parameters");
        sb.AppendLine();
        sb.AppendLine("| Parameter | Value |");
        sb.AppendLine("|---|---|");
        sb.AppendLine("| Seed | " + seed + " |");
        sb.AppendLine("| Terrain | " + terrainSize.ToString("0", CultureInfo.InvariantCulture) + " x " +
                      terrainSize.ToString("0", CultureInfo.InvariantCulture) + " m, height " +
                      terrainHeight.ToString("0", CultureInfo.InvariantCulture) + " m |");
        sb.AppendLine("| Resolution | heightmap " + heightmapRes + ", alphamap " + alphamapRes +
                      ", detail " + detailRes + " |");
        sb.AppendLine("| Detail distance | " + detailViewDistance.ToString("0", CultureInfo.InvariantCulture) + " m |");
        sb.AppendLine("| Visible detail budget | " + visibleDetailBudget + " |");
        sb.AppendLine("| Quality multiplier | " + detailQuality.ToString("0.00", CultureInfo.InvariantCulture) + " |");
        sb.AppendLine("| Sea level | " + seaLevel.ToString("0.0", CultureInfo.InvariantCulture) + " m |");
        sb.AppendLine("| Island radius | " + islandRadius.ToString("0", CultureInfo.InvariantCulture) + " m |");
        sb.AppendLine("| Scene | " + scenePath + " |");
        sb.AppendLine();
        sb.AppendLine("## Counts");
        sb.AppendLine();
        sb.AppendLine("| Item | Count |");
        sb.AppendLine("|---|---|");
        foreach (var kv in counts)
            sb.AppendLine("| " + kv.Key + " | " + kv.Value + " |");
        if (terrainData != null)
        {
            sb.AppendLine("| terrain layers | " + terrainData.terrainLayers.Length + " |");
            sb.AppendLine("| tree prototypes | " + terrainData.treePrototypes.Length + " |");
            sb.AppendLine("| tree instances | " + terrainData.treeInstances.Length + " |");
            sb.AppendLine("| detail prototypes | " + terrainData.detailPrototypes.Length + " |");
        }
        sb.AppendLine();
        sb.AppendLine("## Terrain layer coverage (land cells only)");
        sb.AppendLine();
        sb.AppendLine("| Layer | Weighted coverage of land | Dominant coverage of land |");
        sb.AppendLine("|---|---|---|");
        for (int i = 0; i < LayerDefs.Length; i++)
        {
            double landWeightedPercent = landCellTotal > 0 ? 100d * layerLandWeightSums[i] / landCellTotal : 0d;
            double landPercent = 100d * layerLandDominantCells[i] / landCellTotal;
            sb.AppendLine("| " + LayerDefs[i].name + " | " + landWeightedPercent.ToString("0.00", CultureInfo.InvariantCulture) + " | " + landPercent.ToString("0.00", CultureInfo.InvariantCulture) + " |");
        }
        sb.AppendLine();
        sb.AppendLine("## Notes");
        sb.AppendLine();
        foreach (var line in log)
            sb.AppendLine("- " + line);
        if (warnings.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("## Warnings");
            sb.AppendLine();
            foreach (var warning in warnings)
                sb.AppendLine("- " + warning);
        }

        File.WriteAllText(ReportPath, sb.ToString());
        AssetDatabase.ImportAsset(ReportPath);
    }

    // ------------------------------------------------------------------
    // Prefab helpers + pink-risk check
    // ------------------------------------------------------------------
    GameObject LoadPrefab(string path)
    {
        if (string.IsNullOrEmpty(path))
            return null;

        var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (go == null)
        {
            warnings.Add("Missing prefab: " + path);
            return null;
        }

        if (path.IndexOf("Toby Fredson", StringComparison.OrdinalIgnoreCase) >= 0)
            usedTobyAsset = true;

        if (IsPinkRisk(go))
        {
            warnings.Add("Skipped built-in/pink-risk prefab: " + path);
            return null;
        }

        return go;
    }

    /// <summary>
    /// Read-only inspection. The URP-safe packs use URP/Lit, URP/Terrain and TTFE shaders.
    /// Built-in Standard, Legacy and Nature shaders render magenta in URP, so any prefab
    /// using them is skipped. Nothing in the asset packs is modified.
    /// </summary>
    static bool IsPinkRisk(GameObject prefab)
    {
        foreach (var renderer in prefab.GetComponentsInChildren<Renderer>(true))
        {
            var materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                var mat = materials[i];
                if (mat == null || mat.shader == null)
                    continue;
                string name = mat.shader.name;
                if (name == "Standard" || name.StartsWith("Standard (", StringComparison.Ordinal) ||
                    name.StartsWith("Legacy Shaders/", StringComparison.Ordinal) ||
                    name.StartsWith("Nature/", StringComparison.Ordinal) ||
                    name.IndexOf("Particles/Standard", StringComparison.Ordinal) >= 0)
                {
                    return true;
                }
            }
        }
        return false;
    }

    void EnsureTobyController()
    {
        if (!usedTobyAsset)
            return;

        foreach (var go in targetScene.GetRootGameObjects())
        {
            if (go.name.IndexOf("GLOBAL CONTROLLER", StringComparison.OrdinalIgnoreCase) >= 0)
                return;
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.IndexOf("GLOBAL CONTROLLER", StringComparison.OrdinalIgnoreCase) >= 0)
                    return;
            }
        }

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TobyControllerPath);
        if (prefab == null)
        {
            warnings.Add("Toby global controller prefab missing: " + TobyControllerPath);
            return;
        }

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        if (instance != null)
        {
            instance.transform.SetParent(root, false);
            instance.name = "(TTFE) GLOBAL CONTROLLER";
            log.Add("Added one Toby global shader controller instance (no Toby scripts edited).");
        }
    }

    // ------------------------------------------------------------------
    // Terrain trees
    // ------------------------------------------------------------------
    void PlantTrees()
    {
        var protos = new List<TreePrototype>();
        var protoNames = new List<string>();
        var protoWeights = new List<float>();

        for (int i = 0; i < TreePaths.Length; i++)
        {
            GameObject prefab = i >= 6 ? EnsureForestDayTreePrefab(i) : LoadPrefab(TreePaths[i]);
            if (prefab == null)
                continue;
            protos.Add(new TreePrototype { prefab = prefab, bendFactor = 0.2f });
            protoNames.Add(TreeLabels[i]);
            protoWeights.Add(TreePrototypeWeight(TreeLabels[i]));
        }

        if (protos.Count == 0)
        {
            warnings.Add("No usable tree prototypes found - skipping tree planting.");
            return;
        }

        terrainData.treePrototypes = protos.ToArray();
        terrainData.RefreshPrototypes();

        var candidates = new List<Vector3>(100000);
        float step = 3.75f;
        for (float z = 6f; z < terrainSize - 6f; z += step)
        {
            for (float x = 6f; x < terrainSize - 6f; x += step)
            {
                float wx = x + ((float)rng.NextDouble() - 0.5f) * step;
                float wz = z + ((float)rng.NextDouble() - 0.5f) * step;
                float density = TreeDensity(wx, wz);
                if (density <= 0.001f || rng.NextDouble() > density)
                    continue;
                candidates.Add(new Vector3(wx, wz, PickTreePrototype(wx, wz, protoNames, protoWeights)));
            }
        }

        for (int i = candidates.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            var swap = candidates[i];
            candidates[i] = candidates[j];
            candidates[j] = swap;
        }

        int saplingBudget = Mathf.Min(saplingClusterCount * 2, treeTarget / 8);
        int matureTarget = Mathf.Max(0, treeTarget - saplingBudget);
        var instances = new List<TreeInstance>(Mathf.Min(treeTarget, candidates.Count + saplingBudget));
        var occupied = new Dictionary<long, List<Vector2>>();
        var maturePositions = new List<Vector2>();
        float spacing = Mathf.Max(2f, treeMinSpacing);
        var matureCounts = new int[protos.Count];

        for (int c = 0; c < candidates.Count && instances.Count < matureTarget; c++)
        {
            float wx = candidates[c].x;
            float wz = candidates[c].y;
            int proto = Mathf.Clamp((int)candidates[c].z, 0, protos.Count - 1);
            if (!HasSpacing(occupied, wx, wz, spacing))
                continue;

            instances.Add(CreateTreeInstance(wx, wz, proto, 0.85f + (float)rng.NextDouble() * 0.35f,
                0.7f + (float)rng.NextDouble() * 0.65f));
            AddOccupied(occupied, wx, wz, spacing);
            maturePositions.Add(new Vector2(wx, wz));
            matureCounts[proto]++;
        }

        int saplings = PlantSaplings(instances, maturePositions, protoNames, saplingBudget);
        terrainData.treeInstances = instances.ToArray();
        counts["trees"] = instances.Count;
        counts["treePrototypes"] = protos.Count;
        counts["matureTrees"] = instances.Count - saplings;
        counts["saplings"] = saplings;

        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < protoNames.Count; i++)
            sb.Append(protoNames[i] + " mature=" + matureCounts[i] + " ");
        log.Add("Trees: " + instances.Count + " total (" + (instances.Count - saplings) + " mature, " + saplings +
                " saplings), target " + treeTarget + ", spacing " + spacing.ToString("0.0", CultureInfo.InvariantCulture) +
                " m, slope limit " + treeSlopeLimit.ToString("0", CultureInfo.InvariantCulture) + " deg. " + sb);
        if (instances.Count < treeTarget)
            warnings.Add("Tree placement produced " + instances.Count + " of the requested " + treeTarget + " trees after exclusions and spacing.");
    }

    float TreePrototypeWeight(string label)
    {
        switch (label)
        {
            case "Conifer": return coniferWeight;
            case "Cypress": return cypressWeight;
            case "PineA": return pineAWeight;
            case "PineB": return pineBWeight;
            case "PineC": return pineCWeight;
            case "PineD": return pineDWeight;
            case "ShrubTree_C": return shrubTreeCWeight;
            case "ShrubTree_NR_D": return shrubTreeNRDWeight;
            default: return 0f;
        }
    }

    int PickTreePrototype(float wx, float wz, List<string> protoNames, List<float> protoWeights)
    {
        float height = HeightAt(wx, wz);
        float moisture = 0.5f + 0.5f * Fbm(wx * 0.004f, wz * 0.004f, 3, 91);
        float valley = ValleyMask(wx, wz);
        float canopy = ForestDensityMask(wx, wz);
        bool nearWater = SwampMask(wx, wz) > 0.25f ||
                         (riverDist != null && riverDist[IndexAt(wx, wz)] < 30f);
        float total = 0f;
        var adjusted = new float[protoNames.Count];
        for (int i = 0; i < protoNames.Count; i++)
        {
            float weight = Mathf.Max(0f, protoWeights[i]);
            if (protoNames[i] == "ShrubTree_C" || protoNames[i] == "ShrubTree_NR_D")
                weight *= 1f + 1.8f * valley + 1.1f * (1f - canopy);
            else if (protoNames[i] == "Cypress" && nearWater)
                weight *= 1.8f;
            else if (protoNames[i] == "Conifer" && height > 95f)
                weight *= 2f;
            else if (protoNames[i].StartsWith("Pine", StringComparison.Ordinal) && canopy > 0.62f)
                weight *= 1.25f;
            if (weight > 0f)
            {
                adjusted[i] = weight;
                total += weight;
            }
        }

        if (total <= 0f)
            return 0;
        float roll = Rand01(Mathf.FloorToInt(wx / 17f), Mathf.FloorToInt(wz / 17f), seed + 617) * total;
        for (int i = 0; i < adjusted.Length; i++)
        {
            roll -= adjusted[i];
            if (roll <= 0f)
                return i;
        }
        return adjusted.Length - 1;
    }

    TreeInstance CreateTreeInstance(float wx, float wz, int proto, float widthScale, float heightScale)
    {
        float nx = wx / terrainSize;
        float nz = wz / terrainSize;
        float ny = terrainData.GetInterpolatedHeight(nx, nz) / terrainData.size.y;
        return new TreeInstance
        {
            position = new Vector3(nx, ny, nz),
            widthScale = widthScale,
            heightScale = heightScale,
            rotation = (float)rng.NextDouble() * Mathf.PI * 2f,
            color = Color.Lerp(new Color(0.91f, 0.95f, 0.87f), new Color(1f, 1f, 0.94f), (float)rng.NextDouble()),
            lightmapColor = Color.white,
            prototypeIndex = proto,
        };
    }

    int PlantSaplings(List<TreeInstance> instances, List<Vector2> maturePositions,
        List<string> protoNames, int budget)
    {
        if (budget <= 0 || maturePositions.Count == 0)
            return 0;

        var saplingOccupied = new Dictionary<long, List<Vector2>>();
        for (int i = 0; i < maturePositions.Count; i++)
            AddOccupied(saplingOccupied, maturePositions[i].x, maturePositions[i].y, 2.4f);
        var protoWeights = BuildTreeWeights(protoNames);
        int placed = 0;
        int attempts = 0;
        int maxAttempts = Mathf.Max(1, saplingClusterCount) * 12;
        while (placed < budget && attempts++ < maxAttempts)
        {
            Vector2 parent = maturePositions[rng.Next(maturePositions.Count)];
            float angle = (float)rng.NextDouble() * Mathf.PI * 2f;
            float radius = 5f + (float)rng.NextDouble() * 13f;
            float wx = parent.x + Mathf.Cos(angle) * radius;
            float wz = parent.y + Mathf.Sin(angle) * radius;
            float canopy = ForestDensityMask(wx, wz);
            if (canopy < 0.24f || canopy > 0.78f || TreeDensity(wx, wz) <= 0.001f)
                continue;

            int proto = PickTreePrototype(wx, wz, protoNames, protoWeights);
            const float saplingSpacing = 2.4f;
            if (!HasSpacing(saplingOccupied, wx, wz, saplingSpacing))
                continue;

            float widthScale = 0.2f + (float)rng.NextDouble() * 0.35f;
            float heightScale = 0.2f + (float)rng.NextDouble() * 0.35f;
            instances.Add(CreateTreeInstance(wx, wz, proto, widthScale, heightScale));
            AddOccupied(saplingOccupied, wx, wz, saplingSpacing);
            placed++;
        }
        return placed;
    }

    List<float> BuildTreeWeights(List<string> protoNames)
    {
        var result = new List<float>(protoNames.Count);
        for (int i = 0; i < protoNames.Count; i++)
            result.Add(TreePrototypeWeight(protoNames[i]));
        return result;
    }

    float ForestDensityMask(float wx, float wz)
    {
        float broad = 0.5f + 0.5f * Fbm(wx * 0.0038f + seed * 0.001f,
                                       wz * 0.0038f - seed * 0.0007f, 3, seed + 601);
        float brokenCanopy = 0.5f + 0.5f * Fbm(wx * 0.0105f, wz * 0.0105f, 2, seed + 607);
        return Mathf.Clamp01(broad * 0.78f + brokenCanopy * 0.22f);
    }

    float ForestEdgeMask(float wx, float wz)
    {
        return 1f - SmoothRange(0.08f, 0.32f, Mathf.Abs(ForestDensityMask(wx, wz) - 0.5f));
    }

    float TreeDensity(float wx, float wz)
    {
        float h = HeightAt(wx, wz);
        if (h < seaLevel + 4.5f || h > 168f || InsideReservoir(wx, wz))
            return 0f;
        if (SlopeDegrees(wx, wz) > treeSlopeLimit)
            return 0f;
        if (PadInfluence(wx, wz) > 0.02f)
            return 0f;

        int idx = IndexAt(wx, wz);
        if (pathDist != null && pathDist[idx] < pathHalf[idx] + 2.5f)
            return 0f;
        if (riverDist != null && riverDist[idx] < riverHalf[idx] + 2.5f)
            return 0f;
        if (SwampMask(wx, wz) > 0.3f && h < 20.9f)
            return 0f;
        if (LagoonMask(wx, wz, 150f) > 0.1f && h < 19f)
            return 0f;

        float density;
        if (h < seaLevel + 8f)
            density = 0.035f * beachTreeDensity;
        else if (h < 95f)
        {
            float lowlandDensity = 0.78f + 0.22f * (0.5f + 0.5f * Fbm(wx * 0.01f, wz * 0.01f, 3, 93));
            density = lowlandDensity * Mathf.Lerp(jungleTreeDensity, valleyTreeDensity, ValleyMask(wx, wz));
        }
        else if (h < 135f)
            density = 0.24f * mountainTreeDensity;
        else
            density = 0.07f * mountainTreeDensity;

        density *= Mathf.Lerp(0.08f, 1.28f, ForestDensityMask(wx, wz));
        density *= ClearingMultiplier(wx, wz);
        return Mathf.Clamp01(density);
    }

    float ClearingMultiplier(float wx, float wz)
    {
        float m = 1f;
        m *= Mathf.Lerp(0.12f, 1f, SmoothRange(80f, 170f, Vector2.Distance(new Vector2(wx, wz), new Vector2(1200f, 900f))));
        m *= Mathf.Lerp(0.1f, 1f, SmoothRange(35f, 75f, Vector2.Distance(new Vector2(wx, wz), new Vector2(950f, 1250f))));
        m *= Mathf.Lerp(0.03f, 1f, SmoothRange(90f, 170f, Vector2.Distance(new Vector2(wx, wz), new Vector2(1000f, 1350f))));
        m *= Mathf.Lerp(0.1f, 1f, SmoothRange(45f, 95f, Vector2.Distance(new Vector2(wx, wz), new Vector2(1650f, 1050f))));
        m *= Mathf.Lerp(0.1f, 1f, SmoothRange(40f, 85f, Vector2.Distance(new Vector2(wx, wz), new Vector2(1500f, 1500f))));
        m *= Mathf.Lerp(0.1f, 1f, SmoothRange(55f, 105f, Vector2.Distance(new Vector2(wx, wz), new Vector2(1050f, 1700f))));
        return m;
    }

    float ValleyMask(float wx, float wz)
    {
        float distance = Vector2.Distance(new Vector2(wx, wz), new Vector2(1200f, 900f));
        return 1f - SmoothRange(220f, 440f, distance);
    }

    int IndexAt(float wx, float wz)
    {
        int x = Mathf.Clamp(Mathf.RoundToInt(wx / cellSize), 0, res - 1);
        int z = Mathf.Clamp(Mathf.RoundToInt(wz / cellSize), 0, res - 1);
        return z * res + x;
    }

    static long CellKey(int x, int y)
    {
        return ((long)x << 32) ^ (uint)y;
    }

    bool HasSpacing(Dictionary<long, List<Vector2>> occupied, float wx, float wz, float spacing)
    {
        int cx = Mathf.FloorToInt(wx / spacing);
        int cz = Mathf.FloorToInt(wz / spacing);
        float sqr = spacing * spacing;

        for (int dz = -1; dz <= 1; dz++)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                List<Vector2> list;
                if (!occupied.TryGetValue(CellKey(cx + dx, cz + dz), out list))
                    continue;
                for (int i = 0; i < list.Count; i++)
                {
                    if ((list[i] - new Vector2(wx, wz)).sqrMagnitude < sqr)
                        return false;
                }
            }
        }
        return true;
    }

    void AddOccupied(Dictionary<long, List<Vector2>> occupied, float wx, float wz, float spacing)
    {
        int cx = Mathf.FloorToInt(wx / spacing);
        int cz = Mathf.FloorToInt(wz / spacing);
        long key = CellKey(cx, cz);
        List<Vector2> list;
        if (!occupied.TryGetValue(key, out list))
        {
            list = new List<Vector2>(8);
            occupied[key] = list;
        }
        list.Add(new Vector2(wx, wz));
    }

    // ------------------------------------------------------------------
    // Terrain detail (grass + ferns)
    // ------------------------------------------------------------------
    void PlantUnderstory()
    {
        if (understoryTarget <= 0)
            return;

        var prefabs = LoadPrefabList(UnderstoryPaths);
        if (prefabs.Count == 0)
        {
            warnings.Add("No usable understory prefabs found - skipping understory placement.");
            return;
        }

        var matureTrees = terrainData.treeInstances;
        var anchors = new List<Vector2>();
        if (matureTrees != null)
        {
            for (int i = 0; i < matureTrees.Length; i++)
            {
                if (matureTrees[i].heightScale >= 0.6f)
                    anchors.Add(new Vector2(matureTrees[i].position.x * terrainSize, matureTrees[i].position.z * terrainSize));
            }
        }

        var group = new GameObject("ForestUnderstory");
        group.transform.SetParent(root, false);
        var speciesCounts = new Dictionary<string, int>();
        var regionCounts = new Dictionary<string, int>();
        var regionSpeciesCounts = new Dictionary<string, int>();
        int placed = 0;
        int attempts = 0;
        int maxAttempts = Mathf.Max(1, understoryTarget) * 36;
        while (placed < understoryTarget && attempts++ < maxAttempts)
        {
            float wx;
            float wz;
            double locationRoll = rng.NextDouble();
            bool underCanopy = anchors.Count > 0 && locationRoll < 0.5;
            if (underCanopy)
            {
                Vector2 anchor = anchors[rng.Next(anchors.Count)];
                float angle = (float)rng.NextDouble() * Mathf.PI * 2f;
                float radius = 2f + (float)rng.NextDouble() * 12f;
                wx = anchor.x + Mathf.Cos(angle) * radius;
                wz = anchor.y + Mathf.Sin(angle) * radius;
            }
            else if (locationRoll < 0.82)
            {
                float angle = (float)rng.NextDouble() * Mathf.PI * 2f;
                float radius = 220f + (float)rng.NextDouble() * 170f;
                wx = 1200f + Mathf.Cos(angle) * radius;
                wz = 900f + Mathf.Sin(angle) * radius;
            }
            else
            {
                wx = 25f + (float)rng.NextDouble() * (terrainSize - 50f);
                wz = 25f + (float)rng.NextDouble() * (terrainSize - 50f);
            }

            if (!UnderstoryLocationAllowed(wx, wz))
                continue;
            float canopy = ForestDensityMask(wx, wz);
            float density = Mathf.Lerp(jungleFloorDetailDensity, forestEdgeDetailDensity, ForestEdgeMask(wx, wz));
            float meadowInterior = 1f - SmoothRange(100f, 220f, Vector2.Distance(new Vector2(wx, wz), new Vector2(1200f, 900f)));
            density *= Mathf.Lerp(1f, 0.25f, meadowInterior);
            if (rng.NextDouble() > Mathf.Clamp01(Mathf.Lerp(0.08f, 0.82f, canopy) * density))
                continue;

            var prefab = prefabs[rng.Next(prefabs.Count)];
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group.transform);
            if (instance == null)
                continue;

            float size = prefab.name.StartsWith("ShrubTree", StringComparison.Ordinal) ?
                0.32f + (float)rng.NextDouble() * 0.42f : 0.65f + (float)rng.NextDouble() * 0.65f;
            instance.transform.position = new Vector3(wx, FinalHeight(wx, wz), wz);
            instance.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
            instance.transform.localScale = Vector3.one * size;
            instance.name = prefab.name + "_" + placed.ToString("0000");
            int previous;
            speciesCounts.TryGetValue(prefab.name, out previous);
            speciesCounts[prefab.name] = previous + 1;
            string region = TreeRegionName(wx, wz);
            regionCounts[region] = regionCounts.ContainsKey(region) ? regionCounts[region] + 1 : 1;
            string regionSpecies = region + "_" + prefab.name;
            regionSpeciesCounts[regionSpecies] = regionSpeciesCounts.ContainsKey(regionSpecies) ? regionSpeciesCounts[regionSpecies] + 1 : 1;
            placed++;
        }

        counts["understoryInstances"] = placed;
        foreach (var species in speciesCounts)
        {
            counts["understory_" + species.Key] = species.Value;
            log.Add("Understory species=" + species.Key + " instances=" + species.Value + ".");
        }
        foreach (var region in regionCounts)
        {
            counts["understoryRegion_" + region.Key] = region.Value;
            log.Add("Understory region=" + region.Key + " instances=" + region.Value + ".");
        }
        foreach (var regionSpecies in regionSpeciesCounts)
            log.Add("Understory region/species=" + regionSpecies.Key + " instances=" + regionSpecies.Value + ".");
        log.Add("Understory: " + placed + " of " + understoryTarget + " requested prefab instances; " +
                (anchors.Count > 0 ? "biased toward mature-tree canopy" : "uniform candidate locations") + ".");
        if (placed < understoryTarget)
            warnings.Add("Understory placement produced " + placed + " of the requested " + understoryTarget + " prefabs after exclusions.");
    }

    bool UnderstoryLocationAllowed(float wx, float wz)
    {
        if (IsBeachCell(wx, wz))
            return false;
        if (wx < 0f || wz < 0f || wx >= terrainSize || wz >= terrainSize)
            return false;
        float height = HeightAt(wx, wz);
        if (height < seaLevel + 4.5f || height > grassHeightLimit || SlopeDegrees(wx, wz) > 30f)
            return false;
        if (PadInfluence(wx, wz) > 0.02f)
            return false;
        int idx = IndexAt(wx, wz);
        if (pathDist != null && pathDist[idx] < pathHalf[idx] + 2.5f)
            return false;
        if (riverDist != null && riverDist[idx] < riverHalf[idx] + 2.5f)
            return false;
        if ((SwampMask(wx, wz) > 0.12f && height < 20.9f) || LagoonMask(wx, wz, 150f) > 0.1f && height < 19f)
            return false;
        LayerWeights(wx, wz);
        return weights[0] <= 0.05f && weights[1] <= 0.02f && weights[4] < 0.7f &&
               weights[5] <= 0.05f && weights[6] <= 0.05f;
    }

    void PaintDetails()
    {
        EnsureFolder(DetailFolder);

        var protos = new List<DetailPrototype>();
        var protoNames = new List<string>();
        BuildDetailPrototypes(protos, protoNames);

        if (protos.Count == 0)
        {
            counts["detailPrototypes"] = 0;
            counts["detailNonZeroCells"] = 0;
            counts["detailInstances"] = 0;
            warnings.Add("No detail prototypes could be built - skipping grass/ferns.");
            AcceptanceError("Terrain detail vegetation total 0 is below the minimum 100000-instance threshold.");
            return;
        }

        if (protos.Count > 16)
        {
            warnings.Add("Detail prototype list exceeded Unity's 16-prototype limit; excess entries were omitted.");
            protos.RemoveRange(16, protos.Count - 16);
            protoNames.RemoveRange(16, protoNames.Count - 16);
        }
        const int expectedPrototypeCount = 16;
        if (protos.Count < expectedPrototypeCount)
            warnings.Add("Only " + protos.Count + " of the " + expectedPrototypeCount + " ground-cover prototypes could be loaded.");
        if (protos.Count != expectedPrototypeCount)
            AcceptanceError("The ground-cover set requires " + expectedPrototypeCount + " prototypes; found " + protos.Count + ".");

        terrainData.detailPrototypes = protos.ToArray();
        terrainData.RefreshPrototypes();

        int dres = terrainData.detailWidth;
        float detailCellSize = terrainSize / dres;
        float detailCellArea = detailCellSize * detailCellSize;
        var layers = new int[protos.Count][,];
        var prototypeCounts = new long[protos.Count];
        var prototypeCellCounts = new long[protos.Count];
        var occupiedCells = new bool[dres, dres];
        var regionNames = new[] { "jungle", "valley", "mountain", "swamp", "beach" };
        var regionInstanceCounts = new long[regionNames.Length];
        var tallGrassRegionCounts = new long[regionNames.Length];
        long nonZeroCells = 0;
        for (int i = 0; i < protos.Count; i++)
            layers[i] = new int[dres, dres];

        // Categorise the fixed prototype set by name so placement can mix short, medium and
        // tall grasses with clustered heather, ferns and bushes.
        var greenGrass = new List<int>();
        var shortGrass = new List<int>();
        var mediumGrass = new List<int>();
        var tallGrass = new List<int>();
        var dryGrass = new List<int>();
        var heather = new List<int>();
        var ferns = new List<int>();
        var bushes = new List<int>();
        var shrubs = new List<int>();
        var prominentGrass = new List<int>();
        var isProminentGrass = new bool[protos.Count];
        for (int i = 0; i < protos.Count; i++)
        {
            string name = protoNames[i];
            bool isDry = name.IndexOf("Dry", StringComparison.OrdinalIgnoreCase) >= 0;
            bool isFern = name.IndexOf("Fern", StringComparison.OrdinalIgnoreCase) >= 0;
            bool isHeather = name.IndexOf("Heather", StringComparison.OrdinalIgnoreCase) >= 0;
            bool isBush = name.IndexOf("Bush", StringComparison.OrdinalIgnoreCase) >= 0;
            bool isShrub = name.IndexOf("Shrub", StringComparison.OrdinalIgnoreCase) >= 0;
            if (isFern)
            {
                ferns.Add(i);
            }
            else if (isHeather || isBush || isShrub)
            {
                if (isHeather)
                    heather.Add(i);
                else if (isBush)
                    bushes.Add(i);
                else
                    shrubs.Add(i);
            }
            else if (isDry)
            {
                dryGrass.Add(i);
                if (name.IndexOf("Dry_A", StringComparison.OrdinalIgnoreCase) >= 0)
                    shortGrass.Add(i);
                else if (name.IndexOf("Dry_C", StringComparison.OrdinalIgnoreCase) >= 0)
                    tallGrass.Add(i);
                else
                    mediumGrass.Add(i);
            }
            else if (name.IndexOf("Grass", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                greenGrass.Add(i);
                if (name.IndexOf("Grass_A", StringComparison.OrdinalIgnoreCase) >= 0)
                    shortGrass.Add(i);
                else if (name.IndexOf("Grass_B", StringComparison.OrdinalIgnoreCase) >= 0)
                    mediumGrass.Add(i);
                else
                {
                    tallGrass.Add(i);
                    prominentGrass.Add(i);
                    isProminentGrass[i] = true;
                }
            }
        }

        // Coarse pre-pass: estimate the painted total and uniformly scale all densities if the
        // budget is exceeded. This keeps the map complete instead of clipping it at a hard cutoff.
        const int estimateGrid = 128;
        float estimateCell = terrainSize / estimateGrid;
        double estimatedInstances = 0d;
        for (int z = 0; z < estimateGrid; z++)
        {
            float wz = (z + 0.5f) * estimateCell;
            for (int x = 0; x < estimateGrid; x++)
            {
                float wx = (x + 0.5f) * estimateCell;
                estimatedInstances += DetailDensity(wx, wz) * estimateCell * estimateCell;
            }
        }
        float instanceScale = 1f;
        if (estimatedInstances > maxDetailInstances && estimatedInstances > 0d)
            instanceScale = maxDetailInstances / (float)estimatedInstances;
        counts["detailInstanceScalePercent"] = Mathf.RoundToInt(instanceScale * 100f);

        // Region land area, sampled coarsely, so instances per square metre are reported over
        // the whole region rather than only the grass-eligible cells.
        const int regionGrid = 192;
        float regionCell = terrainSize / regionGrid;
        var regionLandArea = new double[regionNames.Length];
        for (int z = 0; z < regionGrid; z++)
        {
            float wz = (z + 0.5f) * regionCell;
            for (int x = 0; x < regionGrid; x++)
            {
                float wx = (x + 0.5f) * regionCell;
                if (HeightAt(wx, wz) <= seaLevel)
                    continue;
                int regionIndex = Array.IndexOf(regionNames, TreeRegionName(wx, wz));
                if (regionIndex >= 0)
                    regionLandArea[regionIndex] += regionCell * regionCell;
            }
        }

        long total = 0;
        long safetyBudget = maxDetailInstances + maxDetailInstances / 20L;
        long riverBankGrassInstances = 0;
        long wadingReachGrassInstances = 0;

        for (int z = 0; z < dres; z++)
        {
            float wz = (z + 0.5f) / dres * terrainSize;
            for (int x = 0; x < dres; x++)
            {
                float wx = (x + 0.5f) / dres * terrainSize;
                float density = DetailDensity(wx, wz);
                if (density <= 0.0001f)
                    continue;

                float expectedCount = density * detailCellArea * instanceScale;
                int count = Mathf.FloorToInt(expectedCount);
                uint densityHash = Hash01(x, z, 89);
                if (densityHash / 16777215f < expectedCount - count)
                    count++;
                count = Mathf.Clamp(count, 0, Mathf.Max(1, maxPlantsPerCell));
                if (count <= 0)
                    continue;

                bool fernRegion = ferns.Count > 0 &&
                    (SwampMask(wx, wz) > 0.12f || weights[2] > 0.30f || ForestDensityMask(wx, wz) > 0.62f);
                int regionIndex = Array.IndexOf(regionNames, TreeRegionName(wx, wz));
                int cellIndex = IndexAt(wx, wz);
                float riverBankOffset = riverDist != null && riverHalf[cellIndex] > 0f
                    ? riverDist[cellIndex] - riverHalf[cellIndex]
                    : float.MaxValue;
                bool nearRiverBank = riverBankOffset >= 0.8f && riverBankOffset <= 18f;
                bool nearWadingBank = nearRiverBank && IsNearWadingReach(wx, wz, 55f);
                bool nearPath = pathDist != null && pathDist[cellIndex] < pathHalf[cellIndex] + 12f;
                bool meadow = ValleyMask(wx, wz) > 0.35f || ClearingMultiplier(wx, wz) < 0.65f;
                float dryPatch = 0.5f + 0.5f * Fbm(wx * 0.028f, wz * 0.028f, 2, seed + 653);
                float shrubNoise = 0.5f + 0.5f * Fbm(wx * 0.045f + 11f, wz * 0.045f - 4f, 2, seed + 671);
                float shrubCluster = SmoothRange(0.56f, 0.80f, shrubNoise);
                float shrubChance = Mathf.Lerp(0.22f, 0.45f, shrubCluster);
                float fernNoise = 0.5f + 0.5f * Fbm(wx * 0.040f - 8f, wz * 0.040f + 5f, 2, seed + 673);
                float fernChance = Mathf.Lerp(0.18f, 0.48f, SmoothRange(0.35f, 0.80f, fernNoise));

                for (int k = 0; k < count && total < safetyBudget; k++)
                {
                    uint hash = Hash01(x * 13 + k, z * 17 + k * 7, 97);
                    uint roll = hash % 100u;
                    int layer;
                    if (nearWadingBank && shortGrass.Count > 0 && roll < 85u)
                    {
                        layer = shortGrass[(int)(hash % (uint)shortGrass.Count)];
                        wadingReachGrassInstances++;
                    }
                    else if (nearRiverBank && shortGrass.Count > 0 && roll < 82u)
                    {
                        layer = shortGrass[(int)(hash % (uint)shortGrass.Count)];
                        riverBankGrassInstances++;
                    }
                    else if (fernChance > 0f && roll < (uint)Mathf.RoundToInt(fernChance * 100f) && ferns.Count > 0)
                    {
                        layer = ferns[(int)((hash >> 8) % (uint)ferns.Count)];
                    }
                    else if (shrubChance > 0.02f && roll < (uint)Mathf.RoundToInt(shrubChance * 100f))
                    {
                        uint shrubRoll = (hash >> 8) % 100u;
                        if (shrubRoll < 12u && shrubs.Count > 0)
                            layer = shrubs[(int)(shrubRoll % (uint)shrubs.Count)];
                        else if (shrubRoll < 46u && heather.Count > 0)
                            layer = heather[(int)(shrubRoll % (uint)heather.Count)];
                        else if (bushes.Count > 0)
                            layer = bushes[(int)(shrubRoll % (uint)bushes.Count)];
                        else
                            layer = heather.Count > 0 ? heather[0] : greenGrass[0];
                    }
                    else if (dryGrass.Count > 0 && dryPatch > 0.60f && roll < 60u)
                    {
                        layer = dryGrass[(int)(hash % (uint)dryGrass.Count)];
                    }
                    else if (nearPath && shortGrass.Count > 0)
                    {
                        layer = shortGrass[(int)(hash % (uint)shortGrass.Count)];
                    }
                    else if (prominentGrass.Count > 0 && roll < 44u)
                    {
                        layer = prominentGrass[(int)(hash % (uint)prominentGrass.Count)];
                    }
                    else if (tallGrass.Count > 0 && roll < 76u)
                    {
                        layer = tallGrass[(int)(hash % (uint)tallGrass.Count)];
                    }
                    else if (mediumGrass.Count > 0 && roll < 74u)
                    {
                        layer = mediumGrass[(int)(hash % (uint)mediumGrass.Count)];
                    }
                    else if (shortGrass.Count > 0)
                    {
                        layer = shortGrass[(int)(hash % (uint)shortGrass.Count)];
                    }
                    else
                    {
                        layer = (int)(hash % (uint)greenGrass.Count);
                    }

                    if (layers[layer][z, x] == 0)
                        prototypeCellCounts[layer]++;
                    if (!occupiedCells[z, x])
                    {
                        occupiedCells[z, x] = true;
                        nonZeroCells++;
                    }
                    layers[layer][z, x]++;
                    prototypeCounts[layer]++;
                    if (regionIndex >= 0)
                    {
                        regionInstanceCounts[regionIndex]++;
                        if (isProminentGrass[layer])
                            tallGrassRegionCounts[regionIndex]++;
                    }
                    total++;
                }
                if (total >= safetyBudget)
                    break;
            }
            if (total >= safetyBudget)
                break;
        }
        if (total >= safetyBudget)
            warnings.Add("Detail painting reached the safety budget of " + safetyBudget + " instances; the pre-pass scale may be too high.");

        int exclusionViolations = 0;
        for (int z = 0; z < dres; z++)
        {
            for (int x = 0; x < dres; x++)
            {
                if (!occupiedCells[z, x])
                    continue;
                float wx = (x + 0.5f) / dres * terrainSize;
                float wz = (z + 0.5f) / dres * terrainSize;
                if (IsDetailLocationForbidden(wx, wz))
                    exclusionViolations++;
            }
        }
        counts["detailExclusionViolations"] = exclusionViolations;
        if (exclusionViolations > 0)
            AcceptanceError("Terrain detail map contains " + exclusionViolations + " cells on exclusion zones.");
        else
            log.Add("Detail exclusion validation: 0 occupied cells on paths, pads, river, water, sand, rock or slopes above 35 degrees.");

        long prominentGrassInstances = 0;
        for (int i = 0; i < prominentGrass.Count; i++)
            prominentGrassInstances += prototypeCounts[prominentGrass[i]];
        counts["detailTallGrassInstances"] = (int)Math.Min(prominentGrassInstances, int.MaxValue);
        int valleyRegionIndex = Array.IndexOf(regionNames, "valley");
        long valleyTallGrassInstances = valleyRegionIndex >= 0 ? tallGrassRegionCounts[valleyRegionIndex] : 0;
        counts["detailTallGrassValleyInstances"] = (int)Math.Min(valleyTallGrassInstances, int.MaxValue);
        counts["detailRiverBankGrassInstances"] = (int)Math.Min(riverBankGrassInstances, int.MaxValue);
        counts["detailWadingReachGrassInstances"] = (int)Math.Min(wadingReachGrassInstances, int.MaxValue);
        log.Add("River-bank grass: " + riverBankGrassInstances + " short-grass instances.");
        log.Add("Wading-reach grass: " + wadingReachGrassInstances + " short-grass instances.");
        log.Add("Valley detail total: " + (valleyRegionIndex >= 0 ? regionInstanceCounts[valleyRegionIndex] : 0) + " instances.");
        log.Add("Tall meadow grass: " + prominentGrassInstances + " selected tall-green instances total, " +
                valleyTallGrassInstances + " in valley; valley selection favors regular green grass with additional tall-prefab variation.");
        if (valleyTallGrassInstances == 0 || prominentGrass.Count == 0)
            AcceptanceError("Tall meadow grass prototypes are missing or have no instances in the valley meadow.");

        for (int i = 0; i < protos.Count; i++)
        {
            terrainData.SetDetailLayer(0, 0, i, layers[i]);
            counts["detail_" + protoNames[i]] = (int)Math.Min(prototypeCounts[i], int.MaxValue);
            counts["detailCells_" + protoNames[i]] = (int)Math.Min(prototypeCellCounts[i], int.MaxValue);
            log.Add("Detail " + protoNames[i] + ": " + prototypeCellCounts[i] + " non-zero cells, " +
                    prototypeCounts[i] + " instances; mode " + protos[i].renderMode + " mesh instancing=" + protos[i].useInstancing + ".");
        }

        double totalLandArea = 0d;
        for (int r = 0; r < regionNames.Length; r++)
            totalLandArea += regionLandArea[r];
        double totalDensity = totalLandArea > 0d ? total / totalLandArea : 0d;
        double visibleArea = Math.PI * detailViewDistance * detailViewDistance;
        double visibleEstimate = totalDensity * visibleArea;
        float visibleFraction = Mathf.Clamp01(visibleDetailBudget / (float)Math.Max(1d, visibleEstimate));
        terrain.detailObjectDistance = detailViewDistance;
        terrain.detailObjectDensity = visibleFraction;

        counts["detailPrototypes"] = protos.Count;
        counts["detailNonZeroCells"] = (int)Math.Min(nonZeroCells, int.MaxValue);
        counts["detailInstances"] = (int)Math.Min(total, int.MaxValue);
        counts["detailVisibleEstimate"] = (int)Math.Min(Math.Round(visibleEstimate), int.MaxValue);
        counts["detailVisibleFractionPercent"] = Mathf.RoundToInt(visibleFraction * 100f);
        log.Add("Details: " + protos.Count + " prototypes (" + greenGrass.Count + " green grass, " +
                (dryGrass.Count + shortGrass.Count + mediumGrass.Count + tallGrass.Count) + " height classes, " +
                ferns.Count + " fern, " + (heather.Count + bushes.Count + shrubs.Count) + " shrub), " +
                nonZeroCells + " non-zero cells, " + total + " painted instances at " + totalDensity.ToString("0.00", CultureInfo.InvariantCulture) +
                " instances/m2 over " + totalLandArea.ToString("0", CultureInfo.InvariantCulture) + " m2 land.");
        if (forestThickness == ForestThickness.Medium && visibleEstimate > 250000d)
            warnings.Add("Medium preset visible detail estimate (" + visibleEstimate.ToString("0", CultureInfo.InvariantCulture) + ") exceeds 250,000.");
        long estTriangles = (long)Math.Round(visibleEstimate * 28d);
        counts["detailVisibleTrianglesEstimate"] = (int)Math.Min(estTriangles, int.MaxValue);
        if (estTriangles > maxTrianglesBudget)
            warnings.Add("Estimated visible detail triangles (" + estTriangles + ") exceed budget (" + maxTrianglesBudget + ").");
        log.Add("Estimated visible detail triangles at " + detailViewDistance.ToString("0", CultureInfo.InvariantCulture) + " m: " + estTriangles + " (budget " + maxTrianglesBudget + ").");
        log.Add("Detail distance " + detailViewDistance.ToString("0", CultureInfo.InvariantCulture) + " m, visible estimate " +
                visibleEstimate.ToString("0", CultureInfo.InvariantCulture) + " instances, budget " + visibleDetailBudget +
                ", terrain detail density " + visibleFraction.ToString("0.00", CultureInfo.InvariantCulture) + ".");
        for (int r = 0; r < regionNames.Length; r++)
        {
            double regionArea = regionLandArea[r];
            double perM2 = regionArea > 0d ? regionInstanceCounts[r] / regionArea : 0d;
            counts["detailRegionPerM2_" + regionNames[r]] = Mathf.RoundToInt((float)perM2);
            log.Add("Detail region=" + regionNames[r] + " instances=" + regionInstanceCounts[r] +
                    " area=" + regionArea.ToString("0", CultureInfo.InvariantCulture) + " m2, " +
                    perM2.ToString("0.00", CultureInfo.InvariantCulture) + " instances/m2.");
            log.Add("Tall grass region=" + regionNames[r] + " instances=" + tallGrassRegionCounts[r] + ".");
            if (regionNames[r] == "valley" && regionArea > 2500d && perM2 < 1.5d)
                AcceptanceError("Meadow (valley) grass density " + perM2.ToString("0.00", CultureInfo.InvariantCulture) +
                                " instances/m2 is below the 1.50 minimum.");
        }
        if (total < 100000)
            AcceptanceError("Terrain detail vegetation total " + total + " is below the minimum 100000-instance threshold.");
    }

    void BuildDetailPrototypes(List<DetailPrototype> protos, List<string> protoNames)
    {
        for (int i = 0; i < DetailPrototypePaths.Length; i++)
        {
            string path = DetailPrototypePaths[i];
            var prefab = GetDetailPrefab(path);
            if (prefab == null)
                continue;

            float minWidth;
            float maxWidth;
            float minHeight;
            float maxHeight;
            DetailPrototypeSize(path, out minWidth, out maxWidth, out minHeight, out maxHeight);
            protos.Add(MakeDetail(prefab, minWidth, maxWidth, minHeight, maxHeight));
            protoNames.Add("ground_" + Path.GetFileNameWithoutExtension(path));
        }
    }

    static void DetailPrototypeSize(string path, out float minWidth, out float maxWidth, out float minHeight, out float maxHeight)
    {
        string name = Path.GetFileNameWithoutExtension(path);
        if (name.IndexOf("Grass_A", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            minWidth = 0.60f; maxWidth = 0.95f; minHeight = 0.55f; maxHeight = 0.95f;
        }
        else if (name.IndexOf("Grass_B", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            minWidth = 0.75f; maxWidth = 1.10f; minHeight = 0.80f; maxHeight = 1.35f;
        }
        else if (name.IndexOf("Grass_C", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            minWidth = 0.85f; maxWidth = 1.25f; minHeight = 1.20f; maxHeight = 2.05f;
        }
        else if (name.IndexOf("Grass_D", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            minWidth = 0.80f; maxWidth = 1.15f; minHeight = 0.95f; maxHeight = 1.65f;
        }
        else if (name.IndexOf("GrassDry_A", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            minWidth = 0.55f; maxWidth = 0.90f; minHeight = 0.45f; maxHeight = 0.85f;
        }
        else if (name.IndexOf("GrassDry_B", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            minWidth = 0.70f; maxWidth = 1.05f; minHeight = 0.70f; maxHeight = 1.25f;
        }
        else if (name.IndexOf("GrassDry_C", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            minWidth = 0.80f; maxWidth = 1.20f; minHeight = 0.95f; maxHeight = 1.70f;
        }
        else if (name.IndexOf("Heather", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            minWidth = 0.65f; maxWidth = 1.10f; minHeight = 0.35f; maxHeight = 0.80f;
        }
        else if (name.IndexOf("Fern", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            minWidth = 0.75f; maxWidth = 1.15f; minHeight = 0.65f; maxHeight = 1.55f;
        }
        else if (name.IndexOf("Bush", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 name.IndexOf("Shrub", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            minWidth = 0.80f; maxWidth = 1.60f; minHeight = 0.80f; maxHeight = 1.80f;
        }
        else
        {
            minWidth = 0.85f; maxWidth = 1.30f; minHeight = 0.90f; maxHeight = 1.90f;
        }
    }


    void ReapplyGrassAndMeadow()
    {
        Scene scene = SceneManager.GetActiveScene();
        Terrain targetTerrain = FindGeneratedTerrain(scene);
        if (targetTerrain == null || targetTerrain.terrainData == null)
        {
            Debug.LogError("[Island] Re-apply Grass and Meadow requires the generated island scene to be active.");
            return;
        }

        TerrainData data = targetTerrain.terrainData;
        DetailPrototype[] previousPrototypes = data.detailPrototypes;
        if (previousPrototypes == null || previousPrototypes.Length == 0)
        {
            Debug.LogError("[Island] Re-apply Grass and Meadow found no existing detail prototypes to remap. Run Generate Terrain first.");
            return;
        }

        int width = data.detailWidth;
        int height = data.detailHeight;
        var oldLayers = new int[previousPrototypes.Length][,];
        var oldCategories = new int[previousPrototypes.Length];
        for (int i = 0; i < previousPrototypes.Length; i++)
        {
            GameObject oldPrefab = previousPrototypes[i] != null ? previousPrototypes[i].prototype : null;
            int category = GetDetailCategory(oldPrefab != null ? oldPrefab.name : string.Empty);
            if (category < 0)
            {
                Debug.LogError("[Island] Cannot safely remap unknown detail prototype at index " + i + ". Re-apply made no changes.");
                return;
            }
            oldCategories[i] = category;
            oldLayers[i] = data.GetDetailLayer(0, 0, width, height, i);
        }

        var newPrototypes = new List<DetailPrototype>();
        var newNames = new List<string>();
        BuildDetailPrototypes(newPrototypes, newNames);
        if (newPrototypes.Count != 16)
        {
            Debug.LogError("[Island] Re-apply expected 16 ground-cover prototypes but found " + newPrototypes.Count + ". Check that all source prefabs are available.");
            return;
        }

        var targetIndices = new[] { new List<int>(), new List<int>(), new List<int>(), new List<int>() };
        var usedCategories = new bool[targetIndices.Length];
        for (int i = 0; i < oldLayers.Length; i++)
        {
            if (oldCategories[i] >= 0)
                usedCategories[oldCategories[i]] = true;
        }
        for (int i = 0; i < newNames.Count; i++)
        {
            int category = GetDetailCategory(newNames[i]);
            if (category >= 0)
                targetIndices[category].Add(i);
        }
        for (int category = 0; category < targetIndices.Length; category++)
        {
            if (!usedCategories[category])
                continue;
            if (targetIndices[category].Count == 0)
            {
                Debug.LogError("[Island] Re-apply found occupied instances for detail category " + category + " but no target prototype.");
                return;
            }
        }

        var newLayers = new int[newPrototypes.Count][,];
        for (int i = 0; i < newLayers.Length; i++)
            newLayers[i] = new int[height, width];

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                for (int i = 0; i < oldLayers.Length; i++)
                {
                    int amount = oldLayers[i][y, x];
                    if (amount <= 0)
                        continue;

                    List<int> choices = targetIndices[oldCategories[i]];
                    uint hash = unchecked((uint)(x * 73856093 ^ y * 19349663 ^ oldCategories[i] * 83492791));
                    int targetIndex = choices[(int)(hash % (uint)choices.Count)];
                    newLayers[targetIndex][y, x] += amount;
                }
            }
        }

        data.detailPrototypes = newPrototypes.ToArray();
        data.RefreshPrototypes();
        long totalInstances = 0;
        int totalCells = 0;
        for (int i = 0; i < newLayers.Length; i++)
        {
            data.SetDetailLayer(0, 0, i, newLayers[i]);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int amount = newLayers[i][y, x];
                    if (amount > 0)
                    {
                        totalInstances += amount;
                        totalCells++;
                    }
                }
            }
        }

        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
        {
            Debug.LogError("[Island] Grass prototypes were updated but the generated scene could not be saved: " + scene.path);
            return;
        }
        Debug.Log("[Island] Re-applied the fixed ground-cover prototype set without changing terrain shape, layers, trees, water or occupied detail cells: " +
                  newPrototypes.Count + " prototypes, " + totalCells + " occupied prototype-cells, " + totalInstances + " detail instances.");
    }

    static int GetDetailCategory(string name)
    {
        if (string.IsNullOrEmpty(name))
            return -1;
        if (name.IndexOf("Fern", StringComparison.OrdinalIgnoreCase) >= 0)
            return 2;
        if (name.IndexOf("Dry", StringComparison.OrdinalIgnoreCase) >= 0)
            return 1;
        if (name.IndexOf("Heather", StringComparison.OrdinalIgnoreCase) >= 0 ||
            name.IndexOf("Bush", StringComparison.OrdinalIgnoreCase) >= 0 ||
            name.IndexOf("Shrub", StringComparison.OrdinalIgnoreCase) >= 0)
            return 3;
        if (name.IndexOf("Grass", StringComparison.OrdinalIgnoreCase) >= 0)
            return 0;
        return -1;
    }

    bool IsBeachCell(float wx, float wz)
    {
        float height = HeightAt(wx, wz);
        if (height <= seaLevel)
            return false;
        float coast = CoastDistance(wx, wz);
        float inland = -coast;
        float beachDist = Mathf.Max(beachExclusionCoastDist, beachWidth * 0.95f);
        if (height < seaLevel + beachExclusionHeight && inland < beachDist)
            return true;
        return false;
    }

    float BeachFadeFactor(float wx, float wz)
    {
        if (IsBeachCell(wx, wz))
            return 0f;
        float height = HeightAt(wx, wz);
        float coast = CoastDistance(wx, wz);
        float inland = -coast;
        float hFade = SmoothRange(seaLevel + beachExclusionHeight, seaLevel + beachExclusionHeight + 1.2f, height);
        float dFade = SmoothRange(beachExclusionCoastDist, beachExclusionCoastDist + 10f, inland);
        return Mathf.Max(hFade, dFade);
    }

    float DetailDensity(float wx, float wz)
    {
        if (!DetailLocationAllowed(wx, wz) || IsBeachCell(wx, wz))
            return 0f;

        float baseTarget = grassTargetDensity + dryGrassTargetDensity + heatherTargetDensity + fernTargetDensity + bushTargetDensity;
        string region = TreeRegionName(wx, wz);
        float multiplier = 1f;
        if (region == "valley")
            multiplier = valleyGrassDensity * valleyMeadowDetailDensity;
        else if (region == "mountain")
            multiplier = 1f;
        else if (SwampMask(wx, wz) > 0.12f)
            multiplier = swampFernDensity;
        else
            multiplier = jungleGrassDensity * jungleFloorDetailDensity;

        float largeNoise = 0.5f + 0.5f * Fbm(wx * 0.0125f + seed * 0.0003f, wz * 0.0125f, 2, seed + 659);
        float smallNoise = 0.5f + 0.5f * Fbm(wx * 0.083f - 11f, wz * 0.083f + 7f, 2, seed + 663);
        float combinedNoise = largeNoise * 0.65f + smallNoise * 0.35f;
        float patchDensity = Mathf.Lerp(0.6f, 1.4f, Mathf.Clamp01(combinedNoise));
        float beachFade = BeachFadeFactor(wx, wz);
        float density = baseTarget * multiplier * detailQuality * patchDensity * beachFade;
        return Mathf.Max(0f, density);
    }

    bool IsNearWadingReach(float wx, float wz, float radius)
    {
        Vector2 point = new Vector2(wx, wz);
        for (int i = 0; i < riverWadingCenters.Count; i++)
        {
            if (Vector2.Distance(point, riverWadingCenters[i]) <= radius)
                return true;
        }
        return false;
    }

    bool IsDetailLocationForbidden(float wx, float wz)
    {
        float height = HeightAt(wx, wz);
        if (height < seaLevel + 1.2f || height > grassHeightLimit ||
            SlopeDegrees(wx, wz) > 35f || PadInfluence(wx, wz) > 0.05f)
            return true;
        if (InsideReservoir(wx, wz, 4f))
            return true;

        int idx = IndexAt(wx, wz);
        if ((pathDist != null && pathDist[idx] < pathHalf[idx] + 1.5f) ||
            (riverDist != null && riverDist[idx] < riverHalf[idx] + 2.5f))
            return true;
        if (SwampMask(wx, wz) > 0.12f && height < 20.9f)
            return true;
        return LagoonMask(wx, wz, 150f) > 0.1f && height < seaLevel + 1.2f;
    }

    void PlantFlowers()
    {
        if (flowerClusters <= 0)
            return;

        var prefabs = LoadPrefabList(FlowerPaths);
        if (prefabs.Count == 0)
        {
            warnings.Add("No usable flower/bush prefabs found - skipping flower clusters.");
            return;
        }

        var flowersRoot = new GameObject("FlowerBushes");
        flowersRoot.transform.SetParent(root, false);
        var speciesCounts = new Dictionary<string, int>();
        var regionCounts = new Dictionary<string, int>();
        int placed = 0;
        int clustersPlaced = 0;
        int attempts = 0;
        int maxAttempts = flowerClusters * 36;

        while (clustersPlaced < flowerClusters && attempts++ < maxAttempts)
        {
            Vector2 center = SampleFlowerClusterCenter();
            if (!FlowerLocationAllowed(center.x, center.y))
                continue;

            int members = 2 + rng.Next(3);
            int clusterPlaced = 0;
            for (int i = 0; i < members; i++)
            {
                float angle = (float)rng.NextDouble() * Mathf.PI * 2f;
                float radius = Mathf.Sqrt((float)rng.NextDouble()) * 5f;
                float wx = center.x + Mathf.Cos(angle) * radius;
                float wz = center.y + Mathf.Sin(angle) * radius;
                if (!FlowerLocationAllowed(wx, wz))
                    continue;

                var prefab = prefabs[rng.Next(prefabs.Count)];
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, flowersRoot.transform);
                if (instance == null)
                    continue;

                float scale = 0.8f + (float)rng.NextDouble() * 0.45f;
                instance.transform.position = new Vector3(wx, FinalHeight(wx, wz), wz);
                instance.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                instance.transform.localScale = Vector3.one * scale;
                instance.name = prefab.name + "_" + placed.ToString("0000");
                speciesCounts[prefab.name] = speciesCounts.ContainsKey(prefab.name) ? speciesCounts[prefab.name] + 1 : 1;
                string region = TreeRegionName(wx, wz);
                regionCounts[region] = regionCounts.ContainsKey(region) ? regionCounts[region] + 1 : 1;
                placed++;
                clusterPlaced++;
            }

            if (clusterPlaced > 0)
                clustersPlaced++;
        }

        if (clustersPlaced < flowerClusters)
            warnings.Add("Placed " + clustersPlaced + " of " + flowerClusters + " requested flower clusters after location filtering.");
        counts["flowerClusters"] = clustersPlaced;
        counts["flowerInstances"] = placed;
        log.Add("Flowers: " + clustersPlaced + " clusters, " + placed + " URP prefab instances.");
        foreach (var species in speciesCounts)
        {
            counts["flowers_" + species.Key] = species.Value;
            log.Add("Flowers species=" + species.Key + " instances=" + species.Value + ".");
        }
        foreach (var region in regionCounts)
        {
            counts["flowersRegion_" + region.Key] = region.Value;
            log.Add("Flowers region=" + region.Key + " instances=" + region.Value + ".");
        }
    }

    Vector2 SampleFlowerClusterCenter()
    {
        double selector = rng.NextDouble();
        if (selector < 0.62)
            return new Vector2(1200f + (float)(rng.NextDouble() * 440f - 220f), 900f + (float)(rng.NextDouble() * 400f - 200f));
        if (selector < 0.80)
            return new Vector2(930f + (float)(rng.NextDouble() * 260f - 130f), 1185f + (float)(rng.NextDouble() * 260f - 130f));
        if (selector < 0.91)
            return new Vector2(1650f + (float)(rng.NextDouble() * 180f - 90f), 1050f + (float)(rng.NextDouble() * 180f - 90f));

        if (paths.Count == 0)
            return new Vector2(1200f, 900f);
        var path = paths[rng.Next(paths.Count)];
        int segment = rng.Next(path.points.Length - 1);
        Vector2 start = path.points[segment];
        Vector2 end = path.points[segment + 1];
        Vector2 direction = (end - start).normalized;
        Vector2 side = new Vector2(-direction.y, direction.x);
        float t = (float)rng.NextDouble();
        float offset = path.width * 0.5f + 1.5f + (float)rng.NextDouble() * 6f;
        return Vector2.Lerp(start, end, t) + side * offset;
    }

    bool FlowerLocationAllowed(float wx, float wz)
    {
        if (IsBeachCell(wx, wz))
            return false;
        if (wx < 0f || wz < 0f || wx >= terrainSize || wz >= terrainSize)
            return false;
        float h = HeightAt(wx, wz);
        if (h < seaLevel + 3.8f || h > grassHeightLimit || SlopeDegrees(wx, wz) > 30f)
            return false;
        if (SwampMask(wx, wz) > 0.12f || LagoonMask(wx, wz, 150f) > 0.1f)
            return false;
        if (PadInfluence(wx, wz) > 0.05f)
            return false;

        int idx = IndexAt(wx, wz);
        float pathDistance = pathDist != null ? pathDist[idx] : 100000f;
        float pathHalfWidth = pathHalf != null ? pathHalf[idx] : 0f;
        if (pathDistance < pathHalfWidth + 1.5f)
            return false;
        if (riverDist != null && riverDist[idx] < riverHalf[idx] + 2.5f)
            return false;
        bool pathEdge = pathDistance < pathHalfWidth + 10f;
        bool clearing = ValleyMask(wx, wz) > 0.12f ||
                        Vector2.Distance(new Vector2(wx, wz), new Vector2(930f, 1185f)) < 150f ||
                        Vector2.Distance(new Vector2(wx, wz), new Vector2(1650f, 1050f)) < 120f ||
                        Vector2.Distance(new Vector2(wx, wz), new Vector2(1500f, 1500f)) < 100f;
        if (!pathEdge && !clearing)
            return false;

        LayerWeights(wx, wz);
        return weights[0] <= 0.05f && weights[1] <= 0.02f && weights[4] < 0.55f &&
               weights[5] <= 0.05f && weights[6] <= 0.05f;
    }

    /// <summary>
    /// Copies source vegetation materials into _Project and enables GPU instancing on the copies.
    /// The asset packs remain read-only.
    /// </summary>
    Material EnsureDetailMaterial(Material source)
    {
        EnsureFolder(TerrainFolder);
        EnsureFolder(MatFolder);
        EnsureFolder(DetailMatFolder);

        string path = DetailMatFolder + "/" + source.name + "_Detail.mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null)
        {
            if (!existing.enableInstancing)
            {
                existing.enableInstancing = true;
                EditorUtility.SetDirty(existing);
                AssetDatabase.SaveAssetIfDirty(existing);
            }
            return existing;
        }

        var copy = new Material(source) { name = source.name + "_Detail", enableInstancing = true };
        AssetDatabase.CreateAsset(copy, path);
        return copy;
    }

    DetailPrototype MakeDetail(GameObject prefab, float minW, float maxW, float minH, float maxH)
    {
        // Healthy tufts: saturated mid-green; dry tufts get a warm, sunbaked tan-brown tint.
        // Both stay in the low-to-mid luminance band of the reference vegetation.
        return new DetailPrototype
        {
            prototype = prefab,
            usePrototypeMesh = true,
            renderMode = DetailRenderMode.VertexLit,
            useInstancing = true,
            minWidth = minW,
            maxWidth = maxW,
            minHeight = minH,
            maxHeight = maxH,
            noiseSpread = 0.4f,
            healthyColor = new Color(0.34f, 0.82f, 0.24f),
            dryColor = Color.Lerp(new Color(0.58f, 0.60f, 0.24f), new Color(0.80f, 0.64f, 0.28f), autumnAmount),
        };
    }

    /// <summary>
    /// Uses DEMO root meshes and materials directly; enables GPU instancing on the project-owned
    /// material copies. The asset packs remain read-only.
    /// </summary>
    GameObject GetDetailPrefab(string sourcePath)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
        if (src == null)
        {
            warnings.Add("Missing detail prefab: " + sourcePath);
            return null;
        }
        if (IsPinkRisk(src))
        {
            warnings.Add("Skipped built-in/pink-risk detail prefab: " + sourcePath);
            return null;
        }
        if (sourcePath.IndexOf("Toby Fredson", StringComparison.OrdinalIgnoreCase) >= 0)
            usedTobyAsset = true;

        MeshFilter rootFilter = src.GetComponent<MeshFilter>();
        MeshRenderer rootRenderer = src.GetComponent<MeshRenderer>();
        if (rootFilter == null || rootFilter.sharedMesh == null || rootRenderer == null ||
            rootRenderer.sharedMaterial == null || rootRenderer.sharedMaterial.shader == null)
        {
            warnings.Add("Demo ground-cover detail must have a root mesh and URP material: " + sourcePath);
            return null;
        }
        if (!rootRenderer.sharedMaterial.enableInstancing)
            warnings.Add("Demo ground-cover material has GPU instancing disabled: " + AssetDatabase.GetAssetPath(rootRenderer.sharedMaterial));
        return src;
    }

    // ------------------------------------------------------------------
    // Rocks and cliff props (colliders included)
    // ------------------------------------------------------------------
    void ScatterRocks()
    {
        EnsureTobyController();

        var props = new GameObject("IslandProps");
        props.transform.SetParent(root, false);
        var rockRoot = new GameObject("Rocks");
        rockRoot.transform.SetParent(props.transform, false);
        var cliffRoot = new GameObject("CliffRocks");
        cliffRoot.transform.SetParent(props.transform, false);

        var rockPrefabs = LoadPrefabList(RockPaths);
        var cliffPrefabs = LoadPrefabList(CliffPaths);

        int placed = 0;
        int attempts = 0;
        int maxAttempts = Mathf.Max(1, rockCount) * 80;

        while (placed < rockCount && attempts < maxAttempts && rockPrefabs.Count > 0)
        {
            attempts++;
            float wx = 30f + (float)rng.NextDouble() * (terrainSize - 60f);
            float wz = 30f + (float)rng.NextDouble() * (terrainSize - 60f);
            float h = FinalHeight(wx, wz);
            if (h < seaLevel - 1f)
                continue;

            float slope = SlopeDegrees(wx, wz);
            float half = terrainSize * 0.5f;
            float shore = Vector2.Distance(new Vector2(wx, wz), new Vector2(half, half)) - CoastRadius(wx, wz);
            bool steep = slope > 24f;
            bool coastal = shore > -45f && shore < 70f;
            if (!steep && (!coastal || rng.NextDouble() > 0.5) && rng.NextDouble() > 0.18)
                continue;
            if (PadInfluence(wx, wz) > 0.02f)
                continue;

            int idx = IndexAt(wx, wz);
            if (pathDist != null && pathDist[idx] < pathHalf[idx] + 2f)
                continue;
            if (riverDist != null && riverDist[idx] < riverHalf[idx] + 2f)
                continue;

            var prefab = rockPrefabs[rng.Next(rockPrefabs.Count)];
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, rockRoot.transform);
            if (instance == null)
                continue;

            float scale = 0.7f + (float)rng.NextDouble() * 1.9f;
            instance.transform.position = new Vector3(wx, h - 0.25f * scale, wz);
            instance.transform.rotation = Quaternion.Euler(
                (float)rng.NextDouble() * 12f - 6f,
                (float)rng.NextDouble() * 360f,
                (float)rng.NextDouble() * 12f - 6f);
            instance.transform.localScale = Vector3.one * scale;
            instance.name = prefab.name + "_" + placed.ToString("000");
            EnsureCollider(instance);
            placed++;
        }

        int cliffs = 0;
        for (int i = 0; i < cliffRockCount && cliffPrefabs.Count > 0; i++)
        {
            float angle;
            if (i % 3 != 0)
            {
                angle = (18f + (float)rng.NextDouble() * 64f) * Mathf.Deg2Rad;
            }
            else
            {
                angle = (float)rng.NextDouble() * Mathf.PI * 2f;
            }

            var dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            float cx = terrainSize * 0.5f;
            float cz = terrainSize * 0.5f;
            float radius = CoastRadius(cx + dir.x * islandRadius, cz + dir.z * islandRadius) +
                           ((float)rng.NextDouble() * 34f - 16f);
            float wx = cx + dir.x * radius;
            float wz = cz + dir.z * radius;
            float h = FinalHeight(wx, wz);
            if (h < seaLevel - 6f)
                continue;
            if (PadInfluence(wx, wz) > 0.02f)
                continue;

            var prefab = cliffPrefabs[rng.Next(cliffPrefabs.Count)];
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, cliffRoot.transform);
            if (instance == null)
                continue;

            float scale = 1.6f + (float)rng.NextDouble() * 3.2f;
            instance.transform.position = new Vector3(wx, h - 1.2f * scale, wz);
            instance.transform.rotation = Quaternion.Euler(0f, angle * Mathf.Rad2Deg + 90f + (float)rng.NextDouble() * 40f - 20f, 0f);
            instance.transform.localScale = new Vector3(scale, scale * (0.8f + (float)rng.NextDouble() * 0.5f), scale);
            instance.name = prefab.name + "_" + i.ToString("00");
            EnsureCollider(instance);
            cliffs++;
        }

        counts["rocks"] = placed;
        counts["cliffRocks"] = cliffs;
        log.Add("Rocks: " + placed + " scattered " + rockPrefabs.Count + " prototypes, " +
                cliffs + " cliff formations. Colliders added where missing.");
    }

    List<GameObject> LoadPrefabList(string[] paths)
    {
        var list = new List<GameObject>();
        for (int i = 0; i < paths.Length; i++)
        {
            var prefab = LoadPrefab(paths[i]);
            if (prefab != null)
                list.Add(prefab);
        }
        return list;
    }

    static void EnsureCollider(GameObject instance)
    {
        if (instance.GetComponentInChildren<Collider>(true) != null)
            return;

        MeshFilter best = null;
        float bestSize = 0f;
        foreach (var filter in instance.GetComponentsInChildren<MeshFilter>(true))
        {
            if (filter.sharedMesh == null)
                continue;
            float size = filter.sharedMesh.bounds.size.sqrMagnitude;
            if (size > bestSize)
            {
                bestSize = size;
                best = filter;
            }
        }

        if (best == null)
            return;

        var collider = best.gameObject.AddComponent<MeshCollider>();
        collider.sharedMesh = best.sharedMesh;
        collider.convex = false;
    }

    // ------------------------------------------------------------------
    // Top-down map PNG
    // ------------------------------------------------------------------
    void RenderMapFromDisk()
    {
        try
        {
            if (terrainData == null)
                terrainData = AssetDatabase.LoadAssetAtPath<TerrainData>(TerrainDataPath);

            if (terrainData == null)
            {
                Debug.LogError("[Island] No TerrainData at " + TerrainDataPath + ". Generate the island first.");
                return;
            }

            terrainSize = terrainData.size.x;
            terrainHeight = terrainData.size.y;
            res = terrainData.heightmapResolution;
            cellSize = terrainSize / (res - 1);
            heights = terrainData.GetHeights(0, 0, res, res);
            for (int z = 0; z < res; z++)
            {
                for (int x = 0; x < res; x++)
                    heights[z, x] *= terrainHeight;
            }

            BuildLayout();
            RenderMap(MapPath, mapResolution);
            Debug.Log("[Island] Map written to " + MapPath);
        }
        catch (Exception e)
        {
            Debug.LogError("[Island] Map render failed: " + e);
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }

    void RenderMap(string path, int size)
    {
        if (heights == null)
        {
            warnings.Add("Map not rendered: no height data.");
            return;
        }

        EnsureFolder(TexFolder);
        var pixels = new Color32[size * size];
        Color32 deepWater = new Color(0.05f, 0.16f, 0.30f);
        Color32 shallowWater = new Color(0.20f, 0.47f, 0.55f);
        float half = terrainSize * 0.5f;
        float e = Mathf.Max(1.5f, terrainSize / size * 2f);

        for (int py = 0; py < size; py++)
        {
            float wz = (py + 0.5f) / size * terrainSize;
            for (int px = 0; px < size; px++)
            {
                float wx = (px + 0.5f) / size * terrainSize;
                float h = HeightAt(wx, wz);

                Color colour;
                if (h < seaLevel)
                {
                    float depth = Mathf.Clamp01((seaLevel - h) / 12f);
                    colour = Color.Lerp(shallowWater, deepWater, depth);
                }
                else
                {
                    float slope = MapSlope(wx, wz, e);
                    colour = MapLandColour(h, slope, wx, wz);

                    float shade = MapShade(wx, wz, e);
                    colour *= 0.72f + 0.42f * shade;
                }

                colour.a = 1f;
                pixels[py * size + px] = colour;
            }

            if ((py & 63) == 0)
                EditorUtility.DisplayProgressBar("Island", "Rendering map", 0.97f + 0.02f * py / size);
        }

        // Paths.
        for (int p = 0; p < paths.Count; p++)
        {
            var path_ = paths[p];
            float radius = Mathf.Max(1.3f, path_.width * 0.5f / terrainSize * size);
            Color32 dirt = new Color(0.52f, 0.42f, 0.27f);
            DrawPolyline(pixels, size, path_.points, radius, dirt, 2.5f);
        }

        // River.
        var riverPoints = new Vector2[river.Count];
        for (int i = 0; i < river.Count; i++)
            riverPoints[i] = river[i].p;
        DrawPolyline(pixels, size, riverPoints, Mathf.Max(1.4f, riverWidth * 0.5f / terrainSize * size),
            new Color32(48, 110, 150, 255), 2f);

        // Marker icons.
        DrawMarker(pixels, size, new Vector2(400f, 350f), new Color32(240, 240, 240, 255));
        DrawMarker(pixels, size, new Vector2(650f, 620f), new Color32(240, 240, 240, 255));
        DrawMarker(pixels, size, new Vector2(720f, 780f), new Color32(230, 200, 60, 255));
        DrawMarker(pixels, size, new Vector2(900f, 880f), new Color32(240, 240, 240, 255));
        DrawMarker(pixels, size, new Vector2(1200f, 900f), new Color32(240, 240, 240, 255));
        DrawMarker(pixels, size, new Vector2(950f, 1250f), new Color32(240, 240, 240, 255));
        DrawMarker(pixels, size, new Vector2(1000f, 1350f), new Color32(90, 190, 255, 255));
        DrawMarker(pixels, size, new Vector2(700f, 1500f), new Color32(240, 240, 240, 255));
        DrawMarker(pixels, size, new Vector2(1650f, 1050f), new Color32(240, 240, 240, 255));
        DrawMarker(pixels, size, new Vector2(1700f, 1250f), new Color32(120, 200, 220, 255));
        DrawMarker(pixels, size, new Vector2(1500f, 1500f), new Color32(230, 120, 90, 255));
        DrawMarker(pixels, size, new Vector2(1050f, 1700f), new Color32(230, 120, 90, 255));

        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.SetPixels32(pixels);
        texture.Apply();
        File.WriteAllBytes(path, texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = Mathf.NextPowerOfTwo(Mathf.Clamp(size, 256, 4096));
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        log.Add("Map: " + size + "x" + size + " PNG at " + path + " (north = +Z, up).");
        Debug.Log("[Island] Map written: " + path);
    }

    float MapSlope(float wx, float wz, float e)
    {
        float hl = HeightAt(wx - e, wz);
        float hr = HeightAt(wx + e, wz);
        float hd = HeightAt(wx, wz - e);
        float hu = HeightAt(wx, wz + e);
        float dx = (hr - hl) / (2f * e);
        float dz = (hu - hd) / (2f * e);
        return Mathf.Atan(Mathf.Sqrt(dx * dx + dz * dz)) * Mathf.Rad2Deg;
    }

    float MapShade(float wx, float wz, float e)
    {
        float dx = HeightAt(wx - e, wz) - HeightAt(wx + e, wz);
        float dz = HeightAt(wx, wz - e) - HeightAt(wx, wz + e);
        return Mathf.Clamp01(0.5f + (dx + dz) * 0.09f);
    }

    Color MapLandColour(float h, float slope, float wx, float wz)
    {
        Color sand = new Color(0.80f, 0.74f, 0.53f);
        Color jungle = new Color(0.16f, 0.35f, 0.14f);
        Color grass = new Color(0.33f, 0.47f, 0.22f);
        Color rock = new Color(0.47f, 0.45f, 0.42f);
        Color high = new Color(0.86f, 0.86f, 0.84f);

        Color colour;
        if (h < 23f)
            colour = sand;
        else if (h < 95f)
            colour = Color.Lerp(jungle, grass, SmoothRange(45f, 95f, h));
        else if (h < 150f)
            colour = Color.Lerp(grass, rock, SmoothRange(110f, 150f, h));
        else
            colour = Color.Lerp(rock, high, SmoothRange(158f, 190f, h));

        if (h >= 23f)
            colour = Color.Lerp(colour, rock, SmoothRange(30f, 43f, slope));

        float variation = 0.94f + 0.14f * (0.5f + 0.5f * Fbm(wx * 0.02f, wz * 0.02f, 2, 7));
        colour.r *= variation;
        colour.g *= variation;
        colour.b *= variation;
        return colour;
    }

    void DrawPolyline(Color32[] pixels, int size, Vector2[] points, float radius, Color32 colour, float step)
    {
        if (points == null || points.Length < 2)
            return;

        for (int i = 0; i < points.Length - 1; i++)
        {
            float length = Vector2.Distance(points[i], points[i + 1]);
            int steps = Mathf.Max(1, Mathf.CeilToInt(length / step));
            for (int s = 0; s <= steps; s++)
            {
                Vector2 p = Vector2.Lerp(points[i], points[i + 1], s / (float)steps);
                PaintDisc(pixels, size, p, radius, colour);
            }
        }
    }

    void PaintDisc(Color32[] pixels, int size, Vector2 world, float radiusPx, Color32 colour)
    {
        int cx = Mathf.RoundToInt(world.x / terrainSize * size);
        int cy = Mathf.RoundToInt(world.y / terrainSize * size);
        int r = Mathf.Max(1, Mathf.CeilToInt(radiusPx));
        float sqr = radiusPx * radiusPx;

        for (int dy = -r; dy <= r; dy++)
        {
            int y = cy + dy;
            if (y < 0 || y >= size)
                continue;
            for (int dx = -r; dx <= r; dx++)
            {
                int x = cx + dx;
                if (x < 0 || x >= size)
                    continue;
                if (dx * dx + dy * dy > sqr)
                    continue;
                pixels[y * size + x] = colour;
            }
        }
    }

    void DrawMarker(Color32[] pixels, int size, Vector2 world, Color32 colour)
    {
        PaintDisc(pixels, size, world, 5f, new Color32(20, 20, 20, 255));
        PaintDisc(pixels, size, world, 3.4f, colour);
    }
}
