using UnityEngine;

public class CrossbowBolt : MonoBehaviour
{
    private readonly RaycastHit[] _hitBuffer = new RaycastHit[16];
    private Vector3 _velocity;
    private float _damage;
    private Transform _ownerRoot;
    private float _lifeRemaining = 4f;
    private bool _launched;

    public void InitializePool()
    {
        _launched = false;
        _lifeRemaining = 4f;
    }

    public void Launch(Vector3 direction, float speed, float damage, Transform ownerRoot)
    {
        _velocity = direction.normalized * speed;
        _damage = damage;
        _ownerRoot = ownerRoot;
        _lifeRemaining = 4f;
        _launched = true;
        if (direction.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(direction.normalized);
    }

    private void Update()
    {
        if (!_launched)
            return;

        _lifeRemaining -= Time.deltaTime;
        if (_lifeRemaining <= 0f)
        {
            ReturnToPool();
            return;
        }

        Vector3 start = transform.position;
        Vector3 step = _velocity * Time.deltaTime;
        float dist = step.magnitude;

        if (dist > 0.0001f)
        {
            int hitCount = Physics.RaycastNonAlloc(start, step / dist, _hitBuffer, dist, ~0, QueryTriggerInteraction.Ignore);
            float nearestDist = float.MaxValue;
            RaycastHit nearestHit = default;
            bool found = false;

            for (int i = 0; i < hitCount; i++)
            {
                Collider col = _hitBuffer[i].collider;
                if (col == null)
                    continue;
                if (_ownerRoot != null && col.transform.IsChildOf(_ownerRoot))
                    continue;
                if (_hitBuffer[i].distance < nearestDist)
                {
                    nearestDist = _hitBuffer[i].distance;
                    nearestHit = _hitBuffer[i];
                    found = true;
                }
            }

            if (found)
            {
                var dmg = nearestHit.collider.GetComponentInParent<IDamageable>();
                if (dmg != null && !dmg.IsDead)
                {
                    dmg.TakeDamage(_damage, nearestHit.point, false);
                    ReturnToPool();
                    return;
                }

                ReturnToPool();
                return;
            }
        }

        transform.position = start + step;
        _velocity.y -= 4.5f * Time.deltaTime;
        if (_velocity.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.LookRotation(_velocity.normalized);
    }

    private void ReturnToPool()
    {
        _launched = false;
        gameObject.SetActive(false);
    }
}
