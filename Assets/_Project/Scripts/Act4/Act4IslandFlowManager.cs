using StarterAssets;
using UnityEngine;

[DefaultExecutionOrder(60)]
public sealed class Act4IslandFlowManager : MonoBehaviour
{
    private enum Phase { GoToUniversity, InspectDoor, InspectPowerBox, LearnBattery, Done }

    [SerializeField] private ZoneActivator zoneActivator;
    [SerializeField] private Transform universityAnchor;
    [SerializeField] private Transform doorTarget;
    [SerializeField] private Transform powerBoxTarget;
    [SerializeField] private Transform rawlinsTarget;
    [SerializeField] private bool usedRealUniversity;
    [SerializeField] private bool usedRealRack;
    [SerializeField] private bool usedRealSwitch;
    [SerializeField] private bool usedRealCable;
    [SerializeField] private bool usedRealRadio;
    [SerializeField] private MapUI map;
    [SerializeField] private Transform player;
    [SerializeField, Min(0.05f)] private float updateIntervalSeconds = 0.1f;
    [SerializeField, Min(1f)] private float universityReachDistance = 15f;

    private Phase _phase;
    private GameplayHint _hint;
    private float _nextUpdate;
    private float _doneAt;
    private bool _unlocked;

    public static Act4IslandFlowManager Instance { get; private set; }
    public string CurrentPhaseName => _phase.ToString();
    public bool IsUnlocked => _unlocked;
    public bool UsedRealUniversity => usedRealUniversity;
    public bool UsedRealRack => usedRealRack;
    public bool UsedRealSwitch => usedRealSwitch;
    public bool UsedRealCable => usedRealCable;
    public bool UsedRealRadio => usedRealRadio;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        if (player == null)
        {
            FirstPersonController fpc = FindAnyObjectByType<FirstPersonController>();
            if (fpc != null) player = fpc.transform;
        }
        if (map == null) map = FindAnyObjectByType<MapUI>(FindObjectsInactive.Include);
        if (_hint == null) _hint = FindAnyObjectByType<GameplayHint>(FindObjectsInactive.Include);
    }

    private void Start()
    {
        _phase = Phase.GoToUniversity;
        GameStateManager state = GameStateManager.Instance;
        if (state != null && state.Act4Done)
        {
            ForceUnlockAct4();
            SetPhase(Phase.Done);
        }
        else if (state != null && state.Act3Done)
        {
            ForceUnlockAct4();
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (Time.unscaledTime < _nextUpdate) return;
        _nextUpdate = Time.unscaledTime + Mathf.Max(0.05f, updateIntervalSeconds);

        GameStateManager state = GameStateManager.Instance;
        if (!_unlocked && state != null && state.Act3Done)
            ForceUnlockAct4();
        if (!_unlocked || player == null || Time.timeScale <= 0f)
            return;

        if (_phase == Phase.GoToUniversity && universityAnchor != null
            && FlatDistance(player.position, universityAnchor.position) <= universityReachDistance)
            SetPhase(Phase.InspectDoor);
        else if (_phase == Phase.LearnBattery && Time.unscaledTime >= _doneAt)
        {
            SetPhase(Phase.Done);
        }
    }

    public void ForceUnlockAct4()
    {
        _unlocked = true;
        if (zoneActivator != null) zoneActivator.SetStoryUnlocked("Act4", true);
        if (_phase == Phase.GoToUniversity) SetPhase(Phase.GoToUniversity);
    }

    public void InspectDoor()
    {
        if (!_unlocked || _phase != Phase.InspectDoor) return;
        SetPhase(Phase.InspectPowerBox);
        _hint?.Show("The door is locked. The power is off.");
    }

    public void InspectPowerBox()
    {
        if (!_unlocked || _phase != Phase.InspectPowerBox) return;
        SetPhase(Phase.LearnBattery);
        _hint?.Show("The power box is empty. You need a Power Battery.");
    }

    private void SetPhase(Phase phase)
    {
        _phase = phase;
        Transform target = universityAnchor;
        string label = "University";
        string hint = "Go to the University.";

        switch (phase)
        {
            case Phase.GoToUniversity:
                break;
            case Phase.InspectDoor:
                target = doorTarget != null ? doorTarget : universityAnchor;
                label = "University Door";
                hint = "Inspect the University door.";
                break;
            case Phase.InspectPowerBox:
                target = powerBoxTarget != null ? powerBoxTarget : universityAnchor;
                label = "Power Box";
                hint = "Inspect the power box beside the door.";
                break;
            case Phase.LearnBattery:
            case Phase.Done:
                target = rawlinsTarget != null ? rawlinsTarget : universityAnchor;
                label = "Battery Rawlins";
                hint = "You need a Power Battery. Look for Battery Rawlins.";
                GameStateManager state = GameStateManager.Instance;
                if (state != null)
                {
                    state.MarkAct4Done();
                    // Once Act 5 has the battery, a reload must not send it back to Rawlins.
                    if (!state.Act5Done)
                        state.SetPowerBatteryState(GameStateManager.PowerBatteryLocation.Rawlins);
                }
                if (map != null)
                {
                    if (rawlinsTarget != null)
                        map.RegisterMarker("Battery Rawlins", rawlinsTarget, MapUI.MarkerKind.Place, true);
                    map.RevealMarker("Rawlins");
                }
                _doneAt = Time.unscaledTime + 2f;
                break;
        }

        if (map != null && target != null)
        {
            if (phase != Phase.LearnBattery && phase != Phase.Done)
                map.RegisterMarker(label, target, MapUI.MarkerKind.Place, true);
            map.SetMapObjective(target, label);
        }
        ObjectiveBeam.Show(target, ObjectiveBeam.ObjectiveBeamColor, label);
        _hint?.Show(hint);
    }

    private static float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f; b.y = 0f;
        return Vector3.Distance(a, b);
    }
}
