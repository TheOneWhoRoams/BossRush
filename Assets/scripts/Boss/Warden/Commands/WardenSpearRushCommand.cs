using System.Collections;
using UnityEngine;

public class WardenSpearRushCommand : IBossCommand
{
    private const float MaxEngageDuration = 0.65f;
    private const float EngageStopDistance = 4.60f;
    private const float InitialTellDuration = 0.32f;
    private const float CloseBranchMaxDistance = 8.00f;
    private const float MidComboThrowDistance = 8.40f;
    private const float StabActiveDuration = 0.20f;
    private const float SweepKickTelegraphDuration = 0.58f;
    private const float SweepKickActiveDuration = 0.26f;
    private const float SweepKickRadius = 6.20f;
    private const float SweepKickJumpSafeHeight = 0.78f;
    private const float PunishRecoveryDuration = 1.75f;
    private const float CrushingPunishWindowDuration = 1.35f;
    private const float ThrowPullbackDuration = 0.24f;
    private const float ThrownSpearSpeed = 54.0f;
    private const float ThrowShortRecoveryDuration = 0.40f;

    private readonly float _recoveryDuration;
    private readonly float _damage;
    private readonly float _poiseDamage;
    private readonly float _knockbackForce;
    private readonly float _knockbackUpwardForce;
    private readonly bool _placesMirror;
    private float _mirrorSideSign = 1f;

    public WardenSpearRushCommand(
        float windupDuration, float recoveryDuration, float damage, float radius,
        float poiseDamage, float knockbackForce, float knockbackUpwardForce,
        bool placesMirror, BossAttackModifier modifier = BossAttackModifier.None)
    {
        _recoveryDuration = Mathf.Max(0f, recoveryDuration);
        _damage = Mathf.Max(0f, damage);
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
        WardenMirrorManager mirrors = context.WardenMirrors;
        WardenAttackVfxPool vfx = context.WardenVfx;

        if (visuals != null) { visuals.TransitionToForm(WardenFormId.SpearRush); }
        IEnumerator engage = ExecuteEngageAdvance(context, combat);
        while (engage.MoveNext() == true) { yield return engage.Current; }

        context.PlayAudioAt(CombatAudioCueId.BossVineCoilTelegraph, context.BossTransform.position);
        float tellElapsed = 0f;
        while (tellElapsed < InitialTellDuration)
        {
            tellElapsed = tellElapsed + Time.deltaTime;
            FacePlayerIfAvailable(context, combat, 380f, Time.deltaTime);
            yield return null;
        }

        if (GetHorizontalDistanceToPlayer(context) > CloseBranchMaxDistance)
        {
            IEnumerator earlyThrow = ExecuteSpearThrowBranch(context, combat, visuals, mirrors, vfx);
            while (earlyThrow.MoveNext() == true) { yield return earlyThrow.Current; }
            yield break;
        }

        IEnumerator closeCombo = ExecuteCloseMeleeBranch(context, combat, visuals, mirrors, vfx);
        while (closeCombo.MoveNext() == true) { yield return closeCombo.Current; }
    }

    public void Cleanup(BossContext context)
    {
        if (context == null) { return; }
        context.SetInterruptibleRecovery(false);
        context.StopBossAudioLoop();
        if (context.WardenCombat != null) { context.WardenCombat.ResetCombatStateModifiers(); }
        if (context.WardenVfx != null) { context.WardenVfx.HideSpearEffects(); }
        if (context.WardenVisuals != null) { context.WardenVisuals.TransitionToForm(WardenFormId.Sentinel); }
    }

    private IEnumerator ExecuteEngageAdvance(BossContext context, WardenCombatController combat)
    {
        float engageSpeed = 9.0f;
        if (combat != null) { engageSpeed = Mathf.Max(9.0f, combat.WalkMoveSpeed * 2.55f); }

        float elapsed = 0f;
        while (elapsed < MaxEngageDuration)
        {
            if (context.PlayerTransform == null || GetHorizontalDistanceToPlayer(context) <= EngageStopDistance) { break; }
            float dt = Time.deltaTime;
            elapsed = elapsed + dt;
            if (combat != null) { combat.MoveTowardsOnPlaza(context.PlayerTransform.position, engageSpeed, dt, true); }
            yield return null;
        }
    }

    private IEnumerator ExecuteCloseMeleeBranch(BossContext context, WardenCombatController combat, WardenVisualController visuals, WardenMirrorManager mirrors, WardenAttackVfxPool vfx)
    {
        float stab1Windup = Mathf.Max(0.26f, 0.34f * context.ActiveWindupMultiplier);
        IEnumerator stab1 = ExecuteSpearStab(context, combat, vfx, stab1Windup, 2.60f, 4.40f, _damage * 0.75f, _poiseDamage * 0.70f, _knockbackForce * 0.65f, _knockbackUpwardForce * 0.45f);
        while (stab1.MoveNext() == true) { yield return stab1.Current; }

        float beatElapsed = 0f;
        while (beatElapsed < 0.10f)
        {
            beatElapsed = beatElapsed + Time.deltaTime;
            FacePlayerIfAvailable(context, combat, 420f, Time.deltaTime);
            yield return null;
        }

        if (GetHorizontalDistanceToPlayer(context) > MidComboThrowDistance)
        {
            IEnumerator midThrow = ExecuteSpearThrowBranch(context, combat, visuals, mirrors, vfx);
            while (midThrow.MoveNext() == true) { yield return midThrow.Current; }
            yield break;
        }

        float stab2Windup = Mathf.Max(0.24f, 0.30f * context.ActiveWindupMultiplier);
        IEnumerator stab2 = ExecuteSpearStab(context, combat, vfx, stab2Windup, 2.80f, 4.70f, _damage * 0.80f, _poiseDamage * 0.75f, _knockbackForce * 0.75f, _knockbackUpwardForce * 0.50f);
        while (stab2.MoveNext() == true) { yield return stab2.Current; }

        IEnumerator sweepKick = ExecuteJumpableSweepKick(context, combat, vfx);
        while (sweepKick.MoveNext() == true) { yield return sweepKick.Current; }

        SpawnFlankMirrorIfEnabled(context, mirrors);
        if (visuals != null) { visuals.TransitionToForm(WardenFormId.Sentinel); }

        IEnumerator punish = ExecuteCrushingPunishRecovery(context, combat);
        while (punish.MoveNext() == true) { yield return punish.Current; }
    }

    private IEnumerator ExecuteSpearStab(BossContext context, WardenCombatController combat, WardenAttackVfxPool vfx, float windupTime, float lungeDistance, float thrustLength, float hitDamage, float hitPoise, float hitKnockback, float hitUpwardKnockback)
    {
        float windupElapsed = 0f;
        while (windupElapsed < windupTime)
        {
            windupElapsed = windupElapsed + Time.deltaTime;
            FacePlayerIfAvailable(context, combat, 460f, Time.deltaTime);
            yield return null;
        }

        Vector3 lungeDir = ResolveFlatForwardToPlayer(context);
        context.BossTransform.rotation = Quaternion.LookRotation(lungeDir, Vector3.up);
        context.PlayAudioAt(CombatAudioCueId.BossVineWhip, context.BossTransform.position);
        BossCombatHitHelper.ClearHitTargets(context);

        float lungeSpeed = lungeDistance / StabActiveDuration;
        float floorY = ResolveFloorY(context, combat);
        float activeElapsed = 0f;

        while (activeElapsed < StabActiveDuration)
        {
            float dt = Time.deltaTime;
            activeElapsed = activeElapsed + dt;
            float t = Mathf.Clamp01(activeElapsed / StabActiveDuration);

            Vector3 nextPos = context.BossTransform.position + (lungeDir * (lungeSpeed * dt));
            if (combat != null) { context.BossTransform.position = combat.ClampToPlaza(nextPos, 1.25f); }
            else { context.BossTransform.position = new Vector3(nextPos.x, floorY, nextPos.z); }

            Vector3 bossPos = context.BossTransform.position;
            Vector3 hitOrigin = new Vector3(bossPos.x, floorY + 1.30f, bossPos.z) + (lungeDir * 0.55f);
            Vector3 hitTip = hitOrigin + (lungeDir * thrustLength);
            Vector3 localVisualOrigin = new Vector3(0.95f, 3.00f, 0.75f);
            if (context.WardenVisuals != null && context.WardenVisuals.CurrentModelArchetype == WardenModelArchetype.SwordArray)
            {
                localVisualOrigin = new Vector3(0.00f, 2.85f, 1.35f);
            }
            Vector3 visualOrigin = context.BossTransform.TransformPoint(localVisualOrigin);
            Vector3 visualDelta = hitTip - visualOrigin;
            float visualLen = visualDelta.magnitude;
            Vector3 visualDir = lungeDir;
            if (visualLen > 0.05f)
            {
                visualDir = visualDelta / visualLen;
            }

            if (vfx != null) { vfx.SetSpearThrust(visualOrigin, visualDir, Mathf.Max(thrustLength, visualLen), 1.0f - (t * 0.55f), true); }
            BossCombatHitHelper.ApplyOverlapCapsuleHit(context, hitOrigin, hitTip, 0.78f, bossPos, hitDamage, hitPoise, hitKnockback, hitUpwardKnockback, true);
            yield return null;
        }

        if (vfx != null) { vfx.SetSpearThrust(Vector3.zero, Vector3.forward, 1.0f, 0f, false); }
    }

    private IEnumerator ExecuteJumpableSweepKick(BossContext context, WardenCombatController combat, WardenAttackVfxPool vfx)
    {
        float floorY = ResolveFloorY(context, combat);
        context.PlayAudioAt(CombatAudioCueId.BossRootSweepWindup, context.BossTransform.position);
        float telegraphElapsed = 0f;
        while (telegraphElapsed < SweepKickTelegraphDuration)
        {
            float dt = Time.deltaTime;
            telegraphElapsed = telegraphElapsed + dt;
            FacePlayerIfAvailable(context, combat, 180f, dt);
            float fill01 = Mathf.Clamp01(telegraphElapsed / SweepKickTelegraphDuration);
            if (vfx != null) { vfx.SetSweepKickTelegraph(context.BossTransform.position, floorY, SweepKickRadius, fill01, true); }
            yield return null;
        }

        if (vfx != null) { vfx.SetSweepKickTelegraph(Vector3.zero, floorY, SweepKickRadius, 0f, false); }
        Vector3 kickCenter = context.BossTransform.position;
        context.PlayAudioAt(CombatAudioCueId.BossRootSweepWhoosh, kickCenter);
        bool kickHitApplied = false;
        float activeElapsed = 0f;
        while (activeElapsed < SweepKickActiveDuration)
        {
            activeElapsed = activeElapsed + Time.deltaTime;
            float t = Mathf.Clamp01(activeElapsed / SweepKickActiveDuration);
            float waveRadius = Mathf.Lerp(1.20f, SweepKickRadius, t);
            if (vfx != null) { vfx.SetSweepKickWave(kickCenter, floorY, waveRadius, 1.0f - (t * 0.85f), true); }
            if (kickHitApplied == false) { kickHitApplied = TryApplyJumpableKickHit(context, kickCenter, floorY, waveRadius); }
            yield return null;
        }

        if (vfx != null) { vfx.HideSpearEffects(); }
    }

    private IEnumerator ExecuteSpearThrowBranch(BossContext context, WardenCombatController combat, WardenVisualController visuals, WardenMirrorManager mirrors, WardenAttackVfxPool vfx)
    {
        float floorY = ResolveFloorY(context, combat);
        context.PlayAudioAt(CombatAudioCueId.BossFocusLockSnap, context.BossTransform.position);
        float pullbackElapsed = 0f;
        while (pullbackElapsed < ThrowPullbackDuration)
        {
            float dt = Time.deltaTime;
            pullbackElapsed = pullbackElapsed + dt;
            FacePlayerIfAvailable(context, combat, 480f, dt);
            Vector3 aimDir = ResolveAimDirection3D(context, floorY);
            Vector3 handPos = context.BossTransform.position + new Vector3(0f, 2.30f, 0f) - (aimDir * 0.55f);
            if (vfx != null) { vfx.SetThrownSpear(handPos, aimDir, true); }
            yield return null;
        }

        Vector3 throwDir = ResolveAimDirection3D(context, floorY);
        Vector3 currentPos = context.BossTransform.position + new Vector3(0f, 2.10f, 0f) + (throwDir * 0.90f);
        context.PlayAudioAt(CombatAudioCueId.BossVineWhip, currentPos);
        BossCombatHitHelper.ClearHitTargets(context);

        float traveled = 0f;
        while (traveled < 36.0f)
        {
            float step = ThrownSpearSpeed * Time.deltaTime;
            Vector3 nextPos = currentPos + (throwDir * step);
            if (vfx != null) { vfx.SetThrownSpear(nextPos, throwDir, true); }
            bool hitApplied = BossCombatHitHelper.ApplyOverlapCapsuleHit(context, currentPos, nextPos, 0.68f, currentPos, _damage * 0.90f, _poiseDamage * 0.85f, _knockbackForce, _knockbackUpwardForce, true);
            currentPos = nextPos;
            traveled = traveled + step;
            if (hitApplied == true || currentPos.y <= floorY - 0.5f) { break; }
            yield return null;
        }

        if (vfx != null) { vfx.SetThrownSpear(Vector3.zero, Vector3.forward, false); }
        SpawnFlankMirrorIfEnabled(context, mirrors);
        if (visuals != null) { visuals.TransitionToForm(WardenFormId.Sentinel); }
        float shortElapsed = 0f;
        while (shortElapsed < ThrowShortRecoveryDuration)
        {
            shortElapsed = shortElapsed + Time.deltaTime;
            if (shortElapsed >= (ThrowShortRecoveryDuration * 0.50f)) { context.SetInterruptibleRecovery(true); }
            yield return null;
        }

        context.SetInterruptibleRecovery(false);
    }

    private IEnumerator ExecuteCrushingPunishRecovery(BossContext context, WardenCombatController combat)
    {
        if (combat != null) { combat.SetCombatStateModifiers(false, 1.35f, 1.30f); }
        float totalRecovery = Mathf.Max(PunishRecoveryDuration, _recoveryDuration);
        float interruptThreshold = totalRecovery * 0.65f;
        bool modifiersReset = false;
        float elapsed = 0f;
        while (elapsed < totalRecovery)
        {
            elapsed = elapsed + Time.deltaTime;
            if (modifiersReset == false && elapsed >= CrushingPunishWindowDuration)
            {
                if (combat != null) { combat.ResetCombatStateModifiers(); }
                modifiersReset = true;
            }
            if (elapsed >= interruptThreshold) { context.SetInterruptibleRecovery(true); }
            yield return null;
        }

        if (modifiersReset == false && combat != null) { combat.ResetCombatStateModifiers(); }
        context.SetInterruptibleRecovery(false);
    }

    private bool TryApplyJumpableKickHit(BossContext context, Vector3 kickCenter, float floorY, float currentWaveRadius)
    {
        if (context.PlayerTransform == null || context.PlayerResources == null) { return false; }
        Resources playerResources = context.PlayerResources;
        if (playerResources.IsDead() == true || playerResources.CanTakeDamage() == false) { return false; }

        Vector3 playerPos = context.PlayerTransform.position;
        if (playerPos.y > floorY + SweepKickJumpSafeHeight) { return false; }
        float dx = playerPos.x - kickCenter.x;
        float dz = playerPos.z - kickCenter.z;
        float horizDist = Mathf.Sqrt((dx * dx) + (dz * dz));
        if (horizDist > currentWaveRadius + 0.45f || horizDist > SweepKickRadius + 0.45f) { return false; }

        playerResources.TakeDamage(_damage);
        if (playerResources.IsDead() == false)
        {
            if (_poiseDamage > 0f) { playerResources.TakePoiseDamage(_poiseDamage); }
            if ((_knockbackForce > 0f || _knockbackUpwardForce > 0f) && context.PlayerMotor != null)
            {
                Vector3 knockDir = playerPos - kickCenter;
                knockDir.y = 0f;
                context.PlayerMotor.ApplyKnockback(knockDir, _knockbackForce, _knockbackUpwardForce);
            }
        }

        return true;
    }

    private void SpawnFlankMirrorIfEnabled(BossContext context, WardenMirrorManager mirrors)
    {
        if (_placesMirror == false || mirrors == null) { return; }
        Vector3 bossPos = context.BossTransform.position;
        Vector3 targetPos = bossPos + (context.BossTransform.forward * 6.0f);
        if (context.PlayerTransform != null) { targetPos = context.PlayerTransform.position; }
        mirrors.SpawnMirrorNearFlank(bossPos, targetPos, _mirrorSideSign);
        _mirrorSideSign = -_mirrorSideSign;
    }

    private void FacePlayerIfAvailable(BossContext context, WardenCombatController combat, float turnSpeedDeg, float deltaTime)
    {
        if (combat == null || context.PlayerTransform == null) { return; }
        combat.FaceTargetOnPlaza(context.PlayerTransform.position, turnSpeedDeg, deltaTime);
    }

    private float GetHorizontalDistanceToPlayer(BossContext context)
    {
        if (context.PlayerTransform == null) { return 0f; }
        Vector3 bossPos = context.BossTransform.position;
        Vector3 playerPos = context.PlayerTransform.position;
        float dx = playerPos.x - bossPos.x;
        float dz = playerPos.z - bossPos.z;
        return Mathf.Sqrt((dx * dx) + (dz * dz));
    }

    private Vector3 ResolveFlatForwardToPlayer(BossContext context)
    {
        if (context.PlayerTransform != null)
        {
            Vector3 delta = context.PlayerTransform.position - context.BossTransform.position;
            delta.y = 0f;
            if (delta.sqrMagnitude > 0.001f) { return delta.normalized; }
        }

        Vector3 fwd = context.BossTransform.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.001f) { return Vector3.forward; }
        return fwd.normalized;
    }

    private Vector3 ResolveAimDirection3D(BossContext context, float floorY)
    {
        Vector3 launchOrigin = context.BossTransform.position + new Vector3(0f, 2.10f, 0f);
        if (context.PlayerTransform != null)
        {
            Vector3 playerPos = context.PlayerTransform.position;
            Vector3 targetPos = new Vector3(playerPos.x, Mathf.Max(floorY + 1.05f, playerPos.y + 1.05f), playerPos.z);
            Vector3 toTarget = targetPos - launchOrigin;
            if (toTarget.sqrMagnitude > 0.01f) { return toTarget.normalized; }
        }

        return ResolveFlatForwardToPlayer(context);
    }

    private float ResolveFloorY(BossContext context, WardenCombatController combat)
    {
        if (combat != null) { return combat.ArenaFloorY; }
        return context.ArenaFloorY;
    }
}
