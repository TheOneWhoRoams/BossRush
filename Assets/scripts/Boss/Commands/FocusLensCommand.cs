using System.Collections;
using UnityEngine;

public class FocusLensCommand : IBossCommand
{
    private const float MinTrackingDuration = 0.55f;
    private const float MinPostShotRecovery = 2.15f;
    private const float PostRetractGraceDuration = 0.35f;
    private const float RangeScaleFromRadius = 3.5f;
    private const float MinBeamRange = 18f;
    private const float MaxBeamRange = 48f;

    // Burst Fire & Mix-Up tuning
    private const float ChargeMixUpMultiplier = 1.55f;
    private const float BurstShotDamageScale = 0.55f;
    private const float BurstShotPoiseScale = 0.35f;
    private const float MinSafeBurstDelay = 0.50f;
    private const float DelayedFakeoutThreshold = 0.98f;
    private static readonly float[] DefaultBurstDelays = new float[] { 0.58f, 1.18f };

    private readonly float _windupDuration;
    private readonly float _recoveryDuration;
    private readonly float _damage;
    private readonly float _radius;
    private readonly float _poiseDamage;
    private readonly float _knockbackForce;
    private readonly float _knockbackUpwardForce;
    private readonly BossAttackModifier _modifier;
    private readonly float[] _burstDelays;

    public FocusLensCommand(
        float windupDuration,
        float recoveryDuration,
        float damage,
        float radius,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce,
        BossAttackModifier modifier = BossAttackModifier.None,
        float[] customBurstDelays = null)
    {
        _windupDuration = ClampNonNegative(windupDuration);
        _recoveryDuration = ClampNonNegative(recoveryDuration);
        _damage = ClampNonNegative(damage);
        _radius = ClampNonNegative(radius);
        _poiseDamage = ClampNonNegative(poiseDamage);
        _knockbackForce = ClampNonNegative(knockbackForce);
        _knockbackUpwardForce = ClampNonNegative(knockbackUpwardForce);
        _modifier = modifier;
        _burstDelays = SanitizeBurstDelays(customBurstDelays);
    }

    public IEnumerator Execute(BossContext context)
    {
        if (context == null || context.BossTransform == null)
        {
            yield break;
        }

        BossTreeVisualController treeVisuals = context.TreeVisuals;
        BossCombatAttackRigs rigs = context.AttackRigs;

        // Core exposed throughout windup, beam fire, and post-shot punish window
        if (treeVisuals != null)
        {
            treeVisuals.SetCoreExposed(true);
        }

        float beamRange = Mathf.Clamp(_radius * RangeScaleFromRadius, MinBeamRange, MaxBeamRange);
        float floorY = context.ArenaFloorY;
        float effectiveWindup = _windupDuration * context.ActiveWindupMultiplier;
        float baseTracking = Mathf.Max(MinTrackingDuration, effectiveWindup - FocusLensShotHelper.AimLockDuration);

        if (_modifier == BossAttackModifier.FocusLens_ChasingBeam)
        {
            IEnumerator chase = FocusLensChaseHelper.ExecuteChasingBeam(
                context,
                rigs,
                floorY,
                beamRange,
                _damage,
                _poiseDamage,
                _knockbackForce,
                _knockbackUpwardForce
            );
            while (chase.MoveNext() == true)
            {
                yield return chase.Current;
            }
        }
        else if (_modifier == BossAttackModifier.FocusLens_BurstFire)
        {
            IEnumerator burst = ExecuteBurstFire(context, rigs, floorY, beamRange, baseTracking);
            while (burst.MoveNext() == true)
            {
                yield return burst.Current;
            }
        }
        else
        {
            float trackingDuration = baseTracking;
            bool includeFakeoutGlint = false;
            if (_modifier == BossAttackModifier.FocusLens_ChargeMixUp)
            {
                trackingDuration = baseTracking * ChargeMixUpMultiplier;
                includeFakeoutGlint = true;
            }

            IEnumerator single = FocusLensShotHelper.ExecuteSingleLaserShot(
                context,
                rigs,
                floorY,
                beamRange,
                trackingDuration,
                _damage,
                _poiseDamage,
                _knockbackForce,
                _knockbackUpwardForce,
                includeFakeoutGlint
            );
            while (single.MoveNext() == true)
            {
                yield return single.Current;
            }
        }

        IEnumerator recovery = ExecutePostShotRecovery(context, treeVisuals);
        while (recovery.MoveNext() == true)
        {
            yield return recovery.Current;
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
            context.AttackRigs.SetFocusTelegraphVisible(false);
            context.AttackRigs.SetFocusBeamVisible(false);
            context.AttackRigs.SetFocusSigilVisible(false);
        }

        if (context.TreeVisuals != null)
        {
            context.TreeVisuals.SetCorePunishWindow(false);
            bool isPoiseBroken = context.BossResources != null && context.BossResources.IsPoiseBroken() == true;
            if (isPoiseBroken == false)
            {
                context.TreeVisuals.SetCoreExposed(false);
            }
        }
    }

    private IEnumerator ExecuteBurstFire(
        BossContext context,
        BossCombatAttackRigs rigs,
        float floorY,
        float beamRange,
        float firstTrackingDuration)
    {
        float shotDamage = _damage * BurstShotDamageScale;
        // Reduced per-shot poise so eating Shot 1 never stunlocks the player into unavoidable follow-up shots
        float shotPoise = _poiseDamage * BurstShotPoiseScale;

        IEnumerator shot1 = FocusLensShotHelper.ExecuteSingleLaserShot(
            context,
            rigs,
            floorY,
            beamRange,
            firstTrackingDuration,
            shotDamage,
            shotPoise,
            _knockbackForce,
            _knockbackUpwardForce,
            false
        );
        while (shot1.MoveNext() == true)
        {
            yield return shot1.Current;
        }

        for (int i = 0; i < _burstDelays.Length; i++)
        {
            float delayTracking = _burstDelays[i];
            if (delayTracking <= 0f)
            {
                continue;
            }

            bool isDelayedFakeout = delayTracking >= DelayedFakeoutThreshold;
            IEnumerator followShot = FocusLensShotHelper.ExecuteSingleLaserShot(
                context,
                rigs,
                floorY,
                beamRange,
                delayTracking,
                shotDamage,
                shotPoise,
                _knockbackForce,
                _knockbackUpwardForce,
                isDelayedFakeout
            );
            while (followShot.MoveNext() == true)
            {
                yield return followShot.Current;
            }
        }
    }

    private IEnumerator ExecutePostShotRecovery(BossContext context, BossTreeVisualController treeVisuals)
    {
        // Post-shot punish recovery: keep Core exposed (> rollRecovery + rangedCharge + margin);
        // retracts bark immediately if player lands a ranged Core shot
        if (treeVisuals != null)
        {
            treeVisuals.SetCorePunishWindow(true);
        }

        float postShotRecovery = Mathf.Max(MinPostShotRecovery, _recoveryDuration);
        float recoveryElapsed = 0f;
        bool retractedEarly = false;
        while (recoveryElapsed < postShotRecovery)
        {
            recoveryElapsed = recoveryElapsed + Time.deltaTime;
            if (retractedEarly == false && treeVisuals != null && treeVisuals.IsCoreExposed == false)
            {
                retractedEarly = true;
                float remaining = postShotRecovery - recoveryElapsed;
                if (remaining > PostRetractGraceDuration)
                {
                    postShotRecovery = recoveryElapsed + PostRetractGraceDuration;
                }
            }

            if (recoveryElapsed >= (postShotRecovery * 0.50f))
            {
                context.SetInterruptibleRecovery(true);
            }
            yield return null;
        }
        context.SetInterruptibleRecovery(false);

        if (treeVisuals != null)
        {
            treeVisuals.SetCorePunishWindow(false);
            treeVisuals.SetCoreExposed(false);
        }
    }

    private float[] SanitizeBurstDelays(float[] rawDelays)
    {
        if (rawDelays == null || rawDelays.Length == 0)
        {
            return DefaultBurstDelays;
        }

        float[] sanitized = new float[rawDelays.Length];
        for (int i = 0; i < rawDelays.Length; i++)
        {
            float d = rawDelays[i];
            if (d <= 0f)
            {
                sanitized[i] = 0f;
            }
            else if (d < MinSafeBurstDelay)
            {
                sanitized[i] = MinSafeBurstDelay;
            }
            else
            {
                sanitized[i] = d;
            }
        }

        return sanitized;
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
