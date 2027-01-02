using System.Collections;
using UnityEngine;

public class WardenReflectedLaserCommand : IBossCommand
{
    private const int BouncePointCapacity = 12;

    private const float MinWindupDuration = 0.65f;
    private const float MaxWindupDuration = 1.35f;
    private const float WindupTimeScale = 0.73f;
    private const float MirrorTracePhaseRatio = 0.12f;
    private const float LockSnapLeadDuration = 0.16f;
    private const float ActiveBeamDuration = 1.35f;
    private const float BeamPulseInterval = 0.36f;
    private const float MinRecoveryDuration = 0.95f;
    private const float InterruptibleRecoveryRatio = 0.50f;

    private const float BeamHeightAboveFloor = 1.35f;
    private const float BossOriginForwardOffset = 0.85f;
    private const float FaceTurnSpeedDeg = 360.0f;
    private const float FallbackBeamLength = 46.0f;

    private const float BeamVisualRadius = 1.15f;
    private const float BeamHitRadius = 1.15f;
    private const float CorridorWidth = 2.30f;
    private const float PointBlankDischargeRadius = 3.60f;

    private readonly float _windupDuration;
    private readonly float _recoveryDuration;
    private readonly float _damage;
    private readonly float _radius;
    private readonly float _poiseDamage;
    private readonly float _knockbackForce;
    private readonly float _knockbackUpwardForce;
    private readonly bool _placesMirror;
    private readonly BossAttackModifier _modifier;

    private readonly Vector3[] _bouncePoints;
    private Vector3 _guaranteedSafePocket;
    private float _nextFlankSign;

    public float Radius { get { return _radius; } }
    public bool PlacesMirror { get { return _placesMirror; } }
    public BossAttackModifier Modifier { get { return _modifier; } }
    public Vector3 GuaranteedSafePocket { get { return _guaranteedSafePocket; } }

    public WardenReflectedLaserCommand(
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

        _bouncePoints = new Vector3[BouncePointCapacity];
        _nextFlankSign = 1.0f;
    }

    public IEnumerator Execute(BossContext context)
    {
        if (context == null || context.BossTransform == null) { yield break; }
        if (context.WardenVisuals != null) { context.WardenVisuals.TransitionToForm(WardenFormId.Sentinel); }

        Vector3 bossPos = context.BossTransform.position;
        Vector3 playerPos = ResolvePlayerPosition(context, bossPos);
        float beamHeightY = ResolveFloorY(context) + BeamHeightAboveFloor;

        PlaceOptionalPersistentMirror(context, bossPos, playerPos);
        int pointCount = BuildFragileStarWeb(context, bossPos, playerPos, beamHeightY);
        if (pointCount < 2) { yield break; }

        IEnumerator windupRoutine = RunWindupPhase(context, pointCount);
        while (windupRoutine.MoveNext() == true) { yield return windupRoutine.Current; }

        IEnumerator beamRoutine = RunPersistentKamehamehaPhase(context, pointCount);
        while (beamRoutine.MoveNext() == true) { yield return beamRoutine.Current; }

        ShatterFragileMirrorsIfPresent(context, true);

        IEnumerator recoveryRoutine = RunRecoveryPhase(context);
        while (recoveryRoutine.MoveNext() == true) { yield return recoveryRoutine.Current; }
    }

    public void Cleanup(BossContext context)
    {
        if (context == null) { return; }

        context.SetInterruptibleRecovery(false);
        context.StopBossAudioLoop();
        if (context.WardenCombat != null) { context.WardenCombat.ResetCombatStateModifiers(); }
        if (context.WardenVfx != null) { context.WardenVfx.HideLaser(); context.WardenVfx.HideSpearEffects(); }
        ShatterFragileMirrorsIfPresent(context, false);
        if (context.WardenVisuals != null) { context.WardenVisuals.TransitionToForm(WardenFormId.Sentinel); }
    }

    private void PlaceOptionalPersistentMirror(BossContext context, Vector3 bossPos, Vector3 playerPos)
    {
        if (_placesMirror == false || context.WardenMirrors == null)
        {
            return;
        }

        if (context.WardenMirrors.ActiveCombatMirrorCount < WardenMirrorManager.MaxCombatMirrors)
        {
            context.WardenMirrors.SpawnMirrorNearFlank(bossPos, playerPos, _nextFlankSign);
            _nextFlankSign = -_nextFlankSign;
        }
    }

    private int BuildFragileStarWeb(BossContext context, Vector3 bossPos, Vector3 playerPos, float beamHeightY)
    {
        WardenMirrorManager mirrors = context.WardenMirrors;
        int pointCount = 0;

        if (mirrors != null)
        {
            pointCount = mirrors.BuildCombinedLaserWeb(
                bossPos,
                playerPos,
                beamHeightY,
                BeamHitRadius,
                _bouncePoints,
                out _guaranteedSafePocket
            );
        }

        if (pointCount < 2)
        {
            Vector3 dir = ResolveFallbackDirection(context.BossTransform, bossPos, playerPos);
            _bouncePoints[0] = new Vector3(bossPos.x, beamHeightY, bossPos.z);
            _bouncePoints[1] = _bouncePoints[0] + (dir * FallbackBeamLength);
            pointCount = 2;
        }

        if (pointCount >= 2)
        {
            Vector3 toFirst = _bouncePoints[1] - _bouncePoints[0];
            toFirst.y = 0f;
            if (toFirst.sqrMagnitude > 1.5f)
            {
                _bouncePoints[0] = _bouncePoints[0] + (toFirst.normalized * BossOriginForwardOffset);
            }
        }

        return pointCount;
    }

    private IEnumerator RunWindupPhase(BossContext context, int pointCount)
    {
        float effectiveWindup = (_windupDuration * WindupTimeScale) * context.ActiveWindupMultiplier;
        if (effectiveWindup < MinWindupDuration)
        {
            effectiveWindup = MinWindupDuration;
        }
        else if (effectiveWindup > MaxWindupDuration)
        {
            effectiveWindup = MaxWindupDuration;
        }

        WardenCombatController wardenCombat = context.WardenCombat;
        WardenAttackVfxPool vfx = context.WardenVfx;
        WardenFragileMirrorSet fragile = null;
        if (context.WardenMirrors != null) { fragile = context.WardenMirrors.FragileMirrors; }

        Vector3 origin = _bouncePoints[0];
        Vector3 firstTarget = _bouncePoints[1];
        context.PlayAudioAt(CombatAudioCueId.BossBloomCastAlert, origin);
        context.StartBossAudioLoop(CombatAudioCueId.BossFocusChargeLoop, origin);
        context.UpdateBossAudioLoopPitch(0.82f);

        float traceDuration = effectiveWindup * MirrorTracePhaseRatio;
        float elapsed = 0f;
        bool hasPlayedLockSnap = false;

        while (elapsed < effectiveWindup)
        {
            float dt = Time.deltaTime;
            elapsed = elapsed + dt;
            float progress = Mathf.Clamp01(elapsed / effectiveWindup);
            float timeRemaining = effectiveWindup - elapsed;

            if (wardenCombat != null)
            {
                wardenCombat.FaceTargetOnPlaza(firstTarget, FaceTurnSpeedDeg, dt);
            }

            context.UpdateBossAudioLoopPosition(origin);
            context.UpdateBossAudioLoopPitch(Mathf.Lerp(0.82f, 1.58f, progress));

            float traceT = Mathf.Clamp01(elapsed / Mathf.Max(0.08f, traceDuration));
            if (fragile != null)
            {
                fragile.SetRevealProgress(traceT);
            }

            int visiblePoints = pointCount;
            if (traceT < 1.0f)
            {
                visiblePoints = Mathf.Clamp(2 + Mathf.FloorToInt(traceT * (pointCount - 2)), 2, pointCount);
            }

            float flicker = 0.5f + (0.5f * Mathf.Sin(elapsed * 28.0f));
            float width = Mathf.Lerp(CorridorWidth * 0.82f, CorridorWidth, Mathf.Clamp01(progress * 2.2f));
            float pulse01 = Mathf.Clamp01((progress * 0.72f) + (flicker * 0.10f));

            if (timeRemaining <= LockSnapLeadDuration)
            {
                if (hasPlayedLockSnap == false)
                {
                    hasPlayedLockSnap = true;
                    context.StopBossAudioLoop();
                    context.PlayAudioAt(CombatAudioCueId.BossFocusLockSnap, origin);
                }

                float snapFlash = 0.5f + (0.5f * Mathf.Sin(elapsed * 78.0f));
                width = CorridorWidth;
                pulse01 = Mathf.Clamp01(0.76f + (0.24f * snapFlash));
            }

            if (vfx != null)
            {
                vfx.SetLaserTelegraphSegments(_bouncePoints, visiblePoints, width, pulse01);
                vfx.SetSweepKickTelegraph(context.BossTransform.position, ResolveFloorY(context), PointBlankDischargeRadius, progress, true);
            }

            yield return null;
        }

        if (vfx != null) { vfx.SetSweepKickTelegraph(Vector3.zero, ResolveFloorY(context), PointBlankDischargeRadius, 0f, false); }

        context.StopBossAudioLoop();
        if (hasPlayedLockSnap == false)
        {
            context.PlayAudioAt(CombatAudioCueId.BossFocusLockSnap, origin);
        }
    }

    private IEnumerator RunPersistentKamehamehaPhase(BossContext context, int pointCount)
    {
        WardenAttackVfxPool vfx = context.WardenVfx;
        if (vfx != null) { vfx.HideLaser(); }

        context.PlayAudioAt(CombatAudioCueId.BossFocusBeamFire, _bouncePoints[0]);
        context.PlayAudioAt(CombatAudioCueId.BossOuterRingBurst, _bouncePoints[1]);
        context.StartBossAudioLoop(CombatAudioCueId.BossFocusChasingLoop, _bouncePoints[0]);

        float elapsed = 0f;
        float nextPulseTime = 0f;
        float pulseDamage = _damage * 0.62f;
        float pulsePoise = _poiseDamage * 0.48f;

        while (elapsed < ActiveBeamDuration)
        {
            elapsed = elapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / ActiveBeamDuration);

            // Roaring Kamehameha width shimmer + crisp taper-off on final 15%
            float shimmer = 1.0f + (Mathf.Sin(elapsed * 42.0f) * 0.08f);
            float endScale = 1.0f;
            if (progress > 0.85f)
            {
                float fadeU = Mathf.Clamp01((progress - 0.85f) / 0.15f);
                endScale = Mathf.Lerp(1.0f, 0.14f, fadeU);
            }

            if (vfx != null)
            {
                vfx.SetLaserBeamSegments(_bouncePoints, pointCount, BeamVisualRadius * shimmer * endScale);
                vfx.SetLaserTelegraphSegments(_bouncePoints, pointCount, CorridorWidth, 0.92f * endScale);
                vfx.SetSweepKickWave(context.BossTransform.position, ResolveFloorY(context), PointBlankDischargeRadius * shimmer, 0.95f * endScale, true);
            }

            // Multi-pulse hit ticks (every 0.36s > 0.30s roll i-frames) -> cannot i-frame inside a roaring beam!
            if (elapsed >= nextPulseTime && progress < 0.88f)
            {
                nextPulseTime = nextPulseTime + BeamPulseInterval;
                BossCombatHitHelper.ClearHitTargets(context);
                ApplyBeamSegmentHits(context, pointCount, pulseDamage, pulsePoise);
            }

            yield return null;
        }

        context.StopBossAudioLoop();
        if (vfx != null) { vfx.HideLaser(); vfx.HideSpearEffects(); }
    }

    private void ApplyBeamSegmentHits(BossContext context, int pointCount, float hitDamage, float hitPoise)
    {
        Vector3 bossCore = new Vector3(context.BossTransform.position.x, ResolveFloorY(context) + BeamHeightAboveFloor, context.BossTransform.position.z);
        BossCombatHitHelper.ApplyOverlapSphereHit(context, bossCore, PointBlankDischargeRadius, bossCore, hitDamage, hitPoise, _knockbackForce, _knockbackUpwardForce, true);

        for (int i = 0; i < pointCount - 1; i++)
        {
            Vector3 segStart = _bouncePoints[i];
            Vector3 segEnd = _bouncePoints[i + 1];
            BossCombatHitHelper.ApplyOverlapCapsuleHit(context, segStart, segEnd, BeamHitRadius, (segStart + segEnd) * 0.5f, hitDamage, hitPoise, _knockbackForce, _knockbackUpwardForce, true);
        }
    }

    private void ShatterFragileMirrorsIfPresent(BossContext context, bool playSound)
    {
        if (context == null || context.WardenMirrors == null || context.WardenMirrors.FragileMirrors == null) { return; }
        if (context.WardenMirrors.FragileMirrors.IsActive == true)
        {
            context.WardenMirrors.FragileMirrors.ShatterAll();
            if (playSound == true) { context.PlayAudioAt(CombatAudioCueId.BossCoreBounce, context.BossTransform.position); }
        }
    }

    private IEnumerator RunRecoveryPhase(BossContext context)
    {
        float recoveryDuration = _recoveryDuration;
        if (recoveryDuration < MinRecoveryDuration) { recoveryDuration = MinRecoveryDuration; }
        float elapsed = 0f;
        while (elapsed < recoveryDuration)
        {
            elapsed = elapsed + Time.deltaTime;
            if (elapsed >= (recoveryDuration * InterruptibleRecoveryRatio)) { context.SetInterruptibleRecovery(true); }
            yield return null;
        }
        context.SetInterruptibleRecovery(false);
    }

    private Vector3 ResolvePlayerPosition(BossContext context, Vector3 bossPos)
    {
        if (context.PlayerTransform != null) { return context.PlayerTransform.position; }
        Vector3 forward = context.BossTransform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.001f) { forward = Vector3.forward; }
        else { forward = forward.normalized; }
        return bossPos + (forward * 10.0f);
    }

    private Vector3 ResolveFallbackDirection(Transform bossTransform, Vector3 bossPos, Vector3 playerPos)
    {
        Vector3 toPlayer = playerPos - bossPos;
        toPlayer.y = 0f;
        if (toPlayer.sqrMagnitude > 0.001f) { return toPlayer.normalized; }
        Vector3 forward = bossTransform.forward;
        forward.y = 0f;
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
