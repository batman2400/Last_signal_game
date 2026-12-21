using System.Collections.Generic;
using System.IO;
using StarterAssets;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class Act1SceneBuilder
{
    const float HudBarWidth = 320f;
    const float HudBarHeight = 32f;
    const float HudLeft = 24f;
    const float HudTop = 24f;
    const float HudRowGap = 44f;
    const float HudLabelWidth = 150f;
    const string ScenePath = "Assets/_Project/Scenes/Act1_Forest.unity";
    const string IslandSourceScenePath = "Assets/_Project/Scenes/IslandTerrain_Generated.unity";
    const string IslandAct1ScenePath = "Assets/_Project/Scenes/Island_Act1.unity";
    const string TerrainPath = "Assets/_Project/Scenes/Act1_ForestTerrain.asset";
    const string LayerPath = "Assets/_Project/Scenes/Act1_ForestLayer.asset";
    const string TintPath = "Assets/_Project/Scenes/Act1_ForestTint.asset";
    const string TerrainMatPath = "Assets/_Project/Materials/Act1/TerrainLit.mat";
    const string VolumePath = "Assets/_Project/Settings/Act1VolumeProfile.asset";
    const string ParticleMatPath = "Assets/_Project/Materials/Act1/FlameParticle.mat";
    const string RangePostArtRoot = "Assets/_Project/Art/Act1/RangePost1";
    const string SeatArtRoot = "Assets/_Project/Art/Act1/seat";

    // Real Act 1 Range Post assets (kept as arrays so a missing import falls back instead of breaking the build).
    static readonly string[] MapModelPaths =
    {
        RangePostArtRoot + "/adventure-map/source/Map_01.fbx",
        "Assets/_Project/Art/Models/pirates-map/source/Pirates_Map.fbx"
    };
    static readonly string[] MapTexturePaths =
    {
        RangePostArtRoot + "/adventure-map/textures/map_Base_Color.jpeg"
    };
    static readonly string[] CompassModelPaths =
    {
        RangePostArtRoot + "/compass/source/Compass.fbx",
        "Assets/_Project/Art/Models/pirate-compass/source/M_Compass_L.fbx"
    };
    static readonly string[] CompassTexturePaths =
    {
        RangePostArtRoot + "/compass/textures/Compass_Mat_Base_color.png"
    };
    static readonly string[] ChocolateModelPaths =
    {
        RangePostArtRoot + "/hersheys-chocolate-bar/source/Hersheys_ChocolateBar.fbx"
    };
    static readonly string[] ChocolateTexturePaths =
    {
        RangePostArtRoot + "/hersheys-chocolate-bar/textures/Chocolate Bar.fw.png",
        RangePostArtRoot + "/hersheys-chocolate-bar/textures/Chocolate Bar Back.fw.png"
    };
    static readonly string[] MedkitModelPaths =
    {
        RangePostArtRoot + "/medical-kit/source/medical_kit.obj"
    };
    static readonly string[] MedkitTexturePaths =
    {
        RangePostArtRoot + "/medical-kit/textures/medical kit_Medkit_BaseColor.png"
    };
    const string BoothModelPath = RangePostArtRoot + "/securityparking-booth-game-asset/source/Booth.gltf";
    const string BoothTextureRoot = RangePostArtRoot + "/securityparking-booth-game-asset/textures";
    internal const string CrateModelPath = RangePostArtRoot + "/wooden-crate-low-poly-pbr/source/Crate.fbx";
    internal const string CrateTexturePath = RangePostArtRoot + "/wooden-crate-low-poly-pbr/textures/Crate_Albedo.png";
    const string SeatModelPath = SeatArtRoot + "/source/chair_low.fbx";
    const string SeatTexturePath = SeatArtRoot + "/textures/chairVRayCompleteMap.jpg";
    const float RangePostBoothHeight = 2.6f;

    static float WorldSize = 220f;
    const float WreckScale = 3f;
    const float WreckSideOffset = 32f;
    const float CrashLineLength = 60f;

    static Vector2 Crash = new Vector2(42f, 40f);
    static Vector2 Guard = new Vector2(72f, 62f);
    // Retained as dressing exclusion points for the legacy standalone builder only.
    static Vector2 Hunt = new Vector2(128f, 52f);
    static Vector2 Rations = new Vector2(104f, 118f);
    static Vector2 Traps = new Vector2(146f, 108f);
    static Vector2 Camp = new Vector2(176f, 168f);

    static void ResetAct1Layout()
    {
        WorldSize = 220f;
        Crash = new Vector2(42f, 40f);
        Guard = new Vector2(72f, 62f);
    }

    sealed class Ctx
    {
        public Transform World;
        public Terrain Terrain;
        public Dictionary<string, Material> Mat;
        public TMP_FontAsset Font;
        public SimpleSfxPlayer Sfx;
        public DayNightController DayNight;
        public ForestAnimalAI Deer;
        public CampfireSpot Campfire;
        public Transform[] Waypoints;
        public Transform Rations1;
        public Transform ArmyCamp1;
        public Transform Wildlife;
        public TMP_Text HuntPrompt;
        public Transform HuntMark;
        public Transform RationMark;
        public Transform TrapMark;
        public Transform CampMark;
        public ObjectiveManager Objectives;
        public Act1FlowManager Flow;
        public DamageVignette Vignette;
        public Volume Volume;
        public Light Sun;
        public TMP_Text Prompt;
        public TMP_Text ObjectiveText;
        public TMP_Text InventoryText;
        public TMP_Text CompassText;
        public TMP_Text DeathText;
        public TMP_Text TrapText;
        public TMP_Text CompleteHint;
        public GameObject Crosshair;
        public GameObject Pause;
        public GameObject Death;
        public GameObject TrapPanel;
        public GameObject Complete;
        public GameObject Map;
        public GameObject InventoryPanel;
        public Transform InventoryListContainer;
        public bool UseIslandArt;
        public RectTransform MapArea;
        public Image HealthFill;
        public Image StaminaFill;
        public GameObject PlayerRoot;
        public FirstPersonController Fpc;
        public SimpleInventory Inventory;
        public PlayerInjuryStatus Injury;
        public PlayerInteractor Interactor;
        public StarterAssetsInputs Inputs;
        public IntroTreeFall Intro;
        public MapUI MapUi;
        public CompassHUD Compass;
        public PlayerVitals Vitals;
        public Transform Zones;
        public Transform CrashStart;
        public Transform RangePost1;
        public Transform CrashMark;
        public Transform GuardMark;
        public float GuardGround;
        public Vector2 CrashWreckPos;
        public Vector2 CrashSeatPos;
    }

    [MenuItem("LastSignal/Build Act 1 (Island)", priority = 0)]
    public static void Build()
    {
        BuildOnIsland();
    }

    [MenuItem("LastSignal/Build Act 1 Forest Scene (Legacy)", priority = 100)]
    public static void BuildLegacyForest()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("Exit Play Mode before building Act 1.");
            return;
        }

        try
        {
            ResetAct1Layout();
            EditorUtility.DisplayProgressBar("Last Signal", "Preparing Act 1 scene", 0.05f);
            var ctx = new Ctx();
            PrepareOutput();
            var mode = string.IsNullOrEmpty(SceneManager.GetActiveScene().path)
                ? NewSceneMode.Single
                : NewSceneMode.Additive;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, mode);
            EditorSceneManager.SetActiveScene(scene);

            ctx.Font = FindFont();
            ctx.Mat = CreateMaterials();
            SetShadowDistance();

            EditorUtility.DisplayProgressBar("Last Signal", "Sculpting terrain", 0.2f);
            ctx.World = new GameObject("Act1_Island").transform;
            ctx.Terrain = CreateTerrain(ctx);

            EditorUtility.DisplayProgressBar("Last Signal", "Lighting and HUD", 0.35f);
            CreateLighting(ctx);
            CreateSystems(ctx);
            CreatePlayer(ctx);
            CreateUi(ctx);

            EditorUtility.DisplayProgressBar("Last Signal", "Placing Act 1 landmarks", 0.55f);
            CreateLandmarks(ctx);
            CreateDressing(ctx);

            Wire(ctx);

            EditorUtility.DisplayProgressBar("Last Signal", "Exporting location prefabs", 0.85f);
            ExportPrefabs(ctx);

            EditorUtility.DisplayProgressBar("Last Signal", "Saving scene", 0.9f);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddBuildScene(ScenePath);
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            AssetDatabase.SaveAssets();
            Debug.Log("Built Act 1 at " + ScenePath);
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }

    [MenuItem("LastSignal/Build Act 1 on Island")]
    public static void BuildOnIsland()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("Exit Play Mode before building Act 1 on Island.");
            return;
        }

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(IslandSourceScenePath) == null)
        {
            Debug.LogError("Island scene not found at " + IslandSourceScenePath + ". Run Tools > Island > Generate Terrain first.");
            return;
        }

        bool built = false;
        try
        {
            EditorUtility.DisplayProgressBar("Last Signal", "Loading Island scene", 0.1f);
            EnsureFolder("Assets/_Project/Materials/Act1");
            EnsureFolder("Assets/_Project/Settings");

            var scene = EditorSceneManager.OpenScene(IslandSourceScenePath, OpenSceneMode.Single);
            var islandTerrain = Object.FindAnyObjectByType<Terrain>();
            if (islandTerrain == null)
            {
                Debug.LogError("No Terrain found in " + IslandSourceScenePath + ".");
                return;
            }

            // Clean old Act 1 leftovers in this copied scene so rebuild never keeps stale objects.
            CleanupOldAct1Objects(scene);
            var islandActs = GameObject.Find("IslandActs");
            if (islandActs == null)
                islandActs = new GameObject("IslandActs");
            Transform oldAct1 = islandActs.transform.Find("Act1");
            if (oldAct1 != null)
                Object.DestroyImmediate(oldAct1.gameObject);

            WorldSize = islandTerrain.terrainData != null ? islandTerrain.terrainData.size.x : 2000f;
            Crash = FindTallTreeNear(islandTerrain, new Vector2(455f, 408f), 60f); // In the big trees near MainTrail roadside

            // Place Range Post 1 60-100m from landing, on flat dry ground, visible line-of-sight.
            // Temporary wreck hint used only for site scoring; final wreck/seat placed after path direction is known.
            Guard = FindRangePostSite(islandTerrain, Crash, Crash + new Vector2(10f, 0f));
            Vector2 pathDir = (Guard - Crash);
            if (pathDir.sqrMagnitude < 0.01f) pathDir = new Vector2(1f, 0f);
            pathDir.Normalize();
            Vector2 side = new Vector2(-pathDir.y, pathDir.x);

            // Seat/tree = where player was thrown out (landing). Keep before wreck along crash line.
            Vector2 seatPos = FindFlatSpot(islandTerrain, Crash, 8f, 2f);

            // Wreck goes to SIDE of walking path (landing->RangePost1), not on it.
            // Pick side with flatter ground; keep >= WreckSideOffset from path line.
            Vector2 leftBase = seatPos + pathDir * 18f + side * WreckSideOffset;
            Vector2 rightBase = seatPos + pathDir * 18f - side * WreckSideOffset;
            Vector2 left = FindFlatSpot(islandTerrain, leftBase, 40f, 4f);
            Vector2 right = FindFlatSpot(islandTerrain, rightBase, 40f, 4f);
            bool useLeft = TerrainSlope(islandTerrain, left) <= TerrainSlope(islandTerrain, right);
            Vector2 crashSpot = useLeft ? left : right;
            Vector2 chosenSide = useLeft ? side : -side;
            float signed = Vector2.Dot(crashSpot - seatPos, chosenSide);
            if (signed < WreckSideOffset)
                crashSpot += chosenSide * (WreckSideOffset - signed);
            crashSpot = FindFlatSpot(islandTerrain, crashSpot, 12f, 3f);

            Crash = seatPos;

            var ctx = new Ctx
            {
                Font = FindFont(),
                Mat = CreateMaterials(reuseExisting: true),
                Terrain = islandTerrain,
                World = new GameObject("Act1").transform,
                UseIslandArt = true,
                CrashWreckPos = crashSpot,
                CrashSeatPos = seatPos
            };
            ctx.World.SetParent(islandActs.transform, true);

            foreach (var light in Object.FindObjectsByType<Light>())
            {
                if (light.type == LightType.Directional)
                {
                    ctx.Sun = light;
                    break;
                }
            }

            EditorUtility.DisplayProgressBar("Last Signal", "Setting up Act 1 systems and player", 0.35f);
            CreateSystems(ctx);
            CreatePlayer(ctx);
            ConfigureIslandCameraClip(ctx.PlayerRoot, 700f);
            CreateUi(ctx);

            EditorUtility.DisplayProgressBar("Last Signal", "Placing Act 1 landmarks on island pads", 0.55f);
            CreateLandmarks(ctx);
            // Clear blockers along landing->Range Post 1 route (fix invisible-wall blockers).
            int cleared = ClearPathCorridor(scene, Crash, Guard, 4.0f);
            // Also clear immediate spawn/landing pocket.
            Vector2 dir = (Guard - Crash).sqrMagnitude > 0.001f ? (Guard - Crash).normalized : Vector2.right;
            cleared += ClearPathCorridor(scene, Crash, Crash + dir * 14f, 4.0f);
            Debug.Log("[Act1Builder] Route blockers disabled: " + cleared);

            Wire(ctx);

            EditorUtility.DisplayProgressBar("Last Signal", "Exporting location prefabs", 0.85f);
            ExportPrefabs(ctx);

            EditorUtility.DisplayProgressBar("Last Signal", "Saving Island_Act1 scene", 0.9f);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, IslandAct1ScenePath);
            AddBuildScene(IslandAct1ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("Built Act 1 on Island at " + IslandAct1ScenePath + " (original IslandTerrain_Generated.unity untouched).");
            built = true;
        }
        finally
        {
            ResetAct1Layout();
            EditorUtility.ClearProgressBar();
        }

        if (built)
        {
            // Build Act 2 into the saved Act 1 scene so both acts share the island.
            Act2SceneBuilder.Build();
            // Rebuild Act 3 last in the same shared island scene.
            Act3IslandSceneBuilder.Build();
            // Add the university approach after the Act 3 hand-off markers exist.
            Act4IslandSceneBuilder.Build();
        }
    }

    [MenuItem("LastSignal/Test Death")]
    public static void TestDeath()
    {
        if (!EditorApplication.isPlaying) { Debug.LogError("Enter Play Mode before testing death."); return; }
        DeathRespawnManager manager = Object.FindAnyObjectByType<DeathRespawnManager>(FindObjectsInactive.Include);
        if (manager == null) { Debug.LogError("Build Act 1 on Island first, then enter Play Mode."); return; }
        manager.TestDeath();
    }

    static void PrepareOutput()
    {
        var open = SceneManager.GetSceneByPath(ScenePath);
        if (open.IsValid() && open.isLoaded)
            EditorSceneManager.CloseScene(open, true);

        EnsureFolder("Assets/_Project/Materials/Act1");
        EnsureFolder("Assets/_Project/Settings");
        EnsureProjectFolders();
        DeleteAsset(ScenePath);
        DeleteAsset(TerrainPath);
        DeleteAsset(LayerPath);
        DeleteAsset(TintPath);
        DeleteAsset(TerrainMatPath);
        DeleteAsset(VolumePath);
        DeleteAsset(ParticleMatPath);
        string[] names =
        {
            "Bark", "Leaf", "LeafB", "Dirt", "Wood", "Rock", "Metal", "Seat",
            "Map", "Gold", "Paper", "White", "Water", "Chocolate", "Olive",
            "Meat", "Deer", "Cloth", "Hazard", "Pole"
        };
        for (int i = 0; i < names.Length; i++)
            DeleteAsset("Assets/_Project/Materials/Act1/" + names[i] + ".mat");
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;

        string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
        string leaf = Path.GetFileName(path);
        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, leaf);
    }

    static void EnsureProjectFolders()
    {
        string[] folders =
        {
            "Assets/_Project/Prefabs/Act1/RangePost1",
            "Assets/_Project/Prefabs/Act1/TrapPit",
            "Assets/_Project/Prefabs/Act1/CrashStart",
            "Assets/_Project/Prefabs/Act2/MaintenanceShed1",
            "Assets/_Project/Prefabs/Act2/University",
            "Assets/_Project/Prefabs/Act2/Generator",
            "Assets/_Project/Prefabs/Act3/RangePost2",
            "Assets/_Project/Prefabs/Act3/CrashSite",
            "Assets/_Project/Prefabs/Act3/NightCamp",
            "Assets/_Project/Prefabs/Act3/Blockers",
            "Assets/_Project/Prefabs/Act4/WeaponsDepot",
            "Assets/_Project/Prefabs/Act4/BossArena",
            "Assets/_Project/Prefabs/Shared/Items",
            "Assets/_Project/Prefabs/Shared/Weapons",
            "Assets/_Project/Prefabs/Shared/Enemies",
            "Assets/_Project/Art/Act1/RangePost1",
            "Assets/_Project/Art/Act2/University",
            "Assets/_Project/Art/Act3/CrashSite",
            "Assets/_Project/Art/Act4/WeaponsDepot"
        };
        for (int i = 0; i < folders.Length; i++)
            EnsureFolder(folders[i]);
    }

    static void CleanupOldAct1Objects(Scene scene)
    {
        // Rebuild-safe cleanup: remove known old Act 1 leftovers from the copied source scene only.
        // Do not touch IslandTerrain_Generated.unity asset; this runs after opening it as a scene copy.
        string[] rootNames =
        {
            "Act1_Island",
            "_Zones",
            "Act1Systems",
            "DeathRespawnManager",
            "ZoneActivator",
            "GuardPad",
            "Slab",
            "ConcreteSlab",
            "Pavement",
            "Platform",
            "Foundation"
        };

        var roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            var root = roots[i];
            if (root == null) continue;
            for (int n = 0; n < rootNames.Length; n++)
            {
                if (root.name == rootNames[n])
                {
                    Object.DestroyImmediate(root);
                    break;
                }
            }
        }

        // Also remove stale named leftovers anywhere in hierarchy (old slab/pad/marker remnants).
        // Remove only stale objects from the Act 1 builder's owned hierarchy.
        var all = Resources.FindObjectsOfTypeAll<GameObject>();
        for (int i = 0; i < all.Length; i++)
        {
            var go = all[i];
            if (go == null || !go.scene.IsValid() || go.scene != scene) continue;
            if (go.hideFlags != HideFlags.None) continue;
            string name = go.name;
            bool remove =
                name == "GuardPad" || name == "Slab" || name == "ConcreteSlab" || name == "Pavement" ||
                name == "Platform" || name == "Foundation" ||
                name == "Beacon" || name == "RangePostMarkerLight" || name == "HintLight" || name == "Marker" ||
                name == "PathMarker" || name == "GuidePath" ||
                name.Contains("StickPickup") || name.Contains("VinePickup");
            if (remove)
                Object.DestroyImmediate(go);
        }
    }

    static void DeleteAsset(string path)
    {
        if (AssetDatabase.LoadAssetAtPath<Object>(path) != null)
            AssetDatabase.DeleteAsset(path);
    }

    static void ExportPrefabs(Ctx ctx)
    {
        try
        {
            ExportItemPrefabs(ctx.RangePost1, "Assets/_Project/Prefabs/Act1/RangePost1");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            NestItemPrefabs(ctx.RangePost1, "Assets/_Project/Prefabs/Act1/RangePost1");

            ExportLocationPrefab(ctx.CrashStart, "Assets/_Project/Prefabs/Act1/CrashStart/PF_CrashStart.prefab");
            ExportLocationPrefab(ctx.RangePost1, "Assets/_Project/Prefabs/Act1/RangePost1/PF_RangePost1.prefab");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("Act 1 prefab export skipped: " + ex.Message);
        }
    }

    static void ExportLocationPrefab(Transform root, string path)
    {
        if (root == null)
            return;
        EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
        var localPos = root.localPosition;
        var localRot = root.localRotation;
        root.localPosition = Vector3.zero;
        root.localRotation = Quaternion.identity;
        try
        {
            if (PrefabUtility.IsPartOfPrefabInstance(root.gameObject))
                PrefabUtility.SaveAsPrefabAsset(root.gameObject, path);
            else
                PrefabUtility.SaveAsPrefabAssetAndConnect(root.gameObject, path, InteractionMode.AutomatedAction);
        }
        finally
        {
            root.localPosition = localPos;
            root.localRotation = localRot;
        }
    }

    static void ExportItemPrefabs(Transform locationRoot, string locationFolder)
    {
        var items = locationRoot.Find("Items");
        if (items == null)
            return;
        for (int i = 0; i < items.childCount; i++)
        {
            var item = items.GetChild(i);
            var pickup = item.GetComponent<PickupItem>();
            if (pickup == null)
                continue;
            string itemName = ReadItemName(pickup);
            bool shared = IsSharedItem(itemName);
            string folder = shared ? "Assets/_Project/Prefabs/Shared/Items" : locationFolder;
            string path = folder + "/PF_Item_" + SanitizeName(itemName) + ".prefab";
            EnsureFolder(folder);
            var copy = Object.Instantiate(item.gameObject);
            copy.name = item.name;
            copy.transform.SetParent(null, false);
            PrefabUtility.SaveAsPrefabAsset(copy, path);
            Object.DestroyImmediate(copy);
        }
    }

    static void NestItemPrefabs(Transform locationRoot, string locationFolder)
    {
        var items = locationRoot.Find("Items");
        if (items == null)
            return;
        for (int i = items.childCount - 1; i >= 0; i--)
        {
            var item = items.GetChild(i);
            var pickup = item.GetComponent<PickupItem>();
            if (pickup == null)
                continue;
            string itemName = ReadItemName(pickup);
            bool shared = IsSharedItem(itemName);
            string folder = shared ? "Assets/_Project/Prefabs/Shared/Items" : locationFolder;
            string path = folder + "/PF_Item_" + SanitizeName(itemName) + ".prefab";
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null)
                continue;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, items);
            instance.name = item.name;
            instance.transform.localPosition = item.localPosition;
            instance.transform.localRotation = item.localRotation;
            instance.transform.localScale = item.localScale;
            Object.DestroyImmediate(item.gameObject);
        }
    }

    static string ReadItemName(PickupItem pickup)
    {
        var so = new SerializedObject(pickup);
        var prop = so.FindProperty("itemName");
        return prop != null ? prop.stringValue : pickup.gameObject.name;
    }

    static bool IsSharedItem(string itemName)
    {
        switch (itemName)
        {
            case "Water Bottle":
            case "Painkillers":
            case "Chocolates":
            case "Stick":
            case "Vine":
            case "Canned Rations":
            case "Raw Meat":
                return true;
            default:
                return false;
        }
    }

    static string SanitizeName(string value)
    {
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < value.Length; i++)
        {
            if (char.IsLetterOrDigit(value[i]))
                sb.Append(value[i]);
        }
        return sb.ToString();
    }

    static TMP_FontAsset FindFont()
    {
        if (TMP_Settings.defaultFontAsset != null)
            return TMP_Settings.defaultFontAsset;

        string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
        if (guids.Length == 0)
            return null;
        return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guids[0]));
    }

    static Dictionary<string, Material> CreateMaterials(bool reuseExisting = false)
    {
        var map = new Dictionary<string, Material>();
        map["Bark"] = MakeLit("Bark", new Color(0.38f, 0.24f, 0.12f), reuseExisting);
        map["Leaf"] = MakeLit("Leaf", new Color(0.16f, 0.38f, 0.14f), reuseExisting);
        map["LeafB"] = MakeLit("LeafB", new Color(0.22f, 0.45f, 0.18f), reuseExisting);
        map["Dirt"] = MakeLit("Dirt", new Color(0.34f, 0.26f, 0.16f), reuseExisting);
        map["Wood"] = MakeLit("Wood", new Color(0.45f, 0.3f, 0.14f), reuseExisting);
        map["Rock"] = MakeLit("Rock", new Color(0.35f, 0.35f, 0.33f), reuseExisting);
        map["Metal"] = MakeLit("Metal", new Color(0.45f, 0.48f, 0.5f), reuseExisting);
        map["Seat"] = MakeLit("Seat", new Color(0.55f, 0.12f, 0.1f), reuseExisting);
        map["Map"] = MakeLit("Map", new Color(0.72f, 0.62f, 0.4f), reuseExisting);
        map["Gold"] = MakeLit("Gold", new Color(0.78f, 0.62f, 0.18f), reuseExisting);
        map["Paper"] = MakeLit("Paper", new Color(0.82f, 0.76f, 0.62f), reuseExisting);
        map["White"] = MakeLit("White", new Color(0.9f, 0.9f, 0.88f), reuseExisting);
        map["Water"] = MakeLit("Water", new Color(0.2f, 0.45f, 0.75f), reuseExisting);
        map["Chocolate"] = MakeLit("Chocolate", new Color(0.28f, 0.14f, 0.08f), reuseExisting);
        map["Olive"] = MakeLit("Olive", new Color(0.35f, 0.38f, 0.18f), reuseExisting);
        map["Meat"] = MakeLit("Meat", new Color(0.55f, 0.16f, 0.14f), reuseExisting);
        map["Deer"] = MakeLit("Deer", new Color(0.48f, 0.3f, 0.16f), reuseExisting);
        map["Cloth"] = MakeLit("Cloth", new Color(0.25f, 0.32f, 0.22f), reuseExisting);
        map["Hazard"] = MakeLit("Hazard", new Color(0.45f, 0.18f, 0.1f), reuseExisting);
        map["Pole"] = MakeLit("Pole", new Color(0.85f, 0.75f, 0.25f), reuseExisting);
        return map;
    }

    static Material MakeLit(string name, Color color, bool reuseExisting = false)
    {
        string path = "Assets/_Project/Materials/Act1/" + name + ".mat";
        if (reuseExisting)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
                return existing;
        }

        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var mat = new Material(shader) { name = name };
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Smoothness", 0.18f);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    static void SetShadowDistance()
    {
        var pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (pipeline == null)
            return;

        var so = new SerializedObject(pipeline);
        var distance = so.FindProperty("m_ShadowDistance");
        if (distance != null)
        {
            distance.floatValue = 90f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        EditorUtility.SetDirty(pipeline);
    }

    static Terrain CreateTerrain(Ctx ctx)
    {
        var data = new TerrainData();
        data.heightmapResolution = 129;
        data.size = new Vector3(WorldSize, 32f, WorldSize);
        Sculpt(data);

        var tint = new Texture2D(8, 8, TextureFormat.RGBA32, false);
        var pixels = new Color[64];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = Color.Lerp(new Color(0.28f, 0.36f, 0.16f), new Color(0.42f, 0.32f, 0.18f), (i % 8) / 7f);
        tint.SetPixels(pixels);
        tint.Apply();
        AssetDatabase.CreateAsset(tint, TintPath);

        AssetDatabase.CreateAsset(data, TerrainPath);
        var layer = new TerrainLayer { diffuseTexture = tint, tileSize = new Vector2(16f, 16f) };
        AssetDatabase.CreateAsset(layer, LayerPath);
        data.terrainLayers = new[] { layer };
        int mapW = data.alphamapWidth;
        int mapH = data.alphamapHeight;
        var alphamaps = new float[mapH, mapW, 1];
        for (int y = 0; y < mapH; y++)
        {
            for (int x = 0; x < mapW; x++)
                alphamaps[y, x, 0] = 1f;
        }
        data.SetAlphamaps(0, 0, alphamaps);
        EditorUtility.SetDirty(data);

        var terrainGo = Terrain.CreateTerrainGameObject(data);
        terrainGo.name = "ForestTerrain";
        terrainGo.transform.SetParent(ctx.World, true);
        var terrain = terrainGo.GetComponent<Terrain>();
        terrain.heightmapPixelError = 8f;
        terrain.basemapDistance = 180f;
        var shader = Shader.Find("Universal Render Pipeline/Terrain/Lit");
        if (shader != null)
        {
            var mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, TerrainMatPath);
            terrain.materialTemplate = mat;
        }

        return terrain;
    }

    static void Sculpt(TerrainData data)
    {
        int res = data.heightmapResolution;
        var heights = new float[res, res];
        for (int y = 0; y < res; y++)
        {
            for (int x = 0; x < res; x++)
            {
                float wx = x / (float)(res - 1) * data.size.x;
                float wz = y / (float)(res - 1) * data.size.z;
                float n = Mathf.PerlinNoise(wx * 0.018f, wz * 0.018f) * 0.3f;
                n += Mathf.PerlinNoise(wx * 0.06f, wz * 0.06f) * 0.05f;
                n = Flatten(n, wx, wz, Crash.x, Crash.y, 18f, 0.16f);
                n = Flatten(n, wx, wz, Guard.x, Guard.y, 14f, 0.17f);
                heights[y, x] = Mathf.Clamp01(n);
            }
        }

        data.SetHeights(0, 0, heights);
    }

    static float Flatten(float height, float x, float z, float cx, float cz, float radius, float target)
    {
        float distance = Vector2.Distance(new Vector2(x, z), new Vector2(cx, cz));
        if (distance >= radius)
            return height;
        float influence = 1f - distance / radius;
        return Mathf.Lerp(height, target, influence * influence);
    }

    static float Ground(Ctx ctx, float x, float z)
    {
        if (ctx == null || ctx.Terrain == null || ctx.Terrain.terrainData == null)
            return 0f;
        return ctx.Terrain.SampleHeight(new Vector3(x, 0f, z)) + ctx.Terrain.transform.position.y;
    }

    static Vector3 At(Ctx ctx, float x, float z, float lift)
    {
        return new Vector3(x, Ground(ctx, x, z) + lift, z);
    }

    static void CreateLighting(Ctx ctx)
    {
        var sunGo = new GameObject("Sun");
        var sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.8f;
        sun.intensity = 1.15f;
        sun.color = new Color(1f, 0.78f, 0.52f);
        sun.transform.rotation = Quaternion.Euler(28f, 28f, 0f);
        sun.lightmapBakeType = LightmapBakeType.Realtime;
        ctx.Sun = sun;

        // Simple procedural skybox + light blue ambient (no external sky assets).
        var skyShader = Shader.Find("Skybox/Procedural");
        if (skyShader != null)
        {
            var sky = new Material(skyShader);
            sky.SetFloat("_SunSize", 0.04f);
            sky.SetFloat("_SunSizeConvergence", 5f);
            sky.SetFloat("_AtmosphereThickness", 1.0f);
            sky.SetColor("_SkyTint", new Color(0.45f, 0.7f, 1f, 1f));
            sky.SetColor("_GroundColor", new Color(0.35f, 0.34f, 0.32f, 1f));
            sky.SetFloat("_Exposure", 1.15f);
            RenderSettings.skybox = sky;
        }
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.62f, 0.72f, 0.86f);
        RenderSettings.fog = true;
        // Linear fog hides the 700m far-clip edge without changing island terrain.
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 280f;
        RenderSettings.fogEndDistance = 680f;
        RenderSettings.fogColor = new Color(0.72f, 0.8f, 0.9f);

        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, VolumePath);
        var tonemap = profile.Add<Tonemapping>(true);
        tonemap.mode.Override(TonemappingMode.ACES);
        var bloom = profile.Add<Bloom>(true);
        bloom.threshold.Override(1.05f);
        bloom.intensity.Override(0.28f);
        bloom.scatter.Override(0.55f);
        var vignette = profile.Add<Vignette>(true);
        vignette.intensity.Override(0.18f);
        vignette.smoothness.Override(0.42f);
        vignette.color.Override(Color.black);
        EditorUtility.SetDirty(profile);

        var volumeGo = new GameObject("GlobalVolume");
        var volume = volumeGo.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 10f;
        volume.sharedProfile = profile;
        ctx.Volume = volume;
    }

    static void CreateSystems(Ctx ctx)
    {
        var systems = new GameObject("Act1Systems");
        systems.transform.SetParent(ctx.World, true);
        ctx.Sfx = systems.AddComponent<SimpleSfxPlayer>();
        ctx.DayNight = systems.AddComponent<DayNightController>();
        ctx.Objectives = systems.AddComponent<ObjectiveManager>();
        ctx.Flow = systems.AddComponent<Act1FlowManager>();
        new GameObject("DeathRespawnManager").AddComponent<DeathRespawnManager>();
        ctx.Vignette = systems.AddComponent<DamageVignette>();
        SetObject(ctx.DayNight, "sun", ctx.Sun);
    }

    static void ConfigureIslandCameraClip(GameObject playerRoot, float farClip)
    {
        if (playerRoot == null)
            return;

        foreach (var cam in playerRoot.GetComponentsInChildren<Camera>(true))
            cam.farClipPlane = farClip;

        foreach (var behaviour in playerRoot.GetComponentsInChildren<Behaviour>(true))
        {
            var so = new SerializedObject(behaviour);
            var farProp = so.FindProperty("Lens.FarClipPlane");
            if (farProp != null)
            {
                farProp.floatValue = farClip;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }

    static void CreatePlayer(Ctx ctx)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/FPP_Player.prefab");
        ctx.PlayerRoot = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        ctx.PlayerRoot.transform.position = At(ctx, Crash.x + 1.6f, Crash.y + 0.2f, 6f);
        ctx.PlayerRoot.transform.rotation = Quaternion.Euler(0f, 50f, 0f);
        ctx.Fpc = ctx.PlayerRoot.GetComponentInChildren<FirstPersonController>(true);
        ctx.Inventory = ctx.PlayerRoot.GetComponentInChildren<SimpleInventory>(true);
        ctx.Injury = ctx.PlayerRoot.GetComponentInChildren<PlayerInjuryStatus>(true);
        ctx.Interactor = ctx.PlayerRoot.GetComponentInChildren<PlayerInteractor>(true);
        ctx.Inputs = ctx.PlayerRoot.GetComponentInChildren<StarterAssetsInputs>(true);
        ctx.Vitals = ctx.Fpc.gameObject.AddComponent<PlayerVitals>();

        // Fast traversal for open island (user requested max walk speed).
        if (ctx.Fpc != null)
        {
            ctx.Fpc.MoveSpeed = 12f;
            ctx.Fpc.SprintSpeed = 18f;
        }

        var injury = new SerializedObject(ctx.Injury);
        injury.FindProperty("requireBookToCraft").boolValue = false;
        injury.FindProperty("startInjured").boolValue = false;
        injury.FindProperty("publishObjectives").boolValue = false;
        injury.ApplyModifiedPropertiesWithoutUndo();
    }

    static void CreateUi(Ctx ctx)
    {
        var canvasGo = new GameObject("Canvas");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        ctx.Crosshair = ImageGo("Crosshair", canvasGo.transform, new Color(1f, 1f, 1f, 0.9f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(6f, 6f));
        ctx.Prompt = Label(ctx, "PromptText", canvasGo.transform, string.Empty, new Vector2(0.5f, 0.5f), new Vector2(0f, -70f), new Vector2(900f, 40f), 26f, Color.white, TextAlignmentOptions.Center);
        GameplayHint.CreateForCanvas(canvasGo.transform, ctx.Font);
        ctx.HuntPrompt = Label(ctx, "HuntPrompt", canvasGo.transform, string.Empty, new Vector2(0.5f, 0.5f), new Vector2(0f, -110f), new Vector2(900f, 36f), 24f, new Color(1f, 0.85f, 0.45f), TextAlignmentOptions.Center);
        ctx.HuntPrompt.enabled = false;
        ctx.CompassText = Label(ctx, "CompassText", canvasGo.transform, "N  0°", new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(280f, 40f), 30f, new Color(0.95f, 0.9f, 0.7f), TextAlignmentOptions.Center);
        ctx.CompassText.gameObject.SetActive(false);

        var healthBg = ImageGo("HealthBar", canvasGo.transform, new Color(0.015f, 0.015f, 0.015f, 1f), new Vector2(0f, 1f), new Vector2(HudLeft, -HudTop), new Vector2(HudBarWidth, HudBarHeight));
        ctx.HealthFill = ChildFill(healthBg, new Color(0.92f, 0.06f, 0.04f, 1f));
        var staminaBg = ImageGo("StaminaBar", canvasGo.transform, new Color(0.015f, 0.015f, 0.015f, 1f), new Vector2(0f, 1f), new Vector2(HudLeft, -(HudTop + HudRowGap)), new Vector2(HudBarWidth, HudBarHeight));
        ctx.StaminaFill = ChildFill(staminaBg, new Color(1f, 0.78f, 0.04f, 1f));
        Label(ctx, "HealthLabel", canvasGo.transform, "HEALTH", new Vector2(0f, 1f), new Vector2(HudLeft + HudBarWidth + 12f, -HudTop), new Vector2(HudLabelWidth, HudBarHeight), 20f, Color.white, TextAlignmentOptions.MidlineLeft);
        Label(ctx, "StaminaLabel", canvasGo.transform, "STAMINA", new Vector2(0f, 1f), new Vector2(HudLeft + HudBarWidth + 12f, -(HudTop + HudRowGap)), new Vector2(HudLabelWidth, HudBarHeight), 20f, Color.white, TextAlignmentOptions.MidlineLeft);

        ctx.ObjectiveText = Label(ctx, "ObjectiveText", canvasGo.transform, "Objective: Press E to unbuckle the seat", new Vector2(0f, 1f), new Vector2(24f, -126f), new Vector2(760f, 120f), 22f, Color.white, TextAlignmentOptions.TopLeft);
        ctx.InventoryText = Label(ctx, "InventoryText", canvasGo.transform, "Inventory:\n(Empty)", new Vector2(0f, 0f), new Vector2(24f, 24f), new Vector2(420f, 220f), 20f, Color.white, TextAlignmentOptions.BottomLeft);

        var overlay = ImageGo("DamageVignette", canvasGo.transform, new Color(0.65f, 0.02f, 0.02f, 0f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920f, 1080f));
        Stretch(overlay.GetComponent<RectTransform>());
        ctx.Vignette = Object.FindAnyObjectByType<DamageVignette>();
        SetObject(ctx.Vignette, "overlay", overlay.GetComponent<Image>());
        SetObject(ctx.Vignette, "volume", ctx.Volume);

        ctx.Map = Panel(ctx, "MapPanel", canvasGo.transform, new Color(0.04f, 0.06f, 0.04f, 0.9f));
        Label(ctx, "MapTitle", ctx.Map.transform, "FOREST MAP", new Vector2(0.5f, 1f), new Vector2(0f, -36f), new Vector2(600f, 40f), 32f, new Color(0.9f, 0.85f, 0.6f), TextAlignmentOptions.Center);
        var area = ImageGo("MapArea", ctx.Map.transform, new Color(0.12f, 0.2f, 0.1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(MapUI.LargeMapSizePixels, MapUI.LargeMapSizePixels));
        ctx.MapArea = area.GetComponent<RectTransform>();
        Label(ctx, "MapHint", ctx.Map.transform, "M to close", new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(400f, 30f), 20f, Color.white, TextAlignmentOptions.Center);
        ctx.Map.SetActive(false);

        ctx.Pause = Panel(ctx, "PausePanel", canvasGo.transform, new Color(0f, 0f, 0f, 0.72f));
        Label(ctx, "PauseText", ctx.Pause.transform, "PAUSED\n\nEsc / P / Enter  Resume\nR  Restart\nQ  Quit", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(700f, 360f), 40f, Color.white, TextAlignmentOptions.Center);
        ctx.Pause.SetActive(false);

        ctx.Death = Panel(ctx, "YouDiedPanel", canvasGo.transform, new Color(0.15f, 0f, 0f, 0.78f));
        ctx.DeathText = Label(ctx, "YouDiedText", ctx.Death.transform, "You Died", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800f, 120f), 64f, Color.white, TextAlignmentOptions.Center);
        ctx.Death.SetActive(false);

        ctx.TrapPanel = Panel(ctx, "TrapPanel", canvasGo.transform, new Color(0.12f, 0.02f, 0f, 0.8f));
        ctx.TrapText = Label(ctx, "TrapText", ctx.TrapPanel.transform, "You fell into a Vietnamese trap!", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100f, 120f), 42f, Color.white, TextAlignmentOptions.Center);
        ctx.TrapPanel.SetActive(false);

        ctx.Complete = Panel(ctx, "ActCompletePanel", canvasGo.transform, new Color(0.02f, 0.04f, 0.03f, 0.82f));
        Label(ctx, "CompleteTitle", ctx.Complete.transform, "ACT 1 COMPLETE — Follow the road to Range Post 2", new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(1400f, 80f), 40f, new Color(1f, 0.9f, 0.65f), TextAlignmentOptions.Center);
        ctx.CompleteHint = Label(ctx, "CompleteHint", ctx.Complete.transform, "R  Replay Act 1\nN  Act 2", new Vector2(0.5f, 0.5f), new Vector2(0f, -50f), new Vector2(600f, 100f), 28f, Color.white, TextAlignmentOptions.Center);
        ctx.Complete.SetActive(false);

        ctx.Compass = canvasGo.AddComponent<CompassHUD>();
        ctx.MapUi = canvasGo.AddComponent<MapUI>();

        EnsureEditorEventSystem();

        ctx.InventoryPanel = Panel(ctx, "InventoryPanel", canvasGo.transform, new Color(0.05f, 0.06f, 0.05f, 0.9f));
        Label(ctx, "InventoryTitle", ctx.InventoryPanel.transform, "INVENTORY  (Tab or Esc to close)", new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(800f, 44f), 32f, new Color(0.95f, 0.9f, 0.7f), TextAlignmentOptions.Center);
        var listBox = ImageGo("ItemList", ctx.InventoryPanel.transform, new Color(0.09f, 0.1f, 0.09f, 0.95f), new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(680f, 560f));
        var vlg = listBox.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(16, 16, 16, 16);
        vlg.spacing = 10f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
        ctx.InventoryListContainer = listBox.transform;
        ctx.InventoryPanel.SetActive(false);

        Label(ctx, "InventoryHint", canvasGo.transform, "I / Tab: Inventory (Use / Remove)", new Vector2(1f, 0f), new Vector2(-24f, 24f), new Vector2(360f, 28f), 18f, new Color(0.9f, 0.9f, 0.9f, 0.8f), TextAlignmentOptions.BottomRight);
    }

    internal static void EnsureEditorEventSystem()
    {
        EventSystem[] systems = Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include);
        EventSystem primary = null;
        for (int i = 0; i < systems.Length; i++)
        {
            if (systems[i] == null)
                continue;
            if (primary == null)
                primary = systems[i];
            else
                Object.DestroyImmediate(systems[i].gameObject);
        }

        if (primary == null)
        {
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            es.transform.SetParent(null);
            primary = es.GetComponent<EventSystem>();
        }

        var legacy = primary.GetComponent<StandaloneInputModule>();
        if (legacy != null)
            Object.DestroyImmediate(legacy);
        if (primary.GetComponent<InputSystemUIInputModule>() == null)
            primary.gameObject.AddComponent<InputSystemUIInputModule>();
    }

    static void CreateLandmarks(Ctx ctx)
    {
        CreateZones(ctx);

        // Act 1 contains only the crash and Range Post 1 zones. Later story zones
        // are authored by their act builders and remain story-locked until unlocked.
        var zoneCrash = new GameObject("ZoneGroup_CrashStart");
        zoneCrash.transform.SetParent(ctx.World, true);
        var zonePost = new GameObject("ZoneGroup_RangePost1");
        zonePost.transform.SetParent(ctx.World, true);

        ctx.CrashStart = Location(ctx, "CrashStart", Crash, "Model_Beacon", ctx.Mat["Seat"], zoneCrash.transform);
        CreateStartTree(ctx);
        CreateWreck(ctx);
        CreateSpawn(ctx, ctx.CrashStart, "Spawn_Player", At(ctx, Crash.x + 1.6f, Crash.y + 0.2f, 6f));

        ctx.RangePost1 = Location(ctx, "RangePost1", Guard, "Model_Booth", ctx.Mat["Pole"], zonePost.transform);
        CreateHut(ctx);
        PlaceGuardLoot(ctx);
        CreateTrigger(ctx, ctx.RangePost1, "Trigger_Enter", Vector3.zero);
        CreateGuidePath(ctx, Crash, Guard);

        CreateZoneActivator(ctx, zoneCrash, zonePost);
    }

    static void CreateZones(Ctx ctx)
    {
        ctx.Zones = new GameObject("_Zones").transform;
        ctx.Zones.SetParent(ctx.World, true);
        ctx.CrashMark = Zone(ctx, "Zone_CrashStart", Crash);
        ctx.GuardMark = Zone(ctx, "Zone_RangePost1", Guard);
    }

    static void CreateZoneActivator(Ctx ctx, GameObject crash, GameObject rangePost)
    {
        var go = new GameObject("ZoneActivator");
        go.transform.SetParent(ctx.World, true);
        var activator = go.AddComponent<ZoneActivator>();
        var so = new SerializedObject(activator);
        so.FindProperty("checkInterval").floatValue = 0.5f;
        var zones = so.FindProperty("zones");
        zones.arraySize = 2;

        void SetZone(int index, string name, Transform center, GameObject target, ZoneActivator.ZoneMode mode, float activate, float deactivate)
        {
            var z = zones.GetArrayElementAtIndex(index);
            z.FindPropertyRelative("name").stringValue = name;
            z.FindPropertyRelative("center").objectReferenceValue = center;
            z.FindPropertyRelative("target").objectReferenceValue = target;
            z.FindPropertyRelative("mode").enumValueIndex = (int)mode;
            z.FindPropertyRelative("storyUnlocked").boolValue = mode != ZoneActivator.ZoneMode.StoryLocked;
            z.FindPropertyRelative("activateRadius").floatValue = activate;
            z.FindPropertyRelative("deactivateRadius").floatValue = deactivate;
        }

        // The player starts in Act 1; Range Post 1 is distance-activated at the standard 500/550m radii.
        SetZone(0, "CrashStart", ctx.CrashMark, crash, ZoneActivator.ZoneMode.AlwaysOn, 500f, 550f);
        SetZone(1, "RangePost1", ctx.GuardMark, rangePost, ZoneActivator.ZoneMode.Distance, 500f, 550f);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static Transform Zone(Ctx ctx, string name, Vector2 xz)
    {
        var go = new GameObject(name);
        go.transform.SetParent(ctx.Zones, true);
        go.transform.position = At(ctx, xz.x, xz.y, 0f);
        return go.transform;
    }

    static Transform Location(Ctx ctx, string name, Vector2 xz, string modelName, Material poleMat, Transform parent = null)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent != null ? parent : ctx.World, true);
        go.transform.position = At(ctx, xz.x, xz.y, 0f);
        Child(go.transform, modelName);
        Child(go.transform, "Items");
        return go.transform;
    }

    static void CreateSpawn(Ctx ctx, Transform parent, string name, Vector3 world)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, true);
        go.transform.position = world;
    }

    static void CreateTrigger(Ctx ctx, Transform parent, string name, Vector3 local)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, true);
        go.transform.localPosition = local;
    }

    static void CreateStartTree(Ctx ctx)
    {
        Vector2 seatPos = ctx.CrashSeatPos.sqrMagnitude > 0.01f ? ctx.CrashSeatPos : Crash;
        var tree = new GameObject("CrashStartTree");
        tree.transform.SetParent(ctx.CrashStart, true);
        tree.transform.position = At(ctx, seatPos.x, seatPos.y, 0f);
        var visual = Child(tree.transform, "Model_Tree");

        // A visible low-poly tree supports the stranded seat in the island build.
        SolidMesh(visual, "Trunk", new Vector3(0f, 4.5f, 0f), new Vector3(0.5f, 4.5f, 0.5f), ctx.Mat["Bark"], PrimitiveType.Cylinder);
        CylinderBetween(visual, "Branch_Left", new Vector3(0f, 5.5f, 0f), new Vector3(1.35f, 6.05f, -0.15f), 0.16f, ctx.Mat["Bark"]);
        CylinderBetween(visual, "Branch_Right", new Vector3(0f, 5.8f, 0f), new Vector3(1.55f, 5.7f, 0.55f), 0.16f, ctx.Mat["Bark"]);
        CylinderBetween(visual, "Branch_Back", new Vector3(0f, 6.1f, 0f), new Vector3(0.8f, 6.45f, -0.9f), 0.14f, ctx.Mat["Bark"]);
        SolidMesh(visual, "Canopy", new Vector3(0f, 8.15f, 0f), new Vector3(3.8f, 2.5f, 3.5f), ctx.Mat["Leaf"], PrimitiveType.Sphere);

        var seatAssembly = new GameObject("SeatAssembly").transform;
        seatAssembly.SetParent(visual, false);
        seatAssembly.localPosition = new Vector3(1.6f, 6f, 0.2f);
        seatAssembly.localRotation = Quaternion.Euler(0f, -8f, -7f);
        SolidMesh(seatAssembly, "SeatCushion", new Vector3(0f, -0.3f, 0f), new Vector3(0.72f, 0.16f, 0.68f), ctx.Mat["Seat"], PrimitiveType.Cube);
        SolidMesh(seatAssembly, "SeatBackrest", new Vector3(0f, 0.1f, -0.28f), new Vector3(0.72f, 0.72f, 0.15f), ctx.Mat["Dirt"], PrimitiveType.Cube);
        SolidMesh(seatAssembly, "BrokenBelt_Left", new Vector3(-0.2f, -0.18f, 0.02f), new Vector3(0.045f, 0.025f, 0.42f), ctx.Mat["Metal"], PrimitiveType.Cube);
        SolidMesh(seatAssembly, "BrokenBelt_Right", new Vector3(0.24f, -0.2f, -0.05f), new Vector3(0.045f, 0.025f, 0.3f), ctx.Mat["Metal"], PrimitiveType.Cube);

        var trunk = tree.AddComponent<CapsuleCollider>();
        trunk.center = new Vector3(0f, 4.5f, 0f);
        trunk.height = 9f;
        trunk.radius = 0.25f;
        ctx.Intro = tree.AddComponent<IntroTreeFall>();
    }

    static void CylinderBetween(Transform parent, string name, Vector3 start, Vector3 end, float diameter, Material mat)
    {
        Vector3 delta = end - start;
        var branch = SolidMesh(parent, name, (start + end) * 0.5f,
            new Vector3(diameter, delta.magnitude * 0.5f, diameter), mat, PrimitiveType.Cylinder);
        branch.transform.localRotation = Quaternion.FromToRotation(Vector3.up, delta.normalized);
    }

    static void CreateWreck(Ctx ctx)
    {
        Vector2 wreckPos = ctx.CrashWreckPos.sqrMagnitude > 0.01f ? ctx.CrashWreckPos : new Vector2(Crash.x - 7f, Crash.y + 5f);
        Vector2 seatPos = ctx.CrashSeatPos.sqrMagnitude > 0.01f ? ctx.CrashSeatPos : Crash;
        Vector2 crashDir = (wreckPos - seatPos);
        if (crashDir.sqrMagnitude < 0.01f) crashDir = (Guard - Crash);
        if (crashDir.sqrMagnitude < 0.01f) crashDir = new Vector2(1f, 0f);
        crashDir.Normalize();

        var wreck = new GameObject("Model_Wreck");
        wreck.transform.SetParent(ctx.CrashStart, true);
        wreck.transform.position = At(ctx, wreckPos.x, wreckPos.y, 0f);
        wreck.transform.rotation = Quaternion.LookRotation(new Vector3(crashDir.x, 0f, crashDir.y), Vector3.up) * Quaternion.Euler(6f, 0f, -10f);

        var visual = Child(wreck.transform, "Model_Plane");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/EmbersStorm - Free Piper M350 Plane/Prefabs/Piper M350.prefab");
        if (prefab != null)
        {
            var plane = (GameObject)PrefabUtility.InstantiatePrefab(prefab, visual);
            plane.name = "Piper_M350_Wreck";
            plane.transform.localPosition = Vector3.zero;
            plane.transform.localRotation = Quaternion.identity;
            var renderers = plane.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length > 0)
            {
                var bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++)
                    bounds.Encapsulate(renderers[i].bounds);
                float length = Mathf.Max(bounds.size.x, bounds.size.z);
                // Target ~25-30m overall length (~3x small plane). WreckScale is the multiplier knob.
                float targetLength = 28f * (WreckScale / 3f);
                float scale = length > 0.01f ? (targetLength / length) : WreckScale;
                scale = Mathf.Clamp(scale, 0.5f, 6f);
                plane.transform.localScale *= scale;
            }

            // Keep simple box colliders only (disable imported mesh colliders).
            DisableImportedColliders(plane);
        }
        else
        {
            // Fallback ~3x wreck: ~28m long, ~25m wing span.
            var fuselage = SolidMesh(visual, "Fuselage", new Vector3(0f, 1.2f, 0f), new Vector3(3.6f, 2.4f, 28f), ctx.Mat["Metal"], PrimitiveType.Cube);
            SolidMesh(visual, "Wing", new Vector3(0f, 1.5f, -1.5f), new Vector3(25f, 0.35f, 4.5f), ctx.Mat["Metal"], PrimitiveType.Cube);
            SolidMesh(visual, "Tail", new Vector3(0f, 2.6f, -12.5f), new Vector3(8f, 0.3f, 3.5f), ctx.Mat["Metal"], PrimitiveType.Cube);
            AddSimpleBoxCollider(wreck, new Vector3(0f, 1.3f, 0f), new Vector3(8f, 3.0f, 28f));
        }

        // Simple box collider around final wreck bounds.
        AddSimpleBoxColliderForRenderers(wreck);

        LiftAboveTerrain(ctx, wreck.transform, 0.1f);
        CreateCrashStory(ctx, seatPos, wreckPos, crashDir);
    }

    static void CreateHut(Ctx ctx)
    {
        var visual = ctx.RangePost1.Find("Model_Booth");
        // Raise the flat floor slightly above the highest sample under its footprint.
        ctx.GuardGround = HighestGround(ctx, Guard.x, Guard.y, 2.75f, 2.25f) + 0.08f;
        ctx.RangePost1.position = new Vector3(Guard.x, ctx.GuardGround, Guard.y);
        if (visual == null)
            return;

        // Remove any legacy beacon pole that would pierce the roof.
        var oldBeacon = visual.Find("Beacon");
        if (oldBeacon != null)
            Object.DestroyImmediate(oldBeacon.gameObject);
        var oldGuideBeacon = ctx.RangePost1.Find("GuideBeacon");
        if (oldGuideBeacon != null)
            Object.DestroyImmediate(oldGuideBeacon.gameObject);

        // Prefer the real booth and props supplied under Assets/_Project/Art/Act1.
        // The primitive shelter is only a fallback until those assets are imported.
        if (!TryBuildRealRangePost(ctx, ctx.RangePost1, visual))
        {
            // Shared with Act 2: 1.4 m doorway, 2.2 m clear opening, solid floor/walls/roof.
            RangePostShelterBuilder.BuildShelter(ctx.RangePost1,
                new Vector3(Guard.x, ctx.GuardGround, Guard.y),
                new Vector3(Crash.x, 0f, Crash.y), ctx.Mat, true);
        }

        CreateRangePostBeacon(ctx, ctx.RangePost1);
    }

    static bool TryBuildRealRangePost(Ctx ctx, Transform post, Transform booth)
    {
        if (ctx == null || post == null || booth == null)
            return false;

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BoothModelPath);
        if (prefab == null)
        {
            Debug.LogWarning("[Act1Builder] Real booth not found at " + BoothModelPath + "; using primitive shelter.");
            return false;
        }

        // Clear any proxy parts left over from a previous build.
        for (int i = booth.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(booth.GetChild(i).gameObject);

        var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, booth);
        model.name = "BoothModel";
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one;

        Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            Debug.LogWarning("[Act1Builder] Real booth imported with no renderers; using primitive shelter.");
            Object.DestroyImmediate(model);
            return false;
        }

        DisableImportedColliders(model);

        // The booth's door faces local +Z; rotate it to face the player's approach (post local -Z).
        model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        ApplyBoothMaterials(model, ctx.Mat["Wood"]);

        // Normalise to a believable guard-booth height and sit its base on the post floor.
        float height = Mathf.Max(0.01f, RenderBounds(model).size.y);
        model.transform.localScale = Vector3.one * (RangePostBoothHeight / height);

        Bounds scaled = RenderBounds(model);
        model.transform.position += new Vector3(0f, post.position.y - scaled.min.y + 0.02f, 0f);

        // The real booth is a solid guard hut; loot lives on the exterior table/crate in front of the door.
        Bounds local = WorldBoundsToLocal(booth, RenderBounds(model));
        AddSimpleBoxCollider(booth.gameObject, local.center, local.size);

        Transform table = Child(booth, "Table");
        table.localPosition = new Vector3(-1.35f, 0.75f, -1.15f);
        SolidMesh(table, "TableTop", Vector3.zero, new Vector3(1.6f, 0.1f, 0.85f), ctx.Mat["Wood"], PrimitiveType.Cube);

        TryPlaceRealSeat(ctx, booth);

        Debug.Log("[Act1Builder] Real Range Post 1 booth placed at " + post.position + "; collider size=" + local.size);
        return true;
    }

    static void ApplyBoothMaterials(GameObject model, Material fallback)
    {
        Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            string matName = renderers[i].sharedMaterial != null
                ? renderers[i].sharedMaterial.name.ToLowerInvariant()
                : string.Empty;

            string key;
            if (matName.Contains("wood"))
                key = "Wood";
            else if (matName.Contains("glass"))
                continue; // keep the glTF glass material so the windows stay transparent
            else if (matName.Contains("frame") || matName.Contains("rusty"))
                key = "Metal2";
            else if (matName.Contains("metal"))
                key = "Metal1";
            else
            {
                renderers[i].sharedMaterial = fallback;
                continue;
            }

            renderers[i].sharedMaterial = GetOrCreateArtMaterial("RangePostBooth" + key,
                BoothTextureRoot + "/" + key + "-Diff.png");
        }
    }

    static void TryPlaceRealSeat(Ctx ctx, Transform booth)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SeatModelPath);
        if (prefab == null)
            return;

        var seat = (GameObject)PrefabUtility.InstantiatePrefab(prefab, booth);
        seat.name = "Chair";
        seat.transform.localPosition = new Vector3(-2.45f, 0f, -0.85f);
        seat.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        seat.transform.localScale = Vector3.one;
        DisableImportedColliders(seat);

        float height = Mathf.Max(0.01f, RenderBounds(seat).size.y);
        seat.transform.localScale = Vector3.one * (0.95f / height);
        Bounds scaled = RenderBounds(seat);
        seat.transform.position += new Vector3(0f, booth.position.y - scaled.min.y + 0.02f, 0f);

        ApplyModelMaterial(seat, ctx.Mat["Wood"], "RangePostSeat", new[] { SeatTexturePath });

        Bounds local = WorldBoundsToLocal(booth, RenderBounds(seat));
        var colliderGo = new GameObject("ChairCollider");
        colliderGo.transform.SetParent(booth, false);
        colliderGo.transform.localPosition = local.center;
        var collider = colliderGo.AddComponent<BoxCollider>();
        collider.size = local.size;
    }

    static Bounds WorldBoundsToLocal(Transform root, Bounds world)
    {
        Vector3 c = world.center;
        Vector3 e = world.extents;
        Vector3[] corners =
        {
            c + new Vector3(e.x, e.y, e.z), c + new Vector3(-e.x, e.y, e.z),
            c + new Vector3(e.x, -e.y, e.z), c + new Vector3(-e.x, -e.y, e.z),
            c + new Vector3(e.x, e.y, -e.z), c + new Vector3(-e.x, e.y, -e.z),
            c + new Vector3(e.x, -e.y, -e.z), c + new Vector3(-e.x, -e.y, -e.z)
        };

        bool has = false;
        Bounds local = new Bounds();
        for (int i = 0; i < corners.Length; i++)
        {
            Vector3 lp = root.InverseTransformPoint(corners[i]);
            if (!has)
            {
                local = new Bounds(lp, Vector3.zero);
                has = true;
            }
            else
            {
                local.Encapsulate(lp);
            }
        }
        return local;
    }

    static void CreateRangePostBeacon(Ctx ctx, Transform parent)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = "GuideBeacon";
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, true);
        float ground = Ground(ctx, parent.position.x, parent.position.z);
        go.transform.position = new Vector3(parent.position.x, ground + 15f, parent.position.z);
        go.transform.localScale = new Vector3(0.35f, 15f, 0.35f);

        var renderer = go.GetComponent<Renderer>();
        renderer.sharedMaterial = MakeEmissiveMaterial("RangePostBeacon",
            new Color(1f, 0.9f, 0.25f, 0.22f), new Color(2.8f, 2.2f, 0.6f));
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    static Material MakeEmissiveMaterial(string name, Color baseColor, Color emission)
    {
        string path = "Assets/_Project/Materials/Act1/" + name + ".mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null)
        {
            if (existing.HasProperty("_BaseColor")) existing.SetColor("_BaseColor", baseColor);
            if (existing.HasProperty("_EmissionColor")) existing.SetColor("_EmissionColor", emission);
            existing.EnableKeyword("_EMISSION");
            return existing;
        }

        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Universal Render Pipeline/Unlit");
        var material = new Material(shader) { name = name };
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", baseColor);
        if (material.HasProperty("_Surface")) { material.SetFloat("_Surface", 1f); material.SetFloat("_Blend", 0f); }
        if (material.HasProperty("_EmissionColor")) material.SetColor("_EmissionColor", emission);
        material.EnableKeyword("_EMISSION");
        material.renderQueue = 3000;
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    static float HighestGround(Ctx ctx, float x, float z, float halfX, float halfZ)
    {
        float highest = Ground(ctx, x, z);
        for (int ix = -1; ix <= 1; ix++)
        {
            for (int iz = -1; iz <= 1; iz++)
                highest = Mathf.Max(highest, Ground(ctx, x + ix * halfX, z + iz * halfZ));
        }
        return highest;
    }

    static void CreatePickupMarker(Ctx ctx, Transform target, Color color)
    {
        if (target == null)
            return;
        var marker = SolidMesh(target, "Marker", new Vector3(0f, 0.55f, 0f), new Vector3(0.06f, 0.45f, 0.06f), ctx.Mat["Pole"], PrimitiveType.Cylinder);
        var lightGo = new GameObject("HintLight");
        lightGo.transform.SetParent(target, false);
        lightGo.transform.localPosition = new Vector3(0f, 0.9f, 0f);
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.range = 3.5f;
        light.intensity = 1.2f;
        light.shadows = LightShadows.None;
    }

    static void PlaceGuardLoot(Ctx ctx)
    {
        var items = ctx.RangePost1.Find("Items");
        if (items == null)
            return;

        Transform booth = ctx.RangePost1.Find("Model_Booth");
        if (booth == null)
            return;

        // Keep the crate on the floor beside the exterior table, in front of the booth door.
        Transform contents = CreateRangePostSupplyCrate(ctx, items,
            booth.TransformPoint(new Vector3(1.35f, 0.02f, -1.15f)));
        Transform table = booth.Find("Table");
        Vector3 tableCenter = table != null ? table.position : booth.TransformPoint(new Vector3(-1.4f, 0.81f, -1.15f));
        Vector3 tableRight = table != null ? table.right : booth.right;
        Vector3 tableUp = table != null ? table.up : booth.up;

        GameObject mapPickup = CreateModelPickup(ctx, items, "Map", tableCenter - tableRight * 0.28f + tableUp * 0.06f,
            MapModelPaths, 0.35f, ctx.Mat["Map"], PrimitiveType.Cube, MapTexturePaths);
        GameObject compassPickup = CreateModelPickup(ctx, items, "Compass", tableCenter + tableRight * 0.28f + tableUp * 0.06f,
            CompassModelPaths, 0.22f, ctx.Mat["Gold"], PrimitiveType.Cylinder, CompassTexturePaths);

        Vector3 cratePos = contents.parent.position;
        CreateBandagePickup(ctx, items, cratePos);
        CreatePickup(ctx, items, "Painkillers", cratePos, ctx.Mat["White"], PrimitiveType.Capsule, new Vector3(0.14f, 0.18f, 0.14f), "Item_Painkillers");
        CreateMedkitPickup(ctx, items, cratePos);
        CreatePickup(ctx, items, "Water Bottle", cratePos, ctx.Mat["Water"], PrimitiveType.Cylinder, new Vector3(0.14f, 0.24f, 0.14f), "Item_Water");
        CreateModelPickup(ctx, items, "Chocolates", cratePos, ChocolateModelPaths, 0.22f,
            ctx.Mat["Chocolate"], PrimitiveType.Cube, ChocolateTexturePaths, "Item_Chocolates");

        PickupItem[] pickups = items.GetComponentsInChildren<PickupItem>(true);
        int packedIndex = 0;
        for (int i = 0; i < pickups.Length; i++)
        {
            Transform item = pickups[i].transform;
            if ((mapPickup != null && item == mapPickup.transform)
                || (compassPickup != null && item == compassPickup.transform))
            {
                item.SetParent(items, true);
                item.gameObject.SetActive(true);
                continue;
            }

            item.SetParent(contents, true);
            int column = packedIndex % 3;
            int row = packedIndex / 3;
            item.localPosition = new Vector3((column - 1) * 0.16f, 0.14f + row * 0.08f, (row - 0.5f) * 0.12f);
            item.localRotation = Quaternion.identity;
            item.gameObject.SetActive(false);
            packedIndex++;
        }
    }

    static Transform CreateRangePostSupplyCrate(Ctx ctx, Transform parent, Vector3 worldPosition)
    {
        return RangePostShelterBuilder.CreateSupplyCrate(parent, worldPosition, ctx.Mat, true);
    }

    static void PlaceCraftMaterials(Ctx ctx)
    {
        // Stick/Vine removed from Act 1 story per user request (no splint crafting at crash).
        // Keep campfire sticks later in Act 1; only crash-start splint materials are omitted.
    }

    static void CreateTrap(Ctx ctx, Vector2 xz, string name, Transform parent = null)
    {
        var trap = new GameObject(name);
        trap.transform.SetParent(parent != null ? parent : ctx.World, true);
        trap.transform.position = At(ctx, xz.x, xz.y, 0f);
        var visual = Child(trap.transform, "Model_Trap");
        Child(trap.transform, "Items");
        var leaves = SolidMesh(visual, "LeafCover", new Vector3(0f, 0.05f, 0f), new Vector3(2.1f, 0.06f, 2.1f), ctx.Mat["Leaf"], PrimitiveType.Cube);
        SolidMesh(visual, "SpikePit", new Vector3(0f, -0.7f, 0f), new Vector3(1.6f, 1.1f, 1.6f), ctx.Mat["Dirt"], PrimitiveType.Cube);
        SolidMesh(visual, "Spikes", new Vector3(0f, -0.35f, 0f), new Vector3(0.08f, 0.7f, 0.08f), ctx.Mat["Hazard"], PrimitiveType.Cube);
        var box = trap.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(2.1f, 1.3f, 2.1f);
        box.center = new Vector3(0f, 0.45f, 0f);
        var script = trap.AddComponent<VietnameseTrap>();
        SetObject(script, "flow", ctx.Flow);
        SetObject(script, "leafCover", leaves);
    }

    static void CreateCamp(Ctx ctx)
    {
        var visual = ctx.ArmyCamp1.Find("Model_Fence");
        float y = 0.8f;
        BoxSegment(visual, "FenceNorth", new Vector3(0f, y, 8f), new Vector3(16f, 1.6f, 0.25f), ctx.Mat["Metal"]);
        BoxSegment(visual, "FenceWest", new Vector3(-8f, y, 0f), new Vector3(0.25f, 1.6f, 16f), ctx.Mat["Metal"]);
        BoxSegment(visual, "FenceEast", new Vector3(8f, y, 0f), new Vector3(0.25f, 1.6f, 16f), ctx.Mat["Metal"]);
        BoxSegment(visual, "FenceSouthA", new Vector3(-5f, y, -8f), new Vector3(6f, 1.6f, 0.25f), ctx.Mat["Metal"]);
        BoxSegment(visual, "FenceSouthB", new Vector3(5f, y, -8f), new Vector3(6f, 1.6f, 0.25f), ctx.Mat["Metal"]);
        SolidMesh(visual, "Tent", new Vector3(-3f, 1.1f, 2f), new Vector3(3.5f, 1.8f, 2.6f), ctx.Mat["Cloth"], PrimitiveType.Cube);

        var fire = new GameObject("Campfire");
        fire.transform.SetParent(ctx.ArmyCamp1, false);
        fire.transform.localPosition = new Vector3(1.5f, 0f, -1f);
        var fireVisual = Child(fire.transform, "Model_Campfire");
        SolidMesh(fireVisual, "Stones", new Vector3(0f, 0.15f, 0f), new Vector3(1.1f, 0.3f, 1.1f), ctx.Mat["Rock"], PrimitiveType.Cylinder);
        var flame = new GameObject("Flame");
        flame.transform.SetParent(fire.transform, false);
        flame.transform.localPosition = new Vector3(0f, 0.4f, 0f);
        var light = flame.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.55f, 0.18f);
        light.range = 8f;
        light.intensity = 2.4f;
        light.shadows = LightShadows.None;
        var particleMat = MakeParticleMaterial();
        var embers = MakeParticles(flame, particleMat, new Color(1f, 0.45f, 0.12f, 0.9f), 20f, 0.28f, 1.1f);
        var sparkGo = new GameObject("Embers");
        sparkGo.transform.SetParent(flame.transform, false);
        MakeParticles(sparkGo, particleMat, new Color(1f, 0.75f, 0.3f, 0.8f), 8f, 0.08f, 0.6f);
        flame.SetActive(false);

        var box = fire.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(1.6f, 1.4f, 1.6f);
        box.center = new Vector3(0f, 0.7f, 0f);
        ctx.Campfire = fire.AddComponent<CampfireSpot>();
        SetObject(ctx.Campfire, "inventory", ctx.Inventory);
        SetObject(ctx.Campfire, "dayNight", ctx.DayNight);
        SetObject(ctx.Campfire, "flame", flame);
        SetObject(ctx.Campfire, "fireLight", light);
        SetObject(ctx.Campfire, "embers", embers);
        SetObject(ctx.Campfire, "sfx", ctx.Sfx);

        var items = ctx.ArmyCamp1.Find("Items");
        CreatePickup(ctx, items, "Stick", At(ctx, Camp.x - 2f, Camp.y + 1f, 0.35f), ctx.Mat["Wood"], PrimitiveType.Cylinder, new Vector3(0.08f, 0.45f, 0.08f), "Item_Stick_1");
        CreatePickup(ctx, items, "Stick", At(ctx, Camp.x + 2.2f, Camp.y - 1f, 0.35f), ctx.Mat["Wood"], PrimitiveType.Cylinder, new Vector3(0.08f, 0.45f, 0.08f), "Item_Stick_2");
        CreatePickup(ctx, items, "Stick", At(ctx, Camp.x + 0.4f, Camp.y + 2.4f, 0.35f), ctx.Mat["Wood"], PrimitiveType.Cylinder, new Vector3(0.08f, 0.45f, 0.08f), "Item_Stick_3");
        CreatePickup(ctx, items, "Stick", At(ctx, Camp.x - 1.2f, Camp.y - 2f, 0.35f), ctx.Mat["Wood"], PrimitiveType.Cylinder, new Vector3(0.08f, 0.45f, 0.08f), "Item_Stick_4");
    }

    static void CreateDressing(Ctx ctx)
    {
        var rng = new System.Random(11);
        int trees = 0;
        int bushes = 0;
        int rocks = 0;
        int guard = 0;
        Vector2 wreckPos = ctx.CrashWreckPos.sqrMagnitude > 0.01f ? ctx.CrashWreckPos : Crash;
        Vector2 seatPos = ctx.CrashSeatPos.sqrMagnitude > 0.01f ? ctx.CrashSeatPos : Crash;
        while ((trees < 26 || bushes < 14 || rocks < 8) && guard < 500)
        {
            guard++;
            float x = 10f + (float)rng.NextDouble() * 200f;
            float z = 10f + (float)rng.NextDouble() * 200f;
            var point = new Vector2(x, z);
            if (Near(point, Crash, 10f) || Near(point, Guard, 8f) || Near(point, Hunt, 8f) || Near(point, Rations, 5f) || Near(point, Traps, 6f) || Near(point, Camp, 12f))
                continue;
            if (Near(point, wreckPos, 35f)) continue;
            if (DistanceToSegment(point, seatPos, wreckPos) < 8f) continue;
            if (DistanceToSegment(point, Crash, Guard) < 4f) continue;

            var pos = At(ctx, x, z, 0f);
            if (trees < 26)
            {
                CreateTree(ctx, pos, trees % 2 == 0 ? ctx.Mat["Leaf"] : ctx.Mat["LeafB"]);
                trees++;
            }
            else if (bushes < 14)
            {
                var bush = new GameObject("Bush");
                bush.transform.SetParent(ctx.World, true);
                bush.transform.position = pos;
                SolidMesh(Child(bush.transform, "Model_Bush"), "Leaves", new Vector3(0f, 0.35f, 0f), new Vector3(0.9f, 0.5f, 0.9f), ctx.Mat["LeafB"], PrimitiveType.Sphere);
                bushes++;
            }
            else if (rocks < 8)
            {
                var rock = new GameObject("Rock");
                rock.transform.SetParent(ctx.World, true);
                rock.transform.position = pos;
                SolidMesh(Child(rock.transform, "Model_Rock"), "Stone", new Vector3(0f, 0.25f, 0f), new Vector3(0.8f, 0.4f, 0.6f), ctx.Mat["Rock"], PrimitiveType.Cube);
                var box = rock.AddComponent<BoxCollider>();
                box.size = new Vector3(0.8f, 0.4f, 0.6f);
                box.center = new Vector3(0f, 0.25f, 0f);
                rocks++;
            }
        }
    }

    static void CreateTree(Ctx ctx, Vector3 pos, Material leaf)
    {
        var tree = new GameObject("Tree");
        tree.transform.SetParent(ctx.World, true);
        tree.transform.position = pos;
        var visual = Child(tree.transform, "Model_Tree");
        SolidMesh(visual, "Trunk", new Vector3(0f, 1.5f, 0f), new Vector3(0.35f, 1.5f, 0.35f), ctx.Mat["Bark"], PrimitiveType.Cylinder);
        SolidMesh(visual, "Canopy", new Vector3(0f, 3.3f, 0f), new Vector3(1.8f, 1.3f, 1.8f), leaf, PrimitiveType.Sphere);
        var col = tree.AddComponent<CapsuleCollider>();
        col.center = new Vector3(0f, 1.5f, 0f);
        col.height = 3f;
        col.radius = 0.35f;
    }

    static bool Near(Vector2 point, Vector2 center, float radius)
    {
        return Vector2.Distance(point, center) < radius;
    }

    static void BakeNavMesh(Ctx ctx)
    {
        var surface = ctx.World.gameObject.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.Children;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.layerMask = ~0;
        surface.BuildNavMesh();
    }

    static void BakeNavMeshVolume(Ctx ctx, Vector3 worldCenter, Vector3 size)
    {
        var surface = ctx.World.gameObject.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.Volume;
        surface.center = ctx.World.InverseTransformPoint(worldCenter);
        surface.size = size;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.layerMask = ~0;
        surface.BuildNavMesh();
    }

    static void CreateDeer(Ctx ctx)
    {
        CreateDeerAt(ctx, "Deer1", new Vector2(2f, -2f), true);
        CreateDeerAt(ctx, "Deer2", new Vector2(-3.5f, 3f), false);
    }

    static void CreateDeerAt(Ctx ctx, string name, Vector2 offset, bool wireToFlow)
    {
        var deer = new GameObject(name);
        deer.transform.SetParent(ctx.Wildlife, true);
        deer.transform.position = At(ctx, Hunt.x + offset.x, Hunt.y + offset.y, 0f);
        var visual = Child(deer.transform, "Model_Deer");
        SolidMesh(visual, "Body", new Vector3(0f, 0.85f, 0f), new Vector3(0.45f, 0.7f, 1.1f), ctx.Mat["Deer"], PrimitiveType.Capsule);
        SolidMesh(visual, "Head", new Vector3(0f, 1.15f, 0.55f), new Vector3(0.28f, 0.28f, 0.4f), ctx.Mat["Deer"], PrimitiveType.Sphere);
        var body = deer.AddComponent<CapsuleCollider>();
        body.center = new Vector3(0f, 0.8f, 0f);
        body.height = 1.5f;
        body.radius = 0.4f;
        var agent = deer.AddComponent<NavMeshAgent>();
        agent.radius = 0.4f;
        agent.height = 1.5f;
        agent.baseOffset = 0f;
        agent.speed = 1.5f;
        agent.angularSpeed = 280f;
        agent.acceleration = 14f;
        agent.stoppingDistance = 0.35f;
        if (NavMesh.SamplePosition(deer.transform.position, out NavMeshHit hit, 8f, NavMesh.AllAreas))
            agent.Warp(hit.position);

        var meat = CreatePickup(ctx, deer.transform, "Raw Meat", deer.transform.position + new Vector3(0.4f, 0.3f, 0f), ctx.Mat["Meat"], PrimitiveType.Sphere, new Vector3(0.28f, 0.18f, 0.22f), "Item_RawMeat");
        meat.SetActive(false);

        var ai = deer.AddComponent<ForestAnimalAI>();
        var so = new SerializedObject(ai);
        so.FindProperty("rawMeat").objectReferenceValue = meat;
        so.FindProperty("huntPrompt").objectReferenceValue = ctx.HuntPrompt;
        so.FindProperty("sfx").objectReferenceValue = ctx.Sfx;
        var points = so.FindProperty("waypoints");
        points.arraySize = ctx.Waypoints.Length;
        for (int i = 0; i < ctx.Waypoints.Length; i++)
            points.GetArrayElementAtIndex(i).objectReferenceValue = ctx.Waypoints[i];
        so.ApplyModifiedPropertiesWithoutUndo();

        if (wireToFlow)
            ctx.Deer = ai;
    }

    static void Wire(Ctx ctx)
    {
        SetObject(ctx.Intro, "controller", ctx.Fpc);
        SetObject(ctx.Intro, "inputs", ctx.Inputs);
        SetObject(ctx.Intro, "interactor", ctx.Interactor);
        SetObject(ctx.Intro, "injury", ctx.Injury);
        SetObject(ctx.Intro, "vitals", ctx.Vitals);
        SetObject(ctx.Intro, "vignette", ctx.Vignette);
        SetObject(ctx.Intro, "sfx", ctx.Sfx);
        SetObject(ctx.Intro, "promptText", ctx.Prompt);
        SetObject(ctx.Intro, "objectives", ctx.Objectives);

        var interactor = new SerializedObject(ctx.Interactor);
        interactor.FindProperty("promptText").objectReferenceValue = ctx.Prompt;
        interactor.FindProperty("crosshair").objectReferenceValue = ctx.Crosshair;
        var hide = interactor.FindProperty("hideWhenActive");
        hide.arraySize = 6;
        hide.GetArrayElementAtIndex(0).objectReferenceValue = ctx.Pause;
        hide.GetArrayElementAtIndex(1).objectReferenceValue = ctx.Death;
        hide.GetArrayElementAtIndex(2).objectReferenceValue = ctx.TrapPanel;
        hide.GetArrayElementAtIndex(3).objectReferenceValue = ctx.Complete;
        hide.GetArrayElementAtIndex(4).objectReferenceValue = ctx.Map;
        hide.GetArrayElementAtIndex(5).objectReferenceValue = ctx.InventoryPanel;
        interactor.ApplyModifiedPropertiesWithoutUndo();

        SetObject(ctx.Inventory, "inventoryText", ctx.InventoryText);
        SetObject(ctx.Inventory, "inventoryPanel", ctx.InventoryPanel);
        SetObject(ctx.Inventory, "itemListContainer", ctx.InventoryListContainer);
        SetObject(ctx.Inventory, "vitals", ctx.Vitals);
        SetObject(ctx.Inventory, "mapUi", ctx.MapUi);
        SetObject(ctx.Objectives, "objectiveText", ctx.ObjectiveText);
        SetObject(ctx.Compass, "compassText", ctx.CompassText);
        SetObject(ctx.Compass, "inventory", ctx.Inventory);

        var map = new SerializedObject(ctx.MapUi);
        map.FindProperty("panel").objectReferenceValue = ctx.Map;
        map.FindProperty("mapArea").objectReferenceValue = ctx.MapArea;
        map.FindProperty("islandMap").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Textures/IslandMap.png");
        map.FindProperty("inventory").objectReferenceValue = ctx.Inventory;
        map.FindProperty("player").objectReferenceValue = ctx.Fpc.transform;
        map.FindProperty("sfx").objectReferenceValue = ctx.Sfx;
        map.FindProperty("worldMin").vector2Value = Vector2.zero;
        map.FindProperty("worldMax").vector2Value = new Vector2(WorldSize, WorldSize);
        map.FindProperty("defaultVisibleWidthMeters").floatValue = 600f;
        map.FindProperty("metersPerWorldUnit").floatValue = 1f;
        map.FindProperty("maximumZoom").floatValue = 8f;
        var markers = map.FindProperty("markers");
        string[] labels = { "Crash Site", "Range Post 1", "Blocked Road", "Range Post 2", "Bear Clearing", "Cave Entrance", "University", "Rawlins", "Weapon Storage" };
        Transform[] targets =
        {
            ctx.CrashMark, ctx.GuardMark,
            FindSceneMarker("BlockedRoad"), FindSceneMarker("RiverFord_FoodBunker"),
            FindSceneMarker("BearClearing"), FindSceneMarker("CaveEntrance"),
            FindSceneMarker("UniversityAnchor"), FindSceneMarker("Valley_ArmyCamp"),
            FindSceneMarker("WeaponCenter")
        };
        bool[] hidden = { false, false, false, true, true, true, true, true, true };
        markers.arraySize = labels.Length;
        for (int i = 0; i < labels.Length; i++)
        {
            var element = markers.GetArrayElementAtIndex(i);
            element.FindPropertyRelative("label").stringValue = labels[i];
            element.FindPropertyRelative("worldTarget").objectReferenceValue = targets[i];
            element.FindPropertyRelative("color").colorValue = new Color(0.42f, 0.34f, 0.23f, 1f);
            element.FindPropertyRelative("kind").enumValueIndex = (int)MapUI.MarkerKind.Place;
            element.FindPropertyRelative("known").boolValue = !hidden[i];
            element.FindPropertyRelative("startHidden").boolValue = hidden[i];
        }
        map.ApplyModifiedPropertiesWithoutUndo();
        MapEditorSetup.ConfigureSharedMap(ctx.MapUi, ctx.Fpc.transform);

        var vitals = new SerializedObject(ctx.Vitals);
        vitals.FindProperty("inventory").objectReferenceValue = ctx.Inventory;
        vitals.FindProperty("firstPersonController").objectReferenceValue = ctx.Fpc;
        vitals.FindProperty("inputs").objectReferenceValue = ctx.Inputs;
        vitals.FindProperty("injury").objectReferenceValue = ctx.Injury;
        vitals.FindProperty("sfx").objectReferenceValue = ctx.Sfx;
        vitals.FindProperty("healthFill").objectReferenceValue = ctx.HealthFill;
        vitals.FindProperty("staminaFill").objectReferenceValue = ctx.StaminaFill;
        vitals.ApplyModifiedPropertiesWithoutUndo();

        var flow = new SerializedObject(ctx.Flow);
        flow.FindProperty("intro").objectReferenceValue = ctx.Intro;
        flow.FindProperty("injury").objectReferenceValue = ctx.Injury;
        flow.FindProperty("inventory").objectReferenceValue = ctx.Inventory;
        flow.FindProperty("objectives").objectReferenceValue = ctx.Objectives;
        flow.FindProperty("map").objectReferenceValue = ctx.MapUi;
        flow.FindProperty("vitals").objectReferenceValue = ctx.Vitals;
        flow.FindProperty("sfx").objectReferenceValue = ctx.Sfx;
        flow.FindProperty("vignette").objectReferenceValue = ctx.Vignette;
        flow.FindProperty("inputs").objectReferenceValue = ctx.Inputs;
        flow.FindProperty("pausePanel").objectReferenceValue = ctx.Pause;
        flow.FindProperty("deathPanel").objectReferenceValue = ctx.Death;
        flow.FindProperty("trapPanel").objectReferenceValue = ctx.TrapPanel;
        flow.FindProperty("completePanel").objectReferenceValue = ctx.Complete;
        flow.FindProperty("deathText").objectReferenceValue = ctx.DeathText;
        flow.FindProperty("trapText").objectReferenceValue = ctx.TrapText;
        flow.FindProperty("completeHint").objectReferenceValue = ctx.CompleteHint;
        flow.ApplyModifiedPropertiesWithoutUndo();
    }

    static Transform FindSceneMarker(string name)
    {
        GameObject marker = GameObject.Find(name);
        return marker != null ? marker.transform : null;
    }

    static GameObject CreatePickup(Ctx ctx, Transform parent, string itemName, Vector3 world, Material mat, PrimitiveType shape, Vector3 scale, string objectName = null)
    {
        var go = new GameObject(objectName ?? ("Item_" + SanitizeName(itemName)));
        go.transform.position = world;
        go.transform.SetParent(parent, true);
        var visual = Child(go.transform, "Model_Mesh");
        SolidMesh(visual, "Mesh", Vector3.zero, scale, mat, shape);
        var box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(Mathf.Max(0.35f, scale.x), Mathf.Max(0.35f, scale.y), Mathf.Max(0.35f, scale.z));
        var pickup = go.AddComponent<PickupItem>();
        var so = new SerializedObject(pickup);
        so.FindProperty("itemName").stringValue = itemName;
        so.FindProperty("amount").intValue = 1;
        so.FindProperty("pickupSfx").objectReferenceValue = ctx.Sfx;
        so.ApplyModifiedPropertiesWithoutUndo();
        return go;
    }

    static GameObject Panel(Ctx ctx, string name, Transform parent, Color color)
    {
        var go = ImageGo(name, parent, color, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920f, 1080f));
        Stretch(go.GetComponent<RectTransform>());
        return go;
    }

    static Image ChildFill(GameObject background, Color color)
    {
        var go = ImageGo("Fill", background.transform, color, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(2f, 2f);
        rt.offsetMax = new Vector2(-2f, -2f);
        var image = go.GetComponent<Image>();
        image.type = Image.Type.Filled;
        image.fillMethod = Image.FillMethod.Horizontal;
        image.fillAmount = 1f;
        return image;
    }

    static GameObject ImageGo(string name, Transform parent, Color color, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return go;
    }

    static TMP_Text Label(Ctx ctx, string name, Transform parent, string text, Vector2 anchor, Vector2 pos, Vector2 size, float fontSize, Color color, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var tmp = go.AddComponent<TextMeshProUGUI>();
        if (ctx.Font != null)
            tmp.font = ctx.Font;
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = align;
        tmp.raycastTarget = false;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        return tmp;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.pivot = new Vector2(0.5f, 0.5f);
    }

    static Transform Child(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    static GameObject SolidMesh(Transform visual, string name, Vector3 localPos, Vector3 localScale, Material mat, PrimitiveType type)
    {
        var mesh = GameObject.CreatePrimitive(type);
        mesh.name = name;
        mesh.transform.SetParent(visual, false);
        mesh.transform.localPosition = localPos;
        mesh.transform.localScale = localScale;
        Object.DestroyImmediate(mesh.GetComponent<Collider>());
        var renderer = mesh.GetComponent<Renderer>();
        renderer.sharedMaterial = mat;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        return mesh;
    }

    static void BoxSegment(Transform parent, string name, Vector3 localPos, Vector3 size, Material mat)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var visual = Child(go.transform, "Model_Segment");
        SolidMesh(visual, "Mesh", Vector3.zero, size, mat, PrimitiveType.Cube);
        var box = go.AddComponent<BoxCollider>();
        box.size = size;
    }

    static Material MakeParticleMaterial()
    {
        var existing = AssetDatabase.LoadAssetAtPath<Material>(ParticleMatPath);
        if (existing != null)
            return existing;

        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null)
            shader = Shader.Find("Sprites/Default");
        var mat = new Material(shader);
        AssetDatabase.CreateAsset(mat, ParticleMatPath);
        return mat;
    }

    static ParticleSystem MakeParticles(GameObject host, Material mat, Color color, float rate, float size, float speed)
    {
        var ps = host.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = true;
        main.startLifetime = 0.65f;
        main.startSpeed = speed;
        main.startSize = size;
        main.startColor = color;
        main.maxParticles = 40;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = ps.emission;
        emission.rateOverTime = rate;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 14f;
        shape.radius = 0.12f;
        var renderer = host.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = mat;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        return ps;
    }

    static void SetObject(Object target, string field, Object value)
    {
        var so = new SerializedObject(target);
        var prop = so.FindProperty(field);
        if (prop == null)
        {
            Debug.LogError("Missing field " + field + " on " + target);
            return;
        }

        prop.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void AddBuildScene(string targetScenePath)
    {
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        for (int i = 0; i < scenes.Count; i++)
        {
            if (scenes[i].path == targetScenePath)
                return;
        }

        scenes.Add(new EditorBuildSettingsScene(targetScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    static Vector2 FindFlatSpot(Terrain terrain, Vector2 center, float radius, float sampleStep)
    {
        if (terrain == null || terrain.terrainData == null)
            return center;

        Vector2 best = center;
        float bestScore = float.MaxValue;
        float centerH = terrain.SampleHeight(new Vector3(center.x, 0f, center.y));

        for (float x = -radius; x <= radius; x += sampleStep)
        {
            for (float z = -radius; z <= radius; z += sampleStep)
            {
                var p = new Vector2(center.x + x, center.y + z);
                if (Vector2.Distance(center, p) > radius)
                    continue;
                float h = terrain.SampleHeight(new Vector3(p.x, 0f, p.y));
                float slope = TerrainSlope(terrain, p);
                float dist = Vector2.Distance(center, p);
                // Prefer flat and near center; slight bias against much lower/higher than center.
                float score = slope * 10f + dist * 0.05f + Mathf.Abs(h - centerH) * 0.02f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = p;
                }
            }
        }

        return best;
    }

    static float TerrainSlope(Terrain terrain, Vector2 xz)
    {
        float d = 1.5f;
        float h = terrain.SampleHeight(new Vector3(xz.x, 0f, xz.y));
        float hx1 = terrain.SampleHeight(new Vector3(xz.x + d, 0f, xz.y));
        float hx2 = terrain.SampleHeight(new Vector3(xz.x - d, 0f, xz.y));
        float hz1 = terrain.SampleHeight(new Vector3(xz.x, 0f, xz.y + d));
        float hz2 = terrain.SampleHeight(new Vector3(xz.x, 0f, xz.y - d));
        return Mathf.Max(Mathf.Abs(hx1 - hx2), Mathf.Abs(hz1 - hz2)) / (d * 2f);
    }

    static bool IsNearWater(Vector2 xz, float minDistance)
    {
        // Heuristic: avoid built water objects/volumes by name. UNVERIFIED without scene runtime.
        var all = Resources.FindObjectsOfTypeAll<GameObject>();
        for (int i = 0; i < all.Length; i++)
        {
            var go = all[i];
            if (go == null || !go.scene.IsValid() || go.hideFlags != HideFlags.None) continue;
            string n = go.name.ToLowerInvariant();
            if (!n.Contains("water") && !n.Contains("river") && !n.Contains("lake") && !n.Contains("ocean"))
                continue;

            var mf = go.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
            {
                var r = go.GetComponent<Renderer>();
                if (r != null)
                {
                    var b = r.bounds;
                    Vector2 closest = new Vector2(Mathf.Clamp(xz.x, b.min.x, b.max.x), Mathf.Clamp(xz.y, b.min.z, b.max.z));
                    if (Vector2.Distance(xz, closest) < minDistance)
                        return true;
                }
            }
            else
            {
                // Fallback: transform proximity for water markers/objects.
                var p = go.transform.position;
                if (Vector2.Distance(xz, new Vector2(p.x, p.z)) < minDistance + 10f)
                    return true;
            }
        }
        return false;
    }

    static bool HasLineOfSight(Terrain terrain, Vector2 from, Vector2 to)
    {
        if (terrain == null) return true;
        float fromH = terrain.SampleHeight(new Vector3(from.x, 0f, from.y)) + 2.0f;
        float toH = terrain.SampleHeight(new Vector3(to.x, 0f, to.y)) + 2.0f;
        int steps = 12;
        for (int i = 1; i < steps; i++)
        {
            float t = i / (float)steps;
            Vector2 p = Vector2.Lerp(from, to, t);
            float ground = terrain.SampleHeight(new Vector3(p.x, 0f, p.y));
            float line = Mathf.Lerp(fromH, toH, t);
            if (ground > line - 0.3f)
                return false;
        }
        return true;
    }

    static Vector2 FindRangePostSite(Terrain terrain, Vector2 crash, Vector2 wreck)
    {
        Vector2 preferredDir = (new Vector2(650f, 620f) - crash);
        if (preferredDir.sqrMagnitude < 0.01f) preferredDir = new Vector2(1f, 1f);
        preferredDir.Normalize();

        Vector2 best = crash + preferredDir * 80f;
        float bestScore = float.MaxValue;
        bool found = false;

        for (int ring = 0; ring < 3; ring++)
        {
            float distance = 70f + ring * 12f; // 70,82,94m (within 60-100)
            for (int deg = -70; deg <= 70; deg += 10)
            {
                float rad = (Mathf.Atan2(preferredDir.y, preferredDir.x) + deg * Mathf.Deg2Rad);
                Vector2 d = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                Vector2 candidate = crash + d * distance;
                float dist = Vector2.Distance(crash, candidate);
                if (dist < 60f || dist > 100f) continue;
                if (IsNearWater(candidate, 8f)) continue;

                float slope = TerrainSlope(terrain, candidate);
                float score = slope * 20f + Mathf.Abs(dist - 80f) * 0.05f;
                if (Vector2.Distance(candidate, wreck) < 15f) score += 20f;
                bool los = HasLineOfSight(terrain, crash, candidate);
                if (!los) score += 25f;

                if (score < bestScore)
                {
                    bestScore = score;
                    best = FindFlatSpot(terrain, candidate, 8f, 2f);
                    found = true;
                }
            }
        }

        if (!found)
            best = FindFlatSpot(terrain, crash + preferredDir * 80f, 12f, 2f);
        return best;
    }

    static void LiftAboveTerrain(Ctx ctx, Transform t, float clearance)
    {
        if (t == null) return;
        var renderers = t.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return;
        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);

        float minTerrain = float.MaxValue;
        Vector3[] samples =
        {
            new Vector3(b.min.x, 0f, b.min.z),
            new Vector3(b.min.x, 0f, b.max.z),
            new Vector3(b.max.x, 0f, b.min.z),
            new Vector3(b.max.x, 0f, b.max.z),
            new Vector3(b.center.x, 0f, b.center.z),
        };
        for (int i = 0; i < samples.Length; i++)
            minTerrain = Mathf.Min(minTerrain, Ground(ctx, samples[i].x, samples[i].z));
        if (minTerrain == float.MaxValue) minTerrain = Ground(ctx, b.center.x, b.center.z);

        float delta = (minTerrain + clearance) - b.min.y;
        if (Mathf.Abs(delta) > 0.001f)
            t.position += new Vector3(0f, delta, 0f);
    }

    static void CreateGroundedPrimitive(Ctx ctx, Transform parent, string name, Vector3 worldPos, Vector3 scale, Material mat, PrimitiveType type, float lift)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, true);
        go.transform.position = At(ctx, worldPos.x, worldPos.z, lift);
        SolidMesh(Child(go.transform, "Model_" + name), name + "Mesh", Vector3.zero, scale, mat, type);
    }

    static void CreateGuidePath(Ctx ctx, Vector2 from, Vector2 to)
    {
        var root = new GameObject("GuidePath").transform;
        root.SetParent(ctx.World, true);
        int count = 8;
        for (int i = 1; i <= count; i++)
        {
            float t = i / (float)(count + 1);
            Vector2 p = Vector2.Lerp(from, to, t);
            Vector2 dir = (to - from).normalized;
            Vector2 side = new Vector2(-dir.y, dir.x) * ((i % 2 == 0) ? 0.6f : -0.6f);
            p += side * 0.2f;
            var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            marker.name = "PathMarker";
            Object.DestroyImmediate(marker.GetComponent<Collider>());
            marker.transform.SetParent(root, true);
            marker.transform.position = At(ctx, p.x, p.y, 0.03f);
            marker.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg, 0f);
            marker.transform.localScale = new Vector3(0.5f, 0.06f, 0.9f);
            var r = marker.GetComponent<Renderer>();
            r.sharedMaterial = ctx.Mat["Dirt"];
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    static void CreateCrashStory(Ctx ctx, Vector2 seatPos, Vector2 wreckPos, Vector2 crashDir)
    {
        var story = new GameObject("CrashStory").transform;
        story.SetParent(ctx.CrashStart, true);
        Vector2 side = new Vector2(-crashDir.y, crashDir.x);

        // Dragged/cleared strip from seat toward wreck (simple grounded dirt patches).
        int stripCount = 10;
        float stripLen = Mathf.Min(CrashLineLength, Vector2.Distance(seatPos, wreckPos) + 10f);
        Vector2 stripStart = seatPos + crashDir * 3f;
        Vector2 stripEnd = seatPos + crashDir * stripLen;
        for (int i = 0; i < stripCount; i++)
        {
            float t = i / (float)(stripCount - 1);
            Vector2 p = Vector2.Lerp(stripStart, stripEnd, t);
            p += side * Mathf.Sin(i * 0.8f) * 1.2f;
            var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            strip.name = "CrashStrip";
            Object.DestroyImmediate(strip.GetComponent<Collider>());
            strip.transform.SetParent(story, true);
            strip.transform.position = At(ctx, p.x, p.y, 0.02f);
            strip.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(crashDir.x, crashDir.y) * Mathf.Rad2Deg + (i % 2 == 0 ? -8f : 8f), 0f);
            strip.transform.localScale = new Vector3(2.2f, 0.05f, 4.5f);
            var r = strip.GetComponent<Renderer>();
            r.sharedMaterial = ctx.Mat["Dirt"];
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // Broken/fallen trunks (simple primitives, no big colliders on path; wreck side only).
        CreateFallenTrunk(ctx, story, wreckPos + side * 6f + crashDir * 4f, crashDir, 35f);
        CreateFallenTrunk(ctx, story, wreckPos - side * 7f - crashDir * 2f, crashDir, -20f);
        CreateFallenTrunk(ctx, story, seatPos + side * 5f + crashDir * 12f, crashDir, 70f);

        // Scattered debris near wreck (small boxes). Keep off walking path by placing around wreck side.
        CreateDebrisBox(ctx, story, "Debris_Tail", wreckPos - crashDir * 14f + side * 3f, new Vector3(5f, 0.8f, 3.5f), Quaternion.Euler(12f, 20f, -18f));
        CreateDebrisBox(ctx, story, "Debris_Wing", wreckPos + side * 12f - crashDir * 2f, new Vector3(8f, 0.25f, 2.8f), Quaternion.Euler(4f, -15f, 25f));
        CreateDebrisBox(ctx, story, "Debris_Luggage1", wreckPos + crashDir * 6f - side * 4f, new Vector3(0.9f, 0.5f, 0.7f), Quaternion.Euler(0f, 25f, 0f));
        CreateDebrisBox(ctx, story, "Debris_Luggage2", wreckPos + crashDir * 8f - side * 2.5f, new Vector3(0.8f, 0.45f, 0.6f), Quaternion.Euler(0f, -10f, 8f));
        CreateDebrisBox(ctx, story, "Debris_Panel", wreckPos - crashDir * 5f - side * 6f, new Vector3(1.8f, 0.12f, 1.2f), Quaternion.Euler(8f, 40f, 0f));

        // Dim fire marker + light smoke (small limits, no shadows).
        Vector3 firePos = At(ctx, wreckPos.x + crashDir.x * 4f + side.x * 2f, wreckPos.y + crashDir.y * 4f + side.y * 2f, 0.05f);
        CreateGroundedPrimitive(ctx, story, "FireMarker", new Vector3(firePos.x, 0f, firePos.z), new Vector3(1.2f, 0.35f, 1.2f), ctx.Mat["Hazard"], PrimitiveType.Cube, 0.05f);
        var smokeGo = new GameObject("CrashSmoke");
        smokeGo.transform.SetParent(story, true);
        smokeGo.transform.position = firePos + Vector3.up * 0.3f;
        var particleMat = MakeParticleMaterial();
        var ps = MakeParticles(smokeGo, particleMat, new Color(0.35f, 0.35f, 0.35f, 0.35f), 12f, 0.55f, 2.2f);
        var main = ps.main;
        main.maxParticles = 30;
        main.startLifetime = 2.2f;
        main.startSpeed = 0.35f;
        var emission = ps.emission;
        emission.rateOverTime = 6f;
        var shape = ps.shape;
        shape.radius = 0.35f;
        var renderer = smokeGo.GetComponent<ParticleSystemRenderer>();
        if (renderer != null)
        {
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        var fireLight = new GameObject("CrashFireLight").AddComponent<Light>();
        fireLight.transform.SetParent(story, true);
        fireLight.transform.position = firePos + Vector3.up * 0.8f;
        fireLight.type = LightType.Point;
        fireLight.color = new Color(1f, 0.45f, 0.15f);
        fireLight.range = 8f;
        fireLight.intensity = 1.2f;
        fireLight.shadows = LightShadows.None;
    }

    static void CreateFallenTrunk(Ctx ctx, Transform parent, Vector2 pos, Vector2 crashDir, float yawOffset)
    {
        var trunk = new GameObject("FallenTrunk");
        trunk.transform.SetParent(parent, true);
        trunk.transform.position = At(ctx, pos.x, pos.y, 0.35f);
        trunk.transform.rotation = Quaternion.Euler(90f, Mathf.Atan2(crashDir.x, crashDir.y) * Mathf.Rad2Deg + yawOffset, 0f);
        SolidMesh(Child(trunk.transform, "Model_Trunk"), "Trunk", Vector3.zero, new Vector3(0.5f, 2.2f, 0.5f), ctx.Mat["Bark"], PrimitiveType.Cylinder);
        var brokenTop = SolidMesh(Child(trunk.transform, "Model_Top"), "BrokenTop", new Vector3(0f, 1.8f, 0.2f), new Vector3(1.2f, 0.8f, 1.2f), ctx.Mat["LeafB"], PrimitiveType.Sphere);
        brokenTop.transform.localScale = new Vector3(1.2f, 0.6f, 1.2f);
        // Visual-only: no collider (prevents invisible walls on/near route).
    }

    static void CreateDebrisBox(Ctx ctx, Transform parent, string name, Vector2 pos, Vector3 size, Quaternion rot)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, true);
        go.transform.position = At(ctx, pos.x, pos.y, size.y * 0.5f + 0.05f);
        go.transform.rotation = rot;
        SolidMesh(Child(go.transform, "Model"), "Mesh", Vector3.zero, size, ctx.Mat["Metal"], PrimitiveType.Cube);
        // Visual-only: no collider (prevents invisible walls).
    }

    internal static void DisableImportedColliders(GameObject root)
    {
        if (root == null) return;
        var colliders = root.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders.Length; i++)
            colliders[i].enabled = false;
    }

    static void AddSimpleBoxCollider(GameObject root, Vector3 center, Vector3 size)
    {
        if (root == null) return;
        var box = root.GetComponent<BoxCollider>();
        if (box == null) box = root.AddComponent<BoxCollider>();
        box.isTrigger = false;
        box.center = center;
        box.size = size;
    }

    static void AddSimpleBoxColliderForRenderers(GameObject root)
    {
        if (root == null) return;
        var renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return;

        // Build collider in root-local space. Avoid world-AABB sizing on rotated wrecks (causes oversized invisible walls).
        bool has = false;
        Bounds local = new Bounds(Vector3.zero, Vector3.zero);
        for (int i = 0; i < renderers.Length; i++)
        {
            var r = renderers[i];
            var mf = r.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
            {
                Bounds lb = mf.sharedMesh.bounds;
                Vector3 c = lb.center;
                Vector3 e = lb.extents;
                Vector3[] corners =
                {
                    c+new Vector3(e.x,e.y,e.z), c+new Vector3(-e.x,e.y,e.z), c+new Vector3(e.x,-e.y,e.z), c+new Vector3(-e.x,-e.y,e.z),
                    c+new Vector3(e.x,e.y,-e.z), c+new Vector3(-e.x,e.y,-e.z), c+new Vector3(e.x,-e.y,-e.z), c+new Vector3(-e.x,-e.y,-e.z)
                };
                for (int k = 0; k < corners.Length; k++)
                {
                    Vector3 lp = root.transform.InverseTransformPoint(r.transform.TransformPoint(corners[k]));
                    if (!has) { local = new Bounds(lp, Vector3.zero); has = true; }
                    else local.Encapsulate(lp);
                }
            }
            else
            {
                Bounds wb = r.bounds;
                Vector3 min = wb.min;
                Vector3 max = wb.max;
                Vector3[] corners =
                {
                    new Vector3(min.x,min.y,min.z), new Vector3(max.x,min.y,min.z), new Vector3(min.x,max.y,min.z), new Vector3(max.x,max.y,min.z),
                    new Vector3(min.x,min.y,max.z), new Vector3(max.x,min.y,max.z), new Vector3(min.x,max.y,max.z), new Vector3(max.x,max.y,max.z)
                };
                for (int k = 0; k < corners.Length; k++)
                {
                    Vector3 lp = root.transform.InverseTransformPoint(corners[k]);
                    if (!has) { local = new Bounds(lp, Vector3.zero); has = true; }
                    else local.Encapsulate(lp);
                }
            }
        }

        if (!has) return;
        var box = root.GetComponent<BoxCollider>();
        if (box == null) box = root.AddComponent<BoxCollider>();
        box.isTrigger = false;
        box.center = local.center;
        box.size = local.size;
    }

    static int ClearPathCorridor(Scene scene, Vector2 from, Vector2 to, float radius)
    {
        // Gameplay unblocker: disable non-trigger colliders blocking the guided route.
        // Uses collider-bounds proximity (not transform origin) to catch offset/invisible colliders.
        // Do not delete source assets/objects; copied scene only.
        int disabled = 0;
        var all = Resources.FindObjectsOfTypeAll<GameObject>();
        for (int i = 0; i < all.Length; i++)
        {
            var go = all[i];
            if (go == null || !go.scene.IsValid() || go.scene != scene) continue;
            if (go.hideFlags != HideFlags.None) continue;

            string n = go.name.ToLowerInvariant();
            string path = GetTransformPath(go.transform).ToLowerInvariant();
            if (n.Contains("terrain") || n.Contains("player") ||
                n.Contains("armature") || n.Contains("capsule") ||
                path.Contains("rangepost1") || path.Contains("armycamp1") || path.Contains("rations1") ||
                path.Contains("wildlife") || path.Contains("trap") || path.Contains("campfire") ||
                path.Contains("act1systems") || path.Contains("guidepath") ||
                n.Contains("item_") || n.Contains("trigger") || n.Contains("spawn") || n.Contains("deer") ||
                n.Contains("maincamera") || n.Contains("canvas") || n.Contains("eventsystem"))
                continue;
            // Keep large water surfaces (avoid falling through world); other blockers on route are disabled.
            if ((n.Contains("water") || n.Contains("ocean") || n.Contains("river") || n.Contains("lake")) &&
                !n.Contains("rock") && !n.Contains("debris"))
                continue;
            if (go.GetComponentInParent<CharacterController>() != null) continue;
            if (go.GetComponentInParent<Terrain>() != null) continue;

            var cols = go.GetComponentsInChildren<Collider>(true);
            for (int c = 0; c < cols.Length; c++)
            {
                var col = cols[c];
                if (col == null || !col.enabled || col.isTrigger) continue;
                if (col is TerrainCollider) continue;

                Bounds b = col.bounds;
                Vector2 center2 = new Vector2(b.center.x, b.center.z);
                Vector2 segClosest = ClosestPointOnSegment(center2, from, to);
                Vector2 boundsClosest = new Vector2(Mathf.Clamp(segClosest.x, b.min.x, b.max.x), Mathf.Clamp(segClosest.y, b.min.z, b.max.z));
                float dist = Vector2.Distance(segClosest, boundsClosest);
                if (dist > radius) continue;

                // Disable route blockers aggressively; protect only explicit gameplay/player/terrain paths above.
                col.enabled = false;
                disabled++;
                Debug.Log("[Act1Builder] Disabled route blocker collider: " + path + " (" + col.GetType().Name + ", size " + Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)).ToString("F1") + "m)");
            }
        }
        return disabled;
    }

    static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        return Vector2.Distance(p, ClosestPointOnSegment(p, a, b));
    }

    static Vector2 ClosestPointOnSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float lenSq = ab.sqrMagnitude;
        if (lenSq < 0.0001f) return a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
        return a + ab * t;
    }

    static string GetTransformPath(Transform t)
    {
        if (t == null) return string.Empty;
        string path = t.name;
        while (t.parent != null)
        {
            t = t.parent;
            path = t.name + "/" + path;
        }
        return path;
    }

    static Vector2 FindTallTreeNear(Terrain terrain, Vector2 targetXZ, float maxRadius)
    {
        if (terrain == null || terrain.terrainData == null)
            return targetXZ;

        var data = terrain.terrainData;
        var trees = data.treeInstances;
        if (trees == null || trees.Length == 0)
            return targetXZ;

        Vector3 tPos = terrain.transform.position;
        Vector3 tSize = data.size;
        float bestDistSq = maxRadius * maxRadius;
        Vector2 best = targetXZ;
        bool found = false;

        for (int i = 0; i < trees.Length; i++)
        {
            if (trees[i].heightScale < 0.75f)
                continue;
            float wx = tPos.x + trees[i].position.x * tSize.x;
            float wz = tPos.z + trees[i].position.z * tSize.z;
            float dx = wx - targetXZ.x;
            float dz = wz - targetXZ.y;
            float dSq = dx * dx + dz * dz;
            if (dSq < bestDistSq)
            {
                bestDistSq = dSq;
                best = new Vector2(wx, wz);
                found = true;
            }
        }

        return found ? best : targetXZ;
    }

    enum ColliderKind
    {
        None,
        Box,
        Mesh
    }

    static GameObject InstantiateFittedModel(GameObject prefab, Transform parent, string name, Vector3 localPos,
        float targetHeight, ColliderKind collider, Vector3? extraScale = null)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.name = name;
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.identity;

        var renderers = go.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length > 0)
        {
            var bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);

            if (bounds.size.y > 0.001f)
            {
                float scale = targetHeight / bounds.size.y;
                Vector3 scaleVector = extraScale ?? Vector3.one;
                go.transform.localScale = Vector3.Scale(go.transform.localScale,
                    new Vector3(scale * scaleVector.x, scale * scaleVector.y, scale * scaleVector.z));
                bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++)
                    bounds.Encapsulate(renderers[i].bounds);
            }

            float bottomOffset = go.transform.position.y - bounds.min.y;
            go.transform.position += new Vector3(0f, bottomOffset, 0f);
        }

        if (collider == ColliderKind.Box && go.GetComponentInChildren<Collider>() == null)
        {
            var box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, targetHeight * 0.5f, 0f);
            box.size = new Vector3(targetHeight, targetHeight, targetHeight);
        }
        else if (collider == ColliderKind.Mesh)
        {
            AddMeshColliders(go);
        }

        return go;
    }

    static void AddMeshColliders(GameObject root)
    {
        var filters = root.GetComponentsInChildren<MeshFilter>(true);
        for (int i = 0; i < filters.Length; i++)
        {
            var filter = filters[i];
            if (filter.sharedMesh == null)
                continue;

            var meshCollider = filter.GetComponent<MeshCollider>();
            if (meshCollider == null)
                meshCollider = filter.gameObject.AddComponent<MeshCollider>();
            meshCollider.sharedMesh = filter.sharedMesh;
            meshCollider.convex = false;
            meshCollider.isTrigger = false;
        }
    }

    static GameObject CreateModelPickup(Ctx ctx, Transform parent, string itemName, Vector3 world, string assetPath, float targetSize, Material fallbackMat, PrimitiveType fallbackShape)
    {
        return CreateModelPickup(ctx, parent, itemName, world, new[] { assetPath }, targetSize, fallbackMat, fallbackShape);
    }

    /// <summary>
    /// Instantiates the first available model from <paramref name="assetPaths"/>, scales it to
    /// <paramref name="targetSize"/> and adds the pickup trigger. Falls back to a primitive.
    /// </summary>
    static GameObject CreateModelPickup(Ctx ctx, Transform parent, string itemName, Vector3 world, string[] assetPaths,
        float targetSize, Material fallbackMat, PrimitiveType fallbackShape, string[] texturePaths = null, string objectName = null)
    {
        GameObject prefab = null;
        string usedPath = null;
        if (assetPaths != null)
        {
            for (int i = 0; i < assetPaths.Length; i++)
            {
                if (string.IsNullOrEmpty(assetPaths[i]))
                    continue;
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPaths[i]);
                if (prefab != null)
                {
                    usedPath = assetPaths[i];
                    break;
                }
            }
        }

        if (prefab == null)
        {
            Debug.LogWarning("[Act1Builder] No model found for " + itemName + "; using primitive fallback.");
            return CreatePickup(ctx, parent, itemName, world, fallbackMat, fallbackShape,
                new Vector3(targetSize, targetSize, targetSize), objectName);
        }

        var go = new GameObject(objectName ?? ("Item_" + SanitizeName(itemName)));
        go.transform.position = world;
        go.transform.SetParent(parent, true);
        var visual = Child(go.transform, "Model_Mesh");
        var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, visual);
        model.name = "Model_" + SanitizeName(itemName);
        DisableImportedColliders(model);

        var renderers = model.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length > 0)
        {
            var bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
            float maxDim = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            if (maxDim > 0.001f)
                model.transform.localScale *= targetSize / maxDim;
        }

        ApplyModelMaterial(model, fallbackMat, "RangePost_" + SanitizeName(itemName), texturePaths);

        var box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(Mathf.Max(0.35f, targetSize), Mathf.Max(0.35f, targetSize), Mathf.Max(0.35f, targetSize));
        var pickup = go.AddComponent<PickupItem>();
        var so = new SerializedObject(pickup);
        so.FindProperty("itemName").stringValue = itemName;
        so.FindProperty("amount").intValue = 1;
        so.FindProperty("pickupSfx").objectReferenceValue = ctx.Sfx;
        so.ApplyModifiedPropertiesWithoutUndo();
        Debug.Log("[Act1Builder] " + itemName + " pickup uses " + usedPath);
        return go;
    }

    /// <summary>Assigns imported textures to a model's renderers, creating URP/Lit materials under Materials/Act1.</summary>
    static void ApplyModelMaterial(GameObject model, Material fallbackMat, string materialName, string[] texturePaths)
    {
        if (model == null || (texturePaths == null || texturePaths.Length == 0))
            return;

        string basePath = null;
        for (int i = 0; i < texturePaths.Length; i++)
        {
            if (string.IsNullOrEmpty(texturePaths[i]))
                continue;
            string file = System.IO.Path.GetFileNameWithoutExtension(texturePaths[i]).ToLowerInvariant();
            if (file.Contains("normal") || file.Contains("metallic") || file.Contains("rough") ||
                file.Contains("_ao") || file.Contains("opacity") || file.Contains("specular"))
                continue;
            basePath = texturePaths[i];
            break;
        }
        if (basePath == null)
            return;

        Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            string rendererMat = renderers[i].sharedMaterial != null
                ? renderers[i].sharedMaterial.name.ToLowerInvariant()
                : string.Empty;

            string chosenPath = basePath;
            string suffix = string.Empty;
            if (texturePaths.Length > 1)
            {
                // Chocolate bars ship a separate front/back wrapper texture.
                if (rendererMat.Contains("back") || rendererMat.Contains("02"))
                {
                    chosenPath = texturePaths.Length > 1 ? texturePaths[1] : basePath;
                    suffix = "_Back";
                }
            }

            Material mat = GetOrCreateArtMaterial(materialName + suffix, chosenPath);
            renderers[i].sharedMaterial = mat;
        }
    }

    internal static Material GetOrCreateArtMaterial(string name, string diffuseTexturePath, string folder = "Assets/_Project/Materials/Act1")
    {
        if (!AssetDatabase.IsValidFolder(folder))
            AssetDatabase.CreateFolder(System.IO.Path.GetDirectoryName(folder).Replace('\\', '/'), System.IO.Path.GetFileName(folder));

        string path = folder + "/" + name + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            mat = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(mat, path);
        }

        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(diffuseTexturePath);
        if (tex != null && mat.HasProperty("_BaseMap"))
        {
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(mat);
        }
        return mat;
    }

    internal static Bounds RenderBounds(GameObject root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
            return new Bounds(root.transform.position, Vector3.zero);

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    static GameObject CreateBandagePickup(Ctx ctx, Transform parent, Vector3 world)
    {
        var blendPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/_Project/Art/Models/worn-bandages/source/Sketchfab_2023_02_18_04_44_45.blend");
        if (blendPrefab != null)
            return CreateModelPickup(ctx, parent, "Bandages", world,
                "Assets/_Project/Art/Models/worn-bandages/source/Sketchfab_2023_02_18_04_44_45.blend",
                0.24f, ctx.Mat["White"], PrimitiveType.Cylinder);

        var go = CreatePickup(ctx, parent, "Bandages", world, ctx.Mat["White"], PrimitiveType.Cylinder, new Vector3(0.18f, 0.12f, 0.18f));
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(
            "Assets/_Project/Art/Models/worn-bandages/textures/SM_bandages_T_bandages_bloody_BaseColor_1001.png");
        if (tex != null)
        {
            var mat = MakeLit("Bandages", Color.white, reuseExisting: true);
            mat.SetTexture("_BaseMap", tex);
            EditorUtility.SetDirty(mat);
            var rend = go.GetComponentInChildren<Renderer>();
            if (rend != null)
                rend.sharedMaterial = mat;
        }
        return go;
    }

    static GameObject CreateMedkitPickup(Ctx ctx, Transform parent, Vector3 world)
    {
        // Prefer the real medical kit supplied with Act 1; keep the marked primitive as fallback.
        foreach (string path in MedkitModelPaths)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
            {
                return CreateModelPickup(ctx, parent, "Medkit", world, MedkitModelPaths, 0.32f,
                    ctx.Mat["White"], PrimitiveType.Cube, MedkitTexturePaths, "Item_Medkit");
            }
        }

        var go = CreatePickup(ctx, parent, "Medkit", world, ctx.Mat["White"], PrimitiveType.Cube,
            new Vector3(0.3f, 0.18f, 0.24f), "Item_Medkit");
        Transform visual = go.transform.Find("Model_Mesh");
        if (visual != null)
        {
            // Simple red cross so the medkit reads at a glance beside the other supplies.
            SolidMesh(visual, "MedkitCrossH", new Vector3(0f, 0.11f, 0f), new Vector3(0.2f, 0.02f, 0.06f), ctx.Mat["Hazard"], PrimitiveType.Cube);
            SolidMesh(visual, "MedkitCrossV", new Vector3(0f, 0.11f, 0f), new Vector3(0.06f, 0.02f, 0.18f), ctx.Mat["Hazard"], PrimitiveType.Cube);
        }
        return go;
    }
}

/// <summary>
/// Shared editor construction for the enterable range-post shelter and its supply crate.
/// Both Act 1 and Act 2 call these methods so the two posts cannot drift apart.
/// </summary>
public static class RangePostShelterBuilder
{
    public const float DoorWidth = 1.4f;
    public const float DoorClearHeight = 2.2f;

    public static Transform BuildShelter(Transform post, Vector3 worldPosition, Vector3 approachFrom,
        IDictionary<string, Material> materials, bool includeTable, bool openFront = false)
    {
        if (post == null || materials == null)
            return null;

        post.position = worldPosition;

        // Local -Z is the doorway; point it back along the player's approach.
        Vector3 approach = new Vector3(approachFrom.x - worldPosition.x, 0f, approachFrom.z - worldPosition.z);
        if (approach.sqrMagnitude > 0.001f)
            post.rotation = Quaternion.LookRotation(-approach.normalized, Vector3.up);

        Transform visual = post.Find("Model_Booth");
        if (visual == null)
        {
            visual = new GameObject("Model_Booth").transform;
            visual.SetParent(post, false);
        }

        Material wood = materials["Wood"];
        Material bark = materials["Bark"];

        // Keep the flat floor above sampled terrain. Open-front shelters have at least 3 m overhead clearance.
        BoxSegment(visual, "Floor", new Vector3(0f, 0.1f, 0f), new Vector3(5.5f, 0.2f, 4.5f), wood);
        BoxSegment(visual, "Roof", new Vector3(0f, openFront ? 3.3f : 3.1f, 0f), new Vector3(6f, 0.2f, 5f), bark);

        // Keep the back and side walls shared; Range Post 2 omits its front wall entirely.
        float wallHeight = openFront ? 3.2f : 2.9f;
        float wallCenter = openFront ? 1.6f : 1.55f;
        BoxSegment(visual, "WallBack", new Vector3(0f, wallCenter, 2.15f), new Vector3(5.5f, wallHeight, 0.2f), wood);
        BoxSegment(visual, "WallLeft", new Vector3(-2.65f, wallCenter, 0f), new Vector3(0.2f, wallHeight, 4.5f), wood);
        BoxSegment(visual, "WallRight", new Vector3(2.65f, wallCenter, 0f), new Vector3(0.2f, wallHeight, 4.5f), wood);

        if (!openFront)
        {
            BoxSegment(visual, "WallFrontLeft", new Vector3(-1.675f, 1.55f, -2.15f), new Vector3(1.95f, 2.9f, 0.2f), wood);
            BoxSegment(visual, "WallFrontRight", new Vector3(1.675f, 1.55f, -2.15f), new Vector3(1.95f, 2.9f, 0.2f), wood);
            // Floor top is 0.2 m and the lintel bottom is 2.4 m: a 2.2 m clear opening.
            BoxSegment(visual, "DoorLintel", new Vector3(0f, 2.55f, -2.15f), new Vector3(DoorWidth, 0.3f, 0.2f), wood);
        }
        else
        {
            BoxSegment(visual, "EntryRamp", new Vector3(0f, 0.098f, -2.85f), new Vector3(5.1f, 0.1f, 1.2f), wood);
            visual.Find("EntryRamp").localRotation = Quaternion.Euler(-5f, 0f, 0f);
        }

        if (includeTable)
            SolidMesh(visual, "Table", new Vector3(-1.4f, 0.75f, 0.8f), new Vector3(1.8f, 0.12f, 0.8f), wood, PrimitiveType.Cube);

        return visual;
    }

    public static Transform CreateSupplyCrate(Transform parent, Vector3 worldPosition,
        IDictionary<string, Material> materials, bool useRealCrateModel = false,
        string modelPath = null, string texturePath = null, string materialName = "RangePostSupplyCrate",
        string materialFolder = "Assets/_Project/Materials/Act1")
    {
        if (parent == null || materials == null)
            return null;

        Material wood = materials["Wood"];
        var crate = new GameObject("SupplyCrate");
        crate.transform.SetParent(parent, true);
        crate.transform.position = worldPosition;

        var visual = new GameObject("CrateModel").transform;
        visual.SetParent(crate.transform, false);

        bool realCrate = false;
        Material crateBodyMat = wood;
        if (useRealCrateModel)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath ?? Act1SceneBuilder.CrateModelPath);
            if (prefab != null)
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, visual);
                model.name = "CrateMesh";
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                model.transform.localScale = Vector3.one;
                Act1SceneBuilder.DisableImportedColliders(model);

                Bounds bounds = Act1SceneBuilder.RenderBounds(model);
                if (bounds.size.x > 0.001f && bounds.size.y > 0.001f && bounds.size.z > 0.001f)
                {
                    // Keep the body under the 0.6 m lid hinge and within the crate footprint.
                    float scaleY = 0.58f / bounds.size.y;
                    float scaleXZ = 0.8f / Mathf.Max(bounds.size.x, bounds.size.z);
                    model.transform.localScale = Vector3.one * Mathf.Min(scaleY, scaleXZ);

                    Bounds scaled = Act1SceneBuilder.RenderBounds(model);
                    model.transform.position += new Vector3(
                        crate.transform.position.x - scaled.center.x,
                        crate.transform.position.y - scaled.min.y,
                        crate.transform.position.z - scaled.center.z);

                    Material crateMat = Act1SceneBuilder.GetOrCreateArtMaterial(
                        materialName, texturePath ?? Act1SceneBuilder.CrateTexturePath, materialFolder);
                    foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
                        renderer.sharedMaterial = crateMat;
                    crateBodyMat = crateMat;
                }

                // Marker so Act1FlowManager keeps the real crate instead of swapping in the open proxy.
                var marker = new GameObject("CrateFront");
                marker.transform.SetParent(crate.transform, false);
                realCrate = true;
            }
        }

        if (!realCrate)
        {
            SolidMesh(visual, "CrateBottom", new Vector3(0f, 0.08f, 0f), new Vector3(0.82f, 0.16f, 0.82f), wood, PrimitiveType.Cube);
            SolidMesh(visual, "CrateFront", new Vector3(0f, 0.34f, -0.36f), new Vector3(0.82f, 0.52f, 0.1f), wood, PrimitiveType.Cube);
            SolidMesh(visual, "CrateBack", new Vector3(0f, 0.34f, 0.36f), new Vector3(0.82f, 0.52f, 0.1f), wood, PrimitiveType.Cube);
            SolidMesh(visual, "CrateLeft", new Vector3(-0.36f, 0.34f, 0f), new Vector3(0.1f, 0.52f, 0.62f), wood, PrimitiveType.Cube);
            SolidMesh(visual, "CrateRight", new Vector3(0.36f, 0.34f, 0f), new Vector3(0.1f, 0.52f, 0.62f), wood, PrimitiveType.Cube);
        }

        var lidPivot = new GameObject("LidHinge").transform;
        lidPivot.SetParent(crate.transform, false);
        lidPivot.localPosition = new Vector3(0f, 0.6f, 0.36f);
        SolidMesh(lidPivot, "Lid", new Vector3(0f, 0f, -0.36f), new Vector3(0.82f, 0.08f, 0.76f), crateBodyMat, PrimitiveType.Cube);

        var collider = crate.AddComponent<BoxCollider>();
        collider.center = new Vector3(0f, 0.3f, 0f);
        collider.size = new Vector3(0.82f, 0.62f, 0.82f);

        var contents = new GameObject("Contents").transform;
        contents.SetParent(crate.transform, false);
        var interactable = crate.AddComponent<SupplyCrate>();
        var serialized = new SerializedObject(interactable);
        serialized.FindProperty("contentsRoot").objectReferenceValue = contents;
        serialized.FindProperty("lidPivot").objectReferenceValue = lidPivot;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        contents.gameObject.SetActive(false);
        return contents;
    }

    static GameObject SolidMesh(Transform visual, string name, Vector3 localPos, Vector3 localScale,
        Material mat, PrimitiveType type)
    {
        var mesh = GameObject.CreatePrimitive(type);
        mesh.name = name;
        mesh.transform.SetParent(visual, false);
        mesh.transform.localPosition = localPos;
        mesh.transform.localScale = localScale;
        Object.DestroyImmediate(mesh.GetComponent<Collider>());
        var renderer = mesh.GetComponent<Renderer>();
        renderer.sharedMaterial = mat;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        return mesh;
    }

    static void BoxSegment(Transform parent, string name, Vector3 localPos, Vector3 size, Material mat)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var visual = new GameObject("Model_Segment").transform;
        visual.SetParent(go.transform, false);
        SolidMesh(visual, "Mesh", Vector3.zero, size, mat, PrimitiveType.Cube);
        var box = go.AddComponent<BoxCollider>();
        box.size = size;
    }
}
