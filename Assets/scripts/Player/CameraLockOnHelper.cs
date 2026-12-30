using UnityEngine;

public struct CameraLockOnConfig
{
    public float YawFollowSpeed;
    public float PitchFollowSpeed;
    public float NearPitch;
    public float FarPitch;
    public float NearRange;
    public float FarRange;
    public float MinPitch;
    public float MaxPitch;

    public CameraLockOnConfig(
        float yawFollowSpeed,
        float pitchFollowSpeed,
        float nearPitch,
        float farPitch,
        float nearRange,
        float farRange,
        float minPitch,
        float maxPitch)
    {
        YawFollowSpeed = yawFollowSpeed;
        PitchFollowSpeed = pitchFollowSpeed;
        NearPitch = nearPitch;
        FarPitch = farPitch;
        NearRange = nearRange;
        FarRange = farRange;
        MinPitch = minPitch;
        MaxPitch = maxPitch;
    }
}

public class CameraLockOnHelper
{
    private const float HorizontalEpsilonSqr = 0.0025f;
    private const float ElevationPitchScale = 0.35f;
    private const float MaxElevationPitchBias = 6f;

    public void StepLockedAngles(
        Transform playerTransform,
        Vector3 currentOffset,
        PlayerLockOn lockOn,
        CameraLockOnConfig config,
        float dt,
        ref float yaw,
        ref float pitch)
    {
        if (dt <= 0f || playerTransform == null || lockOn == null)
        {
            return;
        }

        Vector3 targetWorldPosition;
        if (lockOn.TryGetLockWorldPosition(out targetWorldPosition) == false)
        {
            return;
        }

        Quaternion horizontalRot = Quaternion.Euler(0f, yaw, 0f);
        Vector3 focusPoint = playerTransform.position + (horizontalRot * currentOffset);
        Vector3 toTarget = targetWorldPosition - playerTransform.position;
        Vector3 flatToTarget = new Vector3(toTarget.x, 0f, toTarget.z);
        float horizontalDistSqr = flatToTarget.sqrMagnitude;
        if (horizontalDistSqr < HorizontalEpsilonSqr)
        {
            return;
        }

        float horizontalDist = Mathf.Sqrt(horizontalDistSqr);
        float desiredYaw = Mathf.Atan2(flatToTarget.x, flatToTarget.z) * Mathf.Rad2Deg;

        float rangeSpan = Mathf.Max(0.5f, config.FarRange - config.NearRange);
        float distanceT = Mathf.Clamp01((horizontalDist - config.NearRange) / rangeSpan);
        float basePitch = Mathf.Lerp(config.NearPitch, config.FarPitch, distanceT);

        // Gently tilt if the locked anchor sits notably lower (e.g. downed staggered core) or higher
        float verticalDelta = targetWorldPosition.y - focusPoint.y;
        float rawLookPitch = -Mathf.Atan2(verticalDelta, horizontalDist) * Mathf.Rad2Deg;
        float elevationBias = Mathf.Clamp(
            (rawLookPitch - basePitch) * ElevationPitchScale,
            -MaxElevationPitchBias,
            MaxElevationPitchBias
        );

        float desiredPitch = Mathf.Clamp(basePitch + elevationBias, config.MinPitch, config.MaxPitch);

        float yawRate = Mathf.Max(1f, config.YawFollowSpeed);
        float pitchRate = Mathf.Max(1f, config.PitchFollowSpeed);
        float yawStep = 1f - Mathf.Exp(-yawRate * dt);
        float pitchStep = 1f - Mathf.Exp(-pitchRate * dt);

        yaw = Mathf.LerpAngle(yaw, desiredYaw, yawStep);
        pitch = Mathf.Lerp(pitch, desiredPitch, pitchStep);
    }
}
