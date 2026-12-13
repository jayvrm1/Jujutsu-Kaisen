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

    void Start()
    {
        _currentDistance = defaultDistance;

        if (target != null)
        {
            Vector3 dir = transform.position - target.position;
            _yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        }
    }

    void LateUpdate()
    {
        if (target == null) return;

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

        // Ponto de foco: posição do player + offset vertical
        Vector3 focusPoint = target.position + Vector3.up * heightOffset;

        // Posição desejada atrás do alvo
        Vector3 desiredPos = focusPoint - rotation * Vector3.forward * _currentDistance;

        // Colisão — não atravessa objetos (ignora terrain e player)
        float adjustedDistance = _currentDistance;
        Vector3 dirToCamera = desiredPos - focusPoint;
        if (Physics.Raycast(focusPoint, dirToCamera.normalized, out RaycastHit hit,
            _currentDistance, collisionMask, QueryTriggerInteraction.Ignore))
        {
            // Ignora terreno e o próprio player
            if (hit.collider.GetComponent<Terrain>() == null &&
                (target == null || !hit.transform.IsChildOf(target)))
            {
                adjustedDistance = hit.distance - collisionPadding;
                adjustedDistance = Mathf.Max(adjustedDistance, minDistance * 0.5f);
            }
        }

        Vector3 finalPos = focusPoint - rotation * Vector3.forward * adjustedDistance;

        // Follow suave
        transform.position = Vector3.SmoothDamp(transform.position, finalPos, ref _smoothVelocity, positionSmoothing);
        transform.LookAt(focusPoint);
    }
}
