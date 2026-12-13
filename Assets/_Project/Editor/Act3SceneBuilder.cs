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

public static class Act3SceneBuilder
{
    const string ScenePath = "Assets/_Project/Scenes/Act3_Ambush.unity";
    const string VolumePath = "Assets/_Project/Settings/Act3VolumeProfile.asset";
    const string ParticleMatPath = "Assets/_Project/Materials/Act3/FlameParticle.mat";
    const string MatDir = "Assets/_Project/Materials/Act3";

    sealed class Ctx
    {
        public Transform World;
        public Dictionary<string, Material> Mat;
        public Material ParticleMat;
        public TMP_FontAsset Font;
        public SimpleSfxPlayer Sfx;
        public ObjectiveManager Objectives;
        public Act3FlowManager Flow;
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
        public TMP_Text CompleteHint;
        public TMP_Text SubtitleText;
        public GameObject Crosshair;
        public GameObject Pause;
        public GameObject Death;
        public GameObject Complete;
        public GameObject Map;
        public GameObject SubtitlePanel;
        public CanvasGroup CutsceneFade;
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
        public WeaponCombatController Combat;
        public MapUI MapUi;
        public CompassHUD Compass;
        public BurialSite Burial;
        public LadyCaptainNPC Captain;
        public Transform CampOrigin;
        public Transform CampPlayerSpot;
        public Transform CampStandPoint;
        public Transform[] FeedSpots;
        public GameObject CampfireFlame;
        public Light CampfireLight;
        public ParticleSystem CampfireEmbers;
        public CannibalAI[] Cannibals;
        public Transform CrashMark;
        public Transform PilotMark;
        public Transform CampMark;
        public Transform CacheMark;
        public Transform Boar;
        public Transform CaveEntrance;
        public Transform Bonfire;
        public Transform Zones;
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

            EditorUtility.DisplayProgressBar("Last Signal", "Building Crash Site, Camp & Cache", 0.5f);
            CreateEnvironment(ctx);
            CreateCrashZone(ctx);
            CreatePilotAndCamp(ctx);
            CreateRangerCache(ctx);

            EditorUtility.DisplayProgressBar("Last Signal", "Baking NavMesh & Cannibals", 0.78f);
            BakeNavMesh(ctx);
            CreateCannibals(ctx);
            CreateBoar(ctx);
            CreateCave(ctx);
            CreateBonfire(ctx);
            CreatePathMarkersToUniversity(ctx);
            Wire(ctx);

            EditorUtility.DisplayProgressBar("Last Signal", "Saving Act 3", 0.92f);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            int buildIndex = AddBuildScene();
            AssetDatabase.SaveAssets();
            Debug.Log("Built Act 3 at " + ScenePath + " (buildIndex " + buildIndex + ").");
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
            "Ground", "Trail", "Bark", "Leaf", "Rock", "Metal", "Wood", "Cloth",
            "Grave", "Blood", "Pilot", "Enemy", "EnemyEye", "Weapon", "Bolts",
            "White", "Water", "Olive", "Amber", "Rope"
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
        map["Ground"] = MakeLit("Ground", new Color(0.2f, 0.24f, 0.14f), 0.1f);
        map["Trail"] = MakeLit("Trail", new Color(0.32f, 0.24f, 0.16f), 0.08f);
        map["Bark"] = MakeLit("Bark", new Color(0.28f, 0.18f, 0.1f), 0.12f);
        map["Leaf"] = MakeLit("Leaf", new Color(0.14f, 0.28f, 0.12f), 0.1f);
        map["Rock"] = MakeLit("Rock", new Color(0.32f, 0.32f, 0.3f), 0.14f);
        map["Metal"] = MakeLit("Metal", new Color(0.46f, 0.48f, 0.52f), 0.55f);
        map["Wood"] = MakeLit("Wood", new Color(0.42f, 0.28f, 0.14f), 0.16f);
        map["Cloth"] = MakeLit("Cloth", new Color(0.24f, 0.3f, 0.22f), 0.12f);
        map["Grave"] = MakeLit("Grave", new Color(0.26f, 0.18f, 0.12f), 0.1f);
        map["Blood"] = MakeLit("Blood", new Color(0.36f, 0.04f, 0.04f), 0.2f);
        map["Pilot"] = MakeLit("Pilot", new Color(0.18f, 0.26f, 0.38f), 0.22f);
        map["Enemy"] = MakeLit("Enemy", new Color(0.34f, 0.2f, 0.16f), 0.18f);
        map["EnemyEye"] = MakeEmissive("EnemyEye", new Color(0.8f, 0.15f, 0.1f), new Color(1.8f, 0.2f, 0.1f));
        map["Weapon"] = MakeLit("Weapon", new Color(0.26f, 0.28f, 0.32f), 0.6f);
        map["Bolts"] = MakeLit("Bolts", new Color(0.75f, 0.62f, 0.22f), 0.35f);
        map["White"] = MakeLit("White", new Color(0.88f, 0.88f, 0.86f), 0.2f);
        map["Water"] = MakeLit("Water", new Color(0.2f, 0.45f, 0.78f), 0.4f);
        map["Olive"] = MakeLit("Olive", new Color(0.32f, 0.36f, 0.18f), 0.2f);
        map["Amber"] = MakeEmissive("Amber", new Color(0.65f, 0.35f, 0.06f), new Color(1.6f, 0.75f, 0.15f));
        map["Rope"] = MakeLit("Rope", new Color(0.65f, 0.56f, 0.4f), 0.14f);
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
        sun.shadowStrength = 0.86f;
        sun.intensity = 0.9f;
        sun.color = new Color(0.95f, 0.7f, 0.48f);
        sun.transform.rotation = Quaternion.Euler(22f, 35f, 0f);
        sun.lightmapBakeType = LightmapBakeType.Realtime;
        RenderSettings.sun = sun;
        ctx.Sun = sun;

        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.24f, 0.22f, 0.2f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.0085f;
        RenderSettings.fogColor = new Color(0.35f, 0.3f, 0.28f);

        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, VolumePath);
        var tonemap = AddVolumeComponent<Tonemapping>(profile);
        tonemap.mode.Override(TonemappingMode.ACES);
        var bloom = AddVolumeComponent<Bloom>(profile);
        bloom.threshold.Override(0.88f);
        bloom.intensity.Override(0.45f);
        bloom.scatter.Override(0.6f);
        var vignette = AddVolumeComponent<Vignette>(profile);
        vignette.intensity.Override(0.22f);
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
        var systems = new GameObject("Act3Systems");
        ctx.Sfx = systems.AddComponent<SimpleSfxPlayer>();
        ctx.Objectives = systems.AddComponent<ObjectiveManager>();
        ctx.Flow = systems.AddComponent<Act3FlowManager>();
        ctx.Cutscene = systems.AddComponent<CutsceneSequenceController>();
        ctx.Vignette = systems.AddComponent<DamageVignette>();
    }

    static void CreatePlayer(Ctx ctx)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/FPP_Player.prefab");
        if (prefab == null)
            throw new FileNotFoundException("Missing Assets/_Project/Prefabs/FPP_Player.prefab");

        ctx.PlayerRoot = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        ctx.PlayerRoot.transform.position = new Vector3(0f, 0.15f, 0f);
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
        cam.backgroundColor = new Color(0.15f, 0.17f, 0.2f);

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
        SolidMesh(machete.transform, "Blade", new Vector3(0.32f, -0.18f, 0.68f), new Vector3(0.02f, 0.08f, 0.46f), ctx.Mat["Weapon"], PrimitiveType.Cube);
        machete.SetActive(false);

        var crossbow = Child(root, "CrossbowView").gameObject;
        SolidMesh(crossbow.transform, "Stock", new Vector3(0.28f, -0.22f, 0.56f), new Vector3(0.08f, 0.09f, 0.54f), ctx.Mat["Wood"], PrimitiveType.Cube);
        SolidMesh(crossbow.transform, "BowArm", new Vector3(0.28f, -0.18f, 0.78f), new Vector3(0.56f, 0.04f, 0.06f), ctx.Mat["Weapon"], PrimitiveType.Cube);
        SolidMesh(crossbow.transform, "LoadedBolt", new Vector3(0.28f, -0.16f, 0.72f), new Vector3(0.02f, 0.02f, 0.42f), ctx.Mat["Bolts"], PrimitiveType.Cube);
        crossbow.SetActive(false);

        var firearm = Child(root, "FirearmView").gameObject;
        SolidMesh(firearm.transform, "Body", new Vector3(0.3f, -0.22f, 0.58f), new Vector3(0.08f, 0.12f, 0.48f), ctx.Mat["Weapon"], PrimitiveType.Cube);
        SolidMesh(firearm.transform, "Barrel", new Vector3(0.3f, -0.18f, 0.88f), new Vector3(0.04f, 0.04f, 0.36f), ctx.Mat["Metal"], PrimitiveType.Cube);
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
        combatSo.FindProperty("projectileMat").objectReferenceValue = ctx.Mat["Bolts"];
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
        ctx.Prompt = Label(ctx, "PromptText", canvasGo.transform, string.Empty, new Vector2(0.5f, 0.5f), new Vector2(0f, -72f), new Vector2(1100f, 48f), 26f, Color.white, TextAlignmentOptions.Center);
        ctx.CompassText = Label(ctx, "CompassText", canvasGo.transform, "N  0°", new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(280f, 40f), 30f, new Color(0.95f, 0.9f, 0.7f), TextAlignmentOptions.Center);
        ctx.CompassText.gameObject.SetActive(false);

        var healthBg = ImageGo("HealthBar", canvasGo.transform, new Color(0.05f, 0.05f, 0.05f, 0.7f), new Vector2(0f, 1f), new Vector2(24f, -24f), new Vector2(280f, 18f));
        ctx.HealthFill = ChildFill(healthBg, new Color(0.75f, 0.16f, 0.12f));
        var staminaBg = ImageGo("StaminaBar", canvasGo.transform, new Color(0.05f, 0.05f, 0.05f, 0.7f), new Vector2(0f, 1f), new Vector2(24f, -48f), new Vector2(280f, 18f));
        ctx.StaminaFill = ChildFill(staminaBg, new Color(0.85f, 0.72f, 0.2f));
        Label(ctx, "HealthLabel", canvasGo.transform, "Health", new Vector2(0f, 1f), new Vector2(310f, -24f), new Vector2(120f, 18f), 16f, Color.white, TextAlignmentOptions.MidlineLeft);
        Label(ctx, "StaminaLabel", canvasGo.transform, "Stamina", new Vector2(0f, 1f), new Vector2(310f, -48f), new Vector2(120f, 18f), 16f, Color.white, TextAlignmentOptions.MidlineLeft);

        ctx.ObjectiveText = Label(ctx, "ObjectiveText", canvasGo.transform, "Objective:", new Vector2(0f, 1f), new Vector2(24f, -78f), new Vector2(960f, 140f), 22f, Color.white, TextAlignmentOptions.TopLeft);
        ctx.InventoryText = Label(ctx, "InventoryText", canvasGo.transform, "Inventory:\n(Empty)", new Vector2(0f, 0f), new Vector2(24f, 24f), new Vector2(420f, 220f), 20f, Color.white, TextAlignmentOptions.BottomLeft);
        ctx.WeaponHudText = Label(ctx, "WeaponHudText", canvasGo.transform, "Weapon: Unarmed", new Vector2(1f, 0f), new Vector2(-24f, 150f), new Vector2(540f, 70f), 20f, new Color(1f, 0.92f, 0.7f), TextAlignmentOptions.BottomRight);
        Label(ctx, "ControlHint", canvasGo.transform, "E  Interact   M  Map\n5/6  Machete / Crossbow\nLMB  Attack   F/L  Flashlight\nEsc  Pause", new Vector2(1f, 0f), new Vector2(-24f, 24f), new Vector2(420f, 120f), 19f, new Color(0.9f, 0.9f, 0.9f), TextAlignmentOptions.BottomRight);

        var overlay = ImageGo("DamageVignette", canvasGo.transform, new Color(0.65f, 0.02f, 0.02f, 0f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920f, 1080f));
        Stretch(overlay.GetComponent<RectTransform>());
        SetObject(ctx.Vignette, "overlay", overlay.GetComponent<Image>());
        SetObject(ctx.Vignette, "volume", ctx.Volume);
        SetFloat(ctx.Vignette, "restingIntensity", 0.22f);

        var fadeGo = Panel("CutsceneFade", canvasGo.transform, Color.black);
        ctx.CutsceneFade = fadeGo.AddComponent<CanvasGroup>();
        ctx.CutsceneFade.alpha = 0f;
        ctx.CutsceneFade.blocksRaycasts = false;

        ctx.SubtitlePanel = ImageGo("SubtitlePanel", canvasGo.transform, new Color(0f, 0f, 0f, 0.78f), new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(1500f, 120f));
        ctx.SubtitleText = Label(ctx, "SubtitleText", ctx.SubtitlePanel.transform, string.Empty, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1420f, 100f), 26f, new Color(0.96f, 0.9f, 0.75f), TextAlignmentOptions.Center);
        ctx.SubtitlePanel.SetActive(false);

        ctx.Map = Panel("MapPanel", canvasGo.transform, new Color(0.04f, 0.05f, 0.07f, 0.92f));
        Label(ctx, "MapTitle", ctx.Map.transform, "CRASH VALLEY MAP", new Vector2(0.5f, 1f), new Vector2(0f, -36f), new Vector2(800f, 40f), 32f, new Color(0.85f, 0.9f, 0.95f), TextAlignmentOptions.Center);
        var area = ImageGo("MapArea", ctx.Map.transform, new Color(0.1f, 0.12f, 0.14f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(760f, 760f));
        ctx.MapArea = area.GetComponent<RectTransform>();
        Label(ctx, "MapHint", ctx.Map.transform, "M or Esc to close", new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(500f, 30f), 20f, Color.white, TextAlignmentOptions.Center);
        ctx.Map.SetActive(false);

        ctx.Pause = Panel("PausePanel", canvasGo.transform, new Color(0f, 0f, 0f, 0.72f));
        Label(ctx, "PauseText", ctx.Pause.transform, "PAUSED\n\nEsc  Resume\nR  Restart Act 3\nQ  Quit", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 360f), 40f, Color.white, TextAlignmentOptions.Center);
        ctx.Pause.SetActive(false);

        ctx.Death = Panel("YouDiedPanel", canvasGo.transform, new Color(0.15f, 0f, 0f, 0.78f));
        ctx.DeathText = Label(ctx, "YouDiedText", ctx.Death.transform, "You Died", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800f, 120f), 64f, Color.white, TextAlignmentOptions.Center);
        ctx.Death.SetActive(false);

        ctx.Complete = Panel("ActCompletePanel", canvasGo.transform, new Color(0.02f, 0.03f, 0.05f, 0.84f));
        Label(ctx, "CompleteTitle", ctx.Complete.transform, "ACT 3 COMPLETE — Ambush Survived", new Vector2(0.5f, 0.5f), new Vector2(0f, 48f), new Vector2(1600f, 90f), 42f, new Color(1f, 0.88f, 0.62f), TextAlignmentOptions.Center);
        ctx.CompleteHint = Label(ctx, "CompleteHint", ctx.Complete.transform, "R  Replay Act 3\nN  Act 4", new Vector2(0.5f, 0.5f), new Vector2(0f, -50f), new Vector2(700f, 110f), 28f, Color.white, TextAlignmentOptions.Center);
        ctx.Complete.SetActive(false);

        ctx.Compass = canvasGo.AddComponent<CompassHUD>();
        ctx.MapUi = canvasGo.AddComponent<MapUI>();
    }

    static void CreateEnvironment(Ctx ctx)
    {
        Wall(ctx.World, "Ground", new Vector3(0f, -0.5f, 40f), new Vector3(160f, 1f, 160f), ctx.Mat["Ground"]);
        Decal(ctx.World, "NorthTrail", new Vector3(0f, 0.02f, 16f), new Vector3(4.5f, 0.03f, 30f), ctx.Mat["Trail"], 0f);
        Decal(ctx.World, "EastTrail", new Vector3(11f, 0.02f, 38f), new Vector3(24f, 0.03f, 3.8f), ctx.Mat["Trail"], -28f);
        Decal(ctx.World, "WestEscapeTrail", new Vector3(-2f, 0.02f, 62f), new Vector3(54f, 0.03f, 4.2f), ctx.Mat["Trail"], 0f);

        // Perimeter bounds so player stays inside playable valley
        Wall(ctx.World, "BoundsNorth", new Vector3(0f, 3f, 114f), new Vector3(150f, 6f, 2f), ctx.Mat["Rock"]);
        Wall(ctx.World, "BoundsSouth", new Vector3(0f, 3f, -34f), new Vector3(150f, 6f, 2f), ctx.Mat["Rock"]);
        Wall(ctx.World, "BoundsWest", new Vector3(-74f, 3f, 40f), new Vector3(2f, 6f, 150f), ctx.Mat["Rock"]);
        Wall(ctx.World, "BoundsEast", new Vector3(74f, 3f, 40f), new Vector3(2f, 6f, 150f), ctx.Mat["Rock"]);

        var rng = new System.Random(303);
        int trees = 0;
        int guard = 0;
        while (trees < 46 && guard < 400)
        {
            guard++;
            float x = -66f + (float)rng.NextDouble() * 132f;
            float z = -22f + (float)rng.NextDouble() * 126f;
            var pt = new Vector2(x, z);
            if (Vector2.Distance(pt, new Vector2(0f, 0f)) < 8f) continue;
            if (Vector2.Distance(pt, new Vector2(0f, 32f)) < 14f) continue;
            if (Vector2.Distance(pt, new Vector2(22f, 44f)) < 10f) continue;
            if (Vector2.Distance(pt, new Vector2(24f, 62f)) < 12f) continue;
            if (Vector2.Distance(pt, new Vector2(-28f, 62f)) < 11f) continue;
            if (Mathf.Abs(z - 62f) < 5f && x > -30f && x < 26f) continue;

            CreateTree(ctx, new Vector3(x, 0f, z));
            trees++;
        }

        Vector3[] rocks =
        {
            new Vector3(-12f, 0.4f, 14f), new Vector3(10f, 0.4f, 18f),
            new Vector3(-14f, 0.5f, 46f), new Vector3(8f, 0.4f, 52f),
            new Vector3(-4f, 0.4f, 74f), new Vector3(14f, 0.4f, 76f)
        };
        for (int i = 0; i < rocks.Length; i++)
            CreateRock(ctx, rocks[i]);
    }

    static void CreateCrashZone(Ctx ctx)
    {
        ctx.CrashMark = Marker(ctx, "CrashZone", new Vector3(0f, 0f, 32f));
        SpawnWreck(ctx, ctx.CrashMark, "PlaneWreck_A", new Vector3(-7f, 0.4f, 34f), new Vector3(12f, 25f, 18f));
        SpawnWreck(ctx, ctx.CrashMark, "PlaneWreck_B", new Vector3(7f, 0.3f, 25f), new Vector3(-8f, -140f, -15f));

        // Shovel & survival pickups near crash zone
        var shovel = CreatePickup(ctx, ctx.CrashMark, "Shovel", new Vector3(-3.2f, 0.35f, 24.5f), ctx.Mat["Wood"], PrimitiveType.Cylinder, new Vector3(0.1f, 0.65f, 0.1f));
        SolidMesh(shovel.transform.Find("Visual"), "SpadeHead", new Vector3(0f, 0.68f, 0f), new Vector3(0.28f, 0.22f, 0.06f), ctx.Mat["Metal"], PrimitiveType.Cube);

        CreatePickup(ctx, ctx.CrashMark, "Painkillers", new Vector3(3.2f, 0.3f, 28f), ctx.Mat["White"], PrimitiveType.Capsule, new Vector3(0.24f, 0.24f, 0.24f));
        CreatePickup(ctx, ctx.CrashMark, "Canned Rations", new Vector3(-2.5f, 0.3f, 35.5f), ctx.Mat["Olive"], PrimitiveType.Cylinder, new Vector3(0.26f, 0.22f, 0.26f));

        // Burial Site (parents' bodies + dug grave)
        var burialGo = new GameObject("ParentsBurialSite");
        burialGo.transform.SetParent(ctx.CrashMark, false);
        burialGo.transform.position = new Vector3(0f, 0f, 32f);
        var visual = Child(burialGo.transform, "Visual");
        SolidMesh(visual, "BodyCoverA", new Vector3(-0.75f, 0.16f, 0f), new Vector3(0.75f, 0.32f, 1.8f), ctx.Mat["Cloth"], PrimitiveType.Cube);
        SolidMesh(visual, "BodyCoverB", new Vector3(0.75f, 0.16f, 0f), new Vector3(0.75f, 0.32f, 1.8f), ctx.Mat["Cloth"], PrimitiveType.Cube);
        SolidMesh(visual, "BloodPatch", new Vector3(0f, 0.03f, 0.5f), new Vector3(2.4f, 0.02f, 1.2f), ctx.Mat["Blood"], PrimitiveType.Cube);

        var dug = Child(visual, "DugGraveVisual").gameObject;
        SolidMesh(dug.transform, "MoundA", new Vector3(-0.75f, 0.25f, 0f), new Vector3(0.9f, 0.4f, 2f), ctx.Mat["Grave"], PrimitiveType.Sphere);
        SolidMesh(dug.transform, "MoundB", new Vector3(0.75f, 0.25f, 0f), new Vector3(0.9f, 0.4f, 2f), ctx.Mat["Grave"], PrimitiveType.Sphere);
        SolidMesh(dug.transform, "MarkerPost", new Vector3(0f, 0.65f, 1.15f), new Vector3(0.1f, 1.2f, 0.1f), ctx.Mat["Wood"], PrimitiveType.Cube);
        SolidMesh(dug.transform, "MarkerCross", new Vector3(0f, 0.95f, 1.15f), new Vector3(0.65f, 0.09f, 0.1f), ctx.Mat["Wood"], PrimitiveType.Cube);
        dug.SetActive(false);

        var dirtHost = new GameObject("DirtParticles");
        dirtHost.transform.SetParent(burialGo.transform, false);
        dirtHost.transform.localPosition = new Vector3(0f, 0.2f, 0f);
        var dirtPs = MakeParticles(dirtHost, ctx.ParticleMat, new Color(0.42f, 0.3f, 0.18f, 0.9f), 32f, 0.22f, 2.2f);
        var dirtMain = dirtPs.main;
        dirtMain.loop = false;
        dirtMain.duration = 0.8f;

        var box = burialGo.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, 0.5f, 0f);
        box.size = new Vector3(2.8f, 1.2f, 2.4f);

        ctx.Burial = burialGo.AddComponent<BurialSite>();
        SetObject(ctx.Burial, "inventory", ctx.Inventory);
        SetObject(ctx.Burial, "dugGraveVisual", dug);
        SetObject(ctx.Burial, "dirtParticles", dirtPs);
        SetObject(ctx.Burial, "flow", ctx.Flow);
        SetObject(ctx.Burial, "sfx", ctx.Sfx);
    }

    static void SpawnWreck(Ctx ctx, Transform parent, string name, Vector3 pos, Vector3 euler)
    {
        var wreck = new GameObject(name);
        wreck.transform.SetParent(parent, false);
        wreck.transform.position = pos;
        var visual = Child(wreck.transform, "Visual");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/EmbersStorm - Free Piper M350 Plane/Prefabs/Piper M350.prefab");
        if (prefab != null)
        {
            var plane = (GameObject)PrefabUtility.InstantiatePrefab(prefab, visual);
            plane.transform.localPosition = Vector3.zero;
            plane.transform.localRotation = Quaternion.Euler(euler);
            var renderers = plane.GetComponentsInChildren<Renderer>();
            if (renderers.Length > 0)
            {
                var bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++)
                    bounds.Encapsulate(renderers[i].bounds);
                float max = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
                if (max > 0.01f && (max < 3f || max > 22f))
                    plane.transform.localScale *= 9f / max;
            }

            var colliders = plane.GetComponentsInChildren<Collider>();
            for (int i = 0; i < colliders.Length; i++)
                colliders[i].enabled = false;
        }
        else
        {
            SolidMesh(visual, "Fuselage", new Vector3(0f, 0.7f, 0f), new Vector3(1.5f, 1.3f, 6.5f), ctx.Mat["Metal"], PrimitiveType.Cube);
        }

        AddBox(wreck, new Vector3(0f, 0.9f, 0f), new Vector3(2.8f, 1.8f, 4.5f));
    }

    static void CreatePilotAndCamp(Ctx ctx)
    {
        ctx.PilotMark = Marker(ctx, "PilotWreck", new Vector3(22f, 0f, 44f));
        Wall(ctx.PilotMark, "TailDebris", new Vector3(25.5f, 0.8f, 44f), new Vector3(2.2f, 1.6f, 4.4f), ctx.Mat["Metal"]);
        PointLight(ctx.PilotMark, "EmergencyFlare", new Vector3(22f, 1.5f, 45.5f), new Color(1f, 0.45f, 0.25f), 2.2f, 10f, true);

        ctx.CampOrigin = Marker(ctx, "CampOrigin", new Vector3(24f, 0f, 62f));
        ctx.CampMark = ctx.CampOrigin;
        ctx.CampPlayerSpot = Marker(ctx, "CampPlayerSpot", new Vector3(22.2f, 0.15f, 60.2f));
        ctx.CampPlayerSpot.LookAt(new Vector3(25f, 0.9f, 62.5f));
        ctx.CampStandPoint = Marker(ctx, "CampStandPoint", new Vector3(25.4f, 0f, 62.8f));
        ctx.CampStandPoint.LookAt(new Vector3(23f, 0f, 61f));

        ctx.FeedSpots = new[]
        {
            Marker(ctx, "FeedSpot_0", new Vector3(22f, 0f, 65f)),
            Marker(ctx, "FeedSpot_1", new Vector3(27f, 0f, 63f)),
            Marker(ctx, "FeedSpot_2", new Vector3(25f, 0f, 58f))
        };

        // Camp props
        var campVisual = Child(ctx.CampOrigin, "Visual");
        SolidMesh(campVisual, "Tent", new Vector3(3.2f, 0.9f, 3.2f), new Vector3(3.4f, 1.8f, 2.6f), ctx.Mat["Cloth"], PrimitiveType.Cube);
        SolidMesh(campVisual, "StoneRing", new Vector3(0f, 0.14f, 0f), new Vector3(1.1f, 0.28f, 1.1f), ctx.Mat["Rock"], PrimitiveType.Cylinder);

        var flame = new GameObject("CampfireFlame");
        flame.transform.SetParent(ctx.CampOrigin, false);
        flame.transform.localPosition = new Vector3(0f, 0.45f, 0f);
        var light = flame.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.56f, 0.18f);
        light.range = 13f;
        light.intensity = 3.2f;
        light.shadows = LightShadows.None;
        light.enabled = false;
        var embers = MakeParticles(flame, ctx.ParticleMat, new Color(1f, 0.48f, 0.14f, 0.9f), 22f, 0.28f, 1.2f);
        flame.SetActive(false);
        ctx.CampfireFlame = flame;
        ctx.CampfireLight = light;
        ctx.CampfireEmbers = embers;

        // Lady Captain NPC
        var captainGo = new GameObject("LadyCaptainNPC");
        captainGo.transform.SetParent(ctx.World, false);
        captainGo.transform.position = new Vector3(22f, 0f, 44f);
        var visual = Child(captainGo.transform, "Visual");

        var standing = Child(visual, "StandingVisual").gameObject;
        SolidMesh(standing.transform, "Torso", new Vector3(0f, 1.05f, 0f), new Vector3(0.45f, 0.9f, 0.32f), ctx.Mat["Pilot"], PrimitiveType.Capsule);
        SolidMesh(standing.transform, "Head", new Vector3(0f, 1.72f, 0f), new Vector3(0.28f, 0.3f, 0.28f), ctx.Mat["White"], PrimitiveType.Sphere);

        var collapsed = Child(visual, "CollapsedVisual").gameObject;
        SolidMesh(collapsed.transform, "Body", new Vector3(0f, 0.22f, 0f), new Vector3(0.45f, 0.34f, 1.4f), ctx.Mat["Pilot"], PrimitiveType.Capsule);
        SolidMesh(collapsed.transform, "Head", new Vector3(0f, 0.26f, 0.78f), new Vector3(0.26f, 0.26f, 0.26f), ctx.Mat["White"], PrimitiveType.Sphere);
        collapsed.SetActive(false);

        var arrow = SolidMesh(visual, "ArrowProp", new Vector3(0.06f, 0.48f, 0.85f), new Vector3(0.04f, 0.04f, 0.7f), ctx.Mat["Bolts"], PrimitiveType.Cylinder);
        arrow.transform.localRotation = Quaternion.Euler(45f, 15f, 0f);
        arrow.SetActive(false);

        var capCol = captainGo.AddComponent<CapsuleCollider>();
        capCol.center = new Vector3(0f, 0.95f, 0f);
        capCol.height = 1.9f;
        capCol.radius = 0.4f;

        ctx.Captain = captainGo.AddComponent<LadyCaptainNPC>();
        SetObject(ctx.Captain, "flow", ctx.Flow);
        SetObject(ctx.Captain, "standingVisual", standing);
        SetObject(ctx.Captain, "collapsedVisual", collapsed);
        SetObject(ctx.Captain, "arrowProp", arrow);
        SetObject(ctx.Captain, "campStandPoint", ctx.CampStandPoint);
    }

    static void CreateRangerCache(Ctx ctx)
    {
        ctx.CacheMark = Marker(ctx, "RangerWeaponCache", new Vector3(-28f, 0f, 62f));
        var root = ctx.CacheMark;
        Wall(root, "Floor", new Vector3(-28f, 0.08f, 62f), new Vector3(6f, 0.16f, 5f), ctx.Mat["Wood"]);
        Wall(root, "BackWall", new Vector3(-30.8f, 1.6f, 62f), new Vector3(0.3f, 3.2f, 5f), ctx.Mat["Wood"]);
        Wall(root, "NorthWall", new Vector3(-28f, 1.6f, 64.4f), new Vector3(6f, 3.2f, 0.3f), ctx.Mat["Wood"]);
        Wall(root, "SouthWall", new Vector3(-28f, 1.6f, 59.6f), new Vector3(6f, 3.2f, 0.3f), ctx.Mat["Wood"]);
        Wall(root, "Roof", new Vector3(-28f, 3.28f, 62f), new Vector3(6.4f, 0.24f, 5.4f), ctx.Mat["Bark"]);
        Wall(root, "WeaponTable", new Vector3(-28.8f, 0.45f, 62f), new Vector3(1.2f, 0.7f, 3.4f), ctx.Mat["Wood"]);
        PointLight(root, "CacheLantern", new Vector3(-28f, 2.7f, 62f), new Color(1f, 0.78f, 0.4f), 2.8f, 14f, true);

        var crossbow = CreatePickup(ctx, root, "Crossbow", new Vector3(-28.7f, 0.95f, 61.1f), ctx.Mat["Weapon"], PrimitiveType.Cube, new Vector3(0.55f, 0.14f, 0.7f));
        SolidMesh(crossbow.transform.Find("Visual"), "Bow", new Vector3(0f, 0f, 0.2f), new Vector3(0.9f, 0.06f, 0.1f), ctx.Mat["Wood"], PrimitiveType.Cube);

        var machete = CreatePickup(ctx, root, "Machete", new Vector3(-28.7f, 0.95f, 62.1f), ctx.Mat["Weapon"], PrimitiveType.Cube, new Vector3(0.1f, 0.06f, 0.7f));
        SolidMesh(machete.transform.Find("Visual"), "Grip", new Vector3(0f, 0f, -0.35f), new Vector3(0.12f, 0.08f, 0.2f), ctx.Mat["Wood"], PrimitiveType.Cube);

        var bolts = CreatePickup(ctx, root, "Crossbow Bolts", new Vector3(-28.7f, 0.95f, 63f), ctx.Mat["Bolts"], PrimitiveType.Cylinder, new Vector3(0.22f, 0.28f, 0.22f));
        SetInt(bolts.GetComponent<PickupItem>(), "amount", 12);

        CreatePickup(ctx, root, "Painkillers", new Vector3(-26.8f, 0.35f, 60.8f), ctx.Mat["White"], PrimitiveType.Capsule, new Vector3(0.24f, 0.24f, 0.24f));
        CreatePickup(ctx, root, "Water Bottle", new Vector3(-26.8f, 0.35f, 63.1f), ctx.Mat["Water"], PrimitiveType.Cylinder, new Vector3(0.22f, 0.3f, 0.22f));
    }

    static void BakeNavMesh(Ctx ctx)
    {
        var surface = ctx.World.gameObject.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.Children;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.layerMask = ~0;
        surface.BuildNavMesh();
    }

    static void CreateCannibals(Ctx ctx)
    {
        Vector3[] positions =
        {
            new Vector3(22f, 0f, 66.5f),
            new Vector3(28.5f, 0f, 64f),
            new Vector3(25.5f, 0f, 56f)
        };

        ctx.Cannibals = new CannibalAI[positions.Length];
        for (int i = 0; i < positions.Length; i++)
        {
            var go = new GameObject("Cannibal_" + (i + 1));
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
            so.FindProperty("campOrigin").objectReferenceValue = ctx.CampOrigin;
            so.FindProperty("feedSpot").objectReferenceValue = ctx.FeedSpots[i];
            so.FindProperty("maxHealth").floatValue = 100f;
            so.FindProperty("maxLeashDistance").floatValue = 32f;
            so.FindProperty("alertRadius").floatValue = 18f;
            so.FindProperty("attackRange").floatValue = 2.2f;
            so.FindProperty("attackDamage").floatValue = 16f;
            so.FindProperty("startDormant").boolValue = true;
            so.FindProperty("useLeash").boolValue = true;
            so.FindProperty("sfx").objectReferenceValue = ctx.Sfx;
            so.FindProperty("visualRoot").objectReferenceValue = visual;
            so.ApplyModifiedPropertiesWithoutUndo();

            ctx.Cannibals[i] = ai;
        }
    }

    static void Wire(Ctx ctx)
    {
        SetObject(ctx.Combat, "weaponHudText", ctx.WeaponHudText);

        var interactor = new SerializedObject(ctx.Interactor);
        interactor.FindProperty("promptText").objectReferenceValue = ctx.Prompt;
        interactor.FindProperty("crosshair").objectReferenceValue = ctx.Crosshair;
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

        var cutSo = new SerializedObject(ctx.Cutscene);
        cutSo.FindProperty("fadeGroup").objectReferenceValue = ctx.CutsceneFade;
        cutSo.FindProperty("subtitlePanel").objectReferenceValue = ctx.SubtitlePanel;
        cutSo.FindProperty("subtitleText").objectReferenceValue = ctx.SubtitleText;
        cutSo.FindProperty("fpc").objectReferenceValue = ctx.Fpc;
        cutSo.FindProperty("inputs").objectReferenceValue = ctx.Inputs;
        cutSo.ApplyModifiedPropertiesWithoutUndo();

        var map = new SerializedObject(ctx.MapUi);
        map.FindProperty("panel").objectReferenceValue = ctx.Map;
        map.FindProperty("mapArea").objectReferenceValue = ctx.MapArea;
        map.FindProperty("inventory").objectReferenceValue = ctx.Inventory;
        map.FindProperty("player").objectReferenceValue = ctx.Fpc.transform;
        map.FindProperty("sfx").objectReferenceValue = ctx.Sfx;
        map.FindProperty("worldMin").vector2Value = new Vector2(-70f, -10f);
        map.FindProperty("worldMax").vector2Value = new Vector2(70f, 105f);
        var markers = map.FindProperty("markers");
        string[] labels = { "Main Crash Zone", "Lady Captain", "Camp Site", "Ranger Weapon Cache" };
        Transform[] targets = { ctx.CrashMark, ctx.PilotMark, ctx.CampMark, ctx.CacheMark };
        Color[] colors =
        {
            new Color(1f, 0.45f, 0.2f),
            new Color(0.45f, 0.85f, 1f),
            new Color(1f, 0.78f, 0.25f),
            new Color(0.35f, 0.95f, 0.45f)
        };
        bool[] startHidden = { false, true, false, true };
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
        flow.FindProperty("burialSite").objectReferenceValue = ctx.Burial;
        flow.FindProperty("ladyCaptain").objectReferenceValue = ctx.Captain;
        flow.FindProperty("campOrigin").objectReferenceValue = ctx.CampOrigin;
        flow.FindProperty("campPlayerSpot").objectReferenceValue = ctx.CampPlayerSpot;
        flow.FindProperty("sunLight").objectReferenceValue = ctx.Sun;
        flow.FindProperty("campfireFlame").objectReferenceValue = ctx.CampfireFlame;
        flow.FindProperty("campfireLight").objectReferenceValue = ctx.CampfireLight;
        flow.FindProperty("campfireEmbers").objectReferenceValue = ctx.CampfireEmbers;
        flow.FindProperty("vignette").objectReferenceValue = ctx.Vignette;
        flow.FindProperty("sfx").objectReferenceValue = ctx.Sfx;
        flow.FindProperty("pausePanel").objectReferenceValue = ctx.Pause;
        flow.FindProperty("deathPanel").objectReferenceValue = ctx.Death;
        flow.FindProperty("completePanel").objectReferenceValue = ctx.Complete;
        flow.FindProperty("completeHint").objectReferenceValue = ctx.CompleteHint;
        flow.FindProperty("deathText").objectReferenceValue = ctx.DeathText;
        flow.FindProperty("subtitlePanel").objectReferenceValue = ctx.SubtitlePanel;
        flow.FindProperty("subtitleText").objectReferenceValue = ctx.SubtitleText;

        var cannibalProp = flow.FindProperty("cannibals");
        cannibalProp.arraySize = ctx.Cannibals.Length;
        for (int i = 0; i < ctx.Cannibals.Length; i++)
            cannibalProp.GetArrayElementAtIndex(i).objectReferenceValue = ctx.Cannibals[i];
        flow.ApplyModifiedPropertiesWithoutUndo();
    }

    static void CreateBoar(Ctx ctx)
    {
        if (ctx.Boar != null) return;
        var boar = new GameObject("Boar");
        boar.transform.SetParent(ctx.World, true);
        boar.transform.position = new Vector3(930f, 70.01f, 1185f); // BearClearing
        ctx.Boar = boar.transform;
        var ai = boar.AddComponent<BoarAI>();
        ai.sfx = ctx.Sfx;
        ai.rawMeatPrefab = null; // will be set by scene
        // Setup waypoints around the clearing
        ai.waypoints = new Transform[] { };
        ai.wanderSpeed = 1.5f;
        ai.alertRadius = 20f;
        ai.chargeSpeed = 8f;
        ai.chargeDuration = 2f;
        ai.heavyDamage = 40f;
    }

    static void CreateCave(Ctx ctx)
    {
        if (ctx.CaveEntrance != null) return;
        var cave = new GameObject("CaveEntrance");
        cave.transform.SetParent(ctx.World, true);
        cave.transform.position = new Vector3(1566f, 55.65f, 1560f); // CaveEntrance
        ctx.CaveEntrance = cave.transform;
        // Simple proxy - just a collider and marker
        var col = cave.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 0f, 0f);
        col.size = new Vector3(10f, 5f, 10f);
    }

    static void CreateBonfire(Ctx ctx)
    {
        if (ctx.Bonfire != null) return;
        var bonfire = new GameObject("Bonfire");
        bonfire.transform.SetParent(ctx.World, true);
        bonfire.transform.position = new Vector3(1566f, 55.65f, 1560f); // Same as cave entrance
        ctx.Bonfire = bonfire.transform;
        var bs = bonfire.AddComponent<BonfireSpot>();
        bs.Inventory = ctx.Inventory;
        var bsSo = new SerializedObject(bs);
        bsSo.FindProperty("sfx").objectReferenceValue = ctx.Sfx;
        bsSo.FindProperty("lighterItemName").stringValue = "Lighter";
        bsSo.FindProperty("rawMeatItemName").stringValue = "Raw Meat";
        bsSo.FindProperty("cookedMeatItemName").stringValue = "Cooked Meat";
        bsSo.ApplyModifiedPropertiesWithoutUndo();
    }

    static void CreatePathMarkersToUniversity(Ctx ctx)
    {
        // Path markers from cave to university anchor
        ctx.Zones = new GameObject("_Zones").transform;
        ctx.Zones.transform.SetParent(ctx.World, true);
        // Simple path - just a marker for now
    }

    static void CreateTree(Ctx ctx, Vector3 pos)
    {
        var go = new GameObject("Tree");
        go.transform.SetParent(ctx.World, false);
        go.transform.position = pos;
        var visual = Child(go.transform, "Visual");
        SolidMesh(visual, "Trunk", new Vector3(0f, 2.2f, 0f), new Vector3(0.42f, 2.2f, 0.42f), ctx.Mat["Bark"], PrimitiveType.Cylinder);
        SolidMesh(visual, "Canopy", new Vector3(0f, 4.7f, 0f), new Vector3(2.3f, 1.7f, 2.3f), ctx.Mat["Leaf"], PrimitiveType.Sphere);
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
        var visual = Child(go.transform, "Visual");
        SolidMesh(visual, "Mesh", Vector3.zero, new Vector3(1.2f, 0.75f, 1f), ctx.Mat["Rock"], PrimitiveType.Sphere);
        var sphere = go.AddComponent<SphereCollider>();
        sphere.radius = 0.55f;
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
        shape.angle = 16f;
        shape.radius = 0.14f;
        var renderer = host.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = mat;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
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
