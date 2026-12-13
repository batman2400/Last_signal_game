using UnityEngine;

public sealed class StealthDetection : MonoBehaviour
{
    public enum DetectionState { Unaware, Suspicious, Alert }

    [SerializeField] private Transform eyePoint;
    [SerializeField, Range(15f, 180f)] private float viewAngle = 105f;
    [SerializeField] private float viewDistance = 20f;
    [SerializeField] private float hearingRadius = 8f;
    [SerializeField] private float suspiciousDuration = 3.5f;
    [SerializeField] private float alertMemory = 5f;
    [SerializeField] private LayerMask obstructionMask = ~0;
    [SerializeField] private float checkInterval = 0.2f;

    private Transform _player;
    private CharacterController _playerController;
    private StarterAssets.StarterAssetsInputs _playerInputs;
    private float _nextCheck;
    private float _lastStimulusTime = -100f;
    private float _suspicion;

    public DetectionState State { get; private set; } = DetectionState.Unaware;
    public bool IsUnaware => State == DetectionState.Unaware;

    private void Start()
    {
        var controller = FindAnyObjectByType<StarterAssets.FirstPersonController>();
        if (controller != null)
        {
            _player = controller.transform;
            _playerController = controller.GetComponent<CharacterController>();
            _playerInputs = controller.GetComponent<StarterAssets.StarterAssetsInputs>();
        }
        if (eyePoint == null)
            eyePoint = transform;
    }

    private void Update()
    {
        if (Time.time < _nextCheck)
            return;
        _nextCheck = Time.time + Mathf.Max(0.05f, checkInterval);
        EvaluateDetection();
    }

    private void EvaluateDetection()
    {
        if (_player == null)
        {
            SetState(DetectionState.Unaware);
            return;
        }

        Vector3 toPlayer = _player.position - eyePoint.position;
        float distance = toPlayer.magnitude;
        bool heard = distance <= hearingRadius && IsPlayerNoisy();
        bool seen = distance <= viewDistance && IsInView(toPlayer, distance) && HasLineOfSight(toPlayer, distance);
        if (seen || heard)
        {
            _lastStimulusTime = Time.time;
            _suspicion = Mathf.Min(1f, _suspicion + checkInterval * (seen ? 0.85f : 0.45f));
            SetState(_suspicion >= 0.8f ? DetectionState.Alert : DetectionState.Suspicious);
            return;
        }

        if (State == DetectionState.Alert && Time.time - _lastStimulusTime <= alertMemory)
            return;

        _suspicion = Mathf.Max(0f, _suspicion - checkInterval / Mathf.Max(0.1f, suspiciousDuration));
        SetState(_suspicion > 0.05f ? DetectionState.Suspicious : DetectionState.Unaware);
    }

    private bool IsPlayerNoisy()
    {
        if (_playerInputs != null && _playerInputs.sprint)
            return true;
        return _playerController != null && _playerController.velocity.sqrMagnitude > 25f;
    }

    private bool IsInView(Vector3 toPlayer, float distance)
    {
        if (distance <= 0.001f)
            return true;
        return Vector3.Angle(eyePoint.forward, toPlayer) <= viewAngle * 0.5f;
    }

    private bool HasLineOfSight(Vector3 toPlayer, float distance)
    {
        if (Physics.Raycast(eyePoint.position, toPlayer / distance, out RaycastHit hit, distance, obstructionMask, QueryTriggerInteraction.Ignore))
            return hit.transform == _player || hit.transform.IsChildOf(_player);
        return true;
    }

    private void SetState(DetectionState next)
    {
        State = next;
    }
}
