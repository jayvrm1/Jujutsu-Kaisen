using UnityEngine;

/// <summary>
/// Opponent AI decision controller for Gojo Satoru when the player controls Sukuna.
/// Reuses SukunaFollow for NavMesh movement/target tracking and drives CursedTechniqueController
/// with distance-based selection, cooldown awareness, anti-spam recovery, and incoming attack reaction.
/// </summary>
public class OpponentAbilityAI : MonoBehaviour
{
    public enum GojoTechnique { None, Blue, Red, HollowPurple, Infinity, UnlimitedVoid }

    [SerializeField] private float decisionInterval = 0.35f;
    [SerializeField] private float recoveryDuration = 0.85f;

    private CursedTechniqueController _tech;
    private CharacterHealth _selfHealth;
    private SukunaFollow _followAI;
    private UnlimitedVoidDomain _voidDomain;

    private float _nextDecisionTime;
    private float _recoveryEndTime;
    private GojoTechnique _lastTechnique = GojoTechnique.None;

    private string _activeLabel = "IDLE";
    private float _activeLabelEnd;
    private string _warningMsg = "";
    private float _warningEnd;

    public string ActiveTechniqueLabel => Time.time <= _activeLabelEnd ? _activeLabel : (IsVoidActive ? "UNLIMITED VOID" : "IDLE");
    public string ActiveWarningMessage => Time.time <= _warningEnd ? _warningMsg : "";
    public bool IsVoidActive => _voidDomain != null && _voidDomain.IsActive;
    public float VoidDurationRemaining => _voidDomain != null ? _voidDomain.DurationRemaining : 0f;

    void Awake()
    {
        _tech = GetComponent<CursedTechniqueController>();
        _selfHealth = GetComponent<CharacterHealth>();
        _followAI = GetComponent<SukunaFollow>();
        _voidDomain = GetComponent<UnlimitedVoidDomain>();
    }

    void OnEnable()
    {
        _nextDecisionTime = Time.time + 1.0f;
    }

    public void ResetAI()
    {
        _nextDecisionTime = Time.time + 1.0f;
        _recoveryEndTime = 0f;
        _lastTechnique = GojoTechnique.None;
        _activeLabel = "IDLE";
        _activeLabelEnd = 0f;
        _warningMsg = "";
        _warningEnd = 0f;
    }

    void Update()
    {
        if (CutsceneManager.IsCutsceneActive) return;
        if (_tech == null || _followAI == null || _followAI.target == null) return;
        if (_selfHealth != null && _selfHealth.IsDefeated) return;
        if (_followAI.IsDomainStunned || _tech.IsCasting || Time.time < _recoveryEndTime) return;
        if (Time.time < _nextDecisionTime) return;

        _nextDecisionTime = Time.time + decisionInterval;
        EvaluateDecision();
    }

    private void EvaluateDecision()
    {
        Transform target = _followAI.target;
        CharacterHealth targetHealth = target.GetComponent<CharacterHealth>();
        if (targetHealth != null && targetHealth.IsDefeated) return;

        float dist = Vector3.Distance(transform.position, target.position);
        bool lowSelfHp = _selfHealth != null && (_selfHealth.currentHealth / Mathf.Max(1f, _selfHealth.maxHealth)) <= 0.55f;
        bool lowTargetHp = (targetHealth != null && (targetHealth.currentHealth / Mathf.Max(1f, targetHealth.maxHealth)) <= 0.45f);

        // React to incoming attacks with Infinity
        SukunaBossController targetBoss = target.GetComponent<SukunaBossController>();
        MeleeCombat targetMelee = target.GetComponent<MeleeCombat>();
        bool underThreat = (targetMelee != null && targetMelee.IsAttacking && dist <= 3.5f) ||
                           (targetBoss != null && targetBoss.IsCastingMajor && dist <= 11f) ||
                           lowSelfHp;

        if (underThreat && !_tech.IsInfinityActive && _tech.InfinityCooldownRemaining <= 0f && _lastTechnique != GojoTechnique.Infinity)
        {
            FaceTarget(target);
            if (_tech.TryCastInfinity())
            {
                _lastTechnique = GojoTechnique.Infinity;
                SetLabel("INFINITY", 1.5f);
                _recoveryEndTime = Time.time + 0.45f;
                return;
            }
        }

        // Close range (<= 3.6m)
        if (dist <= 3.6f)
        {
            if (_tech.RedCooldownRemaining <= 0f && _lastTechnique != GojoTechnique.Red)
            {
                FaceTarget(target);
                if (_tech.TryCastRed())
                {
                    _lastTechnique = GojoTechnique.Red;
                    SetLabel("RED", 1.2f);
                    _recoveryEndTime = Time.time + recoveryDuration;
                    return;
                }
            }
            if ((lowTargetHp || lowSelfHp) && _tech.VoidCooldownRemaining <= 0f && !_tech.IsVoidActive && _lastTechnique != GojoTechnique.UnlimitedVoid)
            {
                FaceTarget(target);
                if (_tech.TryCastVoid())
                {
                    _lastTechnique = GojoTechnique.UnlimitedVoid;
                    SetLabel("UNLIMITED VOID", 6.0f);
                    SetWarning("WARNING: GOJO ACTIVATED UNLIMITED VOID!", 1.5f);
                    _recoveryEndTime = Time.time + recoveryDuration;
                }
            }
            return;
        }

        // Mid range (3.6m - 9.5m)
        if (dist <= 9.5f)
        {
            if ((lowTargetHp || dist <= 7.0f) && _tech.VoidCooldownRemaining <= 0f && !_tech.IsVoidActive && _lastTechnique != GojoTechnique.UnlimitedVoid)
            {
                FaceTarget(target);
                if (_tech.TryCastVoid())
                {
                    _lastTechnique = GojoTechnique.UnlimitedVoid;
                    SetLabel("UNLIMITED VOID", 6.0f);
                    SetWarning("WARNING: GOJO ACTIVATED UNLIMITED VOID!", 1.5f);
                    _recoveryEndTime = Time.time + recoveryDuration;
                    return;
                }
            }
            if (_tech.BlueCooldownRemaining <= 0f && _lastTechnique != GojoTechnique.Blue)
            {
                FaceTarget(target);
                if (_tech.TryCastBlue())
                {
                    _lastTechnique = GojoTechnique.Blue;
                    SetLabel("BLUE", 1.4f);
                    _recoveryEndTime = Time.time + recoveryDuration;
                    return;
                }
            }
            if (_tech.RedCooldownRemaining <= 0f && _lastTechnique != GojoTechnique.Red)
            {
                FaceTarget(target);
                if (_tech.TryCastRed())
                {
                    _lastTechnique = GojoTechnique.Red;
                    SetLabel("RED", 1.2f);
                    _recoveryEndTime = Time.time + recoveryDuration;
                }
            }
            return;
        }

        // Long range (> 9.5m)
        if (_tech.PurpleCooldownRemaining <= 0f && _lastTechnique != GojoTechnique.HollowPurple)
        {
            FaceTarget(target);
            if (_tech.TryCastPurple())
            {
                _lastTechnique = GojoTechnique.HollowPurple;
                SetLabel("HOLLOW PURPLE", 2.2f);
                SetWarning("WARNING: GOJO CHARGING HOLLOW PURPLE!", 1.4f);
                _recoveryEndTime = Time.time + recoveryDuration * 1.2f;
                return;
            }
        }
        if (_tech.BlueCooldownRemaining <= 0f && _lastTechnique != GojoTechnique.Blue)
        {
            FaceTarget(target);
            if (_tech.TryCastBlue())
            {
                _lastTechnique = GojoTechnique.Blue;
                SetLabel("BLUE", 1.4f);
                _recoveryEndTime = Time.time + recoveryDuration;
                return;
            }
        }
        if (_tech.RedCooldownRemaining <= 0f)
        {
            FaceTarget(target);
            if (_tech.TryCastRed())
            {
                _lastTechnique = GojoTechnique.Red;
                SetLabel("RED", 1.2f);
                _recoveryEndTime = Time.time + recoveryDuration;
            }
        }
    }

    private void FaceTarget(Transform target)
    {
        Vector3 dir = target.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.LookRotation(dir.normalized);
        }
    }

    private void SetLabel(string label, float dur)
    {
        _activeLabel = label;
        _activeLabelEnd = Time.time + dur;
    }

    private void SetWarning(string msg, float dur)
    {
        _warningMsg = msg;
        _warningEnd = Time.time + dur;
    }
}
