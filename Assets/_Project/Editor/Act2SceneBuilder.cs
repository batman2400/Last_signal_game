using System;
using System.Collections.Generic;
using StarterAssets;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class Act2SceneBuilder
{
    const float HudBarWidth = 320f;
    const float HudBarHeight = 32f;
    const float HudLeft = 24f;
    const float HudTop = 24f;
    const float HudRowGap = 44f;
    const float HudLabelWidth = 150f;
    const float HudObjectiveTop = 126f;
    const string IslandAct1ScenePath = "Assets/_Project/Scenes/Island_Act1.unity";
    const string VolumePath = "Assets/_Project/Settings/Act2VolumeProfile.asset";
    const string ParticleMatPath = "Assets/_Project/Materials/Act2/Spark.mat";
    const string MatDir = "Assets/_Project/Materials/Act2";
    const string BridgeModelPath = "Assets/_Project/Art/models/bridge/source/Bridge.fbx";
    // Real siege crossbow (source archive is 63 MB / 1.96M tris). A decimated OBJ (~72k tris)
    // is used for the in-game pickup/held view; the full FBX remains in the archive.
    const string CrossbowArchivePath = "Assets/_Project/Art/Act2/RangePost2/wooden-crate-low-poly-pbr/heavy-siege-crossbow-windlass-crank/source/Zyklus18_Zeile8.zip";
    const string CrossbowSourceFbxPath = "Assets/_Project/Art/Act2/RangePost2/wooden-crate-low-poly-pbr/heavy-siege-crossbow-windlass-crank/source/Zyklus18_Zeile8.fbx";
    const string CrossbowModelPath = "Assets/_Project/Art/Act2/RangePost2/wooden-crate-low-poly-pbr/heavy-siege-crossbow-windlass-crank/source/Zyklus18_Zeile8_decimated.obj";
    const string CrossbowFallbackModelPath = "Assets/_Project/Art/Act2/crossbow/tripo_convert_be4448f4-0969-48ef-9619-143eb5e9a67a.fbx";
    const string CrossbowBaseColorPath = "Assets/_Project/Art/Act2/RangePost2/wooden-crate-low-poly-pbr/heavy-siege-crossbow-windlass-crank/textures/Zyklus18_Zeile8_basecolor.jpeg";
    // Real Act 2 props. Each loader keeps its code-built proxy as a fallback so a missing
    // import never leaves a hole in the scene.
    const string TankModelPath = "Assets/_Project/Art/Act2/military-tank/source/Tank.fbx";
    const string TankTexturePath = "Assets/_Project/Art/Act2/military-tank/textures/38cd776b7ad98d0292e1c567af68ae11.jpeg";
    const string BoothModelPath = "Assets/_Project/Art/Act2/RangePost2/securityparking-booth-game-asset/source/Booth.gltf";
    const string BoothTextureRoot = "Assets/_Project/Art/Act2/RangePost2/securityparking-booth-game-asset/textures";
    const string CrateModelPath = "Assets/_Project/Art/Act2/RangePost2/wooden-crate-low-poly-pbr/source/Crate.fbx";
    const string CrateTexturePath = "Assets/_Project/Art/Act2/RangePost2/wooden-crate-low-poly-pbr/textures/Crate_Albedo.png";
    const string LighterModelPath = "Assets/_Project/Art/Act2/RangePost2/lighter/source/Lighter LP.fbx";
    const string LighterTexturePath = "Assets/_Project/Art/Act2/RangePost2/wooden-crate-low-poly-pbr/lighter/textures/Lighter LP Col+Alpha.png";
    const string BoltModelPath = "Assets/_Project/Art/Act2/RangePost2/wooden-crate-low-poly-pbr/crossbow-bolt/source/Crossbow Bolt.fbx";
    const string MedievalCrossbowModelPath = "Assets/_Project/Art/Act2/RangePost2/medieval-crossbow/source/HM_crossbow_finished.obj";
    const string MedievalCrossbowTextureRoot = "Assets/_Project/Art/Act2/RangePost2/medieval-crossbow/textures";
    // Match the Act 1 guard booth height so the two range posts read as the same structure.
    const float RangePost2BoothHeight = 2.6f;
    // Keep island view distance configurable here to balance visibility and rendering cost.
    public const float CameraFarClipMeters = 2500f;
    // Linear fog ends before the camera far clip; the objective beam shader ignores fog.
    public const float FogEndDistanceMeters = 2000f;

    static readonly Vector2 BlockedRoad = new Vector2(720f, 780f);
    // Keep the tank decoration on the blocked road, clear of Range Post 2.
    static readonly Vector2 TankPosition = new Vector2(736f, 780f);
    // 14 m west of the road marker: within the terrain pad blend and farther from the eastern river.
    static readonly Vector2 RangePost2Position = new Vector2(706f, 780f);
    const float ZoneActivate = 500f;
    const float ZoneDeactivate = 550f;

    sealed class Ctx
    {
        public Transform World;
        public Terrain Terrain;
        public Dictionary<string, Material> Mat;
        public TMP_FontAsset Font;
        public SimpleSfxPlayer Sfx;
        public ObjectiveManager Objectives;
        public Act2IslandFlowManager Flow;
        public DamageVignette Vignette;
        public Volume Volume;
        public Light Sun;
        public TMP_Text Prompt;
        public TMP_Text ObjectiveText;
        public TMP_Text InventoryText;
        public TMP_Text CompassText;
        public TMP_Text DeathText;
        public TMP_Text CompleteHint;
        public GameObject Crosshair;
        public GameObject Pause;
        public GameObject Death;
        public GameObject Complete;
        public GameObject Map;
        public GameObject InventoryPanel;
        public Transform InventoryListContainer;
        public RectTransform MapArea;
        public Image HealthFill;
        public Image StaminaFill;
        public GameObject PlayerRoot;
        public FirstPersonController Fpc;
        public SimpleInventory Inventory;
        public WeaponCombatController Combat;
        public Camera PlayerCamera;
        public GameplayHint GameplayHint;
        public GameObject AimReticle;
        public PlayerInjuryStatus Injury;
        public PlayerInteractor Interactor;
        public StarterAssetsInputs Inputs;
        public PlayerVitals Vitals;
        public MapUI MapUi;
        public CompassHUD Compass;
        public Transform Zones;
        public Transform RangePost2;
        public Transform Crate;
        public Transform Bridge;
        public Transform BridgeMarker;
        public bool RealBridge;
        public bool RealSwampBridge;
        public bool RealCrateCrossbow;
        public bool RealHeldCrossbow;
        public bool RealTank;
        public bool RealBooth;
        public bool RealCrate;
        public bool RealLighter;
        public bool RealBolts;
        public Transform TankMark;
        public Transform Post2Mark;
    }

    [MenuItem("LastSignal/Build Act 2 on Island")]
    public static void Build()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("Exit Play Mode before building Act 2 on Island.");
            return;
        }

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(IslandAct1ScenePath) == null)
        {
            Debug.LogError("Island_Act1.unity was not found. Run LastSignal/Build Act 1 on Island first, then build Act 2.");
            return;
        }

        try
        {
            EditorUtility.DisplayProgressBar("Last Signal", "Loading Island_Act1", 0.1f);
            var scene = EditorSceneManager.OpenScene(IslandAct1ScenePath, OpenSceneMode.Single);
            var islandTerrain = UnityEngine.Object.FindAnyObjectByType<Terrain>();
            if (islandTerrain == null)
            {
                Debug.LogError("No Terrain found in " + IslandAct1ScenePath + ".");
                return;
            }

            CleanupOldAct2Objects(scene);
            var islandActs = GameObject.Find("IslandActs");
            if (islandActs == null) islandActs = new GameObject("IslandActs");
            Transform oldAct2 = islandActs.transform.Find("Act2");
            if (oldAct2 != null) UnityEngine.Object.DestroyImmediate(oldAct2.gameObject);

            var ctx = new Ctx
            {
                Font = FindFont(),
                Mat = CreateMaterials(reuseExisting: true),
                Terrain = islandTerrain,
                World = new GameObject("Act2").transform,
            };
            ctx.World.SetParent(islandActs.transform, true);

            foreach (var light in UnityEngine.Object.FindObjectsByType<Light>())
            {
                if (light.type == LightType.Directional) { ctx.Sun = light; break; }
            }

            EditorUtility.DisplayProgressBar("Last Signal", "Setting up Act 2 systems and player", 0.35f);
            CreateSystems(ctx);
            CreatePlayer(ctx);
            ConfigureIslandCameraClip(ctx.PlayerRoot, CameraFarClipMeters);
            CreateUi(ctx);
            ConfigureHudBars(ctx, ctx.ObjectiveText != null ? ctx.ObjectiveText.transform.parent : null);
            CreateWeaponView(ctx);

            EditorUtility.DisplayProgressBar("Last Signal", "Placing Act 2 landmarks", 0.55f);
            CreateLandmarks(ctx);

            Wire(ctx);
            ConfigureIslandFog();

            EditorUtility.DisplayProgressBar("Last Signal", "Saving Island_Act1 scene", 0.9f);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, IslandAct1ScenePath);
            AddBuildScene(IslandAct1ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("Built Act 2 on Island at " + IslandAct1ScenePath);
            Debug.Log($"[Act2Builder] Crossbow visuals: crate={(ctx.RealCrateCrossbow ? "REAL" : "FALLBACK")}, held={(ctx.RealHeldCrossbow ? "REAL" : "FALLBACK")}; bridge={(ctx.RealBridge ? "REAL" : "FALLBACK")} at (900, ford height + 0.1, 880), span=28m; swamp bridge={(ctx.RealSwampBridge ? "REAL" : "FALLBACK")} at (655, swamp + 0.55, 640), span=28m.");
            Debug.Log($"[Act2Builder] Act 2 props: tank={(ctx.RealTank ? "REAL" : "FALLBACK")}, booth={(ctx.RealBooth ? "REAL" : "FALLBACK")}, crate={(ctx.RealCrate ? "REAL" : "FALLBACK")}, lighter={(ctx.RealLighter ? "REAL" : "FALLBACK")}, bolts={(ctx.RealBolts ? "REAL" : "FALLBACK")}.");
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
            throw;
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }

    [MenuItem("LastSignal/Diagnose Range Post 2")]
    public static void DiagnoseRangePost2()
    {
        GameObject post2Go = GameObject.Find("RangePost2");
        GameObject post1Go = GameObject.Find("RangePost1");
        GameObject player = GameObject.Find("FPP_Player");
        Terrain terrain = UnityEngine.Object.FindAnyObjectByType<Terrain>();
        CharacterController controller = player != null ? player.GetComponentInChildren<CharacterController>(true) : null;

        LogPostColliders(post1Go != null ? post1Go.transform : null, "RangePost1");
        LogPostColliders(post2Go != null ? post2Go.transform : null, "RangePost2");
        if (post2Go == null)
        {
            Debug.LogError("[RangePostDiagnostic] RangePost2 is missing from the loaded scene.");
            return;
        }
        if (controller == null)
        {
            Debug.LogError("[RangePostDiagnostic] FPP_Player CharacterController is missing.");
            return;
        }

        Physics.SyncTransforms();
        LogExternalPostOverlaps(post2Go.transform);
        Debug.Log($"[RangePostDiagnostic] CharacterController radius={controller.radius:0.###}, height={controller.height:0.###}, stepOffset={controller.stepOffset:0.###}, slopeLimit={controller.slopeLimit:0.###}, center={controller.center}");
        ProbePostCapsule(post2Go.transform, controller, terrain, "outside", new Vector3(0f, 0f, -3.5f));
        ProbePostCapsule(post2Go.transform, controller, terrain, "door", new Vector3(0f, 0f, -1.8f));
        ProbePostCapsule(post2Go.transform, controller, terrain, "inside", new Vector3(0f, 0f, 0f));
    }

    [MenuItem("LastSignal/Act 2 Audit")]
    public static void AuditAct2()
    {
        Act2IslandFlowManager flow = UnityEngine.Object.FindAnyObjectByType<Act2IslandFlowManager>(FindObjectsInactive.Include);
        MapUI map = UnityEngine.Object.FindAnyObjectByType<MapUI>(FindObjectsInactive.Include);
        PlayerVitals vitals = UnityEngine.Object.FindAnyObjectByType<PlayerVitals>(FindObjectsInactive.Include);
        Transform post = flow != null ? flow.Post2TargetForAudit : GameObject.Find("IslandActs/Act2/_Zones/Zone_RangePost2")?.transform;
        Transform tank = GameObject.Find("IslandActs/Act2/ZoneGroup_RangePost2/Tank")?.transform;
        Transform beamTarget = ObjectiveBeam.CurrentTargetForAudit;
        Transform markerTarget = null;
        bool markerKnown = false, markerHidden = true;
        bool hasPostMarker = map != null && map.TryGetMarkerForAudit("Range Post 2", out markerTarget, out markerKnown, out markerHidden);
        bool blockedRoadPointsAtTank = tank != null && map != null && map.TryGetMarkerForAudit("Blocked Road", out Transform blockedRoadTarget, out _, out _) && blockedRoadTarget == tank;
        bool tankMapMarker = map != null && map.TryGetMarkerForAudit("Wrecked Tank", out _, out _, out _);
        string phase = flow != null ? flow.CurrentPhaseName : "missing";
        bool beamAtPost = ObjectiveBeam.IsVisibleForAudit && beamTarget != null && beamTarget == post;
        bool crateBeam = ObjectiveBeam.IsVisibleForAudit && beamTarget != null && beamTarget.name.IndexOf("Crate", StringComparison.OrdinalIgnoreCase) >= 0;
        bool postMarkerCorrect = hasPostMarker && markerTarget == post;
        string markerState = hasPostMarker ? $"known={markerKnown} hidden={markerHidden}" : "missing";
        float health = vitals != null ? vitals.Health : -1f;
        float stamina = vitals != null ? vitals.Stamina : -1f;
        float healthFill = vitals != null ? vitals.HealthFillAmount : -1f;
        float staminaFill = vitals != null ? vitals.StaminaFillAmount : -1f;
        bool tankObjective = tank != null && (beamTarget == tank || (map != null && map.CurrentObjectiveTargetForAudit == tank));
        bool halfVitals = vitals != null && Mathf.Abs(healthFill - 0.5f) <= 0.02f && Mathf.Abs(staminaFill - 0.5f) <= 0.02f;
        Debug.Log($"[Act2Audit] phase={phase} tankExists={(tank != null)} tankObjective={tankObjective} tankMapMarker={tankMapMarker} blockedRoadUsesTank={blockedRoadPointsAtTank} postExists={(post != null)} postPosition={(post != null ? post.position.ToString() : "missing")} postMapMarker={postMarkerCorrect} postMarkerState=({markerState}) beamAtPost={beamAtPost} crateBeam={crateBeam} mapObjectiveAtCrate={(map != null && map.CurrentObjectiveTargetForAudit != null && map.CurrentObjectiveTargetForAudit.name.IndexOf("Crate", StringComparison.OrdinalIgnoreCase) >= 0)} health={health:0.##}/100 healthFill={healthFill:0.##} stamina={stamina:0.##}/100 staminaFill={staminaFill:0.##} halfVitals={halfVitals}");
    }

    static void LogExternalPostOverlaps(Transform post)
    {
        Collider[] postColliders = post.GetComponentsInChildren<Collider>(true);
        Collider[] overlaps = new Collider[128];
        for (int i = 0; i < postColliders.Length; i++)
        {
            Collider source = postColliders[i];
            if (source == null || !source.enabled) continue;
            int count = Physics.OverlapBoxNonAlloc(source.bounds.center, source.bounds.extents, overlaps,
                Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            for (int j = 0; j < count; j++)
            {
                Collider other = overlaps[j];
                if (other == null || other.transform.IsChildOf(post)) continue;
                Debug.Log($"[RangePostDiagnostic] external overlap source={source.name} other={other.name} type={other.GetType().Name}");
            }
        }
    }

    static void LogPostColliders(Transform post, string label)
    {
        if (post == null)
        {
            Debug.Log($"[RangePostDiagnostic] {label}: not present in loaded scene.");
            return;
        }

        Debug.Log($"[RangePostDiagnostic] {label} position={post.position}, rotation={post.eulerAngles}, scale={post.lossyScale}");
        if (label == "RangePost2")
        {
            Transform boothModel = post.Find("Model_Booth/BoothModel");
            if (boothModel != null)
            {
                Bounds boothBounds = RenderBounds(boothModel.gameObject);
                Debug.Log($"[RangePostDiagnostic] RangePost2 realBooth=true size={boothBounds.size} baseY={boothBounds.min.y:0.###}");
            }
            else
            {
                Transform floorTransform = post.Find("Model_Booth/Floor");
                Transform roofTransform = post.Find("Model_Booth/Roof");
                BoxCollider floor = floorTransform != null ? floorTransform.GetComponent<BoxCollider>() : null;
                BoxCollider roof = roofTransform != null ? roofTransform.GetComponent<BoxCollider>() : null;
                float floorTop = floor != null ? floor.transform.position.y + floor.center.y + floor.size.y * 0.5f : float.NaN;
                float roofBottom = roof != null ? roof.transform.position.y + roof.center.y - roof.size.y * 0.5f : float.NaN;
                bool openFront = post.Find("Model_Booth/WallFrontLeft") == null && post.Find("Model_Booth/WallFrontRight") == null;
                Debug.Log($"[RangePostDiagnostic] RangePost2 realBooth=false floorTopY={floorTop:0.###} roofUndersideY={roofBottom:0.###} clearance={(roofBottom - floorTop):0.###} openingWidth={(openFront ? 5.5f : RangePostShelterBuilder.DoorWidth):0.###} openFront={openFront}");
            }
        }
        Collider[] colliders = post.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders.Length; i++)
        {
            Collider col = colliders[i];
            if (col == null) continue;
            if (col is BoxCollider box)
                Debug.Log($"[RangePostDiagnostic] {label} collider={col.name} type=BoxCollider localCenter={post.InverseTransformPoint(box.transform.TransformPoint(box.center))} localSize={box.size} trigger={col.isTrigger} enabled={col.enabled}");
            else
                Debug.Log($"[RangePostDiagnostic] {label} collider={col.name} type={col.GetType().Name} localCenter={post.InverseTransformPoint(col.bounds.center)} localBoundsSize={col.bounds.size} trigger={col.isTrigger} enabled={col.enabled}");
        }
    }

    static void ProbePostCapsule(Transform post, CharacterController controller, Terrain terrain, string label, Vector3 localPoint)
    {
        Vector3 world = post.TransformPoint(localPoint);
        float terrainY = terrain != null ? terrain.SampleHeight(world) + terrain.transform.position.y : float.NaN;
        float floorTop = post.position.y + 0.2f;
        float feetY = label == "outside" ? terrainY : floorTop;
        Vector3 rootPosition = new Vector3(world.x, feetY, world.z);
        Vector3 center = rootPosition + post.TransformVector(controller.center);
        float segment = Mathf.Max(0f, controller.height * 0.5f - controller.radius);
        Vector3 lower = center - post.up * segment;
        Vector3 upper = center + post.up * segment;
        Collider[] overlaps = new Collider[128];
        int count = Physics.OverlapCapsuleNonAlloc(lower, upper, controller.radius, overlaps, ~0, QueryTriggerInteraction.Ignore);
        bool blocked = Physics.CheckCapsule(lower, upper, controller.radius, ~0, QueryTriggerInteraction.Ignore);
        Debug.Log($"[RangePostDiagnostic] probe={label} world={world} terrainY={terrainY:0.###} floorTopY={floorTop:0.###} blocked={blocked}");
        for (int i = 0; i < count; i++)
            if (overlaps[i] != null)
                Debug.Log($"[RangePostDiagnostic] probe={label} overlap={overlaps[i].name} type={overlaps[i].GetType().Name}");
    }

    static void CleanupOldAct2Objects(Scene scene)
    {
        // Only remove legacy Act 2 leftovers that sit at the scene root.
        // Act 1 content lives under IslandActs/Act1 and must survive an Act 2 rebuild.
        var roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            var root = roots[i];
            if (root == null) continue;
            string name = root.name.ToLowerInvariant();
            if (name == "act2" || name == "_zones" || name == "act2systems" || name == "zoneactivator" ||
                name == "guidepath" || name == "tank" || name == "rangepost2" || name == "supplycrate" ||
                name.Contains("pathtag"))
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }
    }

    static void CreateSystems(Ctx ctx)
    {
        var systems = new GameObject("Act2Systems");
        systems.transform.SetParent(ctx.World, true);

        // Reuse Act 1's shared systems when this scene already has them.
        ctx.Sfx = UnityEngine.Object.FindAnyObjectByType<SimpleSfxPlayer>();
        if (ctx.Sfx == null) ctx.Sfx = systems.AddComponent<SimpleSfxPlayer>();

        ctx.Objectives = UnityEngine.Object.FindAnyObjectByType<ObjectiveManager>();
        if (ctx.Objectives == null) ctx.Objectives = systems.AddComponent<ObjectiveManager>();

        ctx.Flow = systems.AddComponent<Act2IslandFlowManager>();

        ctx.Vignette = UnityEngine.Object.FindAnyObjectByType<DamageVignette>();
        if (ctx.Vignette == null) ctx.Vignette = systems.AddComponent<DamageVignette>();
    }

    static void ConfigureIslandFog()
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 0f;
        RenderSettings.fogEndDistance = FogEndDistanceMeters;
    }

    static void ConfigureIslandCameraClip(GameObject playerRoot, float farClip)
    {
        if (playerRoot == null)
        {
            Debug.LogError("Act2SceneBuilder: PlayerRoot is null; cannot configure camera far clip.");
            return;
        }
        foreach (var cam in playerRoot.GetComponentsInChildren<Camera>(true))
            cam.farClipPlane = farClip;
        foreach (var behaviour in playerRoot.GetComponentsInChildren<Behaviour>(true))
        {
            var so = new SerializedObject(behaviour);
            var farProp = so.FindProperty("Lens.FarClipPlane");
            if (farProp != null) { farProp.floatValue = farClip; so.ApplyModifiedPropertiesWithoutUndo(); }
        }
    }

    static void CreatePlayer(Ctx ctx)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/FPP_Player.prefab");
        if (prefab == null) throw new System.IO.FileNotFoundException("Missing Assets/_Project/Prefabs/FPP_Player.prefab");

        var existing = GameObject.Find("FPP_Player");
        if (existing != null)
        {
            // Act 1 already created the shared player; keep its spawn so Act 1 stays playable.
            ctx.PlayerRoot = existing;
        }
        else
        {
            ctx.PlayerRoot = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            ctx.PlayerRoot.name = "FPP_Player";
            ctx.PlayerRoot.transform.position = At(ctx, BlockedRoad.x + 1.6f, BlockedRoad.y + 0.2f, 6f);
            ctx.PlayerRoot.transform.rotation = Quaternion.identity;
        }

        ctx.Fpc = ctx.PlayerRoot.GetComponentInChildren<FirstPersonController>(true);
        ctx.Inventory = ctx.PlayerRoot.GetComponentInChildren<SimpleInventory>(true);
        ctx.Injury = ctx.PlayerRoot.GetComponentInChildren<PlayerInjuryStatus>(true);
        ctx.Interactor = ctx.PlayerRoot.GetComponentInChildren<PlayerInteractor>(true);
        ctx.Inputs = ctx.PlayerRoot.GetComponentInChildren<StarterAssetsInputs>(true);
        ctx.Combat = ctx.PlayerRoot.GetComponent<WeaponCombatController>();
        if (ctx.Combat == null) ctx.Combat = ctx.PlayerRoot.AddComponent<WeaponCombatController>();
        ctx.PlayerCamera = ctx.PlayerRoot.GetComponentInChildren<Camera>(true);
        if (ctx.Fpc != null)
        {
            ctx.Vitals = ctx.Fpc.GetComponent<PlayerVitals>();
            if (ctx.Vitals == null) ctx.Vitals = ctx.Fpc.gameObject.AddComponent<PlayerVitals>();
            ctx.Fpc.MoveSpeed = 12f;
            ctx.Fpc.SprintSpeed = 18f;
        }
        if (ctx.Inventory != null)
            SetObject(ctx.Inventory, "weaponCombat", ctx.Combat);
        if (ctx.Injury != null)
        {
            var injury = new SerializedObject(ctx.Injury);
            injury.FindProperty("requireBookToCraft").boolValue = true;
            injury.FindProperty("startInjured").boolValue = false;
            injury.FindProperty("publishObjectives").boolValue = false;
            injury.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    static void CreateUi(Ctx ctx)
    {
        var existingCanvas = GameObject.Find("Canvas");
        if (existingCanvas != null)
        {
            AdoptUi(ctx, existingCanvas.transform);
            return;
        }

        var canvasGo = new GameObject("Canvas");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();
        Act1SceneBuilder.EnsureEditorEventSystem();

        ctx.Crosshair = ImageGo("Crosshair", canvasGo.transform, new Color(1f, 1f, 1f, 0.9f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(6f, 6f));
        EnsureAimReticle(ctx, canvasGo.transform);
        ctx.Prompt = Label(ctx, "PromptText", canvasGo.transform, string.Empty, new Vector2(0.5f, 0.5f), new Vector2(0f, -70f), new Vector2(900f, 40f), 26f, Color.white, TextAlignmentOptions.Center);
        GameplayHint.CreateForCanvas(canvasGo.transform, ctx.Font);
        ctx.CompassText = Label(ctx, "CompassText", canvasGo.transform, "N  0°", new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(280f, 40f), 30f, new Color(0.95f, 0.9f, 0.7f), TextAlignmentOptions.Center);
        ctx.CompassText.gameObject.SetActive(false);

        var healthBg = ImageGo("HealthBar", canvasGo.transform, new Color(0.015f, 0.015f, 0.015f, 1f), new Vector2(0f, 1f), new Vector2(HudLeft, -HudTop), new Vector2(HudBarWidth, HudBarHeight));
        ctx.HealthFill = ChildFill(healthBg, new Color(0.92f, 0.06f, 0.04f, 1f));
        var staminaBg = ImageGo("StaminaBar", canvasGo.transform, new Color(0.015f, 0.015f, 0.015f, 1f), new Vector2(0f, 1f), new Vector2(HudLeft, -(HudTop + HudRowGap)), new Vector2(HudBarWidth, HudBarHeight));
        ctx.StaminaFill = ChildFill(staminaBg, new Color(1f, 0.78f, 0.04f, 1f));
        Label(ctx, "HealthLabel", canvasGo.transform, "HEALTH", new Vector2(0f, 1f), new Vector2(HudLeft + HudBarWidth + 12f, -HudTop), new Vector2(150f, HudBarHeight), 20f, Color.white, TextAlignmentOptions.MidlineLeft);
        Label(ctx, "StaminaLabel", canvasGo.transform, "STAMINA", new Vector2(0f, 1f), new Vector2(HudLeft + HudBarWidth + 12f, -(HudTop + HudRowGap)), new Vector2(150f, HudBarHeight), 20f, Color.white, TextAlignmentOptions.MidlineLeft);

        ctx.ObjectiveText = Label(ctx, "ObjectiveText", canvasGo.transform, "Objective: Find Range Post 2", new Vector2(0f, 1f), new Vector2(24f, -126f), new Vector2(760f, 120f), 22f, Color.white, TextAlignmentOptions.TopLeft);
        ctx.InventoryText = Label(ctx, "InventoryText", canvasGo.transform, "Inventory:\n(Empty)", new Vector2(0f, 0f), new Vector2(24f, 24f), new Vector2(420f, 220f), 20f, Color.white, TextAlignmentOptions.BottomLeft);

        var overlay = ImageGo("DamageVignette", canvasGo.transform, new Color(0.65f, 0.02f, 0.02f, 0f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920f, 1080f));
        Stretch(overlay.GetComponent<RectTransform>());
        ctx.Vignette = UnityEngine.Object.FindAnyObjectByType<DamageVignette>();
        SetObject(ctx.Vignette, "overlay", overlay.GetComponent<Image>());
        SetObject(ctx.Vignette, "volume", ctx.Volume);

        ctx.Death = Panel(ctx, "YouDiedPanel", canvasGo.transform, new Color(0.15f, 0f, 0f, 0.78f));
        ctx.DeathText = Label(ctx, "YouDiedText", ctx.Death.transform, "You Died", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800f, 120f), 64f, Color.white, TextAlignmentOptions.Center);
        ctx.Death.SetActive(false);

        ctx.Complete = Panel(ctx, "ActCompletePanel", canvasGo.transform, new Color(0.02f, 0.04f, 0.03f, 0.82f));
        Label(ctx, "CompleteTitle", ctx.Complete.transform, "ACT 2 COMPLETE", new Vector2(0.5f, 0.5f), new Vector2(0f, 48f), new Vector2(1600f, 90f), 40f, new Color(1f, 0.88f, 0.62f), TextAlignmentOptions.Center);
        ctx.CompleteHint = Label(ctx, "CompleteHint", ctx.Complete.transform, "R  Replay Act 2\nN  Act 3", new Vector2(0.5f, 0.5f), new Vector2(0f, -50f), new Vector2(700f, 110f), 28f, Color.white, TextAlignmentOptions.Center);
        ctx.Complete.SetActive(false);

        ctx.Compass = canvasGo.AddComponent<CompassHUD>();
        ctx.MapUi = canvasGo.AddComponent<MapUI>();

        Act1SceneBuilder.EnsureEditorEventSystem();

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

        ctx.Map = Panel(ctx, "MapPanel", canvasGo.transform, new Color(0.04f, 0.05f, 0.07f, 0.92f));
        Label(ctx, "MapTitle", ctx.Map.transform, "ISLAND FIELD MAP", new Vector2(0.5f, 1f), new Vector2(0f, -36f), new Vector2(800f, 40f), 32f, new Color(0.85f, 0.9f, 0.95f), TextAlignmentOptions.Center);
        var area = ImageGo("MapArea", ctx.Map.transform, new Color(0.1f, 0.12f, 0.14f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(MapUI.LargeMapSizePixels, MapUI.LargeMapSizePixels));
        ctx.MapArea = area.GetComponent<RectTransform>();
        ctx.Map.SetActive(false);
    }

    static void AdoptUi(Ctx ctx, Transform canvas)
    {
        GameplayHint.CreateForCanvas(canvas, ctx.Font);
        // Reuse the Canvas Act 1 built so the combined island scene keeps one HUD.
        ctx.Prompt = FindUi<TMP_Text>(canvas, "PromptText");
        ctx.CompassText = FindUi<TMP_Text>(canvas, "CompassText");
        ctx.ObjectiveText = FindUi<TMP_Text>(canvas, "ObjectiveText");
        ctx.InventoryText = FindUi<TMP_Text>(canvas, "InventoryText");
        ctx.Crosshair = FindUiObject(canvas, "Crosshair");
        ctx.HealthFill = FindUi<Image>(canvas, "HealthBar/Fill");
        ctx.StaminaFill = FindUi<Image>(canvas, "StaminaBar/Fill");

        ctx.Death = FindUiObject(canvas, "YouDiedPanel");
        ctx.DeathText = FindUi<TMP_Text>(canvas, "YouDiedPanel/YouDiedText");
        ctx.Complete = FindUiObject(canvas, "ActCompletePanel");
        ctx.CompleteHint = FindUi<TMP_Text>(canvas, "ActCompletePanel/CompleteHint");
        ctx.Pause = FindUiObject(canvas, "PausePanel");
        ctx.Map = FindUiObject(canvas, "MapPanel");
        ctx.MapArea = FindUi<RectTransform>(canvas, "MapPanel/MapArea");
        if (ctx.Prompt == null || ctx.ObjectiveText == null || ctx.Map == null || ctx.MapArea == null)
            Debug.LogError("Act2SceneBuilder: Adopted Canvas is missing required Act 1 UI elements (PromptText/ObjectiveText/MapPanel/MapArea).");
        ctx.InventoryPanel = FindUiObject(canvas, "InventoryPanel");
        ctx.InventoryListContainer = canvas.Find("InventoryPanel/ItemList");
        EnsureAimReticle(ctx, canvas);

        if (canvas.GetComponent<GraphicRaycaster>() == null)
            canvas.gameObject.AddComponent<GraphicRaycaster>();
        ctx.Compass = canvas.GetComponent<CompassHUD>();
        if (ctx.Compass == null) ctx.Compass = canvas.gameObject.AddComponent<CompassHUD>();
        ctx.MapUi = canvas.GetComponent<MapUI>();
        if (ctx.MapUi == null) ctx.MapUi = canvas.gameObject.AddComponent<MapUI>();
        if (ctx.Vignette == null) ctx.Vignette = UnityEngine.Object.FindAnyObjectByType<DamageVignette>();

        Act1SceneBuilder.EnsureEditorEventSystem();
    }

    static void ConfigureHudBars(Ctx ctx, Transform canvas)
    {
        ConfigureHudBar(ctx.HealthFill, "HEALTH", canvas, new Vector2(HudLeft, -HudTop), new Color(0.92f, 0.06f, 0.04f, 1f));
        ConfigureHudBar(ctx.StaminaFill, "STAMINA", canvas, new Vector2(HudLeft, -(HudTop + HudRowGap)), new Color(1f, 0.78f, 0.04f, 1f));
        if (ctx.ObjectiveText != null)
            ctx.ObjectiveText.rectTransform.anchoredPosition = new Vector2(HudLeft, -HudObjectiveTop);
        if (ctx.MapArea != null)
            ctx.MapArea.sizeDelta = new Vector2(MapUI.LargeMapSizePixels, MapUI.LargeMapSizePixels);
    }

    static void ConfigureHudBar(Image fill, string labelText, Transform canvas, Vector2 position, Color fillColor)
    {
        if (fill == null || canvas == null) return;
        RectTransform backgroundRect = fill.transform.parent.GetComponent<RectTransform>();
        if (backgroundRect != null)
        {
            backgroundRect.anchorMin = backgroundRect.anchorMax = backgroundRect.pivot = new Vector2(0f, 1f);
            backgroundRect.anchoredPosition = position;
            backgroundRect.sizeDelta = new Vector2(HudBarWidth, HudBarHeight);
        }
        Image background = backgroundRect != null ? backgroundRect.GetComponent<Image>() : null;
        if (background != null) background.color = new Color(0.015f, 0.015f, 0.015f, 1f);
        fill.color = fillColor;
        RectTransform fillRect = fill.rectTransform;
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(2f, 2f);
        fillRect.offsetMax = new Vector2(-2f, -2f);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;

        TMP_Text label = FindUi<TMP_Text>(canvas, labelText == "HEALTH" ? "HealthLabel" : "StaminaLabel");
        if (label == null)
            label = Label(new Ctx { Font = FindFont() }, labelText == "HEALTH" ? "HealthLabel" : "StaminaLabel", canvas,
                labelText, new Vector2(0f, 1f), Vector2.zero, Vector2.zero, 20f, Color.white, TextAlignmentOptions.MidlineLeft);
        label.text = labelText;
        label.fontSize = 20f;
        label.color = Color.white;
        label.fontStyle = FontStyles.Bold;
        RectTransform labelRect = label.rectTransform;
        labelRect.anchorMin = labelRect.anchorMax = labelRect.pivot = new Vector2(0f, 1f);
        labelRect.anchoredPosition = new Vector2(HudLeft + HudBarWidth + 12f, position.y);
        labelRect.sizeDelta = new Vector2(HudLabelWidth, HudBarHeight);
    }

    static void EnsureAimReticle(Ctx ctx, Transform canvas)
    {
        Transform existing = canvas.Find("CrossbowAimReticle");
        if (existing != null)
        {
            ctx.AimReticle = existing.gameObject;
            ctx.AimReticle.SetActive(false);
            return;
        }

        var reticle = new GameObject("CrossbowAimReticle", typeof(RectTransform));
        reticle.transform.SetParent(canvas, false);
        var rect = reticle.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(24f, 24f);
        ctx.AimReticle = reticle;
        ImageGo("Top", reticle.transform, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(2f, 6f));
        ImageGo("Bottom", reticle.transform, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0f, -8f), new Vector2(2f, 6f));
        ImageGo("Left", reticle.transform, Color.white, new Vector2(0.5f, 0.5f), new Vector2(-8f, 0f), new Vector2(6f, 2f));
        ImageGo("Right", reticle.transform, Color.white, new Vector2(0.5f, 0.5f), new Vector2(8f, 0f), new Vector2(6f, 2f));
        reticle.SetActive(false);
    }

    static void CreateWeaponView(Ctx ctx)
    {
        if (ctx.PlayerCamera == null || ctx.Combat == null)
            return;

        Transform previous = ctx.PlayerCamera.transform.Find("WeaponViewmodels");
        if (previous != null) UnityEngine.Object.DestroyImmediate(previous.gameObject);
        var root = Child(ctx.PlayerCamera.transform, "WeaponViewmodels");
        var crossbow = Child(root, "CrossbowView").gameObject;
        GameObject crossbowAsset = LoadCrossbowModel();
        int crossbowTriangles = CountModelTriangles(crossbowAsset);
        const int maxHeldCrossbowTriangles = 150000;
        if (crossbowAsset != null && crossbowTriangles <= maxHeldCrossbowTriangles)
        {
            GameObject heldModel = (GameObject)PrefabUtility.InstantiatePrefab(crossbowAsset);
            heldModel.name = "CrossbowHeld_REAL";
            heldModel.transform.SetParent(crossbow.transform, false);
            FitCrossbowVisual(heldModel.transform, 0.62f, Quaternion.identity);
            ApplyCrossbowMaterial(heldModel);
            DisableVisualCollidersAndShadows(heldModel);
            ctx.RealHeldCrossbow = true;
            Debug.Log("[Act2Builder] Held crossbow: REAL " + AssetDatabase.GetAssetPath(crossbowAsset) + " triangles=" + crossbowTriangles);
        }
        else
        {
            if (crossbowAsset != null)
                Debug.LogWarning("[Act2Builder] Held crossbow too heavy (" + crossbowTriangles + " tris), using primitive proxy.");
            SolidMesh(crossbow.transform, "Stock", new Vector3(0.28f, -0.22f, 0.56f), new Vector3(0.08f, 0.09f, 0.54f), ctx.Mat["Bark"], PrimitiveType.Cube);
            SolidMesh(crossbow.transform, "Limbs", new Vector3(0.28f, -0.18f, 0.78f), new Vector3(0.56f, 0.04f, 0.06f), ctx.Mat["MetalDark"], PrimitiveType.Cube);
            SolidMesh(crossbow.transform, "Trigger", new Vector3(0.28f, -0.29f, 0.52f), new Vector3(0.09f, 0.1f, 0.1f), ctx.Mat["Bark"], PrimitiveType.Cube);
            ctx.RealHeldCrossbow = false;
        }
        DisableVisualCollidersAndShadows(crossbow);
        crossbow.SetActive(false);

        var so = new SerializedObject(ctx.Combat);
        so.FindProperty("inventory").objectReferenceValue = ctx.Inventory;
        so.FindProperty("vitals").objectReferenceValue = ctx.Vitals;
        so.FindProperty("sfx").objectReferenceValue = ctx.Sfx;
        so.FindProperty("playerCamera").objectReferenceValue = ctx.PlayerCamera;
        so.FindProperty("crossbowView").objectReferenceValue = crossbow;
        so.FindProperty("aimReticle").objectReferenceValue = ctx.AimReticle;
        so.FindProperty("gameplayHint").objectReferenceValue = UnityEngine.Object.FindAnyObjectByType<GameplayHint>(FindObjectsInactive.Include);
        so.FindProperty("projectileMat").objectReferenceValue = ctx.Mat["MetalDark"];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static T FindUi<T>(Transform root, string path) where T : Component
    {
        var t = root.Find(path);
        return t != null ? t.GetComponent<T>() : null;
    }

    static GameObject FindUiObject(Transform root, string path)
    {
        var t = root.Find(path);
        return t != null ? t.gameObject : null;
    }

    static void CreateLandmarks(Ctx ctx)
    {
        ctx.Zones = new GameObject("_Zones").transform;
        ctx.Zones.SetParent(ctx.World, true);

        ctx.Post2Mark = Zone(ctx, "Zone_RangePost2", RangePost2Position);

        var zoneAct2 = new GameObject("ZoneGroup_RangePost2");
        zoneAct2.transform.SetParent(ctx.World, true);

        CreateTank(ctx, TankPosition, zoneAct2.transform);
        ctx.RangePost2 = CreateRangePost2(ctx, RangePost2Position, zoneAct2.transform);
        CreatePathMarkers(ctx, BlockedRoad, RangePost2Position);
        ctx.Crate = CreateCrate(ctx, ctx.RangePost2);
        // The ford bridge is the story landmark; the swamp bridge is a second crossing behind
        // Range Post 1 that the main trail passes over on the way to the blocked road.
        ctx.Bridge = CreateBridge(ctx, "Bridge", 900f, 880f, 26f, 28f, 5.5f, 0.2f, float.NegativeInfinity, true);
        CreateBridge(ctx, "SwampBridge", 655f, 640f, 25f, 28f, 5.5f, 0.2f, SwampDeckMinimumY(), false);

        CreateZoneActivator(ctx, ctx.RangePost2);
    }

    static float SwampDeckMinimumY()
    {
        // SwampWater is a 340 m plane at y=19.4; keep the deck clear of the surface even when
        // both sampled banks are under water.
        GameObject swampWater = GameObject.Find("SwampWater");
        return swampWater != null ? swampWater.transform.position.y + 0.55f : float.NegativeInfinity;
    }

    static Transform CreateBridge(Ctx ctx, string name, float x, float z, float crossingYaw,
        float span, float deckWidth, float deckThickness, float minimumDeckY, bool registerOnMap)
    {
        Vector3 along = new Vector3(Mathf.Sin(crossingYaw * Mathf.Deg2Rad), 0f, Mathf.Cos(crossingYaw * Mathf.Deg2Rad));
        float bankA = Ground(ctx, x - along.x * span * 0.5f, z - along.z * span * 0.5f);
        float bankB = Ground(ctx, x + along.x * span * 0.5f, z + along.z * span * 0.5f);
        float deckY = Mathf.Max(Mathf.Max(bankA, bankB) + 0.1f, minimumDeckY);

        GameObject rootObject = new GameObject(name);
        Transform root = rootObject.transform;
        root.SetParent(ctx.World, true);
        root.position = new Vector3(x, 0f, z);
        root.rotation = Quaternion.identity;
        rootObject.isStatic = true;
        Transform visual = Child(root, "BridgeVisual");
        visual.localRotation = Quaternion.identity;

        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(BridgeModelPath);
        bool real = source != null;
        if (real)
        {
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(source);
            model.name = "Bridge_FBX_REAL";
            model.transform.SetParent(visual, false);
            foreach (Transform part in model.GetComponentsInChildren<Transform>(true))
            {
                string partName = part.name.ToLowerInvariant();
                if (part != model.transform && (partName.Contains("bucket") || partName.Contains("water") || partName.Contains("earth")))
                    part.gameObject.SetActive(false);
            }

            foreach (MeshCollider meshCollider in model.GetComponentsInChildren<MeshCollider>(true))
                UnityEngine.Object.DestroyImmediate(meshCollider);

            Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
            Bounds sourceBounds = BridgeRendererBounds(visual, renderers);
            Quaternion flatten = sourceBounds.size.y >= sourceBounds.size.x && sourceBounds.size.y >= sourceBounds.size.z
                ? Quaternion.Euler(90f, 0f, 0f)
                : sourceBounds.size.x >= sourceBounds.size.z ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;
            model.transform.localRotation = flatten;
            Vector3 scale;
            if (sourceBounds.size.y >= sourceBounds.size.x && sourceBounds.size.y >= sourceBounds.size.z)
                scale = new Vector3(deckWidth / Mathf.Max(0.01f, sourceBounds.size.x), span / Mathf.Max(0.01f, sourceBounds.size.y), deckThickness / Mathf.Max(0.01f, sourceBounds.size.z));
            else if (sourceBounds.size.x >= sourceBounds.size.z)
                scale = new Vector3(span / Mathf.Max(0.01f, sourceBounds.size.x), deckThickness / Mathf.Max(0.01f, sourceBounds.size.y), deckWidth / Mathf.Max(0.01f, sourceBounds.size.z));
            else
                scale = new Vector3(deckWidth / Mathf.Max(0.01f, sourceBounds.size.x), deckThickness / Mathf.Max(0.01f, sourceBounds.size.y), span / Mathf.Max(0.01f, sourceBounds.size.z));
            model.transform.localScale = scale;
            model.transform.localPosition = new Vector3(-sourceBounds.center.x * scale.x,
                -sourceBounds.center.y * scale.y, -sourceBounds.center.z * scale.z);
            Bounds fittedBounds = BridgeRendererBounds(visual, renderers);
            model.transform.localPosition += Vector3.up * (deckY - fittedBounds.min.y);
            foreach (Renderer renderer in renderers)
            {
                if (renderer == null || !renderer.gameObject.activeInHierarchy) continue;
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;
            }
        }
        else
        {
            GameObject fallback = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fallback.name = "BridgeFallbackDeck";
            fallback.transform.SetParent(visual, false);
            fallback.transform.localPosition = new Vector3(0f, deckY - deckThickness * 0.5f, 0f);
            fallback.transform.localScale = new Vector3(deckWidth, deckThickness, span);
            fallback.GetComponent<Renderer>().sharedMaterial = ctx.Mat["Bark"];
            UnityEngine.Object.DestroyImmediate(fallback.GetComponent<Collider>());
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
                rail.name = side < 0 ? "BridgeFallbackRailL" : "BridgeFallbackRailR";
                rail.transform.SetParent(visual, false);
                rail.transform.localPosition = new Vector3(side * (deckWidth * 0.5f - 0.15f), deckY + 0.45f, 0f);
                rail.transform.localScale = new Vector3(0.18f, 0.9f, span);
                rail.GetComponent<Renderer>().sharedMaterial = ctx.Mat["Bark"];
                UnityEngine.Object.DestroyImmediate(rail.GetComponent<Collider>());
            }
        }

        root.rotation = Quaternion.Euler(0f, crossingYaw, 0f);

        GameObject deckObject = new GameObject("BridgeDeckBoxCollider");
        deckObject.transform.SetParent(root, false);
        deckObject.transform.localPosition = new Vector3(0f, deckY - deckThickness * 0.5f, 0f);
        BoxCollider deckCollider = deckObject.AddComponent<BoxCollider>();
        deckCollider.size = new Vector3(deckWidth, deckThickness, span);
        deckObject.isStatic = true;
        Transform marker = Child(root, "BridgeMarker");
        marker.localPosition = new Vector3(0f, deckY, 0f);
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true)) child.gameObject.isStatic = true;
        IslandBridgeRuntime runtime = rootObject.AddComponent<IslandBridgeRuntime>();
        runtime.Configure(real, deckObject.transform, registerOnMap ? ctx.MapUi : null);
        if (registerOnMap)
        {
            ctx.BridgeMarker = marker;
            ctx.RealBridge = real;
        }
        else
        {
            ctx.RealSwampBridge = real;
        }
        return root;
    }

    [MenuItem("LastSignal/Bridge Audit")]
    static void BridgeAudit()
    {
        Transform bridge = GameObject.Find("IslandActs/Act2/Bridge")?.transform;
        if (bridge == null) { Debug.LogError("[BridgeAudit] IslandActs/Act2/Bridge missing; run LastSignal/Build Act 2 on Island first."); return; }
        IslandBridgeRuntime status = bridge.GetComponent<IslandBridgeRuntime>();
        BoxCollider deck = bridge.Find("BridgeDeckBoxCollider")?.GetComponent<BoxCollider>();
        Terrain terrain = UnityEngine.Object.FindAnyObjectByType<Terrain>();
        const float yaw = 26f, span = 28f;
        Vector3 axis = new Vector3(Mathf.Sin(yaw * Mathf.Deg2Rad), 0f, Mathf.Cos(yaw * Mathf.Deg2Rad));
        float bankA = terrain != null ? terrain.SampleHeight(bridge.position - axis * (span * 0.5f)) + terrain.transform.position.y : float.NaN;
        float bankB = terrain != null ? terrain.SampleHeight(bridge.position + axis * (span * 0.5f)) + terrain.transform.position.y : float.NaN;
        float deckY = deck != null ? deck.bounds.max.y : float.NaN;
        bool[] blocked = new bool[3];
        float[] offsets = { -13.5f, 0f, 13.5f };
        Physics.SyncTransforms();
        for (int i = 0; i < offsets.Length; i++)
        {
            Vector3 point = bridge.position + axis * offsets[i] + Vector3.up * (deckY + 0.4f);
            blocked[i] = Physics.CheckCapsule(point, point + Vector3.up * 1.05f, 0.32f, ~0, QueryTriggerInteraction.Ignore);
        }
        int triangles = 0;
        Transform visual = bridge.Find("BridgeVisual");
        if (visual != null) triangles = CountBridgeTriangles(visual.gameObject);
        Debug.Log($"[BridgeAudit] exists={(bridge != null)} real={(status != null && status.IsRealBridge ? "REAL" : "FALLBACK")} triangles={triangles} position={bridge.position} rendererSize={BridgeRendererBounds(visual, visual != null ? visual.GetComponentsInChildren<Renderer>(true) : null).size} deckTopY={deckY:0.###} bankA={bankA:0.###} bankB={bankB:0.###} deckAboveBankA={deckY - bankA:0.###} deckAboveBankB={deckY - bankB:0.###} capsuleBlockedStart={blocked[0]} capsuleBlockedMiddle={blocked[1]} capsuleBlockedEnd={blocked[2]} boxDeckCollider={(deck != null)}");
    }

    static Bounds BridgeRendererBounds(Transform relativeTo, Renderer[] renderers)
    {
        Bounds bounds = new Bounds(Vector3.zero, Vector3.zero);
        bool initialized = false;
        if (relativeTo == null || renderers == null) return bounds;
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer renderer = renderers[i];
            if (renderer == null || !renderer.gameObject.activeInHierarchy) continue;
            Bounds world = renderer.bounds;
            for (int corner = 0; corner < 8; corner++)
            {
                Vector3 point = new Vector3((corner & 1) == 0 ? world.min.x : world.max.x,
                    (corner & 2) == 0 ? world.min.y : world.max.y,
                    (corner & 4) == 0 ? world.min.z : world.max.z);
                point = relativeTo.InverseTransformPoint(point);
                if (!initialized) { bounds = new Bounds(point, Vector3.zero); initialized = true; }
                else bounds.Encapsulate(point);
            }
        }
        return bounds;
    }

    static int CountBridgeTriangles(GameObject model)
    {
        int count = 0;
        if (model == null) return count;
        foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>(true))
            if (filter.gameObject.activeInHierarchy && filter.sharedMesh != null) count += filter.sharedMesh.triangles.Length / 3;
        foreach (SkinnedMeshRenderer renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            if (renderer.gameObject.activeInHierarchy && renderer.sharedMesh != null) count += renderer.sharedMesh.triangles.Length / 3;
        return count;
    }

    static Transform Zone(Ctx ctx, string name, Vector2 xz)
    {
        var go = new GameObject(name);
        go.transform.SetParent(ctx.Zones, true);
        go.transform.position = At(ctx, xz.x, xz.y, 0f);
        return go.transform;
    }

    static void CreateZoneActivator(Ctx ctx, Transform rangePost)
    {
        var go = new GameObject("ZoneActivator");
        go.transform.SetParent(ctx.World, true);
        var activator = go.AddComponent<ZoneActivator>();
        var so = new SerializedObject(activator);
        so.FindProperty("checkInterval").floatValue = 0.5f;
        var zones = so.FindProperty("zones");
        zones.arraySize = 1;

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

        SetZone(0, "RangePost2", ctx.Post2Mark, rangePost.gameObject, ZoneActivator.ZoneMode.StoryLocked, ZoneActivate, ZoneDeactivate);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static Transform FindSceneMarker(string name)
    {
        GameObject marker = GameObject.Find(name);
        return marker != null ? marker.transform : null;
    }

    static void Wire(Ctx ctx)
    {
        SetObject(ctx.Flow, "objectives", ctx.Objectives);
        SetObject(ctx.Objectives, "objectiveText", ctx.ObjectiveText);
        SetObject(ctx.Flow, "map", ctx.MapUi);
        SetObject(ctx.Flow, "compass", ctx.Compass);
        SetObject(ctx.Flow, "inventory", ctx.Inventory);
        SetObject(ctx.Flow, "vitals", ctx.Vitals);
        SetObject(ctx.Flow, "inputs", ctx.Inputs);
        SetObject(ctx.Flow, "post2Target", ctx.Post2Mark);
        SetObject(ctx.Flow, "pausePanel", ctx.Pause);
        SetObject(ctx.Flow, "deathPanel", ctx.Death);
        SetObject(ctx.Flow, "completePanel", ctx.Complete);
        SetObject(ctx.Flow, "completeHint", ctx.CompleteHint);
        SetObject(ctx.Flow, "deathText", ctx.DeathText);

        var interactor = new SerializedObject(ctx.Interactor);
        interactor.FindProperty("promptText").objectReferenceValue = ctx.Prompt;
        interactor.ApplyModifiedPropertiesWithoutUndo();

        var map = new SerializedObject(ctx.MapUi);
        map.FindProperty("panel").objectReferenceValue = ctx.Map;
        map.FindProperty("mapArea").objectReferenceValue = ctx.MapArea;
        map.FindProperty("islandMap").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Textures/IslandMap.png");
        map.FindProperty("inventory").objectReferenceValue = ctx.Inventory;
        map.FindProperty("player").objectReferenceValue = ctx.Fpc.transform;
        map.FindProperty("sfx").objectReferenceValue = ctx.Sfx;
        map.FindProperty("worldMin").vector2Value = Vector2.zero;
        map.FindProperty("worldMax").vector2Value = new Vector2(2200f, 2200f);
        map.FindProperty("defaultVisibleWidthMeters").floatValue = 600f;
        map.FindProperty("metersPerWorldUnit").floatValue = 1f;
        map.FindProperty("maximumZoom").floatValue = 8f;
        var markers = map.FindProperty("markers");
        string[] labels = { "Crash Site", "Range Post 1", "Blocked Road", "Range Post 2", "Bear Clearing", "Cave Entrance", "University", "Rawlins", "Weapon Storage", "Bridge" };
        Transform[] targets =
        {
            FindSceneMarker("CrashStart"), FindSceneMarker("RangePost1"),
            FindSceneMarker("BlockedRoad"), ctx.Post2Mark,
            FindSceneMarker("BearClearing"), FindSceneMarker("CaveEntrance"),
            FindSceneMarker("UniversityAnchor"), FindSceneMarker("Valley_ArmyCamp"),
            FindSceneMarker("WeaponCenter"), ctx.BridgeMarker
        };
        bool[] hidden = { false, false, false, true, true, true, true, true, true, true };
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
    }

    static Transform CreateTank(Ctx ctx, Vector2 pos, Transform parent)
    {
        var tank = new GameObject("Tank");
        tank.transform.SetParent(parent, true);
        tank.transform.position = At(ctx, pos.x, pos.y, 0.1f);
        tank.transform.rotation = Quaternion.Euler(0f, 45f, 0f);

        var visual = Child(tank.transform, "Model_Tank");
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(TankModelPath);
        bool real = source != null && TryBuildRealTank(ctx, tank.transform, visual, source);
        ctx.RealTank = real;

        if (!real)
        {
            SolidMesh(visual, "Hull", new Vector3(0f, 1.2f, 0f), new Vector3(2.6f, 1.4f, 4.2f), ctx.Mat["Metal"], PrimitiveType.Cube);
            SolidMesh(visual, "Turret", new Vector3(0f, 2.2f, 0f), new Vector3(1.6f, 0.9f, 1.6f), ctx.Mat["MetalDark"], PrimitiveType.Cube);
            SolidMesh(visual, "Barrel", new Vector3(0f, 2.35f, 1.6f), new Vector3(0.25f, 0.25f, 2.6f), ctx.Mat["MetalDark"], PrimitiveType.Cube);
            SolidMesh(visual, "TrackLeft", new Vector3(-1.45f, 0.9f, 0f), new Vector3(0.2f, 1.6f, 4.2f), ctx.Mat["Dark"], PrimitiveType.Cube);
            SolidMesh(visual, "TrackRight", new Vector3(1.45f, 0.9f, 0f), new Vector3(0.2f, 1.6f, 4.2f), ctx.Mat["Dark"], PrimitiveType.Cube);

            var fallbackBox = tank.AddComponent<BoxCollider>();
            fallbackBox.center = new Vector3(0f, 1.2f, 0f);
            fallbackBox.size = new Vector3(3.0f, 2.6f, 4.8f);
            fallbackBox.isTrigger = false;
        }

        LiftAboveTerrain(ctx, tank.transform, 0.1f);
        return tank.transform;
    }

    static bool TryBuildRealTank(Ctx ctx, Transform tank, Transform visual, GameObject source)
    {
        var model = (GameObject)PrefabUtility.InstantiatePrefab(source, visual);
        model.name = "Tank_FBX_REAL";
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one;

        // The source FBX contains a turret take and a tall flag/pole. This is a static wreck,
        // so drop the animation and measure only the lower vehicle mass before fitting.
        foreach (Animator animator in model.GetComponentsInChildren<Animator>(true))
            UnityEngine.Object.DestroyImmediate(animator);
        Act1SceneBuilder.DisableImportedColliders(model);

        Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            Debug.LogWarning("[Act2Builder] Real tank imported with no renderers; using primitive proxy.");
            UnityEngine.Object.DestroyImmediate(model);
            return false;
        }

        Bounds all = RendererWorldBounds(renderers);
        float cutoff = all.min.y + all.size.y * 0.35f;
        var bodyRenderers = new List<Renderer>();
        foreach (Renderer renderer in renderers)
        {
            if (renderer != null && renderer.bounds.center.y <= cutoff)
                bodyRenderers.Add(renderer);
        }
        if (bodyRenderers.Count == 0)
            bodyRenderers.AddRange(renderers);

        Bounds body = RendererWorldBounds(bodyRenderers.ToArray());
        bool lengthAlongX = body.size.x >= body.size.z;
        model.transform.localRotation = lengthAlongX ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;

        Bounds rotated = RendererBoundsInLocalSpace(visual, renderers);
        float sourceLength = Mathf.Max(rotated.size.x, rotated.size.z);
        float scale = sourceLength > 0.01f ? 6.4f / sourceLength : 1f;
        model.transform.localScale = Vector3.one * scale;

        Bounds scaled = RendererBoundsInLocalSpace(visual, renderers);
        model.transform.localPosition = new Vector3(-scaled.center.x, -scaled.min.y, -scaled.center.z);

        Bounds bodyFitted = RendererBoundsInLocalSpace(visual, bodyRenderers.ToArray());
        float hideAbove = bodyFitted.max.y + 1.0f;
        foreach (Renderer renderer in renderers)
        {
            if (renderer == null)
                continue;
            if (visual.InverseTransformPoint(renderer.bounds.center).y > hideAbove)
            {
                renderer.gameObject.SetActive(false);
                continue;
            }
            renderer.sharedMaterial = GetOrCreateAct2Material("TankCamo", TankTexturePath);
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;
        }

        var box = tank.gameObject.AddComponent<BoxCollider>();
        box.center = bodyFitted.center;
        box.size = bodyFitted.size;
        box.isTrigger = false;
        Debug.Log($"[Act2Builder] Real tank placed; source={TankModelPath}, bodySize={bodyFitted.size}, scale={scale:0.####}, hiddenOutliers=true.");
        return true;
    }

    static Bounds RendererBoundsInLocalSpace(Transform relativeTo, Renderer[] renderers)
    {
        Bounds bounds = new Bounds(Vector3.zero, Vector3.zero);
        bool initialized = false;
        if (relativeTo == null || renderers == null)
            return bounds;
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer renderer = renderers[i];
            if (renderer == null || !renderer.gameObject.activeInHierarchy)
                continue;
            Bounds world = renderer.bounds;
            for (int corner = 0; corner < 8; corner++)
            {
                Vector3 point = new Vector3((corner & 1) == 0 ? world.min.x : world.max.x,
                    (corner & 2) == 0 ? world.min.y : world.max.y,
                    (corner & 4) == 0 ? world.min.z : world.max.z);
                point = relativeTo.InverseTransformPoint(point);
                if (!initialized) { bounds = new Bounds(point, Vector3.zero); initialized = true; }
                else bounds.Encapsulate(point);
            }
        }
        return bounds;
    }

    static Material GetOrCreateAct2Material(string name, string diffuseTexturePath)
    {
        string path = MatDir + "/" + name + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(mat, path);
        }

        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(diffuseTexturePath);
        if (texture != null && mat.HasProperty("_BaseMap"))
        {
            mat.SetTexture("_BaseMap", texture);
            mat.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(mat);
        }
        return mat;
    }

    static Transform CreateRangePost2(Ctx ctx, Vector2 pos, Transform parent)
    {
        var post = new GameObject("RangePost2");
        post.transform.SetParent(parent, true);

        // Place the post floor just above the highest ground sample under the booth footprint.
        float ground = HighestGround(ctx, pos.x, pos.y, 3.6f, 3.6f) + 0.08f;
        Vector3 approach = new Vector3(BlockedRoad.x, 0f, BlockedRoad.y);
        post.transform.position = new Vector3(pos.x, ground, pos.y);
        Vector3 towardApproach = approach - post.transform.position;
        towardApproach.y = 0f;
        if (towardApproach.sqrMagnitude > 0.001f)
            post.transform.rotation = Quaternion.LookRotation(-towardApproach.normalized, Vector3.up);

        Transform visual = Child(post.transform, "Model_Booth");
        bool real = TryBuildRealBooth(ctx, post.transform, visual, approach);
        ctx.RealBooth = real;

        if (!real)
        {
            // Clear the placeholder model root before the primitive shelter rebuilds it.
            for (int i = visual.childCount - 1; i >= 0; i--)
                UnityEngine.Object.DestroyImmediate(visual.GetChild(i).gameObject);
            float floorBase = ground - 0.18f;
            RangePostShelterBuilder.BuildShelter(post.transform, new Vector3(pos.x, floorBase, pos.y),
                approach, ctx.Mat, true, openFront: true);
        }

        if (post.transform.Find("Items") == null)
            Child(post.transform, "Items");
        return post.transform;
    }

    static bool TryBuildRealBooth(Ctx ctx, Transform post, Transform booth, Vector3 approach)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BoothModelPath);
        if (prefab == null)
        {
            Debug.LogWarning("[Act2Builder] Real Range Post 2 booth not imported at " + BoothModelPath + "; using primitive shelter.");
            return false;
        }

        for (int i = booth.childCount - 1; i >= 0; i--)
            UnityEngine.Object.DestroyImmediate(booth.GetChild(i).gameObject);

        var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, booth);
        model.name = "BoothModel";
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one;

        Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            Debug.LogWarning("[Act2Builder] Real Range Post 2 booth imported with no renderers; using primitive shelter.");
            UnityEngine.Object.DestroyImmediate(model);
            return false;
        }

        Act1SceneBuilder.DisableImportedColliders(model);

        // The booth door faces local +Z; rotate it to face the post's -Z approach side.
        model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        ApplyBoothMaterials(model, ctx.Mat["Wood"]);

        float height = Mathf.Max(0.01f, RenderBounds(model).size.y);
        model.transform.localScale = Vector3.one * (RangePost2BoothHeight / height);
        Bounds scaled = RenderBounds(model);
        model.transform.position += new Vector3(0f, post.position.y - scaled.min.y + 0.02f, 0f);

        Bounds local = WorldBoundsToLocal(booth, RenderBounds(model));
        var box = post.gameObject.AddComponent<BoxCollider>();
        box.center = local.center;
        box.size = local.size;
        box.isTrigger = false;

        // Loot sits outside the closed booth on the approach side, like Range Post 1.
        Transform table = Child(booth, "Table");
        table.localPosition = new Vector3(-1.35f, 0.75f, -1.15f);
        SolidMesh(table, "TableTop", Vector3.zero, new Vector3(1.6f, 0.1f, 0.85f), ctx.Mat["Wood"], PrimitiveType.Cube);
        TryPlaceMedievalCrossbow(ctx, booth, table);

        Debug.Log($"[Act2Builder] Real Range Post 2 booth placed at {post.position}; collider={local.size}; approach={approach}.");
        return true;
    }

    static void ApplyBoothMaterials(GameObject model, Material fallback)
    {
        Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            string materialName = renderers[i].sharedMaterial != null
                ? renderers[i].sharedMaterial.name.ToLowerInvariant()
                : string.Empty;

            string key;
            if (materialName.Contains("wood"))
                key = "Wood";
            else if (materialName.Contains("glass"))
                continue;
            else if (materialName.Contains("frame") || materialName.Contains("rusty"))
                key = "Metal2";
            else if (materialName.Contains("metal"))
                key = "Metal1";
            else
            {
                renderers[i].sharedMaterial = fallback;
                continue;
            }

            renderers[i].sharedMaterial = GetOrCreateAct2Material("RangePost2Booth" + key,
                BoothTextureRoot + "/" + key + "-Diff.png");
        }
    }

    static void TryPlaceMedievalCrossbow(Ctx ctx, Transform booth, Transform table)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MedievalCrossbowModelPath);
        if (prefab == null)
            return;

        var display = new GameObject("MedievalCrossbowDisplay");
        display.transform.SetParent(booth, false);
        display.transform.localPosition = table.localPosition + new Vector3(0f, 0.09f, 0f);
        display.transform.localRotation = Quaternion.identity;

        var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, display.transform);
        model.name = "MedievalCrossbow_REAL";
        Act1SceneBuilder.DisableImportedColliders(model);
        ApplyMedievalCrossbowMaterials(ctx, model);

        Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
        Bounds bounds = RendererWorldBounds(renderers);
        float max = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
        if (max > 0.001f)
            model.transform.localScale *= 0.82f / max;

        // Rest the display on the tabletop and center it over the table.
        Bounds fitted = RendererWorldBounds(renderers);
        Vector3 tableTopCenter = table.position + new Vector3(0f, 0.06f, 0f);
        display.transform.position += new Vector3(
            tableTopCenter.x - fitted.center.x,
            tableTopCenter.y - fitted.min.y,
            tableTopCenter.z - fitted.center.z);
    }

    static void ApplyMedievalCrossbowMaterials(Ctx ctx, GameObject model)
    {
        string[] keys = { "plate_bow", "twine2", "WoodBase", "Bolts", "Triger", "Hilt", "plate", "twine", "Arrow" };
        foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
        {
            string materialName = renderer.sharedMaterial != null ? renderer.sharedMaterial.name : string.Empty;
            string lower = materialName.ToLowerInvariant();
            string matched = null;
            for (int i = 0; i < keys.Length; i++)
            {
                string candidate = keys[i].ToLowerInvariant();
                if (lower.Contains(candidate))
                {
                    matched = keys[i];
                    break;
                }
            }

            if (matched == null)
            {
                renderer.sharedMaterial = lower.Contains("wood") ? ctx.Mat["Wood"] : ctx.Mat["MetalDark"];
                continue;
            }

            string texturePath = MedievalCrossbowTextureRoot + "/HM_crossbow_remastered2_" + matched + "_BaseColor.png";
            renderer.sharedMaterial = GetOrCreateAct2Material("RangePost2Crossbow_" + matched, texturePath);
        }
    }

    static Bounds WorldBoundsToLocal(Transform root, Bounds world)
    {
        Vector3 center = world.center;
        Vector3 extents = world.extents;
        Vector3[] corners =
        {
            center + new Vector3(extents.x, extents.y, extents.z), center + new Vector3(-extents.x, extents.y, extents.z),
            center + new Vector3(extents.x, -extents.y, extents.z), center + new Vector3(-extents.x, -extents.y, extents.z),
            center + new Vector3(extents.x, extents.y, -extents.z), center + new Vector3(-extents.x, extents.y, -extents.z),
            center + new Vector3(extents.x, -extents.y, -extents.z), center + new Vector3(-extents.x, -extents.y, -extents.z)
        };

        bool initialized = false;
        Bounds local = new Bounds();
        for (int i = 0; i < corners.Length; i++)
        {
            Vector3 point = root.InverseTransformPoint(corners[i]);
            if (!initialized) { local = new Bounds(point, Vector3.zero); initialized = true; }
            else local.Encapsulate(point);
        }
        return local;
    }

    static void CreatePathMarkers(Ctx ctx, Vector2 from, Vector2 to)
    {
        var root = new GameObject("GuidePath");
        root.transform.SetParent(ctx.World, true);
        int count = 10;
        for (int i = 1; i <= count; i++)
        {
            float t = i / (float)(count + 1);
            Vector2 p = Vector2.Lerp(from, to, t);
            Vector2 dir = (to - from).normalized;
            Vector2 side = new Vector2(-dir.y, dir.x) * ((i % 2 == 0) ? 0.6f : -0.6f);
            p += side * 0.2f;
            var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            marker.name = "PathMarker";
            UnityEngine.Object.DestroyImmediate(marker.GetComponent<Collider>());
            marker.transform.SetParent(root.transform, true);
            marker.transform.position = At(ctx, p.x, p.y, 0.03f);
            marker.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg, 0f);
            marker.transform.localScale = new Vector3(0.5f, 0.06f, 0.9f);
            var r = marker.GetComponent<Renderer>();
            r.sharedMaterial = ctx.Mat["Dirt"];
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    static Transform CreateCrate(Ctx ctx, Transform post)
    {
        var items = post.Find("Items");
        if (items == null)
        {
            Debug.LogError("Act2SceneBuilder: RangePost2 is missing 'Items' child; cannot create SupplyCrate.");
            return null;
        }

        // The real booth is closed, so the supply crate sits beside the door on the approach side.
        Transform booth = post.Find("Model_Booth");
        bool realBooth = booth != null && booth.Find("BoothModel") != null;
        // The fallback shelter keeps its floor top 0.2 m above the post origin.
        Vector3 crateLocal = new Vector3(1.35f, realBooth ? 0.02f : 0.2f, -1.15f);
        Vector3 cratePosition = booth != null
            ? booth.TransformPoint(crateLocal)
            : post.TransformPoint(crateLocal);
        Transform contents = RangePostShelterBuilder.CreateSupplyCrate(items, cratePosition, ctx.Mat, true,
            CrateModelPath, CrateTexturePath, "RangePost2SupplyCrate", MatDir);
        if (contents == null)
        {
            Debug.LogError("Act2SceneBuilder: Could not create the Range Post 2 SupplyCrate.");
            return null;
        }
        ctx.RealCrate = contents.parent.Find("CrateModel/CrateMesh") != null;

        // Create under the active Items root first, then pack into Contents exactly like Act 1.
        Vector3 crateWorld = contents.parent.position;
        CreateCrossbowPickup(ctx, items, crateWorld + Vector3.up * 0.5f);
        for (int i = 0; i < 3; i++)
            CreateBoltBundlePickup(ctx, items, crateWorld + Vector3.up * 0.5f);
        CreateLighterPickup(ctx, items, crateWorld + Vector3.up * 0.5f);

        PickupItem[] pickups = items.GetComponentsInChildren<PickupItem>(true);
        int packedIndex = 0;
        for (int i = 0; i < pickups.Length; i++)
        {
            if (pickups[i] == null)
                continue;

            Transform item = pickups[i].transform;
            item.SetParent(contents, true);
            int column = packedIndex % 3;
            int row = packedIndex / 3;
            item.localPosition = new Vector3((column - 1) * 0.16f, 0.14f + row * 0.08f, (row - 0.5f) * 0.12f);
            item.localRotation = Quaternion.identity;
            item.gameObject.SetActive(false);
            packedIndex++;
        }

        if (packedIndex == 0)
            Debug.LogError("Act2SceneBuilder: Range Post 2 SupplyCrate ended up EMPTY CRATE (no PickupItem children).");

        return contents.parent;
    }

    static TMP_FontAsset FindFont()
    {
        if (TMP_Settings.defaultFontAsset != null) return TMP_Settings.defaultFontAsset;
        string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
        if (guids.Length == 0) return null;
        return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guids[0]));
    }

    static Dictionary<string, Material> CreateMaterials(bool reuseExisting = false)
    {
        var map = new Dictionary<string, Material>();
        map["Bark"] = MakeLit("Bark", new Color(0.38f, 0.24f, 0.12f), reuseExisting);
        map["Leaf"] = MakeLit("Leaf", new Color(0.16f, 0.38f, 0.14f), reuseExisting);
        map["Dirt"] = MakeLit("Dirt", new Color(0.34f, 0.26f, 0.16f), reuseExisting);
        map["Wood"] = MakeLit("Wood", new Color(0.45f, 0.3f, 0.14f), reuseExisting);
        map["Rock"] = MakeLit("Rock", new Color(0.35f, 0.35f, 0.33f), reuseExisting);
        map["Metal"] = MakeLit("Metal", new Color(0.45f, 0.48f, 0.5f), reuseExisting);
        map["MetalDark"] = MakeLit("MetalDark", new Color(0.18f, 0.19f, 0.2f), reuseExisting);
        map["Dark"] = MakeLit("Dark", new Color(0.07f, 0.07f, 0.08f), reuseExisting);
        return map;
    }

    static Material MakeLit(string name, Color color, bool reuseExisting = false)
    {
        string path = MatDir + "/" + name + ".mat";
        if (reuseExisting)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
        }
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var mat = new Material(shader) { name = name };
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Smoothness", 0.18f);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    static float Ground(Ctx ctx, float x, float z)
    {
        if (ctx == null || ctx.Terrain == null || ctx.Terrain.terrainData == null)
        {
            Debug.LogError("Act2SceneBuilder: Missing Terrain or TerrainData while sampling ground height.");
            return 0f;
        }
        return ctx.Terrain.SampleHeight(new Vector3(x, 0f, z)) + ctx.Terrain.transform.position.y;
    }

    static float HighestGround(Ctx ctx, float x, float z, float halfX, float halfZ)
    {
        float highest = Ground(ctx, x, z);
        for (int ix = -6; ix <= 6; ix++)
        {
            for (int iz = -6; iz <= 6; iz++)
            {
                float sampleX = x + ix * halfX / 6f;
                float sampleZ = z + iz * halfZ / 6f;
                highest = Mathf.Max(highest, Ground(ctx, sampleX, sampleZ));
            }
        }
        return highest;
    }

    static Vector3 At(Ctx ctx, float x, float z, float lift)
    {
        return new Vector3(x, Ground(ctx, x, z) + lift, z);
    }

    static void LiftAboveTerrain(Ctx ctx, Transform t, float clearance)
    {
        if (t == null)
        {
            Debug.LogError("Act2SceneBuilder: LiftAboveTerrain called with null transform.");
            return;
        }
        var renderers = t.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            Debug.LogError($"Act2SceneBuilder: No Renderers found under '{t.name}' for LiftAboveTerrain.");
            return;
        }
        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
        float minTerrain = float.MaxValue;
        Vector3[] samples =
        {
            new Vector3(b.min.x, 0f, b.min.z), new Vector3(b.min.x, 0f, b.max.z),
            new Vector3(b.max.x, 0f, b.min.z), new Vector3(b.max.x, 0f, b.max.z),
            new Vector3(b.center.x, 0f, b.center.z),
        };
        for (int i = 0; i < samples.Length; i++)
            minTerrain = Mathf.Min(minTerrain, Ground(ctx, samples[i].x, samples[i].z));
        if (minTerrain == float.MaxValue) minTerrain = Ground(ctx, b.center.x, b.center.z);
        float delta = (minTerrain + clearance) - b.min.y;
        if (Mathf.Abs(delta) > 0.001f) t.position += new Vector3(0f, delta, 0f);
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
        UnityEngine.Object.DestroyImmediate(mesh.GetComponent<Collider>());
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

    static void SetObject(UnityEngine.Object target, string field, UnityEngine.Object value)
    {
        if (target == null)
        {
            Debug.LogError($"Act2SceneBuilder: SetObject target is null for field '{field}'.");
            return;
        }
        var so = new SerializedObject(target);
        var prop = so.FindProperty(field);
        if (prop == null)
        {
            Debug.LogError($"Act2SceneBuilder: Serialized field '{field}' not found on {target.GetType().Name}.");
            return;
        }
        prop.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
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
        if (ctx.Font != null) tmp.font = ctx.Font;
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = align;
        tmp.raycastTarget = false;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        return tmp;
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

    static GameObject Panel(Ctx ctx, string name, Transform parent, Color color)
    {
        var go = ImageGo(name, parent, color, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920f, 1080f));
        Stretch(go.GetComponent<RectTransform>());
        return go;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.pivot = new Vector2(0.5f, 0.5f);
    }

    static bool AddBuildScene(string targetScenePath)
    {
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        for (int i = 0; i < scenes.Count; i++)
            if (scenes[i].path == targetScenePath) return false;
        scenes.Add(new EditorBuildSettingsScene(targetScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
        return true;
    }

    static string SanitizeName(string value)
    {
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < value.Length; i++)
            if (char.IsLetterOrDigit(value[i])) sb.Append(value[i]);
        return sb.ToString();
    }

    static GameObject CreateModelPickup(Ctx ctx, Transform parent, string itemName, Vector3 world, string assetPath, float targetSize, Material fallbackMat, PrimitiveType fallbackShape, string displayName = null)
    {
        GameObject prefab = null;
        if (!string.IsNullOrEmpty(assetPath))
            prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if (prefab == null)
            return CreatePickup(ctx, parent, itemName, world, fallbackMat, fallbackShape, new Vector3(targetSize, targetSize, targetSize), displayName);

        var go = new GameObject("Item_" + SanitizeName(itemName));
        go.transform.position = world;
        go.transform.SetParent(parent, true);
        var visual = Child(go.transform, "Model_Mesh");
        var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, visual);
        var renderers = model.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length > 0)
        {
            var bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            float maxDim = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            if (maxDim > 0.001f) model.transform.localScale *= targetSize / maxDim;
        }
        var box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(Mathf.Max(0.35f, targetSize), Mathf.Max(0.35f, targetSize), Mathf.Max(0.35f, targetSize));
        var pickup = go.AddComponent<PickupItem>();
        var so = new SerializedObject(pickup);
        so.FindProperty("itemName").stringValue = itemName;
        so.FindProperty("displayName").stringValue = displayName ?? string.Empty;
        so.FindProperty("amount").intValue = 1;
        so.FindProperty("pickupSfx").objectReferenceValue = ctx.Sfx;
        so.ApplyModifiedPropertiesWithoutUndo();
        return go;
    }

    static GameObject CreateCrossbowPickup(Ctx ctx, Transform parent, Vector3 world)
    {
        // Prefer the decimated real siege-crossbow model (~72k tris). Falls back to the
        // smaller placeholder crossbow, then to a primitive proxy if nothing is imported.
        GameObject modelAsset = LoadCrossbowModel();
        if (modelAsset != null)
        {
            ctx.RealCrateCrossbow = true;
            Debug.Log("[Act2Builder] Crossbow pickup: REAL " + AssetDatabase.GetAssetPath(modelAsset)
                + " triangles=" + CountModelTriangles(modelAsset));
            return CreatePrimitiveVisualPickup(ctx, parent, "Crossbow", world, "Crossbow", new Vector3(1.05f, 0.42f, 0.95f), visual =>
            {
                GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
                model.name = "CrossbowCrate_REAL";
                model.transform.SetParent(visual, false);
                FitCrossbowVisual(model.transform, 0.9f, Quaternion.Euler(90f, 0f, 0f));
                ApplyCrossbowMaterial(model);
                DisableVisualCollidersAndShadows(model);
            });
        }

        ctx.RealCrateCrossbow = false;
        Debug.LogWarning("[Act2Builder] Crossbow pickup: real model not imported, using primitive proxy.");
        return CreatePrimitiveVisualPickup(ctx, parent, "Crossbow", world, "Crossbow", new Vector3(1.05f, 0.42f, 0.95f), visual =>
        {
            Material wood = ctx.Mat["Bark"];
            Material metal = ctx.Mat["MetalDark"];
            AddVisualPrimitive(visual, "Stock", new Vector3(0f, 0f, -0.02f), Quaternion.identity, new Vector3(0.12f, 0.12f, 0.78f), wood, PrimitiveType.Cube);
            AddVisualPrimitive(visual, "Grip", new Vector3(0f, -0.1f, -0.12f), Quaternion.Euler(-18f, 0f, 0f), new Vector3(0.11f, 0.28f, 0.13f), wood, PrimitiveType.Cube);
            AddVisualPrimitive(visual, "Limbs", new Vector3(0f, 0.04f, 0.34f), Quaternion.identity, new Vector3(0.9f, 0.07f, 0.08f), metal, PrimitiveType.Cube);
            AddVisualPrimitive(visual, "String", new Vector3(0f, 0.005f, 0.34f), Quaternion.identity, new Vector3(0.82f, 0.018f, 0.018f), wood, PrimitiveType.Cube);
            AddVisualPrimitive(visual, "TriggerBlock", new Vector3(0f, -0.08f, -0.16f), Quaternion.identity, new Vector3(0.16f, 0.1f, 0.12f), metal, PrimitiveType.Cube);
            AddVisualPrimitive(visual, "Trigger", new Vector3(0f, -0.17f, -0.16f), Quaternion.identity, new Vector3(0.04f, 0.13f, 0.04f), metal, PrimitiveType.Cube);
        });
    }

    static void FitCrossbowVisual(Transform model, float targetLength, Quaternion requestedRotation)
    {
        if (model == null) return;
        model.localRotation = requestedRotation;
        Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
        Bounds bounds = RendererWorldBounds(renderers);
        float max = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
        if (max > 0.001f) model.localScale *= targetLength / max;
        model.localPosition = Vector3.zero;
    }

    static Bounds RenderBounds(GameObject root)
    {
        return root != null ? RendererWorldBounds(root.GetComponentsInChildren<Renderer>(true)) : new Bounds(Vector3.zero, Vector3.zero);
    }

    static Bounds RendererWorldBounds(Renderer[] renderers)
    {
        Bounds bounds = new Bounds(Vector3.zero, Vector3.zero);
        bool set = false;
        if (renderers != null)
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                if (!set) { bounds = renderers[i].bounds; set = true; }
                else bounds.Encapsulate(renderers[i].bounds);
            }
        return bounds;
    }

    static void DisableVisualCollidersAndShadows(GameObject visual)
    {
        foreach (Collider collider in visual.GetComponentsInChildren<Collider>(true))
            UnityEngine.Object.DestroyImmediate(collider);
        foreach (Renderer renderer in visual.GetComponentsInChildren<Renderer>(true))
        {
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
    }

    static int CountModelTriangles(GameObject model)
    {
        if (model == null) return 0;
        int triangles = 0;
        foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>(true))
            if (filter.sharedMesh != null) triangles += filter.sharedMesh.triangles.Length / 3;
        foreach (SkinnedMeshRenderer renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            if (renderer.sharedMesh != null) triangles += renderer.sharedMesh.triangles.Length / 3;
        return triangles;
    }

    static GameObject CreateBoltBundlePickup(Ctx ctx, Transform parent, Vector3 world)
    {
        GameObject boltAsset = AssetDatabase.LoadAssetAtPath<GameObject>(BoltModelPath);
        bool real = boltAsset != null;
        ctx.RealBolts = real;
        return CreatePrimitiveVisualPickup(ctx, parent, "Crossbow Bolts", world, "Crossbow Bolts", new Vector3(0.2f, 0.18f, 0.55f), visual =>
        {
            if (real)
            {
                Material shaft = ctx.Mat["Wood"];
                Material metal = ctx.Mat["MetalDark"];
                for (int i = -1; i <= 1; i++)
                {
                    var model = (GameObject)PrefabUtility.InstantiatePrefab(boltAsset, visual);
                    model.name = "Bolt_REAL_" + i;
                    FitModelCentered(model.transform, visual, 0.55f, Quaternion.identity, false);
                    model.transform.localPosition += new Vector3(i * 0.055f, 0f, 0f);
                    foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
                    {
                        renderer.sharedMaterial = renderer.name.ToLowerInvariant().Contains("cube") ? shaft : metal;
                        renderer.shadowCastingMode = ShadowCastingMode.Off;
                        renderer.receiveShadows = false;
                    }
                }
                return;
            }

            for (int i = -1; i <= 1; i++)
            {
                float x = i * 0.045f;
                AddVisualPrimitive(visual, "BoltShaft_" + i, new Vector3(x, 0f, 0f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.018f, 0.22f, 0.018f), ctx.Mat["Wood"], PrimitiveType.Cylinder);
                AddVisualPrimitive(visual, "BoltTip_" + i, new Vector3(x, 0f, 0.235f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.018f, 0.045f, 0.018f), ctx.Mat["MetalDark"], PrimitiveType.Cylinder);
            }
        });
    }

    static GameObject CreateLighterPickup(Ctx ctx, Transform parent, Vector3 world)
    {
        GameObject lighterAsset = AssetDatabase.LoadAssetAtPath<GameObject>(LighterModelPath);
        bool real = lighterAsset != null;
        ctx.RealLighter = real;
        return CreatePrimitiveVisualPickup(ctx, parent, "Lighter", world, "Lighter", new Vector3(0.2f, 0.3f, 0.2f), visual =>
        {
            if (real)
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(lighterAsset, visual);
                model.name = "Lighter_REAL";
                FitModelCentered(model.transform, visual, 0.24f, Quaternion.identity, true);
                Material lighterMaterial = GetOrCreateAct2Material("Lighter", LighterTexturePath);
                foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
                {
                    renderer.sharedMaterial = lighterMaterial;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                }
                return;
            }

            AddVisualPrimitive(visual, "LighterBody", Vector3.zero, Quaternion.identity, new Vector3(0.09f, 0.22f, 0.09f), ctx.Mat["MetalDark"], PrimitiveType.Cylinder);
        });
    }

    static void FitModelCentered(Transform model, Transform visual, float targetMaxDimension, Quaternion rotation, bool sitOnGround)
    {
        if (model == null || visual == null)
            return;

        model.localRotation = rotation;
        Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
        Bounds bounds = RendererBoundsInLocalSpace(visual, renderers);
        float max = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
        float scale = max > 0.001f ? targetMaxDimension / max : 1f;
        model.localScale = Vector3.one * scale;
        model.localPosition = new Vector3(
            -bounds.center.x * scale,
            (sitOnGround ? -bounds.min.y : -bounds.center.y) * scale,
            -bounds.center.z * scale);
    }

    static GameObject CreatePrimitiveVisualPickup(Ctx ctx, Transform parent, string itemName, Vector3 world,
        string displayName, Vector3 pickupSize, Action<Transform> buildVisual)
    {
        var go = new GameObject("Item_" + SanitizeName(itemName));
        go.transform.position = world;
        go.transform.SetParent(parent, true);
        Transform visual = Child(go.transform, "Model_Mesh");
        buildVisual(visual);
        // The trigger is the only collider on each pickup; visual primitives have theirs removed.
        var box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = pickupSize;
        var pickup = go.AddComponent<PickupItem>();
        var so = new SerializedObject(pickup);
        so.FindProperty("itemName").stringValue = itemName;
        so.FindProperty("displayName").stringValue = displayName;
        so.FindProperty("amount").intValue = 1;
        so.FindProperty("pickupSfx").objectReferenceValue = ctx.Sfx;
        so.ApplyModifiedPropertiesWithoutUndo();
        return go;
    }

    static GameObject AddVisualPrimitive(Transform visual, string name, Vector3 localPos, Quaternion localRotation,
        Vector3 localScale, Material material, PrimitiveType shape)
    {
        GameObject part = SolidMesh(visual, name, localPos, localScale, material, shape);
        part.transform.localRotation = localRotation;
        return part;
    }
    static GameObject CreatePickup(Ctx ctx, Transform parent, string itemName, Vector3 world, Material mat, PrimitiveType shape, Vector3 scale, string displayName = null)
    {
        var go = new GameObject("Item_" + SanitizeName(itemName));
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
        so.FindProperty("displayName").stringValue = displayName ?? string.Empty;
        so.FindProperty("amount").intValue = 1;
        so.FindProperty("pickupSfx").objectReferenceValue = ctx.Sfx;
        so.ApplyModifiedPropertiesWithoutUndo();
        return go;
    }

    static GameObject LoadCrossbowModel()
    {
        // 1) Decimated real siege crossbow (committed OBJ, ~72k tris) - preferred.
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(CrossbowModelPath);
        if (asset != null) return asset;

        // 2) If the full FBX was manually extracted from the ZIP, accept it only when sane.
        asset = AssetDatabase.LoadAssetAtPath<GameObject>(CrossbowSourceFbxPath);
        if (asset != null && CountModelTriangles(asset) <= 150000) return asset;

        // 3) Smaller legacy placeholder crossbow.
        asset = AssetDatabase.LoadAssetAtPath<GameObject>(CrossbowFallbackModelPath);
        if (asset != null) return asset;

        return null;
    }

    static Material GetOrCreateCrossbowMaterial()
    {
        const string matPath = MatDir + "/CrossbowReal.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if (mat == null)
        {
            mat = new Material(shader) { name = "CrossbowReal" };
            AssetDatabase.CreateAsset(mat, matPath);
        }
        Texture2D baseMap = AssetDatabase.LoadAssetAtPath<Texture2D>(CrossbowBaseColorPath);
        if (baseMap != null)
        {
            mat.SetTexture("_BaseMap", baseMap);
            mat.SetColor("_BaseColor", Color.white);
        }
        return mat;
    }

    static void ApplyCrossbowMaterial(GameObject model)
    {
        if (model == null) return;
        string path = AssetDatabase.GetAssetPath(model);
        // Only force-apply the real crossbow texture to the real crossbow model.
        if (string.IsNullOrEmpty(path) || !path.Contains("heavy-siege-crossbow-windlass-crank"))
            return;
        Material mat = GetOrCreateCrossbowMaterial();
        if (mat == null) return;
        foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
            if (renderer != null) renderer.sharedMaterial = mat;
    }
}
