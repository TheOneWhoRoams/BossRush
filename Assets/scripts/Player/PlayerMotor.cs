using System;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(ReadInput))]
[RequireComponent(typeof(PlayerStateMachine))]
[RequireComponent(typeof(Resources))]
public class PlayerMotor : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private Transform visualModel;

    [Header("Roll")]
    [SerializeField] private float rollSpeed = 10f;
    [SerializeField] private float rollDuration = 0.50f;
    [SerializeField] private float iFrameDuration = 0.30f;
    [SerializeField] private float rollStaminaCost = 25f;
    [SerializeField] private float rollLeapStartMultiplier = 1.45f;
    [SerializeField] private float rollLeapEndMultiplier = 0.98f;
    [SerializeField] private float rollRecoveryStartMultiplier = 0.92f;
    [SerializeField] private float rollInputBufferDuration = 0.15f;

    [Header("Movement")]
    [SerializeField] private float shootMoveSpeed = 2.5f;
    [SerializeField] private float healMoveSpeed = 2.8f;
    [SerializeField] private float moveSpeed = 6f;
    [SerializeField] private float sprintSpeed = 9.5f;
    [SerializeField] private float sprintStaminaCostPerSecond = 18f;
    [SerializeField] private float rotationSpeed = 12f;

    [Header("Jump & Gravity")]
    [SerializeField] private float jumpHeight = 1.5f;
    [SerializeField] private float horizontalJumpForce = 7f;
    [SerializeField] private float gravity = -20f;

    [Header("Stagger & Knockback")]
    [SerializeField] private float staggerDuration = 1.2f;
    [SerializeField] private float knockbackGroundDrag = 28f;
    [SerializeField] private float knockbackAirDrag = 2f;
    [SerializeField] private Color staggerTintColor = Color.red;

    private const float MovementThreshold = 0.01f;
    private const float GroundedStickVelocity = -2f;

    private Resources _resources;
    private CharacterController _controller;
    private ReadInput _input;
    private PlayerStateMachine _stateMachine;

    private Vector3 _airVelocity;
    private Vector3 _knockbackVelocity;
    private float _verticalVelocity;
    private bool _isInRollIFrames;
    private bool _isInRollRecovery;
    private float _rollLeapProgress;
    private float _rollRecoveryProgress;
    private float _bufferedRollExpireTime;

    public bool IsInRollIFrames
    {
        get { return _isInRollIFrames; }
    }

    public bool IsInRollRecovery
    {
        get { return _isInRollRecovery; }
    }

    public float RollLeapProgress
    {
        get { return _rollLeapProgress; }
    }

    public float RollRecoveryProgress
    {
        get { return _rollRecoveryProgress; }
    }

    public float MoveSpeed
    {
        get { return moveSpeed; }
    }

    public float SprintSpeed
    {
        get { return sprintSpeed; }
    }

    public event Action OnRollSkidStarted;

    private Renderer[] _visualRenderers;
    private MaterialPropertyBlock _staggerPropertyBlock;
    private int _baseColorPropertyId;
    private int _legacyColorPropertyId;

    private void Awake()
    {
        _resources = GetComponent<Resources>();
        _controller = GetComponent<CharacterController>();
        _input = GetComponent<ReadInput>();
        _stateMachine = GetComponent<PlayerStateMachine>();

        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }

        InitializeStaggerVisuals();
    }

    private void OnEnable()
    {
        _input.OnJumpPressed += HandleJump;
        _input.OnRollPressed += HandleRoll;
        _resources.OnDied += HandleDied;
        _resources.OnPoiseBroken += HandlePoiseBroken;
    }

    private void OnDisable()
    {
        _input.OnJumpPressed -= HandleJump;
        _input.OnRollPressed -= HandleRoll;
        _resources.OnDied -= HandleDied;
        _resources.OnPoiseBroken -= HandlePoiseBroken;

        _knockbackVelocity = Vector3.zero;
        _bufferedRollExpireTime = 0f;
        ResetRollStateAndVisualModel();
        ClearStaggerVisual();
    }

    private void Update()
    {
        if (_stateMachine.IsDead == true)
        {
            return;
        }

        HandleGravity();

        if (_stateMachine.IsStaggered == true)
        {
            HandleStaggerMovement();
            return;
        }

        if (TryConsumeBufferedRoll() == true)
        {
            return;
        }

        if (_stateMachine.CurrentState == PlayerState.Airborne)
        {
            HandleAirborneMovement();
            return;
        }

        if (_stateMachine.IsShooting == true)
        {
            HandleShootingMovement();
            return;
        }
        if (_stateMachine.IsHealing == true)
        {
            HandleHealingMovement();
            return;
        }

        if (_stateMachine.CanMoveXZ == true)
        {
            HandleGroundMovement();
        }
        else if (_stateMachine.CurrentState == PlayerState.Attacking)
        {
            HandleAttackAirborneGravity();
        }
    }

    private void HandleAttackAirborneGravity()
    {
        if (_controller.isGrounded == true && _verticalVelocity <= 0f)
        {
            _airVelocity = Vector3.zero;
            return;
        }

        Vector3 finalVelocity = _airVelocity;
        finalVelocity.y = _verticalVelocity;
        _controller.Move(finalVelocity * Time.deltaTime);

        if (_controller.isGrounded == true && _verticalVelocity <= 0f)
        {
            _airVelocity = Vector3.zero;
        }
    }

    public void ApplyKnockback(Vector3 horizontalDirection, float horizontalForce, float upwardForce)
    {
        if (_stateMachine.IsDead == true)
        {
            return;
        }

        if (_resources.CanTakeDamage() == false)
        {
            return;
        }

        Vector3 flatDirection = horizontalDirection;
        flatDirection.y = 0f;

        if (flatDirection.sqrMagnitude < MovementThreshold)
        {
            flatDirection = -transform.forward;
            flatDirection.y = 0f;
        }

        if (flatDirection.sqrMagnitude >= MovementThreshold)
        {
            flatDirection.Normalize();
        }

        if (horizontalForce < 0f)
        {
            horizontalForce = 0f;
        }

        _knockbackVelocity = flatDirection * horizontalForce;

        if (upwardForce > 0f)
        {
            _verticalVelocity = upwardForce;
        }
    }

    private void HandlePoiseBroken()
    {
        if (_stateMachine.IsDead == true)
        {
            return;
        }

        StopAllCoroutines();
        _airVelocity = Vector3.zero;
        _bufferedRollExpireTime = 0f;
        _resources.IsInvulnerable = false;
        ResetRollStateAndVisualModel();

        _stateMachine.SetState(PlayerState.Staggered);
        ApplyStaggerVisual();
        StartCoroutine(StaggerRoutine());
    }

    private IEnumerator StaggerRoutine()
    {
        float duration = staggerDuration;
        if (duration < 0f)
        {
            duration = 0f;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed = elapsed + Time.deltaTime;
            yield return null;
        }

        ClearStaggerVisual();
        _knockbackVelocity = Vector3.zero;
        _resources.RestorePoise();
        _stateMachine.EndStagger(_controller.isGrounded);
    }

    private void HandleStaggerMovement()
    {
        Vector3 finalVelocity = _knockbackVelocity;
        finalVelocity.y = _verticalVelocity;

        _controller.Move(finalVelocity * Time.deltaTime);

        float drag;
        bool isOnGround = _controller.isGrounded == true && _verticalVelocity <= 0f;
        if (isOnGround == true)
        {
            drag = knockbackGroundDrag;
        }
        else
        {
            drag = knockbackAirDrag;
        }

        _knockbackVelocity = Vector3.MoveTowards(_knockbackVelocity, Vector3.zero, drag * Time.deltaTime);
    }

    private void InitializeStaggerVisuals()
    {
        _staggerPropertyBlock = new MaterialPropertyBlock();
        _baseColorPropertyId = Shader.PropertyToID("_BaseColor");
        _legacyColorPropertyId = Shader.PropertyToID("_Color");

        if (visualModel != null)
        {
            _visualRenderers = visualModel.GetComponentsInChildren<Renderer>(true);
        }
        else
        {
            _visualRenderers = new Renderer[0];
        }
    }

    private void ApplyStaggerVisual()
    {
        if (_visualRenderers == null || _staggerPropertyBlock == null)
        {
            return;
        }

        _staggerPropertyBlock.Clear();
        _staggerPropertyBlock.SetColor(_baseColorPropertyId, staggerTintColor);
        _staggerPropertyBlock.SetColor(_legacyColorPropertyId, staggerTintColor);

        for (int i = 0; i < _visualRenderers.Length; i++)
        {
            Renderer currentRenderer = _visualRenderers[i];
            if (currentRenderer != null)
            {
                currentRenderer.SetPropertyBlock(_staggerPropertyBlock);
            }
        }
    }

    private void ClearStaggerVisual()
    {
        if (_visualRenderers == null)
        {
            return;
        }

        for (int i = 0; i < _visualRenderers.Length; i++)
        {
            Renderer currentRenderer = _visualRenderers[i];
            if (currentRenderer != null)
            {
                currentRenderer.SetPropertyBlock(null);
            }
        }
    }

    private void HandleDied()
    {
        StopAllCoroutines();
        _airVelocity = Vector3.zero;
        _knockbackVelocity = Vector3.zero;
        _verticalVelocity = 0f;
        _bufferedRollExpireTime = 0f;
        _resources.IsInvulnerable = false;
        ResetRollStateAndVisualModel();
        ClearStaggerVisual();
    }

    private void HandleHealingMovement()
    {
        Vector3 moveDirection = GetCameraRelativeMoveDir();
        bool isMoving = moveDirection.sqrMagnitude > MovementThreshold;

        if (isMoving == true)
        {
            RotateTowardsDirection(moveDirection);
        }

        Vector3 finalVelocity = moveDirection * healMoveSpeed;
        finalVelocity.y = _verticalVelocity;

        _controller.Move(finalVelocity * Time.deltaTime);
    }
    private bool CanStartRoll()
    {
        if (_stateMachine.CanRoll == false)
        {
            return false;
        }

        if (_controller.isGrounded == false)
        {
            return false;
        }

        if (_resources.HasStamina() == false)
        {
            return false;
        }

        return true;
    }

    private bool CanStartJump()
    {
        if (_stateMachine.CanJump == false)
        {
            return false;
        }

        if (_controller.isGrounded == false)
        {
            return false;
        }

        return true;
    }

    private void HandleAirborneMovement()
    {
        Vector3 finalVelocity = _airVelocity;
        finalVelocity.y = _verticalVelocity;

        _controller.Move(finalVelocity * Time.deltaTime);

        bool hasLanded = _controller.isGrounded == true && _verticalVelocity <= 0f;
        if (hasLanded == true)
        {
            _airVelocity = Vector3.zero;
            _stateMachine.SetState(PlayerState.Idle);
        }
    }

    private void HandleShootingMovement()
    {
        Vector3 moveDirection = GetCameraRelativeMoveDir();

        if (cameraTransform != null)
        {
            Vector3 cameraForward = cameraTransform.forward;
            cameraForward.y = 0f;

            if (cameraForward.sqrMagnitude > MovementThreshold)
            {
                RotateTowardsDirection(cameraForward);
            }
        }

        Vector3 finalVelocity = moveDirection * shootMoveSpeed;
        finalVelocity.y = _verticalVelocity;

        _controller.Move(finalVelocity * Time.deltaTime);
    }

    private void HandleGroundMovement()
    {
        Vector3 moveDirection = GetCameraRelativeMoveDir();
        bool isMoving = moveDirection.sqrMagnitude > MovementThreshold;
        float activeSpeed = moveSpeed;

        if (isMoving == true)
        {
            bool wantsSprint = _input.IsSprintHeld == true && _stateMachine.CanSprint(_resources.CurrentStamina) == true;
            if (wantsSprint == true)
            {
                _stateMachine.SetState(PlayerState.Sprinting);
                _resources.SpendStamina(sprintStaminaCostPerSecond * Time.deltaTime);
                activeSpeed = sprintSpeed;
            }
            else
            {
                _stateMachine.SetState(PlayerState.Moving);
            }

            RotateTowardsDirection(moveDirection);
        }
        else
        {
            _stateMachine.SetState(PlayerState.Idle);
        }

        Vector3 finalVelocity = moveDirection * activeSpeed;
        finalVelocity.y = _verticalVelocity;

        _controller.Move(finalVelocity * Time.deltaTime);
    }

    private void HandleRoll()
    {
        if (CanStartRoll() == true)
        {
            _bufferedRollExpireTime = 0f;
            StartRollFromCurrentInput();
            return;
        }

        if (rollInputBufferDuration > 0f && _stateMachine.IsDead == false && _stateMachine.IsStaggered == false)
        {
            _bufferedRollExpireTime = Time.time + rollInputBufferDuration;
        }
    }

    private bool TryConsumeBufferedRoll()
    {
        if (_bufferedRollExpireTime <= 0f)
        {
            return false;
        }

        if (Time.time > _bufferedRollExpireTime)
        {
            _bufferedRollExpireTime = 0f;
            return false;
        }

        if (CanStartRoll() == false)
        {
            return false;
        }

        _bufferedRollExpireTime = 0f;
        StartRollFromCurrentInput();
        return true;
    }

    private void StartRollFromCurrentInput()
    {
        Vector3 rollDirection = GetCameraRelativeMoveDir();

        // Roll forward if no movement keys are held
        if (rollDirection.sqrMagnitude < MovementThreshold)
        {
            rollDirection = transform.forward;
        }

        rollDirection.Normalize();
        transform.rotation = Quaternion.LookRotation(rollDirection);

        StartCoroutine(RollRoutine(rollDirection));
    }

    private IEnumerator RollRoutine(Vector3 rollDirection)
    {
        _stateMachine.SetState(PlayerState.Rolling);
        _resources.SpendStamina(rollStaminaCost);
        _resources.IsInvulnerable = true;

        float totalDuration = rollDuration;
        if (totalDuration < 0.1f)
        {
            totalDuration = 0.1f;
        }

        float leapDuration = Mathf.Clamp(iFrameDuration, 0.05f, totalDuration);
        float recoveryDuration = totalDuration - leapDuration;

        // Phase 1: Front-loaded tucked leap (exact i-frame window)
        _isInRollIFrames = true;
        _isInRollRecovery = false;
        _rollLeapProgress = 0f;
        _rollRecoveryProgress = 0f;

        float leapElapsed = 0f;
        while (leapElapsed < leapDuration)
        {
            float dt = Time.deltaTime;
            leapElapsed = leapElapsed + dt;
            float leapT = Mathf.Clamp01(leapElapsed / leapDuration);
            _rollLeapProgress = leapT;

            float speedMultiplier = Mathf.Lerp(rollLeapStartMultiplier, rollLeapEndMultiplier, leapT);
            Vector3 velocity = rollDirection * (rollSpeed * speedMultiplier);
            velocity.y = _verticalVelocity;
            _controller.Move(velocity * dt);

            yield return null;
        }

        // Exact frame i-frames end: plant feet into grounded skid-recovery
        _resources.IsInvulnerable = false;
        _isInRollIFrames = false;
        _rollLeapProgress = 1f;

        // Phase 2: Grounded skid deceleration & stand-up recovery (vulnerable)
        if (recoveryDuration > 0.001f)
        {
            _isInRollRecovery = true;
            _rollRecoveryProgress = 0f;

            if (OnRollSkidStarted != null)
            {
                OnRollSkidStarted.Invoke();
            }

            float recoveryElapsed = 0f;
            while (recoveryElapsed < recoveryDuration)
            {
                float dt = Time.deltaTime;
                recoveryElapsed = recoveryElapsed + dt;
                float recT = Mathf.Clamp01(recoveryElapsed / recoveryDuration);
                _rollRecoveryProgress = recT;

                float decay = 1f - recT;
                float speedMultiplier = rollRecoveryStartMultiplier * decay * (1f - (0.20f * recT));
                Vector3 velocity = rollDirection * (rollSpeed * speedMultiplier);
                velocity.y = _verticalVelocity;
                _controller.Move(velocity * dt);

                yield return null;
            }
        }

        ResetRollStateAndVisualModel();
        _stateMachine.SetState(PlayerState.Idle);
        TryConsumeBufferedRoll();
    }

    private void ResetRollStateAndVisualModel()
    {
        _isInRollIFrames = false;
        _isInRollRecovery = false;
        _rollLeapProgress = 0f;
        _rollRecoveryProgress = 0f;

        if (visualModel != null)
        {
            visualModel.localPosition = Vector3.zero;
            visualModel.localRotation = Quaternion.identity;
            visualModel.localScale = Vector3.one;
        }
    }

    private void HandleGravity()
    {
        // Small downward push keeps CharacterController.isGrounded reliably snapped to the floor
        if (_controller.isGrounded == true && _verticalVelocity < 0f)
        {
            _verticalVelocity = GroundedStickVelocity;
        }

        _verticalVelocity += gravity * Time.deltaTime;
    }

    private void HandleJump()
    {
        if (CanStartJump() == false)
        {
            return;
        }

        Vector3 moveDirection = GetCameraRelativeMoveDir();
        _airVelocity = moveDirection * horizontalJumpForce;

        // Standard physics formula (v = sqrt(-2 * g * h)) to reach exact jumpHeight
        _verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);

        _stateMachine.SetState(PlayerState.Airborne);
    }

    private void RotateTowardsDirection(Vector3 direction)
    {
        Quaternion targetRotation = Quaternion.LookRotation(direction);
        float turnStep = rotationSpeed * Time.deltaTime;
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, turnStep);
    }

    private Vector3 GetCameraRelativeMoveDir()
    {
        if (cameraTransform == null)
        {
            return Vector3.zero;
        }

        Vector2 moveInput = _input.MoveInput;

        Vector3 cameraForward = cameraTransform.forward;
        Vector3 cameraRight = cameraTransform.right;
        cameraForward.y = 0f;
        cameraRight.y = 0f;

        Vector3 forwardMovement = cameraForward.normalized * moveInput.y;
        Vector3 rightMovement = cameraRight.normalized * moveInput.x;
        Vector3 combinedDirection = forwardMovement + rightMovement;

        return Vector3.ClampMagnitude(combinedDirection, 1f);
    }
}