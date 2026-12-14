using StarterAssets;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class BoarAI : MonoBehaviour, IDamageable
{
    [SerializeField] public Transform[] waypoints;
    [SerializeField] public float wanderSpeed = 1.5f;
    [SerializeField] public float alertRadius = 20f;
    [SerializeField] private float huntRange = 20f;
    [SerializeField] public float chargeSpeed = 8f;
    [SerializeField] public float chargeDuration = 2f;
    [SerializeField] public float heavyDamage = 40f;
    [SerializeField] public GameObject rawMeatPrefab;
    [SerializeField] private TMP_Text huntPrompt;
    [SerializeField] public SimpleSfxPlayer sfx;
    [SerializeField] private Transform rawMeatDropPoint;
    [SerializeField] private float aiUpdateInterval = 0.1f;

    public UnityEvent onBoarDead;

    private readonly EnemyStateMachine _fsm = new EnemyStateMachine();
    private WanderState _wander;
    private AlertState _alert;
    private ChargeState _charge;
    private DeadState _deadState;

    private NavMeshAgent _agent;
    private Transform _player;
    private StarterAssetsInputs _playerInputs;
    private CharacterController _playerController;
    private Terrain _terrain;
    private Vector3 _fallbackWaypoint;
    private bool _hasFallbackWaypoint;
    private int _waypointIndex;
    private int _boltHits;
    private float _chargeTimer;
    private float _nextAiUpdate;
    private float _lastAiTime;
    private float _aiDeltaTime;
    private bool _fallbackMoving;

    public int BoltHits => _boltHits;
    public bool IsDead => _fsm.Current == _deadState;
    public bool IsCharging => _fsm.Current == _charge;
    public bool IsWalking => _fsm.Current == _wander && (_fallbackMoving
        || (_agent != null && _agent.enabled && _agent.velocity.sqrMagnitude > 0.04f));

    private void Awake() { _agent = GetComponent<NavMeshAgent>(); _terrain = Terrain.activeTerrain; _wander = new WanderState(this); _alert = new AlertState(this); _charge = new ChargeState(this); _deadState = new DeadState(this); }

    private void Start()
    {
        var playerController = FindAnyObjectByType<FirstPersonController>();
        if (playerController != null)
        {
            _player = playerController.transform;
            _playerInputs = playerController.GetComponent<StarterAssetsInputs>();
            _playerController = playerController.GetComponent<CharacterController>();
        }
        _lastAiTime = Time.time;
        TryEnableAgent(); _fsm.SetState(_wander);
    }

    private void Update()
    {
        if (Time.timeScale <= 0f || Time.unscaledTime < _nextAiUpdate) return;
        float elapsed = Mathf.Max(aiUpdateInterval, 0.01f);
        _nextAiUpdate = Time.unscaledTime + elapsed;
        float now = Time.time;
        _aiDeltaTime = Mathf.Max(0f, now - _lastAiTime);
        _lastAiTime = now;
        _fsm.Tick();
        UpdatePrompt();
    }

    public void ConfigureWaypoints(Transform[] points)
    {
        waypoints = points;
        _waypointIndex = 0;
        _hasFallbackWaypoint = false;
    }

    public void SetRawMeatDropPoint(Transform point) => rawMeatDropPoint = point;

    private void TryEnableAgent()
    {
        if (_agent == null)
            return;

        Vector3 probe = transform.position;
        if (NavMesh.SamplePosition(probe, out NavMeshHit hit, 8f, NavMesh.AllAreas))
            _agent.Warp(hit.position);
        else
            _agent.enabled = false;
    }

    private void UpdatePrompt()
    {
        if (huntPrompt == null) return;
        bool show = !IsDead && PlayerDistance() <= huntRange && !Act3IslandFlowManager.BlocksGameplay && !Act3IslandFlowManager.MapIsOpen;
        huntPrompt.enabled = show;
        if (show) huntPrompt.text = "Use the crossbow to shoot the boar";
    }

    private float PlayerDistance()
    {
        if (_player == null) return 999f;
        Vector3 a = transform.position; Vector3 b = _player.position; a.y = 0f; b.y = 0f;
        return Vector3.Distance(a, b);
    }

    public void TakeDamage(float amount, Vector3 hitPoint, bool isExplosive = false)
    {
        if (IsDead)
            return;

        _boltHits++;
        if (_boltHits == 1)
            _fsm.SetState(_alert);
        if (_boltHits >= 3)
            _fsm.SetState(_deadState);
    }

    private bool PlayerNoisy()
    {
        if (_player == null || PlayerDistance() > alertRadius)
            return false;
        if (_playerInputs != null && _playerInputs.sprint)
            return true;
        if (_playerController == null)
            return false;

        Vector3 velocity = _playerController.velocity;
        velocity.y = 0f;
        return velocity.magnitude >= 5.2f;
    }

    private Vector3 CurrentWaypoint()
    {
        if (waypoints != null && waypoints.Length > 0)
        {
            Transform point = waypoints[_waypointIndex % waypoints.Length];
            if (point != null)
                return point.position;
        }

        if (!_hasFallbackWaypoint)
        {
            Vector2 offset = Random.insideUnitCircle * 25f;
            _fallbackWaypoint = transform.position + new Vector3(offset.x, 0f, offset.y);
            _fallbackWaypoint.y = SampleHeight(_fallbackWaypoint);
            _hasFallbackWaypoint = true;
        }
        return _fallbackWaypoint;
    }

    private void AdvanceWaypoint()
    {
        if (waypoints != null && waypoints.Length > 0)
            _waypointIndex = (_waypointIndex + 1) % waypoints.Length;
        else
            _hasFallbackWaypoint = false;
    }

    private void MoveToward(Vector3 world, float speed)
    {
        if (_agent != null && _agent.enabled && _agent.isOnNavMesh)
        {
            _fallbackMoving = false;
            _agent.isStopped = false;
            _agent.speed = speed;
            _agent.SetDestination(world);
            return;
        }

        Vector3 next = Vector3.MoveTowards(transform.position,
            new Vector3(world.x, transform.position.y, world.z), speed * _aiDeltaTime);
        next.y = SampleHeight(next);
        Vector3 direction = next - transform.position;
        transform.position = next;
        direction.y = 0f;
        _fallbackMoving = direction.sqrMagnitude > 0.000001f;
        if (direction.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), 8f * _aiDeltaTime);
    }

    private float SampleHeight(Vector3 world)
    {
        if (_terrain == null)
            _terrain = Terrain.activeTerrain;
        return _terrain != null ? _terrain.SampleHeight(world) + _terrain.transform.position.y : transform.position.y;
    }

    private sealed class WanderState : AIState
    {
        private readonly BoarAI _ai; private float _stuck;
        public WanderState(BoarAI ai) { _ai = ai; }
        public override void Tick() { if (_ai.PlayerNoisy()) { _ai._fsm.SetState(_ai._alert); return; } Vector3 goal = _ai.CurrentWaypoint(); _ai.MoveToward(goal, _ai.wanderSpeed); Vector3 flatGoal = goal; Vector3 flatPos = _ai.transform.position; flatGoal.y = 0f; flatPos.y = 0f; if (Vector3.Distance(flatPos, flatGoal) < 1.4f) { _ai.AdvanceWaypoint(); _stuck = 0f; } else { _stuck += _ai._aiDeltaTime; if (_stuck > 8f) { _ai.AdvanceWaypoint(); _stuck = 0f; } } }
    }

    private sealed class AlertState : AIState
    {
        private readonly BoarAI _ai; private float _alertTimer;
        public AlertState(BoarAI ai) { _ai = ai; }
        public override void Enter() { _alertTimer = 0f; }
        public override void Tick() { _alertTimer += _ai._aiDeltaTime; if (_ai._boltHits > 0 || _ai.PlayerNoisy() || _ai.PlayerDistance() <= 8f) { _ai._fsm.SetState(_ai._charge); return; } if (_alertTimer > 5f) _ai._fsm.SetState(_ai._wander); }
    }

    private sealed class ChargeState : AIState
    {
        private readonly BoarAI _ai; private float _chargeTimer;
        public ChargeState(BoarAI ai) { _ai = ai; }
        public override void Enter() { _chargeTimer = 0f; if (_ai._agent != null && _ai._agent.enabled && _ai._agent.isOnNavMesh) _ai._agent.isStopped = false; }
        public override void Tick()
        {
            if (_ai._player == null) { _ai._fsm.SetState(_ai._wander); return; }
            Vector3 direction = (_ai._player.position - _ai.transform.position).normalized; direction.y = 0f;
            _ai.transform.forward = Vector3.Lerp(_ai.transform.forward, direction, 6f * _ai._aiDeltaTime);
            _chargeTimer += _ai._aiDeltaTime;
            if (_chargeTimer >= _ai.chargeDuration || !_ai._player) { _ai._fsm.SetState(_ai._wander); return; }
            if (_ai._agent != null && _ai._agent.enabled && _ai._agent.isOnNavMesh) { _ai._agent.SetDestination(_ai._player.position); _ai._agent.speed = _ai.chargeSpeed; }
            else { _ai.transform.position += direction * _ai.chargeSpeed * _ai._aiDeltaTime; }
            if (_chargeTimer >= 0.5f && _ai.PlayerDistance() <= 2f) { var dmg = _ai._player.GetComponentInParent<IDamageable>(); if (dmg != null && !dmg.IsDead) { dmg.TakeDamage(_ai.heavyDamage, _ai.transform.position + Vector3.up * 2f, false); _ai._fsm.SetState(_ai._wander); } }
        }
    }

    private sealed class DeadState : AIState
    {
        private readonly BoarAI _ai; public DeadState(BoarAI ai) { _ai = ai; }
        public override void Enter()
        {
            if (_ai._agent != null) { if (_ai._agent.isOnNavMesh) _ai._agent.isStopped = true; _ai._agent.enabled = false; }
            var body = _ai.GetComponent<Collider>(); if (body != null) body.enabled = false;
            if (_ai.rawMeatPrefab != null)
            {
                Vector3 dropPosition = _ai.rawMeatDropPoint != null ? _ai.rawMeatDropPoint.position : _ai.transform.position + Vector3.up * 0.5f;
                Instantiate(_ai.rawMeatPrefab, dropPosition, Quaternion.identity);
            }
            if (_ai.sfx != null) _ai.sfx.PlayHunt();
            _ai.onBoarDead?.Invoke();
        }
    }
}
