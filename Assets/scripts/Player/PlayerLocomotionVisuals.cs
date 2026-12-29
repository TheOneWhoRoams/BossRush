using UnityEngine;

public struct PlayerLocomotionRig
{
    public Transform TorsoPivot;
    public Transform HeadPivot;
    public Transform ScarfTailPivot;
    public Transform LeftHandPivot;
    public Transform RightHandPivot;
    public Transform LeftFootPivot;
    public Transform RightFootPivot;
    public Vector3 TorsoRestPos;
    public Vector3 HeadRestPos;
    public Vector3 LeftHandRestPos;
    public Vector3 RightHandRestPos;
    public Vector3 LeftFootRestPos;
    public Vector3 RightFootRestPos;
    public Vector3 SwordIdleEuler;
    public Quaternion ScarfRestRot;
}

public struct PlayerLocomotionSettings
{
    public float WalkSpeed;
    public float FallbackRunSpeed;
    public float FallbackSprintSpeed;
    public float WalkCadenceHz;
    public float RunCadenceHz;
    public float SprintCadenceHz;
    public float WalkHalfStride;
    public float RunHalfStride;
    public float SprintHalfStride;
    public float WalkLiftHeight;
    public float RunLiftHeight;
    public float SprintLiftHeight;
    public float HandSwingLength;
    public float WalkBobAmplitude;
    public float IdleBobAmplitude;
    public float IdleBobFrequency;
    public float WalkLeanAngle;
    public float RunLeanAngle;
    public float SprintLeanAngle;
    public float SprintCrouchDrop;
    public float TurnBankMaxAngle;
    public float PoseBlendSpeed;
}

public class PlayerLocomotionVisuals
{
    private const float SpeedEpsilon = 0.06f;
    private const float MaxTurnRateDegreesPerSecond = 210f;

    private readonly PlayerLocomotionPoseBuilder _poseBuilder = new PlayerLocomotionPoseBuilder();
    private PlayerLocomotionPoseState _state;

    private float _previousYaw;
    private bool _hasYawSample;

    public PlayerLocomotionVisuals()
    {
        _state.LocalMoveDirZ = 1f;
    }

    public float LocomotionIntensity
    {
        get { return _state.LocomotionIntensity; }
    }

    public float MoveWeight
    {
        get { return _state.MoveWeight; }
    }

    public float RunWeight
    {
        get { return _state.RunWeight; }
    }

    public float SprintWeight
    {
        get { return _state.SprintWeight; }
    }

    public float TurnRateNormalized
    {
        get { return _state.SmoothedTurnNorm; }
    }

    public void Reset(Transform playerTransform)
    {
        _state.GaitCycles = 0f;
        _state.MoveWeight = 0f;
        _state.RunWeight = 0f;
        _state.SprintWeight = 0f;
        _state.LocomotionIntensity = 0f;
        _state.LocalMoveDirX = 0f;
        _state.LocalMoveDirZ = 1f;
        _state.SmoothedTurnNorm = 0f;

        if (playerTransform != null)
        {
            _previousYaw = playerTransform.eulerAngles.y;
            _hasYawSample = true;
        }
        else
        {
            _previousYaw = 0f;
            _hasYawSample = false;
        }
    }

    public void NotifyNonLocomotionState(Transform playerTransform, float dt)
    {
        if (playerTransform != null)
        {
            _previousYaw = playerTransform.eulerAngles.y;
            _hasYawSample = true;
        }

        if (dt > 0f)
        {
            _state.SmoothedTurnNorm = Mathf.Lerp(_state.SmoothedTurnNorm, 0f, ComputeDampFactor(10f, dt));
        }
    }

    public void UpdateLocomotionState(
        float dt,
        CharacterController controller,
        PlayerStateMachine stateMachine,
        PlayerMotor motor,
        Transform playerTransform,
        ref PlayerLocomotionSettings settings)
    {
        if (dt <= 0f)
        {
            return;
        }

        Vector3 horizontalVelocity = Vector3.zero;
        if (controller != null)
        {
            Vector3 velocity = controller.velocity;
            horizontalVelocity = new Vector3(velocity.x, 0f, velocity.z);
        }

        float horizontalSpeed = horizontalVelocity.magnitude;
        float walkSpeed = Mathf.Max(0.5f, settings.WalkSpeed);

        float runSpeed = settings.FallbackRunSpeed;
        if (motor != null && motor.MoveSpeed > 0.1f)
        {
            runSpeed = motor.MoveSpeed;
        }

        if (runSpeed < walkSpeed + 0.25f)
        {
            runSpeed = walkSpeed + 0.25f;
        }

        float sprintSpeed = settings.FallbackSprintSpeed;
        if (motor != null && motor.SprintSpeed > runSpeed + 0.1f)
        {
            sprintSpeed = motor.SprintSpeed;
        }

        if (sprintSpeed < runSpeed + 0.25f)
        {
            sprintSpeed = runSpeed + 0.25f;
        }

        PlayerState currentState = PlayerState.Idle;
        if (stateMachine != null)
        {
            currentState = stateMachine.CurrentState;
        }

        UpdateTierWeights(dt, horizontalSpeed, walkSpeed, runSpeed, sprintSpeed, currentState);
        UpdateLocalMoveDirection(dt, horizontalVelocity, horizontalSpeed, playerTransform);
        UpdateTurnBanking(dt, playerTransform, currentState);
        AdvanceGaitPhase(dt, currentState, ref settings);
    }

    public void AnimateLocomotionPose(
        float dt,
        float idleTime,
        bool suppressRightHand,
        ref PlayerLocomotionRig rig,
        ref PlayerLocomotionSettings settings)
    {
        _poseBuilder.AnimateLocomotionPose(dt, idleTime, suppressRightHand, ref _state, ref rig, ref settings);
    }

    public void AnimateFeetLocomotion(
        float blend,
        float intensityScale,
        ref PlayerLocomotionRig rig,
        ref PlayerLocomotionSettings settings)
    {
        _poseBuilder.AnimateFeetLocomotion(blend, intensityScale, ref _state, ref rig, ref settings);
    }

    public void AnimateScarf(float dt, float idleTime, float intensity, ref PlayerLocomotionRig rig)
    {
        _poseBuilder.AnimateScarf(dt, idleTime, intensity, ref _state, ref rig);
    }

    private void UpdateTierWeights(
        float dt,
        float horizontalSpeed,
        float walkSpeed,
        float runSpeed,
        float sprintSpeed,
        PlayerState currentState)
    {
        float targetMove = 0f;
        float targetRun = 0f;
        float targetSprint = 0f;

        if (horizontalSpeed >= SpeedEpsilon)
        {
            targetMove = Mathf.Clamp01(horizontalSpeed / Mathf.Max(0.25f, walkSpeed * 0.55f));
            targetRun = Mathf.Clamp01((horizontalSpeed - walkSpeed) / Mathf.Max(0.25f, runSpeed - walkSpeed));

            if (currentState == PlayerState.Sprinting && horizontalSpeed > (runSpeed * 0.72f))
            {
                targetSprint = Mathf.Clamp01((horizontalSpeed - runSpeed) / Mathf.Max(0.25f, sprintSpeed - runSpeed));
            }
        }

        float moveRate = 11f;
        if (targetMove < _state.MoveWeight)
        {
            moveRate = 13f;
        }

        float tierRate = 9.5f;
        if (targetSprint < _state.SprintWeight)
        {
            tierRate = 11.5f;
        }

        _state.MoveWeight = Mathf.Lerp(_state.MoveWeight, targetMove, ComputeDampFactor(moveRate, dt));
        _state.RunWeight = Mathf.Lerp(_state.RunWeight, targetRun, ComputeDampFactor(tierRate, dt));
        _state.SprintWeight = Mathf.Lerp(_state.SprintWeight, targetSprint, ComputeDampFactor(tierRate, dt));

        if (_state.MoveWeight < 0.002f && targetMove == 0f)
        {
            _state.MoveWeight = 0f;
        }

        if (_state.RunWeight < 0.002f && targetRun == 0f)
        {
            _state.RunWeight = 0f;
        }

        if (_state.SprintWeight < 0.002f && targetSprint == 0f)
        {
            _state.SprintWeight = 0f;
        }

        _state.LocomotionIntensity = Mathf.Clamp01(
            (_state.MoveWeight * 0.34f) + (_state.RunWeight * 0.36f) + (_state.SprintWeight * 0.30f)
        );
    }

    private void UpdateLocalMoveDirection(
        float dt,
        Vector3 horizontalVelocity,
        float horizontalSpeed,
        Transform playerTransform)
    {
        float targetX = 0f;
        float targetZ = 1f;

        if (horizontalSpeed >= SpeedEpsilon && playerTransform != null)
        {
            Vector3 moveDir = horizontalVelocity / horizontalSpeed;
            targetX = Vector3.Dot(moveDir, playerTransform.right);
            targetZ = Vector3.Dot(moveDir, playerTransform.forward);
        }

        float dirBlend = ComputeDampFactor(16f, dt);
        _state.LocalMoveDirX = Mathf.Lerp(_state.LocalMoveDirX, targetX, dirBlend);
        _state.LocalMoveDirZ = Mathf.Lerp(_state.LocalMoveDirZ, targetZ, dirBlend);

        float sqrMag = (_state.LocalMoveDirX * _state.LocalMoveDirX) + (_state.LocalMoveDirZ * _state.LocalMoveDirZ);
        if (sqrMag > 0.001f)
        {
            float invMag = 1f / Mathf.Sqrt(sqrMag);
            _state.LocalMoveDirX = _state.LocalMoveDirX * invMag;
            _state.LocalMoveDirZ = _state.LocalMoveDirZ * invMag;
        }
        else
        {
            _state.LocalMoveDirX = 0f;
            _state.LocalMoveDirZ = 1f;
        }
    }

    private void UpdateTurnBanking(float dt, Transform playerTransform, PlayerState currentState)
    {
        if (playerTransform == null)
        {
            _state.SmoothedTurnNorm = 0f;
            return;
        }

        float currentYaw = playerTransform.eulerAngles.y;
        bool isLocomotionState = currentState == PlayerState.Idle
            || currentState == PlayerState.Moving
            || currentState == PlayerState.Sprinting;

        if (_hasYawSample == false)
        {
            _previousYaw = currentYaw;
            _hasYawSample = true;
            return;
        }

        float targetTurnNorm = 0f;
        if (isLocomotionState == true && dt > 0.0001f)
        {
            float deltaYaw = Mathf.DeltaAngle(_previousYaw, currentYaw);
            float yawRate = Mathf.Clamp(deltaYaw / dt, -420f, 420f);
            float speedScale = _state.MoveWeight * Mathf.Lerp(0.45f, 1.0f, _state.RunWeight);
            targetTurnNorm = Mathf.Clamp(yawRate / MaxTurnRateDegreesPerSecond, -1f, 1f) * speedScale;
        }

        _previousYaw = currentYaw;
        _state.SmoothedTurnNorm = Mathf.Lerp(_state.SmoothedTurnNorm, targetTurnNorm, ComputeDampFactor(9f, dt));
    }

    private void AdvanceGaitPhase(float dt, PlayerState currentState, ref PlayerLocomotionSettings settings)
    {
        bool canStep = currentState == PlayerState.Idle
            || currentState == PlayerState.Moving
            || currentState == PlayerState.Sprinting
            || currentState == PlayerState.Healing
            || currentState == PlayerState.Shooting;

        if (canStep == false || _state.MoveWeight <= 0.02f)
        {
            return;
        }

        float cadenceHz = Mathf.Lerp(
            Mathf.Lerp(settings.WalkCadenceHz, settings.RunCadenceHz, _state.RunWeight),
            settings.SprintCadenceHz,
            _state.SprintWeight
        );
        _state.GaitCycles = _state.GaitCycles + (dt * cadenceHz * Mathf.Lerp(0.75f, 1.0f, _state.MoveWeight));
        while (_state.GaitCycles >= 1f)
        {
            _state.GaitCycles = _state.GaitCycles - 1f;
        }
    }

    private float ComputeDampFactor(float rate, float dt)
    {
        if (dt <= 0f)
        {
            return 0f;
        }

        return 1f - Mathf.Exp(-rate * dt);
    }
}
