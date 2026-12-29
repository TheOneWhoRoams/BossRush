using System.Collections;
using UnityEngine;

public static class VineLashSlamHelper
{
    private const float SlamHeaveBase = 0.82f;
    private const float SlamDropDurationMin = 0.18f;
    private const float SlamDropDurationMax = 0.28f;
    private const float SlamTrackingLockFraction = 0.65f;
    private const float MinSlamTargetDistance = 3.5f;
    private const float SlamPivotBackOffset = 2.6f;
    private const float MinSlamPivotOffset = 1.8f;
    private const float SlamCanopySpanLength = 4.6f;
    private const float MinSlamExposeRecovery = 1.50f;

    public static IEnumerator Execute(
        BossContext context,
        BossTreeVisualController treeVisuals,
        Vector3 trunkCenterXZ,
        float floorY,
        float maxSlamDistance,
        float speedScale,
        float recoveryDuration,
        float damage,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce)
    {
        Transform upperPivot = null;
        Vector3 restPos = Vector3.zero;
        Quaternion restRot = Quaternion.identity;

        if (treeVisuals != null && treeVisuals.UpperTrunkPivot != null)
        {
            upperPivot = treeVisuals.UpperTrunkPivot;
            restPos = treeVisuals.UpperRestWorldPos;
            restRot = treeVisuals.UpperRestWorldRot;
            treeVisuals.SetUpperTrunkExternallyControlled(true);
        }

        Vector3 slamDirXZ = VineLashFinisherHelper.ComputeHorizontalDirectionToPlayer(trunkCenterXZ, context.PlayerTransform);
        float trackedDistance = ComputeClampedPlayerDistance(trunkCenterXZ, context.PlayerTransform, maxSlamDistance);

        float heaveDuration = SlamHeaveBase * speedScale;
        float safeHeaveDuration = Mathf.Max(0.1f, heaveDuration);
        float heaveElapsed = 0f;
        Vector3 heavePos = restPos + new Vector3(0f, 0.95f, 0f);
        Quaternion heaveRot = restRot;

        context.PlayAudioAt(CombatAudioCueId.BossVineCoilTelegraph, context.CoreWorldPosition);

        while (heaveElapsed < heaveDuration)
        {
            heaveElapsed = heaveElapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(heaveElapsed / safeHeaveDuration);
            float smooth = progress * progress * (3f - (2f * progress));

            if (progress <= SlamTrackingLockFraction)
            {
                Vector3 desiredDir = VineLashFinisherHelper.ComputeHorizontalDirectionToPlayer(trunkCenterXZ, context.PlayerTransform);
                slamDirXZ = Vector3.Slerp(slamDirXZ, desiredDir, Mathf.Clamp01(Time.deltaTime * 8f)).normalized;

                float desiredDist = ComputeClampedPlayerDistance(trunkCenterXZ, context.PlayerTransform, maxSlamDistance);
                trackedDistance = Mathf.Lerp(trackedDistance, desiredDist, Mathf.Clamp01(Time.deltaTime * 8f));
            }

            Vector3 tiltAxis = Vector3.Cross(Vector3.up, slamDirXZ).normalized;
            heavePos = restPos + new Vector3(-slamDirXZ.x * 0.45f * smooth, 0.95f * smooth, -slamDirXZ.z * 0.45f * smooth);
            heaveRot = Quaternion.AngleAxis(-24f * smooth, tiltAxis) * restRot;

            if (upperPivot != null)
            {
                upperPivot.position = heavePos;
                upperPivot.rotation = heaveRot;
            }

            yield return null;
        }

        float pivotOutwardOffset = Mathf.Max(MinSlamPivotOffset, trackedDistance - SlamPivotBackOffset);
        float maxPivotOffset = Mathf.Max(MinSlamPivotOffset + 0.5f, maxSlamDistance - SlamPivotBackOffset);
        float lungeNorm = Mathf.Clamp01((pivotOutwardOffset - MinSlamPivotOffset) / (maxPivotOffset - MinSlamPivotOffset));
        float dropDuration = Mathf.Lerp(SlamDropDurationMin, SlamDropDurationMax, lungeNorm);
        float lungeArcHeight = Mathf.Lerp(0.15f, 1.10f, lungeNorm);

        Vector3 slamTiltAxis = Vector3.Cross(Vector3.up, slamDirXZ).normalized;
        Vector3 slammedPos = new Vector3(
            restPos.x + (slamDirXZ.x * pivotOutwardOffset),
            floorY + 1.45f,
            restPos.z + (slamDirXZ.z * pivotOutwardOffset)
        );
        Quaternion slammedRot = Quaternion.AngleAxis(82f, slamTiltAxis) * restRot;

        BossCombatHitHelper.ClearHitTargets(context);
        float dropElapsed = 0f;
        while (dropElapsed < dropDuration)
        {
            dropElapsed = dropElapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(dropElapsed / dropDuration);
            float horizProgress = progress * progress * (3f - (2f * progress));
            float vertProgress = progress * progress;

            if (upperPivot != null)
            {
                float curX = Mathf.Lerp(heavePos.x, slammedPos.x, horizProgress);
                float curZ = Mathf.Lerp(heavePos.z, slammedPos.z, horizProgress);
                float curY = Mathf.Lerp(heavePos.y, slammedPos.y, vertProgress) + (Mathf.Sin(progress * Mathf.PI) * lungeArcHeight);
                upperPivot.position = new Vector3(curX, curY, curZ);
                upperPivot.rotation = Quaternion.Slerp(heaveRot, slammedRot, vertProgress);
            }

            if (progress >= 0.60f)
            {
                ApplySlamHitCheck(context, trunkCenterXZ, floorY, slamDirXZ, pivotOutwardOffset, damage, poiseDamage, knockbackForce, knockbackUpwardForce);
            }

            yield return null;
        }

        if (upperPivot != null)
        {
            upperPivot.position = slammedPos;
            upperPivot.rotation = slammedRot;
        }

        context.PlayAudioAt(CombatAudioCueId.BossTrunkSlamImpact, slammedPos);
        ApplySlamHitCheck(context, trunkCenterXZ, floorY, slamDirXZ, pivotOutwardOffset, damage, poiseDamage, knockbackForce, knockbackUpwardForce);

        if (treeVisuals != null)
        {
            treeVisuals.SetCoreExposed(true);
            treeVisuals.SetCorePunishWindow(true);
        }

        float exposeRecovery = Mathf.Max(MinSlamExposeRecovery, recoveryDuration);
        float recoveryElapsed = 0f;
        bool retractedEarly = false;
        while (recoveryElapsed < exposeRecovery)
        {
            recoveryElapsed = recoveryElapsed + Time.deltaTime;

            if (retractedEarly == false && treeVisuals != null && treeVisuals.IsCoreExposed == false)
            {
                retractedEarly = true;
                float remaining = exposeRecovery - recoveryElapsed;
                if (remaining > VineLashFinisherHelper.PostRetractHoldGrace)
                {
                    exposeRecovery = recoveryElapsed + VineLashFinisherHelper.PostRetractHoldGrace;
                }
            }

            if (recoveryElapsed >= (exposeRecovery * 0.50f))
            {
                context.SetInterruptibleRecovery(true);
            }

            if (upperPivot != null && recoveryElapsed < 0.14f)
            {
                float reboundU = Mathf.Clamp01(recoveryElapsed / 0.14f);
                float thud = Mathf.Sin(reboundU * Mathf.PI);
                upperPivot.position = slammedPos + new Vector3(0f, thud * 0.18f, 0f);
                upperPivot.rotation = Quaternion.AngleAxis(82f - (thud * 5f), slamTiltAxis) * restRot;
            }
            else if (upperPivot != null)
            {
                upperPivot.position = slammedPos;
                upperPivot.rotation = slammedRot;
            }

            yield return null;
        }

        if (treeVisuals != null)
        {
            treeVisuals.SetCorePunishWindow(false);
        }

        IEnumerator lift = VineLashFinisherHelper.RelevitateUpperTrunk(upperPivot, treeVisuals, slammedPos, slammedRot, restPos, restRot);
        while (lift.MoveNext() == true)
        {
            yield return lift.Current;
        }

        context.SetInterruptibleRecovery(false);
    }

    private static void ApplySlamHitCheck(
        BossContext context,
        Vector3 trunkCenterXZ,
        float floorY,
        Vector3 slamDirXZ,
        float pivotOutwardOffset,
        float damage,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce)
    {
        float innerEdge = Mathf.Max(1.1f, pivotOutwardOffset - 0.35f);
        float outerEdge = pivotOutwardOffset + SlamCanopySpanLength;
        float activeLength = Mathf.Max(2.2f, outerEdge - innerEdge);
        float midDistance = innerEdge + (activeLength * 0.5f);

        Vector3 boxCenter = new Vector3(
            trunkCenterXZ.x + (slamDirXZ.x * midDistance),
            floorY + 1.35f,
            trunkCenterXZ.z + (slamDirXZ.z * midDistance)
        );
        Vector3 halfExtents = new Vector3(1.60f, 1.40f, activeLength * 0.5f);
        Quaternion orientation = Quaternion.LookRotation(slamDirXZ, Vector3.up);

        BossCombatHitHelper.ApplyOverlapBoxHit(
            context,
            boxCenter,
            halfExtents,
            orientation,
            trunkCenterXZ,
            damage,
            poiseDamage,
            knockbackForce * 0.85f,
            knockbackUpwardForce * 0.65f,
            true
        );
    }

    private static float ComputeClampedPlayerDistance(Vector3 trunkCenterXZ, Transform playerTransform, float maxDistance)
    {
        if (playerTransform == null)
        {
            return MinSlamTargetDistance;
        }

        Vector3 delta = playerTransform.position - trunkCenterXZ;
        delta.y = 0f;
        return Mathf.Clamp(delta.magnitude, MinSlamTargetDistance, maxDistance);
    }
}
