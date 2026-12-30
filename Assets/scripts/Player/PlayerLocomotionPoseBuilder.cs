using UnityEngine;

public struct PlayerLocomotionPoseState
{
    public float GaitCycles;
    public float MoveWeight;
    public float RunWeight;
    public float SprintWeight;
    public float LocomotionIntensity;
    public float LocalMoveDirX;
    public float LocalMoveDirZ;
    public float SmoothedTurnNorm;
}

public class PlayerLocomotionPoseBuilder
{
    private const float TwoPi = Mathf.PI * 2f;
    private const float AxeInertialLagRadians = 0.45f;
    private const float AxeInertialLagCycles = 0.45f / (Mathf.PI * 2f);

    private readonly PlayerLocomotionFootBuilder _footBuilder = new PlayerLocomotionFootBuilder();
    private readonly PlayerDirectionalWalkPoseHelper _directionalHelper = new PlayerDirectionalWalkPoseHelper();

    public void AnimateLocomotionPose(
        float dt,
        float idleTime,
        bool suppressRightHand,
        ref PlayerLocomotionPoseState state,
        ref PlayerLocomotionRig rig,
        ref PlayerLocomotionSettings settings)
    {
        float blend = ComputeDampFactor(settings.PoseBlendSpeed, dt);
        float idleBreathPhase = idleTime * (settings.IdleBobFrequency * 0.45f) * TwoPi;

        float torsoLean;
        float torsoYaw;
        float torsoRoll;
        float torsoShiftX;

        AnimateTorso(
            blend, idleBreathPhase, ref state, ref rig, ref settings,
            out torsoLean, out torsoYaw, out torsoRoll, out torsoShiftX
        );
        AnimateHead(
            blend, idleBreathPhase, torsoLean, torsoYaw, torsoRoll, torsoShiftX,
            ref state, ref rig, ref settings
        );
        AnimateScarf(dt, idleTime, state.LocomotionIntensity, ref state, ref rig);
        _footBuilder.AnimateFeetLocomotion(blend, 1f, ref state, ref rig, ref settings);
        AnimateLeftHand(blend, idleBreathPhase, ref state, ref rig, ref settings);

        if (suppressRightHand == false)
        {
            AnimateRightHandAxe(blend, idleBreathPhase, ref state, ref rig, ref settings);
        }
    }

    public void AnimateFeetLocomotion(
        float blend,
        float intensityScale,
        ref PlayerLocomotionPoseState state,
        ref PlayerLocomotionRig rig,
        ref PlayerLocomotionSettings settings)
    {
        _footBuilder.AnimateFeetLocomotion(blend, intensityScale, ref state, ref rig, ref settings);
    }

    public void AnimateScarf(
        float dt,
        float idleTime,
        float intensity,
        ref PlayerLocomotionPoseState state,
        ref PlayerLocomotionRig rig)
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

        float stepRipple = Mathf.Sin((state.GaitCycles * 2f * TwoPi) - 0.8f) * Mathf.Lerp(0f, 5.5f, state.MoveWeight);
        float windFlutter = Mathf.Sin(idleTime * flutterFreq * TwoPi) * Mathf.Lerp(2.4f, 7.5f, clampedIntensity);
        float swayYaw = Mathf.Sin((idleTime * flutterFreq * 0.65f) * TwoPi) * Mathf.Lerp(3f, 9f, clampedIntensity);
        float turnWhipYaw = state.SmoothedTurnNorm * Mathf.Lerp(8f, 24f, clampedIntensity);
        float turnWhipRoll = -state.SmoothedTurnNorm * Mathf.Lerp(4f, 15f, clampedIntensity);

        _directionalHelper.ApplyScarfDirectionalFlow(ref state, ref basePitch, ref swayYaw, ref turnWhipRoll);

        Quaternion targetRot = rig.ScarfRestRot * Quaternion.Euler(
            basePitch + stepRipple + windFlutter,
            swayYaw + turnWhipYaw,
            turnWhipRoll
        );
        rig.ScarfTailPivot.localRotation = Quaternion.Slerp(
            rig.ScarfTailPivot.localRotation, targetRot, ComputeDampFactor(12f, dt)
        );
    }

    private void AnimateTorso(
        float blend,
        float idleBreathPhase,
        ref PlayerLocomotionPoseState state,
        ref PlayerLocomotionRig rig,
        ref PlayerLocomotionSettings settings,
        out float torsoLean,
        out float torsoYaw,
        out float torsoRoll,
        out float torsoShiftX)
    {
        float idleBob = Mathf.Sin(idleBreathPhase) * settings.IdleBobAmplitude;
        float weightWave = EvaluateStepWeightWave(ComputeStepUnitPhase(state.GaitCycles));
        float bobAmp = settings.WalkBobAmplitude * EvaluateTierValue(0.50f, 1.05f, 1.35f, ref state);

        float baseCrouchDrop = -(settings.SprintCrouchDrop * state.SprintWeight) - (0.025f * state.RunWeight * state.MoveWeight);
        float torsoDropY = Mathf.Lerp(idleBob, baseCrouchDrop + (weightWave * bobAmp * state.MoveWeight), state.MoveWeight);

        float lateralAmp = EvaluateTierValue(0.024f, 0.035f, 0.038f, ref state);
        torsoShiftX = (-Mathf.Sin(state.GaitCycles * TwoPi) * lateralAmp * state.MoveWeight) + (state.SmoothedTurnNorm * 0.032f);

        float leanBase = EvaluateTierValue(settings.WalkLeanAngle, settings.RunLeanAngle, settings.SprintLeanAngle, ref state) * state.MoveWeight;
        float strikeLeanPulse = Mathf.Max(0f, -weightWave) * EvaluateTierValue(1.0f, 2.2f, 3.2f, ref state) * state.MoveWeight;
        float idleBreathPitch = Mathf.Sin(idleBreathPhase - 0.4f) * 1.1f * (1f - state.MoveWeight);
        torsoLean = leanBase + strikeLeanPulse + idleBreathPitch;

        float counterTwistAmp = EvaluateTierValue(5.0f, 10.5f, 14.0f, ref state);
        torsoYaw = (-Mathf.Cos(state.GaitCycles * TwoPi) * counterTwistAmp * state.MoveWeight)
            + (5.0f * state.SprintWeight)
            + (6.0f * (1f - state.MoveWeight));

        float gaitRoll = Mathf.Sin(state.GaitCycles * TwoPi) * EvaluateTierValue(1.8f, 3.4f, 4.4f, ref state) * state.MoveWeight;
        torsoRoll = gaitRoll - (state.SmoothedTurnNorm * settings.TurnBankMaxAngle);

        float torsoOffsetZ = 0.025f * state.SprintWeight;
        DirectionalWalkWeights dirWeights = _directionalHelper.ComputeWeights(ref state);
        _directionalHelper.ApplyTorsoDirectionalModifiers(
            ref state, ref dirWeights,
            ref torsoLean, ref torsoYaw, ref torsoRoll, ref torsoShiftX, ref torsoDropY, ref torsoOffsetZ
        );

        Vector3 targetPos = rig.TorsoRestPos + new Vector3(torsoShiftX, torsoDropY, torsoOffsetZ);
        SetPivot(rig.TorsoPivot, targetPos, Quaternion.Euler(torsoLean, torsoYaw, torsoRoll), blend);
    }

    private void AnimateHead(
        float blend,
        float idleBreathPhase,
        float torsoLean,
        float torsoYaw,
        float torsoRoll,
        float torsoShiftX,
        ref PlayerLocomotionPoseState state,
        ref PlayerLocomotionRig rig,
        ref PlayerLocomotionSettings settings)
    {
        float idleHeadY = Mathf.Sin(idleBreathPhase - 0.5f) * (settings.IdleBobAmplitude * 1.05f);
        float laggedWave = EvaluateStepWeightWave(ComputeStepUnitPhase(WrapUnitPhase(state.GaitCycles - 0.06f)));
        float bobAmp = settings.WalkBobAmplitude * EvaluateTierValue(0.30f, 0.55f, 0.65f, ref state);

        float leanRad = torsoLean * Mathf.Deg2Rad;
        float leanDropY = -(1f - Mathf.Cos(leanRad)) * 0.46f;
        float baseCrouchDrop = -(settings.SprintCrouchDrop * state.SprintWeight) - (0.022f * state.RunWeight * state.MoveWeight);
        float headOffsetY = Mathf.Lerp(idleHeadY, baseCrouchDrop + leanDropY + (laggedWave * bobAmp * state.MoveWeight), state.MoveWeight);
        float headOffsetZ = (Mathf.Sin(leanRad) * 0.52f) + (0.02f * state.RunWeight * state.MoveWeight);
        float headOffsetX = (torsoShiftX * 0.68f) + (state.SmoothedTurnNorm * 0.028f);

        float headPitch = torsoLean * 0.22f;
        float headYaw = (-torsoYaw * 0.45f) + (state.SmoothedTurnNorm * 12f);
        float headRoll = torsoRoll * 0.42f;

        DirectionalWalkWeights dirWeights = _directionalHelper.ComputeWeights(ref state);
        _directionalHelper.ApplyHeadDirectionalModifiers(
            torsoYaw, torsoRoll, ref state, ref dirWeights,
            ref headPitch, ref headYaw, ref headRoll, ref headOffsetX, ref headOffsetZ
        );

        Vector3 targetPos = rig.HeadRestPos + new Vector3(headOffsetX, headOffsetY, headOffsetZ);
        SetPivot(rig.HeadPivot, targetPos, Quaternion.Euler(headPitch, headYaw, headRoll), blend);
    }

    private void AnimateLeftHand(
        float blend,
        float idleBreathPhase,
        ref PlayerLocomotionPoseState state,
        ref PlayerLocomotionRig rig,
        ref PlayerLocomotionSettings settings)
    {
        float idleFloatY = Mathf.Sin(idleBreathPhase - 0.8f) * 0.025f;
        Vector3 idlePos = rig.LeftHandRestPos + new Vector3(-0.02f, -0.02f + idleFloatY, 0.04f);
        Vector3 idleEuler = new Vector3(-6f, 10f, 6f);

        float armDrive = -Mathf.Cos(WrapUnitPhase(state.GaitCycles - 0.04f) * TwoPi);
        float forwardDrive = Mathf.Max(0f, armDrive);

        float swingAmp = settings.HandSwingLength * EvaluateTierValue(0.72f, 1.30f, 1.72f, ref state);
        float sprintInwardX = (0.09f * forwardDrive * state.SprintWeight) + (0.03f * forwardDrive * state.RunWeight);
        float liftY = (Mathf.Abs(armDrive) * EvaluateTierValue(0.03f, 0.065f, 0.11f, ref state))
            + (0.05f * forwardDrive * state.SprintWeight);
        float crouchDropY = -(settings.SprintCrouchDrop * 0.65f * state.SprintWeight);

        Vector3 moveOffset = new Vector3(
            sprintInwardX - (0.02f * state.MoveWeight),
            crouchDropY + liftY - 0.01f,
            (armDrive * swingAmp) + (0.04f * state.SprintWeight)
        );
        Vector3 moveEuler = new Vector3(
            -armDrive * EvaluateTierValue(18f, 34f, 48f, ref state),
            (14f * forwardDrive * state.RunWeight) + (16f * forwardDrive * state.SprintWeight),
            (8f * state.RunWeight) + (10f * state.SprintWeight)
        );

        DirectionalWalkWeights dirWeights = _directionalHelper.ComputeWeights(ref state);
        _directionalHelper.ApplyLeftHandDirectionalModifiers(ref state, ref dirWeights, ref moveOffset, ref moveEuler);
        Vector3 movePos = rig.LeftHandRestPos + moveOffset;

        SetPivot(
            rig.LeftHandPivot,
            Vector3.Lerp(idlePos, movePos, state.MoveWeight),
            Quaternion.Euler(Vector3.Lerp(idleEuler, moveEuler, state.MoveWeight)),
            blend
        );
    }

    private void AnimateRightHandAxe(
        float blend,
        float idleBreathPhase,
        ref PlayerLocomotionPoseState state,
        ref PlayerLocomotionRig rig,
        ref PlayerLocomotionSettings settings)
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

        Vector3 movingPos = EvaluateTierVector(walkPos, runPos, sprintPos, ref state);
        Vector3 movingEuler = EvaluateTierVector(walkEuler, runEuler, sprintEuler, ref state);
        movingPos.x = movingPos.x + (Mathf.Sin(state.RunWeight * Mathf.PI) * 0.03f);

        float lagAngle = (state.GaitCycles * TwoPi) - AxeInertialLagRadians;
        float lagDrop = EvaluateStepWeightWave(ComputeStepUnitPhase(WrapUnitPhase(state.GaitCycles - AxeInertialLagCycles)));
        float lagCos = Mathf.Cos(lagAngle);

        movingPos = movingPos + new Vector3(
            (-0.012f * lagCos * state.RunWeight) + (0.018f * state.SmoothedTurnNorm * state.MoveWeight),
            lagDrop * EvaluateTierValue(0.012f, 0.022f, 0.024f, ref state),
            lagCos * EvaluateTierValue(0.046f, 0.040f, 0.030f, ref state)
        );
        movingEuler = movingEuler + new Vector3(
            -lagDrop * EvaluateTierValue(1.8f, 3.0f, 3.4f, ref state),
            (-lagCos * EvaluateTierValue(2.8f, 4.0f, 3.6f, ref state)) - (state.SmoothedTurnNorm * 6f),
            lagCos * EvaluateTierValue(2.0f, 3.0f, 3.8f, ref state)
        );

        DirectionalWalkWeights dirWeights = _directionalHelper.ComputeWeights(ref state);
        _directionalHelper.ApplyRightHandAxeDirectionalModifiers(
            rig.RightHandRestPos, ref state, ref dirWeights, ref movingPos, ref movingEuler
        );

        SetPivot(
            rig.RightHandPivot,
            Vector3.Lerp(idlePos, movingPos, state.MoveWeight),
            Quaternion.Euler(Vector3.Lerp(idleEuler, movingEuler, state.MoveWeight)),
            blend
        );
    }

    private float EvaluateTierValue(float walkVal, float runVal, float sprintVal, ref PlayerLocomotionPoseState state)
    {
        return Mathf.Lerp(Mathf.Lerp(walkVal, runVal, state.RunWeight), sprintVal, state.SprintWeight);
    }

    private Vector3 EvaluateTierVector(Vector3 walkVec, Vector3 runVec, Vector3 sprintVec, ref PlayerLocomotionPoseState state)
    {
        return Vector3.Lerp(Vector3.Lerp(walkVec, runVec, state.RunWeight), sprintVec, state.SprintWeight);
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
