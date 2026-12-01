using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

public class DamageVignette : MonoBehaviour
{
    [SerializeField] private Image overlay;
    [SerializeField] private Volume volume;
    [SerializeField] private float restingIntensity = 0.18f;

    private Vignette _vignette;
    private float _pulse;
    private float _rest;

    private void Awake()
    {
        _rest = restingIntensity;
        if (volume == null)
            volume = FindAnyObjectByType<Volume>();

        var shared = volume != null ? volume.sharedProfile : null;
        if (shared == null || shared.components == null)
            return;

        for (int i = 0; i < shared.components.Count; i++)
        {
            if (shared.components[i] == null)
                return;
        }

        if (volume.profile != null)
            volume.profile.TryGet(out _vignette);
    }

    public void Pulse()
    {
        _pulse = 1f;
    }

    public void ClearInjury()
    {
        _pulse = 0f;
        _rest = 0.1f;
        Apply();
    }

    private void Update()
    {
        if (_pulse <= 0f)
        {
            Apply();
            return;
        }

        _pulse = Mathf.MoveTowards(_pulse, 0f, Time.unscaledDeltaTime * 1.4f);
        Apply();
    }

    private void Apply()
    {
        if (overlay != null)
        {
            var color = overlay.color;
            color.r = 0.65f;
            color.g = 0.02f;
            color.b = 0.02f;
            color.a = _pulse * 0.72f;
            overlay.color = color;
        }

        if (_vignette != null)
            _vignette.intensity.value = _rest + _pulse * 0.5f;
    }
}
