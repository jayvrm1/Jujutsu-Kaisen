using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Sukuna's Dismantle: fast ranged slashing wave with red trail,
/// single-hit-per-slash deduplication, Infinity check, and object pooling support.
/// </summary>
public class DismantleSlashAbility : MonoBehaviour
{
    [SerializeField] private float speed = 34f;
    [SerializeField] private float maxRange = 24f;
    [SerializeField] private float hitRadius = 0.75f;
    [SerializeField] private float damage = 12f;
    [SerializeField] private LayerMask targetLayers = ~0;

    private GameObject _owner;
    private GameObject _sourcePrefab;
    private Vector3 _dir;
    private float _traveled;
    private ThirdPersonCamera _cam;
    private bool _finished;

    private readonly Collider[] _buffer = new Collider[12];
    private readonly HashSet<CharacterHealth> _hitTargets = new HashSet<CharacterHealth>();

    public void Initialize(GameObject owner, GameObject sourcePrefab, Vector3 direction, float overrideDamage, ThirdPersonCamera cam)
    {
        _owner = owner;
        _sourcePrefab = sourcePrefab;
        _dir = direction.normalized;
        if (overrideDamage > 0f) damage = overrideDamage;
        _cam = cam;
        _traveled = 0f;
        _finished = false;
        _hitTargets.Clear();
    }

    void Update()
    {
        if (_finished) return;

        float step = speed * Time.deltaTime;
        Vector3 prevPos = transform.position;
        transform.position += _dir * step;
        _traveled += step;

        RaycastHit[] hits = Physics.SphereCastAll(prevPos, hitRadius, _dir, step, targetLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < hits.Length; i++)
        {
            Collider col = hits[i].collider;
            if (col == null || IsOwner(col.transform)) continue;

            CharacterHealth health = col.GetComponentInParent<CharacterHealth>();
            if (health != null)
            {
                if (health.IsDefeated || !_hitTargets.Add(health)) continue;

                Vector3 hitPoint = hits[i].point != Vector3.zero ? hits[i].point : col.ClosestPoint(transform.position);
                InfinityShield inf = health.GetComponent<InfinityShield>();
                if (inf != null && inf.IsActive)
                {
                    inf.SpawnDeflectEffect(hitPoint);
                    Finish();
                    return;
                }

                health.TakeDamage(damage);
                _cam?.AddShake(0.14f, 0.16f);
                SukunaVfxPool.Instance?.SpawnSlashBurst(hitPoint, Quaternion.Euler(0f, Random.Range(0f, 180f), Random.Range(-35f, 35f)), 1.1f);
                CombatFeedback fb = health.GetComponent<CombatFeedback>();
                fb?.ApplyHitFeedback(_dir, 0.45f, hitPoint);
                Finish();
                return;
            }
            else if (col.GetComponent<Terrain>() == null && col.bounds.size.y > 1.5f)
            {
                SukunaVfxPool.Instance?.SpawnSlashBurst(transform.position, transform.rotation, 0.9f);
                Finish();
                return;
            }
        }

        if (_traveled >= maxRange)
        {
            Finish();
        }
    }

    private void Finish()
    {
        _finished = true;
        if (SukunaVfxPool.Instance != null && _sourcePrefab != null)
        {
            SukunaVfxPool.Instance.ReturnToPool(_sourcePrefab, gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private bool IsOwner(Transform t)
    {
        return _owner != null && (t == _owner.transform || t.IsChildOf(_owner.transform));
    }
}
