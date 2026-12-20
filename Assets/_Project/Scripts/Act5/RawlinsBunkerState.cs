using UnityEngine;

/// <summary>
/// Flag-driven state for the Battery Rawlins bunker. Visuals follow BatteryTaken instead of objects
/// being deleted, so Act 8 can reuse the same bunker. The battery counts as taken once Act 5 is done
/// or the Power Battery has left Rawlins (carried, dropped at the court or delivered).
/// </summary>
public sealed class RawlinsBunkerState : MonoBehaviour
{
    [SerializeField] private LightFlicker bulkheadLamp;
    [SerializeField, Range(0f, 1f)] private float dimmedLampMultiplier = 0.45f;
    [SerializeField, Min(0f)] private float flickerSeconds = 1.5f;
    [SerializeField] private EmissivePulse batteryIndicator;
    [SerializeField] private Light[] lightsOffWhenTaken = new Light[0];
    [SerializeField] private AudioSource hum;
    [SerializeField] private GameObject[] showWhenTaken = new GameObject[0];
    [SerializeField] private GameObject[] hideWhenTaken = new GameObject[0];
    [SerializeField, Min(0.05f)] private float pollSeconds = 0.2f;

    private bool _applied;
    private bool _taken;
    private bool _hasOverride;
    private bool _overrideTaken;
    private float _nextPoll;

    public bool BatteryTaken => _taken;

    public static bool IsBatteryTakenInState()
    {
        GameStateManager state = GameStateManager.Instance;
        return state != null
            && (state.Act5Done || state.PowerBatteryState != GameStateManager.PowerBatteryLocation.Rawlins);
    }

    private void Start()
    {
        Refresh(false);
    }

    private void Update()
    {
        if (Time.unscaledTime < _nextPoll)
            return;
        _nextPoll = Time.unscaledTime + pollSeconds;
        Refresh(true);
    }

    /// <summary>Lets a later act force the look (for example Act 8) without touching the saved battery state.</summary>
    public void SetBatteryTakenOverride(bool taken)
    {
        _hasOverride = true;
        _overrideTaken = taken;
        Refresh(false);
    }

    public void ClearOverride()
    {
        _hasOverride = false;
        Refresh(false);
    }

    private void Refresh(bool allowBeat)
    {
        bool taken = _hasOverride ? _overrideTaken : IsBatteryTakenInState();
        if (_applied && taken == _taken)
            return;

        bool playBeat = allowBeat && _applied && taken && !_taken;
        _taken = taken;
        _applied = true;
        ApplyVisuals(taken, playBeat);
    }

    private void ApplyVisuals(bool taken, bool playBeat)
    {
        if (batteryIndicator != null)
            batteryIndicator.SetPulsing(!taken);

        if (lightsOffWhenTaken != null)
            for (int i = 0; i < lightsOffWhenTaken.Length; i++)
                if (lightsOffWhenTaken[i] != null) lightsOffWhenTaken[i].enabled = !taken;

        SetActive(showWhenTaken, taken);
        SetActive(hideWhenTaken, !taken);

        if (hum != null)
        {
            if (taken) hum.Stop();
            else if (hum.clip != null && !hum.isPlaying) hum.Play();
        }

        if (bulkheadLamp != null)
        {
            if (!taken) bulkheadLamp.SetLevelImmediate(1f);
            else if (playBeat) bulkheadLamp.FlickerThenSettle(flickerSeconds, dimmedLampMultiplier);
            else bulkheadLamp.SetLevelImmediate(dimmedLampMultiplier);
        }
    }

    private static void SetActive(GameObject[] targets, bool active)
    {
        if (targets == null)
            return;
        for (int i = 0; i < targets.Length; i++)
            if (targets[i] != null && targets[i].activeSelf != active) targets[i].SetActive(active);
    }
}
