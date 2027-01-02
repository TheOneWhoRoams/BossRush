using System.Collections;
using UnityEngine;

public class WardenCavalryChargeCommand : IBossCommand
{
    private const float MinWindupDuration = 0.85f;
    private const float WindupTrackRatio = 0.65f;
    private const float LaneLength = 24.0f;
    private const float LaneWidth = 4.6f;
    private const float ChargeSpeed = 54.0f;
    private const float PlazaEdgeMargin = 2.4f;
    private const float TrampleHitRadius = 2.4f;
    private const float CleaveTriggerPlayerDistance = 7.5f;
    private const float CleaveTriggerLaneRatio = 0.45f;
    private const float DefaultCleaveRadius = 5.6f;
    private const float CleaveActiveHitDuration = 0.14f;
    private const float CleaveVisualDuration = 0.22f;
    private const float DecelerationDuration = 0.26f;
    private const float MinRecoveryDuration = 0.50f;

    private readonly float _windupDuration;
    private readonly float _recoveryDuration;
    private readonly float _damage;
    private readonly float _radius;
    private readonly float _poiseDamage;
    private readonly float _knockbackForce;
    private readonly float _knockbackUpwardForce;
    private readonly bool _placesMirror;
    private readonly BossAttackModifier _modifier;

    public bool PlacesMirror { get { return _placesMirror; } }
    public BossAttackModifier Modifier { get { return _modifier; } }

    public WardenCavalryChargeCommand(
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
    }

    public IEnumerator Execute(BossContext context)
    {
        if (context == null || context.BossTransform == null || context.WardenCombat == null) { yield break; }

        WardenCombatController wardenCombat = context.WardenCombat;
        WardenVisualController visuals = context.WardenVisuals;
        WardenMirrorManager mirrors = context.WardenMirrors;
        WardenAttackVfxPool vfx = context.WardenVfx;
        Transform bossTransform = context.BossTransform;

        if (visuals != null) { visuals.TransitionToForm(WardenFormId.Cavalry); }
        context.PlayAudioAt(CombatAudioCueId.BossVineCoilTelegraph, bossTransform.position);

        float windup = Mathf.Max(MinWindupDuration, _windupDuration * context.ActiveWindupMultiplier);
        float trackEndTime = windup * WindupTrackRatio;
        float floorY = wardenCombat.ArenaFloorY;
        Vector3 startPos = new Vector3(bossTransform.position.x, floorY, bossTransform.position.z);
        Vector3 chargeDir = ComputeDirectionToPlayer(bossTransform, context.PlayerTransform);

        bool laneLocked = false;
        float windupElapsed = 0f;
        while (windupElapsed < windup)
        {
            float dt = Time.deltaTime;
            windupElapsed = windupElapsed + dt;
            float progress = Mathf.Clamp01(windupElapsed / windup);
            float pulse01 = progress * 0.45f;

            if (windupElapsed < trackEndTime)
            {
                if (context.PlayerTransform != null) { wardenCombat.FaceTargetOnPlaza(context.PlayerTransform.position, 360f, dt); }
                chargeDir = ResolveFlatForward(bossTransform.forward, chargeDir);
            }
            else
            {
                if (laneLocked == false)
                {
                    laneLocked = true;
                    chargeDir = ComputeDirectionToPlayer(bossTransform, context.PlayerTransform);
                    context.PlayAudioAt(CombatAudioCueId.BossFocusLockSnap, bossTransform.position);
                }

                wardenCombat.FaceTargetOnPlaza(startPos + (chargeDir * LaneLength), 720f, dt);
                float lockT = Mathf.Clamp01((windupElapsed - trackEndTime) / Mathf.Max(0.05f, windup - trackEndTime));
                float coil = lockT * lockT * (3.0f - (2.0f * lockT));
                wardenCombat.SetCommandRigOffset(new Vector3(0f, 0.16f * coil, -1.05f * coil), Quaternion.Euler(-8.0f * coil, 0f, 0f));
                pulse01 = 0.65f + (0.35f * Mathf.Abs(Mathf.Sin(lockT * Mathf.PI * 3.0f)));
            }

            if (vfx != null) { vfx.SetCavalryLaneTelegraph(startPos, chargeDir, LaneLength, LaneWidth, floorY, pulse01, true); }
            yield return null;
        }

        if (laneLocked == false) { chargeDir = ComputeDirectionToPlayer(bossTransform, context.PlayerTransform); }

        // High-speed gallop charge along locked lane, clamped cleanly inside plaza rim
        float maxStraightDist = ComputeMaxStraightChargeDistance(wardenCombat, startPos, chargeDir, PlazaEdgeMargin);
        float plannedDistance = Mathf.Max(2.0f, Mathf.Min(LaneLength, maxStraightDist));
        float cleaveRadius = DefaultCleaveRadius;
        if (_radius > DefaultCleaveRadius) { cleaveRadius = _radius; }

        BossCombatHitHelper.ClearHitTargets(context);
        context.PlayAudioAt(CombatAudioCueId.BossRootSweepWhoosh, bossTransform.position);
        context.PlayAudioAt(CombatAudioCueId.BossFocusBeamFire, bossTransform.position);
        wardenCombat.SetCommandRigOffset(new Vector3(0f, -0.18f, 0.55f), Quaternion.Euler(12.0f, 0f, 0f));

        float travelled = 0f;
        float chargeElapsed = 0f;
        bool cleaveTriggered = false;
        float cleaveElapsed = 0f;
        bool mirrorSpawned = false;
        Vector3 currentPos = startPos;

        while (travelled < plannedDistance)
        {
            float dt = Time.deltaTime;
            chargeElapsed = chargeElapsed + dt;

            float step = ChargeSpeed * dt;
            if (travelled + step > plannedDistance) { step = plannedDistance - travelled; }

            Vector3 prevPos = currentPos;
            Vector3 nextPos = wardenCombat.ClampToPlaza(currentPos + (chargeDir * step), PlazaEdgeMargin);
            float actualStep = Vector3.Distance(new Vector3(prevPos.x, 0f, prevPos.z), new Vector3(nextPos.x, 0f, nextPos.z));
            currentPos = nextPos;
            bossTransform.position = currentPos;
            wardenCombat.FaceTargetOnPlaza(currentPos + (chargeDir * 10.0f), 720f, dt);
            travelled = travelled + Mathf.Max(actualStep, step * 0.25f);

            UpdateChargeLaneFade(vfx, startPos, chargeDir, floorY, chargeElapsed);
            ApplyTrampleHit(context, prevPos, currentPos);

            if (_placesMirror == true && mirrorSpawned == false && travelled >= plannedDistance * 0.50f)
            {
                mirrorSpawned = true;
                SpawnChargeFlankMirror(mirrors, currentPos, chargeDir, context.PlayerTransform);
            }

            if (cleaveTriggered == false && ShouldTriggerCleave(currentPos, context.PlayerTransform, travelled, plannedDistance) == true)
            {
                cleaveTriggered = true;
                cleaveElapsed = 0f;
                context.PlayAudioAt(CombatAudioCueId.BossVineWhip, currentPos);
            }

            if (cleaveTriggered == true && cleaveElapsed < CleaveVisualDuration)
            {
                cleaveElapsed = cleaveElapsed + dt;
                UpdateGuandaoCleave(context, vfx, currentPos, chargeDir, cleaveRadius, cleaveElapsed);
            }

            if (actualStep < 0.001f && step > 0.02f) { break; }
            yield return null;
        }

        if (_placesMirror == true && mirrorSpawned == false)
        {
            mirrorSpawned = true;
            SpawnChargeFlankMirror(mirrors, currentPos, chargeDir, context.PlayerTransform);
        }

        if (cleaveTriggered == false)
        {
            cleaveTriggered = true;
            cleaveElapsed = 0f;
            context.PlayAudioAt(CombatAudioCueId.BossVineWhip, currentPos);
        }

        // Deceleration & smooth dismount back to Sentinel
        float decelElapsed = 0f;
        bool dismounted = false;
        while (decelElapsed < DecelerationDuration)
        {
            float dt = Time.deltaTime;
            decelElapsed = decelElapsed + dt;
            float decelT = Mathf.Clamp01(decelElapsed / DecelerationDuration);
            float currentSpeed = Mathf.Lerp(ChargeSpeed * 0.34f, 0f, decelT);
            wardenCombat.SetCommandRigOffset(
                new Vector3(0f, Mathf.Lerp(-0.18f, 0f, decelT), Mathf.Lerp(0.55f, 0f, decelT)),
                Quaternion.Euler(Mathf.Lerp(-7.0f, 0f, decelT), 0f, 0f)
            );

            if (currentSpeed > 0.05f)
            {
                currentPos = wardenCombat.ClampToPlaza(currentPos + (chargeDir * (currentSpeed * dt)), PlazaEdgeMargin);
                bossTransform.position = currentPos;
            }

            if (cleaveElapsed < CleaveVisualDuration)
            {
                cleaveElapsed = cleaveElapsed + dt;
                UpdateGuandaoCleave(context, vfx, currentPos, chargeDir, cleaveRadius, cleaveElapsed);
            }
            else if (vfx != null)
            {
                vfx.HideCavalry();
            }

            if (dismounted == false && decelT >= 0.45f)
            {
                dismounted = true;
                if (visuals != null) { visuals.TransitionToForm(WardenFormId.Sentinel); }
            }

            yield return null;
        }

        wardenCombat.ClearCommandRigOffset();
        if (vfx != null) { vfx.HideCavalry(); }
        if (dismounted == false && visuals != null) { visuals.TransitionToForm(WardenFormId.Sentinel); }

        // Recovery with interruptible second half
        float totalRecovery = Mathf.Max(MinRecoveryDuration, _recoveryDuration);
        float halfRecovery = totalRecovery * 0.50f;
        float recElapsed = 0f;
        while (recElapsed < totalRecovery)
        {
            float dt = Time.deltaTime;
            recElapsed = recElapsed + dt;
            if (recElapsed >= halfRecovery && context.IsInInterruptibleRecovery == false)
            {
                context.SetInterruptibleRecovery(true);
            }

            if (context.PlayerTransform != null)
            {
                wardenCombat.FaceTargetOnPlaza(context.PlayerTransform.position, 140f, dt);
            }

            yield return null;
        }

        context.SetInterruptibleRecovery(false);
    }

    public void Cleanup(BossContext context)
    {
        if (context == null) { return; }
        context.SetInterruptibleRecovery(false);
        context.StopBossAudioLoop();
        if (context.WardenCombat != null) { context.WardenCombat.ClearCommandRigOffset(); context.WardenCombat.ResetCombatStateModifiers(); }
        if (context.WardenVfx != null) { context.WardenVfx.HideCavalry(); }
        if (context.WardenVisuals != null) { context.WardenVisuals.TransitionToForm(WardenFormId.Sentinel); }
    }

    private void ApplyTrampleHit(BossContext context, Vector3 prevPos, Vector3 currentPos)
    {
        Vector3 p0 = prevPos + (Vector3.up * 1.45f);
        Vector3 p1 = currentPos + (Vector3.up * 1.45f);
        BossCombatHitHelper.ApplyOverlapCapsuleHit(
            context, p0, p1, TrampleHitRadius, currentPos,
            _damage * 0.85f, _poiseDamage * 0.85f, _knockbackForce, _knockbackUpwardForce, true
        );
    }

    private void UpdateChargeLaneFade(
        WardenAttackVfxPool vfx, Vector3 startPos, Vector3 chargeDir, float floorY, float chargeElapsed)
    {
        if (vfx == null) { return; }
        if (chargeElapsed < 0.18f)
        {
            float laneFade = 1.0f - (chargeElapsed / 0.18f);
            vfx.SetCavalryLaneTelegraph(startPos, chargeDir, LaneLength, LaneWidth, floorY, laneFade * 0.45f, true);
        }
        else
        {
            vfx.SetCavalryLaneTelegraph(startPos, chargeDir, LaneLength, LaneWidth, floorY, 0f, false);
        }
    }

    private void UpdateGuandaoCleave(
        BossContext context, WardenAttackVfxPool vfx, Vector3 bossPos, Vector3 chargeDir, float cleaveRadius, float cleaveElapsed)
    {
        float t = Mathf.Clamp01(cleaveElapsed / CleaveVisualDuration);
        float sweepAngleDeg = Mathf.Lerp(52f, -26f, t);
        Vector3 cleaveForward = ResolveFlatForward(Quaternion.Euler(0f, sweepAngleDeg, 0f) * chargeDir, chargeDir);

        if (vfx != null)
        {
            vfx.SetCavalryCleaveArc(bossPos, cleaveForward, cleaveRadius, 1.0f - (t * t), true);
        }

        if (cleaveElapsed <= CleaveActiveHitDuration)
        {
            Vector3 boxCenter = bossPos + (cleaveForward * (cleaveRadius * 0.52f)) + (Vector3.up * 1.35f);
            Vector3 halfExtents = new Vector3(cleaveRadius * 0.72f, 1.45f, cleaveRadius * 0.50f);
            Quaternion orientation = Quaternion.LookRotation(cleaveForward, Vector3.up);
            BossCombatHitHelper.ApplyOverlapBoxHit(
                context, boxCenter, halfExtents, orientation, bossPos,
                _damage, _poiseDamage, _knockbackForce, _knockbackUpwardForce, true
            );
        }
    }

    private void SpawnChargeFlankMirror(
        WardenMirrorManager mirrors, Vector3 bossPos, Vector3 chargeDir, Transform playerTransform)
    {
        if (mirrors == null) { return; }

        Vector3 targetRefPos = bossPos + (chargeDir * 8.0f);
        float sideSign = 1.0f;
        if (playerTransform != null)
        {
            targetRefPos = playerTransform.position;
            Vector3 right = new Vector3(chargeDir.z, 0f, -chargeDir.x);
            Vector3 toPlayer = playerTransform.position - bossPos;
            toPlayer.y = 0f;
            if (Vector3.Dot(right, toPlayer) < 0f) { sideSign = -1.0f; }
        }

        mirrors.SpawnMirrorNearFlank(bossPos, targetRefPos, sideSign);
    }

    private bool ShouldTriggerCleave(Vector3 bossPos, Transform playerTransform, float travelled, float plannedDistance)
    {
        if (travelled >= plannedDistance * CleaveTriggerLaneRatio) { return true; }
        if (playerTransform != null)
        {
            Vector3 diff = playerTransform.position - bossPos;
            diff.y = 0f;
            if (diff.sqrMagnitude <= CleaveTriggerPlayerDistance * CleaveTriggerPlayerDistance) { return true; }
        }

        return false;
    }

    private float ComputeMaxStraightChargeDistance(
        WardenCombatController wardenCombat, Vector3 startPos, Vector3 chargeDir, float margin)
    {
        Vector3 center = wardenCombat.ArenaCenterWorld;
        float maxRadius = Mathf.Max(2.0f, wardenCombat.PlazaSafeRadius - margin);
        float ox = startPos.x - center.x;
        float oz = startPos.z - center.z;
        float a = (chargeDir.x * chargeDir.x) + (chargeDir.z * chargeDir.z);
        if (a < 0.0001f) { return 0f; }

        float b = 2.0f * ((ox * chargeDir.x) + (oz * chargeDir.z));
        float c = ((ox * ox) + (oz * oz)) - (maxRadius * maxRadius);
        float discriminant = (b * b) - (4.0f * a * c);
        if (discriminant <= 0f) { return 0f; }

        float tFar = (-b + Mathf.Sqrt(discriminant)) / (2.0f * a);
        if (tFar < 0f) { return 0f; }
        return tFar;
    }

    private Vector3 ComputeDirectionToPlayer(Transform bossTransform, Transform playerTransform)
    {
        if (playerTransform != null)
        {
            Vector3 toPlayer = playerTransform.position - bossTransform.position;
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude > 0.001f) { return toPlayer.normalized; }
        }

        return ResolveFlatForward(bossTransform.forward, Vector3.forward);
    }

    private Vector3 ResolveFlatForward(Vector3 candidate, Vector3 fallback)
    {
        Vector3 flat = new Vector3(candidate.x, 0f, candidate.z);
        if (flat.sqrMagnitude > 0.001f) { return flat.normalized; }
        return fallback;
    }

    private float ClampNonNegative(float value)
    {
        if (value < 0f) { return 0f; }
        return value;
    }
}
