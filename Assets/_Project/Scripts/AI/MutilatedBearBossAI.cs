using StarterAssets;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

public class MutilatedBearBossAI : MonoBehaviour, IDamageable
{
    [SerializeField] private Transform[] patrolPoints;
    [SerializeField] private float maxHealth = 600f;
    [SerializeField] private float aggroRadius = 26f;
    [SerializeField] private float patrolSpeed = 2.6f;
    [SerializeField] private float chaseSpeed = 4.6f;
    [SerializeField] private float chargeSpeed = 7.4f;
    [SerializeField] private float swipeRange = 3.2f;
    [SerializeField] private float swipeDamage = 28f;
    [SerializeField] private float swipeCooldown = 1.35f;
    [SerializeField] private float staggerDuration = 3.6f;
    [SerializeField] private BossHealthBarUI bossHud;
    [SerializeField] private SimpleSfxPlayer sfx;
    [SerializeField] private Transform visualRoot;
    [SerializeField] private Renderer[] tintRenderers;

    public UnityEvent onAggroStarted = new UnityEvent();
    public UnityEvent onBossDefeated = new UnityEvent();

    private readonly EnemyStateMachine _fsm = new EnemyStateMachine();
    private PatrolState _patrol;
    private RoarAggroState _roarAggro;
    private ChargeOrSwipeState _chargeOrSwipe;
    private StaggerState _stagger;
    private DeadState _deadState;

    private NavMeshAgent _agent;
    private Transform _player;
    private PlayerVitals _playerVitals;
    private float _health;
    private int _patrolIndex;
    private float _hitFlashTimer;
    private bool _useAgent;
    private bool _aggroAnnounced;

    public bool IsDead => _fsm.Current == _deadState;
    public bool IsAggro => _fsm.Current == _roarAggro || _fsm.Current == _chargeOrSwipe || _fsm.Current == _stagger;
    public bool IsStaggered => _fsm.Current == _stagger;
    public string CurrentStateName => _fsm.Current != null ? _fsm.Current.GetType().Name : "None";

    private void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
        _health = maxHealth;

        _patrol = new PatrolState(this);
        _roarAggro = new RoarAggroState(this);
        _chargeOrSwipe = new ChargeOrSwipeState(this);
        _stagger = new StaggerState(this);
        _deadState = new DeadState(this);
    }

    private void Start()
    {
        var playerController = FindAnyObjectByType<FirstPersonController>();
        if (playerController != null)
        {
            _player = playerController.transform;
            _playerVitals = playerController.GetComponent<PlayerVitals>();
        }

        WarpToNavMesh();
        _fsm.SetState(_patrol);
    }

    private void Update()
    {
        if (IsDead)
            return;

        if (_hitFlashTimer > 0f)
        {
            _hitFlashTimer -= Time.deltaTime;
            if (_hitFlashTimer <= 0f && visualRoot != null)
                visualRoot.localScale = Vector3.one;
        }

        _fsm.Tick();
    }

    public void TakeDamage(float amount, Vector3 hitPoint, bool isExplosive = false)
    {
        if (IsDead || amount <= 0f)
            return;

        if (_fsm.Current == _patrol)
            _fsm.SetState(_roarAggro);

        float dealt = IsStaggered ? amount * 1.5f : amount;
        _health = Mathf.Max(0f, _health - dealt);
        _hitFlashTimer = 0.14f;
        if (visualRoot != null)
            visualRoot.localScale = new Vector3(1.06f, 0.94f, 1.06f);

        if (_health <= 0f)
        {
            _fsm.SetState(_deadState);
            return;
        }

        if (isExplosive)
        {
            _fsm.SetState(_stagger);
        }
        else if (bossHud != null)
        {
            bossHud.UpdateState(_health, maxHealth, IsStaggered ? "STAGGERED — BONUS DAMAGE!" : string.Empty);
        }
    }

    private void WarpToNavMesh()
    {
        if (_agent == null)
            return;

        if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 12f, NavMesh.AllAreas))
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
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 9f * Time.deltaTime);
    }

    private void SetVisualTint(Color emission)
    {
        if (tintRenderers == null)
            return;

        for (int i = 0; i < tintRenderers.Length; i++)
        {
            if (tintRenderers[i] == null)
                continue;
            Material mat = tintRenderers[i].material;
            if (emission.maxColorComponent > 0.01f)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission);
            }
            else
            {
                mat.SetColor("_EmissionColor", Color.black);
            }
        }
    }

    private sealed class PatrolState : AIState
    {
        private readonly MutilatedBearBossAI _boss;
        private float _stuck;

        public PatrolState(MutilatedBearBossAI boss) { _boss = boss; }

        public override void Tick()
        {
            if (_boss.PlayerDistance() <= _boss.aggroRadius)
            {
                _boss._fsm.SetState(_boss._roarAggro);
                return;
            }

            if (_boss.patrolPoints == null || _boss.patrolPoints.Length == 0)
            {
                _boss.StopMoving();
                return;
            }

            Transform pt = _boss.patrolPoints[_boss._patrolIndex % _boss.patrolPoints.Length];
            Vector3 goal = pt != null ? pt.position : _boss.transform.position;
            _boss.MoveToward(goal, _boss.patrolSpeed);

            Vector3 a = _boss.transform.position;
            Vector3 b = goal;
            a.y = 0f;
            b.y = 0f;
            if (Vector3.Distance(a, b) <= 1.8f || _stuck > 7f)
            {
                _boss._patrolIndex = (_boss._patrolIndex + 1) % _boss.patrolPoints.Length;
                _stuck = 0f;
            }
            else
            {
                _stuck += Time.deltaTime;
            }
        }
    }

    private sealed class RoarAggroState : AIState
    {
        private readonly MutilatedBearBossAI _boss;
        private float _timer;

        public RoarAggroState(MutilatedBearBossAI boss) { _boss = boss; }

        public override void Enter()
        {
            _timer = 0f;
            _boss.StopMoving();
            if (_boss.sfx != null)
                _boss.sfx.PlayBearRoar();
            if (_boss.bossHud != null)
                _boss.bossHud.Show("MUTILATED BEAR", _boss._health, _boss.maxHealth);
            if (!_boss._aggroAnnounced)
            {
                _boss._aggroAnnounced = true;
                _boss.onAggroStarted?.Invoke();
            }
        }

        public override void Tick()
        {
            if (_boss._player != null)
                _boss.FacePoint(_boss._player.position);

            _timer += Time.deltaTime;
            if (_timer >= 0.9f)
                _boss._fsm.SetState(_boss._chargeOrSwipe);
        }
    }

    private sealed class ChargeOrSwipeState : AIState
    {
        private readonly MutilatedBearBossAI _boss;
        private float _swipeTimer;
        private float _chargeCooldown = 2.4f;
        private float _chargeActive;

        public ChargeOrSwipeState(MutilatedBearBossAI boss) { _boss = boss; }

        public override void Enter()
        {
            _swipeTimer = 0.25f;
            _chargeCooldown = 1.6f;
            _chargeActive = 0f;
            if (_boss.bossHud != null)
                _boss.bossHud.UpdateState(_boss._health, _boss.maxHealth, "THROW GRENADES TO STAGGER");
        }

        public override void Tick()
        {
            if (_boss._player == null)
                return;

            float dist = _boss.PlayerDistance();
            if (_swipeTimer > 0f)
                _swipeTimer -= Time.deltaTime;

            if (dist <= _boss.swipeRange)
            {
                _boss.StopMoving();
                _boss.FacePoint(_boss._player.position);
                if (_swipeTimer <= 0f)
                {
                    _swipeTimer = _boss.swipeCooldown;
                    if (_boss.sfx != null)
                        _boss.sfx.PlayBearRoar();
                    if (_boss._playerVitals != null)
                        _boss._playerVitals.TakeDamage(_boss.swipeDamage);
                }

                return;
            }

            if (_chargeActive > 0f)
            {
                _chargeActive -= Time.deltaTime;
                _boss.MoveToward(_boss._player.position, _boss.chargeSpeed);
                return;
            }

            _chargeCooldown -= Time.deltaTime;
            if (_chargeCooldown <= 0f && dist > 6f)
            {
                _chargeActive = 1.15f;
                _chargeCooldown = 3.8f;
                if (_boss.sfx != null)
                    _boss.sfx.PlayBearRoar();
                _boss.MoveToward(_boss._player.position, _boss.chargeSpeed);
                return;
            }

            _boss.MoveToward(_boss._player.position, _boss.chaseSpeed);
        }
    }

    private sealed class StaggerState : AIState
    {
        private readonly MutilatedBearBossAI _boss;
        private float _timer;

        public StaggerState(MutilatedBearBossAI boss) { _boss = boss; }

        public override void Enter()
        {
            _timer = _boss.staggerDuration;
            _boss.StopMoving();
            _boss.SetVisualTint(new Color(0.8f, 0.35f, 0.05f));
            if (_boss.sfx != null)
                _boss.sfx.PlayBearStagger();
            if (_boss.bossHud != null)
                _boss.bossHud.UpdateState(_boss._health, _boss.maxHealth, "STAGGERED — BONUS DAMAGE!");
        }

        public override void Tick()
        {
            _timer -= Time.deltaTime;
            if (_timer <= 0f)
                _boss._fsm.SetState(_boss._chargeOrSwipe);
        }

        public override void Exit()
        {
            _boss.SetVisualTint(Color.black);
        }
    }

    private sealed class DeadState : AIState
    {
        private readonly MutilatedBearBossAI _boss;

        public DeadState(MutilatedBearBossAI boss) { _boss = boss; }

        public override void Enter()
        {
            _boss.StopMoving();
            _boss.SetVisualTint(Color.black);
            if (_boss._agent != null)
                _boss._agent.enabled = false;

            var cols = _boss.GetComponentsInChildren<Collider>();
            for (int i = 0; i < cols.Length; i++)
                cols[i].enabled = false;

            if (_boss.visualRoot != null)
            {
                _boss.visualRoot.localScale = Vector3.one;
                _boss.visualRoot.localRotation = Quaternion.Euler(0f, 0f, 86f);
                _boss.visualRoot.localPosition = new Vector3(0f, 0.45f, 0f);
            }

            if (_boss.bossHud != null)
                _boss.bossHud.Hide();
            if (_boss.sfx != null)
                _boss.sfx.PlayBearRoar();

            _boss.onBossDefeated?.Invoke();
        }
    }
}
