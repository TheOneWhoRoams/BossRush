using UnityEngine;

public static class BossTreeStaggerMotion
{
    public const float CoreDropEnd = 0.42f;
    public const float CoreBounce1End = 0.70f;
    public const float CoreBounce2End = 0.88f;
    public const float CoreBounce3End = 0.98f;

    public static void ComputeStaggerDirections(
        Transform ownerTransform,
        Transform trunkAnchor,
        Transform corePivot,
        Vector3 coreRestWorldPos,
        Transform instigator,
        float coreBounceAngleOffset,
        out Vector3 fallDirXZ,
        out Vector3 bounceDirXZ)
    {
        Vector3 bossCenter = ownerTransform.position;
        if (trunkAnchor != null)
        {
            bossCenter = trunkAnchor.position;
        }
        else if (corePivot != null)
        {
            bossCenter = coreRestWorldPos;
        }

        Vector3 awayFromPlayer = Vector3.forward;
        if (instigator != null)
        {
            Vector3 delta = bossCenter - instigator.position;
            delta.y = 0f;
            if (delta.sqrMagnitude > 0.001f)
            {
                awayFromPlayer = delta.normalized;
            }
        }

        fallDirXZ = awayFromPlayer;
        Quaternion sidewaysRot = Quaternion.AngleAxis(coreBounceAngleOffset, Vector3.up);
        bounceDirXZ = (sidewaysRot * fallDirXZ).normalized;
    }

    public static bool EvaluateUpperTrunkCollapse(
        float elapsed,
        Transform upperTrunkPivot,
        Vector3 fallDirXZ,
        Vector3 upperFallStartPos,
        Quaternion upperFallStartRot,
        Vector3 upperRestWorldPos,
        Quaternion upperRestWorldRot,
        float floorY,
        float upperFallOutwardOffset,
        float upperFallGroundedY,
        float upperDropDuration,
        float upperTipDuration,
        float upperReboundDuration,
        out Vector3 impactPos)
    {
        impactPos = Vector3.zero;
        if (upperTrunkPivot == null)
        {
            return false;
        }

        Vector3 tiltAxis = Vector3.Cross(Vector3.up, fallDirXZ).normalized;
        Vector3 dropPos = new Vector3(upperRestWorldPos.x, 3.55f, upperRestWorldPos.z);
        Vector3 finalPos = new Vector3(
            upperRestWorldPos.x + (fallDirXZ.x * upperFallOutwardOffset),
            floorY + upperFallGroundedY,
            upperRestWorldPos.z + (fallDirXZ.z * upperFallOutwardOffset)
        );
        Quaternion finalRot = Quaternion.AngleAxis(90f, tiltAxis) * upperRestWorldRot;

        float tipEnd = upperDropDuration + upperTipDuration;
        float reboundEnd = tipEnd + upperReboundDuration;

        if (elapsed < upperDropDuration)
        {
            float u = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, upperDropDuration));
            float gravityEase = u * u;
            upperTrunkPivot.position = Vector3.Lerp(upperFallStartPos, dropPos, gravityEase);
            upperTrunkPivot.rotation = Quaternion.Slerp(upperFallStartRot, Quaternion.AngleAxis(5f, tiltAxis) * upperRestWorldRot, u);
            return false;
        }

        if (elapsed < tipEnd)
        {
            float u = Mathf.Clamp01((elapsed - upperDropDuration) / Mathf.Max(0.01f, upperTipDuration));
            float accelEase = u * u;
            float angle = Mathf.Lerp(5f, 90f, accelEase);

            upperTrunkPivot.position = Vector3.Lerp(dropPos, finalPos, accelEase);
            upperTrunkPivot.rotation = Quaternion.AngleAxis(angle, tiltAxis) * upperRestWorldRot;
            return false;
        }

        if (elapsed < reboundEnd)
        {
            impactPos = finalPos;
            float u = Mathf.Clamp01((elapsed - tipEnd) / Mathf.Max(0.01f, upperReboundDuration));
            float thudArc = Mathf.Sin(u * Mathf.PI);
            float reboundAngle = 90f - (thudArc * 5.5f);
            Vector3 reboundPos = finalPos + new Vector3(0f, thudArc * 0.16f, 0f);

            upperTrunkPivot.position = reboundPos;
            upperTrunkPivot.rotation = Quaternion.AngleAxis(reboundAngle, tiltAxis) * upperRestWorldRot;
            return true;
        }

        upperTrunkPivot.position = finalPos;
        upperTrunkPivot.rotation = finalRot;
        return false;
    }

    public static void EvaluateCorePingPongBounce(
        float elapsed,
        float dt,
        Transform corePivot,
        Vector3 bounceDirXZ,
        Vector3 coreFallStartPos,
        Vector3 coreRestWorldPos,
        float floorY,
        float coreDropRadius,
        float coreVisualRadius,
        float bounce1Height,
        float bounce2Height,
        float bounce3Height,
        ref float coreRollAngle,
        out int bounceIndex,
        out float bounceStrength,
        out Vector3 impactPos)
    {
        bounceIndex = 0;
        bounceStrength = 0f;
        impactPos = Vector3.zero;

        if (corePivot == null)
        {
            return;
        }

        float groundY = floorY + coreVisualRadius;
        float startY = coreFallStartPos.y;
        float horizDistance = 0f;
        float posY = groundY;
        float rollSpeed = 0f;

        if (elapsed < CoreDropEnd)
        {
            float u = Mathf.Clamp01(elapsed / CoreDropEnd);
            horizDistance = Mathf.Lerp(0f, 0.60f, u) * coreDropRadius;
            posY = Mathf.Lerp(startY, groundY, u * u);
            rollSpeed = 420f;
        }
        else if (elapsed < CoreBounce1End)
        {
            float u = Mathf.Clamp01((elapsed - CoreDropEnd) / (CoreBounce1End - CoreDropEnd));
            horizDistance = Mathf.Lerp(0.60f, 0.86f, u) * coreDropRadius;
            posY = groundY + (4f * bounce1Height * u * (1f - u));
            rollSpeed = 320f;
            bounceIndex = 1;
            bounceStrength = 1.0f;
            impactPos = new Vector3(
                coreRestWorldPos.x + (bounceDirXZ.x * (0.60f * coreDropRadius)),
                groundY,
                coreRestWorldPos.z + (bounceDirXZ.z * (0.60f * coreDropRadius))
            );
        }
        else if (elapsed < CoreBounce2End)
        {
            float u = Mathf.Clamp01((elapsed - CoreBounce1End) / (CoreBounce2End - CoreBounce1End));
            horizDistance = Mathf.Lerp(0.86f, 0.96f, u) * coreDropRadius;
            posY = groundY + (4f * bounce2Height * u * (1f - u));
            rollSpeed = 190f;
            bounceIndex = 2;
            bounceStrength = 0.62f;
            impactPos = new Vector3(
                coreRestWorldPos.x + (bounceDirXZ.x * (0.86f * coreDropRadius)),
                groundY,
                coreRestWorldPos.z + (bounceDirXZ.z * (0.86f * coreDropRadius))
            );
        }
        else if (elapsed < CoreBounce3End)
        {
            float u = Mathf.Clamp01((elapsed - CoreBounce2End) / (CoreBounce3End - CoreBounce2End));
            horizDistance = Mathf.Lerp(0.96f, 1.0f, u) * coreDropRadius;
            posY = groundY + (4f * bounce3Height * u * (1f - u));
            rollSpeed = 75f;
            bounceIndex = 3;
            bounceStrength = 0.30f;
            impactPos = new Vector3(
                coreRestWorldPos.x + (bounceDirXZ.x * (0.96f * coreDropRadius)),
                groundY,
                coreRestWorldPos.z + (bounceDirXZ.z * (0.96f * coreDropRadius))
            );
        }
        else
        {
            horizDistance = coreDropRadius;
            posY = groundY;
            rollSpeed = 0f;
        }

        Vector3 targetPos = new Vector3(
            coreRestWorldPos.x + (bounceDirXZ.x * horizDistance),
            posY,
            coreRestWorldPos.z + (bounceDirXZ.z * horizDistance)
        );
        corePivot.position = targetPos;

        if (rollSpeed > 0f)
        {
            coreRollAngle = coreRollAngle + (rollSpeed * dt);
            Vector3 rollAxis = Vector3.Cross(Vector3.up, bounceDirXZ).normalized;
            corePivot.rotation = Quaternion.AngleAxis(coreRollAngle, rollAxis);
        }
    }
}
