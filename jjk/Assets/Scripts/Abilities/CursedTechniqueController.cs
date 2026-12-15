using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Video;

/// <summary>
/// Central controller for Gojo Satoru's five Cursed Techniques:
/// Z = Blue, X = Red, C = Hollow Purple, V = Infinity, B = Unlimited Void.
/// Handles cooldowns, hand-charging VFX, Animator parameters, and audio.
/// </summary>
public class CursedTechniqueController : MonoBehaviour
{
    [Header("Control Mode")]
    [SerializeField] private bool playerControlsEnabled = true;

    [Header("Prefabs")]
    [SerializeField] private GameObject blueOrbPrefab;
    [SerializeField] private GameObject redProjectilePrefab;
    [SerializeField] private GameObject hollowPurplePrefab;

    [Header("Materials (Charge Orbs)")]
    [SerializeField] private Material blueCoreMaterial;
    [SerializeField] private Material redCoreMaterial;
    [SerializeField] private Material purpleCoreMaterial;

    [Header("Cooldowns (Seconds)")]
    [SerializeField] private float blueCooldown = 6.0f;
    [SerializeField] private float redCooldown = 7.0f;
    [SerializeField] private float purpleCooldown = 14.0f;

    [Header("Damage Values")]
    [SerializeField] private float blueDamage = 20f;
    [SerializeField] private float redMaxDamage = 25f;
    [SerializeField] private float purplePathDamage = 15f;
    [SerializeField] private float purpleImpactDamage = 40f;

    [Header("Cutscene Videos")]
    [SerializeField] private VideoClip blueCutscene;
    [SerializeField] private VideoClip redCutscene;
    [SerializeField] private VideoClip purpleCutscene;
    [SerializeField] private VideoClip infinityCutscene;
    [SerializeField] private VideoClip voidCutscene;

    [Header("Audio Clips")]
    [SerializeField] private AudioClip blueChargeClip;
    [SerializeField] private AudioClip blueActivateClip;
    [SerializeField] private AudioClip redChargeClip;
    [SerializeField] private AudioClip redExplosionClip;
    [SerializeField] private AudioClip purpleChargeClip;
    [SerializeField] private AudioClip purpleLaunchClip;
    [SerializeField] private AudioClip purpleImpactClip;
    [SerializeField] private AudioClip infinityActivateClip;
    [SerializeField] private AudioClip voidActivateClip;

    private Animator _animator;
    private CharacterHealth _health;
    private InfinityShield _infinity;
    private UnlimitedVoidDomain _domain;
    private SharedAbilityCooldown _sharedCooldown;
    private ThirdPersonCamera _cam;
    private AudioSource _audioSource;

    private Transform _rightHand;
    private Transform _leftHand;

    private float _blueReadyTime;
    private float _redReadyTime;
    private float _purpleReadyTime;
    private bool _isCasting;

    private static readonly int AnimIsCharging = Animator.StringToHash("IsCharging");
    private static readonly int AnimCastOneHand = Animator.StringToHash("CastOneHand");
    private static readonly int AnimCastTwoHand = Animator.StringToHash("CastTwoHand");
    private static readonly int AnimCastInfinity = Animator.StringToHash("CastInfinity");
    private static readonly int AnimCastDomain = Animator.StringToHash("CastDomain");

    public float BlueCooldownRemaining => Mathf.Max(0f, _blueReadyTime - Time.time);
    public float RedCooldownRemaining => Mathf.Max(0f, _redReadyTime - Time.time);
    public float PurpleCooldownRemaining => Mathf.Max(0f, _purpleReadyTime - Time.time);
    public float InfinityCooldownRemaining => _infinity != null ? _infinity.CooldownRemaining : 0f;
    public float VoidCooldownRemaining => _domain != null ? _domain.CooldownRemaining : 0f;

    public float BlueCooldownMax => blueCooldown;
    public float RedCooldownMax => redCooldown;
    public float PurpleCooldownMax => purpleCooldown;
    public float InfinityCooldownMax => _infinity != null ? _infinity.CooldownDuration : 12f;
    public float VoidCooldownMax => _domain != null ? _domain.CooldownDuration : 20f;

    public bool IsInfinityActive => _infinity != null && _infinity.IsActive;
    public bool IsVoidActive => _domain != null && _domain.IsActive;
    public bool IsCasting => _isCasting;
    public float SharedCooldownRemaining => _sharedCooldown != null ? _sharedCooldown.Remaining : 0f;
    public bool PlayerControlsEnabled { get => playerControlsEnabled; set => playerControlsEnabled = value; }
    public Transform AiTarget { get; set; }

    void Awake()
    {
        _animator = GetComponentInChildren<Animator>();
        _health = GetComponent<CharacterHealth>();
        _infinity = GetComponent<InfinityShield>();
        _domain = GetComponent<UnlimitedVoidDomain>();
        _sharedCooldown = GetComponent<SharedAbilityCooldown>();
        if (_sharedCooldown == null) _sharedCooldown = gameObject.AddComponent<SharedAbilityCooldown>();
        _audioSource = GetComponent<AudioSource>();
        if (_audioSource == null)
        {
            _audioSource = gameObject.AddComponent<AudioSource>();
            _audioSource.playOnAwake = false;
        }

        if (_animator != null && _animator.isHuman)
        {
            _rightHand = _animator.GetBoneTransform(HumanBodyBones.RightHand);
            _leftHand = _animator.GetBoneTransform(HumanBodyBones.LeftHand);
        }
    }

    void Start()
    {
        if (Camera.main != null)
        {
            _cam = Camera.main.GetComponent<ThirdPersonCamera>();
        }
    }

    void Update()
    {
        if (CutsceneManager.IsCutsceneActive) return;
        if (!playerControlsEnabled) return;
        if (_health != null && _health.IsDefeated) return;
        if (Keyboard.current == null) return;

        if (Keyboard.current.zKey.wasPressedThisFrame) TryCastBlue();
        else if (Keyboard.current.xKey.wasPressedThisFrame) TryCastRed();
        else if (Keyboard.current.cKey.wasPressedThisFrame) TryCastPurple();
        else if (Keyboard.current.vKey.wasPressedThisFrame) TryCastInfinity();
        else if (Keyboard.current.bKey.wasPressedThisFrame) TryCastVoid();
    }

    public bool TryCastBlue()
    {
        if (_isCasting || (_health != null && _health.IsDefeated) || Time.time < _blueReadyTime) return false;
        if (_sharedCooldown != null && !_sharedCooldown.IsReady) return false;
        _blueReadyTime = Time.time + blueCooldown;
        _sharedCooldown?.Trigger();
        StartCoroutine(CastBlueRoutine());
        return true;
    }

    public bool TryCastRed()
    {
        if (_isCasting || (_health != null && _health.IsDefeated) || Time.time < _redReadyTime) return false;
        if (_sharedCooldown != null && !_sharedCooldown.IsReady) return false;
        _redReadyTime = Time.time + redCooldown;
        _sharedCooldown?.Trigger();
        StartCoroutine(CastRedRoutine());
        return true;
    }

    public bool TryCastPurple()
    {
        if (_isCasting || (_health != null && _health.IsDefeated) || Time.time < _purpleReadyTime) return false;
        if (_sharedCooldown != null && !_sharedCooldown.IsReady) return false;
        _purpleReadyTime = Time.time + purpleCooldown;
        _sharedCooldown?.Trigger();
        StartCoroutine(CastPurpleRoutine());
        return true;
    }

    public bool TryCastInfinity()
    {
        if ((_health != null && _health.IsDefeated) || _infinity == null) return false;
        if (_sharedCooldown != null && !_sharedCooldown.IsReady) return false;
        if (!_infinity.TryActivate()) return false;

        _sharedCooldown?.Trigger();
        _animator?.SetTrigger(AnimCastInfinity);
        PlayClip(infinityActivateClip, 0.8f);
        if (infinityCutscene != null) CutsceneManager.Instance?.TryPlayCutscene(infinityCutscene, transform);
        return true;
    }

    public bool TryCastVoid()
    {
        if ((_health != null && _health.IsDefeated) || _domain == null) return false;
        if (_sharedCooldown != null && !_sharedCooldown.IsReady) return false;
        if (!_domain.TryActivate(_cam)) return false;

        _sharedCooldown?.Trigger();
        _cam?.TriggerCinematicFocus(2.5f, 0.8f, 1.2f);
        _animator?.SetTrigger(AnimCastDomain);
        PlayClip(voidActivateClip, 0.9f);
        if (voidCutscene != null) CutsceneManager.Instance?.TryPlayCutscene(voidCutscene, transform);
        return true;
    }

    public void ResetAllCooldowns()
    {
        StopAllCoroutines();
        _isCasting = false;
        _blueReadyTime = 0f;
        _redReadyTime = 0f;
        _purpleReadyTime = 0f;
        _sharedCooldown?.ResetCooldown();
        _animator?.SetBool(AnimIsCharging, false);
        _infinity?.ResetShield();
        _domain?.ResetDomain();
    }

    private IEnumerator CastBlueRoutine()
    {
        _isCasting = true;
        if (blueCutscene != null && CutsceneManager.Instance != null)
        {
            yield return CutsceneManager.Instance.PlayCutsceneRoutine(blueCutscene, transform);
        }
        _animator?.SetBool(AnimIsCharging, true);
        PlayClip(blueChargeClip, 0.75f);

        GameObject handOrb = SpawnHandOrb(_rightHand != null ? _rightHand : transform, blueCoreMaterial, 0.14f);
        float chargeTime = 0.40f;
        float elapsed = 0f;
        while (elapsed < chargeTime)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / chargeTime);
            if (handOrb != null)
            {
                handOrb.transform.localScale = Vector3.one * Mathf.Lerp(0.12f, 0.30f, t);
            }
            yield return null;
        }

        if (handOrb != null) Destroy(handOrb);
        _animator?.SetBool(AnimIsCharging, false);
        _animator?.SetTrigger(AnimCastOneHand);

        if (_health == null || !_health.IsDefeated)
        {
            Vector3 dir = GetAimDirection();
            Vector3 spawnPos = transform.position + Vector3.up * 1.25f + dir * 1.2f;
            GameObject orb = blueOrbPrefab != null
                ? Instantiate(blueOrbPrefab, spawnPos, Quaternion.LookRotation(dir))
                : CreateFallbackOrb("BlueOrb", spawnPos, blueCoreMaterial, 0.85f);

            BlueOrbAbility ability = orb.GetComponent<BlueOrbAbility>();
            if (ability == null) ability = orb.AddComponent<BlueOrbAbility>();
            ability.Initialize(gameObject, dir, blueDamage, blueActivateClip, _cam);
        }

        _isCasting = false;
    }

    private IEnumerator CastRedRoutine()
    {
        _isCasting = true;
        if (redCutscene != null && CutsceneManager.Instance != null)
        {
            yield return CutsceneManager.Instance.PlayCutsceneRoutine(redCutscene, transform);
        }
        _animator?.SetBool(AnimIsCharging, true);
        PlayClip(redChargeClip, 0.75f);

        GameObject handOrb = SpawnHandOrb(_rightHand != null ? _rightHand : transform, redCoreMaterial, 0.12f);
        float chargeTime = 0.40f;
        float elapsed = 0f;
        while (elapsed < chargeTime)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / chargeTime);
            if (handOrb != null)
            {
                handOrb.transform.localScale = Vector3.one * Mathf.Lerp(0.10f, 0.28f, t);
            }
            yield return null;
        }

        if (handOrb != null) Destroy(handOrb);
        _animator?.SetBool(AnimIsCharging, false);
        _animator?.SetTrigger(AnimCastOneHand);

        if (_health == null || !_health.IsDefeated)
        {
            Vector3 dir = GetAimDirection();
            Vector3 spawnPos = transform.position + Vector3.up * 1.25f + dir * 1.2f;
            GameObject proj = redProjectilePrefab != null
                ? Instantiate(redProjectilePrefab, spawnPos, Quaternion.LookRotation(dir))
                : CreateFallbackOrb("RedProjectile", spawnPos, redCoreMaterial, 0.65f);

            RedProjectileAbility ability = proj.GetComponent<RedProjectileAbility>();
            if (ability == null) ability = proj.AddComponent<RedProjectileAbility>();
            ability.Initialize(gameObject, dir, redMaxDamage, redExplosionClip, _cam);
        }

        _isCasting = false;
    }

    private IEnumerator CastPurpleRoutine()
    {
        _isCasting = true;
        if (purpleCutscene != null && CutsceneManager.Instance != null)
        {
            yield return CutsceneManager.Instance.PlayCutsceneRoutine(purpleCutscene, transform);
        }
        _animator?.SetTrigger(AnimCastTwoHand);
        PlayClip(purpleChargeClip, 0.85f);
        _cam?.TriggerCinematicFocus(-1.2f, 0.25f, 1.15f);

        Transform lAnchor = _leftHand != null ? _leftHand : transform;
        Transform rAnchor = _rightHand != null ? _rightHand : transform;

        GameObject blueSide = SpawnHandOrb(lAnchor, blueCoreMaterial, 0.18f);
        GameObject redSide = SpawnHandOrb(rAnchor, redCoreMaterial, 0.18f);

        // Phase 1: Charge both orbs at spread hands (0.35s)
        float elapsed = 0f;
        while (elapsed < 0.35f)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / 0.35f);
            float scale = Mathf.Lerp(0.18f, 0.34f, t);
            if (blueSide != null) blueSide.transform.localScale = Vector3.one * scale;
            if (redSide != null) redSide.transform.localScale = Vector3.one * scale;
            yield return null;
        }

        // Phase 2: Spiral & converge Blue + Red into center (0.55s)
        if (blueSide != null) blueSide.transform.SetParent(null, true);
        if (redSide != null) redSide.transform.SetParent(null, true);

        elapsed = 0f;
        float convergeTime = 0.55f;
        while (elapsed < convergeTime)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / convergeTime));
            Vector3 dir = GetAimDirection();
            Vector3 convergePos = transform.position + Vector3.up * 1.35f + dir * 1.35f;
            float angle = t * Mathf.PI * 2.0f;
            float spiralRadius = (1f - t) * 0.45f;
            Vector3 spiralOffset = transform.right * (Mathf.Cos(angle) * spiralRadius) + Vector3.up * (Mathf.Sin(angle) * spiralRadius);

            if (blueSide != null)
            {
                blueSide.transform.position = Vector3.Lerp(lAnchor.position, convergePos + spiralOffset, t);
                blueSide.transform.localScale = Vector3.one * Mathf.Lerp(0.34f, 0.52f, t);
            }
            if (redSide != null)
            {
                redSide.transform.position = Vector3.Lerp(rAnchor.position, convergePos - spiralOffset, t);
                redSide.transform.localScale = Vector3.one * Mathf.Lerp(0.34f, 0.52f, t);
            }
            yield return null;
        }

        if (blueSide != null) Destroy(blueSide);
        if (redSide != null) Destroy(redSide);

        // Phase 3: Brief purple core flash before launch (0.14s)
        Vector3 launchDir = GetAimDirection();
        Vector3 corePos = transform.position + Vector3.up * 1.35f + launchDir * 1.4f;
        GameObject flashCore = CreateFallbackOrb("PurpleConvergeCore", corePos, purpleCoreMaterial, 0.65f);
        elapsed = 0f;
        while (elapsed < 0.14f)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / 0.14f);
            if (flashCore != null)
            {
                flashCore.transform.position = transform.position + Vector3.up * 1.35f + GetAimDirection() * 1.4f;
                flashCore.transform.localScale = Vector3.one * Mathf.Lerp(0.65f, 1.30f, t);
            }
            yield return null;
        }
        if (flashCore != null) Destroy(flashCore);

        if (_health == null || !_health.IsDefeated)
        {
            PlayClip(purpleLaunchClip, 0.9f);
            Vector3 dir = GetAimDirection();
            Vector3 spawnPos = transform.position + Vector3.up * 1.35f + dir * 1.4f;
            GameObject purple = hollowPurplePrefab != null
                ? Instantiate(hollowPurplePrefab, spawnPos, Quaternion.LookRotation(dir))
                : CreateFallbackOrb("HollowPurpleProjectile", spawnPos, purpleCoreMaterial, 1.35f);

            HollowPurpleAbility ability = purple.GetComponent<HollowPurpleAbility>();
            if (ability == null) ability = purple.AddComponent<HollowPurpleAbility>();
            ability.Initialize(gameObject, dir, purplePathDamage, purpleImpactDamage, purpleImpactClip, _cam);
        }

        _isCasting = false;
    }

    private Vector3 GetAimDirection()
    {
        if (!playerControlsEnabled && AiTarget != null)
        {
            Vector3 toTarget = AiTarget.position - transform.position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude > 0.001f) return toTarget.normalized;
        }
        Vector3 dir = transform.forward;
        dir.y = 0f;
        return dir.sqrMagnitude > 0.001f ? dir.normalized : Vector3.forward;
    }

    private void PlayClip(AudioClip clip, float volume)
    {
        if (_audioSource != null && clip != null)
        {
            _audioSource.PlayOneShot(clip, volume);
        }
    }

    private static GameObject SpawnHandOrb(Transform parent, Material mat, float scale)
    {
        GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        orb.name = "ChargeOrbFX";
        orb.transform.SetParent(parent, false);
        orb.transform.localPosition = new Vector3(0f, 0.14f, 0.08f);
        orb.transform.localScale = Vector3.one * scale;
        Collider col = orb.GetComponent<Collider>();
        if (col != null) Destroy(col);
        Renderer rend = orb.GetComponent<Renderer>();
        if (rend != null && mat != null) rend.sharedMaterial = mat;
        return orb;
    }

    private static GameObject CreateFallbackOrb(string objName, Vector3 pos, Material mat, float scale)
    {
        GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        orb.name = objName;
        orb.transform.position = pos;
        orb.transform.localScale = Vector3.one * scale;
        Collider col = orb.GetComponent<Collider>();
        if (col != null) Destroy(col);
        Renderer rend = orb.GetComponent<Renderer>();
        if (rend != null && mat != null) rend.sharedMaterial = mat;
        return orb;
    }
}
