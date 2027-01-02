using System.Collections;
using UnityEngine;

public class WardenJavelinThrowCommand : IBossCommand
{
    private const float MinAimDuration = 0.54f;
    private const float MaxAimDuration = 0.86f;
    private const float AimWindupScale = 0.62f;
    private const float ReleaseTellDuration = 0.22f;
    private const float ImpactBurstDuration = 0.20f;
    private const float MinRecoveryDuration = 0.72f;
    private const float InterruptibleRecoveryRatio = 0.50f;

    private const float AimTurnSpeedDeg = 420.0f;
    private const float AimLeadSeconds = 0.24f;
    private const float MaxLeadDistance = 3.40f;
    private const float DrawbackDepth = 1.35f;
    private const float ThrowSnapForward = 1.65f;
    private const float JavelinTipGlintForwardOffset = 1.85f;

    private const float ThrowSpeed = 92.0f;
    private const float MaxThrowDistance = 42.0f;
    private const float ProjectileHitRadius = 1.05f;
    private const float ImpactBurstRadius = 2.80f;
    private const float ImpactSplashDamageScale = 0.80f;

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
    private readonly Vector3[] _sightlinePoints = new Vector3[2];

    private Vector3 _smoothedPlayerVelXZ;
    private float _nextFlankSign;

    public float Radius { get { return _radius; } }
    public bool PlacesMirror { get { return _placesMirror; } }
    public BossAttackModifier Modifier { get { return _modifier; } }

    public WardenJavelinThrowCommand(
        float windupDuration, float recoveryDuration, float damage, float radius,
        float poiseDamage, float knockbackForce, float knockbackUpwardForce,
        bool placesMirror, BossAttackModifier modifier = BossAttackModifier.None)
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
        if (context == null || context.BossTransform == null) { yield break; }

        WardenCombatController combat = context.WardenCombat;
        WardenVisualController visuals = context.WardenVisuals;
        if (visuals != null) { visuals.TransitionToForm(WardenFormId.JavelinThrow); }

        float aimDuration = Mathf.Clamp((_windupDuration * AimWindupScale) * context.ActiveWindupMultiplier, MinAimDuration, MaxAimDuration);
        IEnumerator aimRoutine = RunAimWindupPhase(context, combat, aimDuration);
        while (aimRoutine.MoveNext() == true) { yield return aimRoutine.Current; }

        float floorY = ResolveFloorY(context);
        Vector3 launchOrigin = ComputeJavelinHandWorldPosition(context.BossTransform);
        Vector3 lockedTarget = ComputePredictedTorsoPosition(context, floorY);
        Vector3 lockedDirection = ComputeThrowDirection(context.BossTransform, launchOrigin, lockedTarget);
        Vector3 lockedImpactGround = ComputeRayFloorImpact(launchOrigin, lockedDirection, floorY);

        IEnumerator tellRoutine = RunReleaseTellPhase(context, combat, launchOrigin, lockedDirection, lockedImpactGround, floorY);
        while (tellRoutine.MoveNext() == true) { yield return tellRoutine.Current; }

        SpawnThrowFlankMirrorIfEnabled(context);

        IEnumerator flightRoutine = RunThrowFlightAndBurstPhase(context, combat, launchOrigin, lockedDirection, lockedImpactGround, floorY);
        while (flightRoutine.MoveNext() == true) { yield return flightRoutine.Current; }

        if (combat != null) { combat.ClearCommandRigOffset(); }
        if (visuals != null) { visuals.TransitionToForm(WardenFormId.Sentinel); }

        IEnumerator recoveryRoutine = RunRecoveryPhase(context);
        while (recoveryRoutine.MoveNext() == true) { yield return recoveryRoutine.Current; }
    }

    public void Cleanup(BossContext context)
    {
        if (context == null) { return; }
        context.SetInterruptibleRecovery(false);
        context.StopBossAudioLoop();
        if (context.WardenCombat != null) { context.WardenCombat.ClearCommandRigOffset(); context.WardenCombat.ResetCombatStateModifiers(); }
        if (context.WardenVfx != null) { context.WardenVfx.HideJavelin(); context.WardenVfx.HideLaser(); context.WardenVfx.HideSpearEffects(); }
        if (context.WardenVisuals != null) { context.WardenVisuals.TransitionToForm(WardenFormId.Sentinel); }
    }

    private IEnumerator RunAimWindupPhase(BossContext context, WardenCombatController combat, float aimDuration)
    {
        WardenAttackVfxPool vfx = context.WardenVfx;
        float floorY = ResolveFloorY(context);
        Vector3 startHandPos = ComputeJavelinHandWorldPosition(context.BossTransform);

        _smoothedPlayerVelXZ = Vector3.zero;
        Vector3 prevPlayerPos = Vector3.zero;
        bool hasPrevPlayer = false;
        if (context.PlayerTransform != null) { prevPlayerPos = context.PlayerTransform.position; hasPrevPlayer = true; }

        context.StartBossAudioLoop(CombatAudioCueId.BossFocusChargeLoop, startHandPos);
        context.UpdateBossAudioLoopPitch(0.92f);

        float elapsed = 0f;
        while (elapsed < aimDuration)
        {
            float dt = Time.deltaTime;
            elapsed = elapsed + dt;
            float progress = Mathf.Clamp01(elapsed / aimDuration);
            float smooth = progress * progress * (3.0f - (2.0f * progress));
            UpdateSmoothedPlayerVelocity(context, dt, ref prevPlayerPos, ref hasPrevPlayer);

            Vector3 predictedTorso = ComputePredictedTorsoPosition(context, floorY);
            if (combat != null)
            {
                combat.FaceTargetOnPlaza(predictedTorso, AimTurnSpeedDeg, dt);
                combat.SetCommandRigOffset(new Vector3(0f, 0.24f * smooth, -DrawbackDepth * smooth), Quaternion.Euler(-8.5f * smooth, 0f, 0f));
            }

            Vector3 handPos = ComputeJavelinHandWorldPosition(context.BossTransform);
            Vector3 aimDir = ComputeThrowDirection(context.BossTransform, handPos, predictedTorso);
            Vector3 impactGround = ComputeRayFloorImpact(handPos, aimDir, floorY);
            context.UpdateBossAudioLoopPosition(handPos);
            context.UpdateBossAudioLoopPitch(Mathf.Lerp(0.92f, 1.56f, progress));

            if (vfx != null)
            {
                float glintScale = Mathf.Lerp(0.32f, 0.85f, progress) + ((0.5f + (0.5f * Mathf.Sin(elapsed * 26.0f))) * 0.12f);
                vfx.SetJavelinGlint(handPos, glintScale, true);
                _sightlinePoints[0] = new Vector3(context.BossTransform.position.x, floorY + 0.12f, context.BossTransform.position.z);
                _sightlinePoints[1] = new Vector3(impactGround.x, floorY + 0.12f, impactGround.z);
                vfx.SetLaserTelegraphSegments(_sightlinePoints, 2, Mathf.Lerp(1.05f, 0.34f, progress), 0.35f + (progress * 0.45f));
                vfx.SetSweepKickTelegraph(impactGround, floorY, ImpactBurstRadius, progress * 0.82f, true);
            }
            yield return null;
        }
        context.StopBossAudioLoop();
    }

    private IEnumerator RunReleaseTellPhase(
        BossContext context, WardenCombatController combat,
        Vector3 launchOrigin, Vector3 lockedDirection, Vector3 lockedImpactGround, float floorY)
    {
        WardenAttackVfxPool vfx = context.WardenVfx;
        Vector3 tipGlintPos = launchOrigin + (lockedDirection * JavelinTipGlintForwardOffset);
        context.PlayAudioAt(CombatAudioCueId.BossFocusLockSnap, tipGlintPos);

        _sightlinePoints[0] = new Vector3(context.BossTransform.position.x, floorY + 0.12f, context.BossTransform.position.z);
        _sightlinePoints[1] = new Vector3(lockedImpactGround.x, floorY + 0.12f, lockedImpactGround.z);

        float elapsed = 0f;
        while (elapsed < ReleaseTellDuration)
        {
            elapsed = elapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / ReleaseTellDuration);
            float expandCurve = Mathf.Sin(progress * Mathf.PI);
            float flash = 0.5f + (0.5f * Mathf.Sin(elapsed * 78.0f));

            if (combat != null)
            {
                float jitter = Mathf.Sin(elapsed * 85.0f) * 0.08f;
                combat.SetCommandRigOffset(new Vector3(jitter, 0.24f, -DrawbackDepth), Quaternion.Euler(-8.5f, 0f, 0f));
            }

            if (vfx != null)
            {
                vfx.SetJavelinGlint(tipGlintPos, Mathf.Lerp(0.85f, 2.15f, expandCurve), true);
                vfx.SetLaserTelegraphSegments(_sightlinePoints, 2, 0.30f, 0.80f + (0.20f * flash));
                vfx.SetSweepKickTelegraph(lockedImpactGround, floorY, ImpactBurstRadius, 0.88f + (0.12f * flash), true);
            }

            yield return null;
        }

        if (vfx != null) { vfx.SetJavelinGlint(tipGlintPos, 0.1f, false); vfx.HideLaser(); vfx.SetSweepKickTelegraph(Vector3.zero, floorY, ImpactBurstRadius, 0f, false); }
    }

    private IEnumerator RunThrowFlightAndBurstPhase(
        BossContext context, WardenCombatController combat,
        Vector3 launchOrigin, Vector3 lockedDirection, Vector3 lockedImpactGround, float floorY)
    {
        WardenAttackVfxPool vfx = context.WardenVfx;
        BossCombatHitHelper.ClearHitTargets(context);
        context.PlayAudioAt(CombatAudioCueId.BossFocusBeamFire, launchOrigin);

        Vector3 currentPos = launchOrigin;
        Vector3 impactPos = lockedImpactGround;
        float traveled = 0f;
        float flightElapsed = 0f;
        bool impactedGround = false;

        if (vfx != null) { vfx.SetJavelinProjectile(currentPos, lockedDirection, true); }

        while (traveled < MaxThrowDistance)
        {
            float dt = Time.deltaTime;
            flightElapsed = flightElapsed + dt;
            UpdateThrowSnapOffset(combat, flightElapsed);

            float stepDist = ThrowSpeed * dt;
            if (stepDist > 0f)
            {
                float remaining = MaxThrowDistance - traveled;
                if (stepDist > remaining) { stepDist = remaining; }

                Vector3 prevPos = currentPos;
                Vector3 nextPos = prevPos + (lockedDirection * stepDist);
                traveled = traveled + stepDist;
                currentPos = nextPos;

                if (vfx != null) { vfx.SetJavelinProjectile(currentPos, lockedDirection, true); }

                BossCombatHitHelper.ApplyOverlapCapsuleHit(
                    context, prevPos, nextPos, ProjectileHitRadius, prevPos,
                    _damage, _poiseDamage, _knockbackForce, _knockbackUpwardForce, true
                );

                if (currentPos.y <= floorY + 0.15f)
                {
                    impactPos = new Vector3(currentPos.x, floorY, currentPos.z);
                    impactedGround = true;
                    break;
                }
            }

            yield return null;
        }

        if (vfx != null) { vfx.HideJavelin(); }
        if (impactedGround == false) { impactPos = lockedImpactGround; }

        // Prismatic floor impact shock-burst where the rail-javelin embeds!
        context.PlayAudioAt(CombatAudioCueId.BossOuterRingBurst, impactPos);
        Vector3 splashCenter = new Vector3(impactPos.x, floorY + 1.15f, impactPos.z);
        BossCombatHitHelper.ApplyOverlapSphereHit(context, splashCenter, ImpactBurstRadius, impactPos, _damage * ImpactSplashDamageScale, _poiseDamage * 0.70f, _knockbackForce * 0.85f, _knockbackUpwardForce, true);

        float burstElapsed = 0f;
        while (burstElapsed < ImpactBurstDuration)
        {
            burstElapsed = burstElapsed + Time.deltaTime;
            flightElapsed = flightElapsed + Time.deltaTime;
            UpdateThrowSnapOffset(combat, flightElapsed);
            float t = Mathf.Clamp01(burstElapsed / ImpactBurstDuration);
            if (vfx != null) { vfx.SetSweepKickWave(impactPos, floorY, Mathf.Lerp(0.75f, ImpactBurstRadius, t), 1.0f - (t * 0.85f), true); }
            yield return null;
        }
        if (vfx != null) { vfx.HideSpearEffects(); }
    }

    private void UpdateThrowSnapOffset(WardenCombatController combat, float flightElapsed)
    {
        if (combat == null) { return; }
        if (flightElapsed < 0.11f)
        {
            float u = Mathf.Clamp01(flightElapsed / 0.11f);
            float snapEase = 1.0f - ((1.0f - u) * (1.0f - u) * (1.0f - u));
            combat.SetCommandRigOffset(new Vector3(0f, Mathf.Lerp(0.24f, -0.15f, snapEase), Mathf.Lerp(-DrawbackDepth, ThrowSnapForward, snapEase)), Quaternion.Euler(Mathf.Lerp(-8.5f, 11.0f, snapEase), 0f, 0f));
            return;
        }
        float settleU = Mathf.Clamp01((flightElapsed - 0.11f) / 0.22f);
        float smooth = settleU * settleU * (3.0f - (2.0f * settleU));
        combat.SetCommandRigOffset(new Vector3(0f, Mathf.Lerp(-0.15f, 0f, smooth), Mathf.Lerp(ThrowSnapForward, 0f, smooth)), Quaternion.Euler(Mathf.Lerp(11.0f, 0f, smooth), 0f, 0f));
    }

    private IEnumerator RunRecoveryPhase(BossContext context)
    {
        float recoveryDuration = Mathf.Max(MinRecoveryDuration, _recoveryDuration * 0.85f);
        float elapsed = 0f;
        while (elapsed < recoveryDuration)
        {
            elapsed = elapsed + Time.deltaTime;
            if (elapsed >= (recoveryDuration * InterruptibleRecoveryRatio)) { context.SetInterruptibleRecovery(true); }
            yield return null;
        }
        context.SetInterruptibleRecovery(false);
    }

    private void UpdateSmoothedPlayerVelocity(BossContext context, float dt, ref Vector3 prevPlayerPos, ref bool hasPrevPlayer)
    {
        if (context.PlayerTransform == null || dt <= 0.0001f) { return; }
        Vector3 current = context.PlayerTransform.position;
        if (hasPrevPlayer == true)
        {
            Vector3 instVel = (current - prevPlayerPos) / dt;
            instVel.y = 0f;
            float mag = instVel.magnitude;
            if (mag > 12.0f) { instVel = (instVel / mag) * 12.0f; }
            _smoothedPlayerVelXZ = Vector3.Lerp(_smoothedPlayerVelXZ, instVel, Mathf.Clamp01(dt * 12.0f));
        }
        prevPlayerPos = current;
        hasPrevPlayer = true;
    }

    private Vector3 ComputePredictedTorsoPosition(BossContext context, float floorY)
    {
        if (context.PlayerTransform != null)
        {
            Vector3 p = context.PlayerTransform.position;
            Vector3 lead = _smoothedPlayerVelXZ * AimLeadSeconds;
            lead.y = 0f;
            float leadMag = lead.magnitude;
            if (leadMag > MaxLeadDistance && leadMag > 0.001f) { lead = (lead / leadMag) * MaxLeadDistance; }
            float torsoY = Mathf.Max(floorY + 1.05f, p.y + 0.05f);
            return new Vector3(p.x + lead.x, torsoY, p.z + lead.z);
        }

        Vector3 forward = context.BossTransform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.001f) { forward = Vector3.forward; }
        else { forward = forward.normalized; }
        Vector3 fallback = context.BossTransform.position + (forward * 14.0f);
        return new Vector3(fallback.x, floorY + 1.15f, fallback.z);
    }

    private Vector3 ComputeRayFloorImpact(Vector3 launchOrigin, Vector3 dir, float floorY)
    {
        float dist = 16.0f;
        if (dir.y < -0.02f)
        {
            dist = Mathf.Clamp((floorY - launchOrigin.y) / dir.y, 2.0f, MaxThrowDistance);
        }
        Vector3 hit = launchOrigin + (dir * dist);
        return new Vector3(hit.x, floorY, hit.z);
    }

    private void SpawnThrowFlankMirrorIfEnabled(BossContext context)
    {
        if (_placesMirror == false || context.WardenMirrors == null) { return; }
        Vector3 bossPos = context.BossTransform.position;
        Vector3 playerPos = bossPos + (context.BossTransform.forward * 12.0f);
        if (context.PlayerTransform != null) { playerPos = context.PlayerTransform.position; }
        context.WardenMirrors.SpawnMirrorNearFlank(bossPos, playerPos, _nextFlankSign);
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

    private Vector3 ComputeThrowDirection(Transform bossTransform, Vector3 launchOrigin, Vector3 lockedTarget)
    {
        Vector3 delta = lockedTarget - launchOrigin;
        if (delta.sqrMagnitude > 0.001f) { return delta.normalized; }
        Vector3 forward = bossTransform.forward;
        if (forward.sqrMagnitude > 0.001f) { return forward.normalized; }
        return Vector3.forward;
    }

    private float ResolveFloorY(BossContext context)
    {
        if (context.WardenCombat != null) { return context.WardenCombat.ArenaFloorY; }
        return context.ArenaFloorY;
    }

    private float ClampNonNegative(float value)
    {
        if (value < 0f) { return 0f; }
        return value;
    }
}
