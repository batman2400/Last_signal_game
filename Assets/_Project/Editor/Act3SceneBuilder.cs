using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class Act3SceneBuilder
{
    const string ScenePath = "Assets/_Project/Scenes/Act3_Ambush.unity";
    const string MatDir = "Assets/_Project/Materials/Act3";

    sealed class Ctx
    {
        public Transform World;
        public Transform Zones;
        public Dictionary<string, Material> Mat;
        public Transform CrashSite;
        public Transform NightCamp;
        public Transform AmbushSite;
        public Transform EscapeTrail;
        public Transform RangePost2;
        public Transform CannibalSpawns;
    }

    [MenuItem("Last Signal/Build Act 3 Ambush Scene")]
    public static void Build()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("Exit Play Mode before building Act 3.");
            return;
        }

        try
        {
            EditorUtility.DisplayProgressBar("Last Signal", "Preparing Act 3 scene", 0.05f);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PrepareOutput();
            var ctx = new Ctx();
            ctx.Mat = CreateMaterials();

            EditorUtility.DisplayProgressBar("Last Signal", "Act 3 environment", 0.35f);
            ctx.World = new GameObject("Act3_Ambush").transform;
            CreateLighting();
            CreateGround(ctx);
            CreatePlayer(ctx);
            CreateZones(ctx);

            EditorUtility.DisplayProgressBar("Last Signal", "Act 3 locations", 0.6f);
            CreateCrashSite(ctx);
            CreateNightCamp(ctx);
            CreateAmbushSite(ctx);
            CreateEscapeTrail(ctx);
            CreateRangePost2(ctx);
            CreateBlockers(ctx);
            CreateCannibalSpawns(ctx);
            CreateLoopBack(ctx);
            CreateDressing(ctx);

            EditorUtility.DisplayProgressBar("Last Signal", "Exporting Act 3 prefabs", 0.85f);
            ExportPrefabs(ctx);

            EditorUtility.DisplayProgressBar("Last Signal", "Saving Act 3", 0.92f);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddBuildScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Built Act 3 at " + ScenePath);
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }

    static void PrepareOutput()
    {
        EnsureFolder(MatDir);
        EnsureFolder("Assets/_Project/Scenes");
        EnsureProjectFolders();
        DeleteAsset(ScenePath);
        string[] names = { "Ground", "Wood", "Metal", "Bark", "Leaf", "Dirt", "Blood", "Cloth", "Gold", "Paper", "White", "Water", "Dark", "Red" };
        for (int i = 0; i < names.Length; i++)
            DeleteAsset(MatDir + "/" + names[i] + ".mat");
    }

    static void EnsureProjectFolders()
    {
        string[] folders =
        {
            "Assets/_Project/Prefabs/Act3/CrashSite",
            "Assets/_Project/Prefabs/Act3/NightCamp",
            "Assets/_Project/Prefabs/Act3/AmbushSite",
            "Assets/_Project/Prefabs/Act3/EscapeTrail",
            "Assets/_Project/Prefabs/Act3/RangePost2",
            "Assets/_Project/Prefabs/Shared/Items"
        };
        for (int i = 0; i < folders.Length; i++)
            EnsureFolder(folders[i]);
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

    static void DeleteAsset(string path)
    {
        if (AssetDatabase.LoadAssetAtPath<Object>(path) != null)
            AssetDatabase.DeleteAsset(path);
    }

    static Dictionary<string, Material> CreateMaterials()
    {
        var map = new Dictionary<string, Material>();
        map["Ground"] = MakeLit("Ground", new Color(0.22f, 0.24f, 0.17f));
        map["Wood"] = MakeLit("Wood", new Color(0.36f, 0.24f, 0.12f));
        map["Metal"] = MakeLit("Metal", new Color(0.42f, 0.45f, 0.48f));
        map["Bark"] = MakeLit("Bark", new Color(0.28f, 0.18f, 0.1f));
        map["Leaf"] = MakeLit("Leaf", new Color(0.12f, 0.24f, 0.1f));
        map["Dirt"] = MakeLit("Dirt", new Color(0.32f, 0.25f, 0.16f));
        map["Blood"] = MakeLit("Blood", new Color(0.3f, 0.03f, 0.03f));
        map["Cloth"] = MakeLit("Cloth", new Color(0.28f, 0.3f, 0.24f));
        map["Gold"] = MakeLit("Gold", new Color(0.78f, 0.62f, 0.18f));
        map["Paper"] = MakeLit("Paper", new Color(0.82f, 0.76f, 0.62f));
        map["White"] = MakeLit("White", new Color(0.9f, 0.9f, 0.88f));
        map["Water"] = MakeLit("Water", new Color(0.2f, 0.45f, 0.75f));
        map["Dark"] = MakeLit("Dark", new Color(0.07f, 0.07f, 0.08f));
        map["Red"] = MakeLit("Red", new Color(0.55f, 0.08f, 0.06f));
        return map;
    }

    static Material MakeLit(string name, Color color)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var mat = new Material(shader) { name = name };
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Smoothness", 0.18f);
        AssetDatabase.CreateAsset(mat, MatDir + "/" + name + ".mat");
        return mat;
    }

    static void CreateLighting()
    {
        var sunGo = new GameObject("Sun");
        var sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.85f;
        sun.intensity = 0.7f;
        sun.color = new Color(0.65f, 0.7f, 0.85f);
        sun.transform.rotation = Quaternion.Euler(34f, 24f, 0f);
        sun.lightmapBakeType = LightmapBakeType.Realtime;

        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.1f, 0.11f, 0.13f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.012f;
        RenderSettings.fogColor = new Color(0.2f, 0.23f, 0.28f);
    }

    static void CreateGround(Ctx ctx)
    {
        var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.name = "Model_Ground";
        ground.transform.SetParent(ctx.World, false);
        ground.transform.position = new Vector3(40f, -0.5f, 10f);
        ground.transform.localScale = new Vector3(170f, 1f, 160f);
        ground.GetComponent<Renderer>().sharedMaterial = ctx.Mat["Ground"];
    }

    static void CreatePlayer(Ctx ctx)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/FPP_Player.prefab");
        if (prefab == null)
            return;
        var player = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        player.transform.position = new Vector3(-4f, 0.15f, -6f);
        player.transform.rotation = Quaternion.Euler(0f, 35f, 0f);
    }

    static void CreateZones(Ctx ctx)
    {
        ctx.Zones = new GameObject("_Zones").transform;
        ctx.Zones.SetParent(ctx.World, false);
        Zone(ctx, "Zone_CrashSite", new Vector3(0f, 0f, 0f));
        Zone(ctx, "Zone_NightCamp", new Vector3(35f, 0f, 0f));
        Zone(ctx, "Zone_AmbushSite", new Vector3(50f, 0f, 15f));
        Zone(ctx, "Zone_EscapeTrail", new Vector3(65f, 0f, -5f));
        Zone(ctx, "Zone_RangePost2", new Vector3(80f, 0f, 10f));
    }

    static void Zone(Ctx ctx, string name, Vector3 pos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(ctx.Zones, false);
        go.transform.position = pos;
    }

    static void CreateCrashSite(Ctx ctx)
    {
        ctx.CrashSite = Location(ctx, "CrashSite", new Vector3(0f, 0f, 0f), "Model_Wreckage", ctx.Mat["Metal"]);
        Spawn(ctx.CrashSite, "Spawn_Player", new Vector3(-4f, 0f, -6f));
        var items = ctx.CrashSite.Find("Items");
        Pickup(ctx, items, "Water Bottle", new Vector3(-2f, 0.35f, 2f), ctx.Mat["Water"], PrimitiveType.Cylinder, new Vector3(0.22f, 0.22f, 0.22f), "Item_WaterBottle");
        Pickup(ctx, items, "Medkit", new Vector3(-1.2f, 0.35f, 2.4f), ctx.Mat["White"], PrimitiveType.Cube, new Vector3(0.3f, 0.22f, 0.22f), "Item_Medkit");
        Pickup(ctx, items, "Bandage", new Vector3(-0.4f, 0.35f, 2f), ctx.Mat["Paper"], PrimitiveType.Cylinder, new Vector3(0.18f, 0.12f, 0.18f), "Item_Bandage");
        Pickup(ctx, items, "Dropped Map", new Vector3(3.1f, 0.35f, -1.4f), ctx.Mat["Paper"], PrimitiveType.Cube, new Vector3(0.28f, 0.04f, 0.22f), "Item_DroppedMap");
        SolidMesh(Child(ctx.CrashSite, "Model_Wreck"), "Fuselage", new Vector3(2f, 0.7f, 0f), new Vector3(1.6f, 1.2f, 5f), ctx.Mat["Metal"], PrimitiveType.Cube);
        SolidMesh(Child(ctx.CrashSite, "Model_Wing"), "Wing", new Vector3(2f, 0.9f, 0.5f), new Vector3(7f, 0.2f, 1.6f), ctx.Mat["Metal"], PrimitiveType.Cube);

        CreateBody(ctx.CrashSite, "Prop_Body_Father", new Vector3(4.4f, 0.1f, -1.2f), ctx.Mat["Cloth"]);
        CreateBody(ctx.CrashSite, "Prop_Body_Mother", new Vector3(4.9f, 0.1f, 0.3f), ctx.Mat["Dark"]);
        CreateTrigger(ctx.CrashSite, "Trigger_ParentsBodies", new Vector3(4.6f, 0f, -0.5f));
    }

    static void CreateBody(Transform parent, string name, Vector3 local, Material mat)
    {
        var body = new GameObject(name);
        body.transform.SetParent(parent, false);
        body.transform.localPosition = local;
        body.transform.localRotation = Quaternion.Euler(0f, 24f, 90f);
        var model = Child(body.transform, "Model_Body");
        SolidMesh(model, "Torso", new Vector3(0f, 0.25f, 0f), new Vector3(0.42f, 0.34f, 0.88f), mat, PrimitiveType.Capsule);
        SolidMesh(model, "Head", new Vector3(0f, 0.3f, 0.6f), new Vector3(0.3f, 0.3f, 0.3f), mat, PrimitiveType.Sphere);
    }

    static void CreateNightCamp(Ctx ctx)
    {
        ctx.NightCamp = Location(ctx, "NightCamp", new Vector3(35f, 0f, 0f), "Model_Camp", ctx.Mat["Cloth"]);
        var items = ctx.NightCamp.Find("Items");
        Pickup(ctx, items, "Canned Rations", new Vector3(33.6f, 0.35f, 1f), ctx.Mat["Gold"], PrimitiveType.Cylinder, new Vector3(0.28f, 0.18f, 0.28f), "Item_CannedRations_1");
        Pickup(ctx, items, "Canned Rations", new Vector3(34.4f, 0.35f, 1f), ctx.Mat["Gold"], PrimitiveType.Cylinder, new Vector3(0.28f, 0.18f, 0.28f), "Item_CannedRations_2");
        Pickup(ctx, items, "Radio Battery", new Vector3(36.5f, 0.35f, -0.2f), ctx.Mat["Gold"], PrimitiveType.Cube, new Vector3(0.2f, 0.16f, 0.12f), "Item_RadioBattery");
        Pickup(ctx, items, "Cooked Meat", new Vector3(36.9f, 0.35f, -1.6f), ctx.Mat["Dirt"], PrimitiveType.Sphere, new Vector3(0.28f, 0.18f, 0.22f), "Item_CookedMeat");
        SolidMesh(Child(ctx.NightCamp, "Model_Tent"), "Tent", new Vector3(-2.5f, 1.1f, 1.5f), new Vector3(3.2f, 1.8f, 2.4f), ctx.Mat["Cloth"], PrimitiveType.Cube);
        SolidMesh(Child(ctx.NightCamp, "Model_Campfire"), "Stones", new Vector3(1.5f, 0.15f, -1f), new Vector3(1.1f, 0.3f, 1.1f), ctx.Mat["Dark"], PrimitiveType.Cylinder);
        var lightGo = Child(ctx.NightCamp, "Model_FireLight");
        lightGo.position = new Vector3(36.5f, 0.8f, -1f);
        var light = lightGo.gameObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.55f, 0.18f);
        light.range = 8f;
        light.intensity = 2.2f;
        light.shadows = LightShadows.None;
    }

    static void CreateAmbushSite(Ctx ctx)
    {
        ctx.AmbushSite = Location(ctx, "AmbushSite", new Vector3(50f, 0f, 15f), "Model_Ambush", ctx.Mat["Blood"]);
        var items = ctx.AmbushSite.Find("Items");
        Pickup(ctx, items, "Crossbow", new Vector3(48.5f, 0.35f, 15f), ctx.Mat["Wood"], PrimitiveType.Cube, new Vector3(0.6f, 0.12f, 0.4f), "Item_Crossbow");
        Pickup(ctx, items, "Crossbow Bolts", new Vector3(48.9f, 0.35f, 15.6f), ctx.Mat["Wood"], PrimitiveType.Cylinder, new Vector3(0.05f, 0.35f, 0.05f), "Item_CrossbowBolts");
        Pickup(ctx, items, "Machete", new Vector3(49.4f, 0.35f, 15.2f), ctx.Mat["Metal"], PrimitiveType.Cube, new Vector3(0.12f, 0.06f, 0.75f), "Item_Machete");
        SolidMesh(Child(ctx.AmbushSite, "Model_Arrow"), "Arrow", new Vector3(-1f, 0.5f, -1f), new Vector3(0.04f, 0.04f, 1.1f), ctx.Mat["Wood"], PrimitiveType.Cube);
        SolidMesh(Child(ctx.AmbushSite, "Model_BloodPool"), "Pool", new Vector3(0.5f, 0.03f, 0.4f), new Vector3(2.4f, 0.02f, 1.8f), ctx.Mat["Blood"], PrimitiveType.Cube);
    }

    static void CreateEscapeTrail(Ctx ctx)
    {
        ctx.EscapeTrail = Location(ctx, "EscapeTrail", new Vector3(65f, 0f, -5f), "Model_Trail", ctx.Mat["Dirt"]);
        var items = ctx.EscapeTrail.Find("Items");
        Pickup(ctx, items, "Bandage", new Vector3(64f, 0.35f, -5.5f), ctx.Mat["Paper"], PrimitiveType.Cylinder, new Vector3(0.18f, 0.12f, 0.18f), "Item_Bandage_2");
        for (int i = 0; i < 4; i++)
            SolidMesh(Child(ctx.EscapeTrail, "Model_TrailMarker"), "Marker" + i, new Vector3(0f, 0.3f, -6f + i * 4f), new Vector3(0.18f, 0.6f, 0.18f), ctx.Mat["Wood"], PrimitiveType.Cube);
    }

    static void CreateRangePost2(Ctx ctx)
    {
        ctx.RangePost2 = Location(ctx, "RangePost2", new Vector3(80f, 0f, 10f), "Model_Booth", ctx.Mat["Wood"]);
        var items = ctx.RangePost2.Find("Items");
        Pickup(ctx, items, "Stick", new Vector3(78.6f, 0.35f, 11f), ctx.Mat["Wood"], PrimitiveType.Cylinder, new Vector3(0.08f, 0.45f, 0.08f), "Item_Stick_1");
        Pickup(ctx, items, "Vine", new Vector3(81.4f, 0.35f, 11f), ctx.Mat["Leaf"], PrimitiveType.Capsule, new Vector3(0.12f, 0.35f, 0.12f), "Item_Vine_1");
        SolidMesh(Child(ctx.RangePost2, "Model_Table"), "Table", new Vector3(0f, 0.75f, 0f), new Vector3(3.2f, 0.12f, 1f), ctx.Mat["Wood"], PrimitiveType.Cube);
    }

    static void CreateBlockers(Ctx ctx)
    {
        var root = Child(ctx.World, "Blockers");
        CreateBlocker(root, "JungleBlocker1", new Vector3(43f, 1.2f, 11f), new Vector3(0.7f, 2.4f, 7f), ctx.Mat["Leaf"]);
        CreateBlocker(root, "TreeBlocker1", new Vector3(72f, 1.2f, -2f), new Vector3(8f, 2.4f, 0.7f), ctx.Mat["Bark"]);
    }

    static void CreateBlocker(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var model = Child(go.transform, "Model_Blocker");
        SolidMesh(model, "Mesh", Vector3.zero, scale, mat, PrimitiveType.Cube);
        var box = go.AddComponent<BoxCollider>();
        box.size = scale;
        go.AddComponent<ObstacleBarrier>();
    }

    static void CreateCannibalSpawns(Ctx ctx)
    {
        ctx.CannibalSpawns = Child(ctx.World, "CannibalSpawns");
        for (int i = 0; i < 5; i++)
        {
            var spawn = new GameObject("Spawn_Cannibal_0" + (i + 1));
            spawn.transform.SetParent(ctx.CannibalSpawns, false);
            spawn.transform.localPosition = new Vector3(46f + i * 2.5f, 0f, 13f + (i % 2) * 2.5f);
        }
    }

    static void CreateLoopBack(Ctx ctx)
    {
        var go = new GameObject("LoopBack");
        go.transform.SetParent(ctx.World, false);
        go.transform.position = new Vector3(88f, 0f, -5f);
        var box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.center = new Vector3(0f, 1.5f, 0f);
        box.size = new Vector3(6f, 3f, 6f);
    }

    static void CreateDressing(Ctx ctx)
    {
        for (int i = 0; i < 14; i++)
        {
            float x = -10f + i * 7f;
            var tree = Child(ctx.World, "Prop_Tree");
            tree.position = new Vector3(x, 0f, 24f + (i % 3) * 5f);
            SolidMesh(Child(tree, "Model_Tree"), "Trunk", new Vector3(0f, 2f, 0f), new Vector3(0.4f, 2f, 0.4f), ctx.Mat["Bark"], PrimitiveType.Cylinder);
            SolidMesh(Child(tree, "Model_Tree"), "Canopy", new Vector3(0f, 4.4f, 0f), new Vector3(2.2f, 1.6f, 2.2f), ctx.Mat["Leaf"], PrimitiveType.Sphere);
        }
    }

    static Transform Location(Ctx ctx, string name, Vector3 pos, string modelName, Material mat)
    {
        var go = new GameObject(name);
        go.transform.SetParent(ctx.World, false);
        go.transform.position = pos;
        var model = Child(go.transform, modelName);
        SolidMesh(model, "Beacon", new Vector3(0f, 1.6f, 0f), new Vector3(0.12f, 1.6f, 0.12f), mat, PrimitiveType.Cylinder);
        Child(go.transform, "Items");
        CreateTrigger(go.transform, "Trigger_Enter");
        return go.transform;
    }

    static void CreateTrigger(Transform parent, string name, Vector3 local = default)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = local;
        var box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.center = new Vector3(0f, 1.5f, 0f);
        box.size = new Vector3(7f, 3f, 7f);
    }

    static void Spawn(Transform parent, string name, Vector3 localPos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
    }

    static Transform Child(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    static GameObject SolidMesh(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat, PrimitiveType type)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static void Pickup(Ctx ctx, Transform parent, string itemName, Vector3 world, Material mat, PrimitiveType shape, Vector3 scale, string objectName)
    {
        var go = new GameObject(objectName);
        go.transform.SetParent(parent, false);
        go.transform.position = world;
        var model = Child(go.transform, "Model_Mesh");
        SolidMesh(model, "Mesh", Vector3.zero, scale, mat, shape);
        var box = go.AddComponent<BoxCollider>();
        box.size = new Vector3(Mathf.Max(0.35f, scale.x), Mathf.Max(0.35f, scale.y), Mathf.Max(0.35f, scale.z));
        var pickup = go.AddComponent<PickupItem>();
        var so = new SerializedObject(pickup);
        so.FindProperty("itemName").stringValue = itemName;
        so.FindProperty("amount").intValue = 1;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void ExportPrefabs(Ctx ctx)
    {
        ExportItems(ctx.CrashSite, "Assets/_Project/Prefabs/Act3/CrashSite");
        ExportItems(ctx.NightCamp, "Assets/_Project/Prefabs/Act3/NightCamp");
        ExportItems(ctx.AmbushSite, "Assets/_Project/Prefabs/Act3/AmbushSite");
        ExportItems(ctx.EscapeTrail, "Assets/_Project/Prefabs/Act3/EscapeTrail");
        ExportItems(ctx.RangePost2, "Assets/_Project/Prefabs/Act3/RangePost2");
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        NestItemPrefabs(ctx.CrashSite, "Assets/_Project/Prefabs/Act3/CrashSite");
        NestItemPrefabs(ctx.NightCamp, "Assets/_Project/Prefabs/Act3/NightCamp");
        NestItemPrefabs(ctx.AmbushSite, "Assets/_Project/Prefabs/Act3/AmbushSite");
        NestItemPrefabs(ctx.EscapeTrail, "Assets/_Project/Prefabs/Act3/EscapeTrail");
        NestItemPrefabs(ctx.RangePost2, "Assets/_Project/Prefabs/Act3/RangePost2");

        ExportLocation(ctx.CrashSite, "Assets/_Project/Prefabs/Act3/CrashSite/PF_CrashSite.prefab");
        ExportLocation(ctx.NightCamp, "Assets/_Project/Prefabs/Act3/NightCamp/PF_NightCamp.prefab");
        ExportLocation(ctx.AmbushSite, "Assets/_Project/Prefabs/Act3/AmbushSite/PF_AmbushSite.prefab");
        ExportLocation(ctx.EscapeTrail, "Assets/_Project/Prefabs/Act3/EscapeTrail/PF_EscapeTrail.prefab");
        ExportLocation(ctx.RangePost2, "Assets/_Project/Prefabs/Act3/RangePost2/PF_RangePost2.prefab");
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    static void ExportLocation(Transform root, string path)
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

    static void ExportItems(Transform locationRoot, string locationFolder)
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
            bool shared = IsShared(itemName);
            string folder = shared ? "Assets/_Project/Prefabs/Shared/Items" : locationFolder;
            string path = folder + "/PF_Item_" + PrefabName(itemName) + ".prefab";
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
            bool shared = IsShared(itemName);
            string folder = shared ? "Assets/_Project/Prefabs/Shared/Items" : locationFolder;
            string path = folder + "/PF_Item_" + PrefabName(itemName) + ".prefab";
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

    static bool IsShared(string itemName)
    {
        switch (itemName)
        {
            case "Water Bottle":
            case "Medkit":
            case "Bandage":
            case "Canned Rations":
            case "Stick":
            case "Vine":
                return true;
            default:
                return false;
        }
    }

    static string PrefabName(string itemName)
    {
        return itemName == "Radio Battery" ? "Battery" : Sanitize(itemName);
    }

    static string Sanitize(string value)
    {
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < value.Length; i++)
        {
            if (char.IsLetterOrDigit(value[i]))
                sb.Append(value[i]);
        }
        return sb.ToString();
    }

    static void AddBuildScene()
    {
        const string act2 = "Assets/_Project/Scenes/Act2_University.unity";
        var scenes = new List<EditorBuildSettingsScene>();
        foreach (var scene in EditorBuildSettings.scenes)
        {
            if (scene.path != ScenePath)
                scenes.Add(scene);
        }

        int act2Index = scenes.FindIndex(s => s.path == act2);
        var entry = new EditorBuildSettingsScene(ScenePath, true);
        int index = act2Index >= 0 ? act2Index + 1 : scenes.Count;
        scenes.Insert(index, entry);
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
