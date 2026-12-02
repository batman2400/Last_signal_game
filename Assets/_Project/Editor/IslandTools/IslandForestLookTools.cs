using System;
using System.Globalization;
using System.IO;
using LastSignal.Weather;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public partial class IslandTerrainGenerator
{
    const string ForestDayProfilePath = "Assets/_Project/Settings/IslandForestDayProfile.asset";
    const string TreeOverrideFolder = "Assets/_Project/Terrain/Prefabs/Trees";
    const string TreeOverrideMaterialFolder = "Assets/_Project/Terrain/Materials/Trees";
    const string TobyLeafMaterialPath = "Assets/Toby Fredson/The Toby Foliage Engine/(TTFE)_Demo/Materials/Materials_Vegetation/MV_Tress/Shrub_Leaves.mat";
    const string TobyBillboardMaterialPath = "Assets/Toby Fredson/The Toby Foliage Engine/(TTFE)_Demo/Materials/Materials_Billboards/ShrubPlantsBillboard.mat";
    const float ForestDayHour = 8.5f;

    [MenuItem("Tools/Island/Apply Look (Forest Day)", false, 3)]
    static void ApplyForestDayFromMenu()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("[Island] Exit Play Mode before applying the Forest Day look.");
            return;
        }

        GetWindow<IslandTerrainGenerator>(false, "Island Terrain", false).ApplyForestDayToOpenScene();
    }

    [MenuItem("Tools/Island/Rebuild River Water", false, 4)]
    static void RebuildRiverWaterFromMenu()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("[Island] Exit Play Mode before rebuilding RiverWater.");
            return;
        }

        GetWindow<IslandTerrainGenerator>(false, "Island Terrain", false).RebuildRiverWaterOnOpenScene();
    }

    void ApplyForestDayToOpenScene()
    {
        Scene scene;
        GameObject generatedRoot;
        Terrain sceneTerrain;
        if (!TryGetGeneratedIsland(out scene, out generatedRoot, out sceneTerrain))
            return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        WeatherSceneInstaller.AddToGeneratedScene(DefaultScenePath, ForestDayHour, WeatherState.Clear);

        Transform weatherRoot = generatedRoot.transform.Find("IslandWeatherSystem");
        WeatherController controller = weatherRoot != null ? weatherRoot.GetComponent<WeatherController>() : null;
        Renderer skyRenderer = weatherRoot != null ? FindNamedRenderer(weatherRoot, "WeatherSkyDome") : null;
        if (controller == null || skyRenderer == null)
        {
            Debug.LogError("[Island] The weather installer did not provide its controller and sky dome; no Forest Day lighting changes were applied.");
            return;
        }

        Light sun = FindIslandSun(generatedRoot.transform);
        if (sun == null)
        {
            Debug.LogError("[Island] Forest Day requires the IslandSun directional light. No lighting changes were applied.");
            return;
        }

        Undo.RecordObject(sun, "Apply Forest Day Sun");
        sun.type = LightType.Directional;
        sun.transform.rotation = Quaternion.Euler(90f - Mathf.Clamp(sunElevation, 30f, 45f), -35f, 0f);
        sun.color = new Color(1f, 0.94f, 0.82f);
        sun.intensity = 1.15f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.78f;
        RenderSettings.sun = sun;

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.52f, 0.67f, 0.80f);
        RenderSettings.ambientEquatorColor = new Color(0.41f, 0.52f, 0.41f);
        RenderSettings.ambientGroundColor = new Color(0.21f, 0.19f, 0.14f);
        RenderSettings.ambientIntensity = 1.05f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = Mathf.Clamp(fogDensity, 0.0001f, 0.001f);
        RenderSettings.fogColor = new Color(0.72f, 0.80f, 0.88f);
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        RenderSettings.defaultReflectionResolution = 128;
        RenderSettings.reflectionIntensity = 0.85f;

        VolumeProfile profile = EnsureForestDayProfile();
        if (profile == null)
            return;
        Volume volume = FindGlobalVolume(generatedRoot.transform);
        if (volume == null)
        {
            var volumeObject = new GameObject("IslandGlobalVolume");
            volumeObject.transform.SetParent(generatedRoot.transform, false);
            volume = Undo.AddComponent<Volume>(volumeObject);
        }
        Undo.RecordObject(volume, "Apply Forest Day Volume");
        volume.isGlobal = true;
        volume.priority = 10f;
        volume.sharedProfile = profile;

        Light moon = FindNamedLight(weatherRoot, "IslandMoonLight");
        ParticleSystem rain = FindNamedParticleSystem(weatherRoot, "IslandRain");
        Transform tobyWind = FindTobyWindTransform(generatedRoot.transform);
        controller.ConfigureReferences(sun, moon, skyRenderer, rain, volume, tobyWind, ForestDayHour, WeatherState.Clear);
        SetForestDaySkyPreview(skyRenderer, sun);
        UpdateExistingTreePrototypes(sceneTerrain.terrainData);
        ApplyNaturalWaterMaterials();

        EditorUtility.SetDirty(sun);
        EditorUtility.SetDirty(volume);
        EditorUtility.SetDirty(sceneTerrain.terrainData);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene))
            Debug.LogError("[Island] Forest Day settings were applied but the generated scene could not be saved.");

        Debug.Log(string.Format(CultureInfo.InvariantCulture,
            "[Island] Forest Day applied: sun elevation={0:0.0} deg, colour=(1.00,0.94,0.82), intensity=1.15, soft shadows strength=0.78; ambient=Trilight (sky 0.52,0.67,0.80 / equator 0.41,0.52,0.41 / ground 0.21,0.19,0.14), intensity=1.05; fog=ExponentialSquared, density={1:0.000000}, colour=(0.72,0.80,0.88); skybox=IslandWeatherSky; volume={2} (ACES, exposure={3:0.00}, contrast=+3, saturation=-5, bloom intensity=0.22 threshold=1.1 scatter=0.55, vignette intensity=0.10 smoothness=0.50); reflection source=skybox, intensity=0.85, resolution=128; Autumn amount={4:0.00}; Clear weather hour=8.5, clouds coverage=0.32 density=0.64 softness=0.42 speed=0.004.",
            Mathf.Clamp(sunElevation, 30f, 45f), RenderSettings.fogDensity, ForestDayProfilePath, exposure, autumnAmount));
    }

    bool TryGetGeneratedIsland(out Scene scene, out GameObject generatedRoot, out Terrain sceneTerrain)
    {
        scene = SceneManager.GetActiveScene();
        generatedRoot = null;
        sceneTerrain = null;
        string activePath = scene.path.Replace('\\', '/');
        if (!scene.IsValid() || !scene.isLoaded ||
            !string.Equals(activePath, DefaultScenePath, StringComparison.OrdinalIgnoreCase) ||
            !SceneHasGeneratorMarker(scene))
        {
            Debug.LogError("[Island] This command only works in the open " + DefaultScenePath + " scene with its generator marker.");
            return false;
        }

        foreach (GameObject go in scene.GetRootGameObjects())
        {
            if (go != null && go.name == RootName)
            {
                generatedRoot = go;
                break;
            }
        }

        sceneTerrain = generatedRoot != null ? generatedRoot.GetComponentInChildren<Terrain>(true) : null;
        if (sceneTerrain == null || sceneTerrain.terrainData == null)
        {
            Debug.LogError("[Island] The generated scene marker exists, but its Terrain or TerrainData is missing.");
            return false;
        }

        string dataPath = AssetDatabase.GetAssetPath(sceneTerrain.terrainData).Replace('\\', '/');
        if (!string.Equals(dataPath, TerrainDataPath, StringComparison.OrdinalIgnoreCase))
        {
            Debug.LogError("[Island] Refusing to edit TerrainData at '" + dataPath + "'. Expected '" + TerrainDataPath + "'.");
            return false;
        }
        return true;
    }

    VolumeProfile EnsureForestDayProfile()
    {
        EnsureFolder("Assets/_Project/Settings");
        VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ForestDayProfilePath);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "IslandForestDayProfile";
            AssetDatabase.CreateAsset(profile, ForestDayProfilePath);
        }

        Tonemapping tonemapping = GetOrAddVolumeComponent<Tonemapping>(profile);
        tonemapping.mode.Override(TonemappingMode.ACES);
        ColorAdjustments color = GetOrAddVolumeComponent<ColorAdjustments>(profile);
        color.postExposure.Override(exposure);
        color.contrast.Override(3f);
        color.saturation.Override(-5f);
        Bloom bloom = GetOrAddVolumeComponent<Bloom>(profile);
        bloom.threshold.Override(1.1f);
        bloom.intensity.Override(0.22f);
        bloom.scatter.Override(0.55f);
        Vignette vignette = GetOrAddVolumeComponent<Vignette>(profile);
        vignette.intensity.Override(0.10f);
        vignette.smoothness.Override(0.50f);
        vignette.color.Override(Color.black);
        EditorUtility.SetDirty(profile);
        return profile;
    }

    static T GetOrAddVolumeComponent<T>(VolumeProfile profile) where T : VolumeComponent
    {
        T component;
        if (profile.TryGet<T>(out component))
            return component;
        return AddVolumeComponent<T>(profile);
    }

    static Volume FindGlobalVolume(Transform parent)
    {
        foreach (Volume volume in parent.GetComponentsInChildren<Volume>(true))
        {
            if (volume.isGlobal)
                return volume;
        }
        return null;
    }

    static Light FindIslandSun(Transform parent)
    {
        foreach (Light light in parent.GetComponentsInChildren<Light>(true))
        {
            if (light.type == LightType.Directional && light.gameObject.name == "IslandSun")
                return light;
        }
        return null;
    }

    static Renderer FindNamedRenderer(Transform parent, string objectName)
    {
        foreach (Renderer renderer in parent.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer.gameObject.name == objectName)
                return renderer;
        }
        return null;
    }

    static Light FindNamedLight(Transform parent, string objectName)
    {
        foreach (Light light in parent.GetComponentsInChildren<Light>(true))
        {
            if (light.gameObject.name == objectName)
                return light;
        }
        return null;
    }

    static ParticleSystem FindNamedParticleSystem(Transform parent, string objectName)
    {
        foreach (ParticleSystem system in parent.GetComponentsInChildren<ParticleSystem>(true))
        {
            if (system.gameObject.name == objectName)
                return system;
        }
        return null;
    }

    static Transform FindTobyWindTransform(Transform parent)
    {
        foreach (MonoBehaviour behaviour in parent.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (behaviour != null && behaviour.GetType().Name == "TobyGlobalShadersController")
                return behaviour.transform;
        }
        return null;
    }

    static void SetForestDaySkyPreview(Renderer skyRenderer, Light sun)
    {
        Material skyMaterial = skyRenderer.sharedMaterial;
        if (skyMaterial == null)
        {
            Debug.LogError("[Island] WeatherSkyDome has no material; the procedural sky cannot be previewed.");
            return;
        }

        MaterialPropertyBlock block = new MaterialPropertyBlock();
        skyRenderer.GetPropertyBlock(block);
        block.SetFloat("_CloudCoverage", 0.32f);
        block.SetFloat("_CloudDensity", 0.64f);
        block.SetFloat("_CloudSoftness", 0.42f);
        block.SetFloat("_CloudSpeed", 0.004f);
        block.SetColor("_CloudColor", new Color(0.76f, 0.82f, 0.88f));
        block.SetVector("_WindDirection", new Vector4(0.8f, 0.6f, 0f, 0f));
        block.SetFloat("_WindStrength", 0.18f);
        block.SetVector("_SunDirection", -sun.transform.forward);
        block.SetColor("_SunColor", sun.color * sun.intensity);
        block.SetFloat("_Daylight", 1f);
        block.SetFloat("_DuskFactor", 0f);
        block.SetFloat("_NightFactor", 0f);
        block.SetFloat("_StormFactor", 0f);
        block.SetFloat("_LightningFlash", 0f);
        skyRenderer.SetPropertyBlock(block);
        RenderSettings.skybox = skyMaterial;
        DynamicGI.UpdateEnvironment();
        Debug.Log("[Island] Weather sky set: cloud coverage=0.32, density=0.64, softness=0.42, speed=0.004, colour=(0.76,0.82,0.88), wind=(0.8,0.6) at strength=0.18; sun direction=" + (-sun.transform.forward).ToString("F3") + ", colour=" + (sun.color * sun.intensity).ToString("F3") + "; daylight=1, dusk/night/storm/lightning=0; skybox assigned for environment reflections.");
    }

    GameObject EnsureForestDayTreePrefab(int treeIndex)
    {
        if (treeIndex < 6 || treeIndex >= TreePaths.Length)
            return LoadPrefab(TreePaths[treeIndex]);

        Material leafMaterial = EnsureTreeMaterialCopy(TobyLeafMaterialPath, TreeOverrideMaterialFolder + "/Shrub_Leaves_Island.mat");
        Material billboardMaterial = EnsureTreeMaterialCopy(TobyBillboardMaterialPath, TreeOverrideMaterialFolder + "/ShrubPlantsBillboard_Island.mat");
        if (leafMaterial == null || billboardMaterial == null)
            return null;

        string sourcePath = TreePaths[treeIndex];
        string fileName = treeIndex == 6 ? "ShrubTree_C_ForestDay.prefab" : "ShrubTree_NR_D_ForestDay.prefab";
        string overridePath = TreeOverrideFolder + "/" + fileName;
        EnsureFolder(TreeOverrideFolder);
        GameObject sourcePrefab = LoadPrefab(sourcePath);
        if (sourcePrefab == null)
            return null;
        if (AssetDatabase.LoadAssetAtPath<GameObject>(overridePath) == null && !AssetDatabase.CopyAsset(sourcePath, overridePath))
        {
            Debug.LogError("[Island] Could not create project-owned tree prefab at " + overridePath + ".");
            return null;
        }

        GameObject contents = PrefabUtility.LoadPrefabContents(overridePath);
        try
        {
            int replaced = 0;
            foreach (Renderer renderer in contents.GetComponentsInChildren<Renderer>(true))
            {
                Material[] materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    string materialPath = materials[i] != null ? AssetDatabase.GetAssetPath(materials[i]).Replace('\\', '/') : string.Empty;
                    if (string.Equals(materialPath, TobyLeafMaterialPath, StringComparison.OrdinalIgnoreCase))
                    {
                        materials[i] = leafMaterial;
                        replaced++;
                    }
                    else if (string.Equals(materialPath, TobyBillboardMaterialPath, StringComparison.OrdinalIgnoreCase))
                    {
                        materials[i] = billboardMaterial;
                        replaced++;
                    }
                }
                renderer.sharedMaterials = materials;
            }

            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(contents, overridePath);
            if (savedPrefab == null)
            {
                Debug.LogError("[Island] Could not save the project-owned tree prefab at " + overridePath + ".");
                return null;
            }
            if (replaced == 0)
                Debug.LogWarning("[Island] No Toby leaf or billboard material references were replaced in " + overridePath + ".");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }

        return AssetDatabase.LoadAssetAtPath<GameObject>(overridePath);
    }

    Material EnsureTreeMaterialCopy(string sourcePath, string destinationPath)
    {
        Material source = AssetDatabase.LoadAssetAtPath<Material>(sourcePath);
        if (source == null)
        {
            Debug.LogError("[Island] Toby foliage source material was not found: " + sourcePath);
            return null;
        }

        EnsureFolder(TreeOverrideMaterialFolder);
        Material material = AssetDatabase.LoadAssetAtPath<Material>(destinationPath);
        if (material == null)
        {
            material = new Material(source);
            material.name = Path.GetFileNameWithoutExtension(destinationPath);
            AssetDatabase.CreateAsset(material, destinationPath);
        }

        SetTreeAutumnAmount(material, autumnAmount);
        material.enableInstancing = true;
        EditorUtility.SetDirty(material);
        Debug.Log(string.Format(CultureInfo.InvariantCulture,
            "[Island] Project-owned foliage material {0}: Autumn amount={1:0.00}, dry-leaf scale={1:0.00}, instancing={2}.",
            destinationPath, autumnAmount, material.enableInstancing));
        return material;
    }

    static void SetTreeAutumnAmount(Material material, float amount)
    {
        float autumn = Mathf.Clamp01(amount);
        SetMaterialFloatIfPresent(material, "_DryLeavesScale", autumn);
        SetMaterialFloatIfPresent(material, "_DryLeavesOffset", Mathf.Lerp(-1f, -0.74f, autumn));
        SetMaterialFloatIfPresent(material, "_DryLeavesScale1", autumn);
        SetMaterialFloatIfPresent(material, "_DryLeavesOffset1", Mathf.Lerp(-1f, -0.5f, autumn));
        SetMaterialFloatIfPresent(material, "_SeasonChangeGlobal", 0f);
    }

    void UpdateExistingTreePrototypes(TerrainData data)
    {
        TreePrototype[] prototypes = data.treePrototypes;
        bool changed = false;
        for (int i = 0; i < prototypes.Length; i++)
        {
            GameObject prefab = prototypes[i].prefab;
            if (prefab == null)
                continue;

            int treeIndex = -1;
            if (prefab.name.StartsWith("ShrubTree_C", StringComparison.Ordinal))
                treeIndex = 6;
            else if (prefab.name.StartsWith("ShrubTree(NR)_D", StringComparison.Ordinal) ||
                     prefab.name.StartsWith("ShrubTree_NR_D", StringComparison.Ordinal))
                treeIndex = 7;
            if (treeIndex < 0)
                continue;

            GameObject overridePrefab = EnsureForestDayTreePrefab(treeIndex);
            if (overridePrefab == null)
                continue;
            prototypes[i].prefab = overridePrefab;
            changed = true;
        }

        if (changed)
        {
            data.treePrototypes = prototypes;
            data.RefreshPrototypes();
            EditorUtility.SetDirty(data);
            Debug.Log("[Island] Existing TerrainData tree prototypes now use project-owned green-season Toby materials; tree positions and instances were not regenerated.");
        }
        else
            Debug.LogWarning("[Island] No Toby ShrubTree_C or ShrubTree(NR)_D tree prototypes were found in this TerrainData.");
    }

    void ApplyNaturalWaterMaterials()
    {
        UpdateWaterMaterial(RiverWaterMatPath, new Color(0.105f, 0.28f, 0.20f, 1f), new Color(0.018f, 0.055f, 0.04f, 1f), 1.8f, 0.32f, 0.52f, 0.018f, 0.16f, 0.45f, 0.08f, 0.92f, 0.06f, 0.80f, 0.72f, 0.16f);
        UpdateWaterMaterial(OceanWaterMatPath, new Color(0.12f, 0.34f, 0.31f, 1f), new Color(0.015f, 0.055f, 0.09f, 1f), 14f, 0.035f, 0.50f, 0.18f, 0.35f, 1.8f, 0f, 0.92f, 0.08f, 0.85f, 0.60f, 0.22f);
        UpdateWaterMaterial(LagoonWaterMatPath, new Color(0.13f, 0.30f, 0.23f, 1f), new Color(0.018f, 0.065f, 0.05f, 1f), 5f, 0.025f, 0.32f, 0.02f, 0.18f, 1f, 0f, 0.92f, 0.07f, 0.65f, 0.65f, 0.22f);
        UpdateWaterMaterial(SwampWaterMatPath, new Color(0.08f, 0.13f, 0.07f, 1f), new Color(0.02f, 0.035f, 0.025f, 1f), 1.4f, 0.008f, 0.12f, 0.006f, 0.08f, 0.55f, 0f, 0.90f, 0.05f, 0.20f, 0.55f, 0.30f);
        AssetDatabase.SaveAssets();
    }

    static void UpdateWaterMaterial(string path, Color shallow, Color deep, float depthDistance,
        float flowSpeed, float normalStrength, float waveHeight, float foam, float shoreDistance,
        float bankFoam, float transparency, float refraction, float specular, float reflection, float roughness)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            Debug.LogWarning("[Island] Water material is not present yet; it will receive the Forest Day values on the next generation: " + path);
            return;
        }
        if (material.shader == null || material.shader.name != WaterShaderName)
        {
            Debug.LogError("[Island] Refusing to set Forest Day water values on an unexpected shader at " + path + ".");
            return;
        }

        material.SetColor("_ShallowColor", shallow);
        material.SetColor("_DeepColor", deep);
        SetMaterialFloatIfPresent(material, "_DepthDistance", depthDistance);
        SetMaterialFloatIfPresent(material, "_FlowSpeed", flowSpeed);
        SetMaterialFloatIfPresent(material, "_NormalStrength", normalStrength);
        SetMaterialFloatIfPresent(material, "_WaveHeight", waveHeight);
        SetMaterialFloatIfPresent(material, "_FoamAmount", foam);
        SetMaterialFloatIfPresent(material, "_ShoreDistance", shoreDistance);
        SetMaterialFloatIfPresent(material, "_BankFoam", bankFoam);
        SetMaterialFloatIfPresent(material, "_Transparency", transparency);
        SetMaterialFloatIfPresent(material, "_RefractionStrength", refraction);
        SetMaterialFloatIfPresent(material, "_SpecularStrength", specular);
        SetMaterialFloatIfPresent(material, "_ReflectionStrength", reflection);
        SetMaterialFloatIfPresent(material, "_ReflectionRoughness", roughness);
        EditorUtility.SetDirty(material);
        Debug.Log(string.Format(CultureInfo.InvariantCulture,
            "[Island] Water material {0}: shallow=({1:0.00},{2:0.00},{3:0.00}), deep=({4:0.00},{5:0.00},{6:0.00}), depth={7:0.00}, flow={8:0.00}, normal={9:0.00}, wave={10:0.000}, foam={11:0.00}, shore={12:0.00}, bank foam={13:0.00}, transparency={14:0.00}, refraction={15:0.00}, specular={16:0.00}, reflection={17:0.00}, roughness={18:0.00}.",
            path, shallow.r, shallow.g, shallow.b, deep.r, deep.g, deep.b, depthDistance, flowSpeed, normalStrength, waveHeight, foam, shoreDistance, bankFoam, transparency, refraction, specular, reflection, roughness));
    }

    static void SetMaterialFloatIfPresent(Material material, string property, float value)
    {
        if (material != null && material.HasProperty(property))
            material.SetFloat(property, value);
    }

    WaterProfile CreateRiverWaterProfile()
    {
        return new WaterProfile
        {
            materialName = "IslandWater_River",
            materialPath = RiverWaterMatPath,
            shallow = new Color(0.105f, 0.28f, 0.20f, 1f),
            deep = new Color(0.018f, 0.055f, 0.04f, 1f),
            depthDistance = 1.8f,
            flowSpeed = 0.32f,
            flowDirection = Vector2.up,
            rippleScale = 3.2f,
            normalStrength = 0.52f,
            waveHeight = 0.018f,
            foamAmount = 0.16f,
            shoreDistance = 0.45f,
            transparency = 0.92f,
            normalTiling = 1.6f,
            refraction = 0.06f,
            fallbackDepth = 0.8f,
            bankFoam = 0.08f,
            specularStrength = 0.80f,
            reflectionStrength = 0.72f,
            reflectionRoughness = 0.16f,
            renderQueue = (int)RenderQueue.Transparent + 10,
        };
    }

    void RebuildRiverWaterOnOpenScene()
    {
        Scene scene;
        GameObject generatedRoot;
        Terrain sceneTerrain;
        if (!TryGetGeneratedIsland(out scene, out generatedRoot, out sceneTerrain))
            return;

        int reportSeed;
        string reportError;
        if (!TryReadGenerationReportSeed(out reportSeed, out reportError))
        {
            Debug.LogError("[Island] Cannot rebuild RiverWater safely: " + reportError);
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        try
        {
            seed = reportSeed;
            terrainData = sceneTerrain.terrainData;
            terrain = sceneTerrain;
            terrainSize = terrainData.size.x;
            terrainHeight = terrainData.size.y;
            heightmapRes = terrainData.heightmapResolution;
            res = heightmapRes;
            cellSize = terrainSize / (res - 1);
            rng = new System.Random(seed);
            warnings.Clear();
            log.Clear();

            EditorUtility.DisplayProgressBar("Island", "Reconstructing river profile from the stored seed", 0.1f);
            LoadMaskTexture();
            BuildLayout();
            BuildHeightfield();
            ApplyPads();
            CarveRiver();
            CarveLagoon();
            ApplyPads();
            BuildPaths();

            if (riverSurfacePoints == null || riverSurfaceWater == null || riverSurfaceWidth == null ||
                riverSurfacePoints.Count < 2 || riverSurfacePoints.Count != riverSurfaceWater.Count ||
                riverSurfacePoints.Count != riverSurfaceWidth.Count)
            {
                Debug.LogError("[Island] Cannot rebuild RiverWater: the reconstructed river surface profile is missing or inconsistent. The existing river was left unchanged.");
                return;
            }

            Transform generatedTransform = generatedRoot.transform;
            Texture2D normal = EnsureWaterNormal();
            Material material = EnsureWaterMaterial(CreateRiverWaterProfile(), normal,
                SupportsWaterSceneTexture(true), SupportsWaterSceneTexture(false));
            if (material == null)
            {
                Debug.LogError("[Island] Could not build RiverWater because its material could not be created. The existing river was left unchanged.");
                return;
            }

            Transform existing = generatedTransform.Find("RiverWater");
            if (existing != null)
                Undo.DestroyObjectImmediate(existing.gameObject);

            root = generatedTransform;
            BuildRiverSurface(material);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                Debug.LogError("[Island] RiverWater was rebuilt but the generated scene could not be saved.");
            Debug.Log("[Island] Rebuilt only the RiverWater mesh and material from seed " + reportSeed + "; terrain heights, layers, trees, details and other water objects were not changed.");
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }
}
