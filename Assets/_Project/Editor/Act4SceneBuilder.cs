using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class Act4SceneBuilder
{
    const string ScenePath = "Assets/_Project/Scenes/Act4_Endgame.unity";
    const string MatDir = "Assets/_Project/Materials/Act4";

    sealed class Ctx
    {
        public Transform World;
        public Transform Zones;
        public Dictionary<string, Material> Mat;
        public Transform WeaponCenter;
        public Transform BossArena;
        public Transform UniversityComms;
        public Transform RescueApproach;
    }

    [MenuItem("Last Signal/Build Act 4 Endgame Scene")]
    public static void Build()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("Exit Play Mode before building Act 4.");
            return;
        }

        try
        {
            EditorUtility.DisplayProgressBar("Last Signal", "Preparing Act 4 scene", 0.05f);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PrepareOutput();
            var ctx = new Ctx();
            ctx.Mat = CreateMaterials();

            EditorUtility.DisplayProgressBar("Last Signal", "Act 4 environment", 0.35f);
            ctx.World = new GameObject("Act4_Endgame").transform;
            CreateLighting();
            CreateGround(ctx);
            CreatePlayer(ctx);
            CreateZones(ctx);

            EditorUtility.DisplayProgressBar("Last Signal", "Act 4 locations", 0.6f);
            CreateWeaponCenter(ctx);
            CreateBossArena(ctx);
            CreateUniversityComms(ctx);
            CreateRescueApproach(ctx);
            CreateDressing(ctx);

            EditorUtility.DisplayProgressBar("Last Signal", "Exporting Act 4 prefabs", 0.85f);
            ExportPrefabs(ctx);

            EditorUtility.DisplayProgressBar("Last Signal", "Saving Act 4", 0.92f);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddBuildScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Built Act 4 at " + ScenePath);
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
        string[] names = { "Ground", "Concrete", "Metal", "Wood", "Dark", "Cloth", "Blood", "Green", "Gold", "White", "Water", "Red", "Bark", "Leaf" };
        for (int i = 0; i < names.Length; i++)
            DeleteAsset(MatDir + "/" + names[i] + ".mat");
    }

    static void EnsureProjectFolders()
    {
        string[] folders =
        {
            "Assets/_Project/Prefabs/Act4/WeaponCenter",
            "Assets/_Project/Prefabs/Act4/BossArena",
            "Assets/_Project/Prefabs/Act4/UniversityComms",
            "Assets/_Project/Prefabs/Act4/RescueApproach",
            "Assets/_Project/Prefabs/Shared/Items",
            "Assets/_Project/Prefabs/Shared/Weapons",
            "Assets/_Project/Prefabs/Shared/Enemies",
            "Assets/_Project/Art/Act4/WeaponCenter"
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
        map["Ground"] = MakeLit("Ground", new Color(0.2f, 0.21f, 0.18f));
        map["Concrete"] = MakeLit("Concrete", new Color(0.4f, 0.4f, 0.38f));
        map["Metal"] = MakeLit("Metal", new Color(0.42f, 0.45f, 0.48f));
        map["Wood"] = MakeLit("Wood", new Color(0.36f, 0.24f, 0.12f));
        map["Dark"] = MakeLit("Dark", new Color(0.07f, 0.07f, 0.08f));
        map["Cloth"] = MakeLit("Cloth", new Color(0.24f, 0.28f, 0.22f));
        map["Blood"] = MakeLit("Blood", new Color(0.3f, 0.03f, 0.03f));
        map["Green"] = MakeLit("Green", new Color(0.18f, 0.42f, 0.2f));
        map["Gold"] = MakeLit("Gold", new Color(0.78f, 0.62f, 0.18f));
        map["White"] = MakeLit("White", new Color(0.9f, 0.9f, 0.88f));
        map["Water"] = MakeLit("Water", new Color(0.2f, 0.45f, 0.75f));
        map["Red"] = MakeLit("Red", new Color(0.55f, 0.08f, 0.06f));
        map["Bark"] = MakeLit("Bark", new Color(0.28f, 0.18f, 0.1f));
        map["Leaf"] = MakeLit("Leaf", new Color(0.12f, 0.24f, 0.1f));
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
        sun.intensity = 0.8f;
        sun.color = new Color(0.7f, 0.72f, 0.8f);
        sun.transform.rotation = Quaternion.Euler(30f, 40f, 0f);
        sun.lightmapBakeType = LightmapBakeType.Realtime;

        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.12f, 0.12f, 0.14f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.01f;
        RenderSettings.fogColor = new Color(0.2f, 0.22f, 0.26f);
    }

    static void CreateGround(Ctx ctx)
    {
        var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.name = "Model_Ground";
        ground.transform.SetParent(ctx.World, false);
        ground.transform.position = new Vector3(45f, -0.5f, 5f);
        ground.transform.localScale = new Vector3(180f, 1f, 140f);
        ground.GetComponent<Renderer>().sharedMaterial = ctx.Mat["Ground"];
    }

    static void CreatePlayer(Ctx ctx)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/FPP_Player.prefab");
        if (prefab == null)
            return;
        var player = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        player.transform.position = new Vector3(-6f, 0.3f, -8f);
        player.transform.rotation = Quaternion.Euler(0f, 35f, 0f);
    }

    static void CreateZones(Ctx ctx)
    {
        ctx.Zones = new GameObject("_Zones").transform;
        ctx.Zones.SetParent(ctx.World, false);
        Zone(ctx, "Zone_WeaponCenter", new Vector3(0f, 0f, 0f));
        Zone(ctx, "Zone_BossArena", new Vector3(30f, 0f, 10f));
        Zone(ctx, "Zone_UniversityComms", new Vector3(60f, 0f, 0f));
        Zone(ctx, "Zone_RescueApproach", new Vector3(85f, 0f, -8f));
        Zone(ctx, "Zone_HelicopterLanding", new Vector3(88f, 0f, -5f));
    }

    static void Zone(Ctx ctx, string name, Vector3 pos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(ctx.Zones, false);
        go.transform.position = pos;
    }

    static void CreateWeaponCenter(Ctx ctx)
    {
        ctx.WeaponCenter = Location(ctx, "WeaponCenter", new Vector3(0f, 0f, 0f), "Model_Bunker", ctx.Mat["Concrete"]);
        var model = ctx.WeaponCenter.Find("Model_Bunker");
        SolidMesh(Child(model, "Model_Walls"), "Wall", new Vector3(0f, 2f, 4f), new Vector3(12f, 4f, 0.4f), ctx.Mat["Concrete"], PrimitiveType.Cube);
        SolidMesh(Child(model, "Model_Walls"), "WallBack", new Vector3(0f, 2f, -4f), new Vector3(12f, 4f, 0.4f), ctx.Mat["Concrete"], PrimitiveType.Cube);
        SolidMesh(Child(model, "Model_Racks"), "Rack", new Vector3(-3f, 1f, 0f), new Vector3(0.4f, 2f, 4f), ctx.Mat["Metal"], PrimitiveType.Cube);

        var items = ctx.WeaponCenter.Find("Items");
        Pickup(ctx, items, "Rifle", new Vector3(-2.4f, 1.35f, 0.8f), ctx.Mat["Metal"], PrimitiveType.Cube, new Vector3(0.9f, 0.12f, 0.24f), "Item_Rifle");
        Pickup(ctx, items, "Ammo Box", new Vector3(-2.4f, 1.35f, 0.1f), ctx.Mat["Green"], PrimitiveType.Cube, new Vector3(0.32f, 0.2f, 0.22f), "Item_AmmoBox");
        Pickup(ctx, items, "Tactical Suit", new Vector3(-2.2f, 0.55f, -1.4f), ctx.Mat["Cloth"], PrimitiveType.Capsule, new Vector3(0.5f, 0.9f, 0.35f), "Item_TacticalSuit");
        Pickup(ctx, items, "Grenades", new Vector3(-2.4f, 1.1f, -0.7f), ctx.Mat["Green"], PrimitiveType.Sphere, new Vector3(0.2f, 0.26f, 0.2f), "Item_Grenades", 3);
        Pickup(ctx, items, "Working Communication Device", new Vector3(3f, 1.1f, 0f), ctx.Mat["Dark"], PrimitiveType.Cube, new Vector3(0.45f, 0.3f, 0.3f), "Item_CommsDevice");
        Spawn(ctx.WeaponCenter, "Spawn_Player", new Vector3(-6f, 0.3f, -8f));
    }

    static void CreateBossArena(Ctx ctx)
    {
        ctx.BossArena = Location(ctx, "BossArena", new Vector3(30f, 0f, 10f), "Model_Arena", ctx.Mat["Blood"]);
        var model = ctx.BossArena.Find("Model_Arena");
        SolidMesh(Child(model, "Model_BloodPool"), "Pool", new Vector3(0f, 0.03f, 0f), new Vector3(8f, 0.02f, 7f), ctx.Mat["Blood"], PrimitiveType.Cube);
        SolidMesh(Child(model, "Model_Bear"), "BearBody", new Vector3(4f, 1.1f, 2f), new Vector3(1.6f, 1.4f, 2.6f), ctx.Mat["Dark"], PrimitiveType.Capsule);
        SolidMesh(Child(model, "Model_Bear"), "BearHead", new Vector3(4f, 1.5f, 3.4f), new Vector3(0.8f, 0.8f, 0.9f), ctx.Mat["Dark"], PrimitiveType.Sphere);
        Spawn(ctx.BossArena, "Spawn_Bear", new Vector3(4f, 0f, 2f));
    }

    static void CreateUniversityComms(Ctx ctx)
    {
        ctx.UniversityComms = Location(ctx, "UniversityComms", new Vector3(60f, 0f, 0f), "Model_Comms", ctx.Mat["Metal"]);
        var model = ctx.UniversityComms.Find("Model_Comms");
        SolidMesh(Child(model, "Model_Desk"), "Desk", new Vector3(0f, 0.8f, 0f), new Vector3(4f, 0.15f, 1.4f), ctx.Mat["Wood"], PrimitiveType.Cube);
        SolidMesh(Child(model, "Model_Terminal"), "Terminal", new Vector3(0f, 1.5f, -0.2f), new Vector3(1.4f, 1.2f, 0.3f), ctx.Mat["Dark"], PrimitiveType.Cube);
        SolidMesh(Child(model, "Model_Indicator"), "Indicator", new Vector3(1.5f, 1.3f, 0f), new Vector3(0.14f, 0.14f, 0.14f), ctx.Mat["Green"], PrimitiveType.Sphere);
        var items = ctx.UniversityComms.Find("Items");
        Pickup(ctx, items, "Medkit", new Vector3(58.5f, 0.35f, 1.2f), ctx.Mat["White"], PrimitiveType.Cube, new Vector3(0.3f, 0.22f, 0.22f), "Item_Medkit");
        Pickup(ctx, items, "Water Bottle", new Vector3(61.5f, 0.35f, 1.2f), ctx.Mat["Water"], PrimitiveType.Cylinder, new Vector3(0.22f, 0.22f, 0.22f), "Item_WaterBottle");
        Pickup(ctx, items, "Radio Parts Crate", new Vector3(60f, 0.35f, -1.6f), ctx.Mat["Metal"], PrimitiveType.Cube, new Vector3(0.38f, 0.28f, 0.3f), "Item_RadioPartsCrate");
    }

    static void CreateRescueApproach(Ctx ctx)
    {
        ctx.RescueApproach = Location(ctx, "RescueApproach", new Vector3(85f, 0f, -8f), "Model_Trail", ctx.Mat["Bark"]);
        var items = ctx.RescueApproach.Find("Items");
        Pickup(ctx, items, "Bandage", new Vector3(84f, 0.35f, -8.5f), ctx.Mat["White"], PrimitiveType.Cylinder, new Vector3(0.18f, 0.12f, 0.18f), "Item_Bandage");
        Pickup(ctx, items, "Canned Rations", new Vector3(86f, 0.35f, -8.5f), ctx.Mat["Gold"], PrimitiveType.Cylinder, new Vector3(0.28f, 0.18f, 0.28f), "Item_CannedRations");
        Spawn(ctx.RescueApproach, "Spawn_Helicopter", new Vector3(88f, 0f, -6f));
        var model = ctx.RescueApproach.Find("Model_Trail");
        for (int i = 0; i < 4; i++)
            SolidMesh(Child(model, "Model_Marker"), "Marker" + i, new Vector3(0f, 0.3f, -6f + i * 4f), new Vector3(0.18f, 0.6f, 0.18f), ctx.Mat["Wood"], PrimitiveType.Cube);
    }

    static void CreateDressing(Ctx ctx)
    {
        for (int i = 0; i < 12; i++)
        {
            float x = -8f + i * 9f;
            var tree = Child(ctx.World, "Prop_Tree");
            tree.position = new Vector3(x, 0f, 22f + (i % 3) * 4f);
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

    static void CreateTrigger(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.center = new Vector3(0f, 1.5f, 0f);
        box.size = new Vector3(7f, 3f, 7f);
    }

    static Transform Child(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    static void Spawn(Transform parent, string name, Vector3 localPos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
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

    static void Pickup(Ctx ctx, Transform parent, string itemName, Vector3 world, Material mat, PrimitiveType shape, Vector3 scale, string objectName, int amount = 1)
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
        so.FindProperty("amount").intValue = amount;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void ExportPrefabs(Ctx ctx)
    {
        ExportItems(ctx.WeaponCenter, "Assets/_Project/Prefabs/Act4/WeaponCenter");
        ExportItems(ctx.BossArena, "Assets/_Project/Prefabs/Act4/BossArena");
        ExportItems(ctx.UniversityComms, "Assets/_Project/Prefabs/Act4/UniversityComms");
        ExportItems(ctx.RescueApproach, "Assets/_Project/Prefabs/Act4/RescueApproach");
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        NestItemPrefabs(ctx.WeaponCenter, "Assets/_Project/Prefabs/Act4/WeaponCenter");
        NestItemPrefabs(ctx.BossArena, "Assets/_Project/Prefabs/Act4/BossArena");
        NestItemPrefabs(ctx.UniversityComms, "Assets/_Project/Prefabs/Act4/UniversityComms");
        NestItemPrefabs(ctx.RescueApproach, "Assets/_Project/Prefabs/Act4/RescueApproach");

        ExportLocation(ctx.WeaponCenter, "Assets/_Project/Prefabs/Act4/WeaponCenter/PF_WeaponCenter.prefab");
        ExportLocation(ctx.BossArena, "Assets/_Project/Prefabs/Act4/BossArena/PF_BossArena.prefab");
        ExportLocation(ctx.UniversityComms, "Assets/_Project/Prefabs/Act4/UniversityComms/PF_UniversityComms.prefab");
        ExportLocation(ctx.RescueApproach, "Assets/_Project/Prefabs/Act4/RescueApproach/PF_RescueApproach.prefab");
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
            string path = folder + "/PF_Item_" + Sanitize(itemName) + ".prefab";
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
            string path = folder + "/PF_Item_" + Sanitize(itemName) + ".prefab";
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
            case "Painkillers":
            case "Chocolates":
            case "Raw Meat":
                return true;
            default:
                return false;
        }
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
        const string act3 = "Assets/_Project/Scenes/Act3_Ambush.unity";
        var scenes = new List<EditorBuildSettingsScene>();
        foreach (var scene in EditorBuildSettings.scenes)
        {
            if (scene.path != ScenePath)
                scenes.Add(scene);
        }

        int act3Index = scenes.FindIndex(s => s.path == act3);
        var entry = new EditorBuildSettingsScene(ScenePath, true);
        int index = act3Index >= 0 ? act3Index + 1 : scenes.Count;
        scenes.Insert(index, entry);
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
