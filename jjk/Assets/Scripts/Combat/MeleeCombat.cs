using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Reusable melee combat component shared by both Gojo (player) and Sukuna (AI).
/// Handles attack cooldowns, animator triggers, physics-based hit detection,
/// single-hit-per-attack deduplication, knockback, and combat feedback.
/// Uses a coroutine only during active attack windows (no idle Update loop).
/// </summary>
public class MeleeCombat : MonoBehaviour
{
    [Header("Attack Settings")]
    [SerializeField] private float attackDamage = 10f;
    [SerializeField] private float attackRange = 2.0f;
    [SerializeField] private float hitRadius = 0.9f;
    [SerializeField] private float attackCooldown = 0.4f;
    [SerializeField] private float hitDelay = 0.12f;
    [SerializeField] private float hitWindowDuration = 0.16f;
    [SerializeField] private float knockbackDistance = 0.65f;
    [SerializeField] private Vector3 attackOffset = new Vector3(0f, 1.0f, 0.95f);
    [SerializeField] private LayerMask targetLayers = ~0;

    [Header("Animation")]
    [SerializeField] private string attackTriggerName = "Attack";
    [SerializeField] private float comboResetTime = 1.2f;
    [SerializeField] private int maxComboSteps = 3;

    private CharacterHealth _health;
    private Animator _animator;
    private CombatFeedback _feedback;

    private float _nextAttackTime;
    private float _lastAttackTime;
    private int _comboStep;
    private bool _isAttacking;
    private Coroutine _attackRoutine;

    private readonly HashSet<CharacterHealth> _hitTargetsThisAttack = new HashSet<CharacterHealth>();
    private readonly Collider[] _overlapBuffer = new Collider[16];

    public float AttackRange => attackRange;
    public float AttackCooldown => attackCooldown;
    public bool IsAttacking => _isAttacking;
    public bool IsExternallyDisabled { get; set; }
    public bool CanAttack => !IsExternallyDisabled && (_health == null || !_health.IsDefeated) && Time.time >= _nextAttackTime;

    void Awake()
    {
        _health = GetComponent<CharacterHealth>();
        _animator = GetComponentInChildren<Animator>();
        _feedback = GetComponent<CombatFeedback>();
    }

    void OnDisable()
    {
        if (_attackRoutine != null)
        {
            StopCoroutine(_attackRoutine);
            _attackRoutine = null;
        }
        _isAttacking = false;
    }

    /// <summary>
    /// Attempts to start a melee attack. Returns true if the attack started.
    /// </summary>
    public bool TryAttack()
    {
        if (!CanAttack)
        {
            return false;
        }

        _nextAttackTime = Time.time + attackCooldown;

        if (Time.time - _lastAttackTime > comboResetTime)
        {
            _comboStep = 0;
        }
        _comboStep = (_comboStep % Mathf.Max(1, maxComboSteps)) + 1;
        _lastAttackTime = Time.time;

        if (_animator != null && !string.IsNullOrEmpty(attackTriggerName))
        {
            _animator.ResetTrigger(attackTriggerName);
            _animator.SetTrigger(attackTriggerName);
        }

        _feedback?.PlaySwingSound();

        if (_attackRoutine != null)
        {
            StopCoroutine(_attackRoutine);
        }
        _attackRoutine = StartCoroutine(AttackWindowRoutine());
        return true;
    }

    private IEnumerator AttackWindowRoutine()
    {
        _isAttacking = true;
        _hitTargetsThisAttack.Clear();

        if (hitDelay > 0f)
        {
            yield return new WaitForSeconds(hitDelay);
        }

        float windowEnd = Time.time + Mathf.Max(0.02f, hitWindowDuration);
        while (Time.time <= windowEnd)
        {
            if (_health != null && _health.IsDefeated)
            {
                break;
            }

            PerformHitCheck();
            yield return null;
        }

        _isAttacking = false;
        _attackRoutine = null;
    }

    private void PerformHitCheck()
    {
        Vector3 hitCenter = transform.TransformPoint(attackOffset);
        int count = Physics.OverlapSphereNonAlloc(
            hitCenter,
            hitRadius,
            _overlapBuffer,
            targetLayers,
            QueryTriggerInteraction.Ignore);

        for (int i = 0; i < count; i++)
        {
            Collider col = _overlapBuffer[i];
            if (col == null) continue;

            // Never damage self or own child colliders
            if (col.transform == transform || col.transform.IsChildOf(transform))
            {
                continue;
            }

            CharacterHealth targetHealth = col.GetComponentInParent<CharacterHealth>();
            if (targetHealth == null || targetHealth == _health || targetHealth.IsDefeated)
            {
                continue;
            }

            // Prevent duplicate damage within the same attack
            if (!_hitTargetsThisAttack.Add(targetHealth))
            {
                continue;
            }

            Vector3 hitPoint = col.ClosestPoint(hitCenter);

            // Check Infinity barrier on target
            InfinityShield targetInfinity = targetHealth.GetComponent<InfinityShield>();
            if (targetInfinity != null && targetInfinity.IsActive)
            {
                targetInfinity.SpawnDeflectEffect(hitPoint);
                continue;
            }

            targetHealth.TakeDamage(attackDamage);

            Vector3 knockDir = targetHealth.transform.position - transform.position;
            knockDir.y = 0f;
            if (knockDir.sqrMagnitude < 0.001f)
            {
                knockDir = transform.forward;
            }

            CombatFeedback targetFeedback = targetHealth.GetComponent<CombatFeedback>();
            targetFeedback?.ApplyHitFeedback(knockDir.normalized, knockbackDistance, hitPoint);
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.45f);
        Gizmos.DrawWireSphere(transform.TransformPoint(attackOffset), hitRadius);
    }
}
