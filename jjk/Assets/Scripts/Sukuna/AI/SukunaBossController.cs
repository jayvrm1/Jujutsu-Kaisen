using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Video;

/// <summary>
/// Central boss AI and ability controller for Sukuna_ARP.
/// Manages Dismantle, Cleave, Divine Flame (Fuga), World Cutting Slash, and Malevolent Shrine,
/// intelligent distance/HP/cooldown-based decisions, attack telegraphs, and Q/E/R/T/Y debug keys.
/// </summary>
public class SukunaBossController : MonoBehaviour
{
    public enum TechniqueType { None, Dismantle, Cleave, DivineFlame, WorldCuttingSlash, MalevolentShrine }

    [Header("Mode")]
    [SerializeField] private bool aiEnabled = true;
    [SerializeField] private bool playerControlsEnabled = false;
    [SerializeField] private bool debugControlsEnabled = false;
    [SerializeField] private float decisionInterval = 0.30f;
    [SerializeField] private float majorRecoveryTime = 0.65f;

    [Header("Prefabs & Materials")]
    [SerializeField] private GameObject dismantlePrefab;
    [SerializeField] private GameObject fugaPrefab;
    [SerializeField] private GameObject wcsPrefab;
    [SerializeField] private Material fugaCoreMaterial;
    [SerializeField] private Material telegraphMaterial;

    [Header("Cooldowns (Seconds)")]
    [SerializeField] private float dismantleCooldown = 4.0f;
    [SerializeField] private float fugaCooldown = 12.0f;
    [SerializeField] private float wcsCooldown = 18.0f;

    [Header("Damage Values")]
    [SerializeField] private float dismantleDamage = 12f;
    [SerializeField] private float fugaMaxDamage = 30f;
    [SerializeField] private float wcsDamage = 45f;

    [Header("Cutscene Videos")]
    [SerializeField] private VideoClip dismantleCutscene;
    [SerializeField] private VideoClip cleaveCutscene;
    [SerializeField] private VideoClip fugaCutscene;
    [SerializeField] private VideoClip wcsCutscene;
    [SerializeField] private VideoClip shrineCutscene;

    [Header("Audio Clips")]
    [SerializeField] private AudioClip dismantleClip;
    [SerializeField] private AudioClip fugaChargeClip;
    [SerializeField] private AudioClip fugaExplosionClip;
    [SerializeField] private AudioClip wcsChargeClip;
    [SerializeField] private AudioClip wcsSlashClip;

    private Animator _animator;
    private CharacterHealth _selfHealth;
    private SukunaFollow _followAI;
    private CleaveAbility _cleave;
    private MalevolentShrineDomain _shrine;
    private SharedAbilityCooldown _sharedCooldown;
    private ThirdPersonCamera _cam;
    private AudioSource _audio;
    private Transform _rightHand;

    private float _dismantleReadyTime;
    private float _fugaReadyTime;
    private float _wcsReadyTime;
    private float _nextDecisionTime;
    private float _recoveryEndTime;
    private bool _isCastingMajor;
    private TechniqueType _lastTechnique = TechniqueType.None;

    private string _activeTechniqueLabel = "NONE";
    private float _activeTechniqueLabelEnd;
    private string _warningMessage = "";
    private float _warningEndTime;

    private static readonly int AnimCastSlash = Animator.StringToHash("CastSlash");
    private static readonly int AnimCastCleave = Animator.StringToHash("CastCleave");
    private static readonly int AnimCastFuga = Animator.StringToHash("CastFuga");
    private static readonly int AnimCastWCS = Animator.StringToHash("CastWCS");
    private static readonly int AnimCastDomain = Animator.StringToHash("CastDomain");

    public bool AiEnabled { get => aiEnabled; set => aiEnabled = value; }
    public bool PlayerControlsEnabled { get => playerControlsEnabled; set => playerControlsEnabled = value; }
    public bool DebugControlsEnabled { get => debugControlsEnabled; set => debugControlsEnabled = value; }
    public bool IsCastingMajor => _isCastingMajor;
    public float SharedCooldownRemaining => _sharedCooldown != null ? _sharedCooldown.Remaining : 0f;

    public void ResetAllCooldowns()
    {
        StopAllCoroutines();
        _isCastingMajor = false;
        _dismantleReadyTime = 0f;
        _fugaReadyTime = 0f;
        _wcsReadyTime = 0f;
        _recoveryEndTime = 0f;
        _nextDecisionTime = Time.time + 1.0f;
        _lastTechnique = TechniqueType.None;
        _activeTechniqueLabel = "IDLE";
        _activeTechniqueLabelEnd = 0f;
        _warningMessage = "";
        _warningEndTime = 0f;
        _cleave?.ResetCooldown();
        _shrine?.ResetDomain();
        _sharedCooldown?.ResetCooldown();
    }
    public float DismantleCooldownRemaining => Mathf.Max(0f, _dismantleReadyTime - Time.time);
    public float CleaveCooldownRemaining => _cleave != null ? _cleave.CooldownRemaining : 0f;
    public float FugaCooldownRemaining => Mathf.Max(0f, _fugaReadyTime - Time.time);
    public float WcsCooldownRemaining => Mathf.Max(0f, _wcsReadyTime - Time.time);
    public float ShrineCooldownRemaining => _shrine != null ? _shrine.CooldownRemaining : 0f;
    public bool IsShrineActive => _shrine != null && _shrine.IsActive;
    public float ShrineDurationRemaining => _shrine != null ? _shrine.DurationRemaining : 0f;
    public string ActiveTechniqueLabel => Time.time <= _activeTechniqueLabelEnd ? _activeTechniqueLabel : (IsShrineActive ? "MALEVOLENT SHRINE" : "IDLE");
    public string ActiveWarningMessage => Time.time <= _warningEndTime ? _warningMessage : "";

    void Awake()
    {
        _animator = GetComponentInChildren<Animator>();
        _selfHealth = GetComponent<CharacterHealth>();
        _followAI = GetComponent<SukunaFollow>();
        _cleave = GetComponent<CleaveAbility>();
        _shrine = GetComponent<MalevolentShrineDomain>();
        _sharedCooldown = GetComponent<SharedAbilityCooldown>();
        if (_sharedCooldown == null) _sharedCooldown = gameObject.AddComponent<SharedAbilityCooldown>();
        _audio = GetComponent<AudioSource>();
        if (_audio == null) _audio = gameObject.AddComponent<AudioSource>();

        if (_animator != null && _animator.isHuman)
        {
            _rightHand = _animator.GetBoneTransform(HumanBodyBones.RightHand);
        }
    }

    void Start()
    {
        if (Camera.main != null) _cam = Camera.main.GetComponent<ThirdPersonCamera>();
        _nextDecisionTime = Time.time + 1.2f;
    }

    void Update()
    {
        if (CutsceneManager.IsCutsceneActive) return;
        if (_selfHealth != null && _selfHealth.IsDefeated) return;
        if (_followAI != null && _followAI.IsDomainStunned) return;

        if ((playerControlsEnabled || (debugControlsEnabled && !aiEnabled)) && Keyboard.current != null)
        {
            if (Keyboard.current.qKey.wasPressedThisFrame) TryCastDismantle();
            else if (Keyboard.current.eKey.wasPressedThisFrame) TryCastCleave();
            else if (Keyboard.current.rKey.wasPressedThisFrame) TryCastFuga();
            else if (Keyboard.current.tKey.wasPressedThisFrame) TryCastWorldCuttingSlash();
            else if (Keyboard.current.yKey.wasPressedThisFrame) TryCastMalevolentShrine();
        }

        if (aiEnabled && Time.time >= _nextDecisionTime)
        {
            _nextDecisionTime = Time.time + decisionInterval;
            EvaluateBossDecision();
        }
    }

    private void EvaluateBossDecision()
    {
        if (_isCastingMajor || IsShrineActive || Time.time < _recoveryEndTime) return;
        if (_followAI == null || _followAI.target == null) return;

        CharacterHealth targetHealth = _followAI.target.GetComponent<CharacterHealth>();
        if (targetHealth != null && targetHealth.IsDefeated) return;

        float dist = Vector3.Distance(transform.position, _followAI.target.position);
        bool lowGojoHp = targetHealth != null && (targetHealth.currentHealth / Mathf.Max(1f, targetHealth.maxHealth)) <= 0.40f;

        if (dist <= 3.2f)
        {
            if (_lastTechnique != TechniqueType.Cleave && _cleave != null && _cleave.CanUse(_followAI.target))
            {
                TryCastCleave();
                return;
            }
            if (lowGojoHp && _shrine != null && _shrine.CanActivate && _lastTechnique != TechniqueType.MalevolentShrine)
            {
                TryCastMalevolentShrine();
            }
            return;
        }

        if (dist <= 9.0f)
        {
            if ((lowGojoHp || dist <= 7.5f) && _shrine != null && _shrine.CanActivate && _lastTechnique != TechniqueType.MalevolentShrine)
            {
                TryCastMalevolentShrine();
                return;
            }
            if (_lastTechnique != TechniqueType.Dismantle && DismantleCooldownRemaining <= 0f)
            {
                TryCastDismantle();
                return;
            }
            if (FugaCooldownRemaining <= 0f && _lastTechnique != TechniqueType.DivineFlame)
            {
                TryCastFuga();
            }
            return;
        }

        if (lowGojoHp && WcsCooldownRemaining <= 0f && _lastTechnique != TechniqueType.WorldCuttingSlash)
        {
            TryCastWorldCuttingSlash();
            return;
        }
        if (DismantleCooldownRemaining <= 0f && _lastTechnique != TechniqueType.Dismantle)
        {
            TryCastDismantle();
            return;
        }
        if (FugaCooldownRemaining <= 0f)
        {
            TryCastFuga();
        }
        else if (WcsCooldownRemaining <= 0f)
        {
            TryCastWorldCuttingSlash();
        }
    }

    public bool TryCastDismantle()
    {
        if (_selfHealth != null && _selfHealth.IsDefeated) return false;
        if (_followAI != null && _followAI.IsDomainStunned) return false;
        if (_isCastingMajor || Time.time < _dismantleReadyTime) return false;
        if (_sharedCooldown != null && !_sharedCooldown.IsReady) return false;

        _dismantleReadyTime = Time.time + dismantleCooldown;
        _sharedCooldown?.Trigger();
        _lastTechnique = TechniqueType.Dismantle;
        SetActiveLabel("DISMANTLE", 1.0f);
        StartCoroutine(DismantleBurstRoutine());
        return true;
    }

    public bool TryCastCleave()
    {
        if (_selfHealth != null && _selfHealth.IsDefeated) return false;
        if (_followAI != null && _followAI.IsDomainStunned) return false;
        if (_isCastingMajor || _cleave == null || _followAI == null || _followAI.target == null) return false;
        if (_sharedCooldown != null && !_sharedCooldown.IsReady) return false;

        if (aiEnabled) FaceTargetImmediate();
        if (!_cleave.ExecuteCleave(_followAI.target, _cam)) return false;

        _sharedCooldown?.Trigger();
        _lastTechnique = TechniqueType.Cleave;
        _animator?.SetTrigger(AnimCastCleave);
        SetActiveLabel("CLEAVE", 1.0f);
        if (cleaveCutscene != null) CutsceneManager.Instance?.TryPlayCutscene(cleaveCutscene, transform);
        return true;
    }

    public bool TryCastFuga()
    {
        if (_selfHealth != null && _selfHealth.IsDefeated) return false;
        if (_followAI != null && _followAI.IsDomainStunned) return false;
        if (_isCastingMajor || IsShrineActive || Time.time < _fugaReadyTime) return false;
        if (_sharedCooldown != null && !_sharedCooldown.IsReady) return false;

        _fugaReadyTime = Time.time + fugaCooldown;
        _sharedCooldown?.Trigger();
        _lastTechnique = TechniqueType.DivineFlame;
        StartCoroutine(FugaRoutine());
        return true;
    }

    public bool TryCastWorldCuttingSlash()
    {
        if (_selfHealth != null && _selfHealth.IsDefeated) return false;
        if (_followAI != null && _followAI.IsDomainStunned) return false;
        if (_isCastingMajor || IsShrineActive || Time.time < _wcsReadyTime) return false;
        if (_sharedCooldown != null && !_sharedCooldown.IsReady) return false;

        _wcsReadyTime = Time.time + wcsCooldown;
        _sharedCooldown?.Trigger();
        _lastTechnique = TechniqueType.WorldCuttingSlash;
        StartCoroutine(WorldCuttingSlashRoutine());
        return true;
    }

    public bool TryCastMalevolentShrine()
    {
        if (_selfHealth != null && _selfHealth.IsDefeated) return false;
        if (_followAI != null && _followAI.IsDomainStunned) return false;
        if (_isCastingMajor || _shrine == null || !_shrine.CanActivate) return false;
        if (_sharedCooldown != null && !_sharedCooldown.IsReady) return false;

        _sharedCooldown?.Trigger();
        _lastTechnique = TechniqueType.MalevolentShrine;
        StartCoroutine(MalevolentShrineRoutine());
        return true;
    }

    private IEnumerator DismantleBurstRoutine()
    {
        if (dismantleCutscene != null && CutsceneManager.Instance != null)
        {
            yield return CutsceneManager.Instance.PlayCutsceneRoutine(dismantleCutscene, transform);
        }
        for (int i = 0; i < 2; i++)
        {
            if (_selfHealth != null && _selfHealth.IsDefeated) yield break;
            if (_followAI != null && _followAI.IsDomainStunned) yield break;

            FaceTargetImmediate();
            _animator?.SetTrigger(AnimCastSlash);
            if (_audio != null && dismantleClip != null) _audio.PlayOneShot(dismantleClip, 0.7f);

            Vector3 dir = GetAimDirection();
            Vector3 pos = transform.position + Vector3.up * 0.65f + dir * 1.1f;
            Quaternion rot = Quaternion.LookRotation(dir) * Quaternion.Euler(0f, 0f, i == 0 ? 22f : -22f);

            GameObject slash = SukunaVfxPool.Instance != null && dismantlePrefab != null
                ? SukunaVfxPool.Instance.SpawnFromPool(dismantlePrefab, pos, rot)
                : Instantiate(dismantlePrefab, pos, rot);

            DismantleSlashAbility ability = slash.GetComponent<DismantleSlashAbility>();
            if (ability == null) ability = slash.AddComponent<DismantleSlashAbility>();
            ability.Initialize(gameObject, dismantlePrefab, dir, dismantleDamage, _cam);

            yield return new WaitForSeconds(0.16f);
        }
    }

    private IEnumerator FugaRoutine()
    {
        _isCastingMajor = true;
        if (fugaCutscene != null && CutsceneManager.Instance != null)
        {
            yield return CutsceneManager.Instance.PlayCutsceneRoutine(fugaCutscene, transform);
        }
        SetActiveLabel("DIVINE FLAME (FUGA)", 2.2f);
        SetWarning("WARNING: SUKUNA PREPARING DIVINE FLAME!", 1.0f);
        _animator?.SetTrigger(AnimCastFuga);
        if (_audio != null && fugaChargeClip != null) _audio.PlayOneShot(fugaChargeClip, 0.85f);

        Transform anchor = _rightHand != null ? _rightHand : transform;
        GameObject chargeOrb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        chargeOrb.name = "FugaChargeFX";
        chargeOrb.transform.SetParent(anchor, false);
        chargeOrb.transform.localPosition = new Vector3(0f, 0.14f, 0.08f);
        Collider col = chargeOrb.GetComponent<Collider>();
        if (col != null) Destroy(col);
        Renderer rend = chargeOrb.GetComponent<Renderer>();
        if (rend != null && fugaCoreMaterial != null) rend.sharedMaterial = fugaCoreMaterial;

        float elapsed = 0f;
        while (elapsed < 0.85f)
        {
            if (_selfHealth != null && _selfHealth.IsDefeated) break;
            if (_followAI != null && _followAI.IsDomainStunned) break;
            FaceTargetImmediate();
            elapsed += Time.deltaTime;
            chargeOrb.transform.localScale = Vector3.one * Mathf.Lerp(0.14f, 0.42f, elapsed / 0.85f);
            yield return null;
        }
        Destroy(chargeOrb);

        if ((_selfHealth == null || !_selfHealth.IsDefeated) && (_followAI == null || !_followAI.IsDomainStunned))
        {
            Vector3 dir = GetAimDirection();
            Vector3 pos = transform.position + Vector3.up * 0.70f + dir * 1.2f;
            GameObject proj = Instantiate(fugaPrefab, pos, Quaternion.LookRotation(dir));
            DivineFlameAbility ability = proj.GetComponent<DivineFlameAbility>();
            if (ability == null) ability = proj.AddComponent<DivineFlameAbility>();
            ability.Initialize(gameObject, dir, fugaMaxDamage, fugaExplosionClip, _cam);
        }

        _recoveryEndTime = Time.time + majorRecoveryTime;
        _isCastingMajor = false;
    }

    private IEnumerator WorldCuttingSlashRoutine()
    {
        _isCastingMajor = true;
        if (wcsCutscene != null && CutsceneManager.Instance != null)
        {
            yield return CutsceneManager.Instance.PlayCutsceneRoutine(wcsCutscene, transform);
        }
        SetActiveLabel("WORLD CUTTING SLASH", 2.4f);
        SetWarning("WARNING: WORLD CUTTING SLASH! DODGE!", 1.2f);
        _animator?.SetTrigger(AnimCastWCS);
        if (_audio != null && wcsChargeClip != null) _audio.PlayOneShot(wcsChargeClip, 0.9f);
        _cam?.TriggerCinematicFocus(1.5f, 0.4f, 1.0f);

        FaceTargetImmediate();
        Vector3 lockedDir = GetAimDirection();

        GameObject telegraph = GameObject.CreatePrimitive(PrimitiveType.Cube);
        telegraph.name = "WCS_Telegraph";
        Collider tCol = telegraph.GetComponent<Collider>();
        if (tCol != null) Destroy(tCol);
        Renderer tRend = telegraph.GetComponent<Renderer>();
        if (tRend != null && telegraphMaterial != null) tRend.sharedMaterial = telegraphMaterial;
        telegraph.transform.position = transform.position + Vector3.up * 0.15f + lockedDir * 12f;
        telegraph.transform.rotation = Quaternion.LookRotation(lockedDir);
        telegraph.transform.localScale = new Vector3(2.2f, 0.08f, 24f);

        yield return new WaitForSeconds(1.15f);
        Destroy(telegraph);

        if ((_selfHealth == null || !_selfHealth.IsDefeated) && (_followAI == null || !_followAI.IsDomainStunned))
        {
            Vector3 pos = transform.position + Vector3.up * 0.75f + lockedDir * 1.3f;
            GameObject slash = Instantiate(wcsPrefab, pos, Quaternion.LookRotation(lockedDir));
            WorldCuttingSlashAbility ability = slash.GetComponent<WorldCuttingSlashAbility>();
            if (ability == null) ability = slash.AddComponent<WorldCuttingSlashAbility>();
            ability.Initialize(gameObject, lockedDir, wcsDamage, wcsSlashClip, _cam);
        }

        _recoveryEndTime = Time.time + majorRecoveryTime;
        _isCastingMajor = false;
    }

    private IEnumerator MalevolentShrineRoutine()
    {
        _isCastingMajor = true;
        if (shrineCutscene != null && CutsceneManager.Instance != null)
        {
            yield return CutsceneManager.Instance.PlayCutsceneRoutine(shrineCutscene, transform);
        }
        SetActiveLabel("MALEVOLENT SHRINE", 6.2f);
        SetWarning("DOMAIN EXPANSION: MALEVOLENT SHRINE!", 1.5f);
        _animator?.SetTrigger(AnimCastDomain);

        yield return new WaitForSeconds(0.55f);

        if ((_selfHealth == null || !_selfHealth.IsDefeated) && (_followAI == null || !_followAI.IsDomainStunned))
        {
            _shrine.TryActivate(_cam);
        }

        _recoveryEndTime = Time.time + majorRecoveryTime;
        _isCastingMajor = false;
    }

    private void FaceTargetImmediate()
    {
        if (_followAI == null || _followAI.target == null) return;
        Vector3 dir = _followAI.target.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(dir.normalized);
    }

    private Vector3 GetAimDirection()
    {
        if (aiEnabled && _followAI != null && _followAI.target != null)
        {
            Vector3 d = _followAI.target.position - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > 0.001f) return d.normalized;
        }
        Vector3 f = transform.forward;
        f.y = 0f;
        return f.sqrMagnitude > 0.001f ? f.normalized : Vector3.forward;
    }

    private void SetActiveLabel(string label, float duration)
    {
        _activeTechniqueLabel = label;
        _activeTechniqueLabelEnd = Time.time + duration;
    }

    private void SetWarning(string msg, float duration)
    {
        _warningMessage = msg;
        _warningEndTime = Time.time + duration;
    }
}
