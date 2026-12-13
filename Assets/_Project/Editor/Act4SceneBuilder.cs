using System;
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

public static class Act4SceneBuilder
{
    const string ScenePath = "Assets/_Project/Scenes/Act4_Endgame.unity";
    const string VolumePath = "Assets/_Project/Settings/Act4VolumeProfile.asset";
    const string ParticleMatPath = "Assets/_Project/Materials/Act4/ExplosionParticle.mat";
    const string MatDir = "Assets/_Project/Materials/Act4";

    sealed class Ctx
    {
        public Transform World;
        public Dictionary<string, Material> Mat;
        public Material ParticleMat;
        public TMP_FontAsset Font;
        public SimpleSfxPlayer Sfx;
        public ObjectiveManager Objectives;
        public Act4FlowManager Flow;
        public CutsceneSequenceController Cutscene;
        public DamageVignette Vignette;
        public Volume Volume;
        public Light Sun;
        public TMP_Text Prompt;
        public TMP_Text ObjectiveText;
        public TMP_Text InventoryText;
        public TMP_Text CompassText;
        public TMP_Text WeaponHudText;
        public TMP_Text DeathText;
        public TMP_Text WinHint;
        public TMP_Text SubtitleText;
        public GameObject Crosshair;
        public GameObject Pause;
        public GameObject Death;
        public GameObject WinPanel;
        public GameObject Map;
        public GameObject SubtitlePanel;
        public CanvasGroup CutsceneFade;
        public RectTransform MapArea;
        public Image HealthFill;
        public Image StaminaFill;
        public Image ArmorFill;
        public BossHealthBarUI BossHud;
        public GameObject PlayerRoot;
        public FirstPersonController Fpc;
        public SimpleInventory Inventory;
        public PlayerInjuryStatus Injury;
        public PlayerInteractor Interactor;
        public StarterAssetsInputs Inputs;
        public PlayerVitals Vitals;
        public WeaponCombatController Combat;
        public Light MuzzleFlash;
        public MapUI MapUi;
        public CompassHUD Compass;
        public WeaponCenterArmory Armory;
        public Transform ArmoryGate;
        public MutilatedBearBossAI Boss;
        public Transform[] BossPatrolPoints;
        public Transform CommsDoor;
        public Light CommsGuideLight;
        public EndgameCommsTerminal CommsTerminal;
        public Transform ArmoryMark;
        public Transform RoadMark;
        public Transform ArenaMark;
        public Transform CommsMark;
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
            var ctx = new Ctx();
            PrepareOutput();
            ctx.Font = FindFont();
            ctx.Mat = CreateMaterials();
            ctx.ParticleMat = MakeParticleMaterial();

            EditorUtility.DisplayProgressBar("Last Signal", "Lighting, player, HUD", 0.25f);
            ctx.World = new GameObject("World").transform;
            CreateLighting(ctx);
            CreateSystems(ctx);
            CreatePlayer(ctx);
            CreateUi(ctx);

            EditorUtility.DisplayProgressBar("Last Signal", "Building Armory, Road, Arena & Comms", 0.52f);
            CreateGroundAndWalls(ctx);
            CreateArmory(ctx);
            CreateRoadSection(ctx);
            CreateBossArenaAndComms(ctx);

            EditorUtility.DisplayProgressBar("Last Signal", "Baking NavMesh & Enemies", 0.78f);
            BakeNavMesh(ctx);
            CreateRoadEnemies(ctx);
            CreateBearBoss(ctx);
            Wire(ctx);

            EditorUtility.DisplayProgressBar("Last Signal", "Saving Act 4", 0.92f);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            int buildIndex = AddBuildScene();
            AssetDatabase.SaveAssets();
            Debug.Log("Built Act 4 at " + ScenePath + " (buildIndex " + buildIndex + ").");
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
        DeleteAsset(ScenePath);
        DeleteAsset(VolumePath);
        DeleteAsset(ParticleMatPath);
        string[] names =
        {
            "Concrete", "Asphalt", "Facade", "Metal", "MetalDark", "Door", "Wood",
            "ArmorBlue", "Olive", "Gold", "GlowCyan", "GlowGreen", "GlowRed",
            "BearFur", "BearScar", "Enemy", "EnemyEye", "White", "Bolts", "Rock"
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

    static void DeleteAsset(string path)
    {
        if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path) != null)
            AssetDatabase.DeleteAsset(path);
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
        map["Concrete"] = MakeLit("Concrete", new Color(0.28f, 0.29f, 0.31f), 0.14f);
        map["Asphalt"] = MakeLit("Asphalt", new Color(0.16f, 0.16f, 0.18f), 0.1f);
        map["Facade"] = MakeLit("Facade", new Color(0.4f, 0.42f, 0.46f), 0.2f);
        map["Metal"] = MakeLit("Metal", new Color(0.46f, 0.49f, 0.52f), 0.58f);
        map["MetalDark"] = MakeLit("MetalDark", new Color(0.18f, 0.2f, 0.22f), 0.42f);
        map["Door"] = MakeLit("Door", new Color(0.24f, 0.27f, 0.32f), 0.35f);
        map["Wood"] = MakeLit("Wood", new Color(0.38f, 0.25f, 0.13f), 0.16f);
        map["ArmorBlue"] = MakeLit("ArmorBlue", new Color(0.18f, 0.34f, 0.58f), 0.42f);
        map["Olive"] = MakeLit("Olive", new Color(0.3f, 0.36f, 0.18f), 0.22f);
        map["Gold"] = MakeLit("Gold", new Color(0.82f, 0.65f, 0.2f), 0.45f);
        map["GlowCyan"] = MakeEmissive("GlowCyan", new Color(0.12f, 0.38f, 0.42f), new Color(0.2f, 1.3f, 1.3f));
        map["GlowGreen"] = MakeEmissive("GlowGreen", new Color(0.08f, 0.3f, 0.12f), new Color(0.2f, 1.4f, 0.35f));
        map["GlowRed"] = MakeEmissive("GlowRed", new Color(0.55f, 0.08f, 0.06f), new Color(1.5f, 0.18f, 0.1f));
        map["BearFur"] = MakeLit("BearFur", new Color(0.22f, 0.14f, 0.1f), 0.16f);
        map["BearScar"] = MakeLit("BearScar", new Color(0.52f, 0.1f, 0.1f), 0.28f);
        map["Enemy"] = MakeLit("Enemy", new Color(0.34f, 0.2f, 0.16f), 0.18f);
        map["EnemyEye"] = MakeEmissive("EnemyEye", new Color(0.8f, 0.15f, 0.1f), new Color(1.8f, 0.2f, 0.1f));
        map["White"] = MakeLit("White", new Color(0.88f, 0.88f, 0.86f), 0.2f);
        map["Bolts"] = MakeLit("Bolts", new Color(0.75f, 0.62f, 0.22f), 0.4f);
        map["Rock"] = MakeLit("Rock", new Color(0.3f, 0.3f, 0.29f), 0.12f);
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
        sun.intensity = 0.72f;
        sun.color = new Color(0.66f, 0.74f, 0.88f);
        sun.transform.rotation = Quaternion.Euler(35f, 22f, 0f);
        sun.lightmapBakeType = LightmapBakeType.Realtime;
        RenderSettings.sun = sun;
        ctx.Sun = sun;

        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.14f, 0.15f, 0.19f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.009f;
        RenderSettings.fogColor = new Color(0.16f, 0.18f, 0.24f);

        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, VolumePath);
        var tonemap = AddVolumeComponent<Tonemapping>(profile);
        tonemap.mode.Override(TonemappingMode.ACES);
        var bloom = AddVolumeComponent<Bloom>(profile);
        bloom.threshold.Override(0.85f);
        bloom.intensity.Override(0.48f);
        bloom.scatter.Override(0.62f);
        var vignette = AddVolumeComponent<Vignette>(profile);
        vignette.intensity.Override(0.24f);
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
        var systems = new GameObject("Act4Systems");
        ctx.Sfx = systems.AddComponent<SimpleSfxPlayer>();
        ctx.Objectives = systems.AddComponent<ObjectiveManager>();
        ctx.Flow = systems.AddComponent<Act4FlowManager>();
        ctx.Cutscene = systems.AddComponent<CutsceneSequenceController>();
        ctx.Vignette = systems.AddComponent<DamageVignette>();
        ctx.Armory = systems.AddComponent<WeaponCenterArmory>();
    }

    static void CreatePlayer(Ctx ctx)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/FPP_Player.prefab");
        if (prefab == null)
            throw new FileNotFoundException("Missing Assets/_Project/Prefabs/FPP_Player.prefab");

        ctx.PlayerRoot = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        ctx.PlayerRoot.transform.position = new Vector3(0f, 0.15f, 6f);
        ctx.PlayerRoot.transform.rotation = Quaternion.identity;
        ctx.Fpc = ctx.PlayerRoot.GetComponentInChildren<FirstPersonController>(true);
        ctx.Inventory = ctx.PlayerRoot.GetComponentInChildren<SimpleInventory>(true);
        ctx.Injury = ctx.PlayerRoot.GetComponentInChildren<PlayerInjuryStatus>(true);
        ctx.Interactor = ctx.PlayerRoot.GetComponentInChildren<PlayerInteractor>(true);
        ctx.Inputs = ctx.PlayerRoot.GetComponentInChildren<StarterAssetsInputs>(true);
        ctx.Vitals = ctx.Fpc.gameObject.AddComponent<PlayerVitals>();
        ctx.Combat = ctx.Fpc.gameObject.AddComponent<WeaponCombatController>();

        var injury = new SerializedObject(ctx.Injury);
        injury.FindProperty("requireBookToCraft").boolValue = true;
        injury.FindProperty("startInjured").boolValue = false;
        injury.FindProperty("publishObjectives").boolValue = false;
        injury.ApplyModifiedPropertiesWithoutUndo();

        Camera cam = FindMainCamera(ctx.PlayerRoot);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.16f, 0.18f, 0.24f);

        CreateViewmodels(ctx, cam.transform);
        CreateFlashlight(cam.transform);
    }

    static Camera FindMainCamera(GameObject root)
    {
        var cameras = root.GetComponentsInChildren<Camera>(true);
        for (int i = 0; i < cameras.Length; i++)
        {
            if (cameras[i].CompareTag("MainCamera"))
                return cameras[i];
        }

        throw new InvalidOperationException("FPP_Player has no MainCamera.");
    }

    static void CreateViewmodels(Ctx ctx, Transform camTransform)
    {
        var root = Child(camTransform, "WeaponViewmodels");

        var machete = Child(root, "MacheteView").gameObject;
        SolidMesh(machete.transform, "Handle", new Vector3(0.32f, -0.26f, 0.44f), new Vector3(0.04f, 0.04f, 0.18f), ctx.Mat["Wood"], PrimitiveType.Cube);
        SolidMesh(machete.transform, "Blade", new Vector3(0.32f, -0.18f, 0.68f), new Vector3(0.02f, 0.08f, 0.46f), ctx.Mat["Metal"], PrimitiveType.Cube);
        machete.SetActive(false);

        var crossbow = Child(root, "CrossbowView").gameObject;
        SolidMesh(crossbow.transform, "Stock", new Vector3(0.28f, -0.22f, 0.56f), new Vector3(0.08f, 0.09f, 0.54f), ctx.Mat["Wood"], PrimitiveType.Cube);
        SolidMesh(crossbow.transform, "BowArm", new Vector3(0.28f, -0.18f, 0.78f), new Vector3(0.56f, 0.04f, 0.06f), ctx.Mat["Metal"], PrimitiveType.Cube);
        SolidMesh(crossbow.transform, "LoadedBolt", new Vector3(0.28f, -0.16f, 0.72f), new Vector3(0.02f, 0.02f, 0.42f), ctx.Mat["Bolts"], PrimitiveType.Cube);
        crossbow.SetActive(false);

        var firearm = Child(root, "FirearmView").gameObject;
        SolidMesh(firearm.transform, "Body", new Vector3(0.3f, -0.22f, 0.58f), new Vector3(0.08f, 0.12f, 0.48f), ctx.Mat["MetalDark"], PrimitiveType.Cube);
        SolidMesh(firearm.transform, "Barrel", new Vector3(0.3f, -0.18f, 0.88f), new Vector3(0.04f, 0.04f, 0.36f), ctx.Mat["Metal"], PrimitiveType.Cube);
        var muzzle = PointLight(firearm.transform, "MuzzleFlash", new Vector3(0.3f, -0.16f, 1.1f), new Color(1f, 0.75f, 0.3f), 8f, 9f, false);
        ctx.MuzzleFlash = muzzle;
        firearm.SetActive(false);

        var grenade = Child(root, "GrenadeView").gameObject;
        SolidMesh(grenade.transform, "Body", new Vector3(0.3f, -0.24f, 0.48f), new Vector3(0.11f, 0.13f, 0.11f), ctx.Mat["Olive"], PrimitiveType.Sphere);
        grenade.SetActive(false);

        var combatSo = new SerializedObject(ctx.Combat);
        combatSo.FindProperty("inventory").objectReferenceValue = ctx.Inventory;
        combatSo.FindProperty("vitals").objectReferenceValue = ctx.Vitals;
        combatSo.FindProperty("sfx").objectReferenceValue = ctx.Sfx;
        combatSo.FindProperty("viewmodelRoot").objectReferenceValue = root;
        combatSo.FindProperty("macheteView").objectReferenceValue = machete;
        combatSo.FindProperty("crossbowView").objectReferenceValue = crossbow;
        combatSo.FindProperty("firearmView").objectReferenceValue = firearm;
        combatSo.FindProperty("grenadeView").objectReferenceValue = grenade;
        combatSo.FindProperty("muzzleFlashLight").objectReferenceValue = muzzle;
        combatSo.FindProperty("projectileMat").objectReferenceValue = ctx.Mat["Olive"];
        combatSo.FindProperty("particleMat").objectReferenceValue = ctx.ParticleMat;
        combatSo.ApplyModifiedPropertiesWithoutUndo();
    }

    static void CreateFlashlight(Transform camTransform)
    {
        var flashGo = new GameObject("Flashlight");
        var light = flashGo.AddComponent<Light>();
        light.type = LightType.Spot;
        light.color = new Color(1f, 0.96f, 0.88f);
        light.intensity = 15f;
        light.range = 24f;
        light.spotAngle = 52f;
        light.innerSpotAngle = 28f;
        light.shadows = LightShadows.None;
        var flash = flashGo.AddComponent<FlashlightController>();
        var so = new SerializedObject(flash);
        so.FindProperty("follow").objectReferenceValue = camTransform;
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
        ctx.Prompt = Label(ctx, "PromptText", canvasGo.transform, string.Empty, new Vector2(0.5f, 0.5f), new Vector2(0f, -72f), new Vector2(1150f, 48f), 26f, Color.white, TextAlignmentOptions.Center);
        ctx.CompassText = Label(ctx, "CompassText", canvasGo.transform, "N  0°", new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(280f, 40f), 30f, new Color(0.95f, 0.9f, 0.7f), TextAlignmentOptions.Center);
        ctx.CompassText.gameObject.SetActive(false);

        var healthBg = ImageGo("HealthBar", canvasGo.transform, new Color(0.05f, 0.05f, 0.05f, 0.7f), new Vector2(0f, 1f), new Vector2(24f, -24f), new Vector2(280f, 18f));
        ctx.HealthFill = ChildFill(healthBg, new Color(0.75f, 0.16f, 0.12f));
        var staminaBg = ImageGo("StaminaBar", canvasGo.transform, new Color(0.05f, 0.05f, 0.05f, 0.7f), new Vector2(0f, 1f), new Vector2(24f, -48f), new Vector2(280f, 18f));
        ctx.StaminaFill = ChildFill(staminaBg, new Color(0.85f, 0.72f, 0.2f));
        var armorBg = ImageGo("ArmorBar", canvasGo.transform, new Color(0.05f, 0.05f, 0.05f, 0.7f), new Vector2(0f, 1f), new Vector2(24f, -72f), new Vector2(280f, 18f));
        ctx.ArmorFill = ChildFill(armorBg, new Color(0.24f, 0.56f, 0.95f));
        ctx.ArmorFill.fillAmount = 0f;
        Label(ctx, "HealthLabel", canvasGo.transform, "Health", new Vector2(0f, 1f), new Vector2(310f, -24f), new Vector2(120f, 18f), 16f, Color.white, TextAlignmentOptions.MidlineLeft);
        Label(ctx, "StaminaLabel", canvasGo.transform, "Stamina", new Vector2(0f, 1f), new Vector2(310f, -48f), new Vector2(120f, 18f), 16f, Color.white, TextAlignmentOptions.MidlineLeft);
        Label(ctx, "ArmorLabel", canvasGo.transform, "Armor", new Vector2(0f, 1f), new Vector2(310f, -72f), new Vector2(120f, 18f), 16f, new Color(0.7f, 0.86f, 1f), TextAlignmentOptions.MidlineLeft);

        ctx.ObjectiveText = Label(ctx, "ObjectiveText", canvasGo.transform, "Objective:", new Vector2(0f, 1f), new Vector2(24f, -104f), new Vector2(960f, 140f), 22f, Color.white, TextAlignmentOptions.TopLeft);
        ctx.InventoryText = Label(ctx, "InventoryText", canvasGo.transform, "Inventory:\n(Empty)", new Vector2(0f, 0f), new Vector2(24f, 24f), new Vector2(440f, 240f), 20f, Color.white, TextAlignmentOptions.BottomLeft);
        ctx.WeaponHudText = Label(ctx, "WeaponHudText", canvasGo.transform, "Weapon: Unarmed", new Vector2(1f, 0f), new Vector2(-24f, 155f), new Vector2(580f, 76f), 20f, new Color(1f, 0.92f, 0.7f), TextAlignmentOptions.BottomRight);
        Label(ctx, "ControlHint", canvasGo.transform, "E  Interact   M  Map\n5/6/7/8  Weapons   RMB  Grenade\nLMB  Attack   F/L  Flashlight\nEsc  Pause", new Vector2(1f, 0f), new Vector2(-24f, 24f), new Vector2(460f, 125f), 19f, new Color(0.9f, 0.9f, 0.9f), TextAlignmentOptions.BottomRight);

        // Boss Health Bar (top center)
        var bossRoot = ImageGo("BossHealthBar", canvasGo.transform, new Color(0.05f, 0.04f, 0.04f, 0.85f), new Vector2(0.5f, 1f), new Vector2(0f, -88f), new Vector2(680f, 62f));
        var bossName = Label(ctx, "BossName", bossRoot.transform, "MUTILATED BEAR", new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(640f, 24f), 20f, new Color(1f, 0.82f, 0.78f), TextAlignmentOptions.Center);
        var bossFillBg = ImageGo("BossFillBg", bossRoot.transform, new Color(0.16f, 0.06f, 0.06f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -4f), new Vector2(640f, 18f));
        var bossFill = ChildFill(bossFillBg, new Color(0.86f, 0.14f, 0.12f));
        var bossStatus = Label(ctx, "BossStatus", bossRoot.transform, string.Empty, new Vector2(0.5f, 0f), new Vector2(0f, 2f), new Vector2(640f, 20f), 15f, new Color(1f, 0.9f, 0.45f), TextAlignmentOptions.Center);
        ctx.BossHud = canvasGo.AddComponent<BossHealthBarUI>();
        SetObject(ctx.BossHud, "rootPanel", bossRoot);
        SetObject(ctx.BossHud, "healthFill", bossFill);
        SetObject(ctx.BossHud, "nameText", bossName);
        SetObject(ctx.BossHud, "statusText", bossStatus);
        bossRoot.SetActive(false);

        var overlay = ImageGo("DamageVignette", canvasGo.transform, new Color(0.65f, 0.02f, 0.02f, 0f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920f, 1080f));
        Stretch(overlay.GetComponent<RectTransform>());
        SetObject(ctx.Vignette, "overlay", overlay.GetComponent<Image>());
        SetObject(ctx.Vignette, "volume", ctx.Volume);
        SetFloat(ctx.Vignette, "restingIntensity", 0.24f);

        var fadeGo = Panel("CutsceneFade", canvasGo.transform, Color.black);
        ctx.CutsceneFade = fadeGo.AddComponent<CanvasGroup>();
        ctx.CutsceneFade.alpha = 0f;
        ctx.CutsceneFade.blocksRaycasts = false;

        ctx.SubtitlePanel = ImageGo("SubtitlePanel", canvasGo.transform, new Color(0f, 0f, 0f, 0.78f), new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(1500f, 120f));
        ctx.SubtitleText = Label(ctx, "SubtitleText", ctx.SubtitlePanel.transform, string.Empty, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1420f, 100f), 26f, new Color(0.96f, 0.9f, 0.75f), TextAlignmentOptions.Center);
        ctx.SubtitlePanel.SetActive(false);

        ctx.Map = Panel("MapPanel", canvasGo.transform, new Color(0.04f, 0.05f, 0.07f, 0.92f));
        Label(ctx, "MapTitle", ctx.Map.transform, "ENDGAME SECTOR MAP", new Vector2(0.5f, 1f), new Vector2(0f, -36f), new Vector2(800f, 40f), 32f, new Color(0.85f, 0.9f, 0.95f), TextAlignmentOptions.Center);
        var area = ImageGo("MapArea", ctx.Map.transform, new Color(0.1f, 0.12f, 0.14f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(760f, 760f));
        ctx.MapArea = area.GetComponent<RectTransform>();
        Label(ctx, "MapHint", ctx.Map.transform, "M or Esc to close", new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(500f, 30f), 20f, Color.white, TextAlignmentOptions.Center);
        ctx.Map.SetActive(false);

        ctx.Pause = Panel("PausePanel", canvasGo.transform, new Color(0f, 0f, 0f, 0.72f));
        Label(ctx, "PauseText", ctx.Pause.transform, "PAUSED\n\nEsc  Resume\nR  Restart Act 4\nQ  Quit", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 360f), 40f, Color.white, TextAlignmentOptions.Center);
        ctx.Pause.SetActive(false);

        ctx.Death = Panel("YouDiedPanel", canvasGo.transform, new Color(0.15f, 0f, 0f, 0.78f));
        ctx.DeathText = Label(ctx, "YouDiedText", ctx.Death.transform, "You Died", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800f, 120f), 64f, Color.white, TextAlignmentOptions.Center);
        ctx.Death.SetActive(false);

        ctx.WinPanel = Panel("WinPanel", canvasGo.transform, new Color(0.02f, 0.05f, 0.04f, 0.88f));
        Label(ctx, "WinTitle", ctx.WinPanel.transform, "LAST SIGNAL — RESCUE CONFIRMED", new Vector2(0.5f, 0.5f), new Vector2(0f, 64f), new Vector2(1600f, 90f), 46f, new Color(0.45f, 1f, 0.55f), TextAlignmentOptions.Center);
        ctx.WinHint = Label(ctx, "WinHint", ctx.WinPanel.transform, "Rescue Signal Received by the Australian Government\n\nR  Replay Act 4     1  New Game (Act 1)     Q  Quit", new Vector2(0.5f, 0.5f), new Vector2(0f, -48f), new Vector2(1200f, 160f), 28f, Color.white, TextAlignmentOptions.Center);
        ctx.WinPanel.SetActive(false);

        ctx.Compass = canvasGo.AddComponent<CompassHUD>();
        ctx.MapUi = canvasGo.AddComponent<MapUI>();
    }

    static void CreateGroundAndWalls(Ctx ctx)
    {
        Wall(ctx.World, "Ground", new Vector3(0f, -0.5f, 88f), new Vector3(120f, 1f, 190f), ctx.Mat["Concrete"]);
        Decal(ctx.World, "Highway", new Vector3(0f, 0.02f, 60f), new Vector3(12f, 0.03f, 80f), ctx.Mat["Asphalt"], 0f);
        Decal(ctx.World, "ArenaFloor", new Vector3(0f, 0.02f, 122f), new Vector3(38f, 0.03f, 46f), ctx.Mat["Facade"], 0f);

        // Outer bounds
        Wall(ctx.World, "OuterSouth", new Vector3(0f, 3f, 0f), new Vector3(44f, 6f, 1f), ctx.Mat["Rock"]);
        Wall(ctx.World, "OuterNorth", new Vector3(0f, 3f, 174f), new Vector3(44f, 6f, 1f), ctx.Mat["Rock"]);
    }

    static void CreateArmory(Ctx ctx)
    {
        ctx.ArmoryMark = Marker(ctx, "WeaponCenterArmory", new Vector3(0f, 0f, 11f));
        var root = ctx.ArmoryMark;

        // Bunker walls (X: -10..10, Z: 2..20)
        Wall(root, "ArmoryWest", new Vector3(-10f, 2.2f, 11f), new Vector3(0.6f, 4.4f, 18f), ctx.Mat["Concrete"]);
        Wall(root, "ArmoryEast", new Vector3(10f, 2.2f, 11f), new Vector3(0.6f, 4.4f, 18f), ctx.Mat["Concrete"]);
        Wall(root, "ArmorySouth", new Vector3(0f, 2.2f, 2f), new Vector3(20f, 4.4f, 0.6f), ctx.Mat["Concrete"]);
        Wall(root, "ArmoryNorthL", new Vector3(-6f, 2.2f, 20f), new Vector3(8f, 4.4f, 0.6f), ctx.Mat["Concrete"]);
        Wall(root, "ArmoryNorthR", new Vector3(6f, 2.2f, 20f), new Vector3(8f, 4.4f, 0.6f), ctx.Mat["Concrete"]);
        Wall(root, "ArmoryNorthHeader", new Vector3(0f, 3.8f, 20f), new Vector3(4f, 1.2f, 0.6f), ctx.Mat["Concrete"]);
        Wall(root, "ArmoryRoof", new Vector3(0f, 4.5f, 11f), new Vector3(20.8f, 0.4f, 18.8f), ctx.Mat["MetalDark"]);

        var gate = new GameObject("ArmoryGate");
        gate.transform.SetParent(root, false);
        gate.transform.position = new Vector3(0f, 1.6f, 20f);
        SolidMesh(Child(gate.transform, "Visual"), "Mesh", Vector3.zero, new Vector3(3.8f, 3.2f, 0.35f), ctx.Mat["Door"], PrimitiveType.Cube);
        AddBox(gate, Vector3.zero, new Vector3(3.8f, 3.2f, 0.35f));
        ctx.ArmoryGate = gate.transform;

        // Tables & racks
        Wall(root, "WestRack", new Vector3(-7f, 0.45f, 11f), new Vector3(1.4f, 0.9f, 8f), ctx.Mat["MetalDark"]);
        Wall(root, "EastRack", new Vector3(7f, 0.45f, 11f), new Vector3(1.4f, 0.9f, 8f), ctx.Mat["MetalDark"]);
        PointLight(root, "ArmoryLightA", new Vector3(-4f, 3.7f, 10f), new Color(0.6f, 0.95f, 0.75f), 2.8f, 16f, true);
        PointLight(root, "ArmoryLightB", new Vector3(4f, 3.7f, 12f), new Color(0.6f, 0.95f, 0.75f), 2.8f, 16f, true);

        // 4 Mandatory Weapon Center pickups + supplies
        var rifle = CreatePickup(ctx, root, "Firearms", new Vector3(-6.9f, 1.15f, 9f), ctx.Mat["Metal"], PrimitiveType.Cube, new Vector3(0.2f, 0.22f, 0.9f));
        SolidMesh(rifle.transform.Find("Visual"), "Barrel", new Vector3(0f, 0.04f, 0.5f), new Vector3(0.08f, 0.08f, 0.5f), ctx.Mat["MetalDark"], PrimitiveType.Cube);

        var suit = CreatePickup(ctx, root, "Tactical Suit", new Vector3(-6.9f, 1.2f, 13f), ctx.Mat["ArmorBlue"], PrimitiveType.Cube, new Vector3(0.6f, 0.75f, 0.35f));
        SolidMesh(suit.transform.Find("Visual"), "Trim", new Vector3(0f, 0.1f, 0f), new Vector3(0.66f, 0.18f, 0.38f), ctx.Mat["MetalDark"], PrimitiveType.Cube);

        var nades = CreatePickup(ctx, root, "Grenades", new Vector3(6.9f, 1.15f, 9f), ctx.Mat["Olive"], PrimitiveType.Sphere, new Vector3(0.3f, 0.35f, 0.3f));
        SolidMesh(nades.transform.Find("Visual"), "Pin", new Vector3(0f, 0.2f, 0f), new Vector3(0.08f, 0.08f, 0.08f), ctx.Mat["Gold"], PrimitiveType.Cube);

        var comms = CreatePickup(ctx, root, "Working Comms Device", new Vector3(6.9f, 1.18f, 13f), ctx.Mat["GlowGreen"], PrimitiveType.Cube, new Vector3(0.45f, 0.32f, 0.32f));
        SolidMesh(comms.transform.Find("Visual"), "Antenna", new Vector3(0.15f, 0.3f, 0f), new Vector3(0.04f, 0.4f, 0.04f), ctx.Mat["Metal"], PrimitiveType.Cylinder);

        CreatePickup(ctx, root, "Painkillers", new Vector3(-2.5f, 0.4f, 14f), ctx.Mat["White"], PrimitiveType.Capsule, new Vector3(0.24f, 0.24f, 0.24f));
        CreatePickup(ctx, root, "Canned Rations", new Vector3(2.5f, 0.4f, 14f), ctx.Mat["Olive"], PrimitiveType.Cylinder, new Vector3(0.26f, 0.22f, 0.26f));
    }

    static void CreateRoadSection(Ctx ctx)
    {
        ctx.RoadMark = Marker(ctx, "RoadToUniversity", new Vector3(0f, 0f, 60f));
        var root = ctx.RoadMark;

        // Corridor side walls leading north to University courtyard (Z: 20..98)
        Wall(root, "RoadWallW", new Vector3(-16f, 2.5f, 59f), new Vector3(1.5f, 5f, 78f), ctx.Mat["Rock"]);
        Wall(root, "RoadWallE", new Vector3(16f, 2.5f, 59f), new Vector3(1.5f, 5f, 78f), ctx.Mat["Rock"]);

        // Cover barriers & mid-road supplies
        Wall(root, "BarrierA", new Vector3(-3.5f, 0.65f, 38f), new Vector3(3.4f, 1.3f, 0.9f), ctx.Mat["Concrete"]);
        Wall(root, "BarrierB", new Vector3(4.2f, 0.65f, 56f), new Vector3(3.6f, 1.3f, 0.9f), ctx.Mat["Concrete"]);
        Wall(root, "BarrierC", new Vector3(-3.8f, 0.65f, 76f), new Vector3(3.6f, 1.3f, 0.9f), ctx.Mat["Concrete"]);

        var ammo = CreatePickup(ctx, root, "Ammo", new Vector3(3.6f, 0.4f, 58f), ctx.Mat["Gold"], PrimitiveType.Cube, new Vector3(0.45f, 0.3f, 0.3f));
        SetInt(ammo.GetComponent<PickupItem>(), "amount", 30);
        CreatePickup(ctx, root, "Painkillers", new Vector3(-3.6f, 0.4f, 78f), ctx.Mat["White"], PrimitiveType.Capsule, new Vector3(0.24f, 0.24f, 0.24f));
    }

    static void CreateBossArenaAndComms(Ctx ctx)
    {
        ctx.ArenaMark = Marker(ctx, "UniversityCourtyard", new Vector3(0f, 0f, 122f));
        var arena = ctx.ArenaMark;

        // Courtyard walls (X: -20..20, Z: 98..146)
        Wall(arena, "ArenaWest", new Vector3(-20f, 3f, 122f), new Vector3(1.2f, 6f, 48f), ctx.Mat["Facade"]);
        Wall(arena, "ArenaEast", new Vector3(20f, 3f, 122f), new Vector3(1.2f, 6f, 48f), ctx.Mat["Facade"]);
        Wall(arena, "ArenaSouthW", new Vector3(-13f, 3f, 98f), new Vector3(14f, 6f, 1f), ctx.Mat["Facade"]);
        Wall(arena, "ArenaSouthE", new Vector3(13f, 3f, 98f), new Vector3(14f, 6f, 1f), ctx.Mat["Facade"]);
        Wall(arena, "ArenaNorthW", new Vector3(-11.5f, 3f, 146f), new Vector3(17f, 6f, 1f), ctx.Mat["Facade"]);
        Wall(arena, "ArenaNorthE", new Vector3(11.5f, 3f, 146f), new Vector3(17f, 6f, 1f), ctx.Mat["Facade"]);
        Wall(arena, "ArenaNorthHeader", new Vector3(0f, 5f, 146f), new Vector3(6f, 2f, 1f), ctx.Mat["Facade"]);

        // 4 Cover Pillars
        Vector3[] pillars =
        {
            new Vector3(-9f, 2.2f, 114f), new Vector3(9f, 2.2f, 114f),
            new Vector3(-9f, 2.2f, 132f), new Vector3(9f, 2.2f, 132f)
        };
        for (int i = 0; i < pillars.Length; i++)
            Wall(arena, "Pillar_" + i, pillars[i], new Vector3(2.2f, 4.4f, 2.2f), ctx.Mat["Concrete"]);

        // Boss patrol points
        ctx.BossPatrolPoints = new[]
        {
            Marker(ctx, "BearPatrol_0", new Vector3(-5f, 0f, 120f)),
            Marker(ctx, "BearPatrol_1", new Vector3(5f, 0f, 120f)),
            Marker(ctx, "BearPatrol_2", new Vector3(5f, 0f, 134f)),
            Marker(ctx, "BearPatrol_3", new Vector3(-5f, 0f, 134f))
        };

        // Arena resupply pickups
        var ammoA = CreatePickup(ctx, arena, "Ammo", new Vector3(-14f, 0.4f, 108f), ctx.Mat["Gold"], PrimitiveType.Cube, new Vector3(0.45f, 0.3f, 0.3f));
        SetInt(ammoA.GetComponent<PickupItem>(), "amount", 30);
        var nadesA = CreatePickup(ctx, arena, "Grenades", new Vector3(-14f, 0.4f, 109.2f), ctx.Mat["Olive"], PrimitiveType.Sphere, new Vector3(0.32f, 0.35f, 0.32f));
        SetInt(nadesA.GetComponent<PickupItem>(), "amount", 3);
        CreatePickup(ctx, arena, "Painkillers", new Vector3(14f, 0.4f, 126f), ctx.Mat["White"], PrimitiveType.Capsule, new Vector3(0.24f, 0.24f, 0.24f));
        var nadesB = CreatePickup(ctx, arena, "Grenades", new Vector3(14f, 0.4f, 127.2f), ctx.Mat["Olive"], PrimitiveType.Sphere, new Vector3(0.32f, 0.35f, 0.32f));
        SetInt(nadesB.GetComponent<PickupItem>(), "amount", 3);

        PointLight(arena, "CourtyardLamp", new Vector3(0f, 6.5f, 124f), new Color(0.8f, 0.85f, 1f), 2.2f, 35f, true);

        // Comms Center Room (X: -12..12, Z: 146..170)
        ctx.CommsMark = Marker(ctx, "UniversityCommsCenter", new Vector3(0f, 0f, 160f));
        var commsRoom = ctx.CommsMark;
        Wall(commsRoom, "CommsWest", new Vector3(-12f, 2.8f, 158f), new Vector3(1f, 5.6f, 24f), ctx.Mat["Facade"]);
        Wall(commsRoom, "CommsEast", new Vector3(12f, 2.8f, 158f), new Vector3(1f, 5.6f, 24f), ctx.Mat["Facade"]);
        Wall(commsRoom, "CommsNorth", new Vector3(0f, 2.8f, 170f), new Vector3(24f, 5.6f, 1f), ctx.Mat["Facade"]);
        Wall(commsRoom, "CommsRoof", new Vector3(0f, 5.7f, 158f), new Vector3(25f, 0.4f, 25f), ctx.Mat["MetalDark"]);

        var door = new GameObject("CommsDoor");
        door.transform.SetParent(commsRoom, false);
        door.transform.position = new Vector3(0f, 2f, 146f);
        SolidMesh(Child(door.transform, "Visual"), "Mesh", Vector3.zero, new Vector3(5.8f, 4f, 0.45f), ctx.Mat["Door"], PrimitiveType.Cube);
        AddBox(door, Vector3.zero, new Vector3(5.8f, 4f, 0.45f));
        ctx.CommsDoor = door.transform;

        ctx.CommsGuideLight = PointLight(commsRoom, "CommsGuideLight", new Vector3(0f, 4.5f, 148f), new Color(0.2f, 1f, 0.35f), 4.2f, 18f, false);

        // Endgame Comms Terminal
        var term = new GameObject("EndgameCommsTerminal");
        term.transform.SetParent(commsRoom, false);
        term.transform.position = new Vector3(0f, 0f, 162f);
        var visual = Child(term.transform, "Visual");
        SolidMesh(visual, "Desk", new Vector3(0f, 0.55f, 0f), new Vector3(3.4f, 1.1f, 1.4f), ctx.Mat["MetalDark"], PrimitiveType.Cube);
        SolidMesh(visual, "RadioRack", new Vector3(0f, 1.55f, 0.2f), new Vector3(2.2f, 1.1f, 0.7f), ctx.Mat["Metal"], PrimitiveType.Cube);
        var indicator = SolidMesh(visual, "RadioIndicator", new Vector3(0f, 1.95f, -0.2f), new Vector3(0.32f, 0.32f, 0.16f), ctx.Mat["GlowRed"], PrimitiveType.Sphere);
        var beaconLight = PointLight(term.transform, "BeaconLight", new Vector3(0f, 2.8f, 0f), new Color(0.2f, 1f, 0.35f), 5f, 18f, false);
        AddBox(term, new Vector3(0f, 1.05f, 0f), new Vector3(3.5f, 2.1f, 1.6f));

        ctx.CommsTerminal = term.AddComponent<EndgameCommsTerminal>();
        SetObject(ctx.CommsTerminal, "inventory", ctx.Inventory);
        SetObject(ctx.CommsTerminal, "indicatorRenderer", indicator.GetComponent<Renderer>());
        SetObject(ctx.CommsTerminal, "beaconLight", beaconLight);
        SetObject(ctx.CommsTerminal, "sfx", ctx.Sfx);
    }

    static void BakeNavMesh(Ctx ctx)
    {
        var surface = ctx.World.gameObject.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.Children;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.layerMask = ~0;
        surface.BuildNavMesh();
    }

    static void CreateRoadEnemies(Ctx ctx)
    {
        Vector3[] positions =
        {
            new Vector3(-4.5f, 0f, 52f),
            new Vector3(4.5f, 0f, 74f)
        };

        for (int i = 0; i < positions.Length; i++)
        {
            var go = new GameObject("RoadHostile_" + (i + 1));
            go.transform.SetParent(ctx.World, true);
            go.transform.position = positions[i];

            var visual = Child(go.transform, "Visual");
            SolidMesh(visual, "Body", new Vector3(0f, 0.95f, 0f), new Vector3(0.5f, 0.95f, 0.36f), ctx.Mat["Enemy"], PrimitiveType.Capsule);
            SolidMesh(visual, "Head", new Vector3(0f, 1.68f, 0f), new Vector3(0.3f, 0.32f, 0.3f), ctx.Mat["Enemy"], PrimitiveType.Sphere);
            SolidMesh(visual, "EyeL", new Vector3(-0.07f, 1.71f, 0.13f), new Vector3(0.05f, 0.05f, 0.05f), ctx.Mat["EnemyEye"], PrimitiveType.Sphere);
            SolidMesh(visual, "EyeR", new Vector3(0.07f, 1.71f, 0.13f), new Vector3(0.05f, 0.05f, 0.05f), ctx.Mat["EnemyEye"], PrimitiveType.Sphere);

            var col = go.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.95f, 0f);
            col.height = 1.9f;
            col.radius = 0.42f;

            var agent = go.AddComponent<NavMeshAgent>();
            agent.radius = 0.42f;
            agent.height = 1.9f;
            agent.speed = 4.9f;
            agent.angularSpeed = 360f;
            agent.acceleration = 14f;
            agent.stoppingDistance = 1.5f;
            if (NavMesh.SamplePosition(positions[i], out NavMeshHit hit, 8f, NavMesh.AllAreas))
                agent.Warp(hit.position);

            var ai = go.AddComponent<CannibalAI>();
            var so = new SerializedObject(ai);
            so.FindProperty("maxHealth").floatValue = 90f;
            so.FindProperty("alertRadius").floatValue = 18f;
            so.FindProperty("attackRange").floatValue = 2.2f;
            so.FindProperty("attackDamage").floatValue = 16f;
            so.FindProperty("startDormant").boolValue = false;
            so.FindProperty("useLeash").boolValue = false;
            so.FindProperty("sfx").objectReferenceValue = ctx.Sfx;
            so.FindProperty("visualRoot").objectReferenceValue = visual;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    static void CreateBearBoss(Ctx ctx)
    {
        var bear = new GameObject("MutilatedBearBoss");
        bear.transform.SetParent(ctx.World, true);
        bear.transform.position = new Vector3(0f, 0f, 126f);

        var visual = Child(bear.transform, "Visual");
        var torso = SolidMesh(visual, "Torso", new Vector3(0f, 1.3f, 0f), new Vector3(1.55f, 1.4f, 2.6f), ctx.Mat["BearFur"], PrimitiveType.Capsule);
        var scar = SolidMesh(visual, "MutatedShoulder", new Vector3(-0.55f, 1.75f, 0.55f), new Vector3(0.75f, 0.72f, 0.9f), ctx.Mat["BearScar"], PrimitiveType.Sphere);
        var head = SolidMesh(visual, "Head", new Vector3(0f, 1.85f, 1.35f), new Vector3(0.82f, 0.75f, 0.95f), ctx.Mat["BearFur"], PrimitiveType.Sphere);
        SolidMesh(visual, "EyeL", new Vector3(-0.18f, 1.98f, 1.76f), new Vector3(0.11f, 0.11f, 0.11f), ctx.Mat["GlowRed"], PrimitiveType.Sphere);
        SolidMesh(visual, "EyeR", new Vector3(0.18f, 1.98f, 1.76f), new Vector3(0.11f, 0.11f, 0.11f), ctx.Mat["GlowRed"], PrimitiveType.Sphere);

        var col = bear.AddComponent<CapsuleCollider>();
        col.center = new Vector3(0f, 1.25f, 0f);
        col.height = 2.5f;
        col.radius = 0.95f;

        var agent = bear.AddComponent<NavMeshAgent>();
        agent.radius = 0.85f;
        agent.height = 2.4f;
        agent.speed = 4.6f;
        agent.angularSpeed = 300f;
        agent.acceleration = 16f;
        agent.stoppingDistance = 2.1f;
        if (NavMesh.SamplePosition(bear.transform.position, out NavMeshHit hit, 10f, NavMesh.AllAreas))
            agent.Warp(hit.position);

        ctx.Boss = bear.AddComponent<MutilatedBearBossAI>();
        var so = new SerializedObject(ctx.Boss);
        so.FindProperty("maxHealth").floatValue = 600f;
        so.FindProperty("aggroRadius").floatValue = 26f;
        so.FindProperty("bossHud").objectReferenceValue = ctx.BossHud;
        so.FindProperty("sfx").objectReferenceValue = ctx.Sfx;
        so.FindProperty("visualRoot").objectReferenceValue = visual;

        var points = so.FindProperty("patrolPoints");
        points.arraySize = ctx.BossPatrolPoints.Length;
        for (int i = 0; i < ctx.BossPatrolPoints.Length; i++)
            points.GetArrayElementAtIndex(i).objectReferenceValue = ctx.BossPatrolPoints[i];

        var renderers = so.FindProperty("tintRenderers");
        renderers.arraySize = 3;
        renderers.GetArrayElementAtIndex(0).objectReferenceValue = torso.GetComponent<Renderer>();
        renderers.GetArrayElementAtIndex(1).objectReferenceValue = scar.GetComponent<Renderer>();
        renderers.GetArrayElementAtIndex(2).objectReferenceValue = head.GetComponent<Renderer>();
        so.ApplyModifiedPropertiesWithoutUndo();

        SetObject(ctx.CommsTerminal, "boss", ctx.Boss);
    }

    static void Wire(Ctx ctx)
    {
        SetObject(ctx.Combat, "weaponHudText", ctx.WeaponHudText);

        var interactor = new SerializedObject(ctx.Interactor);
        interactor.FindProperty("promptText").objectReferenceValue = ctx.Prompt;
        interactor.FindProperty("crosshair").objectReferenceValue = ctx.Crosshair;
        interactor.FindProperty("winPanel").objectReferenceValue = ctx.WinPanel;
        var hide = interactor.FindProperty("hideWhenActive");
        hide.arraySize = 3;
        hide.GetArrayElementAtIndex(0).objectReferenceValue = ctx.Pause;
        hide.GetArrayElementAtIndex(1).objectReferenceValue = ctx.Death;
        hide.GetArrayElementAtIndex(2).objectReferenceValue = ctx.Map;
        interactor.ApplyModifiedPropertiesWithoutUndo();

        SetObject(ctx.Inventory, "inventoryText", ctx.InventoryText);
        SetObject(ctx.Objectives, "objectiveText", ctx.ObjectiveText);
        SetObject(ctx.Compass, "compassText", ctx.CompassText);
        SetObject(ctx.Compass, "inventory", ctx.Inventory);

        var cutSo = new SerializedObject(ctx.Cutscene);
        cutSo.FindProperty("fadeGroup").objectReferenceValue = ctx.CutsceneFade;
        cutSo.FindProperty("subtitlePanel").objectReferenceValue = ctx.SubtitlePanel;
        cutSo.FindProperty("subtitleText").objectReferenceValue = ctx.SubtitleText;
        cutSo.FindProperty("fpc").objectReferenceValue = ctx.Fpc;
        cutSo.FindProperty("inputs").objectReferenceValue = ctx.Inputs;
        cutSo.ApplyModifiedPropertiesWithoutUndo();

        var armorySo = new SerializedObject(ctx.Armory);
        armorySo.FindProperty("inventory").objectReferenceValue = ctx.Inventory;
        armorySo.FindProperty("vitals").objectReferenceValue = ctx.Vitals;
        armorySo.FindProperty("sfx").objectReferenceValue = ctx.Sfx;
        armorySo.ApplyModifiedPropertiesWithoutUndo();

        var map = new SerializedObject(ctx.MapUi);
        map.FindProperty("panel").objectReferenceValue = ctx.Map;
        map.FindProperty("mapArea").objectReferenceValue = ctx.MapArea;
        map.FindProperty("inventory").objectReferenceValue = ctx.Inventory;
        map.FindProperty("player").objectReferenceValue = ctx.Fpc.transform;
        map.FindProperty("sfx").objectReferenceValue = ctx.Sfx;
        map.FindProperty("worldMin").vector2Value = new Vector2(-55f, 0f);
        map.FindProperty("worldMax").vector2Value = new Vector2(55f, 175f);
        var markers = map.FindProperty("markers");
        string[] labels = { "Weapon Center", "Approach Road", "University Courtyard (Boss)", "University Comms Center" };
        Transform[] targets = { ctx.ArmoryMark, ctx.RoadMark, ctx.ArenaMark, ctx.CommsMark };
        Color[] colors =
        {
            new Color(0.35f, 0.95f, 0.45f),
            new Color(0.95f, 0.85f, 0.35f),
            new Color(1f, 0.25f, 0.2f),
            new Color(0.35f, 0.85f, 1f)
        };
        bool[] startHidden = { false, false, false, true };
        markers.arraySize = labels.Length;
        for (int i = 0; i < labels.Length; i++)
        {
            var element = markers.GetArrayElementAtIndex(i);
            element.FindPropertyRelative("label").stringValue = labels[i];
            element.FindPropertyRelative("worldTarget").objectReferenceValue = targets[i];
            element.FindPropertyRelative("color").colorValue = colors[i];
            element.FindPropertyRelative("startHidden").boolValue = startHidden[i];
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
        vitals.FindProperty("armorFill").objectReferenceValue = ctx.ArmorFill;
        vitals.FindProperty("damageVignette").objectReferenceValue = ctx.Vignette;
        vitals.ApplyModifiedPropertiesWithoutUndo();

        var flow = new SerializedObject(ctx.Flow);
        flow.FindProperty("objectives").objectReferenceValue = ctx.Objectives;
        flow.FindProperty("map").objectReferenceValue = ctx.MapUi;
        flow.FindProperty("compass").objectReferenceValue = ctx.Compass;
        flow.FindProperty("inventory").objectReferenceValue = ctx.Inventory;
        flow.FindProperty("vitals").objectReferenceValue = ctx.Vitals;
        flow.FindProperty("inputs").objectReferenceValue = ctx.Inputs;
        flow.FindProperty("fpc").objectReferenceValue = ctx.Fpc;
        flow.FindProperty("cutscene").objectReferenceValue = ctx.Cutscene;
        flow.FindProperty("armory").objectReferenceValue = ctx.Armory;
        flow.FindProperty("armoryGate").objectReferenceValue = ctx.ArmoryGate;
        flow.FindProperty("boss").objectReferenceValue = ctx.Boss;
        flow.FindProperty("commsDoor").objectReferenceValue = ctx.CommsDoor;
        flow.FindProperty("commsGuideLight").objectReferenceValue = ctx.CommsGuideLight;
        flow.FindProperty("commsTerminal").objectReferenceValue = ctx.CommsTerminal;
        flow.FindProperty("sfx").objectReferenceValue = ctx.Sfx;
        flow.FindProperty("pausePanel").objectReferenceValue = ctx.Pause;
        flow.FindProperty("deathPanel").objectReferenceValue = ctx.Death;
        flow.FindProperty("winPanel").objectReferenceValue = ctx.WinPanel;
        flow.FindProperty("winHint").objectReferenceValue = ctx.WinHint;
        flow.FindProperty("deathText").objectReferenceValue = ctx.DeathText;
        flow.FindProperty("subtitlePanel").objectReferenceValue = ctx.SubtitlePanel;
        flow.FindProperty("subtitleText").objectReferenceValue = ctx.SubtitleText;
        flow.ApplyModifiedPropertiesWithoutUndo();
    }

    static void Wall(Transform parent, string name, Vector3 pos, Vector3 size, Material mat)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        var visual = Child(go.transform, "Visual");
        SolidMesh(visual, "Mesh", Vector3.zero, size, mat, PrimitiveType.Cube);
        AddBox(go, Vector3.zero, size);
    }

    static void Decal(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, float yaw)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        var visual = Child(go.transform, "Visual");
        SolidMesh(visual, "Mesh", Vector3.zero, scale, mat, PrimitiveType.Cube);
    }

    static Transform Marker(Ctx ctx, string name, Vector3 pos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(ctx.World, false);
        go.transform.position = pos;
        return go.transform;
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

    static void AddBox(GameObject go, Vector3 center, Vector3 size)
    {
        var box = go.AddComponent<BoxCollider>();
        box.center = center;
        box.size = size;
    }

    static GameObject CreatePickup(Ctx ctx, Transform parent, string itemName, Vector3 world, Material mat, PrimitiveType shape, Vector3 scale)
    {
        var go = new GameObject(itemName);
        go.transform.SetParent(parent, false);
        go.transform.position = world;
        var visual = Child(go.transform, "Visual");
        SolidMesh(visual, "Mesh", Vector3.zero, scale, mat, shape);
        var box = go.AddComponent<BoxCollider>();
        box.size = new Vector3(Mathf.Max(0.42f, scale.x), Mathf.Max(0.42f, scale.y), Mathf.Max(0.42f, scale.z));
        var pickup = go.AddComponent<PickupItem>();
        var so = new SerializedObject(pickup);
        so.FindProperty("itemName").stringValue = itemName;
        so.FindProperty("amount").intValue = 1;
        so.FindProperty("pickupSfx").objectReferenceValue = ctx.Sfx;
        so.ApplyModifiedPropertiesWithoutUndo();
        return go;
    }

    static GameObject Panel(string name, Transform parent, Color color)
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

    static void SetInt(UnityEngine.Object target, string field, int value)
    {
        var so = new SerializedObject(target);
        var prop = so.FindProperty(field);
        if (prop == null)
            throw new MissingFieldException(target.GetType().Name, field);

        prop.intValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static int AddBuildScene()
    {
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        for (int i = 0; i < scenes.Count; i++)
        {
            if (scenes[i].path == ScenePath)
            {
                scenes[i].enabled = true;
                EditorBuildSettings.scenes = scenes.ToArray();
                return i;
            }
        }

        scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
        return scenes.Count - 1;
    }
}
