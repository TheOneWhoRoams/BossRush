using System.Collections;
using UnityEngine;

public class WardenJavelinThrowCommand : IBossCommand
{
    private const float MinTotalWindupDuration = 0.75f;
    private const float ReleaseTellDuration = 0.18f;
    private const float MinRecoveryDuration = 0.75f;
    private const float InterruptibleRecoveryRatio = 0.50f;

    private const float AimTurnSpeedDeg = 320.0f;
    private const float PlayerTorsoHeightOffset = 1.15f;
    private const float JavelinTipGlintForwardOffset = 2.05f;

    private const float ThrowSpeed = 82.0f;
    private const float MaxThrowDistance = 42.0f;
    private const float ProjectileHitRadius = 0.78f;
    private const float FloorEmbedTolerance = 0.35f;

    private static readonly Vector3 RaisedHandLocalOffset = new Vector3(1.25f, 5.45f, 0.35f);

    private readonly float _windupDuration;
    private readonly float _recoveryDuration;
    private readonly float _damage;
    private readonly float _radius;
    private readonly float _poiseDamage;
    private readonly float _knockbackForce;
    private readonly float _knockbackUpwardForce;
    private readonly bool _placesMirror;
    private readonly BossAttackModifier _modifier;

    private float _nextFlankSign;

    public float Radius { get { return _radius; } }
    public bool PlacesMirror { get { return _placesMirror; } }
    public BossAttackModifier Modifier { get { return _modifier; } }

    public WardenJavelinThrowCommand(
        float windupDuration,
        float recoveryDuration,
        float damage,
        float radius,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce,
        bool placesMirror,
        BossAttackModifier modifier = BossAttackModifier.None)
    {
        _windupDuration = ClampNonNegative(windupDuration);
        _recoveryDuration = ClampNonNegative(recoveryDuration);
        _damage = ClampNonNegative(damage);
        _radius = ClampNonNegative(radius);
        _poiseDamage = ClampNonNegative(poiseDamage);
        _knockbackForce = ClampNonNegative(knockbackForce);
        _knockbackUpwardForce = ClampNonNegative(knockbackUpwardForce);
        _placesMirror = placesMirror;
        _modifier = modifier;

        _nextFlankSign = 1.0f;
    }

    public IEnumerator Execute(BossContext context)
    {
        if (context == null || context.BossTransform == null)
        {
            yield break;
        }

        WardenVisualController visuals = context.WardenVisuals;
        if (visuals != null)
        {
            visuals.TransitionToForm(WardenFormId.JavelinThrow);
        }

        float totalWindup = Mathf.Max(MinTotalWindupDuration, _windupDuration * context.ActiveWindupMultiplier);
        float aimDuration = Mathf.Max(0.05f, totalWindup - ReleaseTellDuration);

        IEnumerator aimRoutine = RunAimWindupPhase(context, aimDuration);
        while (aimRoutine.MoveNext() == true)
        {
            yield return aimRoutine.Current;
        }

        Vector3 launchOrigin = ComputeJavelinHandWorldPosition(context.BossTransform);
        Vector3 lockedTarget = ComputePlayerTorsoPosition(context);
        Vector3 lockedDirection = ComputeThrowDirection(context.BossTransform, launchOrigin, lockedTarget);

        IEnumerator tellRoutine = RunReleaseTellPhase(context, launchOrigin, lockedDirection);
        while (tellRoutine.MoveNext() == true)
        {
            yield return tellRoutine.Current;
        }

        SpawnThrowFlankMirrorIfEnabled(context);
        if (visuals != null)
        {
            visuals.TransitionToForm(WardenFormId.Sentinel);
        }

        IEnumerator flightRoutine = RunThrowFlightPhase(context, launchOrigin, lockedDirection);
        while (flightRoutine.MoveNext() == true)
        {
            yield return flightRoutine.Current;
        }

        IEnumerator recoveryRoutine = RunRecoveryPhase(context);
        while (recoveryRoutine.MoveNext() == true)
        {
            yield return recoveryRoutine.Current;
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

        if (context.WardenCombat != null)
        {
            context.WardenCombat.ResetCombatStateModifiers();
        }

        if (context.WardenVfx != null)
        {
            context.WardenVfx.HideJavelin();
        }

        if (context.WardenVisuals != null)
        {
            context.WardenVisuals.TransitionToForm(WardenFormId.Sentinel);
        }
    }

    private IEnumerator RunAimWindupPhase(BossContext context, float aimDuration)
    {
        WardenCombatController wardenCombat = context.WardenCombat;
        WardenAttackVfxPool vfx = context.WardenVfx;
        Vector3 startHandPos = ComputeJavelinHandWorldPosition(context.BossTransform);

        context.StartBossAudioLoop(CombatAudioCueId.BossFocusChargeLoop, startHandPos);
        context.UpdateBossAudioLoopPitch(0.90f);

        float elapsed = 0f;
        while (elapsed < aimDuration)
        {
            float dt = Time.deltaTime;
            elapsed = elapsed + dt;
            float progress = Mathf.Clamp01(elapsed / aimDuration);

            if (wardenCombat != null && context.PlayerTransform != null)
            {
                wardenCombat.FaceTargetOnPlaza(context.PlayerTransform.position, AimTurnSpeedDeg, dt);
            }

            Vector3 handPos = ComputeJavelinHandWorldPosition(context.BossTransform);
            context.UpdateBossAudioLoopPosition(handPos);
            context.UpdateBossAudioLoopPitch(Mathf.Lerp(0.90f, 1.48f, progress));

            if (vfx != null)
            {
                float hoverPulse = 0.5f + (0.5f * Mathf.Sin(elapsed * 20.0f));
                float glintScale = Mathf.Lerp(0.22f, 0.50f, progress) + (hoverPulse * 0.08f);
                vfx.SetJavelinGlint(handPos, glintScale, true);
            }

            yield return null;
        }

        context.StopBossAudioLoop();
    }

    private IEnumerator RunReleaseTellPhase(BossContext context, Vector3 launchOrigin, Vector3 lockedDirection)
    {
        WardenAttackVfxPool vfx = context.WardenVfx;
        Vector3 tipGlintPos = launchOrigin + (lockedDirection * JavelinTipGlintForwardOffset);
        context.PlayAudioAt(CombatAudioCueId.BossFocusLockSnap, tipGlintPos);

        float elapsed = 0f;
        while (elapsed < ReleaseTellDuration)
        {
            elapsed = elapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / ReleaseTellDuration);

            // Crisp bright glint star over the javelin tip signals imminent blistering release
            float expandCurve = Mathf.Sin(progress * Mathf.PI);
            float glintScale = Mathf.Lerp(0.65f, 1.85f, expandCurve);

            if (vfx != null)
            {
                vfx.SetJavelinGlint(tipGlintPos, glintScale, true);
            }

            yield return null;
        }

        if (vfx != null)
        {
            vfx.SetJavelinGlint(tipGlintPos, 0.1f, false);
        }
    }

    private IEnumerator RunThrowFlightPhase(BossContext context, Vector3 launchOrigin, Vector3 lockedDirection)
    {
        WardenAttackVfxPool vfx = context.WardenVfx;
        float floorStopY = ResolveFloorY(context) - FloorEmbedTolerance;

        BossCombatHitHelper.ClearHitTargets(context);
        context.PlayAudioAt(CombatAudioCueId.BossFocusBeamFire, launchOrigin);

        Vector3 currentPos = launchOrigin;
        float traveled = 0f;

        if (vfx != null)
        {
            vfx.SetJavelinProjectile(currentPos, lockedDirection, true);
        }

        while (traveled < MaxThrowDistance)
        {
            float stepDist = ThrowSpeed * Time.deltaTime;
            if (stepDist > 0f)
            {
                float remaining = MaxThrowDistance - traveled;
                if (stepDist > remaining)
                {
                    stepDist = remaining;
                }

                Vector3 prevPos = currentPos;
                Vector3 nextPos = prevPos + (lockedDirection * stepDist);
                traveled = traveled + stepDist;
                currentPos = nextPos;

                if (vfx != null)
                {
                    vfx.SetJavelinProjectile(currentPos, lockedDirection, true);
                }

                BossCombatHitHelper.ApplyOverlapCapsuleHit(
                    context, prevPos, nextPos, ProjectileHitRadius, prevPos,
                    _damage, _poiseDamage, _knockbackForce, _knockbackUpwardForce, true
                );

                if (currentPos.y <= floorStopY)
                {
                    break;
                }
            }

            yield return null;
        }

        if (vfx != null)
        {
            vfx.HideJavelin();
        }
    }

    private IEnumerator RunRecoveryPhase(BossContext context)
    {
        float recoveryDuration = Mathf.Max(MinRecoveryDuration, _recoveryDuration);
        float elapsed = 0f;

        while (elapsed < recoveryDuration)
        {
            elapsed = elapsed + Time.deltaTime;
            if (elapsed >= (recoveryDuration * InterruptibleRecoveryRatio))
            {
                context.SetInterruptibleRecovery(true);
            }

            yield return null;
        }

        context.SetInterruptibleRecovery(false);
    }

    private void SpawnThrowFlankMirrorIfEnabled(BossContext context)
    {
        if (_placesMirror == false)
        {
            return;
        }

        WardenMirrorManager mirrors = context.WardenMirrors;
        if (mirrors == null)
        {
            return;
        }

        Vector3 bossPos = context.BossTransform.position;
        Vector3 playerPos = bossPos + (context.BossTransform.forward * 12.0f);
        if (context.PlayerTransform != null)
        {
            playerPos = context.PlayerTransform.position;
        }

        mirrors.SpawnMirrorNearFlank(bossPos, playerPos, _nextFlankSign);
        _nextFlankSign = -_nextFlankSign;
    }

    private Vector3 ComputeJavelinHandWorldPosition(Transform bossTransform)
    {
        WardenVisualController visuals = bossTransform.GetComponent<WardenVisualController>();
        if (visuals != null && visuals.CurrentModelArchetype == WardenModelArchetype.SwordArray)
        {
            return bossTransform.TransformPoint(new Vector3(0.0f, 5.55f, 2.35f));
        }

        return bossTransform.TransformPoint(RaisedHandLocalOffset);
    }

    private Vector3 ComputePlayerTorsoPosition(BossContext context)
    {
        if (context.PlayerTransform != null)
        {
            return context.PlayerTransform.position + (Vector3.up * PlayerTorsoHeightOffset);
        }

        Vector3 forward = context.BossTransform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.001f)
        {
            forward = Vector3.forward;
        }
        else
        {
            forward = forward.normalized;
        }

        Vector3 fallbackPos = context.BossTransform.position + (forward * 14.0f);
        return new Vector3(fallbackPos.x, ResolveFloorY(context) + PlayerTorsoHeightOffset, fallbackPos.z);
    }

    private Vector3 ComputeThrowDirection(Transform bossTransform, Vector3 launchOrigin, Vector3 lockedTarget)
    {
        Vector3 delta = lockedTarget - launchOrigin;
        if (delta.sqrMagnitude > 0.001f)
        {
            return delta.normalized;
        }

        Vector3 forward = bossTransform.forward;
        if (forward.sqrMagnitude > 0.001f)
        {
            return forward.normalized;
        }

        return Vector3.forward;
    }

    private float ResolveFloorY(BossContext context)
    {
        if (context.WardenCombat != null)
        {
            return context.WardenCombat.ArenaFloorY;
        }

        return context.ArenaFloorY;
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
