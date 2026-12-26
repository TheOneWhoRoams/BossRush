using System.Collections;
using UnityEngine;

public class RootSweepCommand : IBossCommand
{
    private const float InnerDeadzoneRadius = 1.8f;
    private const float ActiveArmCenterHeight = 0.24f;
    private const float StowedArmDepth = -0.48f;
    private const float HitboxCenterHeight = 0.28f;
    private const float HitboxHalfWidth = 0.34f;
    private const float HitboxHalfHeight = 0.26f;
    private const float MinWindupDuration = 0.45f;
    private const float SweepDuration = 1.35f;
    private const float RetractDuration = 0.35f;
    private const float ReachScaleFromRadius = 2.8f;
    private const float MinReach = 12f;
    private const float MaxReach = 40f;

    private readonly float _windupDuration;
    private readonly float _recoveryDuration;
    private readonly float _damage;
    private readonly float _radius;
    private readonly float _poiseDamage;
    private readonly float _knockbackForce;
    private readonly float _knockbackUpwardForce;

    public RootSweepCommand(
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

        if (context.TreeVisuals != null)
        {
            context.TreeVisuals.SetCoreExposed(false);
        }

        Vector3 trunkCenterXZ = context.TrunkCenterXZ;
        float floorY = context.ArenaFloorY;
        float armReach = Mathf.Clamp(_radius * ReachScaleFromRadius, MinReach, MaxReach);
        float startYaw = ComputeInitialSweepYaw(trunkCenterXZ, context.PlayerTransform);

        BossCombatAttackRigs rigs = context.AttackRigs;
        if (rigs != null)
        {
            rigs.SetRootSweepVisible(true);
        }

        // 1. Windup: two opposing low roots rise from the arena floor with warning glow
        float effectiveWindup = Mathf.Max(MinWindupDuration, _windupDuration * context.ActiveWindupMultiplier);
        float windupElapsed = 0f;
        while (windupElapsed < effectiveWindup)
        {
            windupElapsed = windupElapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(windupElapsed / effectiveWindup);
            float smooth = progress * progress * (3f - (2f * progress));
            float currentY = Mathf.Lerp(floorY + StowedArmDepth, floorY + ActiveArmCenterHeight, smooth);

            float flash = 0.5f + (0.5f * Mathf.Sin(windupElapsed * 18f));
            Color warnColor = Color.Lerp(new Color(0.76f, 0.04f, 0.04f, 1f), new Color(0.95f, 0.14f, 0.05f, 1f), flash);
            float emission = Mathf.Lerp(1.1f, 2.2f, progress);

            if (rigs != null)
            {
                rigs.UpdateRootSweepVisual(
                    trunkCenterXZ,
                    currentY,
                    startYaw,
                    InnerDeadzoneRadius,
                    armReach,
                    warnColor,
                    emission
                );
            }

            yield return null;
        }

        // 2. Active 360-degree sweep with per-arm hit tracking past the inner deadzone
        bool armPositiveHit = false;
        bool armNegativeHit = false;
        float sweepElapsed = 0f;
        Color activeColor = new Color(0.88f, 0.04f, 0.05f, 1f);

        while (sweepElapsed < SweepDuration)
        {
            sweepElapsed = sweepElapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(sweepElapsed / SweepDuration);
            float currentYaw = startYaw + (360f * progress);

            if (rigs != null)
            {
                rigs.UpdateRootSweepVisual(
                    trunkCenterXZ,
                    floorY + ActiveArmCenterHeight,
                    currentYaw,
                    InnerDeadzoneRadius,
                    armReach,
                    activeColor,
                    2.0f
                );
            }

            if (armPositiveHit == false)
            {
                bool hitPos = CheckArmHitbox(context, trunkCenterXZ, floorY, currentYaw, 1f, armReach);
                if (hitPos == true)
                {
                    armPositiveHit = true;
                }
            }

            if (armNegativeHit == false)
            {
                bool hitNeg = CheckArmHitbox(context, trunkCenterXZ, floorY, currentYaw, -1f, armReach);
                if (hitNeg == true)
                {
                    armNegativeHit = true;
                }
            }

            yield return null;
        }

        // 3. Recovery: roots sink back underground
        float retractElapsed = 0f;
        float endYaw = startYaw + 360f;
        while (retractElapsed < RetractDuration)
        {
            retractElapsed = retractElapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(retractElapsed / RetractDuration);
            float currentY = Mathf.Lerp(floorY + ActiveArmCenterHeight, floorY + StowedArmDepth, progress);

            if (rigs != null)
            {
                rigs.UpdateRootSweepVisual(
                    trunkCenterXZ,
                    currentY,
                    endYaw,
                    InnerDeadzoneRadius,
                    armReach,
                    activeColor,
                    Mathf.Lerp(2.4f, 0.4f, progress)
                );
            }

            yield return null;
        }

        if (rigs != null)
        {
            rigs.SetRootSweepVisible(false);
        }

        float remainingRecovery = _recoveryDuration - RetractDuration;
        if (remainingRecovery > 0f)
        {
            context.SetInterruptibleRecovery(true);
            float recoveryElapsed = 0f;
            while (recoveryElapsed < remainingRecovery)
            {
                recoveryElapsed = recoveryElapsed + Time.deltaTime;
                yield return null;
            }
            context.SetInterruptibleRecovery(false);
        }
    }

    public void Cleanup(BossContext context)
    {
        if (context != null && context.AttackRigs != null)
        {
            context.AttackRigs.SetRootSweepVisible(false);
        }
    }

    private bool CheckArmHitbox(
        BossContext context,
        Vector3 trunkCenterXZ,
        float floorY,
        float yawDegrees,
        float directionSign,
        float armReach)
    {
        float activeLength = armReach - InnerDeadzoneRadius;
        if (activeLength <= 0.2f)
        {
            return false;
        }

        Quaternion rot = Quaternion.Euler(0f, yawDegrees, 0f);
        Vector3 armForward = (rot * Vector3.forward) * directionSign;
        float midDistance = InnerDeadzoneRadius + (activeLength * 0.5f);

        Vector3 boxCenter = new Vector3(
            trunkCenterXZ.x + (armForward.x * midDistance),
            floorY + HitboxCenterHeight,
            trunkCenterXZ.z + (armForward.z * midDistance)
        );
        Vector3 halfExtents = new Vector3(HitboxHalfWidth, HitboxHalfHeight, activeLength * 0.5f);

        return BossCombatHitHelper.ApplyOverlapBoxHit(
            context,
            boxCenter,
            halfExtents,
            rot,
            trunkCenterXZ,
            _damage,
            _poiseDamage * 0.65f,
            _knockbackForce * 0.55f,
            _knockbackUpwardForce * 0.45f,
            false
        );
    }

    private float ComputeInitialSweepYaw(Vector3 trunkCenterXZ, Transform playerTransform)
    {
        if (playerTransform == null)
        {
            return 0f;
        }

        Vector3 toPlayer = playerTransform.position - trunkCenterXZ;
        toPlayer.y = 0f;
        if (toPlayer.sqrMagnitude < 0.001f)
        {
            return 0f;
        }

        float playerYaw = Mathf.Atan2(toPlayer.x, toPlayer.z) * Mathf.Rad2Deg;
        // Start 90 degrees offset from player so player clearly sees the approaching sweep
        return playerYaw - 90f;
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
