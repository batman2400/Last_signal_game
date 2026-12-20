using UnityEngine;

/// <summary>
/// Subtle, cheap flicker for a practical lamp, plus a short burst that settles at a new level
/// (used for the Battery Rawlins pickup beat).
/// </summary>
public sealed class LightFlicker : MonoBehaviour
{
    [SerializeField] private Light targetLight;
    [SerializeField, Min(0f)] private float baseIntensity = 1.8f;
    [SerializeField, Range(0f, 0.5f)] private float subtleAmount = 0.08f;
    [SerializeField, Min(0.1f)] private float subtleSpeed = 6f;

    private float _seed;
    private float _current;
    private float _burstUntil;
    private float _settleTarget = -1f;

    private void Awake()
    {
        if (targetLight == null)
            targetLight = GetComponent<Light>();
        _seed = Random.value * 100f;
        if (_current <= 0f)
            _current = baseIntensity;
    }

    private void Update()
    {
        if (targetLight == null)
            return;

        if (Time.time < _burstUntil)
        {
            // Hard on/off stutter while the burst lasts.
            float stutter = Random.value < 0.35f ? Random.Range(0f, 0.2f) : Random.Range(0.55f, 1.1f);
            targetLight.intensity = _current * stutter;
            return;
        }

        if (_settleTarget >= 0f)
        {
            _current = _settleTarget;
            _settleTarget = -1f;
        }

        float noise = Mathf.PerlinNoise(_seed, Time.time * subtleSpeed) * 2f - 1f;
        targetLight.intensity = _current * (1f + noise * subtleAmount);
    }

    /// <summary>Stutters for the given time, then settles at baseIntensity * settleMultiplier.</summary>
    public void FlickerThenSettle(float seconds, float settleMultiplier)
    {
        _burstUntil = Time.time + Mathf.Max(0f, seconds);
        _settleTarget = baseIntensity * Mathf.Max(0f, settleMultiplier);
    }

    /// <summary>Jumps straight to baseIntensity * multiplier with no burst (used when loading a saved state).</summary>
    public void SetLevelImmediate(float multiplier)
    {
        _burstUntil = 0f;
        _settleTarget = -1f;
        _current = baseIntensity * Mathf.Max(0f, multiplier);
        if (targetLight != null)
            targetLight.intensity = _current;
    }
}
