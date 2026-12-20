using StarterAssets;
using UnityEngine;

/// <summary>
/// Act 5: after Act 4 sends the player to Battery Rawlins, guide them into the bunker, through the
/// storage room and to the Power Battery. BatteryCarry owns the item itself; this only drives the
/// objective beam, map and hints, and marks Act 5 done once the battery is carried.
/// Runs after Act4IslandFlowManager (order 60) so its objective wins on load.
/// </summary>
[DefaultExecutionOrder(70)]
public sealed class Act5IslandFlowManager : MonoBehaviour
{
    private enum Phase { Locked, GoToRawlins, SearchStorage, TakeBattery, Done }

    private const string RawlinsLabel = "Battery Rawlins";
    private const string CourtLabel = "Basketball Court";

    [SerializeField] private ZoneActivator zoneActivator;
    [SerializeField] private Transform entranceTarget;
    [SerializeField] private Transform batteryTarget;
    [SerializeField] private Transform courtTarget;
    [SerializeField] private Transform insideVolume;
    [SerializeField] private Vector3 insideVolumeSize = new Vector3(14.8f, 3.2f, 10.2f);
    [SerializeField] private Transform forceStartPoint;
    [SerializeField] private RawlinsBunkerState bunkerState;
    [SerializeField] private bool usedRealBattery;
    [SerializeField] private bool usedRealBolts;
    [SerializeField] private MapUI map;
    [SerializeField] private Transform player;
    [SerializeField, Min(0.05f)] private float updateIntervalSeconds = 0.1f;
    [SerializeField, Min(0.5f)] private float takeBatteryDistance = 4f;

    private Phase _phase = Phase.Locked;
    private GameplayHint _hint;
    private float _nextUpdate;
    private bool _unlocked;
    private bool _wasInside;

    public static Act5IslandFlowManager Instance { get; private set; }
    public string CurrentPhaseName => _phase.ToString();
    public bool IsUnlocked => _unlocked;
    public bool UsedRealBattery => usedRealBattery;
    public bool UsedRealBolts => usedRealBolts;
    public Transform EntranceTarget => entranceTarget;
    public Transform ForceStartPoint => forceStartPoint;
    public RawlinsBunkerState BunkerState => bunkerState;
    public bool IsPlayerInside => player != null && IsInside(player.position);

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
        _phase = Phase.Locked;
        GameStateManager state = GameStateManager.Instance;
        if (state == null)
            return;

        if (BatteryAlreadyTaken(state))
            FinishFromSave(state);
        else if (Act4Complete(state))
            ForceUnlockAct5();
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
        if (!_unlocked)
        {
            if (state != null && Act4Complete(state)) ForceUnlockAct5();
            return;
        }
        if (_phase == Phase.Done || _phase == Phase.Locked)
            return;

        if (state != null && BatteryAlreadyTaken(state))
        {
            CompleteAct(state);
            return;
        }

        if (player == null || Time.timeScale <= 0f)
            return;

        bool inside = IsInside(player.position);
        switch (_phase)
        {
            case Phase.GoToRawlins:
                if (inside) SetPhase(Phase.SearchStorage);
                break;
            case Phase.SearchStorage:
            case Phase.TakeBattery:
                if (inside != _wasInside)
                {
                    // A beam through the bunker roof looks broken, so it only shows while outside.
                    if (inside) ObjectiveBeam.Clear();
                    else ShowBeam(entranceTarget, RawlinsLabel);
                }
                if (_phase == Phase.SearchStorage && inside && batteryTarget != null
                    && Vector3.Distance(player.position, batteryTarget.position) <= takeBatteryDistance)
                    SetPhase(Phase.TakeBattery);
                break;
        }
        _wasInside = inside;
    }

    /// <summary>Unlocks the Act 5 zone and starts the Rawlins objective (also used by Force Start Act 5).</summary>
    public void ForceUnlockAct5()
    {
        bool firstUnlock = !_unlocked;
        _unlocked = true;
        if (zoneActivator != null) zoneActivator.SetStoryUnlocked("Act5", true);
        if (!firstUnlock && _phase != Phase.Locked)
            return;

        GameStateManager.Instance?.EnterAct(5);
        DeathRespawnManager.Instance?.CaptureActCheckpoint(5);
        SetPhase(Phase.GoToRawlins);
    }

    private static bool Act4Complete(GameStateManager state)
    {
        if (state == null || !state.Act4Done) return false;
        // Wait for Act 4 to finish its own Done step so its Rawlins objective does not overwrite ours.
        Act4IslandFlowManager act4 = Act4IslandFlowManager.Instance;
        return act4 == null || act4.CurrentPhaseName == "Done";
    }

    private static bool BatteryAlreadyTaken(GameStateManager state)
    {
        return state != null
            && (state.Act5Done || state.PowerBatteryState != GameStateManager.PowerBatteryLocation.Rawlins);
    }

    private void FinishFromSave(GameStateManager state)
    {
        _unlocked = true;
        if (zoneActivator != null) zoneActivator.SetStoryUnlocked("Act5", true);
        if (!state.Act5Done) state.MarkAct5Done();
        _phase = Phase.Done;
        // Only point at the court while the battery is still in hand and the ambush has not happened.
        if (state.PowerBatteryState == GameStateManager.PowerBatteryLocation.Carried && state.CaptainAlive && !state.AmbushCleared)
            PointAtCourt(false);
    }

    private void CompleteAct(GameStateManager state)
    {
        if (!state.Act5Done) state.MarkAct5Done();
        DeathRespawnManager.Instance?.CaptureActCheckpoint(5);
        SetPhase(Phase.Done);
    }

    private void SetPhase(Phase phase)
    {
        _phase = phase;
        switch (phase)
        {
            case Phase.GoToRawlins:
                if (map != null && entranceTarget != null)
                {
                    map.RegisterMarker(RawlinsLabel, entranceTarget, MapUI.MarkerKind.Place, true);
                    map.SetMapObjective(entranceTarget, RawlinsLabel);
                }
                ShowBeam(entranceTarget, RawlinsLabel);
                _hint?.Show("Get inside Battery Rawlins and search its storage for a Power Battery.");
                _wasInside = false;
                break;
            case Phase.SearchStorage:
                ObjectiveBeam.Clear();
                if (map != null && batteryTarget != null) map.SetMapObjective(batteryTarget, "Rawlins Storage");
                _hint?.Show("Follow the corridor to the storage room at the back.");
                DeathRespawnManager.Instance?.CaptureActCheckpoint(5);
                _wasInside = true;
                break;
            case Phase.TakeBattery:
                _hint?.Show("There it is. Take the Power Battery.");
                break;
            case Phase.Done:
                PointAtCourt(true);
                break;
        }
    }

    private void PointAtCourt(bool withHint)
    {
        if (courtTarget != null)
        {
            if (map != null)
            {
                map.RegisterMarker(CourtLabel, courtTarget, MapUI.MarkerKind.Place, true);
                map.SetMapObjective(courtTarget, CourtLabel);
            }
            ObjectiveBeam.Show(courtTarget, ObjectiveBeam.ObjectiveBeamColor, CourtLabel);
        }
        else
        {
            ObjectiveBeam.Clear();
        }
        if (withHint)
            _hint?.Show("You have the Power Battery. Head back toward the University by the basketball court.");
    }

    private static void ShowBeam(Transform target, string label)
    {
        if (target != null) ObjectiveBeam.Show(target, ObjectiveBeam.ObjectiveBeamColor, label);
    }

    private bool IsInside(Vector3 worldPosition)
    {
        if (insideVolume == null) return false;
        Vector3 local = insideVolume.InverseTransformPoint(worldPosition);
        Vector3 half = insideVolumeSize * 0.5f;
        return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z;
    }

    private void OnDrawGizmosSelected()
    {
        if (insideVolume == null) return;
        Gizmos.color = new Color(1f, 0.8f, 0.05f, 0.35f);
        Gizmos.matrix = insideVolume.localToWorldMatrix;
        Gizmos.DrawWireCube(Vector3.zero, insideVolumeSize);
    }
}
