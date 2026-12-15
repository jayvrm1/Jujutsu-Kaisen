using UnityEngine;

/// <summary>
/// Sukuna's Cleave: close-range adaptive slash that requires facing the target,
/// deals higher damage than Dismantle (18 HP), spawns red cutting arcs, and applies knockback.
/// </summary>
public class CleaveAbility : MonoBehaviour
{
    [SerializeField] private float cleaveRange = 3.2f;
    [SerializeField] private float facingDotThreshold = 0.45f;
    [SerializeField] private float damage = 18f;
    [SerializeField] private float knockbackDistance = 1.1f;
    [SerializeField] private float cooldownDuration = 5.5f;
    [SerializeField] private AudioClip cleaveClip;

    private float _readyTime;
    private AudioSource _audio;

    public float CleaveRange => cleaveRange;
    public float CooldownRemaining => Mathf.Max(0f, _readyTime - Time.time);
    public bool CanUse(Transform target)
    {
        if (target == null || Time.time < _readyTime) return false;
        Vector3 toTarget = target.position - transform.position;
        toTarget.y = 0f;
        if (toTarget.magnitude > cleaveRange) return false;
        if (toTarget.sqrMagnitude < 0.001f) return true;
        return Vector3.Dot(transform.forward, toTarget.normalized) >= facingDotThreshold;
    }

    void Awake()
    {
        _audio = GetComponent<AudioSource>();
    }

    public bool ExecuteCleave(Transform target, ThirdPersonCamera cam)
    {
        if (!CanUse(target)) return false;

        _readyTime = Time.time + cooldownDuration;

        CharacterHealth targetHealth = target.GetComponentInParent<CharacterHealth>();
        if (targetHealth == null || targetHealth.IsDefeated) return false;

        Vector3 hitPoint = target.position + Vector3.up * 1.15f;

        if (_audio != null && cleaveClip != null)
        {
            _audio.PlayOneShot(cleaveClip, 0.85f);
        }

        // Spawn 3 intersecting red cutting arcs around target
        if (SukunaVfxPool.Instance != null)
        {
            SukunaVfxPool.Instance.SpawnSlashBurst(hitPoint, Quaternion.Euler(25f, 0f, 35f), 1.4f);
            SukunaVfxPool.Instance.SpawnSlashBurst(hitPoint, Quaternion.Euler(-20f, 45f, -40f), 1.4f);
            SukunaVfxPool.Instance.SpawnSlashBurst(hitPoint, Quaternion.Euler(5f, 90f, 15f), 1.5f);
        }

        InfinityShield inf = targetHealth.GetComponent<InfinityShield>();
        if (inf != null && inf.IsActive)
        {
            inf.SpawnDeflectEffect(hitPoint);
            return true;
        }

        targetHealth.TakeDamage(damage);
        cam?.AddShake(0.24f, 0.24f);

        Vector3 pushDir = target.position - transform.position;
        pushDir.y = 0f;
        if (pushDir.sqrMagnitude < 0.001f) pushDir = transform.forward;

        CombatFeedback fb = targetHealth.GetComponent<CombatFeedback>();
        fb?.ApplyHitFeedback(pushDir.normalized, knockbackDistance, hitPoint);
        return true;
    }

    public void ResetCooldown()
    {
        _readyTime = 0f;
    }
}
