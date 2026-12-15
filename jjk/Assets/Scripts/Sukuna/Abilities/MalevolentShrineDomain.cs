using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Sukuna's Domain Expansion: Malevolent Shrine.
/// Transforms the arena into a red-black domain, spawns shrine structures,
/// delivers periodic slashing damage inside the 15m effective range (allowing Gojo to move/escape),
/// and restores the arena cleanly when the domain ends.
/// </summary>
public class MalevolentShrineDomain : MonoBehaviour
{
    [Header("Domain Settings")]
    [SerializeField] private float domainRadius = 15f;
    [SerializeField] private float domainDuration = 6.0f;
    [SerializeField] private float cooldownDuration = 25.0f;
    [SerializeField] private float slashInterval = 0.90f;
    [SerializeField] private float damagePerTick = 8f;

    [Header("Visuals & Audio")]
    [SerializeField] private GameObject shrineDomePrefab;
    [SerializeField] private Material domeMaterial;
    [SerializeField] private Material structureMaterial;
    [SerializeField] private AudioClip activateClip;
    [SerializeField] private AudioClip slashTickClip;
    [SerializeField] private Color domainAmbientColor = new Color(0.24f, 0.03f, 0.04f, 1f);
    [SerializeField] private Color domainFogColor = new Color(0.18f, 0.02f, 0.03f, 1f);
    [SerializeField] private float domainFogDensity = 0.032f;

    private GameObject _domeInstance;
    private GameObject _shrineStructure;
    private Vector3 _domainCenter;
    private float _activeEndTime;
    private float _cooldownEndTime;
    private Coroutine _domainRoutine;
    private AudioSource _audio;

    // Saved environment state
    private bool _savedEnv;
    private Color _origAmbient;
    private bool _origFog;
    private Color _origFogColor;
    private float _origFogDensity;
    private FogMode _origFogMode;
    private Light _mainLight;
    private float _origLightIntensity;
    private Color _origLightColor;

    private readonly Collider[] _buffer = new Collider[16];
    private readonly HashSet<CharacterHealth> _tickHitTargets = new HashSet<CharacterHealth>();

    public bool IsActive { get; private set; }
    public float DomainDuration => domainDuration;
    public float CooldownDuration => cooldownDuration;
    public float DurationRemaining => IsActive ? Mathf.Max(0f, _activeEndTime - Time.time) : 0f;
    public float CooldownRemaining => Mathf.Max(0f, _cooldownEndTime - Time.time);
    public bool CanActivate => !IsActive && Time.time >= _cooldownEndTime;

    void Awake()
    {
        _audio = GetComponent<AudioSource>();
    }

    void OnDisable()
    {
        if (IsActive) EndDomain();
    }

    public bool TryActivate(ThirdPersonCamera cam)
    {
        if (!CanActivate) return false;

        IsActive = true;
        _domainCenter = transform.position;
        _activeEndTime = Time.time + domainDuration;
        _cooldownEndTime = Time.time + cooldownDuration;

        if (_audio != null && activateClip != null)
        {
            _audio.PlayOneShot(activateClip, 0.9f);
        }

        cam?.TriggerCinematicFocus(3.0f, 1.0f, 1.3f);
        cam?.AddShake(0.35f, 0.55f);

        ApplyEnvironmentShift();
        SpawnDomainVisuals();

        if (_domainRoutine != null) StopCoroutine(_domainRoutine);
        _domainRoutine = StartCoroutine(DomainSlashRoutine());
        return true;
    }

    private IEnumerator DomainSlashRoutine()
    {
        float nextTick = Time.time + 0.45f;
        while (Time.time < _activeEndTime)
        {
            if (Time.time >= nextTick)
            {
                nextTick = Time.time + slashInterval;
                PerformDomainSlashTick();
            }
            yield return null;
        }
        EndDomain();
    }

    private void PerformDomainSlashTick()
    {
        _tickHitTargets.Clear();
        int count = Physics.OverlapSphereNonAlloc(_domainCenter, domainRadius, _buffer, ~0, QueryTriggerInteraction.Ignore);
        bool hitAnyone = false;

        for (int i = 0; i < count; i++)
        {
            Collider col = _buffer[i];
            if (col == null) continue;
            if (col.transform == transform || col.transform.IsChildOf(transform)) continue;

            CharacterHealth health = col.GetComponentInParent<CharacterHealth>();
            if (health == null || health.IsDefeated || !_tickHitTargets.Add(health)) continue;

            Vector3 hitPoint = health.transform.position + Vector3.up * 1.15f;
            health.TakeDamage(damagePerTick);
            hitAnyone = true;

            if (SukunaVfxPool.Instance != null)
            {
                SukunaVfxPool.Instance.SpawnSlashBurst(hitPoint + Random.insideUnitSphere * 0.4f,
                    Quaternion.Euler(Random.Range(-45f, 45f), Random.Range(0f, 180f), Random.Range(-45f, 45f)), 1.5f);
            }

            CombatFeedback fb = health.GetComponent<CombatFeedback>();
            fb?.ApplyHitFeedback(Vector3.zero, 0f, hitPoint);
        }

        if (hitAnyone && _audio != null && slashTickClip != null)
        {
            _audio.PlayOneShot(slashTickClip, 0.65f);
        }
    }

    public void EndDomain()
    {
        if (!IsActive) return;

        IsActive = false;
        if (_domainRoutine != null)
        {
            StopCoroutine(_domainRoutine);
            _domainRoutine = null;
        }

        RestoreEnvironment();

        if (_domeInstance != null) { Destroy(_domeInstance); _domeInstance = null; }
        if (_shrineStructure != null) { Destroy(_shrineStructure); _shrineStructure = null; }
    }

    public void ResetDomain()
    {
        EndDomain();
        _cooldownEndTime = 0f;
    }

    private void SpawnDomainVisuals()
    {
        if (shrineDomePrefab != null)
        {
            _domeInstance = Instantiate(shrineDomePrefab, _domainCenter, Quaternion.identity);
            _domeInstance.transform.localScale = Vector3.one * (domainRadius * 2f);
        }
        else
        {
            _domeInstance = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            _domeInstance.name = "MalevolentShrineDome";
            _domeInstance.transform.position = _domainCenter;
            _domeInstance.transform.localScale = Vector3.one * (domainRadius * 2f);
            Collider col = _domeInstance.GetComponent<Collider>();
            if (col != null) Destroy(col);
            Renderer rend = _domeInstance.GetComponent<Renderer>();
            if (rend != null && domeMaterial != null) rend.sharedMaterial = domeMaterial;
        }

        // Shrine torii-like central structure behind Sukuna
        _shrineStructure = new GameObject("MalevolentShrineStructure");
        _shrineStructure.transform.position = _domainCenter - transform.forward * 2.5f;
        _shrineStructure.transform.rotation = transform.rotation;
        CreatePillar(_shrineStructure.transform, new Vector3(-1.6f, 2.2f, 0f), new Vector3(0.45f, 4.4f, 0.45f));
        CreatePillar(_shrineStructure.transform, new Vector3(1.6f, 2.2f, 0f), new Vector3(0.45f, 4.4f, 0.45f));
        CreatePillar(_shrineStructure.transform, new Vector3(0f, 4.3f, 0f), new Vector3(4.6f, 0.45f, 0.6f));
        CreatePillar(_shrineStructure.transform, new Vector3(0f, 3.6f, 0f), new Vector3(3.8f, 0.28f, 0.45f));
    }

    private void CreatePillar(Transform parent, Vector3 localPos, Vector3 localScale)
    {
        GameObject p = GameObject.CreatePrimitive(PrimitiveType.Cube);
        p.transform.SetParent(parent, false);
        p.transform.localPosition = localPos;
        p.transform.localScale = localScale;
        Collider c = p.GetComponent<Collider>();
        if (c != null) Destroy(c);
        Renderer r = p.GetComponent<Renderer>();
        if (r != null && structureMaterial != null) r.sharedMaterial = structureMaterial;
    }

    private void ApplyEnvironmentShift()
    {
        if (!_savedEnv)
        {
            _origAmbient = RenderSettings.ambientLight;
            _origFog = RenderSettings.fog;
            _origFogColor = RenderSettings.fogColor;
            _origFogDensity = RenderSettings.fogDensity;
            _origFogMode = RenderSettings.fogMode;

            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude))
            {
                if (light.type == LightType.Directional)
                {
                    _mainLight = light;
                    _origLightIntensity = light.intensity;
                    _origLightColor = light.color;
                    break;
                }
            }
            _savedEnv = true;
        }

        RenderSettings.ambientLight = domainAmbientColor;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = domainFogColor;
        RenderSettings.fogDensity = domainFogDensity;

        if (_mainLight != null)
        {
            _mainLight.intensity = Mathf.Min(_origLightIntensity, 0.35f);
            _mainLight.color = new Color(1f, 0.25f, 0.25f, 1f);
        }
    }

    private void RestoreEnvironment()
    {
        if (!_savedEnv) return;

        RenderSettings.ambientLight = _origAmbient;
        RenderSettings.fog = _origFog;
        RenderSettings.fogColor = _origFogColor;
        RenderSettings.fogDensity = _origFogDensity;
        RenderSettings.fogMode = _origFogMode;

        if (_mainLight != null)
        {
            _mainLight.intensity = _origLightIntensity;
            _mainLight.color = _origLightColor;
        }
        _savedEnv = false;
    }
}
