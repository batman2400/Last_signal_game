using UnityEngine;

public sealed class BoarVisualAnimationDriver : MonoBehaviour
{
    public enum Motion { Idle, Walk, Run, Death }

    private static readonly int IdleHash = Animator.StringToHash("Base Layer.Idle");
    private static readonly int WalkHash = Animator.StringToHash("Base Layer.Walk");
    private static readonly int RunHash = Animator.StringToHash("Base Layer.Run");
    private static readonly int DeathHash = Animator.StringToHash("Base Layer.Death");

    private BoarAI _boar;
    private Animator _animator;
    private Transform _fallPivot;
    private Vector3 _lastPosition;
    private Vector3 _basePivotPosition;
    private Quaternion _standingRotation;
    private Motion _lastMotion = (Motion)(-1);
    private bool _hasController;

    public void Configure(BoarAI boar, Animator animator, Transform fallPivot, bool hasController)
    {
        _boar = boar;
        _animator = animator;
        _fallPivot = fallPivot;
        _hasController = hasController && animator != null && animator.runtimeAnimatorController != null;
        _lastPosition = transform.position;
        _basePivotPosition = fallPivot != null ? fallPivot.localPosition : Vector3.zero;
        _standingRotation = fallPivot != null ? fallPivot.localRotation : Quaternion.identity;
    }

    private void Awake()
    {
        if (_boar == null) _boar = GetComponent<BoarAI>();
        if (_animator == null) _animator = GetComponentInChildren<Animator>(true);
        if (_fallPivot == null)
        {
            Transform found = transform.Find("BoarVisualPivot");
            if (found != null) _fallPivot = found;
        }
        if (_fallPivot != null) _basePivotPosition = _fallPivot.localPosition;
        if (_fallPivot != null) _standingRotation = _fallPivot.localRotation;
        _hasController = _animator != null && _animator.runtimeAnimatorController != null;
        _lastPosition = transform.position;
    }

    private void Update()
    {
        if (_boar == null || _fallPivot == null)
            return;

        Motion motion = _boar.IsDead ? Motion.Death
            : _boar.IsCharging ? Motion.Run
            : _boar.IsWalking || (transform.position - _lastPosition).sqrMagnitude > 0.000004f ? Motion.Walk
            : Motion.Idle;
        _lastPosition = transform.position;

        if (_hasController && motion != _lastMotion)
        {
            int stateHash = motion switch
            {
                Motion.Walk => WalkHash,
                Motion.Run => RunHash,
                Motion.Death => DeathHash,
                _ => IdleHash
            };
            _animator.CrossFade(stateHash, 0.16f, 0, 0f);
            _lastMotion = motion;
        }

        if (motion == Motion.Death)
        {
            Quaternion fallen = _standingRotation * Quaternion.AngleAxis(90f, Vector3.forward);
            _fallPivot.localRotation = Quaternion.RotateTowards(_fallPivot.localRotation, fallen, 110f * Time.deltaTime);
        }
        else if (!_hasController)
        {
            float bob = motion == Motion.Run ? 0.065f : motion == Motion.Walk ? 0.035f : 0f;
            Vector3 local = _basePivotPosition;
            local.y += Mathf.Sin(Time.time * (motion == Motion.Run ? 15f : 9f)) * bob;
            _fallPivot.localPosition = local;
            _fallPivot.localRotation = _standingRotation;
        }
    }
}
