using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using StarterAssets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds Act 5 (Battery Rawlins bunker) inside Island_Act1 under IslandActs/Act5.
/// Idempotent: only IslandActs/Act5 is deleted and rebuilt. The Act 4 Valley_ArmyCamp marker is read, never moved.
/// The bunker is saved as Prefabs/Act5/PF_BatteryRawlins so Act 8 can reuse it.
/// </summary>
public static class Act5IslandSceneBuilder
{
    private const string ScenePath = "Assets/_Project/Scenes/Island_Act1.unity";
    private const string PrefabFolder = "Assets/_Project/Prefabs/Act5";
    private const string PrefabPath = PrefabFolder + "/PF_BatteryRawlins.prefab";
    private const string MaterialFolder = "Assets/_Project/Materials/Act5";
    private const string GeneratedFolder = "Assets/_Project/Art/Act5/generated";
    private const string ConcreteNoisePath = GeneratedFolder + "/Act5ConcreteNoise.png";
    private const string DustTexturePath = GeneratedFolder + "/Act5DustMote.png";
    private const string BatteryZipPath = "Assets/_Project/Art/Act5/battery/source/Battery.zip";
    private const string BatteryFbxPath = "Assets/_Project/Art/Act5/battery/source/Battery.fbx";
    private const string BatteryAlbedoPath = "Assets/_Project/Art/Act5/battery/textures/Battery_Material_AlbedoTransparency.png";
    private const string BatteryMetallicPath = "Assets/_Project/Art/Act5/battery/textures/Battery_Material_MetallicSmoothness.png";
    private const string BatteryNormalPath = "Assets/_Project/Art/Act5/battery/textures/Battery_Material_Normal.png";
    private const string BoltFbxPath = "Assets/_Project/Art/Act5/crossbow-bolt/source/Crossbow Bolt.fbx";
    private const string BoltItemName = "Crossbow Bolts";
    private const float RawlinsX = 1200f, RawlinsZ = 900f;
    private const float UniversityX = 1000f, UniversityZ = 1350f;
    private const float CourtX = 1100f, CourtZ = 1125f;
    // Bunker layout (local metres, floor top at y = 0, entrance faces local -Z).
    private const float FloorToCeiling = 3f;
    private const float RoofTop = 3.7f;
    private static readonly Vector3 InsideCenter = new Vector3(0f, 1.5f, 0.3f);
    private static readonly Vector3 InsideSize = new Vector3(14.8f, 3.2f, 10.2f);
    private static readonly Vector3 BatteryLocal = new Vector3(0f, 1.325f, 5.0f);
    // Same colour as the BatteryHintLight on PF_Item_PowerBattery, so the battery convention matches across acts.
    private static readonly Color HintColor = new Color(0.35f, 0.9f, 1f, 1f);
    private static readonly Color BulkheadColor = new Color(1f, 0.706f, 0.42f); // #FFB46B, roughly 3000 K
    private static readonly Color ConcreteColor = new Color(0.467f, 0.459f, 0.435f); // #77756F

    private static readonly Dictionary<string, Material> ConcreteCache = new Dictionary<string, Material>();
    private static Texture2D _concreteNoise;

    private sealed class Mats
    {
        public Material ConcreteDark, Earth, Olive, Brown, Grey, MetalDark, Sandbag, CrateLid, Shelf, LampGlass, DoorLamp, Indicator, Battery, BatteryFallback, BoltWood, BoltTip, Dust;
    }

    [MenuItem("LastSignal/Build Act 5 on Island")]
    public static void Build()
    {
        if (EditorApplication.isPlaying) { Debug.LogError("Exit Play Mode before building Act 5 on Island."); return; }
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null) { Debug.LogError("Build Act 1 on Island first."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Terrain terrain = UnityEngine.Object.FindAnyObjectByType<Terrain>();
        if (terrain == null) { Debug.LogError("Act 5 Island builder could not find Terrain."); return; }

        Transform islandActs = GameObject.Find("IslandActs")?.transform;
        if (islandActs == null) islandActs = new GameObject("IslandActs").transform;
        Transform old = islandActs.Find("Act5");
        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);

        EnsureFolder(PrefabFolder);
        EnsureFolder(MaterialFolder);
        EnsureFolder(GeneratedFolder);
        ConcreteCache.Clear();
        _concreteNoise = EnsureNoiseTexture(ConcreteNoisePath, 256, false);
        Mats m = CreateMaterials();

        // Anchor on the existing Act 4 marker (read only); fall back to the documented pad position.
        Transform rawlinsMarker = GameObject.Find("IslandActs/Act4/Valley_ArmyCamp")?.transform;
        if (rawlinsMarker == null) rawlinsMarker = GameObject.Find("Valley_ArmyCamp")?.transform;
        Vector3 anchor = rawlinsMarker != null ? rawlinsMarker.position : new Vector3(RawlinsX, 0f, RawlinsZ);
        anchor.y = GroundY(terrain, anchor);

        Vector3 toUniversity = new Vector3(UniversityX - anchor.x, 0f, UniversityZ - anchor.z);
        if (toUniversity.sqrMagnitude < 1f) toUniversity = Vector3.back;
        Quaternion yaw = Quaternion.LookRotation(-toUniversity.normalized, Vector3.up); // entrance (local -Z) faces the University side
        Vector3 origin = anchor + yaw * new Vector3(0f, 0f, 6f); // entrance apron sits on the pad marker

        // Floor sits just above the highest terrain under the footprint so terrain never pokes inside.
        float minGround = float.MaxValue, maxGround = float.MinValue;
        for (float x = -9f; x <= 9.01f; x += 1.5f)
            for (float z = -9.6f; z <= 7.01f; z += 1.5f)
            {
                float h = GroundY(terrain, origin + yaw * new Vector3(x, 0f, z));
                minGround = Mathf.Min(minGround, h); maxGround = Mathf.Max(maxGround, h);
            }
        float floorY = maxGround + 0.15f;
        if (maxGround - minGround > 4f)
            Debug.LogWarning($"[Act5] Terrain under Battery Rawlins varies by {maxGround - minGround:F1} m; check the berm and ramp in the Scene view.");

        Transform root = new GameObject("Act5").transform;
        root.SetParent(islandActs, false);

        GameObject bunker = new GameObject("PF_BatteryRawlins");
        bunker.transform.SetParent(root, false);
        bunker.transform.SetPositionAndRotation(new Vector3(origin.x, floorY, origin.z), yaw);
        Transform exterior = Group(bunker.transform, "Exterior");
        Transform interior = Group(bunker.transform, "Interior");
        Transform storage = Group(bunker.transform, "Storage");
        Transform lighting = Group(bunker.transform, "Lighting");
        Transform pickups = Group(bunker.transform, "Pickups");

        BuildExterior(exterior, m, terrain, floorY);
        LightFlicker lamp = BuildInteriorAndLights(interior, lighting, m);
        BuildStorageDressing(storage, m);

        // Duplicate guard: never create a second live Power Battery.
        List<string> otherBatteries = FindOtherPowerBatteries(root);
        bool realBattery;
        Transform batteryVisualRoot;
        GameObject batteryItem = BuildBattery(pickups, m, otherBatteries.Count == 0, out realBattery, out batteryVisualRoot);
        EmissivePulse indicator;
        Light batterySpot;
        BuildBatteryDisplay(storage, lighting, m, out indicator, out batterySpot);

        bool realBolts;
        int boltCount = BuildBolts(pickups, m, out realBolts);

        RawlinsBunkerState state = bunker.AddComponent<RawlinsBunkerState>();
        Set(state, "bulkheadLamp", lamp);
        Set(state, "batteryIndicator", indicator);
        SerializedObject stateSo = new SerializedObject(state);
        SerializedProperty offLights = stateSo.FindProperty("lightsOffWhenTaken");
        offLights.arraySize = 1;
        offLights.GetArrayElementAtIndex(0).objectReferenceValue = batterySpot;
        stateSo.ApplyModifiedPropertiesWithoutUndo();

        foreach (Transform t in bunker.GetComponentsInChildren<Transform>(true))
            if (!t.IsChildOf(pickups) && !t.IsChildOf(lighting) && t.GetComponent<ParticleSystem>() == null) t.gameObject.isStatic = true;

        GameObject prefabInstance = PrefabUtility.SaveAsPrefabAssetAndConnect(bunker, PrefabPath, InteractionMode.AutomatedAction);
        if (prefabInstance == null) prefabInstance = bunker;

        // Scene-side references (kept outside the prefab so they stay active while the zone is locked).
        SimpleSfxPlayer sfx = UnityEngine.Object.FindAnyObjectByType<SimpleSfxPlayer>(FindObjectsInactive.Include);
        if (sfx != null)
            foreach (PickupItem pickup in prefabInstance.GetComponentsInChildren<PickupItem>(true))
                Set(pickup, "pickupSfx", sfx);

        Transform bunkerT = prefabInstance.transform;
        Transform entrance = Marker(root, "EntranceTarget", bunkerT.TransformPoint(new Vector3(0f, 0.1f, -7.2f)));
        Transform batteryTarget = Marker(root, "BatteryTarget", bunkerT.TransformPoint(BatteryLocal));
        Transform insideVolume = Marker(root, "InsideVolume", bunkerT.TransformPoint(InsideCenter));
        insideVolume.rotation = bunkerT.rotation;
        Vector3 startXZ = bunkerT.TransformPoint(new Vector3(0f, 0f, -13f));
        Physics.SyncTransforms();
        float startY = GroundY(terrain, startXZ);
        RaycastHit startHit;
        if (Physics.Raycast(new Vector3(startXZ.x, Mathf.Max(startY, floorY) + 30f, startXZ.z), Vector3.down, out startHit, 80f, ~0, QueryTriggerInteraction.Ignore))
            startY = Mathf.Max(startY, startHit.point.y);
        Transform forceStart = Marker(root, "ForceStartPoint", new Vector3(startXZ.x, startY + 0.2f, startXZ.z));
        forceStart.rotation = bunkerT.rotation;
        Transform center = Marker(root, "ZoneCenter", bunkerT.position);
        Transform court = FindCourtMarker();
        if (court == null)
            court = Marker(root, "Act6CourtTarget", new Vector3(CourtX, GroundY(terrain, new Vector3(CourtX, 0f, CourtZ)), CourtZ));

        Act5IslandFlowManager flow = root.gameObject.AddComponent<Act5IslandFlowManager>();
        Set(flow, "zoneActivator", root.gameObject.AddComponent<ZoneActivator>());
        Set(flow, "entranceTarget", entrance);
        Set(flow, "batteryTarget", batteryTarget);
        Set(flow, "courtTarget", court);
        Set(flow, "insideVolume", insideVolume);
        Set(flow, "forceStartPoint", forceStart);
        Set(flow, "bunkerState", prefabInstance.GetComponent<RawlinsBunkerState>());
        Set(flow, "map", UnityEngine.Object.FindAnyObjectByType<MapUI>(FindObjectsInactive.Include));
        GameObject player = GameObject.Find("FPP_Player");
        if (player != null) Set(flow, "player", player.transform);
        SerializedObject flowSo = new SerializedObject(flow);
        flowSo.FindProperty("insideVolumeSize").vector3Value = InsideSize;
        flowSo.FindProperty("usedRealBattery").boolValue = realBattery;
        flowSo.FindProperty("usedRealBolts").boolValue = realBolts;
        flowSo.ApplyModifiedPropertiesWithoutUndo();
        ConfigureZone(flow.GetComponent<ZoneActivator>(), center, prefabInstance);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();

        int triangles = CountTriangles(prefabInstance.transform);
        string batteryNote = batteryItem != null ? "live BatteryCarry" : "DISPLAY ONLY (another Power Battery exists: " + string.Join(", ", otherBatteries) + ")";
        Debug.Log($"Built IslandActs/Act5 (Battery Rawlins) at {bunkerT.position}. Floor {floorY:F2} (terrain {minGround:F2}..{maxGround:F2}). Real: battery={realBattery}, bolts={realBolts}. Battery={batteryNote}. Bolts={boltCount}. Triangles={triangles}. Prefab={PrefabPath}.");
        if (otherBatteries.Count > 0)
            Debug.LogWarning("[Act5] Another Power Battery is already in the scene, so the bunker battery is display only: " + string.Join(", ", otherBatteries));
    }

    [MenuItem("LastSignal/Force Start Act 5")]
    public static void ForceStart()
    {
        if (!EditorApplication.isPlaying) { Debug.LogError("Enter Play Mode in Island_Act1 after building Act 5, then force start."); return; }
        GameStateManager state = GameStateManager.Instance != null ? GameStateManager.Instance : UnityEngine.Object.FindAnyObjectByType<GameStateManager>();
        Act5IslandFlowManager flow = UnityEngine.Object.FindAnyObjectByType<Act5IslandFlowManager>(FindObjectsInactive.Include);
        if (state == null || flow == null) { Debug.LogError("Enter Play Mode in Island_Act1 after building Act 5, then force start."); return; }
        state.MarkAct1Done();
        state.MarkAct2Done();
        state.MarkAct3Done();
        state.MarkAct4Done();
        Act4IslandFlowManager act4 = UnityEngine.Object.FindAnyObjectByType<Act4IslandFlowManager>(FindObjectsInactive.Include);
        if (act4 != null) act4.ForceUnlockAct4();
        flow.ForceUnlockAct5();

        Transform start = flow.ForceStartPoint;
        FirstPersonController fpc = UnityEngine.Object.FindAnyObjectByType<FirstPersonController>();
        if (start != null && fpc != null)
        {
            CharacterController controller = fpc.GetComponent<CharacterController>();
            if (controller != null) controller.enabled = false;
            fpc.transform.SetPositionAndRotation(start.position, start.rotation);
            if (controller != null) controller.enabled = true;
            Physics.SyncTransforms();
        }
        Debug.Log("Act 5 Battery Rawlins unlocked for testing; player moved to the bunker approach.");
    }

    [MenuItem("LastSignal/Act 5 Audit")]
    public static void Audit()
    {
        Transform root = GameObject.Find("IslandActs/Act5")?.transform;
        if (root == null) { Debug.LogError("[Act5Audit] IslandActs/Act5 missing. Run LastSignal > Build Act 5 on Island."); return; }
        StringBuilder sb = new StringBuilder();
        Act5IslandFlowManager flow = root.GetComponent<Act5IslandFlowManager>();
        ZoneActivator zone = root.GetComponent<ZoneActivator>();
        Transform bunker = root.Find("PF_BatteryRawlins");
        Terrain terrain = UnityEngine.Object.FindAnyObjectByType<Terrain>();

        int missingScripts = 0, missingRefs = 0, unset = 0;
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            Component[] components = t.GetComponents<Component>();
            for (int i = 0; i < components.Length; i++)
            {
                if (components[i] == null) { missingScripts++; sb.AppendLine("MISSING SCRIPT: " + PathOf(t)); continue; }
                string[] needed = RequiredRefs(components[i]);
                if (needed == null) continue;
                SerializedObject cso = new SerializedObject(components[i]);
                foreach (string field in needed)
                {
                    SerializedProperty p = cso.FindProperty(field);
                    if (p == null || p.objectReferenceValue == null) { missingRefs++; sb.AppendLine($"MISSING REF: {PathOf(t)} {components[i].GetType().Name}.{field}"); }
                }
            }
        }
        if (flow != null)
        {
            SerializedObject so = new SerializedObject(flow);
            string[] required = { "zoneActivator", "entranceTarget", "batteryTarget", "courtTarget", "insideVolume", "forceStartPoint", "bunkerState", "map", "player" };
            foreach (string field in required)
            {
                SerializedProperty p = so.FindProperty(field);
                if (p == null || p.objectReferenceValue == null) { unset++; sb.AppendLine("UNSET: Act5IslandFlowManager." + field + (field == "map" || field == "player" ? " (found at runtime if missing)" : string.Empty)); }
            }
        }

        int floating = 0, sunk = 0, terrainInside = 0;
        if (bunker != null && terrain != null)
        {
            foreach (Renderer r in bunker.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                Bounds b = r.bounds;
                float ground = GroundY(terrain, b.center);
                if (b.max.y < ground - 0.5f) { sunk++; sb.AppendLine($"SUNK: {PathOf(r.transform)} top={b.max.y:F2} ground={ground:F2}"); }
            }
            string[] footings = { "Exterior/Foundation", "Exterior/EntranceApron", "Exterior/EntranceRamp" };
            foreach (string path in footings)
            {
                Transform f = bunker.Find(path);
                if (f == null || f.GetComponent<Renderer>() == null) continue;
                Bounds b = f.GetComponent<Renderer>().bounds;
                float lowest = float.MaxValue;
                for (int i = 0; i < 4; i++)
                {
                    Vector3 c = new Vector3(i < 2 ? b.min.x : b.max.x, 0f, i % 2 == 0 ? b.min.z : b.max.z);
                    lowest = Mathf.Min(lowest, GroundY(terrain, c));
                }
                if (b.min.y > lowest + 0.05f) { floating++; sb.AppendLine($"FLOATING: {PathOf(f)} bottom={b.min.y:F2} lowestGround={lowest:F2}"); }
            }
            for (float x = -7f; x <= 7.01f; x += 1f)
                for (float z = -4.5f; z <= 5.01f; z += 1f)
                {
                    Vector3 w = bunker.TransformPoint(new Vector3(x, 0f, z));
                    if (GroundY(terrain, w) > bunker.position.y - 0.02f) terrainInside++;
                }
            if (terrainInside > 0) sb.AppendLine($"TERRAIN INSIDE: {terrainInside} sample points have terrain above the bunker floor.");
        }

        BatteryCarry[] batteries = UnityEngine.Object.FindObjectsByType<BatteryCarry>(FindObjectsInactive.Include);
        int powerBatteryPickups = 0;
        foreach (PickupItem pickup in UnityEngine.Object.FindObjectsByType<PickupItem>(FindObjectsInactive.Include))
            if (pickup.ItemName == BatteryCarry.ItemName) powerBatteryPickups++;
        int boltPickups = 0, boltTotal = 0;
        if (bunker != null)
            foreach (PickupItem pickup in bunker.GetComponentsInChildren<PickupItem>(true))
                if (pickup.ItemName == BoltItemName) { boltPickups++; boltTotal += new SerializedObject(pickup).FindProperty("amount").intValue; }
        int shadowLights = 0, lights = 0;
        if (bunker != null)
            foreach (Light l in bunker.GetComponentsInChildren<Light>(true)) { lights++; if (l.shadows != LightShadows.None) shadowLights++; }
        SerializedObject zoneSo = zone != null ? new SerializedObject(zone) : null;
        SerializedProperty zones = zoneSo != null ? zoneSo.FindProperty("zones") : null;
        bool storyLocked = zones != null && zones.arraySize > 0 && !zones.GetArrayElementAtIndex(0).FindPropertyRelative("storyUnlocked").boolValue;
        bool isPrefab = bunker != null && PrefabUtility.IsPartOfPrefabInstance(bunker.gameObject);
        int triangles = bunker != null ? CountTriangles(bunker) : 0;

        string summary = $"[Act5Audit] bunker={(bunker != null)} prefabInstance={isPrefab} flow={(flow != null)} zoneStoryLocked={storyLocked} phase={(flow != null ? flow.CurrentPhaseName : "missing")} " +
            $"MISSING_SCRIPT={missingScripts} MISSING_REF={missingRefs} UNSET={unset} FLOATING={floating} SUNK={sunk} TERRAIN_INSIDE={terrainInside} " +
            $"batteryCarryInScene={batteries.Length} powerBatteryPickups={powerBatteryPickups} boltPickups={boltPickups} boltTotal={boltTotal} lights={lights} shadowLights={shadowLights} triangles={triangles} " +
            $"realBattery={(flow != null && flow.UsedRealBattery)} realBolts={(flow != null && flow.UsedRealBolts)}";
        if (batteries.Length != 1) sb.AppendLine($"BATTERY COUNT: expected exactly 1 BatteryCarry in the scene, found {batteries.Length}.");
        if (boltTotal != 10) sb.AppendLine($"BOLTS: expected 10 Crossbow Bolts in the bunker, found {boltTotal}.");
        if (shadowLights > 2) sb.AppendLine($"LIGHTS: {shadowLights} shadow-casting lights; keep it to 2.");
        if (triangles > 30000) sb.AppendLine($"BUDGET: {triangles} triangles is over the ~30k budget.");
        Debug.Log(summary + (sb.Length > 0 ? "\n" + sb : "\nNo problems found."));
    }

    // References each Act 5 component needs to work (optional ones such as the hum AudioSource are left out).
    private static string[] RequiredRefs(Component c)
    {
        if (c is RawlinsBunkerState) return new[] { "bulkheadLamp", "batteryIndicator" };
        if (c is EmissivePulse) return new[] { "targetRenderer", "pulseLight" };
        if (c is LightFlicker) return new[] { "targetLight" };
        return null;
    }

    // ---------------------------------------------------------------- Exterior

    private static void BuildExterior(Transform parent, Mats m, Terrain terrain, float floorY)
    {
        // Foundation doubles as the floor (top at y = 0) and reaches well into the ground.
        ConcreteCube(parent, "Foundation", new Vector3(0f, -2f, 0f), new Vector3(16.4f, 4f, 12.4f), true);
        ConcreteCube(parent, "EntranceApron", new Vector3(0f, -2f, -7.6f), new Vector3(6f, 4f, 3.2f), true);

        // Ramp from the apron down to the terrain in front, if the floor sits above it.
        Transform bunkerT = parent.parent;
        float frontGround = GroundY(terrain, bunkerT.TransformPoint(new Vector3(0f, 0f, -11f)));
        float drop = floorY - frontGround;
        if (drop > 0.25f)
        {
            float slope = 18f * Mathf.Deg2Rad;
            float run = drop / Mathf.Tan(slope);
            float rampLength = Mathf.Sqrt(run * run + drop * drop) + 0.6f;
            Vector3 topCenter = new Vector3(0f, -drop * 0.5f, -9.2f - run * 0.5f);
            Vector3 normal = new Vector3(0f, Mathf.Cos(slope), -Mathf.Sin(slope));
            GameObject ramp = ConcreteCube(parent, "EntranceRamp", topCenter - normal * 0.2f, new Vector3(3.2f, 0.4f, rampLength), true);
            ramp.transform.localRotation = Quaternion.Euler(-18f, 0f, 0f);
        }

        // Outer walls (interior clear space x -7.4..7.4, z -4.8..5.4, height 3).
        ConcreteCube(parent, "WallBack", new Vector3(0f, 1.5f, 5.7f), new Vector3(16f, FloorToCeiling, 0.6f), true);
        ConcreteCube(parent, "WallLeft", new Vector3(-7.7f, 1.5f, 0f), new Vector3(0.6f, FloorToCeiling, 12f), true);
        ConcreteCube(parent, "WallRight", new Vector3(7.7f, 1.5f, 0f), new Vector3(0.6f, FloorToCeiling, 12f), true);
        // Thick front wall with a 2.2 m doorway.
        ConcreteCube(parent, "FrontWallLeft", new Vector3(-4.55f, 1.5f, -5.4f), new Vector3(6.9f, FloorToCeiling, 1.2f), true);
        ConcreteCube(parent, "FrontWallRight", new Vector3(4.55f, 1.5f, -5.4f), new Vector3(6.9f, FloorToCeiling, 1.2f), true);
        ConcreteCube(parent, "DoorHeader", new Vector3(0f, 2.7f, -5.4f), new Vector3(2.2f, 0.6f, 1.2f), true);
        ConcreteCube(parent, "Roof", new Vector3(0f, (FloorToCeiling + RoofTop) * 0.5f, 0f), new Vector3(16.4f, RoofTop - FloorToCeiling, 12.4f), true);
        // Recessed doorway: two wing walls and a heavy overhanging lintel throw the entrance into shadow.
        ConcreteCube(parent, "DoorWingLeft", new Vector3(-1.9f, 1.5f, -6.8f), new Vector3(0.8f, FloorToCeiling, 1.6f), true);
        ConcreteCube(parent, "DoorWingRight", new Vector3(1.9f, 1.5f, -6.8f), new Vector3(0.8f, FloorToCeiling, 1.6f), true);
        ConcreteCube(parent, "Lintel", new Vector3(0f, 3.15f, -6.9f), new Vector3(4.8f, 1.1f, 1.8f), true);
        Prim(PrimitiveType.Cube, parent, "LintelShadowStrip", new Vector3(0f, 2.58f, -6.9f), new Vector3(4.6f, 0.04f, 1.7f), m.ConcreteDark, false);

        // Roof gun pits: a low ring of blocks around a dark sunken disc.
        Vector3[] pits = { new Vector3(-4.5f, RoofTop, 1.5f), new Vector3(0f, RoofTop, 3f), new Vector3(4.5f, RoofTop, 1.5f) };
        for (int p = 0; p < pits.Length; p++)
        {
            Transform pit = Group(parent, "GunPit_" + (p + 1));
            pit.localPosition = pits[p];
            Prim(PrimitiveType.Cylinder, pit, "PitFloor", new Vector3(0f, 0.02f, 0f), new Vector3(2.3f, 0.02f, 2.3f), m.ConcreteDark, false);
            Prim(PrimitiveType.Cylinder, pit, "GunMount", new Vector3(0f, 0.18f, 0f), new Vector3(0.45f, 0.16f, 0.45f), m.MetalDark, false);
            for (int s = 0; s < 8; s++)
            {
                float angle = s * 45f;
                float rad = angle * Mathf.Deg2Rad;
                GameObject seg = ConcreteCube(pit, "Rim_" + s, new Vector3(Mathf.Cos(rad) * 1.3f, 0.25f, Mathf.Sin(rad) * 1.3f), new Vector3(1.05f, 0.5f, 0.35f), true);
                seg.transform.localRotation = Quaternion.Euler(0f, -(angle + 90f), 0f);
            }
        }

        // Earth berm: thick slabs leaning against the back and sides, plus mounds at the corners.
        const float bermAngle = 32f;
        float sin = Mathf.Sin(bermAngle * Mathf.Deg2Rad), cos = Mathf.Cos(bermAngle * Mathf.Deg2Rad);
        const float thickness = 0.8f, length = 11.5f;
        // Back: top edge at the roof line, sloping down and out along +Z.
        BermSlab(parent, m, "BermBack", new Vector3(0f, 3.6f, 6.0f), Quaternion.Euler(bermAngle, 0f, 0f), new Vector3(17.6f, thickness, length), sin, cos);
        BermSlab(parent, m, "BermRight", new Vector3(8.0f, 3.6f, 1.1f), Quaternion.Euler(0f, 90f, 0f) * Quaternion.Euler(bermAngle, 0f, 0f), new Vector3(10.2f, thickness, length), sin, cos);
        BermSlab(parent, m, "BermLeft", new Vector3(-8.0f, 3.6f, 1.1f), Quaternion.Euler(0f, -90f, 0f) * Quaternion.Euler(bermAngle, 0f, 0f), new Vector3(10.2f, thickness, length), sin, cos);
        Prim(PrimitiveType.Sphere, parent, "BermMoundBackLeft", new Vector3(-10.5f, -0.5f, 8.5f), new Vector3(6f, 5f, 6f), m.Earth, true);
        Prim(PrimitiveType.Sphere, parent, "BermMoundBackRight", new Vector3(10.5f, -0.5f, 8.5f), new Vector3(6f, 5f, 6f), m.Earth, true);
        Prim(PrimitiveType.Sphere, parent, "BermMoundFrontLeft", new Vector3(-10.5f, -0.5f, -4.5f), new Vector3(5f, 4f, 5f), m.Earth, true);
        Prim(PrimitiveType.Sphere, parent, "BermMoundFrontRight", new Vector3(10.5f, -0.5f, -4.5f), new Vector3(5f, 4f, 5f), m.Earth, true);
    }

    private static void BermSlab(Transform parent, Mats m, string name, Vector3 topEdge, Quaternion rotation, Vector3 scale, float sin, float cos)
    {
        // Local slab frame: +Z runs down the slope, +Y is the outward surface normal.
        Vector3 down = rotation * Vector3.forward;
        Vector3 normal = rotation * Vector3.up;
        Vector3 center = topEdge + down * (scale.z * 0.5f) - normal * (scale.y * 0.5f);
        GameObject slab = Prim(PrimitiveType.Cube, parent, name, center, scale, m.Earth, true);
        slab.transform.localRotation = rotation;
    }

    // ---------------------------------------------------------------- Interior and lights

    private static LightFlicker BuildInteriorAndLights(Transform interior, Transform lighting, Mats m)
    {
        // Corridor from the door (z -4.8) to the storage room (z 0.4).
        ConcreteCube(interior, "CorridorWallLeft", new Vector3(-1.3f, 1.5f, -2.2f), new Vector3(0.4f, FloorToCeiling, 5.2f), true);
        ConcreteCube(interior, "CorridorWallRight", new Vector3(1.3f, 1.5f, -2.2f), new Vector3(0.4f, FloorToCeiling, 5.2f), true);
        ConcreteCube(interior, "StorageWallLeft", new Vector3(-4.25f, 1.5f, 0.2f), new Vector3(6.3f, FloorToCeiling, 0.4f), true);
        ConcreteCube(interior, "StorageWallRight", new Vector3(4.25f, 1.5f, 0.2f), new Vector3(6.3f, FloorToCeiling, 0.4f), true);
        ConcreteCube(interior, "StorageDoorHeader", new Vector3(0f, 2.65f, 0.2f), new Vector3(2.2f, 0.7f, 0.4f), true);

        // Caged bulkhead lamp on the corridor wall.
        Transform lampRoot = Group(interior, "BulkheadLamp");
        lampRoot.localPosition = new Vector3(0.98f, 2.45f, -2.4f);
        Prim(PrimitiveType.Cylinder, lampRoot, "LampBase", Vector3.zero, new Vector3(0.24f, 0.04f, 0.24f), m.MetalDark, false).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        Prim(PrimitiveType.Sphere, lampRoot, "LampGlass", new Vector3(-0.08f, 0f, 0f), new Vector3(0.15f, 0.15f, 0.15f), m.LampGlass, false);
        for (int i = 0; i < 3; i++)
        {
            float a = (i - 1) * 0.07f;
            Prim(PrimitiveType.Cube, lampRoot, "CageBar_" + i, new Vector3(-0.1f, a, 0f), new Vector3(0.02f, 0.015f, 0.22f), m.MetalDark, false);
        }
        Prim(PrimitiveType.Cube, lampRoot, "CageBarV", new Vector3(-0.1f, 0f, 0f), new Vector3(0.02f, 0.2f, 0.015f), m.MetalDark, false);

        Light bulkhead = PointLight(lighting, "BulkheadLight", new Vector3(0.7f, 2.4f, -2.4f), BulkheadColor, 1.8f, 7f, LightShadows.Soft);
        LightFlicker flicker = bulkhead.gameObject.AddComponent<LightFlicker>();
        Set(flicker, "targetLight", bulkhead);
        SerializedObject flickerSo = new SerializedObject(flicker);
        flickerSo.FindProperty("baseIntensity").floatValue = 1.8f;
        flickerSo.ApplyModifiedPropertiesWithoutUndo();

        // Dim cool fill so the storage room is dark but readable.
        PointLight(lighting, "StorageCoolFill", new Vector3(0f, 2.7f, 3.0f), new Color(0.6f, 0.7f, 0.85f), 0.7f, 11f, LightShadows.None);
        // Slightly brighter storage doorway pulls the player down the corridor.
        PointLight(lighting, "StorageDoorwayLight", new Vector3(0f, 2.2f, 0.9f), new Color(1f, 0.88f, 0.7f), 1.4f, 4.5f, LightShadows.None);
        Prim(PrimitiveType.Cube, interior, "StorageDoorwayLamp", new Vector3(0f, 2.28f, 0.45f), new Vector3(0.5f, 0.08f, 0.12f), m.DoorLamp, false);

        // Dust motes in the entrance light shaft.
        GameObject dust = new GameObject("EntranceDustMotes");
        dust.transform.SetParent(lighting, false);
        dust.transform.localPosition = new Vector3(0f, 1.4f, -5.6f);
        ParticleSystem ps = dust.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 8f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.01f, 0.06f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.035f);
        main.startColor = new Color(1f, 0.95f, 0.85f, 0.35f);
        main.maxParticles = 80;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 12f;
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(2.4f, 2.2f, 3f);
        ParticleSystem.NoiseModule noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.05f;
        noise.frequency = 0.3f;
        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient fade = new Gradient();
        fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
        col.color = new ParticleSystem.MinMaxGradient(fade);
        ParticleSystemRenderer psr = dust.GetComponent<ParticleSystemRenderer>();
        psr.sharedMaterial = m.Dust;
        psr.renderMode = ParticleSystemRenderMode.Billboard;
        psr.shadowCastingMode = ShadowCastingMode.Off;
        psr.receiveShadows = false;
        return flicker;
    }

    // ---------------------------------------------------------------- Storage dressing

    private static void BuildStorageDressing(Transform storage, Mats m)
    {
        // Shelf units along the back wall; the centre unit holds the battery.
        float[] unitX = { -5.6f, -3.2f, 0f, 3.2f, 5.6f };
        float[] boards = { 0.3f, 0.8f, 1.3f, 1.85f };
        for (int u = 0; u < unitX.Length; u++)
        {
            Transform unit = Group(storage, "ShelfUnit_" + u);
            unit.localPosition = new Vector3(unitX[u], 0f, 5.05f);
            for (int px = -1; px <= 1; px += 2)
                for (int pz = -1; pz <= 1; pz += 2)
                    Prim(PrimitiveType.Cube, unit, "Post", new Vector3(px * 0.97f, 1.1f, pz * 0.27f), new Vector3(0.06f, 2.2f, 0.06f), m.Shelf, false);
            for (int b = 0; b < boards.Length; b++)
                Prim(PrimitiveType.Cube, unit, "Board_" + b, new Vector3(0f, boards[b], 0f), new Vector3(2f, 0.05f, 0.6f), m.Shelf, true);
            if (u != 2)
            {
                // Invisible blocker so the player cannot walk into the side shelves.
                BoxCollider block = unit.gameObject.AddComponent<BoxCollider>();
                block.center = new Vector3(0f, 1.1f, 0f);
                block.size = new Vector3(2f, 2.2f, 0.6f);
            }

            for (int b = 0; b < boards.Length; b++)
            {
                float y = boards[b] + 0.025f;
                if (u == 2 && b == 2)
                {
                    // Eye-height battery shelf: cleared centre, framed by clutter at both ends.
                    Crate(unit, "FrameAmmoL", new Vector3(-0.72f, y, 0f), new Vector3(0.45f, 0.28f, 0.32f), m.Olive);
                    Crate(unit, "FrameAmmoR", new Vector3(0.72f, y, 0f), new Vector3(0.45f, 0.28f, 0.32f), m.Olive);
                    Crate(unit, "FrameCanR", new Vector3(0.75f, y + 0.28f, 0f), new Vector3(0.3f, 0.2f, 0.25f), m.Grey);
                    continue;
                }
                if (b == boards.Length - 1) { Crate(unit, "TopBox", new Vector3((u % 2 == 0 ? -0.4f : 0.3f), y, 0f), new Vector3(0.7f, 0.35f, 0.45f), m.Brown); continue; }
                Material mat = (u + b) % 3 == 0 ? m.Olive : (u + b) % 3 == 1 ? m.Brown : m.Grey;
                Crate(unit, "Box_" + b + "_a", new Vector3(-0.5f, y, 0f), new Vector3(0.55f, 0.32f, 0.4f), mat);
                Crate(unit, "Box_" + b + "_b", new Vector3(0.35f, y, 0.02f), new Vector3(0.4f, 0.26f, 0.34f), b % 2 == 0 ? m.Grey : m.Olive);
            }
        }

        // Crate stacks and jerry cans along the side walls (centre aisle stays clear).
        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * 6.6f;
            Crate(storage, "WallCrate_" + side + "_1", new Vector3(x, 0f, 1.4f), new Vector3(0.95f, 0.8f, 0.95f), m.Brown, true);
            Crate(storage, "WallCrate_" + side + "_2", new Vector3(x, 0.8f, 1.45f), new Vector3(0.85f, 0.7f, 0.85f), m.Olive, true);
            Crate(storage, "WallCrate_" + side + "_3", new Vector3(x, 0f, 2.6f), new Vector3(0.95f, 0.8f, 0.95f), m.Olive, true);
            Crate(storage, "AmmoStack_" + side + "_1", new Vector3(x + side * -0.1f, 0f, 3.6f), new Vector3(0.6f, 0.3f, 0.35f), m.Olive, true);
            Crate(storage, "AmmoStack_" + side + "_2", new Vector3(x + side * -0.1f, 0.3f, 3.6f), new Vector3(0.6f, 0.3f, 0.35f), m.Grey, true);
            for (int j = 0; j < 3; j++)
                Crate(storage, "JerryCan_" + side + "_" + j, new Vector3(side * 4.6f + j * 0.42f * side, 0f, 4.25f), new Vector3(0.18f, 0.46f, 0.34f), j == 1 ? m.Brown : m.Olive, true);
        }

        // Sandbags lining the inside of the storage wall, left and right of the doorway.
        for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < 4; i++)
            {
                float x = side * (2.0f + i * 0.75f);
                float y = 0.17f + (i == 3 ? 0.3f : 0f);
                float xx = i == 3 ? side * 2.75f : x;
                GameObject bag = Prim(PrimitiveType.Capsule, storage, "Sandbag_" + side + "_" + i, new Vector3(xx, y, 0.75f), new Vector3(0.34f, 0.36f, 0.34f), m.Sandbag, true);
                bag.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
    }

    private static void BuildBatteryDisplay(Transform storage, Transform lighting, Mats m, out EmissivePulse indicator, out Light spot)
    {
        // Charging-dock strip on the shelf edge under the battery; it pulses until the battery is taken.
        GameObject strip = Prim(PrimitiveType.Cube, storage, "BatteryIndicatorStrip", new Vector3(0f, 1.34f, 4.76f), new Vector3(0.5f, 0.03f, 0.03f), m.Indicator, false);
        strip.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        Light hintLight = PointLight(lighting, "BatteryHintLight", new Vector3(0f, 1.6f, 4.6f), HintColor, 0.65f, 2.6f, LightShadows.None);
        indicator = strip.AddComponent<EmissivePulse>();
        Set(indicator, "targetRenderer", strip.GetComponent<Renderer>());
        Set(indicator, "pulseLight", hintLight);
        SerializedObject so = new SerializedObject(indicator);
        so.FindProperty("emissionColor").colorValue = HintColor;
        so.ApplyModifiedPropertiesWithoutUndo();

        // Tight spotlight on the battery (second and last shadow-casting light).
        Vector3 spotPos = new Vector3(0f, 2.8f, 3.9f);
        spot = PointLight(lighting, "BatterySpot", spotPos, new Color(0.88f, 0.94f, 1f), 4f, 3.6f, LightShadows.Soft);
        spot.type = LightType.Spot;
        spot.spotAngle = 30f;
        spot.innerSpotAngle = 14f;
        spot.transform.localRotation = Quaternion.LookRotation(BatteryLocal - spotPos);
    }

    // ---------------------------------------------------------------- Battery and bolts

    private static GameObject BuildBattery(Transform pickups, Mats m, bool live, out bool real, out Transform visualRoot)
    {
        GameObject item = new GameObject(live ? "Item_PowerBattery" : "PowerBattery_DisplayOnly");
        item.transform.SetParent(pickups, false);
        item.transform.localPosition = BatteryLocal;
        visualRoot = Group(item.transform, "Model_Mesh");

        GameObject model = EnsureBatteryFbx();
        real = false;
        if (model != null)
        {
            try
            {
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
                instance.name = "Battery_Real";
                instance.transform.SetParent(visualRoot, false);
                StripColliders(instance);
                foreach (Renderer r in instance.GetComponentsInChildren<Renderer>(true))
                {
                    Material[] mats = new Material[r.sharedMaterials.Length];
                    for (int i = 0; i < mats.Length; i++) mats[i] = m.Battery;
                    r.sharedMaterials = mats;
                }
                real = FitModel(instance.transform, visualRoot, 0.38f, false);
                if (!real) UnityEngine.Object.DestroyImmediate(instance);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Act5] Battery model failed, using primitive: " + e.Message);
                real = false;
            }
        }
        if (!real)
        {
            Prim(PrimitiveType.Cube, visualRoot, "BatteryBody", new Vector3(0f, 0.12f, 0f), new Vector3(0.34f, 0.24f, 0.2f), m.BatteryFallback, false);
            Prim(PrimitiveType.Cylinder, visualRoot, "TerminalA", new Vector3(-0.1f, 0.26f, 0f), new Vector3(0.05f, 0.02f, 0.05f), m.Grey, false);
            Prim(PrimitiveType.Cylinder, visualRoot, "TerminalB", new Vector3(0.1f, 0.26f, 0f), new Vector3(0.05f, 0.02f, 0.05f), m.Grey, false);
        }

        if (!live)
            return null;

        BoxCollider trigger = item.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0f, 0.15f, 0f);
        trigger.size = new Vector3(0.5f, 0.35f, 0.4f);
        item.AddComponent<BatteryCarry>();
        return item;
    }

    private static int BuildBolts(Transform pickups, Mats m, out bool real)
    {
        GameObject boltModel = AssetDatabase.LoadAssetAtPath<GameObject>(BoltFbxPath);
        real = boltModel != null;
        int total = 0;

        // Open crate of 6 just inside the entrance.
        Transform crate = Group(pickups, "BoltCrate");
        crate.localPosition = new Vector3(-0.68f, 0f, -4.1f);
        Prim(PrimitiveType.Cube, crate, "CrateBottom", new Vector3(0f, 0.03f, 0f), new Vector3(0.6f, 0.06f, 0.72f), m.Brown, true);
        Prim(PrimitiveType.Cube, crate, "CrateSideL", new Vector3(-0.28f, 0.2f, 0f), new Vector3(0.04f, 0.34f, 0.72f), m.Brown, true);
        Prim(PrimitiveType.Cube, crate, "CrateSideR", new Vector3(0.28f, 0.2f, 0f), new Vector3(0.04f, 0.34f, 0.72f), m.Brown, true);
        Prim(PrimitiveType.Cube, crate, "CrateSideF", new Vector3(0f, 0.2f, -0.34f), new Vector3(0.6f, 0.34f, 0.04f), m.Brown, true);
        Prim(PrimitiveType.Cube, crate, "CrateSideB", new Vector3(0f, 0.2f, 0.34f), new Vector3(0.6f, 0.34f, 0.04f), m.Brown, true);
        Prim(PrimitiveType.Cube, crate, "CrateLiner", new Vector3(0f, 0.065f, 0f), new Vector3(0.5f, 0.01f, 0.62f), m.CrateLid, false);
        GameObject bundle = BoltPickup(crate, "Item_CrossbowBolts_Crate", new Vector3(0f, 0.07f, 0f), 6, new Vector3(0.52f, 0.3f, 0.66f));
        for (int i = 0; i < 6; i++)
            BoltVisual(bundle.transform, boltModel, m, new Vector3(-0.2f + i * 0.08f, 0f, 0f), (i % 2 == 0 ? 4f : -4f), ref real);
        total += 6;

        // Four single bolts as breadcrumbs on crate lids along the route to the storage room.
        Vector3[] crumbs = { new Vector3(0.78f, 0f, -1.4f), new Vector3(-1.7f, 0f, 1.3f), new Vector3(1.8f, 0f, 2.5f), new Vector3(-1.3f, 0f, 3.7f) };
        for (int i = 0; i < crumbs.Length; i++)
        {
            Transform c = Group(pickups, "BreadcrumbCrate_" + (i + 1));
            c.localPosition = crumbs[i];
            c.localRotation = Quaternion.Euler(0f, i * 23f, 0f);
            Prim(PrimitiveType.Cube, c, "Crate", new Vector3(0f, 0.25f, 0f), new Vector3(0.5f, 0.5f, 0.5f), m.Olive, true);
            Prim(PrimitiveType.Cube, c, "Lid", new Vector3(0f, 0.515f, 0f), new Vector3(0.54f, 0.03f, 0.54f), m.CrateLid, true);
            GameObject single = BoltPickup(c, "Item_CrossbowBolt_" + (i + 1), new Vector3(0f, 0.53f, 0f), 1, new Vector3(0.5f, 0.2f, 0.5f));
            BoltVisual(single.transform, boltModel, m, Vector3.zero, 35f, ref real);
            total += 1;
        }
        return total;
    }

    private static GameObject BoltPickup(Transform parent, string name, Vector3 localPos, int amount, Vector3 triggerSize)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        BoxCollider box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.center = new Vector3(0f, triggerSize.y * 0.5f, 0f);
        box.size = triggerSize;
        PickupItem pickup = go.AddComponent<PickupItem>();
        SerializedObject so = new SerializedObject(pickup);
        so.FindProperty("itemName").stringValue = BoltItemName;
        so.FindProperty("displayName").stringValue = amount > 1 ? BoltItemName + " (" + amount + ")" : "Crossbow Bolt";
        so.FindProperty("amount").intValue = amount;
        so.ApplyModifiedPropertiesWithoutUndo();
        return go;
    }

    private static void BoltVisual(Transform parent, GameObject boltModel, Mats m, Vector3 localPos, float yawDegrees, ref bool real)
    {
        Transform holder = Group(parent, "Model_Mesh");
        holder.localPosition = localPos;
        holder.localRotation = Quaternion.Euler(0f, yawDegrees, 0f);
        bool placed = false;
        if (boltModel != null)
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(boltModel);
            instance.name = "CrossbowBolt_Real";
            instance.transform.SetParent(holder, false);
            StripColliders(instance);
            placed = FitModel(instance.transform, holder, 0.42f, true);
            if (!placed) UnityEngine.Object.DestroyImmediate(instance);
            else foreach (Renderer r in instance.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
        }
        if (!placed)
        {
            real = false;
            Prim(PrimitiveType.Cylinder, holder, "BoltShaft", new Vector3(0f, 0.012f, 0f), new Vector3(0.016f, 0.2f, 0.016f), m.BoltWood, false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Prim(PrimitiveType.Cylinder, holder, "BoltTip", new Vector3(0f, 0.012f, 0.22f), new Vector3(0.018f, 0.03f, 0.018f), m.BoltTip, false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }
    }

    // Scales a model (a child of frame) so its longest side is targetLongest and sits its base centre on the frame origin.
    // With layFlat the longest side is turned to run along the frame's Z axis. All maths is in the frame's local space.
    private static bool FitModel(Transform model, Transform frame, float targetLongest, bool layFlat)
    {
        Bounds b;
        if (!TryBoundsIn(model, frame, out b)) return false;
        if (layFlat)
        {
            if (b.size.y >= b.size.x && b.size.y >= b.size.z) model.localRotation = Quaternion.Euler(90f, 0f, 0f) * model.localRotation;
            else if (b.size.x > b.size.z) model.localRotation = Quaternion.Euler(0f, 90f, 0f) * model.localRotation;
            TryBoundsIn(model, frame, out b);
        }
        float longest = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
        if (longest < 1e-4f) return false;
        model.localScale *= targetLongest / longest;
        TryBoundsIn(model, frame, out b);
        model.localPosition -= new Vector3(b.center.x, b.min.y, b.center.z);
        return true;
    }

    // Mesh bounds of everything under root, measured in frame's local space (model must be a direct child of frame).
    private static bool TryBoundsIn(Transform root, Transform frame, out Bounds bounds)
    {
        bounds = new Bounds(Vector3.zero, Vector3.zero);
        bool any = false;
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
        {
            Mesh mesh = null;
            MeshFilter filter = r.GetComponent<MeshFilter>();
            if (filter != null) mesh = filter.sharedMesh;
            SkinnedMeshRenderer skinned = r as SkinnedMeshRenderer;
            if (skinned != null) mesh = skinned.sharedMesh;
            if (mesh == null) continue;
            Bounds mb = mesh.bounds;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                Vector3 local = frame.InverseTransformPoint(r.transform.TransformPoint(corner));
                if (!any) { bounds = new Bounds(local, Vector3.zero); any = true; }
                else bounds.Encapsulate(local);
            }
        }
        return any;
    }

    private static void StripColliders(GameObject root)
    {
        foreach (Collider c in root.GetComponentsInChildren<Collider>(true))
            UnityEngine.Object.DestroyImmediate(c);
        foreach (Light l in root.GetComponentsInChildren<Light>(true))
            l.enabled = false;
    }

    private static GameObject EnsureBatteryFbx()
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(BatteryFbxPath);
        if (existing != null) return existing;
        if (!File.Exists(BatteryZipPath)) { Debug.LogWarning("[Act5] Missing " + BatteryZipPath + "; using a primitive battery."); return null; }
        try
        {
            using (ZipArchive archive = ZipFile.OpenRead(BatteryZipPath))
            {
                ZipArchiveEntry entry = archive.Entries.FirstOrDefault(e => e.FullName.EndsWith("Battery.fbx", StringComparison.OrdinalIgnoreCase));
                if (entry == null) { Debug.LogWarning("[Act5] Battery.fbx not found in " + BatteryZipPath); return null; }
                entry.ExtractToFile(BatteryFbxPath, false);
            }
            AssetDatabase.ImportAsset(BatteryFbxPath, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<GameObject>(BatteryFbxPath);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Act5] Could not unpack Battery.fbx: " + e.Message);
            return null;
        }
    }

    private static List<string> FindOtherPowerBatteries(Transform act5Root)
    {
        List<string> found = new List<string>();
        foreach (BatteryCarry carry in UnityEngine.Object.FindObjectsByType<BatteryCarry>(FindObjectsInactive.Include))
            if (carry != null && !carry.transform.IsChildOf(act5Root) && carry.gameObject.scene.IsValid())
                found.Add(PathOf(carry.transform) + " (BatteryCarry)");
        foreach (PickupItem pickup in UnityEngine.Object.FindObjectsByType<PickupItem>(FindObjectsInactive.Include))
            if (pickup != null && pickup.ItemName == BatteryCarry.ItemName && !pickup.transform.IsChildOf(act5Root) && pickup.gameObject.scene.IsValid())
                found.Add(PathOf(pickup.transform) + " (PickupItem)");
        return found;
    }

    private static Transform FindCourtMarker()
    {
        Transform act6 = GameObject.Find("IslandActs/Act6")?.transform;
        if (act6 == null) return null;
        foreach (Transform t in act6.GetComponentsInChildren<Transform>(true))
            if (t.name.IndexOf("Court", StringComparison.OrdinalIgnoreCase) >= 0) return t;
        return null;
    }

    // ---------------------------------------------------------------- Materials and textures

    private static Mats CreateMaterials()
    {
        Mats m = new Mats();
        m.ConcreteDark = Lit("Act5ConcreteDark", new Color(0.19f, 0.19f, 0.18f), 0.1f);
        m.Earth = Lit("Act5Earth", new Color(0.31f, 0.28f, 0.18f), 0.05f);
        m.Olive = Lit("Act5ClutterOlive", new Color(0.29f, 0.31f, 0.21f), 0.2f);
        m.Brown = Lit("Act5ClutterBrown", new Color(0.33f, 0.26f, 0.19f), 0.15f);
        m.Grey = Lit("Act5ClutterGrey", new Color(0.33f, 0.33f, 0.32f), 0.25f);
        m.MetalDark = Lit("Act5MetalDark", new Color(0.12f, 0.13f, 0.13f), 0.45f);
        m.Sandbag = Lit("Act5Sandbag", new Color(0.42f, 0.38f, 0.29f), 0.05f);
        m.CrateLid = Lit("Act5CrateLid", new Color(0.58f, 0.5f, 0.36f), 0.15f);
        m.Shelf = Lit("Act5ShelfMetal", new Color(0.22f, 0.23f, 0.22f), 0.35f);
        m.LampGlass = Emissive("Act5LampGlass", new Color(0.4f, 0.3f, 0.2f), BulkheadColor, 2.5f);
        m.DoorLamp = Emissive("Act5DoorLamp", new Color(0.35f, 0.33f, 0.3f), new Color(1f, 0.88f, 0.7f), 1.6f);
        m.Indicator = Emissive("Act5BatteryIndicator", new Color(0.05f, 0.08f, 0.09f), HintColor, 1.5f);
        m.BatteryFallback = Lit("Act5BatteryFallback", new Color(0.15f, 0.15f, 0.16f), 0.4f);
        m.BoltWood = Lit("Act5BoltWood", new Color(0.36f, 0.25f, 0.14f), 0.2f);
        m.BoltTip = Lit("Act5BoltTip", new Color(0.55f, 0.56f, 0.58f), 0.6f);
        m.Battery = BatteryMaterial();
        m.Dust = DustMaterial();
        return m;
    }

    private static Material LoadOrCreate(string name, Shader shader)
    {
        string path = MaterialFolder + "/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(material, path);
        }
        else if (material.shader != shader)
        {
            material.shader = shader;
        }
        return material;
    }

    private static Shader LitShader() => Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

    private static Material Lit(string name, Color color, float smoothness)
    {
        Material material = LoadOrCreate(name, LitShader());
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color); else material.color = color;
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Material Emissive(string name, Color baseColor, Color emission, float intensity)
    {
        Material material = Lit(name, baseColor, 0.3f);
        material.EnableKeyword("_EMISSION");
        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        if (material.HasProperty("_EmissionColor")) material.SetColor("_EmissionColor", emission * intensity);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Material Concrete(Vector3 scale)
    {
        float[] dims = { Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z) };
        Array.Sort(dims);
        int tx = Mathf.Clamp(Mathf.RoundToInt(dims[2] / 2f), 1, 8);
        int ty = Mathf.Clamp(Mathf.RoundToInt(dims[1] / 2f), 1, 8);
        string key = "Act5Concrete_" + tx + "x" + ty;
        Material cached;
        if (ConcreteCache.TryGetValue(key, out cached)) return cached;
        Material material = Lit(key, ConcreteColor, 0.12f);
        if (_concreteNoise != null && material.HasProperty("_BaseMap"))
        {
            material.SetTexture("_BaseMap", _concreteNoise);
            material.SetTextureScale("_BaseMap", new Vector2(tx, ty));
        }
        EditorUtility.SetDirty(material);
        ConcreteCache[key] = material;
        return material;
    }

    private static Material BatteryMaterial()
    {
        Material material = Lit("Act5Battery", Color.white, 1f);
        Texture2D albedo = ConfigureTexture(BatteryAlbedoPath, false, false);
        Texture2D metallic = ConfigureTexture(BatteryMetallicPath, false, true);
        Texture2D normal = ConfigureTexture(BatteryNormalPath, true, true);
        if (albedo != null && material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", albedo);
        if (metallic != null && material.HasProperty("_MetallicGlossMap"))
        {
            material.SetTexture("_MetallicGlossMap", metallic);
            material.SetFloat("_Metallic", 1f);
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
        }
        if (normal != null && material.HasProperty("_BumpMap"))
        {
            material.SetTexture("_BumpMap", normal);
            material.EnableKeyword("_NORMALMAP");
        }
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Material DustMaterial()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
        Material material = LoadOrCreate("Act5DustMote", shader);
        Texture2D dot = EnsureNoiseTexture(DustTexturePath, 32, true);
        if (dot != null && material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", dot);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", new Color(1f, 0.96f, 0.88f, 0.5f));
        if (material.HasProperty("_Surface"))
        {
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
        }
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Texture2D ConfigureTexture(string path, bool normalMap, bool linear)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return null;
        bool changed = false;
        if (normalMap && importer.textureType != TextureImporterType.NormalMap) { importer.textureType = TextureImporterType.NormalMap; changed = true; }
        if (!normalMap && linear && importer.sRGBTexture) { importer.sRGBTexture = false; changed = true; }
        if (importer.maxTextureSize > 2048) { importer.maxTextureSize = 2048; changed = true; }
        if (changed) importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    // Generates a small tileable grey noise (concrete) or a soft dot (dust) once; later builds reuse the file.
    private static Texture2D EnsureNoiseTexture(string path, int size, bool softDot)
    {
        Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (existing != null) return existing;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        System.Random rng = new System.Random(5);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Color c;
                if (softDot)
                {
                    float dx = (x + 0.5f) / size - 0.5f, dy = (y + 0.5f) / size - 0.5f;
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) * 2f);
                    c = new Color(1f, 1f, 1f, a * a);
                }
                else
                {
                    float n = 0.6f * TileablePerlin(x, y, size, 0.035f) + 0.4f * TileablePerlin(x, y, size, 0.14f);
                    float v = 0.8f + 0.2f * n + ((float)rng.NextDouble() - 0.5f) * 0.06f;
                    c = new Color(v, v, v * 0.98f, 1f);
                }
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            importer.wrapMode = softDot ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            importer.maxTextureSize = size;
            importer.alphaIsTransparency = softDot;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static float TileablePerlin(int x, int y, int size, float scale)
    {
        float w = size;
        float fx = x, fy = y;
        float a = Mathf.PerlinNoise((fx + 1000f) * scale, (fy + 1000f) * scale);
        float b = Mathf.PerlinNoise((fx - w + 1000f) * scale, (fy + 1000f) * scale);
        float c = Mathf.PerlinNoise((fx - w + 1000f) * scale, (fy - w + 1000f) * scale);
        float d = Mathf.PerlinNoise((fx + 1000f) * scale, (fy - w + 1000f) * scale);
        return (a * (w - fx) * (w - fy) + b * fx * (w - fy) + c * fx * fy + d * (w - fx) * fy) / (w * w);
    }

    // ---------------------------------------------------------------- Small helpers

    private static void ConfigureZone(ZoneActivator activator, Transform center, GameObject content)
    {
        SerializedObject so = new SerializedObject(activator);
        so.FindProperty("checkInterval").floatValue = 0.1f;
        SerializedProperty zones = so.FindProperty("zones"); zones.arraySize = 1;
        SerializedProperty zone = zones.GetArrayElementAtIndex(0);
        zone.FindPropertyRelative("name").stringValue = "Act5";
        zone.FindPropertyRelative("center").objectReferenceValue = center;
        zone.FindPropertyRelative("target").objectReferenceValue = content;
        zone.FindPropertyRelative("mode").enumValueIndex = (int)ZoneActivator.ZoneMode.StoryLocked;
        zone.FindPropertyRelative("storyUnlocked").boolValue = false;
        zone.FindPropertyRelative("activateRadius").floatValue = 500f;
        zone.FindPropertyRelative("deactivateRadius").floatValue = 550f;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Set(UnityEngine.Object target, string field, UnityEngine.Object value)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty property = so.FindProperty(field);
        if (property != null) { property.objectReferenceValue = value; so.ApplyModifiedPropertiesWithoutUndo(); }
        else Debug.LogError("[Act5] Missing field " + field + " on " + target);
    }

    private static Transform Group(Transform parent, string name)
    {
        Transform t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }

    private static Transform Marker(Transform parent, string name, Vector3 worldPosition)
    {
        Transform marker = new GameObject(name).transform;
        marker.SetParent(parent, false);
        marker.position = worldPosition;
        return marker;
    }

    private static GameObject ConcreteCube(Transform parent, string name, Vector3 localPos, Vector3 scale, bool collider)
    {
        return Prim(PrimitiveType.Cube, parent, name, localPos, scale, Concrete(scale), collider);
    }

    private static GameObject Crate(Transform parent, string name, Vector3 baseLocalPos, Vector3 size, Material material, bool collider = false)
    {
        return Prim(PrimitiveType.Cube, parent, name, baseLocalPos + new Vector3(0f, size.y * 0.5f, 0f), size, material, collider);
    }

    private static GameObject Prim(PrimitiveType type, Transform parent, string name, Vector3 localPos, Vector3 scale, Material material, bool collider)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        Renderer renderer = go.GetComponent<Renderer>();
        if (renderer != null) { renderer.sharedMaterial = material; renderer.shadowCastingMode = ShadowCastingMode.On; renderer.receiveShadows = true; }
        if (!collider)
        {
            Collider existing = go.GetComponent<Collider>();
            if (existing != null) UnityEngine.Object.DestroyImmediate(existing);
        }
        return go;
    }

    private static Light PointLight(Transform parent, string name, Vector3 localPos, Color color, float intensity, float range, LightShadows shadows)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        Light light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        light.shadows = shadows;
        return light;
    }

    private static float GroundY(Terrain terrain, Vector3 world)
    {
        return terrain.SampleHeight(world) + terrain.transform.position.y;
    }

    private static int CountTriangles(Transform root)
    {
        int triangles = 0;
        foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
            triangles += MeshTriangles(filter.sharedMesh);
        foreach (SkinnedMeshRenderer smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            triangles += MeshTriangles(smr.sharedMesh);
        return triangles;
    }

    private static int MeshTriangles(Mesh mesh)
    {
        if (mesh == null) return 0;
        long indices = 0;
        for (int i = 0; i < mesh.subMeshCount; i++) indices += mesh.GetIndexCount(i);
        return (int)(indices / 3);
    }

    private static string PathOf(Transform t)
    {
        string path = t.name;
        while (t.parent != null) { t = t.parent; path = t.name + "/" + path; }
        return path;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int slash = path.LastIndexOf('/');
        string parent = path.Substring(0, slash), name = path.Substring(slash + 1);
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }
}
