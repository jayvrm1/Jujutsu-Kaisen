using UnityEngine;
using UnityEngine.InputSystem;

public class ThirdPersonCamera : MonoBehaviour
{
    [Header("Target")]
    public Transform target;

    [Header("Distance")]
    public float defaultDistance = 5f;
    public float minDistance = 2f;
    public float maxDistance = 10f;
    public float scrollSpeed = 0.5f;

    [Header("Rotation")]
    public float mouseSensitivity = 0.15f;
    public float minPitch = -30f;
    public float maxPitch = 60f;

    [Header("Offset")]
    public float heightOffset = 1.5f;

    [Header("Smoothing")]
    public float positionSmoothing = 0.08f;
    public float collisionPadding = 0.2f;

    [Header("Collision")]
    public LayerMask collisionMask = ~0;

    private float _yaw;
    private float _pitch = 15f;
    private float _currentDistance;
    private Vector3 _smoothVelocity;
    private float _shakeIntensity;
    private float _shakeTimeRemaining;
    private float _shakeDuration;

    private float _cinematicDistOffset;
    private float _cinematicHeightDelta;
    private float _cinematicTimeRemaining;
    private float _cinematicDuration;

    private bool _hasOverride;
    private Vector3 _overridePos;
    private Vector3 _overrideLookAt;
    private bool _yawInitialized;

    public void SetTarget(Transform newTarget, bool snapBehind = true)
    {
        target = newTarget;
        if (_currentDistance <= 0.1f) _currentDistance = defaultDistance;
        if (target != null)
        {
            Vector3 fwd = target.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude > 0.001f)
            {
                _yaw = Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg;
                _yawInitialized = true;
            }
            _pitch = Mathf.Clamp(15f, minPitch, maxPitch);
            _smoothVelocity = Vector3.zero;
            if (snapBehind && !_hasOverride)
            {
                SnapBehindTarget();
            }
        }
    }

    public void SnapBehindTarget()
    {
        if (this == null || target == null) return;
        if (_currentDistance <= 0.1f) _currentDistance = defaultDistance;
        Quaternion rotation = Quaternion.Euler(_pitch, _yaw, 0f);
        Vector3 focusPoint = target.position + Vector3.up * heightOffset;
        Vector3 finalPos = focusPoint - rotation * Vector3.forward * _currentDistance;
        transform.position = finalPos;
        transform.LookAt(focusPoint);
        _smoothVelocity = Vector3.zero;
    }

    public void SetCinematicOverride(Vector3 worldPos, Vector3 lookAtTarget)
    {
        _hasOverride = true;
        _overridePos = worldPos;
        _overrideLookAt = lookAtTarget;
    }

    public void ClearCinematicOverride()
    {
        if (this == null || !_hasOverride) return;
        _hasOverride = false;
        if (target != null)
        {
            Vector3 fwd = target.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude > 0.001f)
            {
                _yaw = Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg;
                _yawInitialized = true;
            }
            _pitch = Mathf.Clamp(15f, minPitch, maxPitch);
            SnapBehindTarget();
        }
    }

    public void AddShake(float intensity, float duration)
    {
        _shakeIntensity = Mathf.Max(_shakeIntensity, intensity);
        _shakeDuration = Mathf.Max(0.01f, duration);
        _shakeTimeRemaining = Mathf.Max(_shakeTimeRemaining, duration);
    }

    public void TriggerCinematicFocus(float distanceOffset, float heightDelta, float duration)
    {
        _cinematicDistOffset = distanceOffset;
        _cinematicHeightDelta = heightDelta;
        _cinematicDuration = Mathf.Max(0.1f, duration);
        _cinematicTimeRemaining = _cinematicDuration;
    }

    void Start()
    {
        _currentDistance = defaultDistance;

        if (target != null && !_yawInitialized)
        {
            Vector3 fwd = target.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude > 0.001f)
            {
                _yaw = Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg;
                _yawInitialized = true;
            }
            if (!_hasOverride) SnapBehindTarget();
        }
    }

    void LateUpdate()
    {
        if (_hasOverride)
        {
            transform.position = Vector3.Lerp(transform.position, _overridePos, Time.deltaTime * 5f);
            transform.LookAt(_overrideLookAt);
            return;
        }

        if (target == null || CutsceneManager.IsCutsceneActive) return;

        HandleInput();
        UpdateCameraPosition();
    }

    private void HandleInput()
    {
        // Lê mouse direto — não depende de SendMessages
        if (Mouse.current != null)
        {
            Vector2 delta = Mouse.current.delta.ReadValue();
            _yaw += delta.x * mouseSensitivity;
            _pitch -= delta.y * mouseSensitivity;
            _pitch = Mathf.Clamp(_pitch, minPitch, maxPitch);

            float scroll = Mouse.current.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                _currentDistance -= scroll * scrollSpeed * Time.deltaTime;
                _currentDistance = Mathf.Clamp(_currentDistance, minDistance, maxDistance);
            }
        }

        // Suporte a gamepad (stick direito)
        if (Gamepad.current != null)
        {
            Vector2 stick = Gamepad.current.rightStick.ReadValue();
            _yaw += stick.x * mouseSensitivity * 8f;
            _pitch -= stick.y * mouseSensitivity * 8f;
            _pitch = Mathf.Clamp(_pitch, minPitch, maxPitch);
        }
    }

    private void UpdateCameraPosition()
    {
        Quaternion rotation = Quaternion.Euler(_pitch, _yaw, 0f);

        float cinFactor = 0f;
        if (_cinematicTimeRemaining > 0f)
        {
            _cinematicTimeRemaining -= Time.deltaTime;
            float norm = Mathf.Clamp01(_cinematicTimeRemaining / Mathf.Max(0.01f, _cinematicDuration));
            cinFactor = Mathf.Sin(norm * Mathf.PI);
        }

        Vector3 focusPoint = target.position + Vector3.up * (heightOffset + _cinematicHeightDelta * cinFactor);
        float targetDist = Mathf.Clamp(_currentDistance + _cinematicDistOffset * cinFactor, minDistance * 0.6f, maxDistance * 1.6f);

        Vector3 desiredPos = focusPoint - rotation * Vector3.forward * targetDist;

        
        float adjustedDistance = targetDist;
        Vector3 dirToCamera = desiredPos - focusPoint;
        if (Physics.Raycast(focusPoint, dirToCamera.normalized, out RaycastHit hit,
            targetDist, collisionMask, QueryTriggerInteraction.Ignore))
        {
            
            if (hit.collider.GetComponent<Terrain>() == null &&
                (target == null || !hit.transform.IsChildOf(target)))
            {
                adjustedDistance = hit.distance - collisionPadding;
                adjustedDistance = Mathf.Max(adjustedDistance, minDistance * 0.5f);
            }
        }

        Vector3 finalPos = focusPoint - rotation * Vector3.forward * adjustedDistance;

        
        transform.position = Vector3.SmoothDamp(transform.position, finalPos, ref _smoothVelocity, positionSmoothing);
        transform.LookAt(focusPoint);

        if (_shakeTimeRemaining > 0f)
        {
            _shakeTimeRemaining -= Time.deltaTime;
            float decay = Mathf.Clamp01(_shakeTimeRemaining / Mathf.Max(0.01f, _shakeDuration));
            transform.position += Random.insideUnitSphere * (_shakeIntensity * decay);
            if (_shakeTimeRemaining <= 0f)
            {
                _shakeIntensity = 0f;
            }
        }
    }
}
