using System;
using System.Collections.Generic;
using StarterAssets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public static class Act3IslandSceneBuilder
{
    private const string ScenePath = "Assets/_Project/Scenes/Island_Act1.unity";
    private const string RootPath = "Assets/_Project/Prefabs/Act3/PF_Item_RawMeat.prefab";
    private const string TexturePath = "Assets/_Project/Art/Act3/boar-realistic-3d-model-demo-free/textures/Boar_M_BC.png";
    private const string BoarArchivePath = "Assets/_Project/Art/Act3/boar-realistic-3d-model-demo-free/source/source.zip";
    private const string BoarModelPath = "Assets/_Project/Art/Act3/boar-realistic-3d-model-demo-free/source/BOAR_DEMO.fbx";
    private const float BoarRootHeight = 0.7f;
    private const float BoarModelLength = 1.95f;
    private const string BonfireModelPath = "Assets/_Project/Art/Act3/bonfire/source/bonfire_01.fbx";
    private const float ClearingX = 930f, ClearingZ = 1185f;
    private const float CaveX = 1566f, CaveZ = 1560f;
    private const float UniversityX = 1000f, UniversityZ = 1350f;

    [MenuItem("LastSignal/Build Act 3 on Island")]
    public static void Build()
    {
        if (EditorApplication.isPlaying) { Debug.LogError("Exit Play Mode before building Act 3 on Island."); return; }
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null) { Debug.LogError("Build Act 1 on Island first."); return; }
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Terrain terrain = UnityEngine.Object.FindAnyObjectByType<Terrain>();
        if (terrain == null) { Debug.LogError("Act 3 Island builder could not find Terrain."); return; }
        Transform islandActs = GameObject.Find("IslandActs")?.transform;
        if (islandActs == null) islandActs = new GameObject("IslandActs").transform;
        Transform old = islandActs.Find("Act3");
        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
        EnsureFolder("Assets/_Project/Prefabs/Act3");
        GameObject rawMeatPrefab = BuildRawMeatPrefab();
        Transform root = new GameObject("Act3").transform;
        root.SetParent(islandActs, false);
        Transform clearing = Marker(root, "BearClearing", terrain, ClearingX, ClearingZ);
        Transform cave = Marker(root, "CaveEntrance", terrain, CaveX, CaveZ);
        Transform university = Marker(root, "UniversityAnchor", terrain, UniversityX, UniversityZ);
        Vector3 zoneCenter = (clearing.position + cave.position) * 0.5f;
        zoneCenter.y = terrain.SampleHeight(zoneCenter) + terrain.transform.position.y;
        Transform zoneCenterTransform = new GameObject("ZoneCenter").transform;
        zoneCenterTransform.SetParent(root, false); zoneCenterTransform.position = zoneCenter;
        Transform content = new GameObject("Content").transform;
        content.SetParent(root, false);

        Material brown = MaterialAsset("Act3BoarBrown", new Color(0.19f, 0.085f, 0.035f));
        Material dark = MaterialAsset("Act3CaveDark", new Color(0.055f, 0.05f, 0.045f));
        Material stone = MaterialAsset("Act3CaveStone", new Color(0.16f, 0.15f, 0.14f));
        Material log = MaterialAsset("Act3Firewood", new Color(0.22f, 0.12f, 0.055f));
        Material iron = MaterialAsset("Act3FireIron", new Color(0.12f, 0.12f, 0.12f));
        Texture2D boarTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
        if (boarTexture != null) brown.SetTexture("_BaseMap", boarTexture);

        Transform[] waypoints = BuildWaypoints(content, terrain, clearing.position);
        Transform boar = BuildBoar(content, clearing.position, brown, iron, waypoints, rawMeatPrefab);
        Transform meatDropPoint = new GameObject("RawMeatDropPoint").transform;
        meatDropPoint.SetParent(content, false); meatDropPoint.position = clearing.position + Vector3.up * 0.12f;
        BoarAI boarAI = boar.GetComponent<BoarAI>(); boarAI.SetRawMeatDropPoint(meatDropPoint);

        Transform caveRoot = BuildCave(content, cave.position, clearing.position, terrain, stone, dark, out BoxCollider caveZone);
        Transform bonfireTarget = BuildBonfire(caveRoot, log, iron);
        BonfireSpot bonfireSpot = bonfireTarget.GetComponent<BonfireSpot>();

        Act3IslandFlowManager flow = root.gameObject.AddComponent<Act3IslandFlowManager>();
        Set(flow, "clearing", clearing); Set(flow, "boar", boar); Set(flow, "meatDropPoint", meatDropPoint);
        Set(flow, "caveEntrance", cave); Set(flow, "bonfireTarget", bonfireTarget); Set(flow, "universityAnchor", university);
        Set(flow, "boarAI", boarAI); Set(flow, "bonfire", bonfireSpot); Set(flow, "zoneContent", content.gameObject);
        Set(flow, "map", UnityEngine.Object.FindAnyObjectByType<MapUI>(FindObjectsInactive.Include));
        GameObject player = GameObject.Find("FPP_Player");
        if (player != null) { Set(flow, "player", player.transform); Set(flow, "inventory", player.GetComponent<SimpleInventory>()); }

        ZoneActivator activator = root.gameObject.AddComponent<ZoneActivator>();
        ConfigureZone(activator, zoneCenterTransform, content.gameObject);
        Set(flow, "zoneActivator", activator);
        Set(caveZone.GetComponent<Act3CaveZone>(), "flow", flow);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("Built IslandActs/Act3 in Island_Act1. Terrain heights sampled for clearing, cave and university.");
    }

    [MenuItem("LastSignal/Force Start Act 3")]
    public static void ForceStart()
    {
        GameStateManager state = UnityEngine.Object.FindAnyObjectByType<GameStateManager>();
        Act3IslandFlowManager flow = UnityEngine.Object.FindAnyObjectByType<Act3IslandFlowManager>(FindObjectsInactive.Include);
        if (state == null || flow == null) { Debug.LogError("Enter Play Mode in Island_Act1 after building Act 3, then force start."); return; }
        state.MarkAct2Done(); flow.ForceUnlockAct3();
        Debug.Log("Act 3 unlocked for testing.");
    }

    [MenuItem("LastSignal/Act 3 Audit")]
    public static void Audit()
    {
        Transform root = GameObject.Find("IslandActs/Act3")?.transform;
        if (root == null) { Debug.LogError("[Act3Audit] IslandActs/Act3 missing."); return; }
        BoarAI boar = root.GetComponentInChildren<BoarAI>(true);
        BonfireSpot fire = root.GetComponentInChildren<BonfireSpot>(true);
        Transform cave = root.Find("Content/CaveProxy");
        int waypoints = boar != null && boar.waypoints != null ? boar.waypoints.Length : 0;
        Debug.Log($"[Act3Audit] boar={(boar != null)} waypoints={waypoints} rawMeatPrefab={(boar != null && boar.rawMeatPrefab != null)} bonfire={(fire != null)} bonfireReferences={(fire != null && fire.HasReferences)}");
        BoxCollider trigger = cave != null ? cave.Find("CaveZone")?.GetComponent<BoxCollider>() : null;
        bool openingClear = false;
        if (cave != null && trigger != null)
        {
            Physics.SyncTransforms();
            Vector3 point = cave.TransformPoint(new Vector3(0f, 0f, -5.85f));
            bool openingBlocked = Physics.CheckCapsule(point + Vector3.up * 0.55f, point + Vector3.up * 2.7f, 0.3f, ~0, QueryTriggerInteraction.Ignore);
            openingClear = !openingBlocked;
        }
        Terrain terrain = UnityEngine.Object.FindAnyObjectByType<Terrain>();
        GameObject ocean = GameObject.Find("Ocean");
        float seaLevel = ocean != null ? ocean.transform.position.y : 15f;
        foreach (string markerName in new[] { "BearClearing", "CaveEntrance", "UniversityAnchor" })
        {
            Transform marker = root.Find(markerName);
            bool aboveTerrain = marker != null && terrain != null && marker.position.y >= terrain.SampleHeight(marker.position) + terrain.transform.position.y;
            bool notInWater = marker != null && aboveTerrain && marker.position.y > seaLevel + 0.5f;
            Debug.Log($"[Act3Audit] marker={markerName} exists={(marker != null)} terrainGrounded={aboveTerrain} notInWater={notInWater} position={(marker != null ? marker.position.ToString() : "missing")}");
        }
        Debug.Log($"[Act3Audit] caveOpeningClear={openingClear} (true is expected; false also means cave or trigger is missing)");
    }

    private static Transform BuildBoar(Transform parent, Vector3 position, Material brown, Material dark, Transform[] waypoints, GameObject meatPrefab)
    {
        GameObject root = new GameObject("Boar"); root.transform.SetParent(parent, false); root.transform.position = position + Vector3.up * BoarRootHeight;
        CapsuleCollider capsule = root.AddComponent<CapsuleCollider>();
        capsule.height = 1.3f;
        capsule.radius = 0.5f;
        NavMeshAgent agent = root.AddComponent<NavMeshAgent>(); agent.radius = 0.45f; agent.height = 1.1f; agent.speed = 1.5f; agent.updateRotation = true;

        GameObject boarModel = ArchiveModelUtility.EnsureFbx(BoarArchivePath, "BOAR_DEMO.fbx", BoarModelPath);
        if (boarModel != null)
        {
            // The demo boar is already ~2.05 m long with its feet at the model origin.
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(boarModel);
            instance.name = "BoarModel";
            instance.transform.SetParent(root.transform, false);
            ArchiveModelUtility.StripColliders(instance);
            ArchiveModelUtility.SetMaterial(instance, brown);
            ArchiveModelUtility.FitModel(instance.transform, root.transform.position, BoarModelLength, 0f, BoarRootHeight);
        }
        else
        {
            BoxPart(root.transform, "Body", new Vector3(0f, 0.35f, 0f), new Vector3(1.35f, 0.7f, 1.85f), brown);
            SpherePart(root.transform, "Head", new Vector3(0f, 0.6f, 0.9f), new Vector3(0.62f, 0.55f, 0.65f), brown);
            BoxPart(root.transform, "LegFL", new Vector3(-0.42f, -0.32f, 0.55f), new Vector3(0.18f, 0.7f, 0.2f), dark);
            BoxPart(root.transform, "LegFR", new Vector3(0.42f, -0.32f, 0.55f), new Vector3(0.18f, 0.7f, 0.2f), dark);
            BoxPart(root.transform, "LegBL", new Vector3(-0.42f, -0.32f, -0.55f), new Vector3(0.18f, 0.7f, 0.2f), dark);
            BoxPart(root.transform, "LegBR", new Vector3(0.42f, -0.32f, -0.55f), new Vector3(0.18f, 0.7f, 0.2f), dark);
            SpherePart(root.transform, "TuskL", new Vector3(-0.25f, 0.34f, 1.18f), new Vector3(0.13f, 0.24f, 0.12f), dark);
            SpherePart(root.transform, "TuskR", new Vector3(0.25f, 0.34f, 1.18f), new Vector3(0.13f, 0.24f, 0.12f), dark);
        }

        BoarAI ai = root.AddComponent<BoarAI>(); ai.ConfigureWaypoints(waypoints); ai.rawMeatPrefab = meatPrefab;
        Debug.Log("[Act3] Boar visual: " + (boarModel != null ? "BOAR_DEMO.fbx" : "primitive proxy"));
        return root.transform;
    }

    private static Transform[] BuildWaypoints(Transform parent, Terrain terrain, Vector3 center)
    {
        Vector2[] offsets = { new Vector2(18f, 0f), new Vector2(8f, 19f), new Vector2(-16f, 12f), new Vector2(-20f, -8f), new Vector2(5f, -22f) };
        Transform[] points = new Transform[offsets.Length];
        for (int i = 0; i < offsets.Length; i++)
        {
            Transform point = new GameObject("BoarWaypoint_" + (i + 1)).transform; point.SetParent(parent, false);
            point.position = new Vector3(center.x + offsets[i].x, Ground(terrain, center.x + offsets[i].x, center.z + offsets[i].y), center.z + offsets[i].y);
            points[i] = point;
        }
        return points;
    }

    private static Transform BuildCave(Transform parent, Vector3 position, Vector3 clearing, Terrain terrain, Material stone, Material dark, out BoxCollider zone)
    {
        Transform cave = new GameObject("CaveProxy").transform; cave.SetParent(parent, false);
        float highestGround = HighestGround(terrain, position.x, position.z, 7f, 7f);
        cave.position = new Vector3(position.x, highestGround, position.z);
        Vector3 towardClearing = clearing - position; towardClearing.y = 0f;
        cave.rotation = Quaternion.LookRotation(-towardClearing.normalized, Vector3.up); // front faces the clearing
        float ground = highestGround, floorTop = ground + 0.1f;
        BoxCollider floor = BoxColliderPart(cave, "Floor", new Vector3(0f, floorTop - ground - 0.12f, 0f), new Vector3(8f, 0.24f, 12f), dark);
        BoxColliderPart(cave, "BackWall", new Vector3(0f, 1.95f, 5.85f), new Vector3(8f, 3.9f, 0.3f), stone);
        BoxColliderPart(cave, "LeftWall", new Vector3(-3.85f, 1.95f, 0f), new Vector3(0.3f, 3.9f, 12f), stone);
        BoxColliderPart(cave, "RightWall", new Vector3(3.85f, 1.95f, 0f), new Vector3(0.3f, 3.9f, 12f), stone);
        BoxColliderPart(cave, "Roof", new Vector3(0f, 3.9f, 0f), new Vector3(8f, 0.3f, 12f), dark);
        BoxColliderPart(cave, "FrontLeft", new Vector3(-3f, 1.95f, -5.85f), new Vector3(2f, 3.9f, 0.3f), stone);
        BoxColliderPart(cave, "FrontRight", new Vector3(3f, 1.95f, -5.85f), new Vector3(2f, 3.9f, 0.3f), stone);
        GameObject triggerObject = new GameObject("CaveZone"); triggerObject.transform.SetParent(cave, false); triggerObject.transform.localPosition = new Vector3(0f, 1.8f, 0f);
        zone = triggerObject.AddComponent<BoxCollider>(); zone.isTrigger = true; zone.size = new Vector3(7.2f, 3.2f, 10.5f);
        triggerObject.AddComponent<Act3CaveZone>();
        return cave;
    }

    private static Transform BuildBonfire(Transform cave, Material log, Material iron)
    {
        Transform fire = new GameObject("Bonfire").transform; fire.SetParent(cave, false); fire.localPosition = new Vector3(0f, 0.25f, -1f);
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(BonfireModelPath);
        if (model != null)
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(model); instance.name = "BonfireModel"; instance.transform.SetParent(fire, false);
            foreach (Collider col in instance.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(col);
            foreach (Light modelLight in instance.GetComponentsInChildren<Light>(true)) { modelLight.shadows = LightShadows.None; modelLight.enabled = false; }
        }
        else
        {
            for (int i = 0; i < 6; i++)
            {
                GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cylinder); piece.name = "Log_" + (i + 1); piece.transform.SetParent(fire, false);
                piece.transform.localPosition = new Vector3(Mathf.Cos(i * Mathf.PI / 3f) * 0.24f, 0f, Mathf.Sin(i * Mathf.PI / 3f) * 0.24f);
                piece.transform.localScale = new Vector3(0.12f, 0.55f, 0.12f); piece.transform.localRotation = Quaternion.Euler(0f, i * 30f, 90f);
                UnityEngine.Object.DestroyImmediate(piece.GetComponent<Collider>()); piece.GetComponent<Renderer>().sharedMaterial = log;
            }
        }
        GameObject flame = new GameObject("Flame"); flame.transform.SetParent(fire, false); flame.transform.localPosition = Vector3.up * 0.55f;
        ParticleSystem flamePs = flame.AddComponent<ParticleSystem>(); ConfigureParticles(flamePs, 30, 0.8f, new Color(1f, 0.34f, 0.06f), new Color(1f, 0.75f, 0.18f));
        GameObject ember = new GameObject("Embers"); ember.transform.SetParent(fire, false); ember.transform.localPosition = Vector3.up * 0.35f;
        ParticleSystem emberPs = ember.AddComponent<ParticleSystem>(); ConfigureParticles(emberPs, 12, 0.4f, new Color(1f, 0.45f, 0.1f), new Color(1f, 0.8f, 0.35f));
        Light light = fire.gameObject.AddComponent<Light>(); light.type = LightType.Point; light.range = 8f; light.intensity = 0.8f; light.shadows = LightShadows.None; light.enabled = false;
        BonfireSpot spot = fire.gameObject.AddComponent<BonfireSpot>();
        Set(spot, "flame", flame); Set(spot, "fireLight", light); Set(spot, "embers", emberPs);
        flame.SetActive(false); ember.SetActive(false);
        SphereCollider trigger = fire.gameObject.AddComponent<SphereCollider>(); trigger.isTrigger = true; trigger.radius = 1.4f;
        return fire;
    }

    private static void ConfigureParticles(ParticleSystem ps, int max, float size, Color start, Color end)
    {
        var main = ps.main; main.loop = true; main.maxParticles = max; main.startLifetime = 1.2f; main.startSpeed = 0.8f; main.startSize = size;
        main.startColor = start; var emission = ps.emission; emission.rateOverTime = max * 1.5f;
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 18f; shape.radius = 0.2f;
        var color = ps.colorOverLifetime; color.enabled = true; Gradient gradient = new Gradient(); gradient.SetKeys(new[] { new GradientColorKey(start, 0f), new GradientColorKey(end, 1f) }, new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) }); color.color = gradient;
        var renderer = ps.GetComponent<ParticleSystemRenderer>(); renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; renderer.receiveShadows = false;
    }

    private static GameObject BuildRawMeatPrefab()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RootPath);
        if (prefab != null) return prefab;
        GameObject root = GameObject.CreatePrimitive(PrimitiveType.Cube); root.name = "PF_Item_RawMeat"; root.transform.localScale = new Vector3(0.32f, 0.14f, 0.24f);
        Material meat = MaterialAsset("Act3RawMeat", new Color(0.58f, 0.09f, 0.08f)); root.GetComponent<Renderer>().sharedMaterial = meat;
        PickupItem pickup = root.AddComponent<PickupItem>(); Set(pickup, "itemName", "Raw Meat"); Set(pickup, "displayName", "Raw Meat");
        Collider collider = root.GetComponent<Collider>(); collider.isTrigger = true;
        PrefabUtility.SaveAsPrefabAsset(root, RootPath); UnityEngine.Object.DestroyImmediate(root);
        return AssetDatabase.LoadAssetAtPath<GameObject>(RootPath);
    }

    private static Transform Marker(Transform parent, string name, Terrain terrain, float x, float z)
    {
        float seaLevel = GameObject.Find("Ocean") != null ? GameObject.Find("Ocean").transform.position.y : 15f;
        float y = Ground(terrain, x, z);
        if (y <= seaLevel + 0.6f)
        {
            bool foundDry = false;
            for (float radius = 2f; radius <= 40f && !foundDry; radius += 2f)
            {
                for (int i = 0; i < 16; i++)
                {
                    float angle = i * Mathf.PI / 8f;
                    float candidateX = x + Mathf.Cos(angle) * radius;
                    float candidateZ = z + Mathf.Sin(angle) * radius;
                    float candidateY = Ground(terrain, candidateX, candidateZ);
                    if (candidateY > seaLevel + 0.6f) { x = candidateX; z = candidateZ; y = candidateY; foundDry = true; break; }
                }
            }
            if (!foundDry) throw new InvalidOperationException(name + " could not be placed above the island sea level.");
        }
        Transform marker = new GameObject(name).transform; marker.SetParent(parent, false); marker.position = new Vector3(x, y, z); return marker;
    }
    private static float Ground(Terrain terrain, float x, float z) => terrain.SampleHeight(new Vector3(x, 0f, z)) + terrain.transform.position.y;
    private static float Ground(Terrain terrain, Vector3 p) => Ground(terrain, p.x, p.z);
    private static float HighestGround(Terrain terrain, float x, float z, float halfX, float halfZ)
    {
        float highest = float.MinValue;
        for (int ix = -4; ix <= 4; ix++)
            for (int iz = -4; iz <= 4; iz++)
                highest = Mathf.Max(highest, Ground(terrain, x + halfX * ix / 4f, z + halfZ * iz / 4f));
        return highest;
    }

    private static BoxCollider BoxColliderPart(Transform parent, string name, Vector3 position, Vector3 size, Material material)
    {
        GameObject part = new GameObject(name); part.transform.SetParent(parent, false); part.transform.localPosition = position;
        BoxCollider box = part.AddComponent<BoxCollider>(); box.size = size;
        GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cube); visual.name = "Visual"; visual.transform.SetParent(part.transform, false); visual.transform.localScale = size;
        UnityEngine.Object.DestroyImmediate(visual.GetComponent<Collider>()); visual.GetComponent<Renderer>().sharedMaterial = material;
        return box;
    }

    private static void BoxPart(Transform parent, string name, Vector3 pos, Vector3 size, Material mat) => PrimitivePart(parent, name, PrimitiveType.Cube, pos, size, mat);
    private static void SpherePart(Transform parent, string name, Vector3 pos, Vector3 size, Material mat) => PrimitivePart(parent, name, PrimitiveType.Sphere, pos, size, mat);
    private static void PrimitivePart(Transform parent, string name, PrimitiveType type, Vector3 pos, Vector3 size, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type); go.name = name; go.transform.SetParent(parent, false); go.transform.localPosition = pos; go.transform.localScale = size;
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>()); go.GetComponent<Renderer>().sharedMaterial = mat;
    }

    private static Material MaterialAsset(string name, Color color)
    {
        string path = "Assets/_Project/Materials/Act3/" + name + ".mat"; EnsureFolder("Assets/_Project/Materials/Act3");
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"); mat = new Material(shader); mat.name = name; AssetDatabase.CreateAsset(mat, path); }
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color); else mat.color = color;
        return mat;
    }

    private static void ConfigureZone(ZoneActivator activator, Transform center, GameObject content)
    {
        SerializedObject so = new SerializedObject(activator); SerializedProperty zones = so.FindProperty("zones"); zones.arraySize = 1;
        SerializedProperty zone = zones.GetArrayElementAtIndex(0); zone.FindPropertyRelative("name").stringValue = "Act3";
        zone.FindPropertyRelative("center").objectReferenceValue = center; zone.FindPropertyRelative("target").objectReferenceValue = content;
        zone.FindPropertyRelative("mode").enumValueIndex = (int)ZoneActivator.ZoneMode.StoryLocked; zone.FindPropertyRelative("storyUnlocked").boolValue = false;
        zone.FindPropertyRelative("activateRadius").floatValue = 500f; zone.FindPropertyRelative("deactivateRadius").floatValue = 550f; so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Set(UnityEngine.Object target, string property, UnityEngine.Object value)
    {
        if (target == null) return; SerializedObject so = new SerializedObject(target); SerializedProperty p = so.FindProperty(property); if (p == null) { Debug.LogError("Missing serialized field " + property + " on " + target.GetType().Name); return; } p.objectReferenceValue = value; so.ApplyModifiedPropertiesWithoutUndo();
    }
    private static void Set(UnityEngine.Object target, string property, string value)
    {
        if (target == null) return; SerializedObject so = new SerializedObject(target); SerializedProperty p = so.FindProperty(property); if (p != null) { p.stringValue = value; so.ApplyModifiedPropertiesWithoutUndo(); }
    }
    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int slash = path.LastIndexOf('/'); string parent = path.Substring(0, slash); string name = path.Substring(slash + 1);
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }
}
