using System;
using System.Collections.Generic;
using System.IO;
using StarterAssets;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class Act2SceneBuilder
{
    const string ScenePath = "Assets/_Project/Scenes/Act2_University.unity";
    const string VolumePath = "Assets/_Project/Settings/Act2VolumeProfile.asset";
    const string ParticleMatPath = "Assets/_Project/Materials/Act2/Spark.mat";
    const string MatDir = "Assets/_Project/Materials/Act2";

    const float South = 46f;
    const float North = 108f;
    const float West = -18f;
    const float East = 18f;
    const float Gap = 1.6f;
    const float DoorTop = 2.2f;

    sealed class Ctx
    {
        public Transform World;
        public Transform University;
        public Dictionary<string, Material> Mat;
        public TMP_FontAsset Font;
        public SimpleSfxPlayer Sfx;
        public ObjectiveManager Objectives;
        public Act2FlowManager Flow;
        public DamageVignette Vignette;
        public Volume Volume;
        public TMP_Text Prompt;
        public TMP_Text ObjectiveText;
        public TMP_Text InventoryText;
        public TMP_Text CompassText;
        public TMP_Text DeathText;
        public TMP_Text CompleteHint;
        public TMP_Text SubtitleText;
        public GameObject Crosshair;
        public GameObject Pause;
        public GameObject Death;
        public GameObject Complete;
        public GameObject Map;
        public GameObject SubtitlePanel;
        public RectTransform MapArea;
        public Image HealthFill;
        public Image StaminaFill;
        public GameObject PlayerRoot;
        public FirstPersonController Fpc;
        public SimpleInventory Inventory;
        public PlayerInjuryStatus Injury;
        public PlayerInteractor Interactor;
        public StarterAssetsInputs Inputs;
        public PlayerVitals Vitals;
        public MapUI MapUi;
        public CompassHUD Compass;
        public PowerBox PowerBox;
        public UniversityEntrance Entrance;
        public CommsControlTerminal Comms;
        public Light[] InteriorLights;
        public Transform Zones;
        public Transform MaintenanceShed1;
        public Transform Lab1;
        public Transform CommsRoom;
        public Transform TrailMark;
        public Transform ShedMark;
        public Transform GenMark;
        public Transform EntranceMark;
        public Transform LabMark;
        public Transform PrisonMark;
        public Transform CommsMark;
        public Transform CrashMark;
    }

    [MenuItem("Last Signal/Build Act 2 University Scene")]
    public static void Build()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("Exit Play Mode before building Act 2.");
            return;
        }

        try
        {
            EditorUtility.DisplayProgressBar("Last Signal", "Preparing Act 2 scene", 0.05f);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var ctx = new Ctx();
            PrepareOutput();
            ctx.Font = FindFont();
            ctx.Mat = CreateMaterials();

            EditorUtility.DisplayProgressBar("Last Signal", "Lighting, player, HUD", 0.25f);
            ctx.World = new GameObject("Act2_University").transform;
            CreateLighting(ctx);
            CreateSystems(ctx);
            CreatePlayer(ctx);
            CreateUi(ctx);

            EditorUtility.DisplayProgressBar("Last Signal", "Building the university", 0.55f);
            CreateApproach(ctx);
            CreateSheds(ctx);
            CreateUniversity(ctx);
            Wire(ctx);

            EditorUtility.DisplayProgressBar("Last Signal", "Exporting location prefabs", 0.85f);
            ExportPrefabs(ctx);

            EditorUtility.DisplayProgressBar("Last Signal", "Saving Act 2", 0.9f);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            int buildIndex = AddBuildScene();
            AssetDatabase.SaveAssets();
            Debug.Log("Built Act 2 at " + ScenePath + " (buildIndex " + buildIndex + "). Controls: WASD, mouse, E, M, F/L flashlight, Esc pause, R restart, N next act.");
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

    static void PrepareOutput()
    {
        EnsureFolder(MatDir);
        EnsureFolder("Assets/_Project/Settings");
        EnsureFolder("Assets/_Project/Scenes");
        EnsureProjectFolders();
        DeleteAsset(ScenePath);
        DeleteAsset(VolumePath);
        DeleteAsset(ParticleMatPath);
        string[] names =
        {
            "Concrete", "Trail", "Courtyard", "Facade", "Interior", "Ceiling", "Wood", "Metal",
            "MetalDark", "Door", "Amber", "Blood", "Tank", "GlowCyan", "GlowGreen", "Bar",
            "Scratch", "Red", "Dark", "Rock", "Bark", "Leaf", "Glass", "White"
        };
        for (int i = 0; i < names.Length; i++)
            DeleteAsset(MatDir + "/" + names[i] + ".mat");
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
            "Assets/_Project/Prefabs/Act1/ArmyCamp1",
            "Assets/_Project/Prefabs/Act1/TrapPit",
            "Assets/_Project/Prefabs/Act1/CrashStart",
            "Assets/_Project/Prefabs/Act1/Rations1",
            "Assets/_Project/Prefabs/Act1/Wildlife",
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

    static void DeleteAsset(string path)
    {
        if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path) != null)
            AssetDatabase.DeleteAsset(path);
    }

    static void ExportPrefabs(Ctx ctx)
    {
        try
        {
            ExportItemPrefabs(ctx.MaintenanceShed1, "Assets/_Project/Prefabs/Act2/MaintenanceShed1");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            NestItemPrefabs(ctx.MaintenanceShed1, "Assets/_Project/Prefabs/Act2/MaintenanceShed1");

            ExportLocationPrefab(ctx.MaintenanceShed1, "Assets/_Project/Prefabs/Act2/MaintenanceShed1/PF_MaintenanceShed1.prefab");
            ExportLocationPrefab(ctx.University, "Assets/_Project/Prefabs/Act2/University/PF_University.prefab");
            ExportLocationPrefab(ctx.Lab1, "Assets/_Project/Prefabs/Act2/University/PF_Lab1.prefab");
            ExportLocationPrefab(ctx.CommsRoom, "Assets/_Project/Prefabs/Act2/University/PF_CommsRoom.prefab");
            var generator = ctx.World.Find("Generator");
            if (generator != null)
                ExportLocationPrefab(generator, "Assets/_Project/Prefabs/Act2/Generator/PF_Generator.prefab");
            var shed = ctx.World.Find("GeneratorShed");
            if (shed != null)
                ExportLocationPrefab(shed, "Assets/_Project/Prefabs/Act2/Generator/PF_GeneratorShed.prefab");
            for (int i = 1; i <= 3; i++)
            {
                var cell = ctx.World.Find("Cell" + i);
                if (cell != null)
                    ExportLocationPrefab(cell, "Assets/_Project/Prefabs/Act2/University/PF_Cell" + i + ".prefab");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
        catch (Exception ex)
        {
            Debug.LogWarning("Act 2 prefab export skipped: " + ex.Message);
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
            var copy = UnityEngine.Object.Instantiate(item.gameObject);
            copy.name = item.name;
            copy.transform.SetParent(null, false);
            PrefabUtility.SaveAsPrefabAsset(copy, path);
            UnityEngine.Object.DestroyImmediate(copy);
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
            UnityEngine.Object.DestroyImmediate(item.gameObject);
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

    static Dictionary<string, Material> CreateMaterials()
    {
        var map = new Dictionary<string, Material>();
        map["Concrete"] = MakeLit("Concrete", new Color(0.28f, 0.28f, 0.3f), 0.12f);
        map["Trail"] = MakeLit("Trail", new Color(0.32f, 0.26f, 0.16f), 0.08f);
        map["Courtyard"] = MakeLit("Courtyard", new Color(0.34f, 0.34f, 0.36f), 0.16f);
        map["Facade"] = MakeLit("Facade", new Color(0.42f, 0.44f, 0.48f), 0.22f);
        map["Interior"] = MakeLit("Interior", new Color(0.22f, 0.23f, 0.25f), 0.14f);
        map["Ceiling"] = MakeLit("Ceiling", new Color(0.16f, 0.16f, 0.18f), 0.1f);
        map["Wood"] = MakeLit("Wood", new Color(0.36f, 0.24f, 0.12f), 0.16f);
        map["Metal"] = MakeLit("Metal", new Color(0.45f, 0.48f, 0.5f), 0.55f);
        map["MetalDark"] = MakeLit("MetalDark", new Color(0.18f, 0.19f, 0.2f), 0.4f);
        map["Door"] = MakeLit("Door", new Color(0.25f, 0.28f, 0.32f), 0.35f);
        map["Amber"] = MakeEmissive("Amber", new Color(0.55f, 0.28f, 0.05f), new Color(1.4f, 0.55f, 0.05f));
        map["Blood"] = MakeLit("Blood", new Color(0.32f, 0.03f, 0.03f), 0.25f);
        map["Tank"] = MakeEmissive("Tank", new Color(0.08f, 0.16f, 0.16f), new Color(0.05f, 0.9f, 0.7f));
        map["GlowCyan"] = MakeEmissive("GlowCyan", new Color(0.1f, 0.35f, 0.38f), new Color(0.15f, 1.4f, 1.3f));
        map["GlowGreen"] = MakeEmissive("GlowGreen", new Color(0.08f, 0.28f, 0.12f), new Color(0.2f, 1.5f, 0.35f));
        map["Bar"] = MakeLit("Bar", new Color(0.12f, 0.12f, 0.13f), 0.45f);
        map["Scratch"] = MakeLit("Scratch", new Color(0.55f, 0.5f, 0.42f), 0.2f);
        map["Red"] = MakeLit("Red", new Color(0.55f, 0.08f, 0.06f), 0.3f);
        map["Dark"] = MakeLit("Dark", new Color(0.07f, 0.07f, 0.08f), 0.2f);
        map["Rock"] = MakeLit("Rock", new Color(0.3f, 0.3f, 0.28f), 0.12f);
        map["Bark"] = MakeLit("Bark", new Color(0.28f, 0.18f, 0.1f), 0.12f);
        map["Leaf"] = MakeLit("Leaf", new Color(0.12f, 0.22f, 0.1f), 0.1f);
        map["Glass"] = MakeLit("Glass", new Color(0.55f, 0.7f, 0.75f), 0.7f);
        map["White"] = MakeLit("White", new Color(0.82f, 0.84f, 0.86f), 0.2f);
        return map;
    }

    static T AddVolumeComponent<T>(VolumeProfile profile) where T : VolumeComponent
    {
        var component = profile.Add<T>(true);
        if (component != null && !EditorUtility.IsPersistent(component))
            AssetDatabase.AddObjectToAsset(component, profile);
        return component;
    }

    static Material MakeLit(string name, Color color, float smooth)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            throw new InvalidOperationException("URP Lit shader was not found.");

        var mat = new Material(shader) { name = name };
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Smoothness", smooth);
        string path = MatDir + "/" + name + ".mat";
        DeleteAsset(path);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    static Material MakeEmissive(string name, Color color, Color emission)
    {
        var mat = MakeLit(name, color, 0.45f);
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", emission);
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void CreateLighting(Ctx ctx)
    {
        var sunGo = new GameObject("Sun");
        var sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.88f;
        sun.intensity = 0.85f;
        sun.color = new Color(0.7f, 0.75f, 0.86f);
        sun.transform.rotation = Quaternion.Euler(32f, 18f, 0f);
        sun.lightmapBakeType = LightmapBakeType.Realtime;
        RenderSettings.sun = sun;

        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.09f, 0.095f, 0.11f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.01f;
        RenderSettings.fogColor = new Color(0.32f, 0.35f, 0.42f);

        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, VolumePath);
        var tonemap = AddVolumeComponent<Tonemapping>(profile);
        tonemap.mode.Override(TonemappingMode.ACES);
        var bloom = AddVolumeComponent<Bloom>(profile);
        bloom.threshold.Override(0.85f);
        bloom.intensity.Override(0.42f);
        bloom.scatter.Override(0.62f);
        var vignette = AddVolumeComponent<Vignette>(profile);
        vignette.intensity.Override(0.26f);
        vignette.smoothness.Override(0.45f);
        vignette.color.Override(Color.black);
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();

        var volumeGo = new GameObject("GlobalVolume");
        var volume = volumeGo.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 10f;
        volume.sharedProfile = profile;
        ctx.Volume = volume;
    }

    static void CreateSystems(Ctx ctx)
    {
        var systems = new GameObject("Act2Systems");
        ctx.Sfx = systems.AddComponent<SimpleSfxPlayer>();
        ctx.Objectives = systems.AddComponent<ObjectiveManager>();
        ctx.Flow = systems.AddComponent<Act2FlowManager>();
        ctx.Vignette = systems.AddComponent<DamageVignette>();
    }

    static void CreatePlayer(Ctx ctx)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/FPP_Player.prefab");
        if (prefab == null)
            throw new FileNotFoundException("Missing Assets/_Project/Prefabs/FPP_Player.prefab");

        ctx.PlayerRoot = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        ctx.PlayerRoot.transform.position = new Vector3(0f, 0.15f, 5f);
        ctx.PlayerRoot.transform.rotation = Quaternion.identity;
        ctx.Fpc = ctx.PlayerRoot.GetComponentInChildren<FirstPersonController>(true);
        ctx.Inventory = ctx.PlayerRoot.GetComponentInChildren<SimpleInventory>(true);
        ctx.Injury = ctx.PlayerRoot.GetComponentInChildren<PlayerInjuryStatus>(true);
        ctx.Interactor = ctx.PlayerRoot.GetComponentInChildren<PlayerInteractor>(true);
        ctx.Inputs = ctx.PlayerRoot.GetComponentInChildren<StarterAssetsInputs>(true);
        ctx.Vitals = ctx.Fpc.gameObject.AddComponent<PlayerVitals>();

        var injury = new SerializedObject(ctx.Injury);
        injury.FindProperty("requireBookToCraft").boolValue = true;
        injury.FindProperty("startInjured").boolValue = false;
        injury.FindProperty("publishObjectives").boolValue = false;
        injury.ApplyModifiedPropertiesWithoutUndo();

        Camera cam = null;
        var cameras = ctx.PlayerRoot.GetComponentsInChildren<Camera>(true);
        for (int i = 0; i < cameras.Length; i++)
        {
            if (cameras[i].CompareTag("MainCamera"))
                cam = cameras[i];
        }

        if (cam == null)
            throw new InvalidOperationException("FPP_Player has no MainCamera.");

        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.32f, 0.35f, 0.42f);

        var flashGo = new GameObject("Flashlight");
        var light = flashGo.AddComponent<Light>();
        light.type = LightType.Spot;
        light.color = new Color(1f, 0.96f, 0.88f);
        light.intensity = 16f;
        light.range = 22f;
        light.spotAngle = 52f;
        light.innerSpotAngle = 28f;
        light.shadows = LightShadows.None;
        var flash = flashGo.AddComponent<FlashlightController>();
        var so = new SerializedObject(flash);
        so.FindProperty("follow").objectReferenceValue = cam.transform;
        so.FindProperty("spotlight").objectReferenceValue = light;
        so.FindProperty("startOn").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();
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

        var events = new GameObject("EventSystem");
        events.AddComponent<EventSystem>();
        events.AddComponent<InputSystemUIInputModule>();

        ctx.Crosshair = ImageGo("Crosshair", canvasGo.transform, new Color(1f, 1f, 1f, 0.9f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(6f, 6f));
        ctx.Prompt = Label(ctx, "PromptText", canvasGo.transform, string.Empty, new Vector2(0.5f, 0.5f), new Vector2(0f, -70f), new Vector2(1100f, 48f), 26f, Color.white, TextAlignmentOptions.Center);
        ctx.CompassText = Label(ctx, "CompassText", canvasGo.transform, "N  0°", new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(280f, 40f), 30f, new Color(0.95f, 0.9f, 0.7f), TextAlignmentOptions.Center);
        ctx.CompassText.gameObject.SetActive(false);

        var healthBg = ImageGo("HealthBar", canvasGo.transform, new Color(0.05f, 0.05f, 0.05f, 0.7f), new Vector2(0f, 1f), new Vector2(24f, -24f), new Vector2(280f, 18f));
        ctx.HealthFill = ChildFill(healthBg, new Color(0.75f, 0.16f, 0.12f));
        var staminaBg = ImageGo("StaminaBar", canvasGo.transform, new Color(0.05f, 0.05f, 0.05f, 0.7f), new Vector2(0f, 1f), new Vector2(24f, -48f), new Vector2(280f, 18f));
        ctx.StaminaFill = ChildFill(staminaBg, new Color(0.85f, 0.72f, 0.2f));
        Label(ctx, "HealthLabel", canvasGo.transform, "Health", new Vector2(0f, 1f), new Vector2(310f, -24f), new Vector2(120f, 18f), 16f, Color.white, TextAlignmentOptions.MidlineLeft);
        Label(ctx, "StaminaLabel", canvasGo.transform, "Stamina", new Vector2(0f, 1f), new Vector2(310f, -48f), new Vector2(120f, 18f), 16f, Color.white, TextAlignmentOptions.MidlineLeft);

        ctx.ObjectiveText = Label(ctx, "ObjectiveText", canvasGo.transform, "Objective: Follow the approach trail to the University", new Vector2(0f, 1f), new Vector2(24f, -78f), new Vector2(900f, 140f), 22f, Color.white, TextAlignmentOptions.TopLeft);
        ctx.InventoryText = Label(ctx, "InventoryText", canvasGo.transform, "Inventory:\n(Empty)", new Vector2(0f, 0f), new Vector2(24f, 24f), new Vector2(420f, 220f), 20f, Color.white, TextAlignmentOptions.BottomLeft);
        Label(ctx, "ControlHint", canvasGo.transform, "E  Interact\nM  Map\nF/L  Flashlight\nEsc  Pause", new Vector2(1f, 0f), new Vector2(-24f, 24f), new Vector2(280f, 120f), 20f, new Color(0.9f, 0.9f, 0.9f), TextAlignmentOptions.BottomRight);

        var overlay = ImageGo("DamageVignette", canvasGo.transform, new Color(0.65f, 0.02f, 0.02f, 0f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920f, 1080f));
        Stretch(overlay.GetComponent<RectTransform>());
        SetObject(ctx.Vignette, "overlay", overlay.GetComponent<Image>());
        SetObject(ctx.Vignette, "volume", ctx.Volume);
        SetFloat(ctx.Vignette, "restingIntensity", 0.26f);

        ctx.SubtitlePanel = ImageGo("SubtitlePanel", canvasGo.transform, new Color(0f, 0f, 0f, 0.72f), new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(1500f, 120f));
        ctx.SubtitleText = Label(ctx, "SubtitleText", ctx.SubtitlePanel.transform, string.Empty, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1420f, 100f), 26f, new Color(0.95f, 0.9f, 0.75f), TextAlignmentOptions.Center);
        ctx.SubtitlePanel.SetActive(false);

        ctx.Map = Panel(ctx, "MapPanel", canvasGo.transform, new Color(0.04f, 0.05f, 0.07f, 0.92f));
        Label(ctx, "MapTitle", ctx.Map.transform, "UNIVERSITY MAP", new Vector2(0.5f, 1f), new Vector2(0f, -36f), new Vector2(800f, 40f), 32f, new Color(0.85f, 0.9f, 0.95f), TextAlignmentOptions.Center);
        var area = ImageGo("MapArea", ctx.Map.transform, new Color(0.1f, 0.12f, 0.14f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(760f, 760f));
        ctx.MapArea = area.GetComponent<RectTransform>();
        Label(ctx, "MapHint", ctx.Map.transform, "M or Esc to close", new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(500f, 30f), 20f, Color.white, TextAlignmentOptions.Center);
        ctx.Map.SetActive(false);

        ctx.Pause = Panel(ctx, "PausePanel", canvasGo.transform, new Color(0f, 0f, 0f, 0.72f));
        Label(ctx, "PauseText", ctx.Pause.transform, "PAUSED\n\nEsc  Resume\nR  Restart Act 2\nQ  Quit", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 360f), 40f, Color.white, TextAlignmentOptions.Center);
        ctx.Pause.SetActive(false);

        ctx.Death = Panel(ctx, "YouDiedPanel", canvasGo.transform, new Color(0.15f, 0f, 0f, 0.78f));
        ctx.DeathText = Label(ctx, "YouDiedText", ctx.Death.transform, "You Died", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800f, 120f), 64f, Color.white, TextAlignmentOptions.Center);
        ctx.Death.SetActive(false);

        ctx.Complete = Panel(ctx, "ActCompletePanel", canvasGo.transform, new Color(0.02f, 0.03f, 0.05f, 0.84f));
        Label(ctx, "CompleteTitle", ctx.Complete.transform, "ACT 2 COMPLETE — Crash Site Coordinates Acquired", new Vector2(0.5f, 0.5f), new Vector2(0f, 48f), new Vector2(1600f, 90f), 40f, new Color(1f, 0.88f, 0.62f), TextAlignmentOptions.Center);
        ctx.CompleteHint = Label(ctx, "CompleteHint", ctx.Complete.transform, "R  Replay Act 2\nN  Act 3", new Vector2(0.5f, 0.5f), new Vector2(0f, -50f), new Vector2(700f, 110f), 28f, Color.white, TextAlignmentOptions.Center);
        ctx.Complete.SetActive(false);

        ctx.Compass = canvasGo.AddComponent<CompassHUD>();
        ctx.MapUi = canvasGo.AddComponent<MapUI>();
    }

    static void CreateApproach(Ctx ctx)
    {
        ctx.Zones = new GameObject("_Zones").transform;
        ctx.Zones.SetParent(ctx.World, false);

        Wall(ctx.World, "Ground", new Vector3(0f, -0.5f, 55f), new Vector3(90f, 1f, 150f), ctx.Mat["Concrete"]);

        Decal(ctx.World, "ApproachTrail", new Vector3(0f, 0.02f, 22f), new Vector3(5.4f, 0.03f, 40f), ctx.Mat["Trail"], 0f);
        Decal(ctx.World, "CourtyardPad", new Vector3(0f, 0.02f, 37f), new Vector3(30f, 0.03f, 16f), ctx.Mat["Courtyard"], 0f);

        Vector3[] trees =
        {
            new Vector3(-9f, 0f, 2f), new Vector3(10f, 0f, 1f), new Vector3(-12f, 0f, 11f),
            new Vector3(11f, 0f, 12f), new Vector3(-8f, 0f, 20f), new Vector3(9f, 0f, 21f),
            new Vector3(-24f, 0f, 16f), new Vector3(25f, 0f, 18f), new Vector3(-26f, 0f, 34f),
            new Vector3(26f, 0f, 36f), new Vector3(-23f, 0f, 52f), new Vector3(24f, 0f, 58f)
        };
        for (int i = 0; i < trees.Length; i++)
            CreateTree(ctx, trees[i]);

        float[] rockZ = { 9f, 15f, 23f, 31f };
        for (int i = 0; i < rockZ.Length; i++)
        {
            CreateRock(ctx, new Vector3(-4.6f, 0.35f, rockZ[i]));
            CreateRock(ctx, new Vector3(4.7f, 0.35f, rockZ[i] + 2f));
        }

        Column(ctx, new Vector3(-4.8f, 0f, 43.6f));
        Column(ctx, new Vector3(4.8f, 0f, 43.6f));
        PointLight(ctx.World, "EntranceLamp", new Vector3(0f, 4.7f, 44.2f), new Color(0.7f, 0.78f, 0.9f), 1.3f, 11f, true);

        ctx.TrailMark = Marker(ctx, "Zone_ApproachTrail", new Vector3(0f, 1f, 14f));
        ctx.EntranceMark = Marker(ctx, "Zone_UniversityEntrance", new Vector3(0f, 1f, 44f));
        ctx.CrashMark = Marker(ctx, "Zone_CrashSite", new Vector3(-22f, 1f, -8f));
        ctx.ShedMark = Marker(ctx, "Zone_MaintenanceShed1", new Vector3(-16f, 1f, 24f));
        ctx.GenMark = Marker(ctx, "Zone_PowerBox", new Vector3(2.1f, 1f, 45.6f));
        ctx.LabMark = Marker(ctx, "Zone_Lab1", new Vector3(10.5f, 1f, 72f));
        ctx.PrisonMark = Marker(ctx, "Zone_PrisonCells", new Vector3(0.2f, 1f, 89f));
        ctx.CommsMark = Marker(ctx, "Zone_CommsRoom", new Vector3(0f, 1f, 103.5f));
    }

    static void CreateSheds(Ctx ctx)
    {
        ctx.MaintenanceShed1 = BuildShed(ctx, "MaintenanceShed1", -16f, 24f, true);
        var items = ctx.MaintenanceShed1.Find("Items");
        var battery = CreatePickup(ctx, items, "Power Battery", new Vector3(-14.4f, 0.42f, 24f), ctx.Mat["Amber"], PrimitiveType.Cube, new Vector3(0.34f, 0.48f, 0.24f), "Item_PowerBattery");
        var batteryVisual = battery.transform.Find("Model_Mesh");
        SolidMesh(batteryVisual, "Terminal", new Vector3(0f, 0.27f, 0f), new Vector3(0.15f, 0.07f, 0.13f), ctx.Mat["MetalDark"], PrimitiveType.Cube);
        PointLight(battery.transform, "BatteryHintLight", new Vector3(0f, 0.55f, 0f), new Color(0.35f, 0.9f, 1f), 0.65f, 2.6f, true);
        CreateTrigger(ctx.MaintenanceShed1, "Trigger_Enter");
    }

    static Transform BuildShed(Ctx ctx, string name, float cx, float cz, bool openingOnMaxX)
    {
        var root = new GameObject(name).transform;
        root.SetParent(ctx.World, false);
        const float hx = 3.6f;
        const float hz = 3.3f;
        const float t = 0.35f;
        const float h = 3.4f;
        float minX = cx - hx;
        float maxX = cx + hx;
        float minZ = cz - hz;
        float maxZ = cz + hz;
        Wall(root, "South", new Vector3(cx, h * 0.5f, minZ), new Vector3(hx * 2f, h, t), ctx.Mat["Wood"]);
        Wall(root, "North", new Vector3(cx, h * 0.5f, maxZ), new Vector3(hx * 2f, h, t), ctx.Mat["Wood"]);
        float doorMin = cz - Gap;
        float doorMax = cz + Gap;
        if (openingOnMaxX)
        {
            Wall(root, "West", new Vector3(minX, h * 0.5f, cz), new Vector3(t, h, hz * 2f), ctx.Mat["Wood"]);
            GapWallZ(root, "East", maxX, h * 0.5f, h, t, minZ, maxZ, doorMin, doorMax, ctx.Mat["Wood"]);
        }
        else
        {
            Wall(root, "East", new Vector3(maxX, h * 0.5f, cz), new Vector3(t, h, hz * 2f), ctx.Mat["Wood"]);
            GapWallZ(root, "West", minX, h * 0.5f, h, t, minZ, maxZ, doorMin, doorMax, ctx.Mat["Wood"]);
        }

        Wall(root, "Roof", new Vector3(cx, 3.52f, cz), new Vector3(hx * 2f + 0.4f, 0.24f, hz * 2f + 0.4f), ctx.Mat["Wood"]);
        PointLight(root, "ShedPractical", new Vector3(cx, 2.7f, cz), new Color(1f, 0.78f, 0.45f), 0.75f, 7f, true);
        Child(root, "Items");
        return root;
    }

    static void CreateUniversity(Ctx ctx)
    {
        var uni = new GameObject("University").transform;
        uni.SetParent(ctx.World, false);
        uni.position = new Vector3(0f, SampleSceneGroundY(ctx.World, 0f, 77f), 0f);
        ctx.University = uni;
        Child(uni, "Items");

        const float t = 0.45f;
        const float h = 7.2f;
        bool hasBuildingModel = TryCreateUniversityModel(uni);
        if (hasBuildingModel)
        {
            CreateUniversityCollision(uni);
        }
        else
        {
            GapWallX(uni, "ShellSouth", South, 3.6f, h, t, West, East, -0.7f, 0.7f, ctx.Mat["Facade"]);
            Wall(uni, "ShellLintel", new Vector3(0f, (DoorTop + h) * 0.5f, South), new Vector3(1.4f, h - DoorTop, t), ctx.Mat["Facade"]);
            Wall(uni, "ShellWest", new Vector3(West, 3.6f, (South + North) * 0.5f), new Vector3(t, h, North - South), ctx.Mat["Facade"]);
            Wall(uni, "ShellEast", new Vector3(East, 3.6f, (South + North) * 0.5f), new Vector3(t, h, North - South), ctx.Mat["Facade"]);
            Wall(uni, "ShellNorth", new Vector3(0f, 3.6f, North), new Vector3(East - West, h, t), ctx.Mat["Facade"]);
            Wall(uni, "Roof", new Vector3(0f, 7.28f, 77f), new Vector3(36.8f, 0.28f, 62.4f), ctx.Mat["Facade"]);
        }
        Decal(uni, "InteriorFloor", new Vector3(0f, 0.015f, 77f), new Vector3(35.2f, 0.02f, 61.2f), ctx.Mat["Interior"], 0f);
        Wall(uni, "InteriorCeiling", new Vector3(0f, 4.08f, 77f), new Vector3(35.4f, 0.22f, 61.6f), ctx.Mat["Ceiling"]);

        for (int i = 0; i < 3; i++)
        {
            float x = -10f + i * 7f;
            if (Mathf.Abs(x) < 2.2f)
                continue;
            Decal(uni, "Window" + i, new Vector3(x, 3.2f, 45.72f), new Vector3(1.8f, 1.5f, 0.08f), ctx.Mat["Glass"], 0f);
        }

        WorldSign(ctx, uni, "UniversitySign", "UNIVERSITY", new Vector3(0f, 5.85f, 45.62f), 180f);

        CreateEntrance(ctx, uni);
        CreatePowerBox(ctx, uni);
        CreateInterior(ctx, uni);
        SetBuildingBatchingStatic(uni);
    }

    static bool TryCreateUniversityModel(Transform university)
    {
        const string modelFolder = "Assets/_Project/Art/Act2/University";
        string[] modelGuids = AssetDatabase.FindAssets("t:Model", new[] { modelFolder });
        for (int i = 0; i < modelGuids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(modelGuids[i]);
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null)
                continue;

            GameObject instance = PrefabUtility.InstantiatePrefab(asset, university) as GameObject;
            if (instance == null)
                continue;
            instance.name = "PUBG_University_Exterior";
            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                instance.SetActive(false);
                continue;
            }

            Bounds bounds = renderers[0].bounds;
            for (int r = 1; r < renderers.Length; r++)
                bounds.Encapsulate(renderers[r].bounds);
            if (bounds.size.x < 0.01f || bounds.size.y < 0.01f || bounds.size.z < 0.01f)
                continue;

            float fit = Mathf.Min((East - West) / bounds.size.x, (North - South) / bounds.size.z, 7.2f / bounds.size.y);
            instance.transform.localScale *= fit;
            bounds = renderers[0].bounds;
            for (int r = 1; r < renderers.Length; r++)
                bounds.Encapsulate(renderers[r].bounds);
            instance.transform.position += new Vector3(-bounds.center.x, -bounds.min.y, 77f - bounds.center.z);

            Collider[] importedColliders = instance.GetComponentsInChildren<Collider>(true);
            for (int c = 0; c < importedColliders.Length; c++)
                importedColliders[c].enabled = false;
            Transform[] parts = instance.GetComponentsInChildren<Transform>(true);
            for (int p = 0; p < parts.Length; p++)
            {
                if (parts[p].name.IndexOf("door", StringComparison.OrdinalIgnoreCase) >= 0)
                    parts[p].gameObject.SetActive(false);
            }
            return true;
        }

        return false;
    }

    static float SampleSceneGroundY(Transform world, float x, float z)
    {
        Terrain[] terrains = Terrain.activeTerrains;
        for (int i = 0; i < terrains.Length; i++)
        {
            Terrain terrain = terrains[i];
            if (terrain == null || terrain.gameObject.scene != world.gameObject.scene)
                continue;
            Vector3 point = new Vector3(x, 0f, z);
            Vector3 origin = terrain.transform.position;
            Vector3 size = terrain.terrainData.size;
            if (point.x < origin.x || point.x > origin.x + size.x || point.z < origin.z || point.z > origin.z + size.z)
                continue;
            point.y = terrain.SampleHeight(point) + origin.y;
            return point.y;
        }
        return 0f;
    }

    static void CreateUniversityCollision(Transform university)
    {
        const float h = 7.2f;
        const float t = 0.45f;
        AddBuildingCollider(university, "WallCollisionWest", new Vector3(West - t * 0.5f, h * 0.5f, 77f), new Vector3(t, h, North - South));
        AddBuildingCollider(university, "WallCollisionEast", new Vector3(East + t * 0.5f, h * 0.5f, 77f), new Vector3(t, h, North - South));
        AddBuildingCollider(university, "WallCollisionNorth", new Vector3(0f, h * 0.5f, North + t * 0.5f), new Vector3(East - West, h, t));
        AddBuildingCollider(university, "WallCollisionSouthLeft", new Vector3((West - 0.7f) * 0.5f, h * 0.5f, South), new Vector3(West + 0.7f, h, t));
        AddBuildingCollider(university, "WallCollisionSouthRight", new Vector3((East + 0.7f) * 0.5f, h * 0.5f, South), new Vector3(East - 0.7f, h, t));
        AddBuildingCollider(university, "WallCollisionDoorHeader", new Vector3(0f, (h + DoorTop) * 0.5f, South), new Vector3(1.4f, h - DoorTop, t));
    }

    static void AddBuildingCollider(Transform parent, string name, Vector3 center, Vector3 size)
    {
        var wall = new GameObject(name);
        wall.transform.SetParent(parent, false);
        wall.transform.localPosition = center;
        wall.AddComponent<BoxCollider>().size = size;
    }

    static void SetBuildingBatchingStatic(Transform building)
    {
        Renderer[] renderers = building.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i].GetComponentInParent<UniversityEntrance>() != null
                || renderers[i].GetComponentInParent<PowerBox>() != null)
                continue;
            GameObjectUtility.SetStaticEditorFlags(renderers[i].gameObject, StaticEditorFlags.BatchingStatic);
        }
    }

    static void CreateEntrance(Ctx ctx, Transform uni)
    {
        var go = new GameObject("UniversityEntrance");
        go.transform.SetParent(uni, false);
        var visual = Child(go.transform, "Model_Doors");
        var left = new GameObject("LeftHinge").transform;
        left.SetParent(visual, false);
        left.localPosition = new Vector3(-0.7f, 0f, South);
        SolidMesh(left, "Door", new Vector3(0.35f, 1.1f, 0.02f), new Vector3(0.7f, 2.2f, 0.12f), ctx.Mat["Door"], PrimitiveType.Cube);
        var right = new GameObject("RightHinge").transform;
        right.SetParent(visual, false);
        right.localPosition = new Vector3(0.7f, 0f, South);
        SolidMesh(right, "Door", new Vector3(-0.35f, 1.1f, 0.02f), new Vector3(0.7f, 2.2f, 0.12f), ctx.Mat["Door"], PrimitiveType.Cube);

        var blocker = go.AddComponent<BoxCollider>();
        blocker.center = new Vector3(0f, 1.1f, South);
        blocker.size = new Vector3(1.4f, 2.2f, 0.55f);
        var approach = go.AddComponent<BoxCollider>();
        approach.isTrigger = true;
        approach.center = new Vector3(0f, 1.1f, 43.5f);
        approach.size = new Vector3(4.2f, 2.2f, 3.2f);

        ctx.Entrance = go.AddComponent<UniversityEntrance>();
        var so = new SerializedObject(ctx.Entrance);
        so.FindProperty("doorBlocker").objectReferenceValue = blocker;
        so.FindProperty("approachTrigger").objectReferenceValue = approach;
        so.FindProperty("leftHinge").objectReferenceValue = left;
        so.FindProperty("rightHinge").objectReferenceValue = right;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void CreatePowerBox(Ctx ctx, Transform uni)
    {
        var go = new GameObject("PowerBox");
        go.transform.SetParent(uni, false);
        go.transform.localPosition = new Vector3(1.65f, 0f, 45.55f);
        var visual = Child(go.transform, "Model_PowerBox");
        SolidMesh(visual, "Housing", new Vector3(0f, 1.05f, 0f), new Vector3(0.7f, 1.2f, 0.32f), ctx.Mat["MetalDark"], PrimitiveType.Cube);
        var indicator = SolidMesh(visual, "Indicator", new Vector3(0f, 1.45f, -0.18f), new Vector3(0.17f, 0.17f, 0.08f), ctx.Mat["Amber"], PrimitiveType.Sphere);
        var collider = go.AddComponent<BoxCollider>();
        collider.center = new Vector3(0f, 1.05f, 0f);
        collider.size = new Vector3(0.9f, 1.4f, 0.55f);
        Light indicatorLight = PointLight(go.transform, "PowerBoxIndicator", new Vector3(0f, 1.55f, -0.24f), new Color(0.3f, 0.95f, 0.65f), 1.2f, 3f, false);
        ctx.PowerBox = go.AddComponent<PowerBox>();
        var so = new SerializedObject(ctx.PowerBox);
        so.FindProperty("inventory").objectReferenceValue = ctx.Inventory;
        so.FindProperty("entrance").objectReferenceValue = ctx.Entrance;
        so.FindProperty("indicatorLight").objectReferenceValue = indicatorLight;
        so.FindProperty("indicatorRenderer").objectReferenceValue = indicator.GetComponent<Renderer>();
        so.FindProperty("sfx").objectReferenceValue = ctx.Sfx;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void CreateInterior(Ctx ctx, Transform uni)
    {
        const float t = 0.4f;
        const float h = 4f;
        const float y = 2f;
        GapWallX(uni, "LobbyNorth", 64f, y, h, t, -17.6f, 17.6f, -Gap, Gap, ctx.Mat["Interior"]);
        Wall(uni, "CorridorWest", new Vector3(-3.2f, y, 72f), new Vector3(t, h, 16f), ctx.Mat["Interior"]);
        GapWallZ(uni, "CorridorEast", 3.2f, y, h, t, 64f, 80f, 68.4f, 71.6f, ctx.Mat["Interior"]);
        Wall(uni, "WestFill", new Vector3(-10.4f, y, 72f), new Vector3(14.1f, h, 15.5f), ctx.Mat["Interior"]);
        GapWallX(uni, "PrisonSouth", 80f, y, h, t, -17.6f, 17.6f, -Gap, Gap, ctx.Mat["Interior"]);
        Wall(uni, "PrisonEast", new Vector3(4f, y, 89f), new Vector3(t, h, 18.4f), ctx.Mat["Interior"]);

        CreateCell(ctx.World, "Cell1", 81.2f, ctx);
        CreateCell(ctx.World, "Cell2", 85.6f, ctx);
        CreateCell(ctx.World, "Cell3", 90f, ctx);
        Wall(uni, "CellSealA", new Vector3(-3.55f, y, 80.75f), new Vector3(0.2f, h, 0.9f), ctx.Mat["Bar"]);
        Wall(uni, "CellSealB", new Vector3(-3.55f, y, 85.15f), new Vector3(0.2f, h, 0.9f), ctx.Mat["Bar"]);
        Wall(uni, "CellSealC", new Vector3(-3.55f, y, 89.55f), new Vector3(0.2f, h, 0.9f), ctx.Mat["Bar"]);
        Wall(uni, "CellSealD", new Vector3(-3.55f, y, 95.9f), new Vector3(0.2f, h, 4.8f), ctx.Mat["Bar"]);

        GapWallX(uni, "CommsSouth", 98f, y, h, t, -17.6f, 17.6f, -Gap, Gap, ctx.Mat["Interior"]);
        Wall(uni, "CommsWest", new Vector3(-8f, y, 103f), new Vector3(t, h, 10.2f), ctx.Mat["Interior"]);
        Wall(uni, "CommsEast", new Vector3(8f, y, 103f), new Vector3(t, h, 10.2f), ctx.Mat["Interior"]);
        WorldSign(ctx, uni, "CommsSign", "COMMS CONTROL", new Vector3(0f, 3.15f, 107.35f), 180f);

        var lights = new List<Light>
        {
            PointLight(uni, "LightLobby", new Vector3(0f, 3.45f, 55f), new Color(0.78f, 0.9f, 0.78f), 2.4f, 7f, false),
            PointLight(uni, "LightCorridor", new Vector3(0f, 3.45f, 72f), new Color(0.7f, 0.86f, 0.75f), 1.8f, 6f, false),
            PointLight(uni, "LightLabCyan", new Vector3(8f, 3.3f, 69f), new Color(0.35f, 0.9f, 0.95f), 1.7f, 7f, false),
            PointLight(uni, "LightLabGreen", new Vector3(13f, 3.3f, 74.5f), new Color(0.4f, 1f, 0.5f), 1.5f, 7f, false),
            PointLight(uni, "LightPrison", new Vector3(0.3f, 3.4f, 89f), new Color(0.9f, 0.62f, 0.38f), 1.25f, 7f, false),
            PointLight(uni, "LightComms", new Vector3(0f, 3.4f, 103f), new Color(0.8f, 0.86f, 0.9f), 2f, 7f, false)
        };
        ctx.InteriorLights = lights.ToArray();

        CreateBlood(ctx, uni);
        CreateLab(ctx, ctx.World);
        CreatePrisonStory(ctx, uni);
        CreateComms(ctx, ctx.World);
    }

    static void CreateBlood(Ctx ctx, Transform uni)
    {
        var go = new GameObject("Trigger_BloodTrail");
        go.transform.SetParent(uni, false);
        go.transform.position = new Vector3(0f, 0f, 72f);
        go.layer = 2;
        var visual = Child(go.transform, "Model_BloodTrail");
        float[] z = { -6f, -3.2f, -0.4f, 2.2f, 5.1f };
        float[] x = { -0.4f, 0.35f, -0.2f, 0.45f, -0.15f };
        for (int i = 0; i < z.Length; i++)
            Decal(visual, "Smear" + i, new Vector3(x[i], 0.03f, z[i]), new Vector3(0.7f, 0.015f, 1.6f), ctx.Mat["Blood"], i * 8f);

        var box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.center = new Vector3(0f, 1.1f, 0f);
        box.size = new Vector3(5.2f, 2.2f, 14.5f);
        AddKinematic(go);
        var story = go.AddComponent<StoryDiscoveryTrigger>();
        var so = new SerializedObject(story);
        so.FindProperty("subtitle").stringValue = "A dark trail smears the floor. Someone was dragged deeper into the university.";
        so.FindProperty("discoverOnTrigger").boolValue = true;
        so.FindProperty("discoverOnInteract").boolValue = false;
        so.FindProperty("playSting").boolValue = true;
        so.FindProperty("flow").objectReferenceValue = ctx.Flow;
        so.FindProperty("sfx").objectReferenceValue = ctx.Sfx;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void CreateLab(Ctx ctx, Transform uni)
    {
        var lab = new GameObject("Lab1").transform;
        lab.SetParent(uni, false);
        lab.position = new Vector3(10.5f, 0f, 71.5f);
        ctx.Lab1 = lab;
        Child(lab, "Items");

        Vector3[] tanks =
        {
            new Vector3(8f, 0f, 67.3f),
            new Vector3(13.1f, 0f, 67.3f),
            new Vector3(8f, 0f, 74.6f),
            new Vector3(13.1f, 0f, 74.6f)
        };
        for (int i = 0; i < tanks.Length; i++)
        {
            var tank = new GameObject("Model_Tank_" + (i + 1));
            tank.transform.SetParent(lab, true);
            tank.transform.position = tanks[i];
            var visual = Child(tank.transform, "Model_TankBody");
            SolidMesh(visual, "Pod", new Vector3(0f, 1.15f, 0f), new Vector3(1.15f, 1.15f, 1.15f), ctx.Mat["Tank"], PrimitiveType.Cylinder);
            SolidMesh(visual, "ShardA", new Vector3(0.7f, 0.4f, 0.35f), new Vector3(0.45f, 0.08f, 0.28f), ctx.Mat["Glass"], PrimitiveType.Cube).transform.localRotation = Quaternion.Euler(0f, 20f, 55f);
            SolidMesh(visual, "ShardB", new Vector3(-0.45f, 0.25f, -0.55f), new Vector3(0.35f, 0.06f, 0.22f), ctx.Mat["Glass"], PrimitiveType.Cube).transform.localRotation = Quaternion.Euler(10f, -15f, 40f);
            var cap = tank.AddComponent<CapsuleCollider>();
            cap.center = new Vector3(0f, 1.15f, 0f);
            cap.height = 2.3f;
            cap.radius = 0.62f;
        }

        var go = new GameObject("Trigger_Enter");
        go.transform.SetParent(lab, false);
        go.transform.localPosition = Vector3.zero;
        go.layer = 2;
        var box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.center = new Vector3(0f, 1.1f, 0f);
        box.size = new Vector3(12.5f, 2.2f, 12f);
        AddKinematic(go);
        var story = go.AddComponent<StoryDiscoveryTrigger>();
        var so = new SerializedObject(story);
        so.FindProperty("subtitle").stringValue = "The containment tanks are shattered. Whatever they held is no longer inside.";
        so.FindProperty("discoverOnTrigger").boolValue = true;
        so.FindProperty("discoverOnInteract").boolValue = false;
        so.FindProperty("playSting").boolValue = false;
        so.FindProperty("flow").objectReferenceValue = ctx.Flow;
        so.FindProperty("sfx").objectReferenceValue = ctx.Sfx;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void CreatePrisonStory(Ctx ctx, Transform uni)
    {
        var go = new GameObject("Trigger_PrisonCells");
        go.transform.SetParent(uni, false);
        go.transform.position = new Vector3(0.2f, 0f, 89f);
        go.layer = 2;
        var box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.center = new Vector3(0f, 1.1f, 0f);
        box.size = new Vector3(7f, 2.2f, 15.5f);
        AddKinematic(go);
        var story = go.AddComponent<StoryDiscoveryTrigger>();
        var so = new SerializedObject(story);
        so.FindProperty("subtitle").stringValue = "Scratches line the bars. These cells were not abandoned empty.";
        so.FindProperty("discoverOnTrigger").boolValue = true;
        so.FindProperty("discoverOnInteract").boolValue = false;
        so.FindProperty("playSting").boolValue = false;
        so.FindProperty("flow").objectReferenceValue = ctx.Flow;
        so.FindProperty("sfx").objectReferenceValue = ctx.Sfx;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void CreateCell(Transform parent, string name, float zMin, Ctx ctx)
    {
        float zMax = zMin + 3.5f;
        float zc = (zMin + zMax) * 0.5f;
        var cell = new GameObject(name);
        cell.transform.SetParent(parent, false);
        Child(cell.transform, "Items");
        var visual = Child(cell.transform, "Model_Cell");
        for (int i = 0; i < 8; i++)
        {
            float z = Mathf.Lerp(zMin + 0.18f, zMax - 0.18f, i / 7f);
            SolidMesh(visual, "Bar" + i, new Vector3(-3.55f, 1.35f, z), new Vector3(0.08f, 2.6f, 0.08f), ctx.Mat["Bar"], PrimitiveType.Cube);
        }

        SolidMesh(visual, "Scratch", new Vector3(-6.35f, 1.45f, zc), new Vector3(0.05f, 0.85f, 1.3f), ctx.Mat["Scratch"], PrimitiveType.Cube);
        SolidMesh(visual, "Restraint", new Vector3(-6.45f, 1.15f, zc - 0.35f), new Vector3(0.08f, 0.08f, 0.28f), ctx.Mat["Bar"], PrimitiveType.Cube);
        SolidMesh(visual, "Chain", new Vector3(-6.15f, 1.15f, zc - 0.35f), new Vector3(0.55f, 0.04f, 0.04f), ctx.Mat["Bar"], PrimitiveType.Cube);
        AddBox(cell, new Vector3(-3.55f, 1.4f, zc), new Vector3(0.16f, 2.8f, 3.5f));
        AddBox(cell, new Vector3(-6.75f, 2f, zc), new Vector3(0.28f, 4f, 3.5f));
        AddBox(cell, new Vector3(-5.15f, 2f, zMin), new Vector3(3.2f, 4f, 0.24f));
        AddBox(cell, new Vector3(-5.15f, 2f, zMax), new Vector3(3.2f, 4f, 0.24f));
    }

    static void CreateComms(Ctx ctx, Transform uni)
    {
        var go = new GameObject("CommsRoom");
        go.transform.SetParent(uni, false);
        go.transform.position = new Vector3(0f, 0f, 105.2f);
        ctx.CommsRoom = go.transform;
        Child(go.transform, "Items");
        var visual = Child(go.transform, "Model_Console");
        SolidMesh(visual, "Desk", new Vector3(0f, 0.5f, 0f), new Vector3(2.4f, 1f, 0.8f), ctx.Mat["MetalDark"], PrimitiveType.Cube);
        SolidMesh(visual, "MonitorL", new Vector3(-0.55f, 1.25f, 0.05f), new Vector3(0.7f, 0.5f, 0.08f), ctx.Mat["Dark"], PrimitiveType.Cube);
        SolidMesh(visual, "MonitorR", new Vector3(0.55f, 1.25f, 0.05f), new Vector3(0.7f, 0.5f, 0.08f), ctx.Mat["Dark"], PrimitiveType.Cube);
        SolidMesh(visual, "Rack", new Vector3(0f, 0.9f, 0.42f), new Vector3(1.6f, 1.3f, 0.35f), ctx.Mat["Metal"], PrimitiveType.Cube);
        var box = go.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, 0.7f, 0.1f);
        box.size = new Vector3(2.5f, 1.5f, 1.05f);

        var sparkGo = new GameObject("Sparks");
        sparkGo.transform.SetParent(go.transform, false);
        sparkGo.transform.localPosition = new Vector3(0.2f, 1.35f, 0.15f);
        var sparkLight = sparkGo.AddComponent<Light>();
        sparkLight.type = LightType.Point;
        sparkLight.color = new Color(1f, 0.18f, 0.06f);
        sparkLight.intensity = 2.2f;
        sparkLight.range = 3.8f;
        sparkLight.shadows = LightShadows.None;
        var sparks = MakeSparks(sparkGo, MakeParticleMaterial());

        ctx.Comms = go.AddComponent<CommsControlTerminal>();
        var so = new SerializedObject(ctx.Comms);
        so.FindProperty("map").objectReferenceValue = ctx.MapUi;
        so.FindProperty("crashMarkerLabel").stringValue = CommsControlTerminal.CrashMarkerLabel;
        so.FindProperty("subtitle").stringValue = CommsControlTerminal.StatusLine;
        so.FindProperty("flow").objectReferenceValue = ctx.Flow;
        so.FindProperty("sfx").objectReferenceValue = ctx.Sfx;
        so.FindProperty("sparkLight").objectReferenceValue = sparkLight;
        so.FindProperty("sparks").objectReferenceValue = sparks;
        so.ApplyModifiedPropertiesWithoutUndo();

        CreateTrigger(go.transform, "Trigger_Enter");
    }

    static void Wire(Ctx ctx)
    {
        var interactor = new SerializedObject(ctx.Interactor);
        interactor.FindProperty("promptText").objectReferenceValue = ctx.Prompt;
        interactor.FindProperty("crosshair").objectReferenceValue = ctx.Crosshair;
        interactor.FindProperty("interactableLayers").intValue = ~(1 << 2);
        var hide = interactor.FindProperty("hideWhenActive");
        hide.arraySize = 4;
        hide.GetArrayElementAtIndex(0).objectReferenceValue = ctx.Pause;
        hide.GetArrayElementAtIndex(1).objectReferenceValue = ctx.Death;
        hide.GetArrayElementAtIndex(2).objectReferenceValue = ctx.Complete;
        hide.GetArrayElementAtIndex(3).objectReferenceValue = ctx.Map;
        interactor.ApplyModifiedPropertiesWithoutUndo();

        SetObject(ctx.Inventory, "inventoryText", ctx.InventoryText);
        SetObject(ctx.Objectives, "objectiveText", ctx.ObjectiveText);
        SetObject(ctx.Compass, "compassText", ctx.CompassText);
        SetObject(ctx.Compass, "inventory", ctx.Inventory);

        var map = new SerializedObject(ctx.MapUi);
        map.FindProperty("panel").objectReferenceValue = ctx.Map;
        map.FindProperty("mapArea").objectReferenceValue = ctx.MapArea;
        map.FindProperty("inventory").objectReferenceValue = ctx.Inventory;
        map.FindProperty("player").objectReferenceValue = ctx.Fpc.transform;
        map.FindProperty("sfx").objectReferenceValue = ctx.Sfx;
        map.FindProperty("worldMin").vector2Value = new Vector2(-30f, -18f);
        map.FindProperty("worldMax").vector2Value = new Vector2(30f, 118f);
        string[] labels =
        {
            "Approach Trail",
            "Maintenance Shed 1",
            "Power Box",
            "University Entrance",
            "Lab 1",
            "Prison Cells",
            "Comms Room",
            CommsControlTerminal.CrashMarkerLabel
        };
        Transform[] targets =
        {
            ctx.TrailMark, ctx.ShedMark, ctx.GenMark, ctx.EntranceMark,
            ctx.LabMark, ctx.PrisonMark, ctx.CommsMark, ctx.CrashMark
        };
        Color[] colors =
        {
            new Color(0.86f, 0.75f, 0.42f),
            new Color(0.95f, 0.82f, 0.2f),
            new Color(1f, 0.55f, 0.15f),
            new Color(0.4f, 0.85f, 1f),
            new Color(0.4f, 0.95f, 0.55f),
            new Color(0.8f, 0.35f, 0.4f),
            new Color(0.45f, 0.62f, 1f),
            new Color(1f, 0.16f, 0.12f)
        };
        var markers = map.FindProperty("markers");
        markers.arraySize = labels.Length;
        for (int i = 0; i < labels.Length; i++)
        {
            var element = markers.GetArrayElementAtIndex(i);
            element.FindPropertyRelative("label").stringValue = labels[i];
            element.FindPropertyRelative("worldTarget").objectReferenceValue = targets[i];
            element.FindPropertyRelative("color").colorValue = colors[i];
            element.FindPropertyRelative("startHidden").boolValue = i == labels.Length - 1;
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
        vitals.FindProperty("healthDrainPerSecond").floatValue = 0.075f;
        vitals.FindProperty("staminaDrainPerSecond").floatValue = 0.14f;
        vitals.ApplyModifiedPropertiesWithoutUndo();

        var lights = new SerializedObject(ctx.PowerBox);
        var array = lights.FindProperty("buildingLights");
        array.arraySize = ctx.InteriorLights.Length;
        for (int i = 0; i < ctx.InteriorLights.Length; i++)
            array.GetArrayElementAtIndex(i).objectReferenceValue = ctx.InteriorLights[i];
        lights.ApplyModifiedPropertiesWithoutUndo();

        var flow = new SerializedObject(ctx.Flow);
        flow.FindProperty("objectives").objectReferenceValue = ctx.Objectives;
        flow.FindProperty("map").objectReferenceValue = ctx.MapUi;
        flow.FindProperty("compass").objectReferenceValue = ctx.Compass;
        flow.FindProperty("inventory").objectReferenceValue = ctx.Inventory;
        flow.FindProperty("vitals").objectReferenceValue = ctx.Vitals;
        flow.FindProperty("inputs").objectReferenceValue = ctx.Inputs;
        flow.FindProperty("powerBox").objectReferenceValue = ctx.PowerBox;
        flow.FindProperty("entrance").objectReferenceValue = ctx.Entrance;
        flow.FindProperty("comms").objectReferenceValue = ctx.Comms;
        flow.FindProperty("batteryTarget").objectReferenceValue = ctx.ShedMark;
        flow.FindProperty("powerBoxTarget").objectReferenceValue = ctx.PowerBox.transform;
        flow.FindProperty("entranceTarget").objectReferenceValue = ctx.EntranceMark;
        flow.FindProperty("commsTarget").objectReferenceValue = ctx.CommsMark;
        flow.FindProperty("crashTarget").objectReferenceValue = ctx.CrashMark;
        flow.FindProperty("pausePanel").objectReferenceValue = ctx.Pause;
        flow.FindProperty("deathPanel").objectReferenceValue = ctx.Death;
        flow.FindProperty("completePanel").objectReferenceValue = ctx.Complete;
        flow.FindProperty("completeHint").objectReferenceValue = ctx.CompleteHint;
        flow.FindProperty("deathText").objectReferenceValue = ctx.DeathText;
        flow.FindProperty("subtitlePanel").objectReferenceValue = ctx.SubtitlePanel;
        flow.FindProperty("subtitleText").objectReferenceValue = ctx.SubtitleText;
        flow.ApplyModifiedPropertiesWithoutUndo();
    }

    static int AddBuildScene()
    {
        const string act1 = "Assets/_Project/Scenes/Island_Act1.unity";
        var scenes = new List<EditorBuildSettingsScene>();
        foreach (var scene in EditorBuildSettings.scenes)
        {
            if (scene.path != ScenePath)
                scenes.Add(scene);
        }

        int act1Index = scenes.FindIndex(s => s.path == act1);
        var entry = new EditorBuildSettingsScene(ScenePath, true);
        int index = act1Index >= 0 ? act1Index + 1 : scenes.Count;
        scenes.Insert(index, entry);
        EditorBuildSettings.scenes = scenes.ToArray();
        return index;
    }

    static void GapWallX(Transform parent, string name, float z, float y, float height, float thickness, float minX, float maxX, float gapMin, float gapMax, Material mat)
    {
        float leftWidth = gapMin - minX;
        if (leftWidth > 0.2f)
            Wall(parent, name + "L", new Vector3((minX + gapMin) * 0.5f, y, z), new Vector3(leftWidth, height, thickness), mat);
        float rightWidth = maxX - gapMax;
        if (rightWidth > 0.2f)
            Wall(parent, name + "R", new Vector3((gapMax + maxX) * 0.5f, y, z), new Vector3(rightWidth, height, thickness), mat);
    }

    static void GapWallZ(Transform parent, string name, float x, float y, float height, float thickness, float minZ, float maxZ, float gapMin, float gapMax, Material mat)
    {
        float aWidth = gapMin - minZ;
        if (aWidth > 0.2f)
            Wall(parent, name + "A", new Vector3(x, y, (minZ + gapMin) * 0.5f), new Vector3(thickness, height, aWidth), mat);
        float bWidth = maxZ - gapMax;
        if (bWidth > 0.2f)
            Wall(parent, name + "B", new Vector3(x, y, (gapMax + maxZ) * 0.5f), new Vector3(thickness, height, bWidth), mat);
    }

    static GameObject Wall(Transform parent, string name, Vector3 center, Vector3 size, Material mat)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = center;
        var visual = Child(go.transform, "Model_Mesh");
        SolidMesh(visual, "Mesh", Vector3.zero, size, mat, PrimitiveType.Cube);
        var box = go.AddComponent<BoxCollider>();
        box.size = size;
        return go;
    }

    static void Decal(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, float yaw)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        var visual = Child(go.transform, "Model_Mesh");
        SolidMesh(visual, "Mesh", Vector3.zero, scale, mat, PrimitiveType.Cube);
    }

    static void CreateTree(Ctx ctx, Vector3 pos)
    {
        var go = new GameObject("Tree");
        go.transform.SetParent(ctx.World, false);
        go.transform.position = pos;
        var visual = Child(go.transform, "Model_Mesh");
        SolidMesh(visual, "Trunk", new Vector3(0f, 2.2f, 0f), new Vector3(0.45f, 2.2f, 0.45f), ctx.Mat["Bark"], PrimitiveType.Cylinder);
        SolidMesh(visual, "Canopy", new Vector3(0f, 4.8f, 0f), new Vector3(2.4f, 1.8f, 2.4f), ctx.Mat["Leaf"], PrimitiveType.Sphere);
        var col = go.AddComponent<CapsuleCollider>();
        col.center = new Vector3(0f, 2.2f, 0f);
        col.height = 4.6f;
        col.radius = 0.4f;
    }

    static void CreateRock(Ctx ctx, Vector3 pos)
    {
        var go = new GameObject("Rock");
        go.transform.SetParent(ctx.World, false);
        go.transform.position = pos;
        var visual = Child(go.transform, "Model_Mesh");
        SolidMesh(visual, "Mesh", Vector3.zero, new Vector3(0.9f, 0.55f, 0.7f), ctx.Mat["Rock"], PrimitiveType.Sphere);
        var sphere = go.AddComponent<SphereCollider>();
        sphere.radius = 0.42f;
    }

    static void Column(Ctx ctx, Vector3 pos)
    {
        var go = new GameObject("Column");
        go.transform.SetParent(ctx.World, false);
        go.transform.position = pos;
        var visual = Child(go.transform, "Model_Mesh");
        SolidMesh(visual, "Shaft", new Vector3(0f, 3f, 0f), new Vector3(0.55f, 3f, 0.55f), ctx.Mat["Facade"], PrimitiveType.Cylinder);
        var col = go.AddComponent<CapsuleCollider>();
        col.center = new Vector3(0f, 3f, 0f);
        col.height = 6f;
        col.radius = 0.38f;
    }

    static Transform Marker(Ctx ctx, string name, Vector3 pos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(ctx.Zones, false);
        go.transform.position = pos;
        return go.transform;
    }

    static void CreateTrigger(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = Vector3.zero;
    }

    static Light PointLight(Transform parent, string name, Vector3 pos, Color color, float intensity, float range, bool enabled)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        var light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        light.shadows = LightShadows.None;
        light.enabled = enabled;
        return light;
    }

    static void AddKinematic(GameObject go)
    {
        var body = go.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        body.constraints = RigidbodyConstraints.FreezeAll;
    }

    static void AddBox(GameObject go, Vector3 center, Vector3 size)
    {
        var box = go.AddComponent<BoxCollider>();
        box.center = center;
        box.size = size;
    }

    static GameObject CreatePickup(Ctx ctx, Transform parent, string itemName, Vector3 world, Material mat, PrimitiveType shape, Vector3 scale, string objectName = null)
    {
        var go = new GameObject(objectName ?? itemName);
        go.transform.SetParent(parent, false);
        go.transform.position = world;
        var visual = Child(go.transform, "Model_Mesh");
        SolidMesh(visual, "Mesh", Vector3.zero, scale, mat, shape);
        var box = go.AddComponent<BoxCollider>();
        box.size = new Vector3(Mathf.Max(0.4f, scale.x), Mathf.Max(0.4f, scale.y), Mathf.Max(0.4f, scale.z));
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

    static void WorldSign(Ctx ctx, Transform parent, string name, string text, Vector3 pos, float yaw)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        var visual = Child(go.transform, "Model_Mesh");
        var tmpGo = new GameObject("Letters");
        tmpGo.transform.SetParent(visual, false);
        var tmp = tmpGo.AddComponent<TextMeshPro>();
        if (ctx.Font != null)
            tmp.font = ctx.Font;
        tmp.text = text;
        tmp.fontSize = 8f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(0.9f, 0.92f, 0.95f);
        tmp.rectTransform.sizeDelta = new Vector2(18f, 2.4f);
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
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
        UnityEngine.Object.DestroyImmediate(mesh.GetComponent<Collider>());
        var renderer = mesh.GetComponent<Renderer>();
        renderer.sharedMaterial = mat;
        renderer.shadowCastingMode = ShadowCastingMode.On;
        return mesh;
    }

    static Material MakeParticleMaterial()
    {
        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null)
            shader = Shader.Find("Sprites/Default");
        var mat = new Material(shader);
        DeleteAsset(ParticleMatPath);
        AssetDatabase.CreateAsset(mat, ParticleMatPath);
        return mat;
    }

    static ParticleSystem MakeSparks(GameObject host, Material mat)
    {
        var ps = host.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.playOnAwake = true;
        main.loop = true;
        main.startLifetime = 0.22f;
        main.startSpeed = 1.15f;
        main.startSize = 0.045f;
        main.startColor = new Color(2.6f, 0.4f, 0.08f, 1f);
        main.maxParticles = 80;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = 0.4f;
        var emission = ps.emission;
        emission.rateOverTime = 36f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.16f;
        var renderer = host.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = mat;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        return ps;
    }

    static void SetObject(UnityEngine.Object target, string field, UnityEngine.Object value)
    {
        var so = new SerializedObject(target);
        var prop = so.FindProperty(field);
        if (prop == null)
            throw new MissingFieldException(target.GetType().Name, field);

        prop.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetFloat(UnityEngine.Object target, string field, float value)
    {
        var so = new SerializedObject(target);
        var prop = so.FindProperty(field);
        if (prop == null)
            throw new MissingFieldException(target.GetType().Name, field);

        prop.floatValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
