using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
public class GrenadeProjectile : MonoBehaviour
{
    private float _fuseRemaining = 1.6f;
    private float _radius = 7.5f;
    private float _damage = 140f;
    private float _armedTimer;
    private SimpleSfxPlayer _sfx;
    private Material _particleMat;
    private Transform _ownerRoot;
    private bool _initialized;
    private bool _detonated;

    public void Initialize(float fuseSeconds, float radius, float damage, SimpleSfxPlayer sfx, Material particleMat, Transform ownerRoot)
    {
        _fuseRemaining = Mathf.Max(0.25f, fuseSeconds);
        _radius = Mathf.Max(1f, radius);
        _damage = damage;
        _sfx = sfx;
        _particleMat = particleMat;
        _ownerRoot = ownerRoot;
        _armedTimer = 0f;
        _initialized = true;

        if (_ownerRoot != null)
        {
            var myCol = GetComponent<Collider>();
            var ownerCols = _ownerRoot.GetComponentsInChildren<Collider>();
            for (int i = 0; i < ownerCols.Length; i++)
            {
                if (myCol != null && ownerCols[i] != null)
                    Physics.IgnoreCollision(myCol, ownerCols[i], true);
            }
        }
    }

    private void Update()
    {
        if (!_initialized || _detonated)
            return;

        _armedTimer += Time.deltaTime;
        _fuseRemaining -= Time.deltaTime;
        if (_fuseRemaining <= 0f)
            Detonate();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!_initialized || _detonated || _armedTimer < 0.12f)
            return;
        if (collision.collider == null)
            return;
        if (_ownerRoot != null && collision.collider.transform.IsChildOf(_ownerRoot))
            return;

        var dmg = collision.collider.GetComponentInParent<IDamageable>();
        if (dmg != null && !dmg.IsDead)
            Detonate();
    }

    private void Detonate()
    {
        if (_detonated)
            return;
        _detonated = true;

        Vector3 center = transform.position;
        if (_sfx != null)
            _sfx.PlayGrenadeExplosion();

        SpawnBurst(center);

        Collider[] hits = Physics.OverlapSphere(center, _radius, ~0, QueryTriggerInteraction.Collide);
        var damaged = new HashSet<IDamageable>();
        for (int i = 0; i < hits.Length; i++)
        {
            Collider col = hits[i];
            if (col == null)
                continue;
            if (_ownerRoot != null && col.transform.IsChildOf(_ownerRoot))
                continue;

            var dmg = col.GetComponentInParent<IDamageable>();
            if (dmg == null || dmg.IsDead || !damaged.Add(dmg))
                continue;

            dmg.TakeDamage(_damage, center, true);
        }

        Destroy(gameObject);
    }

    private void SpawnBurst(Vector3 center)
    {
        var fx = new GameObject("GrenadeExplosionFX");
        fx.transform.position = center + Vector3.up * 0.25f;

        var light = fx.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.58f, 0.2f);
        light.intensity = 10f;
        light.range = _radius * 1.8f;
        light.shadows = LightShadows.None;

        var ps = fx.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.playOnAwake = true;
        main.loop = false;
        main.duration = 0.4f;
        main.startLifetime = 0.55f;
        main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 11f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.65f);
        main.startColor = new Color(1f, 0.48f, 0.12f, 0.95f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 60;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 45) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.4f;

        var renderer = fx.GetComponent<ParticleSystemRenderer>();
        if (_particleMat != null)
            renderer.sharedMaterial = _particleMat;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;

        ps.Play();
        Destroy(fx, 1.2f);
    }
}
