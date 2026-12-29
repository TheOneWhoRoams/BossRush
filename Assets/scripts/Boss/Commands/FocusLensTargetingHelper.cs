using UnityEngine;

public static class FocusLensTargetingHelper
{
    private const float FloorPassThroughExtension = 0.8f;
    private const float PlayerChestHeightOffset = 0.9f;
    private static readonly Vector3 PlayerChestOffset = new Vector3(0f, PlayerChestHeightOffset, 0f);

    public static Vector3 ComputeBeamEndPoint(
        Vector3 origin,
        Transform playerTransform,
        float floorY,
        float beamRange)
    {
        Vector3 direction = Vector3.forward;
        if (playerTransform != null)
        {
            Vector3 targetPos = playerTransform.position + PlayerChestOffset;
            Vector3 delta = targetPos - origin;
            if (delta.sqrMagnitude > 0.001f)
            {
                direction = delta.normalized;
            }
        }

        return ComputeRayEndPoint(origin, direction, floorY, beamRange);
    }

    public static Vector3 ComputeRayEndPoint(
        Vector3 origin,
        Vector3 direction,
        float floorY,
        float beamRange)
    {
        float effectiveDistance = beamRange;
        if (direction.y < -0.01f)
        {
            float distToFloor = (floorY - origin.y) / direction.y;
            float extendedFloorDist = distToFloor + FloorPassThroughExtension;
            if (distToFloor > 1.5f && extendedFloorDist < effectiveDistance)
            {
                effectiveDistance = extendedFloorDist;
            }
        }

        return origin + (direction * effectiveDistance);
    }

    public static float ComputeYawToPlayer(Vector3 origin, Transform playerTransform)
    {
        if (playerTransform == null)
        {
            return 0f;
        }

        Vector3 delta = playerTransform.position - origin;
        delta.y = 0f;
        if (delta.sqrMagnitude < 0.001f)
        {
            return 0f;
        }

        return Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
    }

    public static float ComputePitchToPlayer(Vector3 origin, Transform playerTransform)
    {
        if (playerTransform == null)
        {
            return -8f;
        }

        Vector3 targetPos = playerTransform.position + PlayerChestOffset;
        Vector3 delta = targetPos - origin;
        float horizDist = Mathf.Sqrt((delta.x * delta.x) + (delta.z * delta.z));
        if (horizDist < 0.1f)
        {
            return -25f;
        }

        float pitchDeg = Mathf.Atan2(delta.y, horizDist) * Mathf.Rad2Deg;
        return Mathf.Clamp(pitchDeg, -38f, 10f);
    }

    public static Vector3 DirectionFromYawPitch(float yawDeg, float pitchDeg)
    {
        float yawRad = yawDeg * Mathf.Deg2Rad;
        float pitchRad = pitchDeg * Mathf.Deg2Rad;
        float cosPitch = Mathf.Cos(pitchRad);

        return new Vector3(
            Mathf.Sin(yawRad) * cosPitch,
            Mathf.Sin(pitchRad),
            Mathf.Cos(yawRad) * cosPitch
        ).normalized;
    }
}
