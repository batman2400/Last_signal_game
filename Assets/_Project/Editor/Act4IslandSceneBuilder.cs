using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class Act4IslandSceneBuilder
{
    private const string ScenePath = "Assets/_Project/Scenes/Island_Act1.unity";
    private const string UniversityPrefabPath = "Assets/_Project/Prefabs/Act2/University/PF_University.prefab";
    private const string RackPath = "Assets/_Project/Art/Act4/open-network-rack.glb";
    private const string SwitchPath = "Assets/_Project/Art/Act4/network-switch.glb";
    private const string CablePath = "Assets/_Project/Art/models/power-cable/source/PowerCable_LOD.obj";
    private const string RadioPath = "Assets/_Project/Art/models/military-radio/source/SM_Radio.fbx";
    private const float UniversityX = 1000f, UniversityZ = 1350f;
    private const float RawlinsX = 1200f, RawlinsZ = 900f;

    [MenuItem("LastSignal/Build Act 4 on Island")]
    public static void Build()
    {
        if (EditorApplication.isPlaying) { Debug.LogError("Exit Play Mode before building Act 4 on Island."); return; }
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null) { Debug.LogError("Build Act 1 on Island first."); return; }
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Terrain terrain = UnityEngine.Object.FindAnyObjectByType<Terrain>();
        if (terrain == null) { Debug.LogError("Act 4 Island builder could not find Terrain."); return; }

        Transform islandActs = GameObject.Find("IslandActs")?.transform;
        if (islandActs == null) islandActs = new GameObject("IslandActs").transform;
        Transform old = islandActs.Find("Act4");
        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);

        Transform root = new GameObject("Act4").transform;
        root.SetParent(islandActs, false);
        float groundY = terrain.SampleHeight(new Vector3(UniversityX, 0f, UniversityZ)) + terrain.transform.position.y;
        Transform university = Marker(root, "UniversityAnchor", UniversityX, groundY, UniversityZ);
        Transform rawlins = Marker(root, "Valley_ArmyCamp", RawlinsX,
            terrain.SampleHeight(new Vector3(RawlinsX, 0f, RawlinsZ)) + terrain.transform.position.y, RawlinsZ);
        Transform center = Marker(root, "ZoneCenter", UniversityX, groundY, UniversityZ);
        Transform content = new GameObject("Content").transform;
        content.SetParent(root, false);
        EnsureFolder("Assets/_Project/Materials/Act4Island");
        Material concrete = MaterialAsset("Act4IslandConcrete", new Color(0.27f, 0.28f, 0.27f));
        Material wall = MaterialAsset("Act4IslandWall", new Color(0.32f, 0.34f, 0.34f));
        Material trim = MaterialAsset("Act4IslandTrim", new Color(0.09f, 0.11f, 0.12f));
        Material metal = MaterialAsset("Act4IslandMetal", new Color(0.13f, 0.16f, 0.17f));

        GameObject pad = Cube(content, "FlatUniversityPad", new Vector3(UniversityX, groundY + 0.35f, UniversityZ),
            new Vector3(78f, 0.7f, 110f), concrete, true);
        pad.isStatic = true;
        Transform buildingRoot = new GameObject("UniversityBuilding").transform;
        buildingRoot.SetParent(content, true);
        buildingRoot.position = new Vector3(UniversityX, groundY + 0.72f, UniversityZ);
        GameObject universityPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(UniversityPrefabPath);
        bool realUniversity = universityPrefab != null;
        if (realUniversity)
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(universityPrefab);
            instance.name = "PF_University_Real";
            instance.transform.SetParent(buildingRoot, false);
            instance.isStatic = true;
            foreach (Transform child in instance.GetComponentsInChildren<Transform>(true)) child.gameObject.isStatic = true;
            foreach (MeshCollider meshCollider in instance.GetComponentsInChildren<MeshCollider>(true))
                UnityEngine.Object.DestroyImmediate(meshCollider);
            foreach (Light light in instance.GetComponentsInChildren<Light>(true)) light.enabled = false;
        }
        else
        {
            BuildFallbackBuilding(buildingRoot, wall, concrete);
        }

        // A compact, dark lab room gives the island approach a guaranteed interior space.
        Transform room = new GameObject("InteriorLab").transform;
        room.SetParent(buildingRoot, false);
        room.localPosition = new Vector3(0f, 0f, -38f);
        Cube(room, "LabFloor", Vector3.zero, new Vector3(12f, 0.35f, 12f), concrete, true, true);
        Cube(room, "LabCeiling", new Vector3(0f, 4f, 0f), new Vector3(12f, 0.35f, 12f), trim, true, true);
        Cube(room, "LabBackWall", new Vector3(0f, 2f, 5.9f), new Vector3(12f, 4f, 0.25f), wall, true, true);
        Cube(room, "LabLeftWall", new Vector3(-5.9f, 2f, 0f), new Vector3(0.25f, 4f, 12f), wall, true, true);
        Cube(room, "LabRightWall", new Vector3(5.9f, 2f, 0f), new Vector3(0.25f, 4f, 12f), wall, true, true);
        // Two front segments leave a clear, 2.2 m wide walk-through aligned with the door.
        Cube(room, "LabFrontWallL", new Vector3(-3.65f, 2f, -5.9f), new Vector3(4.5f, 4f, 0.25f), wall, true, true);
        Cube(room, "LabFrontWallR", new Vector3(3.65f, 2f, -5.9f), new Vector3(4.5f, 4f, 0.25f), wall, true, true);

        Transform door = new GameObject("UniversityFrontDoor").transform;
        door.SetParent(buildingRoot, false);
        door.localPosition = new Vector3(0f, 1.45f, -43.7f);
        GameObject doorVisual = Cube(door, "DoorLeaf", Vector3.zero, new Vector3(2.8f, 2.9f, 0.25f), trim, true, true);
        doorVisual.GetComponent<BoxCollider>().center = new Vector3(0f, 0f, 0f);
        Act4IslandInteractable doorInteraction = doorVisual.AddComponent<Act4IslandInteractable>();
        ConfigureInteractable(doorInteraction, Act4IslandInteractable.TargetKind.Door, "E  Inspect locked door");

        Transform powerBox = new GameObject("PowerBox").transform;
        powerBox.SetParent(buildingRoot, false);
        powerBox.localPosition = new Vector3(-3.1f, 1.15f, -44.3f);
        GameObject powerBoxVisual = Cube(powerBox, "PowerBoxFallback", Vector3.zero, new Vector3(0.8f, 1.35f, 0.42f), metal, true, true);
        Act4IslandInteractable powerInteraction = powerBoxVisual.AddComponent<Act4IslandInteractable>();
        ConfigureInteractable(powerInteraction, Act4IslandInteractable.TargetKind.PowerBox, "E  Inspect power box");
        Cube(powerBox, "PowerBoxDoor", new Vector3(0f, 0f, -0.23f), new Vector3(0.62f, 1.05f, 0.04f), trim, true, true);

        BuildCourtyard(content, UniversityX, groundY, UniversityZ, wall, concrete);
        GameObject rackAsset = AssetDatabase.LoadAssetAtPath<GameObject>(RackPath);
        bool realRack = rackAsset != null;
        Transform rack = PlaceAssetOrPrimitive(rackAsset, "ServerRack", room, new Vector3(-3.1f, 0.25f, 1.5f),
            new Vector3(0.8f, 1.7f, 0.8f), metal, ref realRack);
        rack.gameObject.isStatic = true;
        GameObject switchAsset = AssetDatabase.LoadAssetAtPath<GameObject>(SwitchPath);
        bool realSwitch = switchAsset != null;
        PlaceAssetOrPrimitive(switchAsset, "NetworkSwitch", rack, new Vector3(0f, 0.45f, -0.15f),
            new Vector3(0.55f, 0.14f, 0.42f), metal, ref realSwitch);
        GameObject cableAsset = AssetDatabase.LoadAssetAtPath<GameObject>(CablePath);
        bool realCable = cableAsset != null;
        PlaceAssetOrPrimitive(cableAsset, "PowerCable", room, new Vector3(2.8f, 0.2f, 1.5f),
            new Vector3(0.5f, 0.5f, 0.5f), metal, ref realCable);
        GameObject radioAsset = AssetDatabase.LoadAssetAtPath<GameObject>(RadioPath);
        bool realRadio = radioAsset != null;
        PlaceAssetOrPrimitive(radioAsset, "LabRadio", room, new Vector3(2.5f, 0.45f, -1f),
            new Vector3(0.5f, 0.5f, 0.5f), metal, ref realRadio);

        Act4IslandFlowManager flow = root.gameObject.AddComponent<Act4IslandFlowManager>();
        Set(flow, "zoneActivator", root.gameObject.AddComponent<ZoneActivator>());
        Set(flow, "universityAnchor", university);
        Set(flow, "doorTarget", doorVisual.transform);
        Set(flow, "powerBoxTarget", powerBoxVisual.transform);
        Set(flow, "rawlinsTarget", rawlins);
        Set(flow, "map", UnityEngine.Object.FindAnyObjectByType<MapUI>(FindObjectsInactive.Include));
        GameObject player = GameObject.Find("FPP_Player");
        if (player != null) Set(flow, "player", player.transform);
        SetAssetStatus(flow, realUniversity, realRack, realSwitch, realCable, realRadio);
        ConfigureZone(flow.GetComponent<ZoneActivator>(), center, content.gameObject);
        foreach (Act4IslandInteractable interactable in root.GetComponentsInChildren<Act4IslandInteractable>(true))
            Set(interactable, "flow", flow);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log($"Built IslandActs/Act4 at UniversityAnchor (1000,1350). Real: university prefab={realUniversity}, server rack={realRack}, network switch={realSwitch}, cable={realCable}, radio={realRadio}. Power box and courtyard use primitive fallbacks.");
    }

    [MenuItem("LastSignal/Force Start Act 4")]
    public static void ForceStart()
    {
        GameStateManager state = UnityEngine.Object.FindAnyObjectByType<GameStateManager>();
        Act4IslandFlowManager flow = UnityEngine.Object.FindAnyObjectByType<Act4IslandFlowManager>(FindObjectsInactive.Include);
        if (state == null || flow == null) { Debug.LogError("Enter Play Mode in Island_Act1 after building Act 4, then force start."); return; }
        state.MarkAct3Done();
        flow.ForceUnlockAct4();
        Debug.Log("Act 4 University zone unlocked for testing.");
    }

    [MenuItem("LastSignal/Act 4 Audit")]
    public static void Audit()
    {
        Transform root = GameObject.Find("IslandActs/Act4")?.transform;
        if (root == null) { Debug.LogError("[Act4Audit] IslandActs/Act4 missing."); return; }
        Act4IslandFlowManager flow = root.GetComponent<Act4IslandFlowManager>();
        ZoneActivator zone = root.GetComponent<ZoneActivator>();
        Transform building = root.Find("Content/UniversityBuilding");
        Transform room = root.Find("Content/UniversityBuilding/InteriorLab");
        Transform door = root.Find("Content/UniversityBuilding/UniversityFrontDoor/DoorLeaf");
        Transform power = root.Find("Content/UniversityBuilding/PowerBox/PowerBoxFallback");
        BoxCollider doorCollider = door != null ? door.GetComponent<BoxCollider>() : null;
        Act4IslandInteractable doorInteraction = door != null ? door.GetComponent<Act4IslandInteractable>() : null;
        Act4IslandInteractable powerInteraction = power != null ? power.GetComponent<Act4IslandInteractable>() : null;
        SerializedObject zoneSerialized = zone != null ? new SerializedObject(zone) : null;
        SerializedProperty zones = zoneSerialized != null ? zoneSerialized.FindProperty("zones") : null;
        bool storyLocked = zones != null && zones.arraySize > 0 && !zones.GetArrayElementAtIndex(0).FindPropertyRelative("storyUnlocked").boolValue;
        Terrain terrain = UnityEngine.Object.FindAnyObjectByType<Terrain>();
        Transform anchor = root.Find("UniversityAnchor");
        bool markerHeight = anchor != null && terrain != null
            && anchor.position.y >= terrain.SampleHeight(anchor.position) + terrain.transform.position.y - 0.05f;
        Transform batteryMarker = root.Find("Valley_ArmyCamp");
        bool batteryMarkerHeight = batteryMarker != null && terrain != null
            && batteryMarker.position.y >= terrain.SampleHeight(batteryMarker.position) + terrain.transform.position.y - 0.05f;
        // Test the reachable interaction stance immediately outside the locked door.
        Vector3 opening = room != null ? room.TransformPoint(new Vector3(0f, -0.3f, -7.1f)) : Vector3.zero;
        bool openingBlocked = Physics.CheckCapsule(opening + Vector3.up * 0.85f, opening + Vector3.up * 1.65f, 0.35f);
        int triangles = 0;
        if (building != null)
            foreach (MeshFilter filter in building.GetComponentsInChildren<MeshFilter>(true))
                if (filter.sharedMesh != null) triangles += filter.sharedMesh.triangles.Length / 3;
        Debug.Log($"[Act4Audit] building={(building != null)} doorCollider={(doorCollider != null)} doorInteract={(doorInteraction != null)} powerBox={(power != null)} powerInteract={(powerInteraction != null)} zoneStoryLocked={storyLocked} universityMarkerHeightValid={markerHeight} batteryMarkerHeightValid={batteryMarkerHeight} openingBlocked={openingBlocked} triangleCount={triangles} phase={(flow != null ? flow.CurrentPhaseName : "missing")} realUniversity={(flow != null && flow.UsedRealUniversity)} realRack={(flow != null && flow.UsedRealRack)} realSwitch={(flow != null && flow.UsedRealSwitch)} realCable={(flow != null && flow.UsedRealCable)} realRadio={(flow != null && flow.UsedRealRadio)} door=FALLBACK powerBox=FALLBACK interior=FALLBACK courtyard=FALLBACK");
    }

    private static void BuildFallbackBuilding(Transform parent, Material wall, Material concrete)
    {
        Cube(parent, "FallbackBuildingFloor", new Vector3(0f, 0.2f, 0f), new Vector3(38f, 0.4f, 40f), concrete, true, true);
        Cube(parent, "FallbackBuildingRoof", new Vector3(0f, 8f, 0f), new Vector3(38f, 0.5f, 40f), wall, true, true);
        Cube(parent, "FallbackBuildingNorth", new Vector3(0f, 4f, 19.7f), new Vector3(38f, 8f, 0.6f), wall, true, true);
        Cube(parent, "FallbackBuildingSouthLeft", new Vector3(-11f, 4f, -19.7f), new Vector3(16f, 8f, 0.6f), wall, true, true);
        Cube(parent, "FallbackBuildingSouthRight", new Vector3(11f, 4f, -19.7f), new Vector3(16f, 8f, 0.6f), wall, true, true);
        Cube(parent, "FallbackBuildingEast", new Vector3(18.7f, 4f, 0f), new Vector3(0.6f, 8f, 40f), wall, true, true);
        Cube(parent, "FallbackBuildingWest", new Vector3(-18.7f, 4f, 0f), new Vector3(0.6f, 8f, 40f), wall, true, true);
    }

    private static void BuildCourtyard(Transform parent, float x, float y, float z, Material wall, Material concrete)
    {
        Cube(parent, "CourtyardPath", new Vector3(x, y + 0.74f, z - 24f), new Vector3(14f, 0.18f, 24f), concrete, true);
        Cube(parent, "CourtyardWallLeft", new Vector3(x - 29f, y + 1.6f, z - 7f), new Vector3(0.6f, 3.2f, 30f), wall, true, true);
        Cube(parent, "CourtyardWallRight", new Vector3(x + 29f, y + 1.6f, z - 7f), new Vector3(0.6f, 3.2f, 30f), wall, true, true);
    }

    private static Transform PlaceAssetOrPrimitive(GameObject asset, string name, Transform parent, Vector3 localPosition,
        Vector3 fallbackScale, Material fallbackMaterial, ref bool isReal)
    {
        Transform result;
        if (asset != null)
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            instance.name = name + "_Real";
            instance.transform.SetParent(parent, false);
            instance.transform.localPosition = localPosition;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = fallbackScale;
            foreach (Transform child in instance.GetComponentsInChildren<Transform>(true)) child.gameObject.isStatic = true;
            foreach (MeshCollider meshCollider in instance.GetComponentsInChildren<MeshCollider>(true))
                UnityEngine.Object.DestroyImmediate(meshCollider);
            result = instance.transform;
        }
        else
        {
            isReal = false;
            GameObject fallback = Cube(parent, name + "_Fallback", localPosition, fallbackScale, fallbackMaterial, true, true);
            result = fallback.transform;
        }
        return result;
    }

    private static void ConfigureZone(ZoneActivator activator, Transform center, GameObject content)
    {
        SerializedObject so = new SerializedObject(activator);
        so.FindProperty("checkInterval").floatValue = 0.1f;
        SerializedProperty zones = so.FindProperty("zones"); zones.arraySize = 1;
        SerializedProperty zone = zones.GetArrayElementAtIndex(0);
        zone.FindPropertyRelative("name").stringValue = "Act4";
        zone.FindPropertyRelative("center").objectReferenceValue = center;
        zone.FindPropertyRelative("target").objectReferenceValue = content;
        zone.FindPropertyRelative("mode").enumValueIndex = (int)ZoneActivator.ZoneMode.StoryLocked;
        zone.FindPropertyRelative("storyUnlocked").boolValue = false;
        zone.FindPropertyRelative("activateRadius").floatValue = 500f;
        zone.FindPropertyRelative("deactivateRadius").floatValue = 550f;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetAssetStatus(Act4IslandFlowManager flow, bool university, bool rack, bool networkSwitch, bool cable, bool radio)
    {
        SerializedObject so = new SerializedObject(flow);
        so.FindProperty("usedRealUniversity").boolValue = university;
        so.FindProperty("usedRealRack").boolValue = rack;
        so.FindProperty("usedRealSwitch").boolValue = networkSwitch;
        so.FindProperty("usedRealCable").boolValue = cable;
        so.FindProperty("usedRealRadio").boolValue = radio;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void ConfigureInteractable(Act4IslandInteractable target, Act4IslandInteractable.TargetKind kind, string prompt)
    {
        SerializedObject so = new SerializedObject(target);
        so.FindProperty("targetKind").enumValueIndex = (int)kind;
        so.FindProperty("prompt").stringValue = prompt;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Set(UnityEngine.Object target, string field, UnityEngine.Object value)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty property = so.FindProperty(field);
        if (property != null) { property.objectReferenceValue = value; so.ApplyModifiedPropertiesWithoutUndo(); }
    }

    private static GameObject Cube(Transform parent, string name, Vector3 position, Vector3 scale, Material material, bool collider, bool local = false)
    {
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name;
        cube.transform.SetParent(parent, local);
        if (local) { cube.transform.localPosition = position; cube.transform.localScale = scale; }
        else { cube.transform.position = position; cube.transform.localScale = scale; }
        Renderer renderer = cube.GetComponent<Renderer>();
        if (renderer != null) { renderer.sharedMaterial = material; renderer.shadowCastingMode = ShadowCastingMode.On; renderer.receiveShadows = true; }
        if (!collider)
        {
            Collider existing = cube.GetComponent<Collider>();
            if (existing != null) UnityEngine.Object.DestroyImmediate(existing);
        }
        cube.isStatic = true;
        return cube;
    }

    private static Transform Marker(Transform parent, string name, float x, float y, float z)
    {
        Transform marker = new GameObject(name).transform;
        marker.SetParent(parent, false);
        marker.position = new Vector3(x, y, z);
        return marker;
    }

    private static Material MaterialAsset(string name, Color color)
    {
        string path = "Assets/_Project/Materials/Act4Island/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            material = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(material, path);
        }
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color); else material.color = color;
        return material;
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
