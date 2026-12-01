using UnityEngine;
using UnityEngine.Events;

public class PowerSwitch : MonoBehaviour, IInteractable
{
    [SerializeField] private GeneratorSystem generator;
    [SerializeField] private UniversityEntrance entrance;
    [SerializeField] private Light[] interiorLights;
    [SerializeField] private Transform lever;
    [SerializeField] private SimpleSfxPlayer sfx;
    [SerializeField] private Color poweredAmbient = new Color(0.14f, 0.15f, 0.16f);
    [SerializeField] public UnityEvent onPowerRestored = new UnityEvent();

    private float[] _baseIntensity;
    private bool _powered;

    public bool IsPowered => _powered;

    public string GetPromptText()
    {
        if (_powered)
            return "University power is online";
        if (generator == null || !generator.IsRunning)
            return "Power switch is dead — start the Backup Generator";
        return "Press E to flip the Main Power Switch";
    }

    public void Interact(PlayerInteractor interactor)
    {
        if (_powered || generator == null || !generator.IsRunning)
            return;

        _powered = true;
        if (lever != null)
            lever.localRotation = Quaternion.Euler(-55f, 0f, 0f);

        if (entrance != null)
            entrance.Unlock();

        EnableLights();
        RenderSettings.ambientLight = poweredAmbient;

        if (sfx != null)
            sfx.PlayPowerUp();

        onPowerRestored?.Invoke();
    }

    private void EnableLights()
    {
        if (interiorLights == null)
            return;

        _baseIntensity = new float[interiorLights.Length];
        for (int i = 0; i < interiorLights.Length; i++)
        {
            Light light = interiorLights[i];
            if (light == null)
                continue;

            _baseIntensity[i] = Mathf.Max(0.05f, light.intensity);
            light.enabled = true;
        }
    }

    private void Update()
    {
        if (!_powered || interiorLights == null || _baseIntensity == null)
            return;

        for (int i = 0; i < interiorLights.Length; i++)
        {
            Light light = interiorLights[i];
            if (light == null)
                continue;

            float noise = Mathf.PerlinNoise(i * 2.7f, Time.time * 6.5f);
            float dip = noise > 0.84f ? 0.22f : 1f;
            light.intensity = _baseIntensity[i] * Mathf.Lerp(0.62f, 1f, noise) * dip;
        }
    }
}
