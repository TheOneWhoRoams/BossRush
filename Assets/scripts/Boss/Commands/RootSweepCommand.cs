using System.Collections;
using UnityEngine;

public class RootSweepCommand : IBossCommand
{
    private const float InnerDeadzoneRadius = 1.8f;
    private const float LowArmCenterHeight = 0.24f;
    private const float LowHitboxCenterHeight = 0.28f;
    private const float LowHitboxHalfHeight = 0.26f;

    // High Sweep keeps roots grounded while twin Core anti-air beams sweep at jump height (catches up to 3.60m apex)
    private const float HighBeamCenterHeight = 1.95f;
    private const float HighCombinedHitboxCenterHeight = 1.81f;
    private const float HighCombinedHitboxHalfHeight = 1.79f;
    private const float HighBeamActiveWidth = 0.54f;

    private const float StowedArmDepth = -0.48f;
    private const float HitboxHalfWidth = 0.34f;
    private const float MinWindupDuration = 0.45f;
    private const float SweepDuration = 1.35f;
    private const float EchoDelayDuration = 0.52f;
    private const float MinEchoDelayDuration = 0.40f;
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
    private readonly BossAttackModifier _modifier;

    public RootSweepCommand(
        float windupDuration,
        float recoveryDuration,
        float damage,
        float radius,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce,
        BossAttackModifier modifier = BossAttackModifier.None)
    {
        _windupDuration = ClampNonNegative(windupDuration);
        _recoveryDuration = ClampNonNegative(recoveryDuration);
        _damage = ClampNonNegative(damage);
        _radius = ClampNonNegative(radius);
        _poiseDamage = ClampNonNegative(poiseDamage);
        _knockbackForce = ClampNonNegative(knockbackForce);
        _knockbackUpwardForce = ClampNonNegative(knockbackUpwardForce);
        _modifier = modifier;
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

        bool isHighSweep = _modifier == BossAttackModifier.RootSweep_HighSweep;
        bool isEchoingStrike = _modifier == BossAttackModifier.RootSweep_EchoingStrike;

        float targetArmHeight = LowArmCenterHeight;
        float hitboxCenterHeight = LowHitboxCenterHeight;
        float hitboxHalfHeight = LowHitboxHalfHeight;
        Color warnColorA = new Color(0.76f, 0.04f, 0.04f, 1f);
        Color warnColorB = new Color(0.95f, 0.14f, 0.05f, 1f);
        Color activeColor = new Color(0.88f, 0.04f, 0.05f, 1f);
        float activeEmission = 2.0f;

        // High Sweep keeps roots on the ground and channels twin Core beams overhead to catch all jumps
        if (isHighSweep == true)
        {
            hitboxCenterHeight = HighCombinedHitboxCenterHeight;
            hitboxHalfHeight = HighCombinedHitboxHalfHeight;
            warnColorA = new Color(0.58f, 0.10f, 0.65f, 1f);
            warnColorB = new Color(0.22f, 0.78f, 1.0f, 1f);
            activeColor = new Color(0.32f, 0.72f, 1.0f, 1f);
            activeEmission = 2.2f;
        }

        Vector3 trunkCenterXZ = context.TrunkCenterXZ;
        float floorY = context.ArenaFloorY;
        float armReach = Mathf.Clamp(_radius * ReachScaleFromRadius, MinReach, MaxReach);
        float startYaw = ComputeInitialSweepYaw(trunkCenterXZ, context.PlayerTransform);

        BossCombatAttackRigs rigs = context.AttackRigs;
        if (rigs != null)
        {
            rigs.SetRootSweepHighAccent(false);
            rigs.SetRootSweepVisible(true);
            rigs.SetRootSweepHighBeamsVisible(isHighSweep);
        }

        // 1. Windup: roots rise to floor level; High Sweep also charges twin Core anti-air telegraph beams
        context.PlayAudioAt(CombatAudioCueId.BossRootSweepWindup, context.CoreWorldPosition);
        if (isHighSweep == true)
        {
            context.StartBossAudioLoop(CombatAudioCueId.BossFocusChargeLoop, context.CoreWorldPosition);
        }

        float effectiveWindup = Mathf.Max(MinWindupDuration, _windupDuration * context.ActiveWindupMultiplier);
        float windupElapsed = 0f;
        while (windupElapsed < effectiveWindup)
        {
            windupElapsed = windupElapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(windupElapsed / effectiveWindup);
            float smooth = progress * progress * (3f - (2f * progress));
            float currentY = Mathf.Lerp(floorY + StowedArmDepth, floorY + targetArmHeight, smooth);

            float flash = 0.5f + (0.5f * Mathf.Sin(windupElapsed * 18f));
            Color warnColor = Color.Lerp(warnColorA, warnColorB, flash);
            float emission = Mathf.Lerp(1.1f, activeEmission + 0.3f, progress);

            if (rigs != null)
            {
                rigs.UpdateRootSweepVisual(trunkCenterXZ, currentY, startYaw, InnerDeadzoneRadius, armReach, warnColor, emission, windupElapsed, -0.35f * smooth);
                if (isHighSweep == true)
                {
                    float telegraphWidth = Mathf.Lerp(0.05f, 0.14f, progress);
                    Color beamOuter = Color.Lerp(new Color(0.14f, 0.80f, 1.0f, 1f), new Color(0.68f, 0.24f, 1.0f, 1f), flash);
                    Color beamCore = new Color(0.86f, 0.97f, 1.0f, 1f);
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
                        beamCore
                    );
                }
            }

            yield return null;
        }

        // 2. Active 360-degree sweep #1
        IEnumerator sweep1 = ExecuteSingleSweep(
            context,
            rigs,
            trunkCenterXZ,
            floorY,
            targetArmHeight,
            hitboxCenterHeight,
            hitboxHalfHeight,
            startYaw,
            armReach,
            activeColor,
            activeEmission,
            isHighSweep
        );
        while (sweep1.MoveNext() == true)
        {
            yield return sweep1.Current;
        }

        float finalYaw = startYaw + 360f;

        // Modifier: Echoing Strike pauses briefly with a warning pulse, then sweeps 360 degrees again
        if (isEchoingStrike == true)
        {
            context.PlayAudioAt(CombatAudioCueId.BossRootSweepWindup, context.CoreWorldPosition);
            float echoDelay = EchoDelayDuration * context.ActiveWindupMultiplier;
            if (echoDelay < MinEchoDelayDuration)
            {
                echoDelay = MinEchoDelayDuration;
            }

            float delayElapsed = 0f;
            while (delayElapsed < echoDelay)
            {
                delayElapsed = delayElapsed + Time.deltaTime;
                float flash = 0.5f + (0.5f * Mathf.Sin(delayElapsed * 26f));
                Color echoWarnColor = Color.Lerp(warnColorA, warnColorB, flash);

                if (rigs != null)
                {
                    rigs.UpdateRootSweepVisual(trunkCenterXZ, floorY + targetArmHeight, finalYaw, InnerDeadzoneRadius, armReach, echoWarnColor, Mathf.Lerp(1.4f, 2.8f, flash), delayElapsed + 2.0f, -0.25f);
                }

                yield return null;
            }

            IEnumerator sweep2 = ExecuteSingleSweep(
                context,
                rigs,
                trunkCenterXZ,
                floorY,
                targetArmHeight,
                hitboxCenterHeight,
                hitboxHalfHeight,
                finalYaw,
                armReach,
                activeColor,
                activeEmission + 0.35f,
                false
            );
            while (sweep2.MoveNext() == true)
            {
                yield return sweep2.Current;
            }

            finalYaw = finalYaw + 360f;
        }

        // 3. Recovery: stop beam hum and retract roots + fade beams out
        if (isHighSweep == true)
        {
            context.StopBossAudioLoop();
        }

        float retractElapsed = 0f;
        while (retractElapsed < RetractDuration)
        {
            retractElapsed = retractElapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(retractElapsed / RetractDuration);
            float currentY = Mathf.Lerp(floorY + targetArmHeight, floorY + StowedArmDepth, progress);

            if (rigs != null)
            {
                rigs.UpdateRootSweepVisual(trunkCenterXZ, currentY, finalYaw, InnerDeadzoneRadius, armReach, activeColor, Mathf.Lerp(activeEmission, 0.35f, progress), retractElapsed + 4.0f, Mathf.Lerp(0.65f, 0f, progress));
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
                        Color.Lerp(new Color(0.24f, 0.78f, 1.0f, 1f), new Color(0.22f, 0.14f, 0.45f, 1f), progress),
                        new Color(0.85f, 0.97f, 1.0f, 1f)
                    );
                }
            }

            yield return null;
        }

        if (rigs != null)
        {
            rigs.SetRootSweepHighBeamsVisible(false);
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
        if (context == null)
        {
            return;
        }

        context.StopBossAudioLoop();
        if (context.AttackRigs != null)
        {
            context.AttackRigs.SetRootSweepHighBeamsVisible(false);
            context.AttackRigs.SetRootSweepHighAccent(false);
            context.AttackRigs.SetRootSweepVisible(false);
        }
    }

    private IEnumerator ExecuteSingleSweep(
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
        bool emitHighBeams)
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
                rigs.UpdateRootSweepVisual(trunkCenterXZ, floorY + armCenterHeight, currentYaw, InnerDeadzoneRadius, armReach, activeColor, activeEmission, sweepElapsed + 1.0f, dynamicBend);
                if (emitHighBeams == true)
                {
                    float pulse = 0.5f + (0.5f * Mathf.Sin(sweepElapsed * 32f));
                    float beamWidth = HighBeamActiveWidth + (pulse * 0.08f);
                    Color outerBeamCol = Color.Lerp(new Color(0.18f, 0.78f, 1.0f, 1f), new Color(0.60f, 0.24f, 1.0f, 1f), pulse * 0.55f);
                    Color coreBeamCol = new Color(0.90f, 0.98f, 1.0f, 1f);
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
                        coreBeamCol
                    );
                }
            }

            if (armPositiveHit == false)
            {
                bool hitPos = CheckArmHitbox(context, trunkCenterXZ, floorY, hitboxCenterHeight, hitboxHalfHeight, currentYaw, 1f, armReach);
                if (hitPos == true)
                {
                    armPositiveHit = true;
                }
            }

            if (armNegativeHit == false)
            {
                bool hitNeg = CheckArmHitbox(context, trunkCenterXZ, floorY, hitboxCenterHeight, hitboxHalfHeight, currentYaw, -1f, armReach);
                if (hitNeg == true)
                {
                    armNegativeHit = true;
                }
            }

            yield return null;
        }
    }

    private bool CheckArmHitbox(
        BossContext context,
        Vector3 trunkCenterXZ,
        float floorY,
        float hitboxCenterHeight,
        float hitboxHalfHeight,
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
