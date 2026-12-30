using System.Collections;
using UnityEngine;

public static class RootSweepExecutionHelper
{
    public const float InnerDeadzoneRadius = 1.8f;
    public const float LowArmCenterHeight = 0.24f;
    public const float LowHitboxCenterHeight = 0.28f;
    public const float LowHitboxHalfHeight = 0.26f;

    // High Sweep keeps roots grounded while twin Core anti-air beams sweep at jump height (catches up to 3.60m apex)
    private const float HighBeamCenterHeight = 1.95f;
    public const float HighCombinedHitboxCenterHeight = 1.81f;
    public const float HighCombinedHitboxHalfHeight = 1.79f;
    private const float HighBeamActiveWidth = 0.95f;

    private const float StowedArmDepth = -0.48f;
    private const float HitboxHalfWidth = 0.34f;
    private const float SweepDuration = 1.35f;

    public static readonly Color LowWarnColorA = new Color(0.76f, 0.04f, 0.04f, 1f);
    public static readonly Color LowWarnColorB = new Color(0.95f, 0.14f, 0.05f, 1f);
    public static readonly Color LowActiveColor = new Color(0.88f, 0.04f, 0.05f, 1f);

    public static readonly Color HighWarnColorA = new Color(0.58f, 0.10f, 0.65f, 1f);
    public static readonly Color HighWarnColorB = new Color(0.22f, 0.78f, 1.0f, 1f);
    public static readonly Color HighActiveColor = new Color(0.32f, 0.72f, 1.0f, 1f);

    private static readonly Color WindupBeamOuterA = new Color(0.14f, 0.80f, 1.0f, 1f);
    private static readonly Color WindupBeamOuterB = new Color(0.68f, 0.24f, 1.0f, 1f);
    private static readonly Color WindupBeamCore = new Color(0.86f, 0.97f, 1.0f, 1f);

    private static readonly Color ActiveBeamOuterA = new Color(0.18f, 0.78f, 1.0f, 1f);
    private static readonly Color ActiveBeamOuterB = new Color(0.60f, 0.24f, 1.0f, 1f);
    private static readonly Color ActiveBeamCore = new Color(0.90f, 0.98f, 1.0f, 1f);

    private static readonly Color RetractBeamOuterA = new Color(0.24f, 0.78f, 1.0f, 1f);
    private static readonly Color RetractBeamOuterB = new Color(0.22f, 0.14f, 0.45f, 1f);
    private static readonly Color RetractBeamCore = new Color(0.85f, 0.97f, 1.0f, 1f);

    public static void UpdateWindupVisuals(
        BossContext context,
        BossCombatAttackRigs rigs,
        Vector3 trunkCenterXZ,
        float floorY,
        float targetArmHeight,
        float startYaw,
        float armReach,
        Color warnColorA,
        Color warnColorB,
        float activeEmission,
        bool isHighSweep,
        float windupElapsed,
        float progress)
    {
        if (rigs == null)
        {
            return;
        }

        float smooth = progress * progress * (3f - (2f * progress));
        float currentY = Mathf.Lerp(floorY + StowedArmDepth, floorY + targetArmHeight, smooth);
        float flash = 0.5f + (0.5f * Mathf.Sin(windupElapsed * 18f));
        Color warnColor = Color.Lerp(warnColorA, warnColorB, flash);
        float emission = Mathf.Lerp(1.1f, activeEmission + 0.3f, progress);

        rigs.UpdateRootSweepVisual(
            trunkCenterXZ,
            currentY,
            startYaw,
            InnerDeadzoneRadius,
            armReach,
            warnColor,
            emission,
            windupElapsed,
            -0.35f * smooth
        );

        if (isHighSweep == true)
        {
            float telegraphWidth = Mathf.Lerp(0.05f, 0.14f, progress);
            Color beamOuter = Color.Lerp(WindupBeamOuterA, WindupBeamOuterB, flash);
            rigs.UpdateRootSweepHighBeams(
                context.CoreWorldPosition,
                trunkCenterXZ,
                floorY + HighBeamCenterHeight,
                startYaw,
                InnerDeadzoneRadius,
                armReach,
                telegraphWidth,
                Mathf.Lerp(0.22f, 0.95f, smooth),
                beamOuter,
                WindupBeamCore
            );
        }
    }

    public static void UpdateRetractVisuals(
        BossContext context,
        BossCombatAttackRigs rigs,
        Vector3 trunkCenterXZ,
        float floorY,
        float targetArmHeight,
        float finalYaw,
        float armReach,
        Color activeColor,
        float activeEmission,
        bool isHighSweep,
        float retractElapsed,
        float progress)
    {
        if (rigs == null)
        {
            return;
        }

        float currentY = Mathf.Lerp(floorY + targetArmHeight, floorY + StowedArmDepth, progress);
        rigs.UpdateRootSweepVisual(
            trunkCenterXZ,
            currentY,
            finalYaw,
            InnerDeadzoneRadius,
            armReach,
            activeColor,
            Mathf.Lerp(activeEmission, 0.35f, progress),
            retractElapsed + 4.0f,
            Mathf.Lerp(0.65f, 0f, progress)
        );

        if (isHighSweep == true)
        {
            float fadeScale = 1.0f - progress;
            rigs.UpdateRootSweepHighBeams(
                context.CoreWorldPosition,
                trunkCenterXZ,
                floorY + HighBeamCenterHeight,
                finalYaw,
                InnerDeadzoneRadius,
                armReach,
                Mathf.Lerp(HighBeamActiveWidth, 0.02f, progress),
                Mathf.Max(0.10f, fadeScale),
                Color.Lerp(RetractBeamOuterA, RetractBeamOuterB, progress),
                RetractBeamCore
            );
        }
    }

    public static IEnumerator ExecuteSingleSweep(
        BossContext context,
        BossCombatAttackRigs rigs,
        Vector3 trunkCenterXZ,
        float floorY,
        float armCenterHeight,
        float hitboxCenterHeight,
        float hitboxHalfHeight,
        float startYaw,
        float armReach,
        Color activeColor,
        float activeEmission,
        bool emitHighBeams,
        float damage,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce)
    {
        bool armPositiveHit = false;
        bool armNegativeHit = false;
        float sweepElapsed = 0f;

        context.PlayAudioAt(CombatAudioCueId.BossRootSweepWhoosh, context.CoreWorldPosition);
        if (emitHighBeams == true)
        {
            context.StopBossAudioLoop();
            context.PlayAudioAt(CombatAudioCueId.BossFocusBeamFire, context.CoreWorldPosition);
            context.StartBossAudioLoop(CombatAudioCueId.BossFocusChasingLoop, context.CoreWorldPosition);
        }

        while (sweepElapsed < SweepDuration)
        {
            sweepElapsed = sweepElapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(sweepElapsed / SweepDuration);
            float currentYaw = startYaw + (360f * progress);

            if (rigs != null)
            {
                float dynamicBend = Mathf.Sin(progress * Mathf.PI) * 0.95f;
                rigs.UpdateRootSweepVisual(
                    trunkCenterXZ,
                    floorY + armCenterHeight,
                    currentYaw,
                    InnerDeadzoneRadius,
                    armReach,
                    activeColor,
                    activeEmission,
                    sweepElapsed + 1.0f,
                    dynamicBend
                );

                if (emitHighBeams == true)
                {
                    float pulse = 0.5f + (0.5f * Mathf.Sin(sweepElapsed * 32f));
                    float beamWidth = HighBeamActiveWidth + (pulse * 0.08f);
                    Color outerBeamCol = Color.Lerp(ActiveBeamOuterA, ActiveBeamOuterB, pulse * 0.55f);
                    rigs.UpdateRootSweepHighBeams(
                        context.CoreWorldPosition,
                        trunkCenterXZ,
                        floorY + HighBeamCenterHeight,
                        currentYaw,
                        InnerDeadzoneRadius,
                        armReach,
                        beamWidth,
                        1.15f,
                        outerBeamCol,
                        ActiveBeamCore
                    );
                }
            }

            if (armPositiveHit == false)
            {
                bool hitPos = CheckArmHitbox(
                    context,
                    trunkCenterXZ,
                    floorY,
                    hitboxCenterHeight,
                    hitboxHalfHeight,
                    currentYaw,
                    1f,
                    armReach,
                    damage,
                    poiseDamage,
                    knockbackForce,
                    knockbackUpwardForce
                );
                if (hitPos == true)
                {
                    armPositiveHit = true;
                }
            }

            if (armNegativeHit == false)
            {
                bool hitNeg = CheckArmHitbox(
                    context,
                    trunkCenterXZ,
                    floorY,
                    hitboxCenterHeight,
                    hitboxHalfHeight,
                    currentYaw,
                    -1f,
                    armReach,
                    damage,
                    poiseDamage,
                    knockbackForce,
                    knockbackUpwardForce
                );
                if (hitNeg == true)
                {
                    armNegativeHit = true;
                }
            }

            yield return null;
        }
    }

    public static float ComputeInitialSweepYaw(Vector3 trunkCenterXZ, Transform playerTransform)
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
        return playerYaw - 90f;
    }

    private static bool CheckArmHitbox(
        BossContext context,
        Vector3 trunkCenterXZ,
        float floorY,
        float hitboxCenterHeight,
        float hitboxHalfHeight,
        float yawDegrees,
        float directionSign,
        float armReach,
        float damage,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce)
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
            floorY + hitboxCenterHeight,
            trunkCenterXZ.z + (armForward.z * midDistance)
        );
        Vector3 halfExtents = new Vector3(HitboxHalfWidth, hitboxHalfHeight, activeLength * 0.5f);

        return BossCombatHitHelper.ApplyOverlapBoxHit(
            context,
            boxCenter,
            halfExtents,
            rot,
            trunkCenterXZ,
            damage,
            poiseDamage * 0.65f,
            knockbackForce * 0.55f,
            knockbackUpwardForce * 0.45f,
            false
        );
    }
}
