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
    [SerializeField] private float rollDuration = 0.45f;
    [SerializeField] private float iFrameDuration = 0.3f;
    [SerializeField] private float rollStaminaCost = 25f;

    [Header("Movement")]
    [SerializeField] private float shootMoveSpeed = 2.5f;
    [SerializeField] private float healMoveSpeed = 2.8f;
    [SerializeField] private float moveSpeed = 6f;
    [SerializeField] private float rotationSpeed = 12f;

    [Header("Jump & Gravity")]
    [SerializeField] private float jumpHeight = 1.5f;
    [SerializeField] private float horizontalJumpForce = 7f;
    [SerializeField] private float gravity = -20f;

    private const float MovementThreshold = 0.01f;
    private const float GroundedStickVelocity = -2f;
    private const float FullRollSpinDegrees = 360f;

    private Resources _resources;
    private CharacterController _controller;
    private ReadInput _input;
    private PlayerStateMachine _stateMachine;

    private Vector3 _airVelocity;
    private float _verticalVelocity;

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
    }

    private void OnEnable()
    {
        _input.OnJumpPressed += HandleJump;
        _input.OnRollPressed += HandleRoll;
        _resources.OnDied += HandleDied;
    }

    private void OnDisable()
    {
        _input.OnJumpPressed -= HandleJump;
        _input.OnRollPressed -= HandleRoll;
        _resources.OnDied -= HandleDied;
    }

    private void Update()
    {
        if (_stateMachine.IsDead == true)
        {
            return;
        }

        HandleGravity();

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
    }
    private void HandleDied()
    {
        StopAllCoroutines();
        _airVelocity = Vector3.zero;
        _verticalVelocity = 0f;
        _resources.IsInvulnerable = false;

        if (visualModel != null)
        {
            visualModel.localRotation = Quaternion.identity;
        }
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

        if (isMoving == true)
        {
            _stateMachine.SetState(PlayerState.Moving);
            RotateTowardsDirection(moveDirection);
        }
        else
        {
            _stateMachine.SetState(PlayerState.Idle);
        }

        Vector3 finalVelocity = moveDirection * moveSpeed;
        finalVelocity.y = _verticalVelocity;

        _controller.Move(finalVelocity * Time.deltaTime);
    }

    private void HandleRoll()
    {
        if (CanStartRoll() == false)
        {
            return;
        }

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

        float elapsed = 0f;
        while (elapsed < rollDuration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / rollDuration);

            if (elapsed >= iFrameDuration)
            {
                _resources.IsInvulnerable = false;
            }

            Vector3 velocity = rollDirection * rollSpeed;
            velocity.y = _verticalVelocity;
            _controller.Move(velocity * Time.deltaTime);

            if (visualModel != null)
            {
                float spinAngleX = FullRollSpinDegrees * progress;
                visualModel.localRotation = Quaternion.Euler(spinAngleX, 0f, 0f);
            }

            yield return null;
        }

        _resources.IsInvulnerable = false;

        if (visualModel != null)
        {
            visualModel.localRotation = Quaternion.identity;
        }

        _stateMachine.SetState(PlayerState.Idle);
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