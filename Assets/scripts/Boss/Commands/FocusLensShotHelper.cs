using System.Collections;
using UnityEngine;

public static class FocusLensShotHelper
{
    public const float AimLockDuration = 0.11f;
    private const float LateTelegraphCueDuration = 0.35f;
    private const float BeamActiveDuration = 0.26f;
    private const float BeamDamageDuration = 0.14f;
    private const float BeamHitRadius = 1.15f;
    private const float BeamOuterWidth = 1.85f;

    private static readonly Color TrackStartColor = new Color(0.25f, 0.95f, 1.0f, 1f);
    private static readonly Color TrackEndColor = new Color(1.0f, 0.38f, 0.14f, 1f);
    private static readonly Color FakeoutGlintColor = new Color(1.0f, 0.65f, 0.20f, 1f);
    private static readonly Color HotTelegraphColor = new Color(1.0f, 0.14f, 0.30f, 1f);
    private static readonly Color LockSnapColor = new Color(1.0f, 0.18f, 0.42f, 1f);
    private static readonly Color OuterBeamColor = new Color(0.98f, 0.20f, 0.78f, 1f);
    private static readonly Color CoreBeamColor = new Color(0.88f, 0.98f, 1.0f, 1f);

    public static IEnumerator ExecuteSingleLaserShot(
        BossContext context,
        BossCombatAttackRigs rigs,
        float floorY,
        float beamRange,
        float trackingDuration,
        float shotDamage,
        float shotPoise,
        float knockbackForce,
        float knockbackUpwardForce,
        bool includeFakeoutGlint)
    {
        if (rigs != null)
        {
            rigs.SetFocusTelegraphVisible(true);
            rigs.SetFocusBeamVisible(false);
        }

        Vector3 lockedOrigin = context.CoreWorldPosition;
        Vector3 lockedEnd = FocusLensTargetingHelper.ComputeBeamEndPoint(
            lockedOrigin,
            context.PlayerTransform,
            floorY,
            beamRange
        );

        context.StartBossAudioLoop(CombatAudioCueId.BossFocusChargeLoop, lockedOrigin);
        context.UpdateBossAudioLoopPitch(0.85f);

        float trackElapsed = 0f;
        float safeTrackingDuration = Mathf.Max(0.05f, trackingDuration);
        bool hasPlayedPreFireLockCue = false;
        while (trackElapsed < trackingDuration)
        {
            trackElapsed = trackElapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(trackElapsed / safeTrackingDuration);
            float timeRemaining = trackingDuration - trackElapsed;

            lockedOrigin = context.CoreWorldPosition;
            lockedEnd = FocusLensTargetingHelper.ComputeBeamEndPoint(
                lockedOrigin,
                context.PlayerTransform,
                floorY,
                beamRange
            );

            context.UpdateBossAudioLoopPosition(lockedOrigin);
            context.UpdateBossAudioLoopPitch(Mathf.Lerp(0.85f, 1.55f, progress));

            Color trackColor = Color.Lerp(TrackStartColor, TrackEndColor, progress);
            float trackWidth = Mathf.Lerp(0.08f, 0.17f, progress);

            // Delayed fake-out cadence adds a subtle early tease pulse before the true snap
            if (includeFakeoutGlint == true && progress > 0.44f && progress < 0.56f)
            {
                trackColor = FakeoutGlintColor;
                trackWidth = 0.25f;
            }

            if (timeRemaining <= LateTelegraphCueDuration)
            {
                if (hasPlayedPreFireLockCue == false)
                {
                    hasPlayedPreFireLockCue = true;
                    context.PlayAudioAt(CombatAudioCueId.BossFocusLockSnap, lockedOrigin);
                }

                float cueU = 1f - Mathf.Clamp01(timeRemaining / LateTelegraphCueDuration);
                float pulse = 0.5f + (0.5f * Mathf.Sin(trackElapsed * 48f));
                trackColor = Color.Lerp(HotTelegraphColor, Color.white, (0.20f + (pulse * 0.65f)) * cueU);
                trackWidth = Mathf.Lerp(0.18f, 0.34f, cueU) + (pulse * 0.06f);
            }

            if (rigs != null)
            {
                rigs.UpdateFocusTelegraph(lockedOrigin, lockedEnd, trackWidth, trackColor);
            }

            yield return null;
        }

        context.StopBossAudioLoop();
        if (hasPlayedPreFireLockCue == false)
        {
            context.PlayAudioAt(CombatAudioCueId.BossFocusLockSnap, lockedOrigin);
        }

        float lockElapsed = 0f;
        while (lockElapsed < AimLockDuration)
        {
            lockElapsed = lockElapsed + Time.deltaTime;
            float flash = 0.5f + (0.5f * Mathf.Sin(lockElapsed * 75f));
            Color lockColor = Color.Lerp(LockSnapColor, Color.white, 0.55f + (flash * 0.45f));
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
                    OuterBeamColor,
                    CoreBeamColor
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
                    knockbackForce * 0.65f,
                    knockbackUpwardForce * 0.35f,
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
}
