using System.Collections;
using UnityEngine;

public class FocusLensCommand : IBossCommand
{
    private const float AimLockDuration = 0.11f;
    private const float LateTelegraphCueDuration = 0.35f;
    private const float MinTrackingDuration = 0.55f;
    private const float BeamActiveDuration = 0.26f;
    private const float BeamDamageDuration = 0.14f;
    private const float BeamHitRadius = 1.15f;
    private const float BeamOuterWidth = 1.85f;
    private const float FloorPassThroughExtension = 0.8f;
    private const float MinPostShotRecovery = 2.15f;
    private const float PostRetractGraceDuration = 0.35f;
    private const float PlayerChestHeightOffset = 0.9f;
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

    // Chasing Beam tuning (fixed angular turn rate so close range easily outruns it while long range is pressured)
    private const float ChasingTellDuration = 1.60f;
    private const float MinChasingTellDuration = 1.15f;
    private const float ChasingBeamDuration = 3.20f;
    private const float ChasingTurnRateDegPerSec = 34.0f;
    private const float ChasingPitchFollowSpeed = 28.0f;
    private const float ChasingStartYawOffsetDeg = 24.0f;
    private const float ChasingHitInterval = 0.50f;
    private const float ChasingTickDamageScale = 0.45f;
    private const float ChasingTickPoiseScale = 0.35f;
    private const float ChasingBeamHitRadius = 1.00f;
    private const float ChasingBeamVisualWidth = 1.55f;
    private const float CoreSigilMaxRadius = 1.65f;
    private const float CoreSigilSpinSpeedDeg = 95.0f;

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
        float baseTracking = Mathf.Max(MinTrackingDuration, effectiveWindup - AimLockDuration);

        if (_modifier == BossAttackModifier.FocusLens_ChasingBeam)
        {
            IEnumerator chase = ExecuteChasingBeam(context, rigs, floorY, beamRange);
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

            IEnumerator single = ExecuteSingleLaserShot(
                context,
                rigs,
                floorY,
                beamRange,
                trackingDuration,
                _damage,
                _poiseDamage,
                includeFakeoutGlint
            );
            while (single.MoveNext() == true)
            {
                yield return single.Current;
            }
        }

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

    public void Cleanup(BossContext context)
    {
        if (context == null)
        {
            return;
        }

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

        IEnumerator shot1 = ExecuteSingleLaserShot(
            context,
            rigs,
            floorY,
            beamRange,
            firstTrackingDuration,
            shotDamage,
            shotPoise,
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
            IEnumerator followShot = ExecuteSingleLaserShot(
                context,
                rigs,
                floorY,
                beamRange,
                delayTracking,
                shotDamage,
                shotPoise,
                isDelayedFakeout
            );
            while (followShot.MoveNext() == true)
            {
                yield return followShot.Current;
            }
        }
    }

    private IEnumerator ExecuteSingleLaserShot(
        BossContext context,
        BossCombatAttackRigs rigs,
        float floorY,
        float beamRange,
        float trackingDuration,
        float shotDamage,
        float shotPoise,
        bool includeFakeoutGlint)
    {
        if (rigs != null)
        {
            rigs.SetFocusTelegraphVisible(true);
            rigs.SetFocusBeamVisible(false);
        }

        Vector3 lockedOrigin = context.CoreWorldPosition;
        Vector3 lockedEnd = ComputeBeamEndPoint(lockedOrigin, context.PlayerTransform, floorY, beamRange);

        context.StartBossAudioLoop(CombatAudioCueId.BossFocusChargeLoop, lockedOrigin);

        float trackElapsed = 0f;
        while (trackElapsed < trackingDuration)
        {
            trackElapsed = trackElapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(trackElapsed / Mathf.Max(0.05f, trackingDuration));
            float timeRemaining = trackingDuration - trackElapsed;

            lockedOrigin = context.CoreWorldPosition;
            lockedEnd = ComputeBeamEndPoint(lockedOrigin, context.PlayerTransform, floorY, beamRange);

            Color trackColor = Color.Lerp(
                new Color(0.25f, 0.95f, 1.0f, 1f),
                new Color(1.0f, 0.38f, 0.14f, 1f),
                progress
            );
            float trackWidth = Mathf.Lerp(0.08f, 0.16f, progress);

            // Delayed fake-out cadence adds a subtle early tease pulse before the true snap
            if (includeFakeoutGlint == true && progress > 0.44f && progress < 0.56f)
            {
                trackColor = new Color(1.0f, 0.65f, 0.20f, 1f);
                trackWidth = 0.25f;
            }

            if (timeRemaining <= LateTelegraphCueDuration)
            {
                float cueU = 1f - Mathf.Clamp01(timeRemaining / LateTelegraphCueDuration);
                float pulse = 0.5f + (0.5f * Mathf.Sin(trackElapsed * 42f));
                Color hotColor = new Color(1.0f, 0.14f, 0.30f, 1f);
                trackColor = Color.Lerp(trackColor, Color.Lerp(hotColor, Color.white, pulse * 0.65f), cueU);
                trackWidth = Mathf.Lerp(0.16f, 0.28f, cueU) + (pulse * 0.05f);
            }

            if (rigs != null)
            {
                rigs.UpdateFocusTelegraph(lockedOrigin, lockedEnd, trackWidth, trackColor);
            }

            yield return null;
        }

        context.StopBossAudioLoop();
        context.PlayAudioAt(CombatAudioCueId.BossFocusLockSnap, lockedOrigin);

        float lockElapsed = 0f;
        while (lockElapsed < AimLockDuration)
        {
            lockElapsed = lockElapsed + Time.deltaTime;
            float flash = 0.5f + (0.5f * Mathf.Sin(lockElapsed * 75f));
            Color lockColor = Color.Lerp(new Color(1.0f, 0.18f, 0.42f, 1f), Color.white, 0.55f + (flash * 0.45f));
            float lockWidth = Mathf.Lerp(0.30f, 0.48f, flash);

            if (rigs != null)
            {
                rigs.UpdateFocusTelegraph(lockedOrigin, lockedEnd, lockWidth, lockColor);
            }

            yield return null;
        }

        if (rigs != null)
        {
            rigs.SetFocusTelegraphVisible(false);
            rigs.SetFocusBeamVisible(true);
        }

        BossCombatHitHelper.ClearHitTargets(context);
        context.PlayAudioAt(CombatAudioCueId.BossFocusBeamFire, lockedOrigin);
        float beamElapsed = 0f;
        Color outerBeamColor = new Color(0.98f, 0.20f, 0.78f, 1f);
        Color coreBeamColor = new Color(0.88f, 0.98f, 1.0f, 1f);

        while (beamElapsed < BeamActiveDuration)
        {
            beamElapsed = beamElapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(beamElapsed / BeamActiveDuration);

            float widthScale = 1f;
            if (progress > 0.65f)
            {
                float fadeU = Mathf.Clamp01((progress - 0.65f) / 0.35f);
                widthScale = Mathf.Lerp(1f, 0.12f, fadeU);
            }

            if (rigs != null)
            {
                rigs.UpdateFocusBeam(
                    lockedOrigin,
                    lockedEnd,
                    BeamOuterWidth * widthScale,
                    outerBeamColor,
                    coreBeamColor
                );
            }

            if (beamElapsed <= BeamDamageDuration)
            {
                BossCombatHitHelper.ApplyOverlapCapsuleHit(
                    context,
                    lockedOrigin,
                    lockedEnd,
                    BeamHitRadius,
                    lockedOrigin,
                    shotDamage,
                    shotPoise,
                    _knockbackForce * 0.65f,
                    _knockbackUpwardForce * 0.35f,
                    true
                );
            }

            yield return null;
        }

        if (rigs != null)
        {
            rigs.SetFocusBeamVisible(false);
        }
    }

    private IEnumerator ExecuteChasingBeam(
        BossContext context,
        BossCombatAttackRigs rigs,
        float floorY,
        float beamRange)
    {
        Vector3 coreOrigin = context.CoreWorldPosition;
        float currentYaw = ComputeYawToPlayer(coreOrigin, context.PlayerTransform) - ChasingStartYawOffsetDeg;
        float currentPitch = ComputePitchToPlayer(coreOrigin, context.PlayerTransform);
        float sigilSpin = 0f;

        if (rigs != null)
        {
            rigs.SetFocusTelegraphVisible(true);
            rigs.SetFocusBeamVisible(false);
            rigs.SetFocusSigilVisible(true);
        }

        // 1. Long readable tell: big circular arcane sigil fades in, forms outward, and spins in front of the Core
        context.StartBossAudioLoop(CombatAudioCueId.BossFocusChargeLoop, coreOrigin);
        float tellDuration = Mathf.Max(MinChasingTellDuration, ChasingTellDuration * context.ActiveWindupMultiplier);
        float tellElapsed = 0f;

        while (tellElapsed < tellDuration)
        {
            float dt = Time.deltaTime;
            tellElapsed = tellElapsed + dt;
            sigilSpin = sigilSpin + (CoreSigilSpinSpeedDeg * dt);

            float progress = Mathf.Clamp01(tellElapsed / tellDuration);
            coreOrigin = context.CoreWorldPosition;

            // Track initial offset smoothly for the first 55% of tell, then hold ignition angle
            if (progress <= 0.55f)
            {
                float targetStartYaw = ComputeYawToPlayer(coreOrigin, context.PlayerTransform) - ChasingStartYawOffsetDeg;
                currentYaw = Mathf.MoveTowardsAngle(currentYaw, targetStartYaw, 90f * dt);
                float targetPitch = ComputePitchToPlayer(coreOrigin, context.PlayerTransform);
                currentPitch = Mathf.MoveTowards(currentPitch, targetPitch, 45f * dt);
            }

            Vector3 beamDir = DirectionFromYawPitch(currentYaw, currentPitch);
            Vector3 beamEnd = ComputeRayEndPoint(coreOrigin, beamDir, floorY, beamRange);

            if (rigs != null)
            {
                float sigilRadius = Mathf.Lerp(0.55f, CoreSigilMaxRadius, progress);
                float sigilAlpha = Mathf.Clamp01(progress * 1.6f);
                float sigilReveal = Mathf.Lerp(0.12f, 1.05f, progress);
                float sigilFlash = 0f;
                if (progress > 0.80f)
                {
                    sigilFlash = (progress - 0.80f) / 0.20f;
                }

                rigs.UpdateFocusSigil(coreOrigin, beamDir, sigilRadius, sigilSpin, sigilReveal, sigilAlpha, sigilFlash);

                Color warnCol = Color.Lerp(new Color(0.25f, 0.95f, 1.0f, 1f), new Color(1.0f, 0.16f, 0.36f, 1f), progress);
                rigs.UpdateFocusTelegraph(coreOrigin, beamEnd, Mathf.Lerp(0.08f, 0.26f, progress), warnCol);
            }

            yield return null;
        }

        // 2. Continuous full-arena laser with fixed angular turn rate (34 deg/sec) while circular sigil stays lit & spinning
        context.StopBossAudioLoop();
        context.PlayAudioAt(CombatAudioCueId.BossFocusBeamFire, coreOrigin);
        context.StartBossAudioLoop(CombatAudioCueId.BossFocusChasingLoop, coreOrigin);

        if (rigs != null)
        {
            rigs.SetFocusTelegraphVisible(false);
            rigs.SetFocusBeamVisible(true);
        }

        float chaseElapsed = 0f;
        float hitCooldownTimer = 0f;
        Color outerBeamColor = new Color(0.98f, 0.22f, 0.56f, 1f);
        Color coreBeamColor = new Color(0.92f, 0.98f, 1.0f, 1f);

        while (chaseElapsed < ChasingBeamDuration)
        {
            float dt = Time.deltaTime;
            chaseElapsed = chaseElapsed + dt;
            hitCooldownTimer = hitCooldownTimer - dt;
            sigilSpin = sigilSpin + (CoreSigilSpinSpeedDeg * 1.45f * dt);

            coreOrigin = context.CoreWorldPosition;
            if (context.PlayerTransform != null)
            {
                float targetYaw = ComputeYawToPlayer(coreOrigin, context.PlayerTransform);
                currentYaw = Mathf.MoveTowardsAngle(currentYaw, targetYaw, ChasingTurnRateDegPerSec * dt);

                float targetPitch = ComputePitchToPlayer(coreOrigin, context.PlayerTransform);
                currentPitch = Mathf.MoveTowards(currentPitch, targetPitch, ChasingPitchFollowSpeed * dt);
            }

            Vector3 beamDir = DirectionFromYawPitch(currentYaw, currentPitch);
            Vector3 beamEnd = ComputeRayEndPoint(coreOrigin, beamDir, floorY, beamRange);

            float fadeScale = 1f;
            float timeLeft = ChasingBeamDuration - chaseElapsed;
            if (timeLeft < 0.28f)
            {
                fadeScale = Mathf.Clamp01(timeLeft / 0.28f);
            }

            if (rigs != null)
            {
                float pulseFlash = 0.22f + (0.18f * Mathf.Sin(chaseElapsed * 24f));
                rigs.UpdateFocusSigil(coreOrigin, beamDir, CoreSigilMaxRadius, sigilSpin, 1.08f, fadeScale, pulseFlash * fadeScale);
                rigs.UpdateFocusBeam(coreOrigin, beamEnd, ChasingBeamVisualWidth * fadeScale, outerBeamColor, coreBeamColor);
            }

            if (hitCooldownTimer <= 0f && fadeScale > 0.35f)
            {
                BossCombatHitHelper.ClearHitTargets(context);
                bool hit = BossCombatHitHelper.ApplyOverlapCapsuleHit(
                    context,
                    coreOrigin,
                    beamEnd,
                    ChasingBeamHitRadius,
                    coreOrigin,
                    _damage * ChasingTickDamageScale,
                    _poiseDamage * ChasingTickPoiseScale,
                    _knockbackForce * 0.45f,
                    _knockbackUpwardForce * 0.25f,
                    true
                );

                if (hit == true)
                {
                    hitCooldownTimer = ChasingHitInterval;
                }
            }

            yield return null;
        }

        context.StopBossAudioLoop();

        if (rigs != null)
        {
            rigs.SetFocusBeamVisible(false);
            rigs.SetFocusSigilVisible(false);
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

    private Vector3 ComputeBeamEndPoint(Vector3 origin, Transform playerTransform, float floorY, float beamRange)
    {
        Vector3 direction = Vector3.forward;
        if (playerTransform != null)
        {
            Vector3 targetPos = playerTransform.position + new Vector3(0f, PlayerChestHeightOffset, 0f);
            Vector3 delta = targetPos - origin;
            if (delta.sqrMagnitude > 0.001f)
            {
                direction = delta.normalized;
            }
        }

        return ComputeRayEndPoint(origin, direction, floorY, beamRange);
    }

    private Vector3 ComputeRayEndPoint(Vector3 origin, Vector3 direction, float floorY, float beamRange)
    {
        float effectiveDistance = beamRange;
        if (direction.y < -0.01f)
        {
            float distToFloor = (floorY - origin.y) / direction.y;
            float extendedFloorDist = distToFloor + FloorPassThroughExtension;
            if (distToFloor > 1.5f && extendedFloorDist < effectiveDistance)
            {
                effectiveDistance = extendedFloorDist;
            }
        }

        return origin + (direction * effectiveDistance);
    }

    private float ComputeYawToPlayer(Vector3 origin, Transform playerTransform)
    {
        if (playerTransform == null)
        {
            return 0f;
        }

        Vector3 delta = playerTransform.position - origin;
        delta.y = 0f;
        if (delta.sqrMagnitude < 0.001f)
        {
            return 0f;
        }

        return Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
    }

    private float ComputePitchToPlayer(Vector3 origin, Transform playerTransform)
    {
        if (playerTransform == null)
        {
            return -8f;
        }

        Vector3 targetPos = playerTransform.position + new Vector3(0f, PlayerChestHeightOffset, 0f);
        Vector3 delta = targetPos - origin;
        float horizDist = Mathf.Sqrt((delta.x * delta.x) + (delta.z * delta.z));
        if (horizDist < 0.1f)
        {
            return -25f;
        }

        float pitchDeg = Mathf.Atan2(delta.y, horizDist) * Mathf.Rad2Deg;
        return Mathf.Clamp(pitchDeg, -38f, 10f);
    }

    private Vector3 DirectionFromYawPitch(float yawDeg, float pitchDeg)
    {
        float yawRad = yawDeg * Mathf.Deg2Rad;
        float pitchRad = pitchDeg * Mathf.Deg2Rad;
        float cosPitch = Mathf.Cos(pitchRad);

        return new Vector3(
            Mathf.Sin(yawRad) * cosPitch,
            Mathf.Sin(pitchRad),
            Mathf.Cos(yawRad) * cosPitch
        ).normalized;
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
