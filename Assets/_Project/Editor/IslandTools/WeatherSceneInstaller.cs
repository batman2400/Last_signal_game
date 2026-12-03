using System;
using LastSignal.Weather;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class WeatherSceneInstaller
{
    static WeatherSceneInstaller()
    {
        EditorSceneManager.sceneSaving += RestorePreviewBeforeSave;
    }

    static void RestorePreviewBeforeSave(Scene scene, string path)
    {
        ClearGeneratorPreview();
    }

    const string WeatherShaderPath = "Assets/_Project/Shaders/IslandWeatherSky.shader";
    const string SkyMaterialPath = "Assets/_Project/Materials/Weather/IslandWeatherSky.mat";
    const string RainMaterialPath = "Assets/_Project/Materials/Weather/IslandRainParticles.mat";
    const string ParticleShaderName = "Universal Render Pipeline/Particles/Unlit";

    public static void AddToGeneratedScene(string scenePath, float timeOfDay, WeatherState weather)
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("Weather setup is unavailable in Play Mode.");
            return;
        }

        scenePath = scenePath.Replace('\\', '/');
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) == null)
        {
            Debug.LogError("Generate the island scene first. No scene asset exists at " + scenePath + ".");
            return;
        }

        Scene scene = SceneManager.GetSceneByPath(scenePath);
        bool openedScene = !scene.IsValid() || !scene.isLoaded;
        if (openedScene)
            scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);

        Transform generatedRoot = null;
        bool hasMarker = false;
        foreach (GameObject sceneRoot in scene.GetRootGameObjects())
        {
            if (sceneRoot.name == "IslandTerrainGenerated")
                generatedRoot = sceneRoot.transform;
            if (sceneRoot.name == "IslandGeneratedSceneMarker")
                hasMarker = true;
        }

        if (generatedRoot == null || !hasMarker)
        {
            Debug.LogError("The selected scene is not an Island Terrain Generator scene. No weather objects were added.");
            CloseIfOpened(scene, openedScene);
            return;
        }

        var existing = generatedRoot.GetComponentInChildren<WeatherController>(true);
        if (existing != null)
        {
            existing.SetTimeAndWeather(timeOfDay, weather);
            EditorUtility.SetDirty(existing);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject = existing.gameObject;
            Debug.Log("Island weather is already installed; state updated to " + weather + " at " + timeOfDay.ToString("0.0") + " h.");
            CloseIfOpened(scene, openedScene);
            return;
        }

        var skyMaterial = EnsureSkyMaterial();
        var rainMaterial = EnsureRainMaterial();
        if (skyMaterial == null || rainMaterial == null)
        {
            CloseIfOpened(scene, openedScene);
            return;
        }

        Light sun = FindIslandSun(generatedRoot);
        if (sun == null)
        {
            Debug.LogError("The generated scene has no IslandSun directional light. Add weather after generating with Add Sun Light enabled.");
            CloseIfOpened(scene, openedScene);
            return;
        }

        var weatherRootObject = new GameObject("IslandWeatherSystem");
        SceneManager.MoveGameObjectToScene(weatherRootObject, scene);
        weatherRootObject.transform.SetParent(generatedRoot, false);
        Undo.RegisterCreatedObjectUndo(weatherRootObject, "Add Island Weather System");

        var dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        dome.name = "WeatherSkyDome";
        dome.transform.SetParent(weatherRootObject.transform, false);
        dome.transform.localPosition = Vector3.zero;
        dome.transform.localScale = Vector3.one * 4000f;
        var domeCollider = dome.GetComponent<Collider>();
        if (domeCollider != null)
            Undo.DestroyObjectImmediate(domeCollider);
        var domeRenderer = dome.GetComponent<MeshRenderer>();
        domeRenderer.sharedMaterial = skyMaterial;
        domeRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        domeRenderer.receiveShadows = false;
        domeRenderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        domeRenderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;

        var moonObject = new GameObject("IslandMoonLight");
        moonObject.transform.SetParent(weatherRootObject.transform, false);
        var moon = moonObject.AddComponent<Light>();
        moon.type = LightType.Directional;
        moon.color = new Color(0.48f, 0.62f, 0.9f);
        moon.intensity = 0f;
        moon.shadows = LightShadows.None;
        moon.enabled = false;

        var rainObject = new GameObject("IslandRain");
        rainObject.transform.SetParent(weatherRootObject.transform, false);
        rainObject.transform.localPosition = Vector3.up * 16f;
        var rain = rainObject.AddComponent<ParticleSystem>();
        ConfigureRain(rain, rainMaterial);

        Volume volume = FindGlobalVolume(generatedRoot);
        if (volume == null)
            Debug.LogWarning("No generated global Volume was found. Weather will still control sun, ambient, fog, sky and rain.");

        Transform tobyWind = FindTobyWindTransform(generatedRoot);
        var controller = weatherRootObject.AddComponent<WeatherController>();
        controller.ConfigureReferences(sun, moon, domeRenderer, rain, volume, tobyWind, timeOfDay, weather);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = weatherRootObject;
        Debug.Log("Island weather installed. Initial state: " + weather + ", " + timeOfDay.ToString("0.0") + " h.");
        CloseIfOpened(scene, openedScene);
    }

    public static void PreviewFromGenerator(float timeOfDay, WeatherState weather)
    {
        Scene scene = SceneManager.GetActiveScene();
        foreach (GameObject sceneRoot in scene.GetRootGameObjects())
        {
            var controller = sceneRoot.GetComponentInChildren<WeatherController>(true);
            if (controller != null)
            {
                controller.PreviewFromEditor(timeOfDay, weather);
                return;
            }
        }
    }

    public static void ClearGeneratorPreview()
    {
        foreach (Scene scene in GetLoadedScenes())
        {
            foreach (GameObject sceneRoot in scene.GetRootGameObjects())
            {
                var controller = sceneRoot.GetComponentInChildren<WeatherController>(true);
                if (controller != null)
                    controller.ClearEditorPreview();
            }
        }
    }

    static Material EnsureSkyMaterial()
    {
        EnsureFolder("Assets/_Project/Materials/Weather");
        var material = AssetDatabase.LoadAssetAtPath<Material>(SkyMaterialPath);
        if (material != null)
            return material;

        Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(WeatherShaderPath);
        if (shader == null)
        {
            Debug.LogError("Could not load the project weather sky shader at " + WeatherShaderPath + ".");
            return null;
        }

        material = new Material(shader) { name = "IslandWeatherSky" };
        AssetDatabase.CreateAsset(material, SkyMaterialPath);
        return material;
    }

    static Material EnsureRainMaterial()
    {
        EnsureFolder("Assets/_Project/Materials/Weather");
        var material = AssetDatabase.LoadAssetAtPath<Material>(RainMaterialPath);
        if (material != null)
            return material;

        Shader shader = Shader.Find(ParticleShaderName);
        if (shader == null)
        {
            Debug.LogError("URP particle shader was not found: " + ParticleShaderName + ". Check that the Universal RP package is installed and active.");
            return null;
        }

        material = new Material(shader) { name = "IslandRainParticles" };
        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", new Color(0.72f, 0.82f, 0.92f, 0.44f));
        if (material.HasProperty("_Color"))
            material.SetColor("_Color", new Color(0.72f, 0.82f, 0.92f, 0.44f));
        if (material.HasProperty("_Surface"))
            material.SetFloat("_Surface", 1f);
        if (material.HasProperty("_Blend"))
            material.SetFloat("_Blend", 0f);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.renderQueue = (int)RenderQueue.Transparent;
        AssetDatabase.CreateAsset(material, RainMaterialPath);
        return material;
    }

    static void ConfigureRain(ParticleSystem system, Material material)
    {
        var main = system.main;
        main.loop = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 3200;
        main.startLifetime = 1.25f;
        main.startSpeed = 0f;
        main.startSize = 0.035f;
        main.startColor = new Color(0.8f, 0.88f, 1f, 0.65f);
        main.gravityModifier = 0f;

        var emission = system.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;

        var shape = system.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(30f, 10f, 30f);

        var velocity = system.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = 0f;
        velocity.y = -18f;
        velocity.z = 0f;

        var renderer = system.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.lengthScale = 4f;
        renderer.velocityScale = 0.15f;
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    static Light FindIslandSun(Transform root)
    {
        foreach (Light light in root.GetComponentsInChildren<Light>(true))
        {
            if (light.type == LightType.Directional && light.gameObject.name == "IslandSun")
                return light;
        }
        return null;
    }

    static Volume FindGlobalVolume(Transform root)
    {
        foreach (Volume volume in root.GetComponentsInChildren<Volume>(true))
        {
            if (volume.isGlobal)
                return volume;
        }
        return null;
    }

    static Transform FindTobyWindTransform(Transform root)
    {
        foreach (MonoBehaviour behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (behaviour != null && behaviour.GetType().Name == "TobyGlobalShadersController")
                return behaviour.transform;
        }
        return null;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        string folder = System.IO.Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent))
            EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, folder);
    }

    static System.Collections.Generic.IEnumerable<Scene> GetLoadedScenes()
    {
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (scene.isLoaded)
                yield return scene;
        }
    }

    static void CloseIfOpened(Scene scene, bool opened)
    {
        if (opened && scene.IsValid() && scene.isLoaded)
            EditorSceneManager.CloseScene(scene, true);
    }
}
