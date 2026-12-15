using System.Collections;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Provides reusable combat feedback: brief hit flash, procedural hit flinch,
/// knockback (compatible with CharacterController and NavMeshAgent),
/// small impact VFX burst, and procedural punch/impact audio.
/// </summary>
public class CombatFeedback : MonoBehaviour
{
    [Header("Hit Flash")]
    [SerializeField] private Color hitFlashColor = new Color(1f, 0.25f, 0.2f, 1f);
    [SerializeField] private float hitFlashDuration = 0.12f;

    [Header("Hit Reaction")]
    [SerializeField] private float flinchAngle = 14f;
    [SerializeField] private float flinchDuration = 0.16f;

    [Header("Knockback")]
    [SerializeField] private float knockbackDuration = 0.12f;

    [Header("Impact VFX")]
    [SerializeField] private Color impactColor = new Color(1f, 0.85f, 0.3f, 1f);

    [Header("Audio (Optional Overrides)")]
    [SerializeField] private AudioClip swingClip;
    [SerializeField] private AudioClip hitClip;

    private Renderer[] _renderers;
    private MaterialPropertyBlock _propBlock;
    private CharacterController _cc;
    private NavMeshAgent _agent;
    private CharacterHealth _health;
    private AudioSource _audioSource;
    private Transform _visualRoot;

    private Coroutine _flashRoutine;
    private Coroutine _flinchRoutine;
    private Coroutine _knockbackRoutine;

    private static AudioClip _defaultSwingClip;
    private static AudioClip _defaultHitClip;
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    void Awake()
    {
        _renderers = GetComponentsInChildren<Renderer>(true);
        _propBlock = new MaterialPropertyBlock();
        _cc = GetComponent<CharacterController>();
        _agent = GetComponent<NavMeshAgent>();
        _health = GetComponent<CharacterHealth>();
        _visualRoot = transform;

        _audioSource = GetComponent<AudioSource>();
        if (_audioSource == null)
        {
            _audioSource = gameObject.AddComponent<AudioSource>();
            _audioSource.playOnAwake = false;
            _audioSource.spatialBlend = 0.5f;
        }

        EnsureDefaultClips();
    }

    void OnEnable()
    {
        if (_health != null)
        {
            _health.OnDefeated += HandleDefeated;
        }
    }

    void OnDisable()
    {
        if (_health != null)
        {
            _health.OnDefeated -= HandleDefeated;
        }
    }

    public void PlaySwingSound()
    {
        if (_audioSource == null) return;
        AudioClip clip = swingClip != null ? swingClip : _defaultSwingClip;
        if (clip != null)
        {
            _audioSource.PlayOneShot(clip, 0.45f);
        }
    }

    public void ApplyHitFeedback(Vector3 knockbackDirection, float knockbackDistance, Vector3 hitPoint)
    {
        if (_audioSource != null)
        {
            AudioClip clip = hitClip != null ? hitClip : _defaultHitClip;
            if (clip != null)
            {
                _audioSource.PlayOneShot(clip, 0.7f);
            }
        }

        SpawnImpactEffect(hitPoint);

        if (_flashRoutine != null) StopCoroutine(_flashRoutine);
        _flashRoutine = StartCoroutine(HitFlashRoutine());

        if (_flinchRoutine != null) StopCoroutine(_flinchRoutine);
        _flinchRoutine = StartCoroutine(FlinchRoutine());

        knockbackDirection.y = 0f;
        if (knockbackDirection.sqrMagnitude > 0.001f && knockbackDistance > 0f)
        {
            if (_knockbackRoutine != null) StopCoroutine(_knockbackRoutine);
            _knockbackRoutine = StartCoroutine(KnockbackRoutine(knockbackDirection.normalized, knockbackDistance));
        }
    }

    private void HandleDefeated()
    {
        if (_agent != null && _agent.isOnNavMesh)
        {
            _agent.isStopped = true;
            _agent.ResetPath();
        }
    }

    private IEnumerator HitFlashRoutine()
    {
        SetFlash(true);
        yield return new WaitForSeconds(hitFlashDuration);
        SetFlash(false);
        _flashRoutine = null;
    }

    private void SetFlash(bool active)
    {
        if (_renderers == null) return;

        foreach (Renderer rend in _renderers)
        {
            if (rend == null) continue;
            rend.GetPropertyBlock(_propBlock);
            if (active)
            {
                _propBlock.SetColor(BaseColorId, hitFlashColor);
                _propBlock.SetColor(ColorId, hitFlashColor);
                _propBlock.SetColor(EmissionColorId, hitFlashColor * 1.4f);
            }
            else
            {
                _propBlock.Clear();
            }
            rend.SetPropertyBlock(_propBlock);
        }
    }

    private IEnumerator FlinchRoutine()
    {
        Quaternion originalLocal = _visualRoot.localRotation;
        float half = flinchDuration * 0.5f;
        float elapsed = 0f;

        while (elapsed < half)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / half);
            _visualRoot.localRotation = originalLocal * Quaternion.Euler(-flinchAngle * t, 0f, 0f);
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < half)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / half);
            _visualRoot.localRotation = originalLocal * Quaternion.Euler(-flinchAngle * (1f - t), 0f, 0f);
            yield return null;
        }

        _visualRoot.localRotation = originalLocal;
        _flinchRoutine = null;
    }

    private IEnumerator KnockbackRoutine(Vector3 dir, float totalDistance)
    {
        float elapsed = 0f;
        float speed = totalDistance / Mathf.Max(0.01f, knockbackDuration);

        while (elapsed < knockbackDuration)
        {
            float step = speed * Time.deltaTime;
            Vector3 delta = dir * step;
            if (ArenaBoundary.Instance != null)
            {
                delta = ArenaBoundary.Instance.ClampDelta(transform.position, delta);
            }

            if (_cc != null && _cc.enabled)
            {
                _cc.Move(delta);
            }
            else if (_agent != null && _agent.enabled && _agent.isOnNavMesh)
            {
                _agent.Move(delta);
            }
            else
            {
                transform.position += delta;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        _knockbackRoutine = null;
    }

    private void SpawnImpactEffect(Vector3 hitPoint)
    {
        GameObject fx = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        fx.name = "PunchImpactFX";
        fx.transform.position = hitPoint;
        fx.transform.localScale = Vector3.one * 0.25f;

        Collider col = fx.GetComponent<Collider>();
        if (col != null) Destroy(col);

        Renderer rend = fx.GetComponent<Renderer>();
        if (rend != null)
        {
            MaterialPropertyBlock block = new MaterialPropertyBlock();
            block.SetColor(BaseColorId, impactColor);
            block.SetColor(ColorId, impactColor);
            block.SetColor(EmissionColorId, impactColor * 2.5f);
            rend.SetPropertyBlock(block);
        }

        StartCoroutine(AnimateImpactEffect(fx));
    }

    private static IEnumerator AnimateImpactEffect(GameObject fx)
    {
        float duration = 0.22f;
        float elapsed = 0f;
        Vector3 startScale = Vector3.one * 0.22f;
        Vector3 endScale = Vector3.one * 0.75f;

        while (elapsed < duration && fx != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            fx.transform.localScale = Vector3.Lerp(startScale, endScale, t);
            yield return null;
        }

        if (fx != null) Destroy(fx);
    }

    private static void EnsureDefaultClips()
    {
        if (_defaultSwingClip == null)
        {
            _defaultSwingClip = CreateProceduralClip("PunchSwing", 0.14f, 220f, 90f);
        }
        if (_defaultHitClip == null)
        {
            _defaultHitClip = CreateProceduralClip("PunchHit", 0.16f, 150f, 55f);
        }
    }

    private static AudioClip CreateProceduralClip(string clipName, float duration, float startFreq, float endFreq)
    {
        int sampleRate = 22050;
        int sampleCount = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleCount;
            float env = 1f - t;
            float freq = Mathf.Lerp(startFreq, endFreq, t);
            float phase = 2f * Mathf.PI * freq * ((float)i / sampleRate);
            float noise = (Mathf.PerlinNoise(i * 0.15f, 0f) - 0.5f) * 0.4f;
            samples[i] = (Mathf.Sin(phase) * 0.6f + noise) * env * env;
        }

        AudioClip clip = AudioClip.Create(clipName, sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
