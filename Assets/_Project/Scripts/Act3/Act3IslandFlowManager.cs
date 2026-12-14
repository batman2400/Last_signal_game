using StarterAssets;
using UnityEngine;

[DefaultExecutionOrder(60)]
public sealed class Act3IslandFlowManager : MonoBehaviour
{
    private enum Phase { WaitingForAct2, HuntBoar, CollectMeat, GoToCave, LightFire, EatMeat, Done }

    [SerializeField] private ZoneActivator zoneActivator;
    [SerializeField] private GameObject zoneContent;
    [SerializeField] private SimpleInventory inventory;
    [SerializeField] private MapUI map;
    [SerializeField] private Transform player;
    [SerializeField] private Transform clearing;
    [SerializeField] private Transform boar;
    [SerializeField] private Transform meatDropPoint;
    [SerializeField] private Transform caveEntrance;
    [SerializeField] private Transform bonfireTarget;
    [SerializeField] private Transform universityAnchor;
    [SerializeField] private BoarAI boarAI;
    [SerializeField] private BonfireSpot bonfire;
    [SerializeField] private float reachDistanceMeters = 12f;
    [SerializeField] private float updateIntervalSeconds = 0.1f;

    private Phase _phase;
    private GameplayHint _hint;
    private float _nextUpdate;
    private bool _unlocked;
    private bool _hadCookedMeat;
    private bool _boarObjectiveOnBoar;
    private bool _boarObjectiveDismissed;
    private Camera _playerCamera;
    private Collider _boarCollider;
    private readonly RaycastHit[] _sightHits = new RaycastHit[16];

    public static Act3IslandFlowManager Instance { get; private set; }
    public static bool BlocksGameplay => Instance != null && Instance.inventory != null && Instance.inventory.IsOpen;
    public static bool MapIsOpen => Instance != null && Instance.map != null && Instance.map.IsOpen;

    public bool IsUnlocked => _unlocked;
    public string CurrentPhaseName => _phase.ToString();

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        if (player == null)
        {
            FirstPersonController fpc = FindAnyObjectByType<FirstPersonController>();
            if (fpc != null) player = fpc.transform;
        }
        if (player != null && _playerCamera == null) _playerCamera = player.GetComponentInChildren<Camera>(true);
        if (boar != null) _boarCollider = boar.GetComponent<Collider>();
        if (inventory == null && player != null) inventory = player.GetComponent<SimpleInventory>();
        if (map == null) map = FindAnyObjectByType<MapUI>(FindObjectsInactive.Include);
        if (_hint == null) _hint = FindAnyObjectByType<GameplayHint>(FindObjectsInactive.Include);
    }

    private void Start()
    {
        if (boarAI != null) boarAI.onBoarDead.AddListener(HandleBoarDead);
        if (inventory != null) inventory.OnInventoryChanged += HandleInventoryChanged;
        if (bonfire != null)
        {
            bonfire.Inventory = inventory;
            bonfire.onCampfireLit.AddListener(HandleFireLit);
        }
        _phase = Phase.WaitingForAct2;
        CheckAct2Handoff();
    }

    private void OnDisable()
    {
        if (boarAI != null) boarAI.onBoarDead.RemoveListener(HandleBoarDead);
        if (inventory != null) inventory.OnInventoryChanged -= HandleInventoryChanged;
        if (bonfire != null) bonfire.onCampfireLit.RemoveListener(HandleFireLit);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (Time.unscaledTime < _nextUpdate) return;
        _nextUpdate = Time.unscaledTime + Mathf.Max(0.05f, updateIntervalSeconds);
        if (_phase == Phase.WaitingForAct2) CheckAct2Handoff();
        if (!_unlocked || Time.timeScale <= 0f || (inventory != null && inventory.IsOpen)) return;
        if (player == null || clearing == null) return;

        switch (_phase)
        {
            case Phase.HuntBoar:
                UpdateBoarObjectiveVisibility();
                KeepBoarObjectiveCurrent();
                break;
            case Phase.CollectMeat:
                HandleInventoryChanged();
                break;
            case Phase.GoToCave:
                // The trigger volume only fires on entry; a distance check keeps the flow alive
                // if the player enters the cave before picking up the Raw Meat.
                if (caveEntrance != null && Distance(player.position, caveEntrance.position) <= reachDistanceMeters)
                    SetPhase(Phase.LightFire);
                break;
            case Phase.LightFire:
                if (bonfire != null && bonfire.IsLit) SetPhase(Phase.EatMeat);
                break;
            case Phase.EatMeat:
                if (_hadCookedMeat && inventory != null && inventory.GetCount("Cooked Meat") == 0)
                    SetPhase(Phase.Done);
                break;
        }
    }

    private void CheckAct2Handoff()
    {
        GameStateManager state = GameStateManager.Instance;
        if (state == null || !state.Act2Done) return;
        ForceUnlockAct3();
    }

    public void ForceUnlockAct3()
    {
        _unlocked = true;
        GameStateManager.Instance?.EnterAct(3);
        if (zoneActivator != null) zoneActivator.SetStoryUnlocked("Act3", true);
        if (_phase == Phase.WaitingForAct2) SetPhase(Phase.HuntBoar);
    }

    public void OnEnteredCave()
    {
        if (_phase == Phase.GoToCave) SetPhase(Phase.LightFire);
    }

    private void HandleBoarDead()
    {
        if (_phase == Phase.HuntBoar) SetPhase(Phase.CollectMeat);
    }

    private void KeepBoarObjectiveCurrent()
    {
        if (_boarObjectiveDismissed) return;
        bool onBoar = boar != null && boar.gameObject.activeInHierarchy;
        if (onBoar == _boarObjectiveOnBoar)
            return;

        Transform target = onBoar ? boar : clearing;
        if (target == null)
            return;

        _boarObjectiveOnBoar = onBoar;
        ObjectiveBeam.Show(target, ObjectiveBeam.DangerBeamColor, "Boar");
    }

    private void UpdateBoarObjectiveVisibility()
    {
        if (_boarObjectiveDismissed || player == null || boar == null || !boar.gameObject.activeInHierarchy) return;
        Vector3 delta = boar.position - player.position;
        float distance = delta.magnitude;
        bool dismiss = distance <= 40f;
        if (!dismiss && distance <= 60f && _playerCamera != null)
        {
            Vector3 origin = _playerCamera.transform.position;
            Vector3 target = _boarCollider != null ? _boarCollider.bounds.center : boar.position + Vector3.up * 0.65f;
            Vector3 sight = target - origin;
            if (Vector3.Dot(_playerCamera.transform.forward, sight.normalized) < 0.5f) return;
            int count = Physics.RaycastNonAlloc(origin, sight.normalized, _sightHits, sight.magnitude, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (_sightHits[i].collider != null && (_sightHits[i].collider.transform == boar || _sightHits[i].collider.transform.IsChildOf(boar))) { dismiss = true; break; }
        }
        if (!dismiss) return;
        _boarObjectiveDismissed = true;
        ObjectiveBeam.Clear();
        map?.ClearMapObjective();
    }

    private void HandleInventoryChanged()
    {
        if (_phase == Phase.CollectMeat && inventory != null && inventory.GetCount("Raw Meat") > 0)
            SetPhase(Phase.GoToCave);
        else if (_phase == Phase.EatMeat && inventory != null && inventory.GetCount("Cooked Meat") > 0)
            _hadCookedMeat = true;
    }

    private void HandleFireLit()
    {
        _hadCookedMeat = inventory != null && inventory.GetCount("Cooked Meat") > 0;
        if (_phase == Phase.LightFire) SetPhase(Phase.EatMeat);
    }

    private void SetPhase(Phase phase)
    {
        _phase = phase;
        ObjectiveBeam.Clear();
        Transform target = null;
        string label = string.Empty;
        Color tint = ObjectiveBeam.ObjectiveBeamColor;
        bool danger = false;
        switch (phase)
        {
            case Phase.HuntBoar:
                // The boar lives under the story-locked zone content, so the always-active
                // clearing marker carries the red beam until the zone (and boar) activates.
                _boarObjectiveOnBoar = boar != null && boar.gameObject.activeInHierarchy;
                target = _boarObjectiveOnBoar || clearing == null ? boar : clearing;
                label = "Boar"; danger = true; tint = ObjectiveBeam.DangerBeamColor;
                _hint?.Show("Kill the boar. Three crossbow hits will bring it down - follow the red beam.");
                break;
            case Phase.CollectMeat:
                // Keep the cave hidden until the dropped meat has actually been collected.
                map?.ClearMapObjective();
                _hint?.Show("Boar down. Press E to take the Raw Meat.");
                break;
            case Phase.GoToCave:
                target = caveEntrance; label = "Cave Entrance";
                _hint?.Show("Take the Raw Meat to the cave entrance.");
                break;
            case Phase.LightFire:
                target = bonfireTarget; label = "Bonfire";
                _hint?.Show("Use the Lighter and Raw Meat at the bonfire.");
                break;
            case Phase.EatMeat:
                target = bonfireTarget; label = "Cooked Meat";
                _hint?.Show("Use Cooked Meat from your inventory to heal.");
                break;
            case Phase.Done:
                target = universityAnchor; label = "University";
                GameStateManager.Instance?.MarkAct3Done();
                _hint?.Show("Act 3 complete. Find the university.");
                break;
        }
        if (target != null)
        {
            if (map != null)
            {
                map.RegisterMarker(label, target, danger ? MapUI.MarkerKind.Danger : MapUI.MarkerKind.Place, true);
                map.SetMapObjective(target, label);
            }
            ObjectiveBeam.Show(target, tint, label);
        }
    }

    private static float Distance(Vector3 a, Vector3 b)
    {
        a.y = 0f; b.y = 0f;
        return Vector3.Distance(a, b);
    }
}
