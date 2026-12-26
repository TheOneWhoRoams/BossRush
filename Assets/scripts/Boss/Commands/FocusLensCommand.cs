using System.Collections;
using UnityEngine;

public class FocusLensCommand : IBossCommand
{
    private const float AimLockDuration = 0.25f;
    private const float MinTrackingDuration = 0.35f;
    private const float BeamActiveDuration = 0.28f;
    private const float BeamHitRadius = 0.55f;
    private const float BeamOuterWidth = 0.72f;
    private const float MinPostShotRecovery = 1.65f;
    private const float PlayerChestHeightOffset = 0.9f;
    private const float RangeScaleFromRadius = 3.5f;
    private const float MinBeamRange = 18f;
    private const float MaxBeamRange = 48f;

    private readonly float _windupDuration;
    private readonly float _recoveryDuration;
    private readonly float _damage;
    private readonly float _radius;
    private readonly float _poiseDamage;
    private readonly float _knockbackForce;
    private readonly float _knockbackUpwardForce;

    public FocusLensCommand(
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

        // Core exposed throughout windup, beam fire, and post-shot punish window
        if (treeVisuals != null)
        {
            treeVisuals.SetCoreExposed(true);
        }

        float beamRange = Mathf.Clamp(_radius * RangeScaleFromRadius, MinBeamRange, MaxBeamRange);
        float floorY = context.ArenaFloorY;
        float effectiveWindup = _windupDuration * context.ActiveWindupMultiplier;
        float trackingDuration = Mathf.Max(MinTrackingDuration, effectiveWindup - AimLockDuration);

        if (rigs != null)
        {
            rigs.SetFocusTelegraphVisible(true);
            rigs.SetFocusBeamVisible(false);
        }

        // 1. Tracking laser telegraph follows player's chest from the exposed Core
        Vector3 lockedOrigin = context.CoreWorldPosition;
        Vector3 lockedEnd = ComputeBeamEndPoint(lockedOrigin, context.PlayerTransform, floorY, beamRange);

        float trackElapsed = 0f;
        while (trackElapsed < trackingDuration)
        {
            trackElapsed = trackElapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(trackElapsed / trackingDuration);

            lockedOrigin = context.CoreWorldPosition;
            lockedEnd = ComputeBeamEndPoint(lockedOrigin, context.PlayerTransform, floorY, beamRange);

            Color trackColor = Color.Lerp(
                new Color(0.25f, 0.95f, 1.0f, 1f),
                new Color(1.0f, 0.45f, 0.25f, 1f),
                progress
            );
            float trackWidth = Mathf.Lerp(0.06f, 0.12f, progress);

            if (rigs != null)
            {
                rigs.UpdateFocusTelegraph(lockedOrigin, lockedEnd, trackWidth, trackColor);
            }

            yield return null;
        }

        // 2. Aim-lock snap cue (~0.25s): stop tracking and flash crimson-white
        float lockElapsed = 0f;
        while (lockElapsed < AimLockDuration)
        {
            lockElapsed = lockElapsed + Time.deltaTime;
            float flash = 0.5f + (0.5f * Mathf.Sin(lockElapsed * 55f));
            Color lockColor = Color.Lerp(new Color(1.0f, 0.15f, 0.45f, 1f), Color.white, flash);
            float lockWidth = Mathf.Lerp(0.14f, 0.24f, flash);

            if (rigs != null)
            {
                rigs.UpdateFocusTelegraph(lockedOrigin, lockedEnd, lockWidth, lockColor);
            }

            yield return null;
        }

        // 3. Fire thick active laser beam along locked ray (OverlapCapsuleNonAlloc)
        if (rigs != null)
        {
            rigs.SetFocusTelegraphVisible(false);
            rigs.SetFocusBeamVisible(true);
        }

        BossCombatHitHelper.ClearHitTargets(context);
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

            if (progress <= 0.78f)
            {
                BossCombatHitHelper.ApplyOverlapCapsuleHit(
                    context,
                    lockedOrigin,
                    lockedEnd,
                    BeamHitRadius,
                    lockedOrigin,
                    _damage,
                    _poiseDamage,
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

        // 4. Post-shot punish recovery: keep Core exposed (> rollRecovery + rangedCharge + margin)
        float postShotRecovery = Mathf.Max(MinPostShotRecovery, _recoveryDuration);
        float recoveryElapsed = 0f;
        while (recoveryElapsed < postShotRecovery)
        {
            recoveryElapsed = recoveryElapsed + Time.deltaTime;
            yield return null;
        }

        if (treeVisuals != null)
        {
            treeVisuals.SetCoreExposed(false);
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
            context.AttackRigs.SetFocusTelegraphVisible(false);
            context.AttackRigs.SetFocusBeamVisible(false);
        }

        if (context.TreeVisuals != null)
        {
            bool isPoiseBroken = context.BossResources != null && context.BossResources.IsPoiseBroken() == true;
            if (isPoiseBroken == false)
            {
                context.TreeVisuals.SetCoreExposed(false);
            }
        }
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

        float effectiveDistance = beamRange;
        if (direction.y < -0.01f)
        {
            float distToFloor = (floorY - origin.y) / direction.y;
            if (distToFloor > 1.5f && distToFloor < effectiveDistance)
            {
                effectiveDistance = distToFloor;
            }
        }

        return origin + (direction * effectiveDistance);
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
