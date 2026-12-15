using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Cursed Technique Lapse: Blue.
/// Pulls nearby enemies toward the gravitational orb, creates blue distortion,
/// and applies damage once per enemy on activation.
/// </summary>
public class BlueOrbAbility : MonoBehaviour
{
    [Header("Blue Settings")]
    [SerializeField] private float moveSpeed = 12f;
    [SerializeField] private float travelDistance = 6f;
    [SerializeField] private float duration = 2.4f;
    [SerializeField] private float pullRadius = 7.5f;
    [SerializeField] private float pullStrength = 8.5f;
    [SerializeField] private float damage = 20f;
    [SerializeField] private LayerMask targetLayers = ~0;

    private GameObject _owner;
    private Vector3 _moveDir;
    private float _traveled;
    private float _endTime;
    private bool _isStationary;
    private ThirdPersonCamera _cam;
    private AudioSource _audio;

    private readonly HashSet<CharacterHealth> _damagedTargets = new HashSet<CharacterHealth>();
    private readonly Collider[] _buffer = new Collider[16];

    public void Initialize(GameObject owner, Vector3 direction, float overrideDamage, AudioClip activateClip, ThirdPersonCamera cam)
    {
        _owner = owner;
        _moveDir = direction.normalized;
        if (overrideDamage > 0f) damage = overrideDamage;
        _cam = cam;
        _endTime = Time.time + duration;

        _audio = GetComponent<AudioSource>();
        if (_audio == null) _audio = gameObject.AddComponent<AudioSource>();
        _audio.spatialBlend = 0.5f;
        if (activateClip != null) _audio.PlayOneShot(activateClip, 0.85f);

        _cam?.AddShake(0.18f, 0.25f);
        ApplyInitialBurstDamage();
    }

    void Update()
    {
        if (Time.time >= _endTime)
        {
            Destroy(gameObject);
            return;
        }

        if (!_isStationary)
        {
            float step = moveSpeed * Time.deltaTime;
            transform.position += _moveDir * step;
            _traveled += step;
            if (_traveled >= travelDistance)
            {
                _isStationary = true;
            }
        }

        transform.Rotate(Vector3.up, 240f * Time.deltaTime, Space.Self);
        PullNearbyEnemies();
    }

    private void ApplyInitialBurstDamage()
    {
        int count = Physics.OverlapSphereNonAlloc(transform.position, pullRadius, _buffer, targetLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Collider col = _buffer[i];
            if (col == null || IsOwner(col.transform)) continue;

            CharacterHealth health = col.GetComponentInParent<CharacterHealth>();
            if (health == null || health.IsDefeated || !_damagedTargets.Add(health)) continue;

            health.TakeDamage(damage);
            Vector3 pullDir = (transform.position - health.transform.position);
            pullDir.y = 0f;
            CombatFeedback fb = health.GetComponent<CombatFeedback>();
            fb?.ApplyHitFeedback(pullDir.normalized, 0.4f, col.ClosestPoint(transform.position));
        }
    }

    private void PullNearbyEnemies()
    {
        int count = Physics.OverlapSphereNonAlloc(transform.position, pullRadius, _buffer, targetLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Collider col = _buffer[i];
            if (col == null || IsOwner(col.transform)) continue;

            CharacterHealth health = col.GetComponentInParent<CharacterHealth>();
            if (health == null || health.IsDefeated) continue;

            if (_damagedTargets.Add(health))
            {
                health.TakeDamage(damage);
            }

            Vector3 toOrb = transform.position - health.transform.position;
            toOrb.y = 0f;
            float dist = toOrb.magnitude;
            if (dist < 0.75f) continue;

            Vector3 delta = toOrb.normalized * (pullStrength * Time.deltaTime);
            if (ArenaBoundary.Instance != null)
            {
                delta = ArenaBoundary.Instance.ClampDelta(health.transform.position, delta);
            }
            NavMeshAgent agent = health.GetComponent<NavMeshAgent>();
            CharacterController cc = health.GetComponent<CharacterController>();
            if (agent != null && agent.enabled && agent.isOnNavMesh)
            {
                agent.Move(delta);
            }
            else if (cc != null && cc.enabled)
            {
                cc.Move(delta);
            }
            else
            {
                health.transform.position += delta;
            }
        }
    }

    private bool IsOwner(Transform t)
    {
        return _owner != null && (t == _owner.transform || t.IsChildOf(_owner.transform));
    }
}
