using UnityEngine;
using UnityEngine.AI;

public class SukunaFollow : MonoBehaviour
{
    public Transform target;

    [SerializeField] private float faceTargetSpeed = 10f;
    [SerializeField] private float runDistanceThreshold = 5f;
    [SerializeField] private float evadeCooldown = 3.2f;
    [SerializeField] private float evadeDistance = 2.8f;

    private NavMeshAgent _agent;
    private Animator _animator;
    private MeleeCombat _combat;
    private CharacterHealth _selfHealth;
    private CharacterHealth _targetHealth;
    private SukunaBossController _boss;
    private CursedTechniqueController _gojoTech;
    private MeleeCombat _targetCombat;
    private CursedTechniqueController _targetGojoTech;
    private SukunaBossController _targetSukunaBoss;

    private float _nextEvadeTime;
    private float _evadeUntil;

    private static readonly int AnimIsWalking = Animator.StringToHash("IsWalking");
    private static readonly int AnimIsRunning = Animator.StringToHash("IsRunning");
    private static readonly int AnimSpeed = Animator.StringToHash("Speed");
    private static readonly int AnimGrounded = Animator.StringToHash("Grounded");

    private bool _hasIsWalking;
    private bool _hasIsRunning;
    private bool _hasSpeed;
    private bool _hasGrounded;

    public bool IsDomainStunned { get; set; }

    void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
        _animator = GetComponentInChildren<Animator>();
        if (_animator != null) _animator.applyRootMotion = false;
        _combat = GetComponent<MeleeCombat>();
        _selfHealth = GetComponent<CharacterHealth>();
        _boss = GetComponent<SukunaBossController>();
        _gojoTech = GetComponent<CursedTechniqueController>();

        if (_animator != null)
        {
            foreach (var p in _animator.parameters)
            {
                if (p.nameHash == AnimIsWalking) _hasIsWalking = true;
                else if (p.nameHash == AnimIsRunning) _hasIsRunning = true;
                else if (p.nameHash == AnimSpeed) _hasSpeed = true;
                else if (p.nameHash == AnimGrounded) _hasGrounded = true;
            }
        }
    }

    void OnEnable()
    {
        if (_animator != null) _animator.applyRootMotion = false;
    }

    void Start()
    {
        RefreshTargetComponents();
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
        RefreshTargetComponents();
    }

    private void RefreshTargetComponents()
    {
        if (target != null)
        {
            _targetHealth = target.GetComponent<CharacterHealth>();
            _targetCombat = target.GetComponent<MeleeCombat>();
            _targetGojoTech = target.GetComponent<CursedTechniqueController>();
            _targetSukunaBoss = target.GetComponent<SukunaBossController>();
        }
        else
        {
            _targetHealth = null;
            _targetCombat = null;
            _targetGojoTech = null;
            _targetSukunaBoss = null;
        }
    }

    void Update()
    {
        if (CutsceneManager.IsCutsceneActive) return;
        if (target == null || _agent == null)
        {
            return;
        }

        if (_targetHealth == null)
        {
            RefreshTargetComponents();
        }

        if (IsDomainStunned ||
            (_boss != null && (_boss.IsCastingMajor || _boss.IsShrineActive)) ||
            (_gojoTech != null && _gojoTech.IsCasting) ||
            (_selfHealth != null && _selfHealth.IsDefeated) ||
            (_targetHealth != null && _targetHealth.IsDefeated))
        {
            StopMovement();
            return;
        }

        float attackRange = _combat != null ? _combat.AttackRange : 2.0f;
        Vector3 toTarget = target.position - transform.position;
        toTarget.y = 0f;
        float distance = toTarget.magnitude;

        // React to incoming melee/technique attacks by sidestepping if off cooldown
        bool incomingAttack = (_targetCombat != null && _targetCombat.IsAttacking && distance <= 3.6f) ||
                              (_targetGojoTech != null && _targetGojoTech.IsCasting && distance <= 10f) ||
                              (_targetSukunaBoss != null && _targetSukunaBoss.IsCastingMajor && distance <= 12f);

        if (incomingAttack && Time.time >= _nextEvadeTime && Time.time > _evadeUntil && _agent.isOnNavMesh)
        {
            _nextEvadeTime = Time.time + evadeCooldown;
            _evadeUntil = Time.time + 0.45f;
            Vector3 side = Vector3.Cross(toTarget.normalized, Vector3.up) * (Random.value > 0.5f ? 1f : -1f);
            Vector3 evadePos = transform.position + (side - toTarget.normalized * 0.4f).normalized * evadeDistance;
            if (ArenaBoundary.Instance != null) evadePos = ArenaBoundary.Instance.ClampPosition(evadePos);
            if (NavMesh.SamplePosition(evadePos, out NavMeshHit hit, 2.5f, NavMesh.AllAreas))
            {
                Vector3 safeHit = ArenaBoundary.Instance != null ? ArenaBoundary.Instance.ClampPosition(hit.position) : hit.position;
                _agent.isStopped = false;
                _agent.SetDestination(safeHit);
                SetMoveAnim(true, true);
                return;
            }
        }

        if (ArenaBoundary.Instance != null && !ArenaBoundary.Instance.IsInside(transform.position) && _agent.isOnNavMesh)
        {
            Vector3 clamped = ArenaBoundary.Instance.ClampPosition(transform.position);
            Vector3 pullBack = clamped - transform.position;
            pullBack.y = 0f;
            _agent.Move(pullBack);
        }

        if (Time.time < _evadeUntil)
        {
            FaceTarget(toTarget);
            SetMoveAnim(true, true);
            return;
        }

        if (distance > attackRange)
        {
            if (_agent.isOnNavMesh)
            {
                Vector3 dest = ArenaBoundary.Instance != null ? ArenaBoundary.Instance.ClampPosition(target.position) : target.position;
                _agent.isStopped = false;
                _agent.SetDestination(dest);
            }

            bool shouldRun = distance > runDistanceThreshold;
            SetMoveAnim(true, shouldRun);
        }
        else
        {
            StopMovement();
            FaceTarget(toTarget);
            _combat?.TryAttack();
        }
    }

    private void SetMoveAnim(bool moving, bool running)
    {
        if (_animator == null) return;
        if (_hasIsWalking) _animator.SetBool(AnimIsWalking, moving && !running);
        if (_hasIsRunning) _animator.SetBool(AnimIsRunning, moving && running);
        if (_hasSpeed) _animator.SetFloat(AnimSpeed, moving ? (running ? 1.0f : 0.5f) : 0f, 0.1f, Time.deltaTime);
        if (_hasGrounded) _animator.SetBool(AnimGrounded, true);
    }

    private void StopMovement()
    {
        if (_agent != null && _agent.isOnNavMesh)
        {
            if (!_agent.isStopped)
            {
                _agent.isStopped = true;
            }
            _agent.velocity = Vector3.zero;
        }

        if (_animator != null)
        {
            if (_hasIsWalking) _animator.SetBool(AnimIsWalking, false);
            if (_hasIsRunning) _animator.SetBool(AnimIsRunning, false);
            if (_hasSpeed) _animator.SetFloat(AnimSpeed, 0f);
        }
    }

    private void FaceTarget(Vector3 flatDirection)
    {
        if (flatDirection.sqrMagnitude < 0.0001f)
        {
            return;
        }

        Quaternion targetRotation = Quaternion.LookRotation(flatDirection.normalized);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, faceTargetSpeed * Time.deltaTime);
    }
}