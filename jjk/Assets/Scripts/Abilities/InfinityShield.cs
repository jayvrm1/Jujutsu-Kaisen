using System.Collections;
using UnityEngine;

/// <summary>
/// Gojo's Infinity defensive barrier.
/// Blocks incoming enemy melee attacks while active, spawns deflection VFX,
/// and manages active duration + cooldown.
/// </summary>
public class InfinityShield : MonoBehaviour
{
    [Header("Timing")]
    [SerializeField] private float activeDuration = 5.0f;
    [SerializeField] private float cooldownDuration = 12.0f;

    [Header("Visuals")]
    [SerializeField] private GameObject auraPrefab;
    [SerializeField] private Material auraMaterial;

    private GameObject _auraInstance;
    private Animator _animator;
    private float _activeEndTime;
    private float _cooldownEndTime;
    private Coroutine _durationRoutine;
    private Coroutine _auraAnimRoutine;

    private static readonly int AnimDeactivateInfinity = Animator.StringToHash("DeactivateInfinity");
    private static readonly Vector3 AuraTargetScale = new Vector3(1.55f, 2.25f, 1.55f);

    void Awake()
    {
        _animator = GetComponentInChildren<Animator>();
    }

    public bool IsActive { get; private set; }
    public float ActiveDuration => activeDuration;
    public float CooldownDuration => cooldownDuration;
    public float DurationRemaining => IsActive ? Mathf.Max(0f, _activeEndTime - Time.time) : 0f;
    public float CooldownRemaining => Mathf.Max(0f, _cooldownEndTime - Time.time);
    public bool CanActivate => !IsActive && Time.time >= _cooldownEndTime;

    public bool TryActivate()
    {
        if (!CanActivate)
        {
            return false;
        }

        IsActive = true;
        _activeEndTime = Time.time + activeDuration;
        _cooldownEndTime = Time.time + cooldownDuration;

        ShowAura(true);

        if (_durationRoutine != null) StopCoroutine(_durationRoutine);
        _durationRoutine = StartCoroutine(DurationRoutine());
        return true;
    }

    public void Deactivate()
    {
        if (!IsActive) return;

        IsActive = false;
        if (_durationRoutine != null)
        {
            StopCoroutine(_durationRoutine);
            _durationRoutine = null;
        }
        _animator?.SetTrigger(AnimDeactivateInfinity);
        ShowAura(false);
    }

    public void ResetShield()
    {
        IsActive = false;
        _activeEndTime = 0f;
        _cooldownEndTime = 0f;
        if (_durationRoutine != null) { StopCoroutine(_durationRoutine); _durationRoutine = null; }
        if (_auraInstance != null) _auraInstance.SetActive(false);
    }

    public void SpawnDeflectEffect(Vector3 hitPoint)
    {
        GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ring.name = "InfinityDeflectFX";
        ring.transform.position = hitPoint;
        ring.transform.localScale = Vector3.one * 0.35f;

        Collider col = ring.GetComponent<Collider>();
        if (col != null) Destroy(col);

        Renderer rend = ring.GetComponent<Renderer>();
        if (rend != null)
        {
            if (auraMaterial != null)
            {
                rend.sharedMaterial = auraMaterial;
            }
            MaterialPropertyBlock block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", new Color(0.35f, 0.9f, 1f, 0.75f));
            block.SetColor("_EmissionColor", new Color(0.3f, 0.85f, 1f, 1f) * 3f);
            rend.SetPropertyBlock(block);
        }

        StartCoroutine(ExpandAndDestroy(ring, 0.25f, 0.35f, 1.35f));
        Debug.Log("[Infinity] Blocked incoming attack!");
    }

    private IEnumerator DurationRoutine()
    {
        yield return new WaitForSeconds(activeDuration);
        IsActive = false;
        _animator?.SetTrigger(AnimDeactivateInfinity);
        ShowAura(false);
        _durationRoutine = null;
    }

    private void ShowAura(bool show)
    {
        if (show)
        {
            if (_auraInstance == null)
            {
                if (auraPrefab != null)
                {
                    _auraInstance = Instantiate(auraPrefab, transform);
                    _auraInstance.transform.localPosition = new Vector3(0f, 1.0f, 0f);
                }
                else
                {
                    _auraInstance = CreateFallbackAura();
                }
            }
            _auraInstance.SetActive(true);
            if (_auraAnimRoutine != null) StopCoroutine(_auraAnimRoutine);
            _auraAnimRoutine = StartCoroutine(ScaleAuraRoutine(Vector3.zero, AuraTargetScale, 0.22f, false));
        }
        else if (_auraInstance != null && _auraInstance.activeSelf)
        {
            if (_auraAnimRoutine != null) StopCoroutine(_auraAnimRoutine);
            _auraAnimRoutine = StartCoroutine(ScaleAuraRoutine(_auraInstance.transform.localScale, Vector3.zero, 0.22f, true));
        }
    }

    private IEnumerator ScaleAuraRoutine(Vector3 from, Vector3 to, float duration, bool hideOnEnd)
    {
        float elapsed = 0f;
        while (elapsed < duration && _auraInstance != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            _auraInstance.transform.localScale = Vector3.Lerp(from, to, t);
            yield return null;
        }
        if (_auraInstance != null)
        {
            _auraInstance.transform.localScale = to;
            if (hideOnEnd) _auraInstance.SetActive(false);
        }
        _auraAnimRoutine = null;
    }

    private GameObject CreateFallbackAura()
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        obj.name = "InfinityAura";
        obj.transform.SetParent(transform, false);
        obj.transform.localPosition = new Vector3(0f, 1.0f, 0f);
        obj.transform.localScale = new Vector3(1.55f, 2.25f, 1.55f);

        Collider col = obj.GetComponent<Collider>();
        if (col != null) Destroy(col);

        Renderer rend = obj.GetComponent<Renderer>();
        if (rend != null && auraMaterial != null)
        {
            rend.sharedMaterial = auraMaterial;
        }
        return obj;
    }

    private static IEnumerator ExpandAndDestroy(GameObject obj, float duration, float startScale, float endScale)
    {
        float elapsed = 0f;
        while (elapsed < duration && obj != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            obj.transform.localScale = Vector3.one * Mathf.Lerp(startScale, endScale, t);
            yield return null;
        }
        if (obj != null) Destroy(obj);
    }
}
