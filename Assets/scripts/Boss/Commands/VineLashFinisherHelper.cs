using System.Collections;
using UnityEngine;

public static class VineLashFinisherHelper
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
    private const float PostRetractHoldGrace = 0.35f;
    private const float SlamRelevitateDuration = 0.48f;

    private const float SpinWindupBase = 0.78f;
    private const float SpinHoldBeat = 0.14f;
    private const float SpinActiveDuration = 0.62f;
    private const float SpinOvershootDuration = 0.22f;
    private const float SpinPivotOutwardOffset = 2.20f;
    private const float SpinSweepOuterReach = 7.40f;
    private const float SpinSweepHeightOffset = 1.38f;
    private const float MinSpinExposeRecovery = 1.50f;

    public static IEnumerator ExecuteUpperTrunkSlam(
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

        Vector3 slamDirXZ = ComputeHorizontalDirectionToPlayer(trunkCenterXZ, context.PlayerTransform);
        float trackedDistance = ComputeClampedPlayerDistance(trunkCenterXZ, context.PlayerTransform, maxSlamDistance);

        float heaveDuration = SlamHeaveBase * speedScale;
        float heaveElapsed = 0f;
        Vector3 heavePos = restPos + new Vector3(0f, 0.95f, 0f);
        Quaternion heaveRot = restRot;

        context.PlayAudioAt(CombatAudioCueId.BossVineCoilTelegraph, context.CoreWorldPosition);

        while (heaveElapsed < heaveDuration)
        {
            heaveElapsed = heaveElapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(heaveElapsed / Mathf.Max(0.1f, heaveDuration));
            float smooth = progress * progress * (3f - (2f * progress));

            if (progress <= SlamTrackingLockFraction)
            {
                Vector3 desiredDir = ComputeHorizontalDirectionToPlayer(trunkCenterXZ, context.PlayerTransform);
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
                if (remaining > PostRetractHoldGrace)
                {
                    exposeRecovery = recoveryElapsed + PostRetractHoldGrace;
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

        IEnumerator lift = RelevitateUpperTrunk(upperPivot, treeVisuals, slammedPos, slammedRot, restPos, restRot);
        while (lift.MoveNext() == true)
        {
            yield return lift.Current;
        }
    }

    public static IEnumerator ExecuteTrunkSpin90(
        BossContext context,
        BossTreeVisualController treeVisuals,
        Vector3 trunkCenterXZ,
        float floorY,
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

        // Start 65 degrees off player's current angle so the 90-degree sideways pitch reads clearly before whipping around
        Vector3 toPlayerXZ = ComputeHorizontalDirectionToPlayer(trunkCenterXZ, context.PlayerTransform);
        float playerYaw = Mathf.Atan2(toPlayerXZ.x, toPlayerXZ.z) * Mathf.Rad2Deg;
        float startYaw = playerYaw - 65f;

        Vector3 startDirXZ = YawToDirectionXZ(startYaw);
        Vector3 pitchReadyPos = new Vector3(
            restPos.x + (startDirXZ.x * SpinPivotOutwardOffset),
            floorY + SpinSweepHeightOffset,
            restPos.z + (startDirXZ.z * SpinPivotOutwardOffset)
        );
        Quaternion pitchReadyRot = ComputeSidewaysTrunkRotation(startDirXZ, restRot);

        // 1. Pitch upper trunk 90 degrees sideways down to torso height
        context.PlayAudioAt(CombatAudioCueId.BossVineCoilTelegraph, context.CoreWorldPosition);
        float windupDuration = Mathf.Max(0.35f, SpinWindupBase * speedScale);
        float windupElapsed = 0f;
        while (windupElapsed < windupDuration)
        {
            windupElapsed = windupElapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(windupElapsed / windupDuration);
            float smooth = progress * progress * (3f - (2f * progress));

            if (upperPivot != null)
            {
                Vector3 pos = Vector3.Lerp(restPos, pitchReadyPos, smooth);
                pos.y = pos.y + (Mathf.Sin(smooth * Mathf.PI) * 0.45f);
                upperPivot.position = pos;
                upperPivot.rotation = Quaternion.Slerp(restRot, pitchReadyRot, smooth);
            }

            yield return null;
        }

        // Brief coil hold beat before whipping 360 degrees
        float holdElapsed = 0f;
        while (holdElapsed < SpinHoldBeat)
        {
            holdElapsed = holdElapsed + Time.deltaTime;
            float coilBackYaw = startYaw - (12f * Mathf.Clamp01(holdElapsed / SpinHoldBeat));
            Vector3 coilDir = YawToDirectionXZ(coilBackYaw);
            if (upperPivot != null)
            {
                upperPivot.position = new Vector3(
                    restPos.x + (coilDir.x * SpinPivotOutwardOffset),
                    floorY + SpinSweepHeightOffset,
                    restPos.z + (coilDir.z * SpinPivotOutwardOffset)
                );
                upperPivot.rotation = ComputeSidewaysTrunkRotation(coilDir, restRot);
            }
            yield return null;
        }

        // 2. Fast 360-degree torso-height horizontal trunk sweep (forces timed i-frame roll)
        BossCombatHitHelper.ClearHitTargets(context);
        context.PlayAudioAt(CombatAudioCueId.BossRootSweepWhoosh, context.CoreWorldPosition);
        float spinElapsed = 0f;
        float currentYaw = startYaw - 12f;
        float endYaw = currentYaw + 360f;

        while (spinElapsed < SpinActiveDuration)
        {
            spinElapsed = spinElapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(spinElapsed / SpinActiveDuration);
            float eased = progress * progress * (3f - (2f * progress));
            currentYaw = Mathf.Lerp(startYaw - 12f, endYaw, eased);

            Vector3 dirXZ = YawToDirectionXZ(currentYaw);
            if (upperPivot != null)
            {
                upperPivot.position = new Vector3(
                    restPos.x + (dirXZ.x * SpinPivotOutwardOffset),
                    floorY + SpinSweepHeightOffset,
                    restPos.z + (dirXZ.z * SpinPivotOutwardOffset)
                );
                upperPivot.rotation = ComputeSidewaysTrunkRotation(dirXZ, restRot);
            }

            ApplySpinHitCheck(context, trunkCenterXZ, floorY, dirXZ, damage, poiseDamage, knockbackForce, knockbackUpwardForce);
            yield return null;
        }

        // 3. Expose Core during heavy spin deceleration & punish recovery
        if (treeVisuals != null)
        {
            treeVisuals.SetCoreExposed(true);
            treeVisuals.SetCorePunishWindow(true);
        }

        float exposeRecovery = Mathf.Max(MinSpinExposeRecovery, recoveryDuration);
        float recoveryElapsed = 0f;
        bool retractedEarly = false;
        Vector3 finalSettledPos = pitchReadyPos;
        Quaternion finalSettledRot = pitchReadyRot;

        while (recoveryElapsed < exposeRecovery)
        {
            recoveryElapsed = recoveryElapsed + Time.deltaTime;

            if (retractedEarly == false && treeVisuals != null && treeVisuals.IsCoreExposed == false)
            {
                retractedEarly = true;
                float remaining = exposeRecovery - recoveryElapsed;
                if (remaining > PostRetractHoldGrace)
                {
                    exposeRecovery = recoveryElapsed + PostRetractHoldGrace;
                }
            }

            if (recoveryElapsed >= (exposeRecovery * 0.50f))
            {
                context.SetInterruptibleRecovery(true);
            }

            float overshootU = Mathf.Clamp01(recoveryElapsed / SpinOvershootDuration);
            float overshootAngle = Mathf.Sin(overshootU * Mathf.PI * 0.5f) * 22f;
            Vector3 settleDir = YawToDirectionXZ(endYaw + overshootAngle);

            finalSettledPos = new Vector3(
                restPos.x + (settleDir.x * SpinPivotOutwardOffset),
                floorY + SpinSweepHeightOffset,
                restPos.z + (settleDir.z * SpinPivotOutwardOffset)
            );
            finalSettledRot = ComputeSidewaysTrunkRotation(settleDir, restRot);

            if (upperPivot != null)
            {
                upperPivot.position = finalSettledPos;
                upperPivot.rotation = finalSettledRot;
            }

            yield return null;
        }

        if (treeVisuals != null)
        {
            treeVisuals.SetCorePunishWindow(false);
        }

        IEnumerator lift = RelevitateUpperTrunk(upperPivot, treeVisuals, finalSettledPos, finalSettledRot, restPos, restRot);
        while (lift.MoveNext() == true)
        {
            yield return lift.Current;
        }
    }

    private static IEnumerator RelevitateUpperTrunk(
        Transform upperPivot,
        BossTreeVisualController treeVisuals,
        Vector3 startPos,
        Quaternion startRot,
        Vector3 restPos,
        Quaternion restRot)
    {
        float liftElapsed = 0f;
        while (liftElapsed < SlamRelevitateDuration)
        {
            liftElapsed = liftElapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(liftElapsed / SlamRelevitateDuration);
            float smooth = progress * progress * (3f - (2f * progress));

            if (upperPivot != null)
            {
                Vector3 liftedPos = Vector3.Lerp(startPos, restPos, smooth);
                liftedPos.y = liftedPos.y + (Mathf.Sin(smooth * Mathf.PI) * 0.60f);
                upperPivot.position = liftedPos;
                upperPivot.rotation = Quaternion.Slerp(startRot, restRot, smooth);
            }

            yield return null;
        }

        if (treeVisuals != null)
        {
            treeVisuals.ResetUpperTrunkToRest();
            treeVisuals.SetCoreExposed(false);
        }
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

    private static void ApplySpinHitCheck(
        BossContext context,
        Vector3 trunkCenterXZ,
        float floorY,
        Vector3 dirXZ,
        float damage,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce)
    {
        float innerEdge = 1.55f;
        float activeLength = SpinSweepOuterReach - innerEdge;
        float midDistance = innerEdge + (activeLength * 0.5f);

        Vector3 boxCenter = new Vector3(
            trunkCenterXZ.x + (dirXZ.x * midDistance),
            floorY + SpinSweepHeightOffset,
            trunkCenterXZ.z + (dirXZ.z * midDistance)
        );
        Vector3 halfExtents = new Vector3(1.15f, 0.95f, activeLength * 0.5f);
        Quaternion orientation = Quaternion.LookRotation(dirXZ, Vector3.up);

        BossCombatHitHelper.ApplyOverlapBoxHit(
            context,
            boxCenter,
            halfExtents,
            orientation,
            trunkCenterXZ,
            damage * 0.95f,
            poiseDamage * 0.90f,
            knockbackForce * 0.95f,
            knockbackUpwardForce * 0.60f,
            true
        );
    }

    private static Quaternion ComputeSidewaysTrunkRotation(Vector3 outwardDirXZ, Quaternion restRot)
    {
        Vector3 tiltAxis = Vector3.Cross(Vector3.up, outwardDirXZ).normalized;
        return Quaternion.AngleAxis(90f, tiltAxis) * restRot;
    }

    private static Vector3 YawToDirectionXZ(float yawDegrees)
    {
        float rad = yawDegrees * Mathf.Deg2Rad;
        return new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad));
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

    private static Vector3 ComputeHorizontalDirectionToPlayer(Vector3 trunkCenterXZ, Transform playerTransform)
    {
        if (playerTransform == null)
        {
            return Vector3.forward;
        }

        Vector3 delta = playerTransform.position - trunkCenterXZ;
        delta.y = 0f;
        if (delta.sqrMagnitude < 0.001f)
        {
            return Vector3.forward;
        }

        return delta.normalized;
    }
}
