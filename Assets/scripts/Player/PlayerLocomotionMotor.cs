using UnityEngine;

public class PlayerLocomotionMotor
{
    private const float MovementThreshold = 0.01f;
    private const float GroundedStickVelocity = -2f;

    private Vector3 _airVelocity;
    private float _verticalVelocity;

    public float VerticalVelocity
    {
        get { return _verticalVelocity; }
        set { _verticalVelocity = value; }
    }

    public void ResetAirVelocity()
    {
        _airVelocity = Vector3.zero;
    }

    public void ResetAllVelocities()
    {
        _airVelocity = Vector3.zero;
        _verticalVelocity = 0f;
    }

    public void ApplyGravity(CharacterController controller, float gravity, float dt)
    {
        // Small downward push keeps CharacterController.isGrounded reliably snapped to the floor
        if (controller.isGrounded == true && _verticalVelocity < 0f)
        {
            _verticalVelocity = GroundedStickVelocity;
        }

        _verticalVelocity = _verticalVelocity + (gravity * dt);
    }

    public void TryJump(
        PlayerStateMachine stateMachine,
        CharacterController controller,
        Resources resources,
        Transform cameraTransform,
        Vector2 moveInput,
        float horizontalJumpForce,
        float jumpHeight,
        float jumpStaminaCost,
        float gravity)
    {
        if (stateMachine.CanJump == false || controller.isGrounded == false)
        {
            return;
        }

        if (resources != null && jumpStaminaCost > 0f && resources.HasStamina() == false)
        {
            return;
        }

        if (resources != null && jumpStaminaCost > 0f)
        {
            resources.SpendStamina(jumpStaminaCost);
        }

        Vector3 moveDirection = GetCameraRelativeMoveDir(cameraTransform, moveInput);
        _airVelocity = moveDirection * horizontalJumpForce;

        // Standard physics formula (v = sqrt(-2 * g * h)) to reach exact jumpHeight
        _verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
        stateMachine.SetState(PlayerState.Airborne);
    }

    public void StepAirborneMovement(CharacterController controller, PlayerStateMachine stateMachine, float dt)
    {
        Vector3 finalVelocity = _airVelocity;
        finalVelocity.y = _verticalVelocity;
        controller.Move(finalVelocity * dt);

        bool hasLanded = controller.isGrounded == true && _verticalVelocity <= 0f;
        if (hasLanded == true)
        {
            _airVelocity = Vector3.zero;
            stateMachine.SetState(PlayerState.Idle);
        }
    }

    public void StepAttackAirborneGravity(CharacterController controller, float dt)
    {
        if (controller.isGrounded == true && _verticalVelocity <= 0f)
        {
            _airVelocity = Vector3.zero;
            return;
        }

        Vector3 finalVelocity = _airVelocity;
        finalVelocity.y = _verticalVelocity;
        controller.Move(finalVelocity * dt);

        if (controller.isGrounded == true && _verticalVelocity <= 0f)
        {
            _airVelocity = Vector3.zero;
        }
    }

    public void StepGroundMovement(
        Transform ownerTransform,
        Transform cameraTransform,
        CharacterController controller,
        ReadInput input,
        PlayerStateMachine stateMachine,
        Resources resources,
        float moveSpeed,
        float lockedMoveSpeedMultiplier,
        float sprintSpeed,
        float sprintStaminaCostPerSecond,
        float rotationSpeed,
        bool hasLockTarget,
        Vector3 lockDirection,
        float lockFacingSpeed,
        float dt)
    {
        Vector3 moveDirection = GetCameraRelativeMoveDir(cameraTransform, input.MoveInput);
        bool isMoving = moveDirection.sqrMagnitude > MovementThreshold;
        float activeSpeed = moveSpeed;
        bool isSprinting = false;

        if (isMoving == true)
        {
            bool wantsSprint = input.IsSprintHeld == true && stateMachine.CanSprint(resources.CurrentStamina) == true;
            if (wantsSprint == true)
            {
                stateMachine.SetState(PlayerState.Sprinting);
                resources.SpendStamina(sprintStaminaCostPerSecond * dt);
                activeSpeed = sprintSpeed;
                isSprinting = true;
            }
            else
            {
                stateMachine.SetState(PlayerState.Moving);
                if (hasLockTarget == true)
                {
                    activeSpeed = moveSpeed * Mathf.Clamp(lockedMoveSpeedMultiplier, 0.4f, 1.5f);
                }
            }

            if (hasLockTarget == true && isSprinting == false)
            {
                RotateTowardsDirection(ownerTransform, lockDirection, lockFacingSpeed, dt);
            }
            else
            {
                RotateTowardsDirection(ownerTransform, moveDirection, rotationSpeed, dt);
            }
        }
        else
        {
            stateMachine.SetState(PlayerState.Idle);
            if (hasLockTarget == true)
            {
                RotateTowardsDirection(ownerTransform, lockDirection, lockFacingSpeed, dt);
            }
        }

        Vector3 finalVelocity = moveDirection * activeSpeed;
        finalVelocity.y = _verticalVelocity;
        controller.Move(finalVelocity * dt);
    }

    public void StepShootingMovement(
        Transform ownerTransform,
        Transform cameraTransform,
        CharacterController controller,
        Vector2 moveInput,
        float shootMoveSpeed,
        float rotationSpeed,
        float dt)
    {
        Vector3 moveDirection = GetCameraRelativeMoveDir(cameraTransform, moveInput);

        if (cameraTransform != null)
        {
            Vector3 cameraForward = cameraTransform.forward;
            cameraForward.y = 0f;

            if (cameraForward.sqrMagnitude > MovementThreshold)
            {
                RotateTowardsDirection(ownerTransform, cameraForward, rotationSpeed, dt);
            }
        }

        Vector3 finalVelocity = moveDirection * shootMoveSpeed;
        finalVelocity.y = _verticalVelocity;
        controller.Move(finalVelocity * dt);
    }

    public void StepHealingMovement(
        Transform ownerTransform,
        Transform cameraTransform,
        CharacterController controller,
        Vector2 moveInput,
        float healMoveSpeed,
        float rotationSpeed,
        bool hasLockTarget,
        Vector3 lockDirection,
        float lockFacingSpeed,
        float dt)
    {
        Vector3 moveDirection = GetCameraRelativeMoveDir(cameraTransform, moveInput);
        if (hasLockTarget == true)
        {
            RotateTowardsDirection(ownerTransform, lockDirection, lockFacingSpeed, dt);
        }
        else if (moveDirection.sqrMagnitude > MovementThreshold)
        {
            RotateTowardsDirection(ownerTransform, moveDirection, rotationSpeed, dt);
        }

        Vector3 finalVelocity = moveDirection * healMoveSpeed;
        finalVelocity.y = _verticalVelocity;
        controller.Move(finalVelocity * dt);
    }

    public void FaceDirection(Transform ownerTransform, Vector3 direction, float turnSpeed, float dt)
    {
        if (ownerTransform == null || direction.sqrMagnitude <= MovementThreshold)
        {
            return;
        }

        RotateTowardsDirection(ownerTransform, direction, turnSpeed, dt);
    }

    public Vector3 GetCameraRelativeMoveDir(Transform cameraTransform, Vector2 moveInput)
    {
        if (cameraTransform == null)
        {
            return Vector3.zero;
        }

        Vector3 cameraForward = cameraTransform.forward;
        Vector3 cameraRight = cameraTransform.right;
        cameraForward.y = 0f;
        cameraRight.y = 0f;

        Vector3 forwardMovement = cameraForward.normalized * moveInput.y;
        Vector3 rightMovement = cameraRight.normalized * moveInput.x;
        Vector3 combinedDirection = forwardMovement + rightMovement;

        return Vector3.ClampMagnitude(combinedDirection, 1f);
    }

    private void RotateTowardsDirection(Transform ownerTransform, Vector3 direction, float rotationSpeed, float dt)
    {
        Quaternion targetRotation = Quaternion.LookRotation(direction);
        float turnStep = rotationSpeed * dt;
        ownerTransform.rotation = Quaternion.Slerp(ownerTransform.rotation, targetRotation, turnStep);
    }
}
