using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Domain Expansion: Unlimited Void.
/// Creates a large circular domain around Gojo, transforms the arena lighting/fog,
/// traps and disables Sukuna's movement and attacks for the domain duration,
/// and cleanly restores the arena and combat when it ends.
/// </summary>
public class UnlimitedVoidDomain : MonoBehaviour
{
    [Header("Domain Settings")]
    [SerializeField] private float domainRadius = 14f;
    [SerializeField] private float domainDuration = 6.0f;
    [SerializeField] private float cooldownDuration = 20.0f;

    [Header("Visuals")]
    [SerializeField] private GameObject domePrefab;
    [SerializeField] private Material domeMaterial;
    [SerializeField] private Color domainAmbientColor = new Color(0.05f, 0.12f, 0.28f, 1f);
    [SerializeField] private Color domainFogColor = new Color(0.03f, 0.08f, 0.22f, 1f);
    [SerializeField] private float domainFogDensity = 0.035f;

    private GameObject _domeInstance;
    private Vector3 _domainCenter;
    private float _activeEndTime;
    private float _cooldownEndTime;
    private Coroutine _domainRoutine;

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

    private readonly List<SukunaFollow> _stunnedAIs = new List<SukunaFollow>();
    private readonly List<MeleeCombat> _disabledCombats = new List<MeleeCombat>();
    private readonly List<MonoBehaviour> _disabledPlayerBehaviours = new List<MonoBehaviour>();
    private readonly Collider[] _buffer = new Collider[16];

    public bool IsActive { get; private set; }
    public float DomainDuration => domainDuration;
    public float CooldownDuration => cooldownDuration;
    public float DurationRemaining => IsActive ? Mathf.Max(0f, _activeEndTime - Time.time) : 0f;
    public float CooldownRemaining => Mathf.Max(0f, _cooldownEndTime - Time.time);
    public bool CanActivate => !IsActive && Time.time >= _cooldownEndTime;

    void OnDisable()
    {
        if (IsActive)
        {
            EndDomain();
        }
    }

    public bool TryActivate(ThirdPersonCamera cam)
    {
        if (!CanActivate)
        {
            return false;
        }

        IsActive = true;
        _domainCenter = transform.position;
        _activeEndTime = Time.time + domainDuration;
        _cooldownEndTime = Time.time + cooldownDuration;

        cam?.AddShake(0.35f, 0.5f);
        ApplyEnvironmentShift();
        SpawnDome();
        TrapAndDisableEnemies();

        if (_domainRoutine != null) StopCoroutine(_domainRoutine);
        _domainRoutine = StartCoroutine(DomainRoutine());
        return true;
    }

    private IEnumerator DomainRoutine()
    {
        float endTime = _activeEndTime;
        while (Time.time < endTime)
        {
            // Keep trapped enemies inside domain boundary
            for (int i = 0; i < _stunnedAIs.Count; i++)
            {
                if (_stunnedAIs[i] == null) continue;
                Vector3 offset = _stunnedAIs[i].transform.position - _domainCenter;
                offset.y = 0f;
                if (offset.magnitude > domainRadius - 1.0f)
                {
                    Vector3 clamped = _domainCenter + offset.normalized * (domainRadius - 1.0f);
                    clamped.y = _stunnedAIs[i].transform.position.y;
                    if (ArenaBoundary.Instance != null) clamped = ArenaBoundary.Instance.ClampPosition(clamped);
                    UnityEngine.AI.NavMeshAgent agent = _stunnedAIs[i].GetComponent<UnityEngine.AI.NavMeshAgent>();
                    CharacterController cc = _stunnedAIs[i].GetComponent<CharacterController>();
                    if (agent != null && agent.enabled && agent.isOnNavMesh)
                    {
                        agent.Warp(clamped);
                    }
                    else if (cc != null && cc.enabled)
                    {
                        Vector3 delta = clamped - _stunnedAIs[i].transform.position;
                        delta.y = 0f;
                        cc.Move(delta);
                    }
                    else
                    {
                        _stunnedAIs[i].transform.position = clamped;
                    }
                }
            }
            yield return null;
        }

        EndDomain();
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

        ReleaseEnemies();
        RestoreEnvironment();

        if (_domeInstance != null)
        {
            Destroy(_domeInstance);
            _domeInstance = null;
        }
    }

    public void ResetDomain()
    {
        EndDomain();
        _cooldownEndTime = 0f;
    }

    private void TrapAndDisableEnemies()
    {
        _stunnedAIs.Clear();
        _disabledCombats.Clear();
        _disabledPlayerBehaviours.Clear();

        int count = Physics.OverlapSphereNonAlloc(_domainCenter, domainRadius, _buffer, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Collider col = _buffer[i];
            if (col == null) continue;
            if (col.transform == transform || col.transform.IsChildOf(transform)) continue;

            SukunaFollow ai = col.GetComponentInParent<SukunaFollow>();
            if (ai != null && !_stunnedAIs.Contains(ai))
            {
                ai.IsDomainStunned = true;
                _stunnedAIs.Add(ai);
            }

            MeleeCombat combat = col.GetComponentInParent<MeleeCombat>();
            if (combat != null && combat.gameObject != gameObject && !_disabledCombats.Contains(combat))
            {
                combat.IsExternallyDisabled = true;
                _disabledCombats.Add(combat);
            }

            PlayerController pc = col.GetComponentInParent<PlayerController>();
            if (pc != null && pc.gameObject != gameObject && pc.enabled && !_disabledPlayerBehaviours.Contains(pc))
            {
                pc.enabled = false;
                _disabledPlayerBehaviours.Add(pc);
            }

            SukunaBossController boss = col.GetComponentInParent<SukunaBossController>();
            if (boss != null && boss.gameObject != gameObject && boss.enabled && !_disabledPlayerBehaviours.Contains(boss))
            {
                boss.enabled = false;
                _disabledPlayerBehaviours.Add(boss);
            }
        }
    }

    private void ReleaseEnemies()
    {
        foreach (var ai in _stunnedAIs)
        {
            if (ai != null) ai.IsDomainStunned = false;
        }
        foreach (var combat in _disabledCombats)
        {
            if (combat != null) combat.IsExternallyDisabled = false;
        }
        foreach (var mb in _disabledPlayerBehaviours)
        {
            if (mb != null) mb.enabled = true;
        }
        _stunnedAIs.Clear();
        _disabledCombats.Clear();
        _disabledPlayerBehaviours.Clear();
    }

    private void SpawnDome()
    {
        if (domePrefab != null)
        {
            _domeInstance = Instantiate(domePrefab, _domainCenter, Quaternion.identity);
            _domeInstance.transform.localScale = Vector3.one * (domainRadius * 2f);
        }
        else
        {
            _domeInstance = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            _domeInstance.name = "UnlimitedVoidDome";
            _domeInstance.transform.position = _domainCenter;
            _domeInstance.transform.localScale = Vector3.one * (domainRadius * 2f);
            Collider col = _domeInstance.GetComponent<Collider>();
            if (col != null) Destroy(col);
            Renderer rend = _domeInstance.GetComponent<Renderer>();
            if (rend != null && domeMaterial != null)
            {
                rend.sharedMaterial = domeMaterial;
            }
        }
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
            _mainLight.color = new Color(0.45f, 0.7f, 1f, 1f);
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
