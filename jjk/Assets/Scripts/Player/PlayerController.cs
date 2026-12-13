using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float walkSpeed = 4f;
    public float runSpeed = 8f;
    public float rotationSpeed = 10f;
    public float gravity = -12f;
    public float jumpHeight = 2.5f;

    [Header("Flutuação (Infinito do Gojo)")]
    public float floatSpeed = 6f;
    public float floatSprintSpeed = 14f;
    public float floatVerticalSpeed = 5f;
    public float floatTransitionSpeed = 3f;

    [Header("Ground Check")]
    public float groundCheckRadius = 0.2f;
    public float groundCheckOffset = 0.05f;
    public LayerMask groundLayer = ~0;

    [Header("Animation")]
    public float animationSmoothing = 0.1f;

    private CharacterController _cc;
    private Animator _animator;
    private Transform _cameraTransform;

    private Vector2 _moveInput;
    private bool _runInput;
    private bool _jumpInput;
    private Vector3 _velocity;
    private bool _isGrounded;
    private float _currentSpeed;
    private bool _isJumping;

    // Flutuação
    private bool _isFloating;
    private float _floatLerpY; // Suaviza transição vertical

    // Animator hashes
    private static readonly int AnimSpeed = Animator.StringToHash("Speed");
    private static readonly int AnimGrounded = Animator.StringToHash("Grounded");
    private static readonly int AnimJump = Animator.StringToHash("Jump");
    private static readonly int AnimTurnDirection = Animator.StringToHash("TurnDirection");

    void Awake()
    {
        _cc = GetComponent<CharacterController>();
        _animator = GetComponentInChildren<Animator>();
    }

    void Start()
    {
        _cameraTransform = Camera.main?.transform;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        HandleFloatToggle();

        if (_isFloating)
        {
            HandleFloatMovement();
        }
        else
        {
            CheckGround();
            HandleMovement();
            HandleGravityAndJump();
        }

        UpdateAnimator();
    }

    // --- Input System callbacks ---

    public void OnMove(InputValue value)
    {
        _moveInput = value.Get<Vector2>();
    }

    public void OnSprint(InputValue value)
    {
        _runInput = value.isPressed;
    }

    public void OnJump(InputValue value)
    {
        if (value.isPressed && _isGrounded && !_isFloating)
            _jumpInput = true;
    }

    // =========================================================
    // FLUTUAÇÃO — Infinito do Gojo
    // =========================================================

    private void HandleFloatToggle()
    {
        // F para ativar/desativar flutuação
        if (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
        {
            _isFloating = !_isFloating;

            if (_isFloating)
            {
                _velocity = Vector3.zero;
                _isJumping = false;
            }
        }
    }

    private void HandleFloatMovement()
    {
        float speed = _runInput ? floatSprintSpeed : floatSpeed;

        // Direção horizontal relativa à câmera
        Vector3 moveDir = Vector3.zero;
        if (_moveInput.sqrMagnitude > 0.01f)
        {
            Vector3 inputDir = new Vector3(_moveInput.x, 0f, _moveInput.y).normalized;

            if (_cameraTransform != null)
            {
                Vector3 camForward = _cameraTransform.forward;
                Vector3 camRight = _cameraTransform.right;
                camForward.y = 0f;
                camRight.y = 0f;
                camForward.Normalize();
                camRight.Normalize();
                inputDir = camForward * inputDir.z + camRight * inputDir.x;
            }

            // Rotação suave na direção do movimento
            Quaternion targetRot = Quaternion.LookRotation(inputDir);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);

            moveDir = inputDir * speed;
            _currentSpeed = Mathf.Lerp(_currentSpeed, speed, Time.deltaTime * 8f);
        }
        else
        {
            _currentSpeed = Mathf.Lerp(_currentSpeed, 0f, Time.deltaTime * 8f);
        }

        // Vertical: Espaço sobe, Ctrl desce
        float verticalInput = 0f;
        if (Keyboard.current != null)
        {
            if (Keyboard.current.spaceKey.isPressed)
                verticalInput = 1f;
            else if (Keyboard.current.leftCtrlKey.isPressed || Keyboard.current.cKey.isPressed)
                verticalInput = -1f;
        }

        // Suaviza subida/descida
        _floatLerpY = Mathf.Lerp(_floatLerpY, verticalInput * floatVerticalSpeed, Time.deltaTime * floatTransitionSpeed);

        // Hover suave (oscilação sutil como no anime)
        float hover = Mathf.Sin(Time.time * 1.5f) * 0.15f;

        moveDir.y = _floatLerpY + hover;

        _cc.Move(moveDir * Time.deltaTime);
    }

    // =========================================================
    // MOVIMENTO NO CHÃO
    // =========================================================

    private void CheckGround()
    {
        Vector3 checkPos = transform.position + Vector3.down * groundCheckOffset;
        _isGrounded = Physics.CheckSphere(checkPos, groundCheckRadius, groundLayer, QueryTriggerInteraction.Ignore);

        if (_isGrounded && _velocity.y < 0f)
            _velocity.y = -6f;
    }

    private void HandleMovement()
    {
        Vector3 inputDir = new Vector3(_moveInput.x, 0f, _moveInput.y).normalized;

        if (inputDir.sqrMagnitude < 0.01f)
        {
            _currentSpeed = Mathf.Lerp(_currentSpeed, 0f, Time.deltaTime * 10f);
            _cc.Move((_velocity) * Time.deltaTime);
            return;
        }

        // Camera-relative direction
        if (_cameraTransform != null)
        {
            Vector3 camForward = _cameraTransform.forward;
            Vector3 camRight = _cameraTransform.right;
            camForward.y = 0f;
            camRight.y = 0f;
            camForward.Normalize();
            camRight.Normalize();
            inputDir = camForward * inputDir.z + camRight * inputDir.x;
        }

        // Rotate towards movement direction
        Quaternion targetRot = Quaternion.LookRotation(inputDir);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);

        // Move
        float targetSpeed = _runInput ? runSpeed : walkSpeed;
        _currentSpeed = Mathf.Lerp(_currentSpeed, targetSpeed, Time.deltaTime * 10f);
        Vector3 move = inputDir * _currentSpeed + _velocity;
        _cc.Move(move * Time.deltaTime);
    }

    private void HandleGravityAndJump()
    {
        if (_jumpInput)
        {
            _velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            _jumpInput = false;
            _isJumping = true;
            _animator?.CrossFadeInFixedTime("Jump", 0.05f);
        }

        if (_isJumping && _isGrounded && _velocity.y <= 0f)
            _isJumping = false;

        _velocity.y += gravity * Time.deltaTime;
    }

    // =========================================================
    // ANIMATOR
    // =========================================================

    private void UpdateAnimator()
    {
        if (_animator == null) return;

        float normalizedSpeed = _currentSpeed / runSpeed;

        if (_isFloating)
        {
            // Flutuando: sempre idle, sem animação de andar/correr
            _animator.SetFloat(AnimSpeed, 0f, 0.2f, Time.deltaTime);
            _animator.SetBool(AnimGrounded, true);
            return;
        }
        else
        {
            _animator.SetFloat(AnimSpeed, normalizedSpeed, animationSmoothing, Time.deltaTime);
            _animator.SetBool(AnimGrounded, _isGrounded);
        }

        // Direção de curva
        float turnDir = 0f;
        if (_moveInput.sqrMagnitude > 0.01f)
        {
            Vector3 inputDir = new Vector3(_moveInput.x, 0f, _moveInput.y).normalized;
            if (_cameraTransform != null)
            {
                Vector3 camFwd = _cameraTransform.forward;
                Vector3 camRight = _cameraTransform.right;
                camFwd.y = 0f; camRight.y = 0f;
                camFwd.Normalize(); camRight.Normalize();
                inputDir = camFwd * inputDir.z + camRight * inputDir.x;
            }
            turnDir = Vector3.SignedAngle(transform.forward, inputDir, Vector3.up) / 180f;
        }
        _animator.SetFloat(AnimTurnDirection, turnDir, 0.1f, Time.deltaTime);
    }
}
