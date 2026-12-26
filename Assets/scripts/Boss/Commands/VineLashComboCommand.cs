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
    private const float SlamDropDuration = 0.18f;
    private const float MinSlamExposeRecovery = 0.85f;
    private const float SlamRelevitateDuration = 0.42f;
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
        float slamReach = Mathf.Clamp(_radius * 0.78f, 4.5f, 11.0f);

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

        // Hit 3: Delayed Roll-Catch Upper Trunk Slam + brief Core Exposure punish window
        IEnumerator slam = ExecuteUpperTrunkSlam(context, treeVisuals, trunkCenterXZ, floorY, slamReach, speedScale);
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

        float windupElapsed = 0f;
        Color telegraphColor = new Color(1.0f, 0.42f, 0.18f, 1f);
        while (windupElapsed < windupDuration)
        {
            windupElapsed = windupElapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(windupElapsed / Mathf.Max(0.05f, windupDuration));
            float extension = Mathf.Lerp(0.30f, 1.0f, progress);

            if (rigs != null)
            {
                rigs.UpdateVineLashVisual(
                    trunkCenterXZ,
                    floorY,
                    startYaw,
                    vineReach,
                    extension,
                    telegraphColor,
                    Mathf.Lerp(1.5f, 3.6f, progress)
                );
            }

            yield return null;
        }

        BossCombatHitHelper.ClearHitTargets(context);
        float swingElapsed = 0f;
        Color activeColor = new Color(1.0f, 0.16f, 0.34f, 1f);
        while (swingElapsed < LashSwingDuration)
        {
            swingElapsed = swingElapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(swingElapsed / LashSwingDuration);
            float currentYaw = Mathf.Lerp(startYaw, endYaw, progress);

            if (rigs != null)
            {
                rigs.UpdateVineLashVisual(
                    trunkCenterXZ,
                    floorY,
                    currentYaw,
                    vineReach,
                    1.0f,
                    activeColor,
                    3.8f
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
        Color fadeColor = new Color(0.75f, 0.18f, 0.28f, 1f);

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
                    fadeColor,
                    Mathf.Lerp(2.0f, 0.2f, progress)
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
        float slamReach,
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

        // Deliberate roll-catch heave: lift & tilt back, tracking player for the first 65%
        float heaveDuration = SlamHeaveBase * speedScale;
        float heaveElapsed = 0f;
        Vector3 heavePos = restPos + new Vector3(0f, 0.95f, 0f);
        Quaternion heaveRot = restRot;

        while (heaveElapsed < heaveDuration)
        {
            heaveElapsed = heaveElapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(heaveElapsed / Mathf.Max(0.1f, heaveDuration));
            float smooth = progress * progress * (3f - (2f * progress));

            if (progress <= 0.65f)
            {
                Vector3 desiredDir = ComputeHorizontalDirectionToPlayer(trunkCenterXZ, context.PlayerTransform);
                slamDirXZ = Vector3.Slerp(slamDirXZ, desiredDir, Mathf.Clamp01(Time.deltaTime * 8f)).normalized;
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

        // Fast downward slam into locked direction
        Vector3 slamTiltAxis = Vector3.Cross(Vector3.up, slamDirXZ).normalized;
        Vector3 slammedPos = new Vector3(
            restPos.x + (slamDirXZ.x * 2.35f),
            floorY + 1.45f,
            restPos.z + (slamDirXZ.z * 2.35f)
        );
        Quaternion slammedRot = Quaternion.AngleAxis(82f, slamTiltAxis) * restRot;

        BossCombatHitHelper.ClearHitTargets(context);
        float dropElapsed = 0f;
        while (dropElapsed < SlamDropDuration)
        {
            dropElapsed = dropElapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(dropElapsed / SlamDropDuration);
            float accel = progress * progress;

            if (upperPivot != null)
            {
                upperPivot.position = Vector3.Lerp(heavePos, slammedPos, accel);
                upperPivot.rotation = Quaternion.Slerp(heaveRot, slammedRot, accel);
            }

            if (progress >= 0.45f)
            {
                ApplySlamHitCheck(context, trunkCenterXZ, floorY, slamDirXZ, slamReach);
            }

            yield return null;
        }

        if (upperPivot != null)
        {
            upperPivot.position = slammedPos;
            upperPivot.rotation = slammedRot;
        }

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

        // Smoothly re-levitate upper trunk and close bark shield
        float liftElapsed = 0f;
        while (liftElapsed < SlamRelevitateDuration)
        {
            liftElapsed = liftElapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(liftElapsed / SlamRelevitateDuration);
            float smooth = progress * progress * (3f - (2f * progress));

            if (upperPivot != null)
            {
                upperPivot.position = Vector3.Lerp(slammedPos, restPos, smooth);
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
        float slamReach)
    {
        float innerStart = 1.2f;
        float activeLength = Mathf.Max(2.0f, slamReach - innerStart);
        float midDistance = innerStart + (activeLength * 0.5f);

        Vector3 boxCenter = new Vector3(
            trunkCenterXZ.x + (slamDirXZ.x * midDistance),
            floorY + 1.25f,
            trunkCenterXZ.z + (slamDirXZ.z * midDistance)
        );
        Vector3 halfExtents = new Vector3(1.45f, 1.35f, activeLength * 0.5f);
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
