using System;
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
    [SerializeField] private float lockedMoveSpeedMultiplier = 1.0f;
    [SerializeField] private float sprintSpeed = 9.5f;
    [SerializeField] private float sprintStaminaCostPerSecond = 18f;
    [SerializeField] private float rotationSpeed = 12f;
    [SerializeField] private float lockOnFacingSpeed = 16f;

    [Header("Jump & Gravity")]
    [SerializeField] private float jumpHeight = 1.5f;
    [SerializeField] private float horizontalJumpForce = 7f;
    [SerializeField] private float jumpStaminaCost = 15f;
    [SerializeField] private float gravity = -20f;

    [Header("Stagger & Knockback")]
    [SerializeField] private float staggerDuration = 1.2f;
    [SerializeField] private float knockbackGroundDrag = 28f;
    [SerializeField] private float knockbackAirDrag = 2f;
    [SerializeField] private Color staggerTintColor = Color.red;

    private Resources _resources;
    private CharacterController _controller;
    private ReadInput _input;
    private PlayerStateMachine _stateMachine;
    private PlayerLockOn _lockOn;
    private PlayerCombat _combat;

    private readonly PlayerLocomotionMotor _locomotionMotor = new PlayerLocomotionMotor();
    private readonly PlayerRollController _rollController = new PlayerRollController();
    private readonly PlayerKnockbackStaggerHelper _staggerHelper = new PlayerKnockbackStaggerHelper();

    private bool _isJumpStaminaDisabled;

    public bool IsInRollIFrames { get { return _rollController.IsInRollIFrames; } }
    public bool IsInRollRecovery { get { return _rollController.IsInRollRecovery; } }
    public float RollLeapProgress { get { return _rollController.RollLeapProgress; } }
    public float RollRecoveryProgress { get { return _rollController.RollRecoveryProgress; } }
    public Vector3 ActiveRollDirection { get { return _rollController.ActiveRollDirection; } }
    public float LocalRollDirX { get { return _rollController.LocalRollDirX; } }
    public float LocalRollDirZ { get { return _rollController.LocalRollDirZ; } }
    public bool IsLockedOnRoll { get { return _rollController.IsLockedOnRoll; } }
    public float MoveSpeed { get { return moveSpeed; } }
    public float SprintSpeed { get { return sprintSpeed; } }
    public bool IsJumpStaminaDisabled { get { return _isJumpStaminaDisabled; } }

    internal float VerticalVelocity { get { return _locomotionMotor.VerticalVelocity; } }

    public event Action OnRollSkidStarted;

    private void Awake()
    {
        _resources = GetComponent<Resources>();
        _controller = GetComponent<CharacterController>();
        _input = GetComponent<ReadInput>();
        _stateMachine = GetComponent<PlayerStateMachine>();
        _lockOn = GetComponent<PlayerLockOn>();
        _combat = GetComponent<PlayerCombat>();

        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }

        _staggerHelper.Initialize(visualModel);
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

        _staggerHelper.ResetKnockback();
        _rollController.ClearBuffer();
        _rollController.ResetStateAndVisualModel(visualModel);
        _staggerHelper.ClearStaggerVisual();
    }

    private void Update()
    {
        if (_stateMachine.IsDead == true)
        {
            return;
        }

        float dt = Time.deltaTime;
        _locomotionMotor.ApplyGravity(_controller, gravity, dt);

        if (_stateMachine.IsStaggered == true)
        {
            _staggerHelper.StepStaggerMovement(
                dt, _locomotionMotor.VerticalVelocity, knockbackGroundDrag, knockbackAirDrag, _controller
            );
            return;
        }

        if (TryConsumeBufferedRollNow() == true)
        {
            return;
        }

        if (_stateMachine.CurrentState == PlayerState.Airborne)
        {
            _locomotionMotor.StepAirborneMovement(_controller, _stateMachine, dt);
            return;
        }

        if (_stateMachine.IsShooting == true)
        {
            _locomotionMotor.StepShootingMovement(
                transform, cameraTransform, _controller, _input.MoveInput, shootMoveSpeed, rotationSpeed, dt
            );
            return;
        }

        Vector3 lockDirection;
        bool hasLockTarget = TryGetLockOnDirection(out lockDirection);

        if (_stateMachine.IsHealing == true)
        {
            _locomotionMotor.StepHealingMovement(
                transform, cameraTransform, _controller, _input.MoveInput,
                healMoveSpeed, rotationSpeed, hasLockTarget, lockDirection, lockOnFacingSpeed, dt
            );
            return;
        }

        if (_stateMachine.CanMoveXZ == true)
        {
            _locomotionMotor.StepGroundMovement(
                transform, cameraTransform, _controller, _input, _stateMachine, _resources,
                moveSpeed, lockedMoveSpeedMultiplier, sprintSpeed, sprintStaminaCostPerSecond,
                rotationSpeed, hasLockTarget, lockDirection, lockOnFacingSpeed, dt
            );
        }
        else if (_stateMachine.CurrentState == PlayerState.Attacking)
        {
            if (hasLockTarget == true && ShouldTrackLockDuringAttack() == true)
            {
                _locomotionMotor.FaceDirection(transform, lockDirection, lockOnFacingSpeed, dt);
            }

            _locomotionMotor.StepAttackAirborneGravity(_controller, dt);
        }
    }

    public void SetJumpStaminaDisabled(bool disabled)
    {
        _isJumpStaminaDisabled = disabled;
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

        float verticalVelocity = _locomotionMotor.VerticalVelocity;
        _staggerHelper.ApplyKnockback(horizontalDirection, horizontalForce, upwardForce, transform, ref verticalVelocity);
        _locomotionMotor.VerticalVelocity = verticalVelocity;
    }

    internal void NotifyRollSkidStarted()
    {
        if (OnRollSkidStarted != null)
        {
            OnRollSkidStarted.Invoke();
        }
    }

    internal bool TryConsumeBufferedRollNow()
    {
        bool canStart = _rollController.CanStartRoll(_stateMachine, _controller, _resources);
        if (_rollController.TryConsumeBufferedRoll(canStart) == false)
        {
            return false;
        }

        StartRollFromCurrentInput();
        return true;
    }

    private void HandlePoiseBroken()
    {
        if (_stateMachine.IsDead == true)
        {
            return;
        }

        StopAllCoroutines();
        _locomotionMotor.ResetAirVelocity();
        _rollController.ClearBuffer();
        _resources.IsInvulnerable = false;
        _rollController.ResetStateAndVisualModel(visualModel);

        _stateMachine.SetState(PlayerState.Staggered);
        _staggerHelper.ApplyStaggerVisual(staggerTintColor);
        StartCoroutine(_staggerHelper.RunStaggerRoutine(staggerDuration, _resources, _stateMachine, _controller));
    }

    private void HandleDied()
    {
        StopAllCoroutines();
        _locomotionMotor.ResetAllVelocities();
        _staggerHelper.ResetKnockback();
        _rollController.ClearBuffer();
        _resources.IsInvulnerable = false;
        _rollController.ResetStateAndVisualModel(visualModel);
        _staggerHelper.ClearStaggerVisual();
    }

    private void HandleJump()
    {
        float effectiveJumpStaminaCost = jumpStaminaCost;
        if (_isJumpStaminaDisabled == true)
        {
            effectiveJumpStaminaCost = 0f;
        }

        _locomotionMotor.TryJump(
            _stateMachine, _controller, _resources, cameraTransform, _input.MoveInput,
            horizontalJumpForce, jumpHeight, effectiveJumpStaminaCost, gravity
        );
    }

    private void HandleRoll()
    {
        bool canStart = _rollController.CanStartRoll(_stateMachine, _controller, _resources);
        if (_rollController.HandleRollInput(canStart, rollInputBufferDuration, _stateMachine) == true)
        {
            StartRollFromCurrentInput();
        }
    }

    private void StartRollFromCurrentInput()
    {
        Vector3 moveDir = _locomotionMotor.GetCameraRelativeMoveDir(cameraTransform, _input.MoveInput);
        Vector3 lockDirection;
        bool hasLockTarget = TryGetLockOnDirection(out lockDirection);

        Vector3 rollDirection;
        float localRollX;
        float localRollZ;

        if (hasLockTarget == true)
        {
            // Keep player squared up toward locked target; neutral Shift tap performs a backflip
            transform.rotation = Quaternion.LookRotation(lockDirection);
            rollDirection = _rollController.ResolveLockedRollDirection(moveDir, lockDirection, out localRollX, out localRollZ);
        }
        else
        {
            rollDirection = _rollController.ResolveRollDirection(moveDir, transform.forward);
            transform.rotation = Quaternion.LookRotation(rollDirection);
            localRollX = 0f;
            localRollZ = 1f;
        }

        PlayerRollConfig config = new PlayerRollConfig(
            rollSpeed, rollDuration, iFrameDuration, rollStaminaCost,
            rollLeapStartMultiplier, rollLeapEndMultiplier, rollRecoveryStartMultiplier
        );

        StartCoroutine(_rollController.RunRollRoutine(
            this, rollDirection, hasLockTarget, localRollX, localRollZ,
            _stateMachine, _resources, _controller, visualModel, config
        ));
    }

    private bool TryGetLockOnDirection(out Vector3 flatDirection)
    {
        if (_lockOn == null)
        {
            _lockOn = GetComponent<PlayerLockOn>();
        }

        if (_lockOn == null)
        {
            flatDirection = Vector3.zero;
            return false;
        }

        return _lockOn.TryGetHorizontalDirectionToTarget(transform.position, out flatDirection);
    }

    private bool ShouldTrackLockDuringAttack()
    {
        if (_combat == null)
        {
            return false;
        }

        PlayerMeleePhase phase = _combat.ActiveMeleePhase;
        if (phase == PlayerMeleePhase.Windup || phase == PlayerMeleePhase.Charging)
        {
            return true;
        }

        return false;
    }
}
