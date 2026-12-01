using StarterAssets;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class ForestAnimalAI : MonoBehaviour
{
    [SerializeField] private Transform[] waypoints;
    [SerializeField] private float huntRange = 3.5f;
    [SerializeField] private float alertRadius = 12f;
    [SerializeField] private float safeRadius = 18f;
    [SerializeField] private float wanderSpeed = 1.5f;
    [SerializeField] private float fleeSpeed = 6.2f;
    [SerializeField] private GameObject rawMeat;
    [SerializeField] private TMP_Text huntPrompt;
    [SerializeField] private SimpleSfxPlayer sfx;

    public UnityEvent onAnimalHunted;

    private readonly EnemyStateMachine _fsm = new EnemyStateMachine();
    private WanderState _wander;
    private FleeState _flee;
    private DeadState _deadState;
    private NavMeshAgent _agent;
    private Transform _player;
    private StarterAssetsInputs _playerInputs;
    private Terrain _terrain;
    private bool _useAgent;
    private int _waypointIndex;
    private float _speed = 1.5f;

    private void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
        _terrain = Terrain.activeTerrain;
        _wander = new WanderState(this);
        _flee = new FleeState(this);
        _deadState = new DeadState(this);
    }

    private void Start()
    {
        var playerController = FindAnyObjectByType<FirstPersonController>();
        if (playerController != null)
        {
            _player = playerController.transform;
            _playerInputs = playerController.GetComponent<StarterAssetsInputs>();
        }

        if (rawMeat != null)
            rawMeat.SetActive(false);

        TryEnableAgent();
        _fsm.SetState(_wander);
    }

    private void Update()
    {
        _fsm.Tick();
        UpdatePrompt();
        TryHunt();
    }

    public bool IsDead => _fsm.Current == _deadState;

    private void TryEnableAgent()
    {
        if (_agent == null)
            return;

        Vector3 probe = transform.position;
        if (NavMesh.SamplePosition(probe, out NavMeshHit hit, 8f, NavMesh.AllAreas))
        {
            _agent.Warp(hit.position);
            _useAgent = _agent.isOnNavMesh;
        }
    }

    private void UpdatePrompt()
    {
        if (huntPrompt == null)
            return;

        bool show = !IsDead && PlayerDistance() <= huntRange && !Act1FlowManager.BlocksGameplay && !Act1FlowManager.IsReading && !Act1FlowManager.MapIsOpen;
        huntPrompt.enabled = show;
        if (show)
            huntPrompt.text = "Left Click or F to hunt";
    }

    private void TryHunt()
    {
        if (IsDead || Act1FlowManager.BlocksGameplay || Act1FlowManager.IsReading || Act1FlowManager.MapIsOpen)
            return;
        if (PlayerDistance() > huntRange)
            return;

        bool click = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        bool key = Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame;
        if (click || key)
            _fsm.SetState(_deadState);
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

    private bool PlayerNoisy()
    {
        if (_player == null || PlayerDistance() > alertRadius)
            return false;

        if (_playerInputs != null && _playerInputs.sprint)
            return true;

        var controller = _player.GetComponent<CharacterController>();
        if (controller == null)
            return false;

        Vector3 flat = controller.velocity;
        flat.y = 0f;
        return flat.magnitude >= 5.2f;
    }

    private void MoveToward(Vector3 world, float speed)
    {
        _speed = speed;
        if (_useAgent && _agent != null && _agent.isOnNavMesh)
        {
            _agent.isStopped = false;
            _agent.speed = speed;
            _agent.SetDestination(world);
            return;
        }

        Vector3 pos = transform.position;
        Vector3 target = new Vector3(world.x, pos.y, world.z);
        Vector3 next = Vector3.MoveTowards(pos, target, speed * Time.deltaTime);
        next.y = SampleHeight(next);
        transform.position = next;

        Vector3 dir = target - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 8f * Time.deltaTime);
    }

    private float SampleHeight(Vector3 world)
    {
        if (_terrain == null)
            _terrain = Terrain.activeTerrain;
        if (_terrain == null)
            return transform.position.y;

        return _terrain.SampleHeight(world) + _terrain.transform.position.y;
    }

    private Vector3 CurrentWaypoint()
    {
        if (waypoints == null || waypoints.Length == 0)
        {
            Vector2 ring = Random.insideUnitCircle * 8f;
            return transform.position + new Vector3(ring.x, 0f, ring.y);
        }

        Transform point = waypoints[_waypointIndex % waypoints.Length];
        return point != null ? point.position : transform.position;
    }

    private void AdvanceWaypoint()
    {
        if (waypoints == null || waypoints.Length == 0)
            return;
        _waypointIndex = (_waypointIndex + 1) % waypoints.Length;
    }

    private sealed class WanderState : AIState
    {
        private readonly ForestAnimalAI _ai;
        private float _stuck;

        public WanderState(ForestAnimalAI ai) { _ai = ai; }

        public override void Tick()
        {
            if (_ai.PlayerNoisy())
            {
                _ai._fsm.SetState(_ai._flee);
                return;
            }

            Vector3 goal = _ai.CurrentWaypoint();
            _ai.MoveToward(goal, _ai.wanderSpeed);
            Vector3 flatGoal = goal;
            Vector3 flatPos = _ai.transform.position;
            flatGoal.y = 0f;
            flatPos.y = 0f;
            if (Vector3.Distance(flatPos, flatGoal) < 1.4f)
            {
                _ai.AdvanceWaypoint();
                _stuck = 0f;
            }
            else
            {
                _stuck += Time.deltaTime;
                if (_stuck > 8f)
                {
                    _ai.AdvanceWaypoint();
                    _stuck = 0f;
                }
            }
        }
    }

    private sealed class FleeState : AIState
    {
        private readonly ForestAnimalAI _ai;
        private float _timer;
        private Vector3 _goal;

        public FleeState(ForestAnimalAI ai) { _ai = ai; }

        public override void Enter()
        {
            _timer = 0f;
            PickGoal();
        }

        public override void Tick()
        {
            _timer += Time.deltaTime;
            if (_ai.PlayerNoisy())
                PickGoal();

            _ai.MoveToward(_goal, _ai.fleeSpeed);
            bool far = _ai.PlayerDistance() >= _ai.safeRadius;
            if ((far && _timer > 1.5f) || _timer > 7f)
                _ai._fsm.SetState(_ai._wander);
        }

        private void PickGoal()
        {
            Vector3 away = _ai.transform.position - (_ai._player != null ? _ai._player.position : Vector3.zero);
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f)
                away = _ai.transform.forward;
            _goal = _ai.transform.position + away.normalized * 14f;
            _goal.y = _ai.SampleHeight(_goal);
        }
    }

    private sealed class DeadState : AIState
    {
        private readonly ForestAnimalAI _ai;

        public DeadState(ForestAnimalAI ai) { _ai = ai; }

        public override void Enter()
        {
            if (_ai._agent != null)
            {
                if (_ai._agent.isOnNavMesh)
                    _ai._agent.isStopped = true;
                _ai._agent.enabled = false;
            }

            var body = _ai.GetComponent<Collider>();
            if (body != null)
                body.enabled = false;

            if (_ai.rawMeat != null)
            {
                _ai.rawMeat.transform.SetParent(null, true);
                _ai.rawMeat.SetActive(true);
            }

            if (_ai.huntPrompt != null)
            {
                _ai.huntPrompt.text = string.Empty;
                _ai.huntPrompt.enabled = false;
            }

            if (_ai.sfx != null)
                _ai.sfx.PlayHunt();

            _ai.onAnimalHunted?.Invoke();
        }
    }
}
