using StarterAssets;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

public class CannibalAI : MonoBehaviour, IDamageable
{
    [SerializeField] private Transform campOrigin;
    [SerializeField] private Transform feedSpot;
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float maxLeashDistance = 32f;
    [SerializeField] private float alertRadius = 18f;
    [SerializeField] private float attackRange = 2.2f;
    [SerializeField] private float attackDamage = 18f;
    [SerializeField] private float attackCooldown = 1.25f;
    [SerializeField] private float chaseSpeed = 4.9f;
    [SerializeField] private float returnSpeed = 3.8f;
    [SerializeField] private bool startDormant = true;
    [SerializeField] private bool useLeash = true;
    [SerializeField] private SimpleSfxPlayer sfx;
    [SerializeField] private Transform visualRoot;
    [SerializeField] private StealthDetection stealthDetection;

    public UnityEvent onDied = new UnityEvent();
    public UnityEvent onLeashReset = new UnityEvent();

    private readonly EnemyStateMachine _fsm = new EnemyStateMachine();
    private IdleFeedState _idleFeed;
    private AlertState _alert;
    private ChaseState _chase;
    private LeashReturnState _leashReturn;
    private AttackState _attack;
    private DeadState _deadState;

    private NavMeshAgent _agent;
    private Transform _player;
    private PlayerVitals _playerVitals;
    private Vector3 _spawnPos;
    private float _health;
    private float _hitFlashTimer;
    private bool _initialized;
    private bool _useAgent;
    private bool _dormant;

    public bool IsDead => _fsm.Current == _deadState;
    public string CurrentStateName => _fsm.Current != null ? _fsm.Current.GetType().Name : "None";

    private void Awake()
    {
        EnsureInitialized();
        _dormant = startDormant;
    }

    private void Start()
    {
        EnsureInitialized();
        if (_dormant)
        {
            gameObject.SetActive(false);
            return;
        }

        WarpToNavMesh();
        if (_fsm.Current == null)
            _fsm.SetState(_idleFeed);
    }

    private void Update()
    {
        if (_dormant || IsDead)
            return;

        if (_hitFlashTimer > 0f)
        {
            _hitFlashTimer -= Time.deltaTime;
            if (_hitFlashTimer <= 0f && visualRoot != null)
                visualRoot.localScale = Vector3.one;
        }

        _fsm.Tick();
    }

    public void ActivateAmbush()
    {
        EnsureInitialized();
        _dormant = false;
        gameObject.SetActive(true);
        WarpToNavMesh();
        _fsm.SetState(_chase);
    }

    public void ActivatePatrol()
    {
        EnsureInitialized();
        _dormant = false;
        useLeash = false;
        gameObject.SetActive(true);
        WarpToNavMesh();
        _fsm.SetState(_idleFeed);
    }

    public void TakeDamage(float amount, Vector3 hitPoint, bool isExplosive = false)
    {
        EnsureInitialized();
        if (IsDead || amount <= 0f)
            return;

        if (_dormant)
            ActivateAmbush();

        _health = Mathf.Max(0f, _health - amount);
        _hitFlashTimer = 0.12f;
        if (visualRoot != null)
            visualRoot.localScale = new Vector3(1.1f, 0.94f, 1.1f);

        if (_health <= 0f)
        {
            _fsm.SetState(_deadState);
            return;
        }

        if (_fsm.Current == _idleFeed || _fsm.Current == _leashReturn)
            _fsm.SetState(_chase);
    }

    public bool TryBackstab(Transform attacker, Vector3 hitPoint)
    {
        if (IsDead || attacker == null || stealthDetection == null || !stealthDetection.IsUnaware)
            return false;

        Vector3 toAttacker = attacker.position - transform.position;
        toAttacker.y = 0f;
        if (toAttacker.sqrMagnitude < 0.001f || Vector3.Dot(transform.forward, toAttacker.normalized) > -0.35f)
            return false;

        TakeDamage(maxHealth, hitPoint, false);
        return true;
    }

    private void EnsureInitialized()
    {
        if (_initialized)
            return;

        _initialized = true;
        _spawnPos = transform.position;
        _health = maxHealth;
        _agent = GetComponent<NavMeshAgent>();
        if (stealthDetection == null)
            stealthDetection = GetComponent<StealthDetection>();

        var playerController = FindAnyObjectByType<FirstPersonController>();
        if (playerController != null)
        {
            _player = playerController.transform;
            _playerVitals = playerController.GetComponent<PlayerVitals>();
        }

        _idleFeed = new IdleFeedState(this);
        _alert = new AlertState(this);
        _chase = new ChaseState(this);
        _leashReturn = new LeashReturnState(this);
        _attack = new AttackState(this);
        _deadState = new DeadState(this);
    }

    private void WarpToNavMesh()
    {
        if (_agent == null)
            return;

        if (!_agent.enabled)
            _agent.enabled = true;

        if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 10f, NavMesh.AllAreas))
        {
            _agent.Warp(hit.position);
            _useAgent = _agent.isOnNavMesh;
        }
    }

    private float PlayerDistance()
    {
        if (_player == null)
            return 999f;

        Vector3 a = transform.position;
        Vector3 b = _player.position;
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }

    private bool ExceededLeash()
    {
        if (!useLeash || campOrigin == null)
            return false;

        Vector3 origin = campOrigin.position;
        origin.y = 0f;

        Vector3 self = transform.position;
        self.y = 0f;
        if (Vector3.Distance(self, origin) > maxLeashDistance)
            return true;

        if (_player != null)
        {
            Vector3 p = _player.position;
            p.y = 0f;
            if (Vector3.Distance(p, origin) > maxLeashDistance)
                return true;
        }

        return false;
    }

    private Vector3 GetHomePosition()
    {
        if (feedSpot != null)
            return feedSpot.position;
        if (campOrigin != null)
            return campOrigin.position;
        return _spawnPos;
    }

    private void MoveToward(Vector3 world, float speed)
    {
        if (_useAgent && _agent != null && _agent.isOnNavMesh)
        {
            _agent.isStopped = false;
            _agent.speed = speed;
            _agent.SetDestination(world);
            return;
        }

        Vector3 pos = transform.position;
        Vector3 target = new Vector3(world.x, pos.y, world.z);
        transform.position = Vector3.MoveTowards(pos, target, speed * Time.deltaTime);
        FacePoint(target);
    }

    private void StopMoving()
    {
        if (_useAgent && _agent != null && _agent.isOnNavMesh)
            _agent.isStopped = true;
    }

    private void FacePoint(Vector3 world)
    {
        Vector3 dir = world - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 10f * Time.deltaTime);
    }

    private sealed class IdleFeedState : AIState
    {
        private readonly CannibalAI _ai;

        public IdleFeedState(CannibalAI ai) { _ai = ai; }

        public override void Enter()
        {
            _ai.StopMoving();
        }

        public override void Tick()
        {
            if (_ai._player == null)
                return;

            if (_ai.ExceededLeash())
                return;

            if (_ai.stealthDetection != null)
            {
                if (_ai.stealthDetection.State == StealthDetection.DetectionState.Alert)
                    _ai._fsm.SetState(_ai._chase);
                else if (_ai.stealthDetection.State == StealthDetection.DetectionState.Suspicious)
                    _ai._fsm.SetState(_ai._alert);
            }
            else if (_ai.PlayerDistance() <= _ai.alertRadius)
            {
                _ai._fsm.SetState(_ai._alert);
            }
        }
    }

    private sealed class AlertState : AIState
    {
        private readonly CannibalAI _ai;
        private float _timer;

        public AlertState(CannibalAI ai) { _ai = ai; }

        public override void Enter()
        {
            _timer = 0f;
            _ai.StopMoving();
            if (_ai.sfx != null)
                _ai.sfx.PlayCannibalAlert();
        }

        public override void Tick()
        {
            if (_ai._player != null)
                _ai.FacePoint(_ai._player.position);

            if (_ai.stealthDetection != null)
            {
                if (_ai.stealthDetection.State == StealthDetection.DetectionState.Alert)
                    _ai._fsm.SetState(_ai._chase);
                else if (_ai.stealthDetection.IsUnaware)
                    _ai._fsm.SetState(_ai._idleFeed);
                return;
            }

            _timer += Time.deltaTime;
            if (_timer >= 0.45f)
                _ai._fsm.SetState(_ai._chase);
        }
    }

    private sealed class ChaseState : AIState
    {
        private readonly CannibalAI _ai;

        public ChaseState(CannibalAI ai) { _ai = ai; }

        public override void Tick()
        {
            if (_ai._player == null)
            {
                _ai._fsm.SetState(_ai._idleFeed);
                return;
            }

            if (_ai.ExceededLeash())
            {
                _ai._fsm.SetState(_ai._leashReturn);
                return;
            }

            if (_ai.PlayerDistance() <= _ai.attackRange)
            {
                _ai._fsm.SetState(_ai._attack);
                return;
            }

            _ai.MoveToward(_ai._player.position, _ai.chaseSpeed);
        }
    }

    private sealed class LeashReturnState : AIState
    {
        private readonly CannibalAI _ai;

        public LeashReturnState(CannibalAI ai) { _ai = ai; }

        public override void Enter()
        {
            _ai.onLeashReset?.Invoke();
        }

        public override void Tick()
        {
            Vector3 home = _ai.GetHomePosition();
            _ai.MoveToward(home, _ai.returnSpeed);

            Vector3 a = _ai.transform.position;
            Vector3 b = home;
            a.y = 0f;
            b.y = 0f;
            if (Vector3.Distance(a, b) <= 1.6f)
                _ai._fsm.SetState(_ai._idleFeed);
        }
    }

    private sealed class AttackState : AIState
    {
        private readonly CannibalAI _ai;
        private float _cooldown;

        public AttackState(CannibalAI ai) { _ai = ai; }

        public override void Enter()
        {
            _ai.StopMoving();
            _cooldown = 0.25f;
        }

        public override void Tick()
        {
            if (_ai._player == null)
            {
                _ai._fsm.SetState(_ai._idleFeed);
                return;
            }

            if (_ai.ExceededLeash())
            {
                _ai._fsm.SetState(_ai._leashReturn);
                return;
            }

            if (_ai.PlayerDistance() > _ai.attackRange + 0.65f)
            {
                _ai._fsm.SetState(_ai._chase);
                return;
            }

            _ai.FacePoint(_ai._player.position);
            _cooldown -= Time.deltaTime;
            if (_cooldown <= 0f)
            {
                _cooldown = _ai.attackCooldown;
                if (_ai._playerVitals != null)
                    _ai._playerVitals.TakeDamage(_ai.attackDamage);
            }
        }
    }

    private sealed class DeadState : AIState
    {
        private readonly CannibalAI _ai;

        public DeadState(CannibalAI ai) { _ai = ai; }

        public override void Enter()
        {
            _ai.StopMoving();
            if (_ai._agent != null)
                _ai._agent.enabled = false;

            var cols = _ai.GetComponentsInChildren<Collider>();
            for (int i = 0; i < cols.Length; i++)
                cols[i].enabled = false;

            if (_ai.visualRoot != null)
            {
                _ai.visualRoot.localScale = Vector3.one;
                _ai.visualRoot.localRotation = Quaternion.Euler(86f, 0f, 0f);
                _ai.visualRoot.localPosition = new Vector3(0f, 0.2f, 0f);
            }

            if (_ai.sfx != null)
                _ai.sfx.PlayHunt();

            _ai.onDied?.Invoke();
        }
    }
}
