using System.Collections;
using UnityEngine;

public class RootSweepCommand : IBossCommand
{
    private const float MinWindupDuration = 0.45f;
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

        float targetArmHeight = RootSweepExecutionHelper.LowArmCenterHeight;
        float hitboxCenterHeight = RootSweepExecutionHelper.LowHitboxCenterHeight;
        float hitboxHalfHeight = RootSweepExecutionHelper.LowHitboxHalfHeight;
        Color warnColorA = RootSweepExecutionHelper.LowWarnColorA;
        Color warnColorB = RootSweepExecutionHelper.LowWarnColorB;
        Color activeColor = RootSweepExecutionHelper.LowActiveColor;
        float activeEmission = 2.0f;

        // High Sweep keeps roots on the ground and channels twin Core beams overhead to catch all jumps
        if (isHighSweep == true)
        {
            hitboxCenterHeight = RootSweepExecutionHelper.HighCombinedHitboxCenterHeight;
            hitboxHalfHeight = RootSweepExecutionHelper.HighCombinedHitboxHalfHeight;
            warnColorA = RootSweepExecutionHelper.HighWarnColorA;
            warnColorB = RootSweepExecutionHelper.HighWarnColorB;
            activeColor = RootSweepExecutionHelper.HighActiveColor;
            activeEmission = 2.2f;
        }

        Vector3 trunkCenterXZ = context.TrunkCenterXZ;
        float floorY = context.ArenaFloorY;
        float armReach = Mathf.Clamp(_radius * ReachScaleFromRadius, MinReach, MaxReach);
        float startYaw = RootSweepExecutionHelper.ComputeInitialSweepYaw(trunkCenterXZ, context.PlayerTransform);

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
            RootSweepExecutionHelper.UpdateWindupVisuals(
                context,
                rigs,
                trunkCenterXZ,
                floorY,
                targetArmHeight,
                startYaw,
                armReach,
                warnColorA,
                warnColorB,
                activeEmission,
                isHighSweep,
                windupElapsed,
                progress
            );

            yield return null;
        }

        // 2. Active 360-degree sweep #1
        IEnumerator sweep1 = RootSweepExecutionHelper.ExecuteSingleSweep(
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
            isHighSweep,
            _damage,
            _poiseDamage,
            _knockbackForce,
            _knockbackUpwardForce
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
                    rigs.UpdateRootSweepVisual(
                        trunkCenterXZ,
                        floorY + targetArmHeight,
                        finalYaw,
                        RootSweepExecutionHelper.InnerDeadzoneRadius,
                        armReach,
                        echoWarnColor,
                        Mathf.Lerp(1.4f, 2.8f, flash),
                        delayElapsed + 2.0f,
                        -0.25f
                    );
                }

                yield return null;
            }

            IEnumerator sweep2 = RootSweepExecutionHelper.ExecuteSingleSweep(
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
                false,
                _damage,
                _poiseDamage,
                _knockbackForce,
                _knockbackUpwardForce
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
            RootSweepExecutionHelper.UpdateRetractVisuals(
                context,
                rigs,
                trunkCenterXZ,
                floorY,
                targetArmHeight,
                finalYaw,
                armReach,
                activeColor,
                activeEmission,
                isHighSweep,
                retractElapsed,
                progress
            );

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

        context.SetInterruptibleRecovery(false);
        context.StopBossAudioLoop();
        if (context.AttackRigs != null)
        {
            context.AttackRigs.SetRootSweepHighBeamsVisible(false);
            context.AttackRigs.SetRootSweepHighAccent(false);
            context.AttackRigs.SetRootSweepVisible(false);
        }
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
