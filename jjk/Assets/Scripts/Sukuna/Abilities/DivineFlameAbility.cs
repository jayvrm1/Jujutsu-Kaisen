using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Sukuna's Divine Flame (Fuga): launches a powerful flame projectile
/// that explodes on impact with AoE damage, ground shockwave, knockback, and camera shake.
/// </summary>
public class DivineFlameAbility : MonoBehaviour
{
    [SerializeField] private float speed = 20f;
    [SerializeField] private float maxLifetime = 2.0f;
    [SerializeField] private float hitCheckRadius = 0.85f;
    [SerializeField] private float explosionRadius = 6.5f;
    [SerializeField] private float maxDamage = 30f;
    [SerializeField] private float minDamage = 10f;
    [SerializeField] private float knockbackDistance = 2.5f;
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
        Vector3 prevPos = transform.position;
        transform.position += _dir * step;
        transform.Rotate(Vector3.one, 180f * Time.deltaTime, Space.Self);

        RaycastHit[] hits = Physics.SphereCastAll(prevPos, hitCheckRadius, _dir, step, targetLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < hits.Length; i++)
        {
            Collider col = hits[i].collider;
            if (col == null || IsOwner(col.transform)) continue;
            if (col.GetComponentInParent<CharacterHealth>() != null ||
                (col.GetComponent<Terrain>() == null && col.bounds.size.y > 1.5f))
            {
                transform.position = hits[i].point != Vector3.zero ? hits[i].point : transform.position;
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
            AudioSource.PlayClipAtPoint(_explosionClip, transform.position, 0.95f);
        }

        _cam?.AddShake(0.38f, 0.42f);
        SpawnGroundShockwave(transform.position);

        int count = Physics.OverlapSphereNonAlloc(transform.position, explosionRadius, _buffer, targetLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Collider col = _buffer[i];
            if (col == null || IsOwner(col.transform)) continue;

            CharacterHealth health = col.GetComponentInParent<CharacterHealth>();
            if (health == null || health.IsDefeated || !_hitTargets.Add(health)) continue;

            Vector3 hitPoint = col.ClosestPoint(transform.position);
            InfinityShield inf = health.GetComponent<InfinityShield>();
            if (inf != null && inf.IsActive)
            {
                inf.SpawnDeflectEffect(hitPoint);
                continue;
            }

            float dist = Vector3.Distance(transform.position, health.transform.position);
            float t = 1f - Mathf.Clamp01(dist / Mathf.Max(0.1f, explosionRadius));
            float dmg = Mathf.Round(Mathf.Lerp(minDamage, maxDamage, t));

            health.TakeDamage(dmg);

            Vector3 pushDir = health.transform.position - transform.position;
            pushDir.y = 0f;
            if (pushDir.sqrMagnitude < 0.001f) pushDir = _dir;

            CombatFeedback fb = health.GetComponent<CombatFeedback>();
            fb?.ApplyHitFeedback(pushDir.normalized, knockbackDistance * Mathf.Max(0.4f, t), hitPoint);
        }

        Destroy(gameObject);
    }

    private void SpawnGroundShockwave(Vector3 center)
    {
        GameObject wave = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        wave.name = "FugaShockwaveFX";
        wave.transform.position = new Vector3(center.x, center.y - 0.6f, center.z);
        wave.transform.localScale = new Vector3(1.0f, 0.08f, 1.0f);

        Collider col = wave.GetComponent<Collider>();
        if (col != null) Destroy(col);

        Renderer rend = wave.GetComponent<Renderer>();
        if (rend != null && shockwaveMaterial != null)
        {
            rend.sharedMaterial = shockwaveMaterial;
        }

        wave.AddComponent<AutoExpandFade>().Init(0.38f, 1.0f, explosionRadius * 1.6f);
    }

    private bool IsOwner(Transform t)
    {
        return _owner != null && (t == _owner.transform || t.IsChildOf(_owner.transform));
    }
}
