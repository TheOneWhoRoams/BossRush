using System.Collections;
using UnityEngine;

public class WardenTwinSwordCrossCommand : IBossCommand
{
    private const float MaxEngageDuration = 0.38f;
    private const float EngageStopDistance = 5.40f;
    private const float EngageGlideSpeed = 9.50f;

    private const float BaseLeftWindupDuration = 0.42f;
    private const float RightFollowupWindupDuration = 0.22f;
    private const float CrossRollCatchDelayDuration = 0.54f;
    private const float CrossLockSnapLead = 0.16f;
    private const float CrossStopTrackLead = 0.12f;

    private const float SingleSlashDuration = 0.16f;
    private const float CrossSlashDuration = 0.20f;
    private const float MinRecoveryDuration = 0.82f;
    private const float InterruptibleRecoveryRatio = 0.50f;

    private const float SingleLungeSpeed = 13.0f;
    private const float DelayCreepSpeed = 4.6f;
    private const float CrossLungeSpeed = 15.0f;

    private const float SingleBladeReach = 4.65f;
    private const float CrossBladeReach = 5.35f;
    private const float SingleBladeHitRadius = 0.95f;
    private const float CrossBladeHitRadius = 1.08f;
    private const float BladeHitHeight = 1.45f;

    private const float SingleDamageScale = 0.85f;
    private const float SinglePoiseScale = 0.72f;
    private const float SingleKnockbackScale = 0.65f;
    private const float CrossDamageScale = 1.35f;
    private const float CrossPoiseScale = 1.20f;
    private const float CrossKnockbackScale = 1.15f;

    private readonly float _windupDuration;
    private readonly float _recoveryDuration;
    private readonly float _damage;
    private readonly float _radius;
    private readonly float _poiseDamage;
    private readonly float _knockbackForce;
    private readonly float _knockbackUpwardForce;
    private readonly bool _placesMirror;
    private float _mirrorSideSign = 1.0f;

    public WardenTwinSwordCrossCommand(
        float windupDuration, float recoveryDuration, float damage, float radius,
        float poiseDamage, float knockbackForce, float knockbackUpwardForce,
        bool placesMirror, BossAttackModifier modifier = BossAttackModifier.None)
    {
        _windupDuration = Mathf.Max(0f, windupDuration);
        _recoveryDuration = Mathf.Max(0f, recoveryDuration);
        _damage = Mathf.Max(0f, damage);
        _radius = Mathf.Max(0f, radius);
        _poiseDamage = Mathf.Max(0f, poiseDamage);
        _knockbackForce = Mathf.Max(0f, knockbackForce);
        _knockbackUpwardForce = Mathf.Max(0f, knockbackUpwardForce);
        _placesMirror = placesMirror;
    }

    public IEnumerator Execute(BossContext context)
    {
        if (context == null || context.BossTransform == null) { yield break; }

        WardenCombatController combat = context.WardenCombat;
        WardenVisualController visuals = context.WardenVisuals;
        WardenTwinBladeAnimator bladeAnim = null;
        if (combat != null) { bladeAnim = combat.TwinBladeAnimator; }

        if (visuals != null) { visuals.TransitionToForm(WardenFormId.Sentinel); }

        float speedScale = ResolveCadenceSpeedScale(context);
        float reachBonus = ResolveReachBonus();

        // 0. Quick engage glide if player is slightly outside sword reach
        IEnumerator engage = RunEngageAdvance(context, combat, bladeAnim);
        while (engage.MoveNext() == true) { yield return engage.Current; }

        // 1. Beat 1: Left Sword Windup -> Left-to-Right Slash (lunging forward)
        float leftWindup = Mathf.Clamp(BaseLeftWindupDuration * speedScale, 0.30f, 0.56f);
        IEnumerator leftW = RunTrackWindup(context, combat, bladeAnim, WardenTwinBladePhase.LeftWindup, leftWindup, 3.2f, 380f, false);
        while (leftW.MoveNext() == true) { yield return leftW.Current; }

        IEnumerator leftS = RunSingleSwordSlash(context, combat, bladeAnim, WardenTwinBladePhase.LeftSlash, true, SingleBladeReach + reachBonus);
        while (leftS.MoveNext() == true) { yield return leftS.Current; }

        // 2. Beat 2: Short Right Sword Cock -> Fast Right-to-Left Slash (lunging forward)
        float rightWindup = Mathf.Clamp(RightFollowupWindupDuration * speedScale, 0.16f, 0.30f);
        IEnumerator rightW = RunTrackWindup(context, combat, bladeAnim, WardenTwinBladePhase.RightWindup, rightWindup, 3.8f, 440f, false);
        while (rightW.MoveNext() == true) { yield return rightW.Current; }

        IEnumerator rightS = RunSingleSwordSlash(context, combat, bladeAnim, WardenTwinBladePhase.RightSlash, false, SingleBladeReach + reachBonus);
        while (rightS.MoveNext() == true) { yield return rightS.Current; }

        // 3. Beat 3: Classic PCR Roll-Catch Delay (gliding forward + tracking until lock-snap!)
        float delayDur = Mathf.Clamp(CrossRollCatchDelayDuration * speedScale, 0.42f, 0.68f);
        IEnumerator crossDelay = RunTrackWindup(context, combat, bladeAnim, WardenTwinBladePhase.CrossDelay, delayDur, DelayCreepSpeed, 340f, true);
        while (crossDelay.MoveNext() == true) { yield return crossDelay.Current; }

        // 4. Beat 4: Violent Double Cross-Slash (BOTH flank greatswords scissoring forward!)
        IEnumerator crossS = RunDoubleCrossSlash(context, combat, bladeAnim, CrossBladeReach + reachBonus);
        while (crossS.MoveNext() == true) { yield return crossS.Current; }

        SpawnOptionalFlankMirror(context);

        // 5. Smooth blend back into Sentinel guard + punish recovery window
        IEnumerator recover = RunRecoveryPhase(context, bladeAnim);
        while (recover.MoveNext() == true) { yield return recover.Current; }

        if (bladeAnim != null) { bladeAnim.Reset(visuals); }
    }

    public void Cleanup(BossContext context)
    {
        if (context == null) { return; }

        context.SetInterruptibleRecovery(false);
        context.StopBossAudioLoop();
        if (context.WardenCombat != null)
        {
            context.WardenCombat.ResetCombatStateModifiers();
            if (context.WardenCombat.TwinBladeAnimator != null)
            {
                context.WardenCombat.TwinBladeAnimator.Reset(context.WardenVisuals);
            }
        }
        if (context.WardenVfx != null) { context.WardenVfx.HideCavalry(); }
    }

    private IEnumerator RunEngageAdvance(BossContext context, WardenCombatController combat, WardenTwinBladeAnimator bladeAnim)
    {
        float elapsed = 0f;
        while (elapsed < MaxEngageDuration)
        {
            if (context.PlayerTransform == null || GetHorizontalDistanceToPlayer(context) <= EngageStopDistance) { break; }
            float dt = Time.deltaTime;
            elapsed = elapsed + dt;
            if (combat != null) { combat.MoveTowardsOnPlaza(context.PlayerTransform.position, EngageGlideSpeed, dt, true); }
            if (bladeAnim != null) { bladeAnim.SetState(WardenTwinBladePhase.LeftWindup, Mathf.Clamp01((elapsed / MaxEngageDuration) * 0.45f)); }
            yield return null;
        }
    }

    private IEnumerator RunTrackWindup(
        BossContext context, WardenCombatController combat, WardenTwinBladeAnimator bladeAnim,
        WardenTwinBladePhase phase, float duration, float forwardCreepSpeed,
        float turnSpeedDeg, bool playCrossLockSnap)
    {
        if (phase == WardenTwinBladePhase.LeftWindup)
        {
            context.PlayAudioAt(CombatAudioCueId.BossVineCoilTelegraph, context.BossTransform.position);
        }

        float elapsed = 0f;
        bool playedSnap = false;
        while (elapsed < duration)
        {
            float dt = Time.deltaTime;
            elapsed = elapsed + dt;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.05f, duration));
            float remaining = duration - elapsed;

            if (bladeAnim != null) { bladeAnim.SetState(phase, t); }

            bool shouldTrack = true;
            if (playCrossLockSnap == true && remaining <= CrossStopTrackLead) { shouldTrack = false; }

            if (combat != null && context.PlayerTransform != null)
            {
                if (shouldTrack == true) { combat.FaceTargetOnPlaza(context.PlayerTransform.position, turnSpeedDeg, dt); }
                if (forwardCreepSpeed > 0.01f && GetHorizontalDistanceToPlayer(context) > 3.1f)
                {
                    Vector3 forwardTarget = context.BossTransform.position + (context.BossTransform.forward * 6.0f);
                    combat.MoveTowardsOnPlaza(forwardTarget, forwardCreepSpeed, dt, false);
                }
            }

            if (playCrossLockSnap == true && playedSnap == false && remaining <= CrossLockSnapLead)
            {
                playedSnap = true;
                context.PlayAudioAt(CombatAudioCueId.BossFocusLockSnap, context.BossTransform.position);
            }

            yield return null;
        }
    }

    private IEnumerator RunSingleSwordSlash(
        BossContext context, WardenCombatController combat, WardenTwinBladeAnimator bladeAnim,
        WardenTwinBladePhase slashPhase, bool isLeftBlade, float bladeReach)
    {
        BossCombatHitHelper.ClearHitTargets(context);
        context.PlayAudioAt(CombatAudioCueId.BossRootSweepWhoosh, context.BossTransform.position);

        float elapsed = 0f;
        while (elapsed < SingleSlashDuration)
        {
            float dt = Time.deltaTime;
            elapsed = elapsed + dt;
            float t = Mathf.Clamp01(elapsed / SingleSlashDuration);

            if (bladeAnim != null) { bladeAnim.SetState(slashPhase, t); }

            if (combat != null)
            {
                float burstSpeed = SingleLungeSpeed * (1.0f - (t * 0.45f));
                Vector3 lungeTarget = context.BossTransform.position + (context.BossTransform.forward * 6.0f);
                combat.MoveTowardsOnPlaza(lungeTarget, burstSpeed, dt, false);
            }

            float yawDeg = ResolveActiveYaw(bladeAnim, isLeftBlade, t);
            ApplySweptBladeHit(
                context, yawDeg, bladeReach, SingleBladeHitRadius,
                _damage * SingleDamageScale, _poiseDamage * SinglePoiseScale,
                _knockbackForce * SingleKnockbackScale, _knockbackUpwardForce * 0.55f
            );

            yield return null;
        }
    }

    private IEnumerator RunDoubleCrossSlash(
        BossContext context, WardenCombatController combat, WardenTwinBladeAnimator bladeAnim, float bladeReach)
    {
        BossCombatHitHelper.ClearHitTargets(context);
        context.PlayAudioAt(CombatAudioCueId.BossRootSweepWhoosh, context.BossTransform.position);
        context.PlayAudioAt(CombatAudioCueId.BossOuterRingBurst, context.BossTransform.position);

        float floorY = ResolveFloorY(context, combat);
        WardenAttackVfxPool vfx = context.WardenVfx;

        float elapsed = 0f;
        while (elapsed < CrossSlashDuration)
        {
            float dt = Time.deltaTime;
            elapsed = elapsed + dt;
            float t = Mathf.Clamp01(elapsed / CrossSlashDuration);

            if (bladeAnim != null) { bladeAnim.SetState(WardenTwinBladePhase.CrossSlash, t); }

            if (combat != null)
            {
                float burstSpeed = CrossLungeSpeed * (1.0f - (t * 0.50f));
                Vector3 lungeTarget = context.BossTransform.position + (context.BossTransform.forward * 8.0f);
                combat.MoveTowardsOnPlaza(lungeTarget, burstSpeed, dt, false);
            }

            if (vfx != null)
            {
                Vector3 flatFwd = ResolveFlatForward(context.BossTransform.forward);
                Vector3 arcCenter = new Vector3(context.BossTransform.position.x, floorY + 1.55f, context.BossTransform.position.z);
                vfx.SetCavalryCleaveArc(arcCenter, flatFwd, bladeReach * 0.92f, 1.0f - (t * 0.65f), true);
            }

            float whip = 1.0f - ((1.0f - t) * (1.0f - t) * (1.0f - t));
            float leftYaw = Mathf.Lerp(-112f, 84f, whip);
            float rightYaw = Mathf.Lerp(112f, -84f, whip);
            float hitDamage = _damage * CrossDamageScale;
            float hitPoise = _poiseDamage * CrossPoiseScale;
            float hitKb = _knockbackForce * CrossKnockbackScale;

            ApplySweptBladeHit(context, leftYaw, bladeReach, CrossBladeHitRadius, hitDamage, hitPoise, hitKb, _knockbackUpwardForce);
            ApplySweptBladeHit(context, rightYaw, bladeReach, CrossBladeHitRadius, hitDamage, hitPoise, hitKb, _knockbackUpwardForce);

            yield return null;
        }

        if (vfx != null) { vfx.HideCavalry(); }
    }

    private IEnumerator RunRecoveryPhase(BossContext context, WardenTwinBladeAnimator bladeAnim)
    {
        float recoveryDuration = Mathf.Max(MinRecoveryDuration, _recoveryDuration * 0.80f);
        float blendDuration = Mathf.Min(0.28f, recoveryDuration * 0.40f);
        float interruptThreshold = recoveryDuration * InterruptibleRecoveryRatio;

        float elapsed = 0f;
        while (elapsed < recoveryDuration)
        {
            elapsed = elapsed + Time.deltaTime;
            if (bladeAnim != null)
            {
                if (elapsed < blendDuration)
                {
                    bladeAnim.SetState(WardenTwinBladePhase.Recover, Mathf.Clamp01(elapsed / blendDuration));
                }
                else if (bladeAnim.IsActive == true)
                {
                    bladeAnim.Reset(context.WardenVisuals);
                }
            }

            if (elapsed >= interruptThreshold) { context.SetInterruptibleRecovery(true); }
            yield return null;
        }

        context.SetInterruptibleRecovery(false);
    }

    private void ApplySweptBladeHit(
        BossContext context, float localYawDeg, float bladeReach, float hitRadius,
        float damage, float poise, float knockback, float knockbackUp)
    {
        Transform bossTransform = context.BossTransform;
        float floorY = ResolveFloorY(context, context.WardenCombat);
        Vector3 flatPos = new Vector3(bossTransform.position.x, floorY + BladeHitHeight, bossTransform.position.z);

        float rad = localYawDeg * Mathf.Deg2Rad;
        Vector3 localDir = new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad));
        Vector3 worldDir = bossTransform.TransformDirection(localDir);
        worldDir.y = 0f;
        if (worldDir.sqrMagnitude < 0.001f) { worldDir = ResolveFlatForward(bossTransform.forward); }
        else { worldDir = worldDir.normalized; }

        Vector3 bladeBase = flatPos + (worldDir * 0.85f);
        Vector3 bladeTip = flatPos + (worldDir * bladeReach);
        BossCombatHitHelper.ApplyOverlapCapsuleHit(
            context, bladeBase, bladeTip, hitRadius, flatPos,
            damage, poise, knockback, knockbackUp, true
        );
    }

    private void SpawnOptionalFlankMirror(BossContext context)
    {
        if (_placesMirror == false || context.WardenMirrors == null || context.BossTransform == null) { return; }
        Vector3 playerPos = context.BossTransform.position + (context.BossTransform.forward * 7.0f);
        if (context.PlayerTransform != null) { playerPos = context.PlayerTransform.position; }
        context.WardenMirrors.SpawnMirrorNearFlank(context.BossTransform.position, playerPos, _mirrorSideSign);
        _mirrorSideSign = -_mirrorSideSign;
    }

    private float ResolveActiveYaw(WardenTwinBladeAnimator bladeAnim, bool isLeftBlade, float t)
    {
        if (bladeAnim != null)
        {
            if (isLeftBlade == true) { return bladeAnim.CurrentLeftYawDeg; }
            return bladeAnim.CurrentRightYawDeg;
        }

        float whip = 1.0f - ((1.0f - t) * (1.0f - t) * (1.0f - t));
        if (isLeftBlade == true) { return Mathf.Lerp(-104f, 88f, whip); }
        return Mathf.Lerp(108f, -88f, whip);
    }

    private float ResolveCadenceSpeedScale(BossContext context)
    {
        float effectiveWindup = _windupDuration * context.ActiveWindupMultiplier;
        if (effectiveWindup <= 0.01f) { return 1.0f; }
        return Mathf.Clamp(effectiveWindup / 1.20f, 0.78f, 1.18f);
    }

    private float ResolveReachBonus()
    {
        if (_radius >= 12.0f) { return 0.75f; }
        if (_radius >= 9.0f) { return 0.35f; }
        return 0f;
    }

    private float GetHorizontalDistanceToPlayer(BossContext context)
    {
        if (context.PlayerTransform == null || context.BossTransform == null) { return 0f; }
        Vector3 diff = context.PlayerTransform.position - context.BossTransform.position;
        diff.y = 0f;
        return diff.magnitude;
    }

    private float ResolveFloorY(BossContext context, WardenCombatController combat)
    {
        if (combat != null) { return combat.ArenaFloorY; }
        return context.ArenaFloorY;
    }

    private Vector3 ResolveFlatForward(Vector3 rawForward)
    {
        rawForward.y = 0f;
        if (rawForward.sqrMagnitude < 0.001f) { return Vector3.forward; }
        return rawForward.normalized;
    }
}
