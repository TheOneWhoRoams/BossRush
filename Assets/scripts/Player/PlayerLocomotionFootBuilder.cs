using UnityEngine;

public class PlayerLocomotionFootBuilder
{
    private const float WalkRunStanceFraction = 0.56f;
    private const float SprintStanceFraction = 0.44f;
    private const float SoleBottomLocalY = -0.16f;
    private const float BootHeelLocalZ = -0.17f;
    private const float BootToeLocalZ = 0.25f;

    public void AnimateFeetLocomotion(
        float blend,
        float intensityScale,
        ref PlayerLocomotionPoseState state,
        ref PlayerLocomotionRig rig,
        ref PlayerLocomotionSettings settings)
    {
        float clampedScale = Mathf.Clamp01(intensityScale);
        float activeWeight = Mathf.Clamp01(state.MoveWeight * clampedScale);
        float idleStanceWeight = (1f - state.MoveWeight) * clampedScale;

        float halfStride = EvaluateTierValue(
            settings.WalkHalfStride, settings.RunHalfStride, settings.SprintHalfStride, ref state
        );
        float liftHeight = EvaluateTierValue(
            settings.WalkLiftHeight, settings.RunLiftHeight, settings.SprintLiftHeight, ref state
        );
        float stanceFrac = Mathf.Lerp(WalkRunStanceFraction, SprintStanceFraction, state.SprintWeight);

        AnimateSingleFoot(
            rig.LeftFootPivot, rig.LeftFootRestPos, state.GaitCycles, -1f,
            activeWeight, idleStanceWeight, halfStride, liftHeight, stanceFrac, blend, ref state
        );

        float rightPhase = state.GaitCycles + 0.5f;
        if (rightPhase >= 1f)
        {
            rightPhase = rightPhase - 1f;
        }

        AnimateSingleFoot(
            rig.RightFootPivot, rig.RightFootRestPos, rightPhase, 1f,
            activeWeight, idleStanceWeight, halfStride, liftHeight, stanceFrac, blend, ref state
        );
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
        float blend,
        ref PlayerLocomotionPoseState state)
    {
        if (footPivot == null)
        {
            return;
        }

        float strideFront = halfStride * 0.96f;
        float strideBack = halfStride * 1.04f;
        float heelStrikePitch = EvaluateTierValue(-14f, -18f, -22f, ref state);
        float toeOffPitch = EvaluateTierValue(22f, 30f, 38f, ref state);
        float swingDragPitch = EvaluateTierValue(18f, 26f, 32f, ref state);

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
            rawPitch = EvaluateStanceFootPitch(s, heelStrikePitch, toeOffPitch);
        }
        else
        {
            float w = (cycleU - stanceFrac) / (1f - stanceFrac);
            travel = Mathf.Lerp(-strideBack, strideFront, Mathf.Lerp(w, Mathf.SmoothStep(0f, 1f, w), 0.75f));

            float liftShape = Mathf.Sin(Mathf.Pow(w, 0.78f) * Mathf.PI);
            liftY = liftShape * liftHeight;
            swingOutwardX = sideSign * liftShape * 0.028f * state.MoveWeight;
            rawPitch = EvaluateSwingFootPitch(w, toeOffPitch, swingDragPitch, heelStrikePitch);
        }

        float absStrafeX = Mathf.Abs(state.LocalMoveDirX);
        float forwardZ = (travel * state.LocalMoveDirZ) - (sideSign * absStrafeX * 0.045f);
        float lateralX = (travel * state.LocalMoveDirX * 0.45f) + (sideSign * absStrafeX * 0.08f) + swingOutwardX;

        float finalPitchX = rawPitch * state.LocalMoveDirZ * activeWeight;
        float finalRollZ = -(travel * state.LocalMoveDirX * 16f) * activeWeight;
        float idleFootZ = -sideSign * 0.035f * idleStanceWeight;
        float idleFootYaw = sideSign * 7f * idleStanceWeight;

        float groundCompY = ComputeBootGroundClearance(finalPitchX);
        Vector3 offset = new Vector3(
            lateralX * activeWeight,
            groundCompY + (liftY * activeWeight),
            (forwardZ * activeWeight) + idleFootZ
        );
        SetPivot(footPivot, footRestPos + offset, Quaternion.Euler(finalPitchX, idleFootYaw, finalRollZ), blend);
    }

    private float EvaluateStanceFootPitch(float s, float heelStrikePitch, float toeOffPitch)
    {
        if (s < 0.22f)
        {
            return Mathf.Lerp(heelStrikePitch, 0f, Mathf.SmoothStep(0f, 1f, s / 0.22f));
        }

        if (s < 0.62f)
        {
            return 0f;
        }

        return Mathf.Lerp(0f, toeOffPitch, Mathf.SmoothStep(0f, 1f, (s - 0.62f) / 0.38f));
    }

    private float EvaluateSwingFootPitch(float w, float toeOffPitch, float swingDragPitch, float heelStrikePitch)
    {
        if (w < 0.25f)
        {
            return Mathf.Lerp(toeOffPitch, swingDragPitch, Mathf.SmoothStep(0f, 1f, w / 0.25f));
        }

        if (w < 0.78f)
        {
            return Mathf.Lerp(swingDragPitch, heelStrikePitch * 1.12f, Mathf.SmoothStep(0f, 1f, (w - 0.25f) / 0.53f));
        }

        return Mathf.Lerp(heelStrikePitch * 1.12f, heelStrikePitch, Mathf.SmoothStep(0f, 1f, (w - 0.78f) / 0.22f));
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

    private float EvaluateTierValue(float walkVal, float runVal, float sprintVal, ref PlayerLocomotionPoseState state)
    {
        return Mathf.Lerp(Mathf.Lerp(walkVal, runVal, state.RunWeight), sprintVal, state.SprintWeight);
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
