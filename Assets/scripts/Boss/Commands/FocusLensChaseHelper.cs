using System.Collections;
using UnityEngine;

public static class FocusLensChaseHelper
{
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

    private static readonly Color WarnStartColor = new Color(0.25f, 0.95f, 1.0f, 1f);
    private static readonly Color WarnEndColor = new Color(1.0f, 0.16f, 0.36f, 1f);
    private static readonly Color OuterBeamColor = new Color(0.98f, 0.22f, 0.56f, 1f);
    private static readonly Color CoreBeamColor = new Color(0.92f, 0.98f, 1.0f, 1f);

    public static IEnumerator ExecuteChasingBeam(
        BossContext context,
        BossCombatAttackRigs rigs,
        float floorY,
        float beamRange,
        float damage,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce)
    {
        Vector3 coreOrigin = context.CoreWorldPosition;
        float currentYaw = FocusLensTargetingHelper.ComputeYawToPlayer(coreOrigin, context.PlayerTransform) - ChasingStartYawOffsetDeg;
        float currentPitch = FocusLensTargetingHelper.ComputePitchToPlayer(coreOrigin, context.PlayerTransform);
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
                float targetStartYaw = FocusLensTargetingHelper.ComputeYawToPlayer(coreOrigin, context.PlayerTransform) - ChasingStartYawOffsetDeg;
                currentYaw = Mathf.MoveTowardsAngle(currentYaw, targetStartYaw, 90f * dt);
                float targetPitch = FocusLensTargetingHelper.ComputePitchToPlayer(coreOrigin, context.PlayerTransform);
                currentPitch = Mathf.MoveTowards(currentPitch, targetPitch, 45f * dt);
            }

            Vector3 beamDir = FocusLensTargetingHelper.DirectionFromYawPitch(currentYaw, currentPitch);
            Vector3 beamEnd = FocusLensTargetingHelper.ComputeRayEndPoint(coreOrigin, beamDir, floorY, beamRange);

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

                Color warnCol = Color.Lerp(WarnStartColor, WarnEndColor, progress);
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

        while (chaseElapsed < ChasingBeamDuration)
        {
            float dt = Time.deltaTime;
            chaseElapsed = chaseElapsed + dt;
            hitCooldownTimer = hitCooldownTimer - dt;
            sigilSpin = sigilSpin + (CoreSigilSpinSpeedDeg * 1.45f * dt);

            coreOrigin = context.CoreWorldPosition;
            if (context.PlayerTransform != null)
            {
                float targetYaw = FocusLensTargetingHelper.ComputeYawToPlayer(coreOrigin, context.PlayerTransform);
                currentYaw = Mathf.MoveTowardsAngle(currentYaw, targetYaw, ChasingTurnRateDegPerSec * dt);

                float targetPitch = FocusLensTargetingHelper.ComputePitchToPlayer(coreOrigin, context.PlayerTransform);
                currentPitch = Mathf.MoveTowards(currentPitch, targetPitch, ChasingPitchFollowSpeed * dt);
            }

            Vector3 beamDir = FocusLensTargetingHelper.DirectionFromYawPitch(currentYaw, currentPitch);
            Vector3 beamEnd = FocusLensTargetingHelper.ComputeRayEndPoint(coreOrigin, beamDir, floorY, beamRange);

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
                rigs.UpdateFocusBeam(coreOrigin, beamEnd, ChasingBeamVisualWidth * fadeScale, OuterBeamColor, CoreBeamColor);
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
                    damage * ChasingTickDamageScale,
                    poiseDamage * ChasingTickPoiseScale,
                    knockbackForce * 0.45f,
                    knockbackUpwardForce * 0.25f,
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
}
