using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Sukuna's World Cutting Slash: high-damage red-black spatial tear that travels along
/// a locked straight path after a long telegraph, allowing Gojo to dodge out of its path.
/// </summary>
public class WorldCuttingSlashAbility : MonoBehaviour
{
    [SerializeField] private float speed = 36f;
    [SerializeField] private float maxRange = 28f;
    [SerializeField] private Vector3 hitBoxHalfExtents = new Vector3(1.1f, 1.3f, 0.7f);
    [SerializeField] private float damage = 45f;
    [SerializeField] private float knockbackDistance = 2.6f;
    [SerializeField] private LayerMask targetLayers = ~0;

    private GameObject _owner;
    private Vector3 _dir;
    private float _traveled;
    private ThirdPersonCamera _cam;

    private readonly Collider[] _buffer = new Collider[12];
    private readonly HashSet<CharacterHealth> _hitTargets = new HashSet<CharacterHealth>();

    public void Initialize(GameObject owner, Vector3 lockedDirection, float overrideDamage, AudioClip slashClip, ThirdPersonCamera cam)
    {
        _owner = owner;
        _dir = lockedDirection.normalized;
        if (overrideDamage > 0f) damage = overrideDamage;
        _cam = cam;

        if (slashClip != null)
        {
            AudioSource.PlayClipAtPoint(slashClip, transform.position, 1.0f);
        }
        _cam?.AddShake(0.48f, 0.50f);
    }

    void Update()
    {
        float step = speed * Time.deltaTime;
        Vector3 prevPos = transform.position;
        transform.position += _dir * step;
        _traveled += step;

        RaycastHit[] hits = Physics.BoxCastAll(
            prevPos,
            hitBoxHalfExtents,
            _dir,
            transform.rotation,
            step,
            targetLayers,
            QueryTriggerInteraction.Ignore);

        for (int i = 0; i < hits.Length; i++)
        {
            Collider col = hits[i].collider;
            if (col == null || IsOwner(col.transform)) continue;

            CharacterHealth health = col.GetComponentInParent<CharacterHealth>();
            if (health == null || health.IsDefeated || !_hitTargets.Add(health)) continue;

            Vector3 hitPoint = hits[i].point != Vector3.zero ? hits[i].point : col.ClosestPoint(transform.position);
            health.TakeDamage(damage);

            SukunaVfxPool.Instance?.SpawnSlashBurst(hitPoint, transform.rotation, 2.2f);
            CombatFeedback fb = health.GetComponent<CombatFeedback>();
            fb?.ApplyHitFeedback(_dir, knockbackDistance, hitPoint);
        }

        if (_traveled >= maxRange)
        {
            Destroy(gameObject);
        }
    }

    private bool IsOwner(Transform t)
    {
        return _owner != null && (t == _owner.transform || t.IsChildOf(_owner.transform));
    }
}
