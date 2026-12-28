using UnityEngine;

public struct PlayerLocomotionRig
{
    public Transform TorsoPivot, HeadPivot, ScarfTailPivot;
    public Transform LeftHandPivot, RightHandPivot, LeftFootPivot, RightFootPivot;
    public Vector3 TorsoRestPos, HeadRestPos, LeftHandRestPos, RightHandRestPos;
    public Vector3 LeftFootRestPos, RightFootRestPos, SwordIdleEuler;
    public Quaternion ScarfRestRot;
}

public struct PlayerLocomotionSettings
{
    public float WalkSpeed, FallbackRunSpeed, FallbackSprintSpeed;
    public float WalkCadenceHz, RunCadenceHz, SprintCadenceHz;
    public float WalkHalfStride, RunHalfStride, SprintHalfStride;
    public float WalkLiftHeight, RunLiftHeight, SprintLiftHeight;
    public float HandSwingLength, WalkBobAmplitude, IdleBobAmplitude, IdleBobFrequency;
    public float WalkLeanAngle, RunLeanAngle, SprintLeanAngle, SprintCrouchDrop;
    public float TurnBankMaxAngle, PoseBlendSpeed;
}

public class PlayerLocomotionVisuals
{
    private const float SpeedEpsilon = 0.06f;
    private const float TwoPi = Mathf.PI * 2f;
    private const float WalkRunStanceFraction = 0.56f;
    private const float SprintStanceFraction = 0.44f;
    private const float SoleBottomLocalY = -0.16f;
    private const float BootHeelLocalZ = -0.17f;
    private const float BootToeLocalZ = 0.25f;
    private const float AxeInertialLagRadians = 0.45f;
    private const float AxeInertialLagCycles = 0.45f / (Mathf.PI * 2f);
    private const float MaxTurnRateDegreesPerSecond = 210f;

    private float _gaitCycles;
    private float _moveWeight;
    private float _runWeight;
    private float _sprintWeight;
    private float _locomotionIntensity;
    private float _localMoveDirX;
    private float _localMoveDirZ = 1f;
    private float _previousYaw;
    private bool _hasYawSample;
    private float _smoothedTurnNorm;

    public float LocomotionIntensity { get { return _locomotionIntensity; } }
    public float MoveWeight { get { return _moveWeight; } }
    public float RunWeight { get { return _runWeight; } }
    public float SprintWeight { get { return _sprintWeight; } }
    public float TurnRateNormalized { get { return _smoothedTurnNorm; } }

    public void Reset(Transform playerTransform)
    {
        _gaitCycles = 0f;
        _moveWeight = 0f;
        _runWeight = 0f;
        _sprintWeight = 0f;
        _locomotionIntensity = 0f;
        _localMoveDirX = 0f;
        _localMoveDirZ = 1f;
        _smoothedTurnNorm = 0f;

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
            _smoothedTurnNorm = Mathf.Lerp(_smoothedTurnNorm, 0f, ComputeDampFactor(10f, dt));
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
        float blend = ComputeDampFactor(settings.PoseBlendSpeed, dt);
        float idleBreathPhase = idleTime * (settings.IdleBobFrequency * 0.45f) * TwoPi;

        float torsoLean;
        float torsoYaw;
        float torsoRoll;
        float torsoShiftX;

        AnimateTorso(blend, idleBreathPhase, ref rig, ref settings, out torsoLean, out torsoYaw, out torsoRoll, out torsoShiftX);
        AnimateHead(blend, idleBreathPhase, torsoLean, torsoYaw, torsoRoll, torsoShiftX, ref rig, ref settings);
        AnimateScarf(dt, idleTime, _locomotionIntensity, ref rig);
        AnimateFeetLocomotion(blend, 1f, ref rig, ref settings);
        AnimateLeftHand(blend, idleBreathPhase, ref rig, ref settings);

        if (suppressRightHand == false)
        {
            AnimateRightHandAxe(blend, idleBreathPhase, ref rig, ref settings);
        }
    }

    public void AnimateFeetLocomotion(float blend, float intensityScale, ref PlayerLocomotionRig rig, ref PlayerLocomotionSettings settings)
    {
        float clampedScale = Mathf.Clamp01(intensityScale);
        float activeWeight = Mathf.Clamp01(_moveWeight * clampedScale);
        float idleStanceWeight = (1f - _moveWeight) * clampedScale;

        float halfStride = EvaluateTierValue(settings.WalkHalfStride, settings.RunHalfStride, settings.SprintHalfStride);
        float liftHeight = EvaluateTierValue(settings.WalkLiftHeight, settings.RunLiftHeight, settings.SprintLiftHeight);
        float stanceFrac = Mathf.Lerp(WalkRunStanceFraction, SprintStanceFraction, _sprintWeight);

        AnimateSingleFoot(rig.LeftFootPivot, rig.LeftFootRestPos, _gaitCycles, -1f, activeWeight, idleStanceWeight, halfStride, liftHeight, stanceFrac, blend);

        float rightPhase = _gaitCycles + 0.5f;
        if (rightPhase >= 1f)
        {
            rightPhase = rightPhase - 1f;
        }

        AnimateSingleFoot(rig.RightFootPivot, rig.RightFootRestPos, rightPhase, 1f, activeWeight, idleStanceWeight, halfStride, liftHeight, stanceFrac, blend);
    }

    public void AnimateScarf(float dt, float idleTime, float intensity, ref PlayerLocomotionRig rig)
    {
        if (rig.ScarfTailPivot == null)
        {
            return;
        }

        float clampedIntensity = Mathf.Clamp01(intensity);
        float flutterFreq = Mathf.Lerp(1.7f, 7.6f, clampedIntensity);
        float basePitch = Mathf.Lerp(3f, 24f, Mathf.Clamp01(clampedIntensity / 0.72f));
        if (clampedIntensity > 0.72f)
        {
            float sprintT = Mathf.Clamp01((clampedIntensity - 0.72f) / 0.28f);
            basePitch = Mathf.Lerp(24f, 36f, sprintT);
        }

        float stepRipple = Mathf.Sin((_gaitCycles * 2f * TwoPi) - 0.8f) * Mathf.Lerp(0f, 5.5f, _moveWeight);
        float windFlutter = Mathf.Sin(idleTime * flutterFreq * TwoPi) * Mathf.Lerp(2.4f, 7.5f, clampedIntensity);
        float swayYaw = Mathf.Sin((idleTime * flutterFreq * 0.65f) * TwoPi) * Mathf.Lerp(3f, 9f, clampedIntensity);
        float turnWhipYaw = _smoothedTurnNorm * Mathf.Lerp(8f, 24f, clampedIntensity);
        float turnWhipRoll = -_smoothedTurnNorm * Mathf.Lerp(4f, 15f, clampedIntensity);

        Quaternion targetRot = rig.ScarfRestRot * Quaternion.Euler(basePitch + stepRipple + windFlutter, swayYaw + turnWhipYaw, turnWhipRoll);
        rig.ScarfTailPivot.localRotation = Quaternion.Slerp(rig.ScarfTailPivot.localRotation, targetRot, ComputeDampFactor(12f, dt));
    }

    private void UpdateTierWeights(float dt, float horizontalSpeed, float walkSpeed, float runSpeed, float sprintSpeed, PlayerState currentState)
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
        if (targetMove < _moveWeight)
        {
            moveRate = 13f;
        }

        float tierRate = 9.5f;
        if (targetSprint < _sprintWeight)
        {
            tierRate = 11.5f;
        }

        _moveWeight = Mathf.Lerp(_moveWeight, targetMove, ComputeDampFactor(moveRate, dt));
        _runWeight = Mathf.Lerp(_runWeight, targetRun, ComputeDampFactor(tierRate, dt));
        _sprintWeight = Mathf.Lerp(_sprintWeight, targetSprint, ComputeDampFactor(tierRate, dt));

        if (_moveWeight < 0.002f && targetMove == 0f) { _moveWeight = 0f; }
        if (_runWeight < 0.002f && targetRun == 0f) { _runWeight = 0f; }
        if (_sprintWeight < 0.002f && targetSprint == 0f) { _sprintWeight = 0f; }

        _locomotionIntensity = Mathf.Clamp01((_moveWeight * 0.34f) + (_runWeight * 0.36f) + (_sprintWeight * 0.30f));
    }

    private void UpdateLocalMoveDirection(float dt, Vector3 horizontalVelocity, float horizontalSpeed, Transform playerTransform)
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
        _localMoveDirX = Mathf.Lerp(_localMoveDirX, targetX, dirBlend);
        _localMoveDirZ = Mathf.Lerp(_localMoveDirZ, targetZ, dirBlend);

        float sqrMag = (_localMoveDirX * _localMoveDirX) + (_localMoveDirZ * _localMoveDirZ);
        if (sqrMag > 0.001f)
        {
            float invMag = 1f / Mathf.Sqrt(sqrMag);
            _localMoveDirX = _localMoveDirX * invMag;
            _localMoveDirZ = _localMoveDirZ * invMag;
        }
        else
        {
            _localMoveDirX = 0f;
            _localMoveDirZ = 1f;
        }
    }

    private void UpdateTurnBanking(float dt, Transform playerTransform, PlayerState currentState)
    {
        if (playerTransform == null)
        {
            _smoothedTurnNorm = 0f;
            return;
        }

        float currentYaw = playerTransform.eulerAngles.y;
        bool isLocomotionState = currentState == PlayerState.Idle || currentState == PlayerState.Moving || currentState == PlayerState.Sprinting;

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
            float speedScale = _moveWeight * Mathf.Lerp(0.45f, 1.0f, _runWeight);
            targetTurnNorm = Mathf.Clamp(yawRate / MaxTurnRateDegreesPerSecond, -1f, 1f) * speedScale;
        }

        _previousYaw = currentYaw;
        _smoothedTurnNorm = Mathf.Lerp(_smoothedTurnNorm, targetTurnNorm, ComputeDampFactor(9f, dt));
    }

    private void AdvanceGaitPhase(float dt, PlayerState currentState, ref PlayerLocomotionSettings settings)
    {
        bool canStep = currentState == PlayerState.Idle || currentState == PlayerState.Moving
            || currentState == PlayerState.Sprinting || currentState == PlayerState.Healing
            || currentState == PlayerState.Shooting;

        if (canStep == false || _moveWeight <= 0.02f)
        {
            return;
        }

        float cadenceHz = EvaluateTierValue(settings.WalkCadenceHz, settings.RunCadenceHz, settings.SprintCadenceHz);
        _gaitCycles = _gaitCycles + (dt * cadenceHz * Mathf.Lerp(0.75f, 1.0f, _moveWeight));
        while (_gaitCycles >= 1f)
        {
            _gaitCycles = _gaitCycles - 1f;
        }
    }

    private void AnimateTorso(
        float blend,
        float idleBreathPhase,
        ref PlayerLocomotionRig rig,
        ref PlayerLocomotionSettings settings,
        out float torsoLean,
        out float torsoYaw,
        out float torsoRoll,
        out float torsoShiftX)
    {
        float idleBob = Mathf.Sin(idleBreathPhase) * settings.IdleBobAmplitude;
        float weightWave = EvaluateStepWeightWave(ComputeStepUnitPhase(_gaitCycles));
        float bobAmp = settings.WalkBobAmplitude * EvaluateTierValue(0.50f, 1.05f, 1.35f);

        float baseCrouchDrop = -(settings.SprintCrouchDrop * _sprintWeight) - (0.025f * _runWeight * _moveWeight);
        float torsoDropY = Mathf.Lerp(idleBob, baseCrouchDrop + (weightWave * bobAmp * _moveWeight), _moveWeight);

        float lateralAmp = EvaluateTierValue(0.024f, 0.035f, 0.038f);
        torsoShiftX = (-Mathf.Sin(_gaitCycles * TwoPi) * lateralAmp * _moveWeight) + (_smoothedTurnNorm * 0.032f);

        float leanBase = EvaluateTierValue(settings.WalkLeanAngle, settings.RunLeanAngle, settings.SprintLeanAngle) * _moveWeight;
        float strikeLeanPulse = Mathf.Max(0f, -weightWave) * EvaluateTierValue(1.0f, 2.2f, 3.2f) * _moveWeight;
        float idleBreathPitch = Mathf.Sin(idleBreathPhase - 0.4f) * 1.1f * (1f - _moveWeight);
        torsoLean = leanBase + strikeLeanPulse + idleBreathPitch;

        float counterTwistAmp = EvaluateTierValue(5.0f, 10.5f, 14.0f);
        torsoYaw = (-Mathf.Cos(_gaitCycles * TwoPi) * counterTwistAmp * _moveWeight) + (5.0f * _sprintWeight) + (6.0f * (1f - _moveWeight));

        float gaitRoll = Mathf.Sin(_gaitCycles * TwoPi) * EvaluateTierValue(1.8f, 3.4f, 4.4f) * _moveWeight;
        torsoRoll = gaitRoll - (_smoothedTurnNorm * settings.TurnBankMaxAngle);

        Vector3 targetPos = rig.TorsoRestPos + new Vector3(torsoShiftX, torsoDropY, 0.025f * _sprintWeight);
        SetPivot(rig.TorsoPivot, targetPos, Quaternion.Euler(torsoLean, torsoYaw, torsoRoll), blend);
    }

    private void AnimateHead(
        float blend,
        float idleBreathPhase,
        float torsoLean,
        float torsoYaw,
        float torsoRoll,
        float torsoShiftX,
        ref PlayerLocomotionRig rig,
        ref PlayerLocomotionSettings settings)
    {
        float idleHeadY = Mathf.Sin(idleBreathPhase - 0.5f) * (settings.IdleBobAmplitude * 1.05f);
        float laggedWave = EvaluateStepWeightWave(ComputeStepUnitPhase(WrapUnitPhase(_gaitCycles - 0.06f)));
        float bobAmp = settings.WalkBobAmplitude * EvaluateTierValue(0.30f, 0.55f, 0.65f);

        float leanRad = torsoLean * Mathf.Deg2Rad;
        float leanDropY = -(1f - Mathf.Cos(leanRad)) * 0.46f;
        float baseCrouchDrop = -(settings.SprintCrouchDrop * _sprintWeight) - (0.022f * _runWeight * _moveWeight);
        float headOffsetY = Mathf.Lerp(idleHeadY, baseCrouchDrop + leanDropY + (laggedWave * bobAmp * _moveWeight), _moveWeight);
        float headOffsetZ = (Mathf.Sin(leanRad) * 0.52f) + (0.02f * _runWeight * _moveWeight);
        float headOffsetX = (torsoShiftX * 0.68f) + (_smoothedTurnNorm * 0.028f);

        float headPitch = torsoLean * 0.22f;
        float headYaw = (-torsoYaw * 0.45f) + (_smoothedTurnNorm * 12f);
        float headRoll = torsoRoll * 0.42f;

        Vector3 targetPos = rig.HeadRestPos + new Vector3(headOffsetX, headOffsetY, headOffsetZ);
        SetPivot(rig.HeadPivot, targetPos, Quaternion.Euler(headPitch, headYaw, headRoll), blend);
    }

    private void AnimateSingleFoot(
        Transform footPivot,
        Vector3 footRestPos,
        float cycleU,
        float sideSign,
        float activeWeight,
        float idleStanceWeight,
        float halfStride,
        float liftHeight,
        float stanceFrac,
        float blend)
    {
        if (footPivot == null)
        {
            return;
        }

        float strideFront = halfStride * 0.96f;
        float strideBack = halfStride * 1.04f;
        float heelStrikePitch = EvaluateTierValue(-14f, -18f, -22f);
        float toeOffPitch = EvaluateTierValue(22f, 30f, 38f);
        float swingDragPitch = EvaluateTierValue(18f, 26f, 32f);

        float travel;
        float liftY;
        float rawPitch;
        float swingOutwardX;

        if (cycleU < stanceFrac)
        {
            float s = cycleU / stanceFrac;
            travel = Mathf.Lerp(strideFront, -strideBack, s);
            liftY = 0f;
            swingOutwardX = 0f;

            if (s < 0.22f)
            {
                rawPitch = Mathf.Lerp(heelStrikePitch, 0f, Mathf.SmoothStep(0f, 1f, s / 0.22f));
            }
            else if (s < 0.62f)
            {
                rawPitch = 0f;
            }
            else
            {
                rawPitch = Mathf.Lerp(0f, toeOffPitch, Mathf.SmoothStep(0f, 1f, (s - 0.62f) / 0.38f));
            }
        }
        else
        {
            float w = (cycleU - stanceFrac) / (1f - stanceFrac);
            travel = Mathf.Lerp(-strideBack, strideFront, Mathf.Lerp(w, Mathf.SmoothStep(0f, 1f, w), 0.75f));

            float liftShape = Mathf.Sin(Mathf.Pow(w, 0.78f) * Mathf.PI);
            liftY = liftShape * liftHeight;
            swingOutwardX = sideSign * liftShape * 0.028f * _moveWeight;

            if (w < 0.25f)
            {
                rawPitch = Mathf.Lerp(toeOffPitch, swingDragPitch, Mathf.SmoothStep(0f, 1f, w / 0.25f));
            }
            else if (w < 0.78f)
            {
                rawPitch = Mathf.Lerp(swingDragPitch, heelStrikePitch * 1.12f, Mathf.SmoothStep(0f, 1f, (w - 0.25f) / 0.53f));
            }
            else
            {
                rawPitch = Mathf.Lerp(heelStrikePitch * 1.12f, heelStrikePitch, Mathf.SmoothStep(0f, 1f, (w - 0.78f) / 0.22f));
            }
        }

        float absStrafeX = Mathf.Abs(_localMoveDirX);
        float forwardZ = (travel * _localMoveDirZ) - (sideSign * absStrafeX * 0.045f);
        float lateralX = (travel * _localMoveDirX * 0.45f) + (sideSign * absStrafeX * 0.08f) + swingOutwardX;

        float finalPitchX = rawPitch * _localMoveDirZ * activeWeight;
        float finalRollZ = -(travel * _localMoveDirX * 16f) * activeWeight;
        float idleFootZ = -sideSign * 0.035f * idleStanceWeight;
        float idleFootYaw = sideSign * 7f * idleStanceWeight;

        float groundCompY = ComputeBootGroundClearance(finalPitchX);
        Vector3 offset = new Vector3(lateralX * activeWeight, groundCompY + (liftY * activeWeight), (forwardZ * activeWeight) + idleFootZ);
        SetPivot(footPivot, footRestPos + offset, Quaternion.Euler(finalPitchX, idleFootYaw, finalRollZ), blend);
    }

    private void AnimateLeftHand(float blend, float idleBreathPhase, ref PlayerLocomotionRig rig, ref PlayerLocomotionSettings settings)
    {
        float idleFloatY = Mathf.Sin(idleBreathPhase - 0.8f) * 0.025f;
        Vector3 idlePos = rig.LeftHandRestPos + new Vector3(-0.02f, -0.02f + idleFloatY, 0.04f);
        Vector3 idleEuler = new Vector3(-6f, 10f, 6f);

        float armDrive = -Mathf.Cos(WrapUnitPhase(_gaitCycles - 0.04f) * TwoPi);
        float forwardDrive = Mathf.Max(0f, armDrive);

        float swingAmp = settings.HandSwingLength * EvaluateTierValue(0.72f, 1.30f, 1.72f);
        float sprintInwardX = (0.09f * forwardDrive * _sprintWeight) + (0.03f * forwardDrive * _runWeight);
        float liftY = (Mathf.Abs(armDrive) * EvaluateTierValue(0.03f, 0.065f, 0.11f)) + (0.05f * forwardDrive * _sprintWeight);
        float crouchDropY = -(settings.SprintCrouchDrop * 0.65f * _sprintWeight);

        Vector3 movePos = rig.LeftHandRestPos + new Vector3(sprintInwardX - (0.02f * _moveWeight), crouchDropY + liftY - 0.01f, (armDrive * swingAmp) + (0.04f * _sprintWeight));
        Vector3 moveEuler = new Vector3(
            -armDrive * EvaluateTierValue(18f, 34f, 48f),
            (14f * forwardDrive * _runWeight) + (16f * forwardDrive * _sprintWeight),
            (8f * _runWeight) + (10f * _sprintWeight)
        );

        SetPivot(rig.LeftHandPivot, Vector3.Lerp(idlePos, movePos, _moveWeight), Quaternion.Euler(Vector3.Lerp(idleEuler, moveEuler, _moveWeight)), blend);
    }

    private void AnimateRightHandAxe(float blend, float idleBreathPhase, ref PlayerLocomotionRig rig, ref PlayerLocomotionSettings settings)
    {
        float idleBreath = Mathf.Sin(idleBreathPhase - 0.6f);
        Vector3 idlePos = rig.RightHandRestPos + new Vector3(0.02f, 0.06f + (idleBreath * 0.020f), 0.00f);
        Vector3 idleEuler = new Vector3(16f + (idleBreath * 1.4f), 20f, -50f + (idleBreath * 1.0f));

        Vector3 walkPos = rig.RightHandRestPos + new Vector3(0.04f, 0.06f, -0.04f);
        Vector3 runPos = rig.RightHandRestPos + new Vector3(0.105f, 0.05f, -0.16f);
        Vector3 sprintPos = rig.RightHandRestPos + new Vector3(0.105f, 0.07f, -0.36f);

        Vector3 walkEuler = new Vector3(19f, 30f, -30f);
        Vector3 runEuler = new Vector3(17f, 92f, -30f);
        Vector3 sprintEuler = new Vector3(15f, 118f, -36f);

        Vector3 movingPos = EvaluateTierVector(walkPos, runPos, sprintPos);
        Vector3 movingEuler = EvaluateTierVector(walkEuler, runEuler, sprintEuler);
        movingPos.x = movingPos.x + (Mathf.Sin(_runWeight * Mathf.PI) * 0.03f);

        float lagAngle = (_gaitCycles * TwoPi) - AxeInertialLagRadians;
        float lagDrop = EvaluateStepWeightWave(ComputeStepUnitPhase(WrapUnitPhase(_gaitCycles - AxeInertialLagCycles)));
        float lagCos = Mathf.Cos(lagAngle);

        movingPos = movingPos + new Vector3(
            (-0.012f * lagCos * _runWeight) + (0.018f * _smoothedTurnNorm * _moveWeight),
            lagDrop * EvaluateTierValue(0.012f, 0.022f, 0.024f),
            lagCos * EvaluateTierValue(0.046f, 0.040f, 0.030f)
        );
        movingEuler = movingEuler + new Vector3(
            -lagDrop * EvaluateTierValue(1.8f, 3.0f, 3.4f),
            (-lagCos * EvaluateTierValue(2.8f, 4.0f, 3.6f)) - (_smoothedTurnNorm * 6f),
            lagCos * EvaluateTierValue(2.0f, 3.0f, 3.8f)
        );

        SetPivot(rig.RightHandPivot, Vector3.Lerp(idlePos, movingPos, _moveWeight), Quaternion.Euler(Vector3.Lerp(idleEuler, movingEuler, _moveWeight)), blend);
    }

    private float EvaluateTierValue(float walkVal, float runVal, float sprintVal)
    {
        return Mathf.Lerp(Mathf.Lerp(walkVal, runVal, _runWeight), sprintVal, _sprintWeight);
    }

    private Vector3 EvaluateTierVector(Vector3 walkVec, Vector3 runVec, Vector3 sprintVec)
    {
        return Vector3.Lerp(Vector3.Lerp(walkVec, runVec, _runWeight), sprintVec, _sprintWeight);
    }

    private float EvaluateStepWeightWave(float stepU)
    {
        if (stepU < 0.22f)
        {
            return Mathf.Lerp(-0.15f, -1.00f, Mathf.SmoothStep(0f, 1f, stepU / 0.22f));
        }

        if (stepU < 0.68f)
        {
            return Mathf.Lerp(-1.00f, 0.55f, Mathf.SmoothStep(0f, 1f, (stepU - 0.22f) / 0.46f));
        }

        return Mathf.Lerp(0.55f, -0.15f, Mathf.SmoothStep(0f, 1f, (stepU - 0.68f) / 0.32f));
    }

    private float ComputeBootGroundClearance(float pitchDegrees)
    {
        float rad = pitchDegrees * Mathf.Deg2Rad;
        float cosP = Mathf.Cos(rad);
        float sinP = Mathf.Sin(rad);
        float heelY = (SoleBottomLocalY * cosP) - (BootHeelLocalZ * sinP);
        float toeY = (SoleBottomLocalY * cosP) - (BootToeLocalZ * sinP);
        float lowestY = heelY;
        if (toeY < lowestY)
        {
            lowestY = toeY;
        }

        float clearance = SoleBottomLocalY - lowestY;
        if (clearance < 0f)
        {
            return 0f;
        }

        return clearance;
    }

    private float ComputeStepUnitPhase(float cycleU)
    {
        float doubled = cycleU * 2f;
        if (doubled >= 1f)
        {
            doubled = doubled - 1f;
        }

        return doubled;
    }

    private float WrapUnitPhase(float value)
    {
        float wrapped = value;
        while (wrapped < 0f)
        {
            wrapped = wrapped + 1f;
        }
        while (wrapped >= 1f)
        {
            wrapped = wrapped - 1f;
        }

        return wrapped;
    }

    private float ComputeDampFactor(float rate, float dt)
    {
        if (dt <= 0f)
        {
            return 0f;
        }

        return 1f - Mathf.Exp(-rate * dt);
    }

    private void SetPivot(Transform pivot, Vector3 targetPos, Quaternion targetRot, float blend)
    {
        if (pivot == null)
        {
            return;
        }

        pivot.localPosition = Vector3.Lerp(pivot.localPosition, targetPos, blend);
        pivot.localRotation = Quaternion.Slerp(pivot.localRotation, targetRot, blend);
    }
}
