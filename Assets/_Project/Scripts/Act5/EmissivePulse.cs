using UnityEngine;

/// <summary>
/// Slowly pulses the URP Lit emission of one renderer (and an optional light) so a key item reads
/// from across a dark room. Uses a per-instance material copy so the shared asset is never changed.
/// </summary>
public sealed class EmissivePulse : MonoBehaviour
{
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    [SerializeField] private Renderer targetRenderer;
    [SerializeField] private Color emissionColor = new Color(0.35f, 0.9f, 1f, 1f);
    [SerializeField, Min(0f)] private float minIntensity = 0.35f;
    [SerializeField, Min(0f)] private float maxIntensity = 2.5f;
    [SerializeField, Min(0.05f)] private float periodSeconds = 2.4f;
    [SerializeField] private Light pulseLight;
    [SerializeField, Min(0f)] private float lightMinIntensity = 0.3f;
    [SerializeField, Min(0f)] private float lightMaxIntensity = 0.65f;
    [SerializeField] private bool pulsing = true;

    private Material _material;

    public bool IsPulsing => pulsing;

    private void Awake()
    {
        if (targetRenderer == null)
            targetRenderer = GetComponent<Renderer>();
        if (targetRenderer != null)
        {
            _material = targetRenderer.material;
            _material.EnableKeyword("_EMISSION");
            _material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        ApplyPulsingState();
    }

    private void Update()
    {
        if (!pulsing)
            return;

        float t = 0.5f - 0.5f * Mathf.Cos(Time.time * Mathf.PI * 2f / periodSeconds);
        Apply(Mathf.Lerp(minIntensity, maxIntensity, t), Mathf.Lerp(lightMinIntensity, lightMaxIntensity, t));
    }

    /// <summary>Turns the pulse on or off. Off means no emission and the optional light disabled.</summary>
    public void SetPulsing(bool on)
    {
        pulsing = on;
        ApplyPulsingState();
    }

    private void ApplyPulsingState()
    {
        if (pulseLight != null)
            pulseLight.enabled = pulsing;
        if (pulsing)
            Apply(minIntensity, lightMinIntensity);
        else
            Apply(0f, 0f);
    }

    private void Apply(float emission, float lightIntensity)
    {
        if (_material != null)
            _material.SetColor(EmissionColorId, emissionColor * emission);
        if (pulseLight != null)
            pulseLight.intensity = lightIntensity;
    }

    private void OnDestroy()
    {
        if (_material != null)
            Destroy(_material);
    }
}
