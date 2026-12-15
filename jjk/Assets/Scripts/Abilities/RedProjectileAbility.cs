using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Cursed Technique Reversal: Red.
/// Fires a repulsive red projectile that detonates on impact or max range,
/// creating a shockwave, camera shake, pushback, and distance-falloff damage.
/// </summary>
public class RedProjectileAbility : MonoBehaviour
{
    [Header("Red Settings")]
    [SerializeField] private float speed = 22f;
    [SerializeField] private float maxLifetime = 1.6f;
    [SerializeField] private float hitCheckRadius = 0.75f;
    [SerializeField] private float explosionRadius = 6.0f;
    [SerializeField] private float maxDamage = 25f;
    [SerializeField] private float minDamage = 8f;
    [SerializeField] private float knockbackDistance = 2.4f;
    [SerializeField] private Material shockwaveMaterial;
    [SerializeField] private LayerMask targetLayers = ~0;

    private GameObject _owner;
    private Vector3 _dir;
    private float _explodeTime;
    private bool _hasExploded;
    private AudioClip _explosionClip;
    private ThirdPersonCamera _cam;

    private readonly Collider[] _buffer = new Collider[16];
    private readonly HashSet<CharacterHealth> _hitTargets = new HashSet<CharacterHealth>();

    public void Initialize(GameObject owner, Vector3 direction, float overrideMaxDamage, AudioClip explosionClip, ThirdPersonCamera cam)
    {
        _owner = owner;
        _dir = direction.normalized;
        if (overrideMaxDamage > 0f) maxDamage = overrideMaxDamage;
        _explosionClip = explosionClip;
        _cam = cam;
        _explodeTime = Time.time + maxLifetime;
    }

    void Update()
    {
        if (_hasExploded) return;

        float step = speed * Time.deltaTime;
        transform.position += _dir * step;

        int hits = Physics.OverlapSphereNonAlloc(transform.position, hitCheckRadius, _buffer, targetLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < hits; i++)
        {
            Collider col = _buffer[i];
            if (col == null || IsOwner(col.transform)) continue;
            if (col.GetComponentInParent<CharacterHealth>() != null || col.GetComponent<Terrain>() == null)
            {
                Explode();
                return;
            }
        }

        if (Time.time >= _explodeTime)
        {
            Explode();
        }
    }

    private void Explode()
    {
        if (_hasExploded) return;
        _hasExploded = true;

        if (_explosionClip != null)
        {
            AudioSource.PlayClipAtPoint(_explosionClip, transform.position, 0.9f);
        }

        _cam?.AddShake(0.32f, 0.35f);
        SpawnShockwave(transform.position);

        int count = Physics.OverlapSphereNonAlloc(transform.position, explosionRadius, _buffer, targetLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Collider col = _buffer[i];
            if (col == null || IsOwner(col.transform)) continue;

            CharacterHealth health = col.GetComponentInParent<CharacterHealth>();
            if (health == null || health.IsDefeated || !_hitTargets.Add(health)) continue;

            float dist = Vector3.Distance(transform.position, health.transform.position);
            float t = 1f - Mathf.Clamp01(dist / Mathf.Max(0.1f, explosionRadius));
            float dmg = Mathf.Round(Mathf.Lerp(minDamage, maxDamage, t));

            health.TakeDamage(dmg);

            Vector3 pushDir = health.transform.position - transform.position;
            pushDir.y = 0f;
            if (pushDir.sqrMagnitude < 0.001f) pushDir = _dir;

            CombatFeedback fb = health.GetComponent<CombatFeedback>();
            fb?.ApplyHitFeedback(pushDir.normalized, knockbackDistance * Mathf.Max(0.4f, t), col.ClosestPoint(transform.position));
        }

        Destroy(gameObject);
    }

    private void SpawnShockwave(Vector3 center)
    {
        GameObject wave = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        wave.name = "RedShockwaveFX";
        wave.transform.position = center;
        wave.transform.localScale = Vector3.one * 0.5f;

        Collider col = wave.GetComponent<Collider>();
        if (col != null) Destroy(col);

        Renderer rend = wave.GetComponent<Renderer>();
        if (rend != null && shockwaveMaterial != null)
        {
            rend.sharedMaterial = shockwaveMaterial;
        }

        wave.AddComponent<AutoExpandFade>().Init(0.32f, 0.5f, explosionRadius * 1.4f);
    }

    private bool IsOwner(Transform t)
    {
        return _owner != null && (t == _owner.transform || t.IsChildOf(_owner.transform));
    }
}

public class AutoExpandFade : MonoBehaviour
{
    private float _duration;
    private float _startScale;
    private float _endScale;
    private float _elapsed;

    public void Init(float duration, float startScale, float endScale)
    {
        _duration = Mathf.Max(0.05f, duration);
        _startScale = startScale;
        _endScale = endScale;
    }

    void Update()
    {
        _elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(_elapsed / _duration);
        transform.localScale = Vector3.one * Mathf.Lerp(_startScale, _endScale, t);
        if (t >= 1f) Destroy(gameObject);
    }
}
