using UnityEngine;

public struct DirectionalWalkWeights
{
    public float Forward;
    public float Backward;
    public float StrafeLeft;
    public float StrafeRight;
    public float StrafeAbs;
    public float StrafeSign;
}

public class PlayerDirectionalWalkPoseHelper
{
    private const float TwoPi = Mathf.PI * 2f;

    public DirectionalWalkWeights ComputeWeights(ref PlayerLocomotionPoseState state)
    {
        DirectionalWalkWeights w = new DirectionalWalkWeights();
        float dirX = Mathf.Clamp(state.LocalMoveDirX, -1f, 1f);
        float dirZ = Mathf.Clamp(state.LocalMoveDirZ, -1f, 1f);

        w.Forward = Mathf.Clamp01(dirZ);
        w.Backward = Mathf.Clamp01(-dirZ);
        w.StrafeRight = Mathf.Clamp01(dirX);
        w.StrafeLeft = Mathf.Clamp01(-dirX);
        w.StrafeAbs = Mathf.Abs(dirX);
        w.StrafeSign = dirX;
        return w;
    }

    public void ApplyTorsoDirectionalModifiers(
        ref PlayerLocomotionPoseState state,
        ref DirectionalWalkWeights w,
        ref float torsoLean,
        ref float torsoYaw,
        ref float torsoRoll,
        ref float torsoShiftX,
        ref float torsoDropY,
        ref float torsoOffsetZ)
    {
        float moveWeight = state.MoveWeight;
        if (moveWeight <= 0.001f)
        {
            return;
        }

        float nonForwardWeight = Mathf.Clamp01(w.Backward + w.StrafeAbs);
        if (nonForwardWeight <= 0.001f)
        {
            return;
        }

        // Replace forward run lean with cautious upright/back lean on backpedal and athletic poise on strafe
        float strafeLean = 5.5f * moveWeight;
        float backpedalLean = -8.0f * moveWeight;
        float directionalLean = (torsoLean * w.Forward) + (strafeLean * w.StrafeAbs) + (backpedalLean * w.Backward);
        torsoLean = Mathf.Lerp(torsoLean, directionalLean, nonForwardWeight);

        // Open shoulders into the sidestep or defensive backpedal stance while keeping chest combat-ready
        float strafeShoulderYaw = (-w.StrafeSign * 21f) * moveWeight;
        float backpedalShoulderYaw = (13f * w.Backward) * moveWeight;
        float strideCounterScale = Mathf.Lerp(1f, 0.55f, nonForwardWeight);
        torsoYaw = (torsoYaw * strideCounterScale) + strafeShoulderYaw + backpedalShoulderYaw;

        // Bank torso subtly into the lateral strafe direction (+Z tips left, -Z tips right)
        float strafeBankRoll = (-w.StrafeSign * 11f) * moveWeight;
        torsoRoll = torsoRoll + strafeBankRoll;

        // Shift center of mass slightly into the strafe and lower hips into a coiled combat stance
        torsoShiftX = torsoShiftX + (w.StrafeSign * 0.055f * moveWeight);
        torsoDropY = torsoDropY - (((0.042f * w.StrafeAbs) + (0.052f * w.Backward)) * moveWeight);
        torsoOffsetZ = torsoOffsetZ - (0.035f * w.Backward * moveWeight);
    }

    public void ApplyHeadDirectionalModifiers(
        float torsoYaw,
        float torsoRoll,
        ref PlayerLocomotionPoseState state,
        ref DirectionalWalkWeights w,
        ref float headPitch,
        ref float headYaw,
        ref float headRoll,
        ref float headOffsetX,
        ref float headOffsetZ)
    {
        float moveWeight = state.MoveWeight;
        if (moveWeight <= 0.001f)
        {
            return;
        }

        float nonForwardWeight = Mathf.Clamp01(w.Backward + w.StrafeAbs);
        if (nonForwardWeight <= 0.001f)
        {
            return;
        }

        // Strongly counter-rotate hood so the Warden's gaze stays glued onto the locked boss
        float lockedHeadYaw = -torsoYaw * 0.85f;
        headYaw = Mathf.Lerp(headYaw, lockedHeadYaw, nonForwardWeight);

        // Stabilize head roll and tilt slightly forward when backpedaling to watch incoming attacks
        float lockedHeadRoll = -torsoRoll * 0.35f;
        headRoll = Mathf.Lerp(headRoll, lockedHeadRoll, w.StrafeAbs * moveWeight);
        headPitch = headPitch + (5.5f * w.Backward * moveWeight);
        headOffsetX = headOffsetX + (w.StrafeSign * 0.025f * moveWeight);
        headOffsetZ = headOffsetZ + (0.025f * w.Backward * moveWeight);
    }

    public void ApplyLeftHandDirectionalModifiers(
        ref PlayerLocomotionPoseState state,
        ref DirectionalWalkWeights w,
        ref Vector3 movePos,
        ref Vector3 moveEuler)
    {
        float moveWeight = state.MoveWeight;
        if (moveWeight <= 0.001f)
        {
            return;
        }

        float nonForwardWeight = Mathf.Clamp01(w.Backward + w.StrafeAbs);
        if (nonForwardWeight <= 0.001f)
        {
            return;
        }

        float cycleWave = Mathf.Sin(state.GaitCycles * TwoPi);

        // Backpedal: raised forward guard gauntlet for balance and threat readiness
        Vector3 backPos = new Vector3(
            0.09f + (cycleWave * 0.025f),
            0.16f + (Mathf.Abs(cycleWave) * 0.028f),
            0.24f - (cycleWave * 0.055f)
        );
        Vector3 backEuler = new Vector3(-36f + (cycleWave * 8f), 20f, 14f);

        // Strafe Left: lead gauntlet extends left-forward balancing the sidestep
        Vector3 leftPos = new Vector3(
            -0.09f + (cycleWave * 0.045f),
            0.09f + (Mathf.Abs(cycleWave) * 0.03f),
            0.18f + (cycleWave * 0.05f)
        );
        Vector3 leftEuler = new Vector3(-24f, 16f, 24f);

        // Strafe Right: gauntlet draws slightly across front chest as counterbalance
        Vector3 rightPos = new Vector3(
            0.14f + (cycleWave * 0.04f),
            0.11f + (Mathf.Abs(cycleWave) * 0.028f),
            0.20f - (cycleWave * 0.045f)
        );
        Vector3 rightEuler = new Vector3(-28f, 28f, 12f);

        Vector3 blendedOffset = (backPos * w.Backward) + (leftPos * w.StrafeLeft) + (rightPos * w.StrafeRight);
        Vector3 blendedEuler = (backEuler * w.Backward) + (leftEuler * w.StrafeLeft) + (rightEuler * w.StrafeRight);

        float weightSum = w.Backward + w.StrafeLeft + w.StrafeRight;
        if (weightSum > 0.001f)
        {
            blendedOffset = blendedOffset / weightSum;
            blendedEuler = blendedEuler / weightSum;
        }

        // Blend out forward swing offset and apply directional guard/strafe hand pose
        Vector3 baseOffset = movePos;
        movePos = Vector3.Lerp(baseOffset, new Vector3(blendedOffset.x, blendedOffset.y, blendedOffset.z), nonForwardWeight);
        moveEuler = Vector3.Lerp(moveEuler, blendedEuler, nonForwardWeight);
    }

    public void ApplyRightHandAxeDirectionalModifiers(
        Vector3 rightHandRestPos,
        ref PlayerLocomotionPoseState state,
        ref DirectionalWalkWeights w,
        ref Vector3 movingPos,
        ref Vector3 movingEuler)
    {
        float moveWeight = state.MoveWeight;
        if (moveWeight <= 0.001f)
        {
            return;
        }

        float nonForwardWeight = Mathf.Clamp01(w.Backward + w.StrafeAbs);
        if (nonForwardWeight <= 0.001f)
        {
            return;
        }

        float lagWave = Mathf.Sin((state.GaitCycles * TwoPi) - 0.55f);

        // Backpedal: coiled upright battleaxe guard instead of trailing behind hip
        Vector3 backPos = rightHandRestPos + new Vector3(
            -0.03f + (lagWave * 0.018f),
            0.10f + (Mathf.Abs(lagWave) * 0.016f),
            0.15f - (lagWave * 0.022f)
        );
        Vector3 backEuler = new Vector3(6f, 26f + (lagWave * 4f), -56f);

        // Strafe Left: battleaxe poised tight across right flank ready to cleave
        Vector3 leftPos = rightHandRestPos + new Vector3(
            -0.02f + (lagWave * 0.020f),
            0.09f + (Mathf.Abs(lagWave) * 0.018f),
            0.10f + (lagWave * 0.024f)
        );
        Vector3 leftEuler = new Vector3(11f, 36f + (lagWave * 4f), -46f);

        // Strafe Right: battleaxe carried low-outward on leading right flank
        Vector3 rightPos = rightHandRestPos + new Vector3(
            0.12f + (lagWave * 0.022f),
            0.04f + (Mathf.Abs(lagWave) * 0.016f),
            0.08f + (lagWave * 0.022f)
        );
        Vector3 rightEuler = new Vector3(16f, 52f - (lagWave * 5f), -32f);

        Vector3 targetPos = (backPos * w.Backward) + (leftPos * w.StrafeLeft) + (rightPos * w.StrafeRight);
        Vector3 targetEuler = (backEuler * w.Backward) + (leftEuler * w.StrafeLeft) + (rightEuler * w.StrafeRight);

        float weightSum = w.Backward + w.StrafeLeft + w.StrafeRight;
        if (weightSum > 0.001f)
        {
            targetPos = targetPos / weightSum;
            targetEuler = targetEuler / weightSum;
        }

        movingPos = Vector3.Lerp(movingPos, targetPos, nonForwardWeight);
        movingEuler = Vector3.Lerp(movingEuler, targetEuler, nonForwardWeight);
    }

    public void ApplyScarfDirectionalFlow(
        ref PlayerLocomotionPoseState state,
        ref float basePitch,
        ref float swayYaw,
        ref float turnWhipRoll)
    {
        float moveWeight = state.MoveWeight;
        if (moveWeight <= 0.001f)
        {
            return;
        }

        DirectionalWalkWeights w = ComputeWeights(ref state);

        // Backpedal: wind comes from behind, dropping pitch and billowing gently out to the flank
        if (w.Backward > 0.001f)
        {
            float backScale = w.Backward * moveWeight;
            basePitch = Mathf.Lerp(basePitch, 5f, backScale);
            swayYaw = swayYaw + (18f * backScale);
            turnWhipRoll = turnWhipRoll + (10f * backScale);
        }

        // Strafe Left/Right: scarf trails cleanly opposite the lateral travel vector
        if (w.StrafeAbs > 0.001f)
        {
            float strafeScale = w.StrafeAbs * moveWeight;
            basePitch = Mathf.Lerp(basePitch, 14f, strafeScale * 0.65f);
            swayYaw = swayYaw + (w.StrafeSign * 34f * moveWeight);
            turnWhipRoll = turnWhipRoll - (w.StrafeSign * 24f * moveWeight);
        }
    }
}
