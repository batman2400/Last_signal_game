using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LastSignal.Weather
{
    public enum WeatherState
    {
        Clear,
        Cloudy,
        Storm,
        Rain,
        Night
    }

    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class WeatherController : MonoBehaviour
    {
        [Serializable]
        sealed class WeatherPreset
        {
            [Range(0f, 1f)] public float cloudCoverage;
            [Range(0f, 1f)] public float cloudDensity;
            [Range(0.01f, 1f)] public float cloudSoftness;
            [Range(0f, 0.1f)] public float cloudSpeed;
            public Color cloudColor = Color.white;
            [Range(0f, 0.0008f)] public float fogDensity;
            [Range(0f, 2f)] public float ambientMultiplier = 1f;
            [Range(-3f, 2f)] public float exposureOffset;
            [Range(-100f, 100f)] public float saturationOffset;
            [Range(-100f, 100f)] public float contrastOffset;
            [Range(0f, 1f)] public float rainIntensity;
            [Range(0f, 1f)] public float windStrength;
            [Range(0f, 3f)] public float windSpeed = 1f;
            public Vector2 windDirection = Vector2.right;
            [Range(0f, 1f)] public float storminess;

            public void CopyFrom(WeatherPreset source)
            {
                cloudCoverage = source.cloudCoverage;
                cloudDensity = source.cloudDensity;
                cloudSoftness = source.cloudSoftness;
                cloudSpeed = source.cloudSpeed;
                cloudColor = source.cloudColor;
                fogDensity = source.fogDensity;
                ambientMultiplier = source.ambientMultiplier;
                exposureOffset = source.exposureOffset;
                saturationOffset = source.saturationOffset;
                contrastOffset = source.contrastOffset;
                rainIntensity = source.rainIntensity;
                windStrength = source.windStrength;
                windSpeed = source.windSpeed;
                windDirection = source.windDirection;
                storminess = source.storminess;
            }

            public void LerpTowards(WeatherPreset target, float t)
            {
                cloudCoverage = Mathf.Lerp(cloudCoverage, target.cloudCoverage, t);
                cloudDensity = Mathf.Lerp(cloudDensity, target.cloudDensity, t);
                cloudSoftness = Mathf.Lerp(cloudSoftness, target.cloudSoftness, t);
                cloudSpeed = Mathf.Lerp(cloudSpeed, target.cloudSpeed, t);
                cloudColor = Color.Lerp(cloudColor, target.cloudColor, t);
                fogDensity = Mathf.Lerp(fogDensity, target.fogDensity, t);
                ambientMultiplier = Mathf.Lerp(ambientMultiplier, target.ambientMultiplier, t);
                exposureOffset = Mathf.Lerp(exposureOffset, target.exposureOffset, t);
                saturationOffset = Mathf.Lerp(saturationOffset, target.saturationOffset, t);
                contrastOffset = Mathf.Lerp(contrastOffset, target.contrastOffset, t);
                rainIntensity = Mathf.Lerp(rainIntensity, target.rainIntensity, t);
                windStrength = Mathf.Lerp(windStrength, target.windStrength, t);
                windSpeed = Mathf.Lerp(windSpeed, target.windSpeed, t);
                windDirection = Vector2.Lerp(windDirection, target.windDirection, t).normalized;
                storminess = Mathf.Lerp(storminess, target.storminess, t);
            }
        }

        [Header("Time and weather")]
        [SerializeField, Range(0f, 24f)] float timeOfDayHours = 7f;
        [SerializeField, Min(0f)] float hoursPerSecond = 0.02f;
        [SerializeField] bool pauseTime;
        [SerializeField] WeatherState weatherState = WeatherState.Storm;
        [SerializeField, Min(0.01f)] float transitionSpeed = 0.45f;

        [Header("Scene references")]
        [SerializeField] Light sun;
        [SerializeField] Light moon;
        [SerializeField] Renderer skyDome;
        [SerializeField] ParticleSystem rain;
        [SerializeField] Volume globalVolume;
        [SerializeField] Transform tobyWindController;
        [SerializeField, Min(0f)] float rainFollowHeight = 16f;
        [SerializeField, Min(0f)] float rainRateAtFullIntensity = 2200f;

        [Header("Clear preset")]
        [SerializeField] WeatherPreset clearPreset = new WeatherPreset
        {
            cloudCoverage = 0.28f, cloudDensity = 0.62f, cloudSoftness = 0.38f, cloudSpeed = 0.006f,
            cloudColor = new Color(0.72f, 0.78f, 0.84f), fogDensity = 0.00075f, ambientMultiplier = 1f,
            exposureOffset = 0f, saturationOffset = 0f, contrastOffset = 0f, rainIntensity = 0f,
            windStrength = 0.18f, windSpeed = 0.6f, windDirection = new Vector2(0.8f, 0.6f), storminess = 0f
        };

        [Header("Cloudy preset")]
        [SerializeField] WeatherPreset cloudyPreset = new WeatherPreset
        {
            cloudCoverage = 0.62f, cloudDensity = 0.78f, cloudSoftness = 0.45f, cloudSpeed = 0.014f,
            cloudColor = new Color(0.53f, 0.60f, 0.68f), fogDensity = 0.00055f, ambientMultiplier = 0.76f,
            exposureOffset = -0.18f, saturationOffset = -8f, contrastOffset = 4f, rainIntensity = 0f,
            windStrength = 0.42f, windSpeed = 1.1f, windDirection = new Vector2(0.8f, 0.6f), storminess = 0.22f
        };

        [Header("Storm preset")]
        [SerializeField] WeatherPreset stormPreset = new WeatherPreset
        {
            cloudCoverage = 0.82f, cloudDensity = 0.96f, cloudSoftness = 0.3f, cloudSpeed = 0.035f,
            cloudColor = new Color(0.20f, 0.23f, 0.28f), fogDensity = 0.0008f, ambientMultiplier = 0.45f,
            exposureOffset = -0.65f, saturationOffset = -22f, contrastOffset = 8f, rainIntensity = 1f,
            windStrength = 0.9f, windSpeed = 2f, windDirection = new Vector2(0.8f, 0.6f), storminess = 1f
        };

        [Header("Rain preset")]
        [SerializeField] WeatherPreset rainPreset = new WeatherPreset
        {
            cloudCoverage = 0.72f, cloudDensity = 0.86f, cloudSoftness = 0.42f, cloudSpeed = 0.024f,
            cloudColor = new Color(0.35f, 0.39f, 0.45f), fogDensity = 0.0006f, ambientMultiplier = 0.62f,
            exposureOffset = -0.38f, saturationOffset = -14f, contrastOffset = 5f, rainIntensity = 0.68f,
            windStrength = 0.65f, windSpeed = 1.5f, windDirection = new Vector2(0.8f, 0.6f), storminess = 0.58f
        };

        [Header("Night preset")]
        [SerializeField] WeatherPreset nightPreset = new WeatherPreset
        {
            cloudCoverage = 0.7f, cloudDensity = 0.84f, cloudSoftness = 0.28f, cloudSpeed = 0.008f,
            cloudColor = new Color(0.025f, 0.032f, 0.05f), fogDensity = 0f, ambientMultiplier = 0.2f,
            exposureOffset = -1.1f, saturationOffset = -18f, contrastOffset = 6f, rainIntensity = 0f,
            windStrength = 0.22f, windSpeed = 0.75f, windDirection = new Vector2(0.8f, 0.6f), storminess = 0.1f
        };

        [Header("Lightning")]
        [SerializeField, Min(0.1f)] float lightningIntervalMin = 5f;
        [SerializeField, Min(0.1f)] float lightningIntervalMax = 18f;
        [SerializeField, Min(0f)] float lightningPeakIntensity = 8f;
        public UnityEvent onLightning = new UnityEvent();

        public float TimeOfDayHours { get { return timeOfDayHours; } }
        public WeatherState CurrentWeather { get { return weatherState; } }
        public static bool IsEnvironmentControlled { get; private set; }

        const string CloudCoverageId = "_CloudCoverage";
        const string CloudDensityId = "_CloudDensity";
        const string CloudSoftnessId = "_CloudSoftness";
        const string CloudSpeedId = "_CloudSpeed";
        const string CloudColorId = "_CloudColor";
        const string WindDirectionId = "_WindDirection";
        const string WindStrengthId = "_WindStrength";
        const string SunDirectionId = "_SunDirection";
        const string MoonDirectionId = "_MoonDirection";
        const string SunColorId = "_SunColor";
        const string DaylightId = "_Daylight";
        const string DuskId = "_DuskFactor";
        const string NightId = "_NightFactor";
        const string StormId = "_StormFactor";
        const string FlashId = "_LightningFlash";

        WeatherPreset currentPreset = new WeatherPreset();
        MaterialPropertyBlock skyProperties;
        Camera followCamera;
        float baseSunIntensity;
        Color baseSunColor;
        Quaternion baseSunRotation;
        bool baseSunEnabled;
        float baseMoonIntensity;
        Color baseMoonColor;
        Quaternion baseMoonRotation;
        bool baseMoonEnabled;
        AmbientMode baseAmbientMode;
        Color baseAmbientSky;
        Color baseAmbientEquator;
        Color baseAmbientGround;
        Color baseAmbientLight;
        float baseAmbientIntensity;
        bool baseFogEnabled;
        FogMode baseFogMode;
        float baseFogDensity;
        Color baseFogColor;
        VolumeProfile originalProfile;
        VolumeProfile workingProfile;
        ColorAdjustments colorAdjustments;
        float baseExposure;
        float baseSaturation;
        float baseContrast;
        Quaternion baseTobyRotation;
        bool hasBaseState;
        float lightningTimer;
        float lightningRemaining;
        float lightningStrength;
        float nextCameraLookup;
        bool editorPreviewActive;
        float editorPreviewHour;
        WeatherState editorPreviewWeather;

        void Awake()
        {
            if (Application.isPlaying)
                IsEnvironmentControlled = true;
            ResolveReferences();
        }

        void Start()
        {
            if (!Application.isPlaying)
            {
                if (sun != null && RenderSettings.sun != sun)
                    RenderSettings.sun = sun;
                if (sun != null && RenderSettings.skybox != null && RenderSettings.skybox.HasProperty("_SunDirection"))
                    RenderSettings.skybox.SetVector("_SunDirection", -sun.transform.forward);
                return;
            }

            CaptureBaseState();
            currentPreset.CopyFrom(GetPreset(weatherState));
            lightningTimer = UnityEngine.Random.Range(lightningIntervalMin, Mathf.Max(lightningIntervalMin, lightningIntervalMax));
            ApplyEnvironment(0f);
        }

        void Update()
        {
            if (!Application.isPlaying)
                return;

            if (!pauseTime)
                timeOfDayHours = Mathf.Repeat(timeOfDayHours + hoursPerSecond * Time.deltaTime, 24f);

            currentPreset.LerpTowards(GetPreset(weatherState), 1f - Mathf.Exp(-transitionSpeed * Time.deltaTime));
            UpdateLightning();
            ApplyEnvironment(lightningStrength);
            UpdateRainFollow();
        }

        void OnDisable()
        {
            RestoreBaseState();
            if (Application.isPlaying)
                IsEnvironmentControlled = false;
        }

        void ResolveReferences()
        {
            if (sun == null)
                sun = RenderSettings.sun;
            if (skyDome == null)
                skyDome = GetComponentInChildren<Renderer>(true);
            if (rain == null)
                rain = GetComponentInChildren<ParticleSystem>(true);
            if (globalVolume == null)
                globalVolume = GetComponentInChildren<Volume>(true);
            if (followCamera == null && Time.realtimeSinceStartup >= nextCameraLookup)
            {
                followCamera = Camera.main;
                nextCameraLookup = Time.realtimeSinceStartup + 1f;
            }
        }

        WeatherPreset GetPreset(WeatherState state)
        {
            switch (state)
            {
                case WeatherState.Cloudy: return cloudyPreset;
                case WeatherState.Storm: return stormPreset;
                case WeatherState.Rain: return rainPreset;
                case WeatherState.Night: return nightPreset;
                default: return clearPreset;
            }
        }

        void CaptureBaseState()
        {
            if (hasBaseState)
                return;

            ResolveReferences();
            baseSunIntensity = sun != null ? sun.intensity : 1f;
            baseSunColor = sun != null ? sun.color : Color.white;
            baseSunRotation = sun != null ? sun.transform.rotation : Quaternion.identity;
            baseSunEnabled = sun != null && sun.enabled;
            baseMoonIntensity = moon != null ? moon.intensity : 0f;
            baseMoonColor = moon != null ? moon.color : Color.white;
            baseMoonRotation = moon != null ? moon.transform.rotation : Quaternion.identity;
            baseMoonEnabled = moon != null && moon.enabled;
            baseAmbientMode = RenderSettings.ambientMode;
            baseAmbientSky = RenderSettings.ambientSkyColor;
            baseAmbientEquator = RenderSettings.ambientEquatorColor;
            baseAmbientGround = RenderSettings.ambientGroundColor;
            baseAmbientLight = RenderSettings.ambientLight;
            baseAmbientIntensity = RenderSettings.ambientIntensity;
            baseFogEnabled = RenderSettings.fog;
            baseFogMode = RenderSettings.fogMode;
            baseFogDensity = RenderSettings.fogDensity;
            baseFogColor = RenderSettings.fogColor;
            baseTobyRotation = tobyWindController != null ? tobyWindController.rotation : Quaternion.identity;

            if (globalVolume != null && globalVolume.sharedProfile != null)
            {
                originalProfile = globalVolume.sharedProfile;
                originalProfile.TryGet(out ColorAdjustments originalColor);
                if (originalColor != null)
                {
                    baseExposure = originalColor.postExposure.value;
                    baseSaturation = originalColor.saturation.value;
                    baseContrast = originalColor.contrast.value;
                }
                workingProfile = Instantiate(originalProfile);
                workingProfile.name = originalProfile.name + " (Weather Runtime)";
                globalVolume.sharedProfile = workingProfile;
                workingProfile.TryGet(out colorAdjustments);
            }
            else
                Debug.LogWarning("WeatherController: no shared Volume Profile found; sun, ambient, fog and sky will still transition.", this);

            hasBaseState = true;
        }

        void ApplyEnvironment(float flash)
        {
            if (!hasBaseState)
                CaptureBaseState();

            float appliedHour = !Application.isPlaying && editorPreviewActive ? editorPreviewHour : timeOfDayHours;
            WeatherState appliedWeather = !Application.isPlaying && editorPreviewActive ? editorPreviewWeather : weatherState;
            float elevation = appliedWeather == WeatherState.Night ? -28f :
                Mathf.Sin((appliedHour - 6f) * Mathf.PI / 12f) * 36f;
            float daylight = Mathf.SmoothStep(-8f, 8f, elevation);
            float night = 1f - daylight;
            if (appliedWeather == WeatherState.Night)
            {
                daylight = 0f;
                night = 1f;
            }
            float dusk = (1f - Mathf.SmoothStep(0f, 26f, Mathf.Abs(elevation))) * (1f - night);
            float storm = currentPreset.storminess;

            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(elevation, -35f, 0f);
                Color warmSun = new Color(1f, 0.43f, 0.22f);
                Color sunColor = Color.Lerp(new Color(0.22f, 0.32f, 0.58f), baseSunColor, daylight);
                sunColor = Color.Lerp(sunColor, warmSun, dusk * 0.88f);
                sunColor = Color.Lerp(sunColor, new Color(0.55f, 0.59f, 0.65f), storm * 0.48f);
                sun.color = sunColor;
                sun.intensity = baseSunIntensity * daylight * Mathf.Lerp(1f, 0.52f, storm) + flash * lightningPeakIntensity;
                sun.enabled = daylight > 0.001f || flash > 0.001f;
            }

            if (moon != null)
            {
                moon.transform.rotation = Quaternion.Euler(-elevation, -35f, 0f);
                moon.intensity = 0.16f * night;
                moon.enabled = night > 0.01f;
            }

            RenderSettings.ambientMode = baseAmbientMode;
            RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.012f, 0.02f, 0.045f), baseAmbientSky, daylight);
            RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.018f, 0.025f, 0.04f), baseAmbientEquator, daylight);
            RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.008f, 0.012f, 0.018f), baseAmbientGround, daylight);
            RenderSettings.ambientLight = Color.Lerp(new Color(0.012f, 0.02f, 0.045f), baseAmbientLight, daylight);
            RenderSettings.ambientIntensity = baseAmbientIntensity * Mathf.Lerp(0.45f, 1f, daylight) * currentPreset.ambientMultiplier;
            RenderSettings.fog = currentPreset.fogDensity > 0.000001f;
            RenderSettings.fogMode = baseFogMode;
            RenderSettings.fogDensity = currentPreset.fogDensity;
            Color fogColor = Color.Lerp(new Color(0.035f, 0.05f, 0.08f), baseFogColor, daylight);
            RenderSettings.fogColor = Color.Lerp(fogColor, new Color(0.52f, 0.62f, 0.70f), storm * 0.7f);

            if (colorAdjustments != null)
            {
                colorAdjustments.postExposure.Override(baseExposure + currentPreset.exposureOffset - dusk * 0.12f);
                colorAdjustments.saturation.Override(baseSaturation + currentPreset.saturationOffset);
                colorAdjustments.contrast.Override(baseContrast + currentPreset.contrastOffset);
            }

            ApplySky(daylight, dusk, night, storm, flash);
            ApplyRainEmission();
            ApplyWind();
        }

        void ApplySky(float daylight, float dusk, float night, float storm, float flash)
        {
            if (skyDome == null)
                return;
            if (skyProperties == null)
                skyProperties = new MaterialPropertyBlock();

            skyDome.GetPropertyBlock(skyProperties);
            skyProperties.SetFloat(CloudCoverageId, currentPreset.cloudCoverage);
            skyProperties.SetFloat(CloudDensityId, currentPreset.cloudDensity);
            skyProperties.SetFloat(CloudSoftnessId, currentPreset.cloudSoftness);
            skyProperties.SetFloat(CloudSpeedId, currentPreset.cloudSpeed * currentPreset.windSpeed);
            skyProperties.SetColor(CloudColorId, currentPreset.cloudColor);
            skyProperties.SetVector(WindDirectionId, new Vector4(currentPreset.windDirection.x, currentPreset.windDirection.y, 0f, 0f));
            skyProperties.SetFloat(WindStrengthId, currentPreset.windStrength);
            if (sun != null)
            {
                skyProperties.SetVector(SunDirectionId, -sun.transform.forward);
                skyProperties.SetColor(SunColorId, sun.color * Mathf.Max(0.1f, sun.intensity));
            }
            if (moon != null)
                skyProperties.SetVector(MoonDirectionId, -moon.transform.forward);
            skyProperties.SetFloat(DaylightId, daylight);
            skyProperties.SetFloat(DuskId, dusk);
            skyProperties.SetFloat(NightId, night);
            skyProperties.SetFloat(StormId, storm);
            skyProperties.SetFloat(FlashId, flash);
            skyDome.SetPropertyBlock(skyProperties);
        }

        void ApplyRainEmission()
        {
            if (rain == null)
                return;
            var emission = rain.emission;
            emission.rateOverTime = rainRateAtFullIntensity * currentPreset.rainIntensity;
            if (currentPreset.rainIntensity > 0.001f && !rain.isPlaying)
                rain.Play();
            else if (currentPreset.rainIntensity <= 0.001f && rain.isPlaying)
                rain.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        void ApplyWind()
        {
            if (currentPreset.windDirection.sqrMagnitude < 0.001f)
                return;
            Vector2 direction = currentPreset.windDirection.normalized;
            float yaw = Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg;
            if (tobyWindController != null)
                tobyWindController.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (rain != null)
            {
                var velocity = rain.velocityOverLifetime;
                Vector2 rainWind = direction * currentPreset.windStrength * currentPreset.windSpeed * 8f;
                velocity.x = rainWind.x;
                velocity.z = rainWind.y;
            }
        }

        void LateUpdate()
        {
            if (Application.isPlaying)
                UpdateRainFollow();
        }

        void UpdateRainFollow()
        {
            if (followCamera == null && Time.realtimeSinceStartup >= nextCameraLookup)
            {
                followCamera = Camera.main;
                nextCameraLookup = Time.realtimeSinceStartup + 1f;
            }
            if (followCamera != null)
            {
                if (rain != null)
                    rain.transform.position = followCamera.transform.position + Vector3.up * rainFollowHeight;
                if (skyDome != null)
                    skyDome.transform.position = followCamera.transform.position;
            }
        }

        void UpdateLightning()
        {
            lightningStrength = 0f;
            if (weatherState != WeatherState.Storm)
            {
                lightningRemaining = 0f;
                lightningTimer = UnityEngine.Random.Range(lightningIntervalMin, Mathf.Max(lightningIntervalMin, lightningIntervalMax));
                return;
            }

            if (lightningRemaining > 0f)
            {
                lightningRemaining -= Time.deltaTime;
                lightningStrength = Mathf.Sin((1f - Mathf.Clamp01(lightningRemaining / 0.14f)) * Mathf.PI);
                return;
            }

            lightningTimer -= Time.deltaTime;
            if (lightningTimer <= 0f)
            {
                lightningRemaining = 0.14f;
                lightningTimer = UnityEngine.Random.Range(lightningIntervalMin, Mathf.Max(lightningIntervalMin, lightningIntervalMax));
                lightningStrength = 0.15f;
                onLightning.Invoke();
            }
        }

        void RestoreBaseState()
        {
            if (!hasBaseState)
                return;

            if (sun != null)
            {
                sun.intensity = baseSunIntensity;
                sun.color = baseSunColor;
                sun.transform.rotation = baseSunRotation;
                sun.enabled = baseSunEnabled;
            }
            if (moon != null)
            {
                moon.intensity = baseMoonIntensity;
                moon.color = baseMoonColor;
                moon.transform.rotation = baseMoonRotation;
                moon.enabled = baseMoonEnabled;
            }
            RenderSettings.ambientMode = baseAmbientMode;
            RenderSettings.ambientSkyColor = baseAmbientSky;
            RenderSettings.ambientEquatorColor = baseAmbientEquator;
            RenderSettings.ambientGroundColor = baseAmbientGround;
            RenderSettings.ambientLight = baseAmbientLight;
            RenderSettings.ambientIntensity = baseAmbientIntensity;
            RenderSettings.fog = baseFogEnabled;
            RenderSettings.fogMode = baseFogMode;
            RenderSettings.fogDensity = baseFogDensity;
            RenderSettings.fogColor = baseFogColor;
            if (globalVolume != null && originalProfile != null)
                globalVolume.sharedProfile = originalProfile;
            if (workingProfile != null)
            {
                if (Application.isPlaying)
                    Destroy(workingProfile);
                else
                    DestroyImmediate(workingProfile);
            }
            workingProfile = null;
            originalProfile = null;
            colorAdjustments = null;
            if (skyDome != null)
                skyDome.SetPropertyBlock(null);
            if (rain != null)
                rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (tobyWindController != null)
                tobyWindController.rotation = baseTobyRotation;
            hasBaseState = false;
        }

#if UNITY_EDITOR
        public void PreviewFromEditor(float previewHour, WeatherState previewWeather)
        {
            if (Application.isPlaying)
                return;
            editorPreviewActive = true;
            editorPreviewHour = Mathf.Repeat(previewHour, 24f);
            editorPreviewWeather = previewWeather;
            CaptureBaseState();
            currentPreset.CopyFrom(GetPreset(editorPreviewWeather));
            ApplyEnvironment(0f);
        }

        public void ClearEditorPreview()
        {
            if (!Application.isPlaying)
            {
                editorPreviewActive = false;
                RestoreBaseState();
            }
        }
#endif

        public void ConfigureReferences(Light assignedSun, Light assignedMoon, Renderer assignedSky,
            ParticleSystem assignedRain, Volume assignedVolume, Transform assignedTobyWind,
            float initialHour, WeatherState initialWeather)
        {
            sun = assignedSun;
            moon = assignedMoon;
            skyDome = assignedSky;
            rain = assignedRain;
            globalVolume = assignedVolume;
            tobyWindController = assignedTobyWind;
            SetTimeAndWeather(initialHour, initialWeather);
        }

        public void SetTimeAndWeather(float hour, WeatherState state)
        {
            timeOfDayHours = Mathf.Repeat(hour, 24f);
            weatherState = state;
            if (Application.isPlaying)
                currentPreset.LerpTowards(GetPreset(weatherState), 1f);
        }
    }
}
