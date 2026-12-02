using UnityEngine;
using UnityEngine.Events;
using LastSignal.Weather;

public class DayNightController : MonoBehaviour
{
    [SerializeField] private Light sun;
    [SerializeField] private float cycleSeconds = 210f;
    [SerializeField] private float acceleratedSeconds = 22f;
    [SerializeField] private float nightThreshold = 0.74f;

    public UnityEvent onNightFallen;
    public bool IsNight { get; private set; }

    private float _t;
    private bool _accelerated;
    private bool _nightFired;

    public void NotifyAnimalHunted()
    {
        _accelerated = true;
    }

    private void Start()
    {
        if (WeatherController.IsEnvironmentControlled)
            return;
        Apply(0f);
    }

    private void Update()
    {
        if (WeatherController.IsEnvironmentControlled)
            return;
        float duration = Mathf.Max(1f, _accelerated ? acceleratedSeconds : cycleSeconds);
        _t = Mathf.Clamp01(_t + Time.deltaTime / duration);
        Apply(_t);

        if (!_nightFired && _t >= nightThreshold)
        {
            _nightFired = true;
            IsNight = true;
            onNightFallen?.Invoke();
        }
    }

    private void Apply(float t)
    {
        float pitch = Mathf.Lerp(28f, 185f, t);
        if (sun != null)
        {
            sun.transform.rotation = Quaternion.Euler(pitch, 28f, 0f);
            sun.color = Color.Lerp(new Color(1f, 0.78f, 0.52f), new Color(0.45f, 0.55f, 0.85f), t);
            sun.intensity = Mathf.Lerp(1.15f, 0.05f, t);
        }

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = Color.Lerp(new Color(0.52f, 0.45f, 0.34f), new Color(0.02f, 0.035f, 0.08f), t);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = Mathf.Lerp(0.0045f, 0.02f, t);
        RenderSettings.fogColor = Color.Lerp(new Color(0.72f, 0.58f, 0.4f), new Color(0.015f, 0.03f, 0.07f), t);
    }
}
