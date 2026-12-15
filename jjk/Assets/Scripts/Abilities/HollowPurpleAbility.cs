using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Imaginary Technique: Hollow Purple.
/// Fires a massive purple projectile with trail, distortion, glowing particles,
/// path damage, and a large impact explosion with strong camera shake.
/// </summary>
public class HollowPurpleAbility : MonoBehaviour
{
    [Header("Hollow Purple Settings")]
    [SerializeField] private float speed = 26f;
    [SerializeField] private float maxLifetime = 2.0f;
    [SerializeField] private float pathRadius = 1.8f;
    [SerializeField] private float pathDamage = 15f;
    [SerializeField] private float impactRadius = 7.5f;
    [SerializeField] private float impactDamage = 40f;
    [SerializeField] private float knockbackDistance = 3.0f;
    [SerializeField] private Material explosionMaterial;
    [SerializeField] private LayerMask targetLayers = ~0;

    private GameObject _owner;
    private Vector3 _dir;
    private float _endTime;
    private bool _hasImpacted;
    private AudioClip _impactClip;
    private ThirdPersonCamera _cam;

    private readonly Collider[] _buffer = new Collider[16];
    private readonly HashSet<CharacterHealth> _pathDamaged = new HashSet<CharacterHealth>();
    private readonly HashSet<CharacterHealth> _impactDamaged = new HashSet<CharacterHealth>();

    public void Initialize(GameObject owner, Vector3 direction, float overridePathDamage, float overrideImpactDamage, AudioClip impactClip, ThirdPersonCamera cam)
    {
        _owner = owner;
        _dir = direction.normalized;
        if (overridePathDamage > 0f) pathDamage = overridePathDamage;
        if (overrideImpactDamage > 0f) impactDamage = overrideImpactDamage;
        _impactClip = impactClip;
        _cam = cam;
        _endTime = Time.time + maxLifetime;

        _cam?.AddShake(0.25f, 0.3f);
    }

    void Update()
    {
        if (_hasImpacted) return;

        transform.position += _dir * (speed * Time.deltaTime);
        transform.Rotate(Vector3.forward, 360f * Time.deltaTime, Space.Self);

        int hits = Physics.OverlapSphereNonAlloc(transform.position, pathRadius, _buffer, targetLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < hits; i++)
        {
            Collider col = _buffer[i];
            if (col == null || IsOwner(col.transform)) continue;

            CharacterHealth health = col.GetComponentInParent<CharacterHealth>();
            if (health != null && !health.IsDefeated && _pathDamaged.Add(health))
            {
                health.TakeDamage(pathDamage);
                CombatFeedback fb = health.GetComponent<CombatFeedback>();
                fb?.ApplyHitFeedback(_dir, knockbackDistance * 0.5f, col.ClosestPoint(transform.position));
                ImpactExplosion();
                return;
            }
            else if (health == null && col.GetComponent<Terrain>() == null)
            {
                ImpactExplosion();
                return;
            }
        }

        if (Time.time >= _endTime)
        {
            ImpactExplosion();
        }
    }

    private void ImpactExplosion()
    {
        if (_hasImpacted) return;
        _hasImpacted = true;

        if (_impactClip != null)
        {
            AudioSource.PlayClipAtPoint(_impactClip, transform.position, 1.0f);
        }

        _cam?.AddShake(0.50f, 0.55f);
        SpawnExplosionVFX(transform.position);

        int count = Physics.OverlapSphereNonAlloc(transform.position, impactRadius, _buffer, targetLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Collider col = _buffer[i];
            if (col == null || IsOwner(col.transform)) continue;

            CharacterHealth health = col.GetComponentInParent<CharacterHealth>();
            if (health == null || health.IsDefeated || !_impactDamaged.Add(health)) continue;

            health.TakeDamage(impactDamage);

            Vector3 pushDir = health.transform.position - transform.position;
            pushDir.y = 0f;
            if (pushDir.sqrMagnitude < 0.001f) pushDir = _dir;

            CombatFeedback fb = health.GetComponent<CombatFeedback>();
            fb?.ApplyHitFeedback(pushDir.normalized, knockbackDistance, col.ClosestPoint(transform.position));
        }

        Destroy(gameObject);
    }

    private void SpawnExplosionVFX(Vector3 center)
    {
        GameObject blast = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        blast.name = "HollowPurpleExplosionFX";
        blast.transform.position = center;
        blast.transform.localScale = Vector3.one * 1.2f;

        Collider col = blast.GetComponent<Collider>();
        if (col != null) Destroy(col);

        Renderer rend = blast.GetComponent<Renderer>();
        if (rend != null && explosionMaterial != null)
        {
            rend.sharedMaterial = explosionMaterial;
        }

        blast.AddComponent<AutoExpandFade>().Init(0.45f, 1.2f, impactRadius * 1.7f);
    }

    private bool IsOwner(Transform t)
    {
        return _owner != null && (t == _owner.transform || t.IsChildOf(_owner.transform));
    }
}
