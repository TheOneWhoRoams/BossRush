using System.Collections;
using UnityEngine;

public class VineLashComboCommand : IBossCommand
{
    private const float BaselineWindup = 1.2f;
    private const float Lash1WindupBase = 0.38f;
    private const float Lash2WindupBase = 0.26f;
    private const float LashSwingDuration = 0.20f;
    private const float LashSweepHalfArc = 62f;
    private const float VineRetractDuration = 0.12f;
    private const float SlamHeaveBase = 0.72f;
    private const float SlamDropDurationMin = 0.18f;
    private const float SlamDropDurationMax = 0.28f;
    private const float SlamTrackingLockFraction = 0.65f;
    private const float MinSlamTargetDistance = 3.5f;
    private const float SlamOvershootBeyondVine = 2.2f;
    private const float SlamPivotBackOffset = 2.6f;
    private const float MinSlamPivotOffset = 1.8f;
    private const float SlamCanopySpanLength = 4.6f;
    private const float MinSlamExposeRecovery = 0.85f;
    private const float SlamRelevitateDuration = 0.48f;
    private const float VineInnerOffset = 1.15f;

    private readonly float _windupDuration;
    private readonly float _recoveryDuration;
    private readonly float _damage;
    private readonly float _radius;
    private readonly float _poiseDamage;
    private readonly float _knockbackForce;
    private readonly float _knockbackUpwardForce;

    public VineLashComboCommand(
        float windupDuration,
        float recoveryDuration,
        float damage,
        float radius,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce)
    {
        _windupDuration = ClampNonNegative(windupDuration);
        _recoveryDuration = ClampNonNegative(recoveryDuration);
        _damage = ClampNonNegative(damage);
        _radius = ClampNonNegative(radius);
        _poiseDamage = ClampNonNegative(poiseDamage);
        _knockbackForce = ClampNonNegative(knockbackForce);
        _knockbackUpwardForce = ClampNonNegative(knockbackUpwardForce);
    }

    public IEnumerator Execute(BossContext context)
    {
        if (context == null || context.BossTransform == null)
        {
            yield break;
        }

        BossTreeVisualController treeVisuals = context.TreeVisuals;
        BossCombatAttackRigs rigs = context.AttackRigs;

        if (treeVisuals != null)
        {
            treeVisuals.SetCoreExposed(false);
        }

        float speedScale = Mathf.Clamp((_windupDuration / BaselineWindup) * context.ActiveWindupMultiplier, 0.45f, 1.75f);
        float vineReach = Mathf.Clamp(_radius * 0.85f, 4.5f, 12.5f);
        float maxSlamDistance = VineInnerOffset + vineReach + SlamOvershootBeyondVine;

        Vector3 trunkCenterXZ = context.TrunkCenterXZ;
        float floorY = context.ArenaFloorY;

        // Hit 1: Snappy Lash Left-to-Right (Core shielded)
        float lash1CenterYaw = ComputeYawTowardPlayer(trunkCenterXZ, context.PlayerTransform);
        IEnumerator lash1 = ExecuteSingleLash(
            context,
            rigs,
            trunkCenterXZ,
            floorY,
            lash1CenterYaw - LashSweepHalfArc,
            lash1CenterYaw + LashSweepHalfArc,
            Lash1WindupBase * speedScale,
            vineReach
        );
        while (lash1.MoveNext() == true)
        {
            yield return lash1.Current;
        }

        // Hit 2: Snappy Return Lash Right-to-Left (Core shielded)
        float lash2CenterYaw = ComputeYawTowardPlayer(trunkCenterXZ, context.PlayerTransform);
        IEnumerator lash2 = ExecuteSingleLash(
            context,
            rigs,
            trunkCenterXZ,
            floorY,
            lash2CenterYaw + LashSweepHalfArc,
            lash2CenterYaw - LashSweepHalfArc,
            Lash2WindupBase * speedScale,
            vineReach
        );
        while (lash2.MoveNext() == true)
        {
            yield return lash2.Current;
        }

        // Retract thorn tendril cleanly before Upper Trunk Slam
        IEnumerator retract = RetractVine(rigs, trunkCenterXZ, floorY, lash2CenterYaw - LashSweepHalfArc, vineReach);
        while (retract.MoveNext() == true)
        {
            yield return retract.Current;
        }

        // Hit 3: Delayed Roll-Catch Upper Trunk Slam with dynamic distance tracking + Core Exposure
        IEnumerator slam = ExecuteUpperTrunkSlam(context, treeVisuals, trunkCenterXZ, floorY, maxSlamDistance, speedScale);
        while (slam.MoveNext() == true)
        {
            yield return slam.Current;
        }
    }

    public void Cleanup(BossContext context)
    {
        if (context == null)
        {
            return;
        }

        if (context.AttackRigs != null)
        {
            context.AttackRigs.SetVineLashVisible(false);
        }

        BossTreeVisualController treeVisuals = context.TreeVisuals;
        if (treeVisuals != null)
        {
            bool isPoiseBroken = context.BossResources != null && context.BossResources.IsPoiseBroken() == true;
            if (isPoiseBroken == true)
            {
                // Yield seamlessly to TriggerStagger() from the live mid-slam pose
                treeVisuals.SetUpperTrunkExternallyControlled(false);
            }
            else
            {
                treeVisuals.ResetUpperTrunkToRest();
                treeVisuals.SetCoreExposed(false);
            }
        }
    }

    private IEnumerator ExecuteSingleLash(
        BossContext context,
        BossCombatAttackRigs rigs,
        Vector3 trunkCenterXZ,
        float floorY,
        float startYaw,
        float endYaw,
        float windupDuration,
        float vineReach)
    {
        if (rigs != null)
        {
            rigs.SetVineLashVisible(true);
        }

        float swingDirectionSign = 1f;
        if (endYaw < startYaw)
        {
            swingDirectionSign = -1f;
        }

        float windupElapsed = 0f;
        Color telegraphColor = new Color(0.75f, 0.04f, 0.04f, 1f);
        while (windupElapsed < windupDuration)
        {
            windupElapsed = windupElapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(windupElapsed / Mathf.Max(0.05f, windupDuration));
            float extension = Mathf.Lerp(0.32f, 1.0f, progress);
            float coilBend = -swingDirectionSign * Mathf.Lerp(0.35f, 0.90f, progress);

            if (rigs != null)
            {
                rigs.UpdateVineLashVisual(
                    trunkCenterXZ,
                    floorY,
                    startYaw,
                    vineReach,
                    extension,
                    coilBend,
                    telegraphColor,
                    Mathf.Lerp(0.9f, 1.8f, progress)
                );
            }

            yield return null;
        }

        BossCombatHitHelper.ClearHitTargets(context);
        float swingElapsed = 0f;
        Color activeColor = new Color(0.88f, 0.03f, 0.04f, 1f);
        while (swingElapsed < LashSwingDuration)
        {
            swingElapsed = swingElapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(swingElapsed / LashSwingDuration);
            float currentYaw = Mathf.Lerp(startYaw, endYaw, progress);
            float whipBend = Mathf.Lerp(-swingDirectionSign * 0.95f, swingDirectionSign * 0.55f, progress);

            if (rigs != null)
            {
                rigs.UpdateVineLashVisual(
                    trunkCenterXZ,
                    floorY,
                    currentYaw,
                    vineReach,
                    1.0f,
                    whipBend,
                    activeColor,
                    1.8f
                );
            }

            ApplyVineHitCheck(context, trunkCenterXZ, floorY, currentYaw, vineReach);
            yield return null;
        }
    }

    private IEnumerator RetractVine(
        BossCombatAttackRigs rigs,
        Vector3 trunkCenterXZ,
        float floorY,
        float endYaw,
        float vineReach)
    {
        float elapsed = 0f;
        Color fadeColor = new Color(0.50f, 0.03f, 0.04f, 1f);

        while (elapsed < VineRetractDuration)
        {
            elapsed = elapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / VineRetractDuration);

            if (rigs != null)
            {
                rigs.UpdateVineLashVisual(
                    trunkCenterXZ,
                    floorY,
                    endYaw,
                    vineReach,
                    1.0f - progress,
                    Mathf.Lerp(-0.45f, 0.0f, progress),
                    fadeColor,
                    Mathf.Lerp(1.2f, 0.15f, progress)
                );
            }

            yield return null;
        }

        if (rigs != null)
        {
            rigs.SetVineLashVisible(false);
        }
    }

    private IEnumerator ExecuteUpperTrunkSlam(
        BossContext context,
        BossTreeVisualController treeVisuals,
        Vector3 trunkCenterXZ,
        float floorY,
        float maxSlamDistance,
        float speedScale)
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

        // Deliberate roll-catch heave: lift & tilt back, tracking angle AND distance for the first 65%
        float heaveDuration = SlamHeaveBase * speedScale;
        float heaveElapsed = 0f;
        Vector3 heavePos = restPos + new Vector3(0f, 0.95f, 0f);
        Quaternion heaveRot = restRot;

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

        // Compute dynamic lunge pivot so the heavy trunk & canopy smash directly onto trackedDistance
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
                ApplySlamHitCheck(context, trunkCenterXZ, floorY, slamDirXZ, pivotOutwardOffset);
            }

            yield return null;
        }

        if (upperPivot != null)
        {
            upperPivot.position = slammedPos;
            upperPivot.rotation = slammedRot;
        }

        // Guarantee one final impact check right on landing frame
        ApplySlamHitCheck(context, trunkCenterXZ, floorY, slamDirXZ, pivotOutwardOffset);

        // Expose Core briefly during Hit 3 slam recovery (Overhead Heavy crit window)
        if (treeVisuals != null)
        {
            treeVisuals.SetCoreExposed(true);
        }

        float exposeRecovery = Mathf.Max(MinSlamExposeRecovery, _recoveryDuration);
        float recoveryElapsed = 0f;
        while (recoveryElapsed < exposeRecovery)
        {
            recoveryElapsed = recoveryElapsed + Time.deltaTime;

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

        // Smoothly re-levitate upper trunk back from wherever it lunged and close bark shield
        float liftElapsed = 0f;
        while (liftElapsed < SlamRelevitateDuration)
        {
            liftElapsed = liftElapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(liftElapsed / SlamRelevitateDuration);
            float smooth = progress * progress * (3f - (2f * progress));

            if (upperPivot != null)
            {
                Vector3 liftedPos = Vector3.Lerp(slammedPos, restPos, smooth);
                liftedPos.y = liftedPos.y + (Mathf.Sin(smooth * Mathf.PI) * 0.60f);
                upperPivot.position = liftedPos;
                upperPivot.rotation = Quaternion.Slerp(slammedRot, restRot, smooth);
            }

            yield return null;
        }

        if (treeVisuals != null)
        {
            treeVisuals.ResetUpperTrunkToRest();
            treeVisuals.SetCoreExposed(false);
        }
    }

    private void ApplyVineHitCheck(
        BossContext context,
        Vector3 trunkCenterXZ,
        float floorY,
        float yawDegrees,
        float vineReach)
    {
        Quaternion rot = Quaternion.Euler(0f, yawDegrees, 0f);
        Vector3 forward = rot * Vector3.forward;
        float midZ = VineInnerOffset + (vineReach * 0.5f);

        Vector3 boxCenter = new Vector3(
            trunkCenterXZ.x + (forward.x * midZ),
            floorY + 1.0f,
            trunkCenterXZ.z + (forward.z * midZ)
        );
        Vector3 halfExtents = new Vector3(0.45f, 0.75f, vineReach * 0.5f);

        BossCombatHitHelper.ApplyOverlapBoxHit(
            context,
            boxCenter,
            halfExtents,
            rot,
            trunkCenterXZ,
            _damage * 0.65f,
            _poiseDamage * 0.35f,
            _knockbackForce * 0.35f,
            _knockbackUpwardForce * 0.25f,
            true
        );
    }

    private void ApplySlamHitCheck(
        BossContext context,
        Vector3 trunkCenterXZ,
        float floorY,
        Vector3 slamDirXZ,
        float pivotOutwardOffset)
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
            _damage,
            _poiseDamage,
            _knockbackForce * 0.85f,
            _knockbackUpwardForce * 0.65f,
            true
        );
    }

    private float ComputeClampedPlayerDistance(Vector3 trunkCenterXZ, Transform playerTransform, float maxDistance)
    {
        if (playerTransform == null)
        {
            return MinSlamTargetDistance;
        }

        Vector3 delta = playerTransform.position - trunkCenterXZ;
        delta.y = 0f;
        float horizDistance = delta.magnitude;
        return Mathf.Clamp(horizDistance, MinSlamTargetDistance, maxDistance);
    }

    private float ComputeYawTowardPlayer(Vector3 trunkCenterXZ, Transform playerTransform)
    {
        Vector3 dir = ComputeHorizontalDirectionToPlayer(trunkCenterXZ, playerTransform);
        return Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
    }

    private Vector3 ComputeHorizontalDirectionToPlayer(Vector3 trunkCenterXZ, Transform playerTransform)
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

    private float ClampNonNegative(float value)
    {
        if (value < 0f)
        {
            return 0f;
        }

        return value;
    }
}
