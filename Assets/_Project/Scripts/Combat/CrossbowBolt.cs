using UnityEngine;

public class CrossbowBolt : MonoBehaviour
{
    private Vector3 _velocity;
    private float _damage;
    private Transform _ownerRoot;
    private float _lifeRemaining = 4f;
    private bool _launched;
    private bool _stuck;

    public void Launch(Vector3 direction, float speed, float damage, Transform ownerRoot)
    {
        _velocity = direction.normalized * speed;
        _damage = damage;
        _ownerRoot = ownerRoot;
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
            Destroy(gameObject);
            return;
        }

        if (_stuck)
            return;

        Vector3 start = transform.position;
        Vector3 step = _velocity * Time.deltaTime;
        float dist = step.magnitude;

        if (dist > 0.0001f)
        {
            RaycastHit[] hits = Physics.RaycastAll(start, step / dist, dist, ~0, QueryTriggerInteraction.Ignore);
            float nearestDist = float.MaxValue;
            RaycastHit nearestHit = default;
            bool found = false;

            for (int i = 0; i < hits.Length; i++)
            {
                Collider col = hits[i].collider;
                if (col == null)
                    continue;
                if (_ownerRoot != null && col.transform.IsChildOf(_ownerRoot))
                    continue;
                if (hits[i].distance < nearestDist)
                {
                    nearestDist = hits[i].distance;
                    nearestHit = hits[i];
                    found = true;
                }
            }

            if (found)
            {
                var dmg = nearestHit.collider.GetComponentInParent<IDamageable>();
                if (dmg != null && !dmg.IsDead)
                {
                    dmg.TakeDamage(_damage, nearestHit.point, false);
                    Destroy(gameObject);
                    return;
                }

                transform.position = nearestHit.point;
                _stuck = true;
                _lifeRemaining = Mathf.Min(_lifeRemaining, 1.2f);
                return;
            }
        }

        transform.position = start + step;
        _velocity.y -= 4.5f * Time.deltaTime;
        if (_velocity.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.LookRotation(_velocity.normalized);
    }
}
