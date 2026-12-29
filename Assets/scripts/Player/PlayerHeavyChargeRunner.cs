using System.Collections;
using UnityEngine;

public struct PlayerHeavyAttackConfig
{
    public float Damage;
    public float PoiseDamage;
    public float StaminaCost;
    public float Windup;
    public float Active;
    public float Recovery;
    public float MinHoldForCharge;
    public float MaxChargeTime;
    public float ChargedDamageMultiplier;
    public float ChargedPoiseMultiplier;
    public float ChargedExtraStamina;
    public float HitStopDuration;
    public float ChargedHitStopDuration;

    public PlayerHeavyAttackConfig(
        float damage,
        float poiseDamage,
        float staminaCost,
        float windup,
        float active,
        float recovery,
        float minHoldForCharge,
        float maxChargeTime,
        float chargedDamageMultiplier,
        float chargedPoiseMultiplier,
        float chargedExtraStamina,
        float hitStopDuration,
        float chargedHitStopDuration)
    {
        Damage = damage;
        PoiseDamage = poiseDamage;
        StaminaCost = staminaCost;
        Windup = windup;
        Active = active;
        Recovery = recovery;
        MinHoldForCharge = minHoldForCharge;
        MaxChargeTime = maxChargeTime;
        ChargedDamageMultiplier = chargedDamageMultiplier;
        ChargedPoiseMultiplier = chargedPoiseMultiplier;
        ChargedExtraStamina = chargedExtraStamina;
        HitStopDuration = hitStopDuration;
        ChargedHitStopDuration = chargedHitStopDuration;
    }
}

public class PlayerHeavyChargeRunner
{
    private const float HeavyStartAngleX = -95f;
    private const float HeavyEndAngleX = 45f;
    private const float HeavyLiftWindupFraction = 0.55f;
    private const float HeavyFullChargeThreshold = 0.99f;
    private const float HeavyPeakFlashHoldDuration = 0.06f;

    private float _heavyChargeProgress;
    private bool _heavyReleaseRequested;
    private bool _isHeavyCharging;

    public float HeavyChargeProgress
    {
        get { return _heavyChargeProgress; }
    }

    public bool IsHeavyFullyCharged
    {
        get { return _heavyChargeProgress >= HeavyFullChargeThreshold; }
    }

    public void PrepareHeavyAttack()
    {
        _heavyChargeProgress = 0f;
        _heavyReleaseRequested = false;
        _isHeavyCharging = false;
    }

    public void RequestRelease()
    {
        _heavyReleaseRequested = true;
    }

    public void ResetState()
    {
        _heavyChargeProgress = 0f;
        _heavyReleaseRequested = false;
        _isHeavyCharging = false;
    }

    public void StopChargeIfActive(PlayerCombat owner)
    {
        if (_isHeavyCharging == false)
        {
            return;
        }

        _isHeavyCharging = false;
        owner.NotifyHeavyChargeStopped();
    }

    public IEnumerator RunHeavyAttackRoutine(
        PlayerCombat owner,
        Resources resources,
        PlayerMeleeTelemetry telemetry,
        PlayerMeleeHitDetector hitDetector,
        Transform weaponPivot,
        Transform blade,
        LayerMask targetLayers,
        PlayerHeavyAttackConfig config)
    {
        hitDetector.ClearHits();
        telemetry.ActiveMeleePhase = PlayerMeleePhase.Windup;
        telemetry.ActivePhaseProgress = 0f;
        telemetry.ActiveSwingBlend = 0f;

        Quaternion startRotation = Quaternion.Euler(HeavyStartAngleX, 0f, 0f);
        Quaternion endRotation = Quaternion.Euler(HeavyEndAngleX, 0f, 0f);

        if (weaponPivot != null)
        {
            weaponPivot.localRotation = startRotation;
        }

        hitDetector.SetBladeActive(blade, false);

        float liftDuration = ComputeLiftDuration(config.Windup, config.MinHoldForCharge);
        float windupElapsed = 0f;
        while (windupElapsed < liftDuration)
        {
            windupElapsed = windupElapsed + Time.deltaTime;
            telemetry.ActivePhaseProgress = hitDetector.ComputeNormalizedProgress(windupElapsed, liftDuration);
            yield return null;
        }

        telemetry.ActivePhaseProgress = 1f;

        if (_heavyReleaseRequested == true)
        {
            float remainingWindup = config.Windup - liftDuration;
            float apexElapsed = 0f;
            while (apexElapsed < remainingWindup)
            {
                apexElapsed = apexElapsed + Time.deltaTime;
                yield return null;
            }
        }
        else
        {
            BeginChargePhase(owner, telemetry);

            float maxCharge = config.MaxChargeTime;
            if (maxCharge < 0.05f)
            {
                maxCharge = 0.05f;
            }

            float chargeElapsed = 0f;
            bool hasFiredChargeReady = false;

            while (chargeElapsed < maxCharge && _heavyReleaseRequested == false)
            {
                chargeElapsed = chargeElapsed + Time.deltaTime;
                _heavyChargeProgress = Mathf.Clamp01(chargeElapsed / maxCharge);
                telemetry.ActivePhaseProgress = _heavyChargeProgress;
                NotifyChargeReadyIfReached(owner, ref hasFiredChargeReady);
                yield return null;
            }

            if (_heavyReleaseRequested == false)
            {
                _heavyChargeProgress = 1f;
                telemetry.ActivePhaseProgress = 1f;
                NotifyChargeReadyIfReached(owner, ref hasFiredChargeReady);

                float peakFlashElapsed = 0f;
                while (peakFlashElapsed < HeavyPeakFlashHoldDuration && _heavyReleaseRequested == false)
                {
                    peakFlashElapsed = peakFlashElapsed + Time.deltaTime;
                    yield return null;
                }
            }

            StopChargeIfActive(owner);
        }

        float finalStaminaCost;
        float finalDamage;
        float finalPoise;
        float slamHitStopDuration;
        ComputeCommitStats(config, out finalStaminaCost, out finalDamage, out finalPoise, out slamHitStopDuration);
        resources.SpendStamina(finalStaminaCost);

        telemetry.ActiveMeleePhase = PlayerMeleePhase.Active;
        telemetry.ActivePhaseProgress = 0f;
        telemetry.ActiveSwingBlend = 0f;
        hitDetector.SetBladeActive(blade, true);
        owner.NotifyMeleeSwingStarted(PlayerAttackKind.OverheadHeavy);

        float activeElapsed = 0f;
        float hitStopRemaining = 0f;
        bool hasTriggeredHitStop = false;
        bool hasFiredGroundImpact = false;

        while (activeElapsed < config.Active || hitStopRemaining > 0f)
        {
            hitDetector.StepActiveSwingFrame(
                owner,
                telemetry,
                weaponPivot,
                blade,
                targetLayers,
                Time.deltaTime,
                config.Active,
                finalDamage,
                finalPoise,
                PlayerAttackKind.OverheadHeavy,
                slamHitStopDuration,
                startRotation,
                endRotation,
                true,
                ref activeElapsed,
                ref hitStopRemaining,
                ref hasTriggeredHitStop,
                ref hasFiredGroundImpact
            );

            yield return null;
        }

        if (hasFiredGroundImpact == false)
        {
            hasFiredGroundImpact = true;
            owner.NotifyHeavySlamGroundImpact();
        }

        hitDetector.SetBladeActive(blade, false);
        telemetry.ActiveMeleePhase = PlayerMeleePhase.Recovery;
        telemetry.ActivePhaseProgress = 0f;
        telemetry.ActiveSwingBlend = 1f;

        float recoveryElapsed = 0f;
        while (recoveryElapsed < config.Recovery)
        {
            recoveryElapsed = recoveryElapsed + Time.deltaTime;
            telemetry.ActivePhaseProgress = hitDetector.ComputeNormalizedProgress(recoveryElapsed, config.Recovery);
            yield return null;
        }

        owner.ResetMeleeTelemetry();
        owner.ReturnToLocomotionState();
    }

    private void BeginChargePhase(PlayerCombat owner, PlayerMeleeTelemetry telemetry)
    {
        telemetry.ActiveMeleePhase = PlayerMeleePhase.Charging;
        telemetry.ActivePhaseProgress = 0f;
        telemetry.ActiveSwingBlend = 0f;
        _heavyChargeProgress = 0f;
        _isHeavyCharging = true;
        owner.NotifyHeavyChargeStarted();
    }

    private void NotifyChargeReadyIfReached(PlayerCombat owner, ref bool hasFiredChargeReady)
    {
        if (hasFiredChargeReady == true)
        {
            return;
        }

        if (_heavyChargeProgress < HeavyFullChargeThreshold)
        {
            return;
        }

        hasFiredChargeReady = true;
        owner.NotifyHeavyChargeReady();
    }

    private float ComputeLiftDuration(float heavyWindup, float minHoldForCharge)
    {
        float liftDuration = heavyWindup * HeavyLiftWindupFraction;
        if (minHoldForCharge > liftDuration)
        {
            liftDuration = minHoldForCharge;
        }

        if (liftDuration > heavyWindup)
        {
            liftDuration = heavyWindup;
        }

        if (liftDuration < 0.05f)
        {
            liftDuration = 0.05f;
        }

        return liftDuration;
    }

    private void ComputeCommitStats(
        PlayerHeavyAttackConfig config,
        out float finalStaminaCost,
        out float finalDamage,
        out float finalPoise,
        out float slamHitStopDuration)
    {
        finalStaminaCost = config.StaminaCost + (config.ChargedExtraStamina * _heavyChargeProgress);

        float damageMultiplier = Mathf.Lerp(1f, config.ChargedDamageMultiplier, _heavyChargeProgress);
        float poiseMultiplier = Mathf.Lerp(1f, config.ChargedPoiseMultiplier, _heavyChargeProgress);
        finalDamage = config.Damage * damageMultiplier;
        finalPoise = config.PoiseDamage * poiseMultiplier;
        slamHitStopDuration = Mathf.Lerp(config.HitStopDuration, config.ChargedHitStopDuration, _heavyChargeProgress);
    }
}
