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
    private readonly BossAttackModifier _modifier;

    public FocusLensCommand(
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

        // 1. Tracking laser telegraph follows player's chest right up to the final snap
        Vector3 lockedOrigin = context.CoreWorldPosition;
        Vector3 lockedEnd = ComputeBeamEndPoint(lockedOrigin, context.PlayerTransform, floorY, beamRange);

        float trackElapsed = 0f;
        while (trackElapsed < trackingDuration)
        {
            trackElapsed = trackElapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(trackElapsed / trackingDuration);
            float timeRemaining = trackingDuration - trackElapsed;

            lockedOrigin = context.CoreWorldPosition;
            lockedEnd = ComputeBeamEndPoint(lockedOrigin, context.PlayerTransform, floorY, beamRange);

            Color trackColor = Color.Lerp(
                new Color(0.25f, 0.95f, 1.0f, 1f),
                new Color(1.0f, 0.38f, 0.14f, 1f),
                progress
            );
            float trackWidth = Mathf.Lerp(0.08f, 0.16f, progress);

            // Late tracking cadence cue: rapidly pulse bright crimson-orange while STILL tracking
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

        // 2. Crisp aim-lock snap (~0.11s): freezes trajectory and flashes white-hot right before firing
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

            if (beamElapsed <= BeamDamageDuration)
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
            if (recoveryElapsed >= (postShotRecovery * 0.50f))
            {
                context.SetInterruptibleRecovery(true);
            }
            yield return null;
        }
        context.SetInterruptibleRecovery(false);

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
            float extendedFloorDist = distToFloor + FloorPassThroughExtension;
            if (distToFloor > 1.5f && extendedFloorDist < effectiveDistance)
            {
                effectiveDistance = extendedFloorDist;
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
