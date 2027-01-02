using System.Collections;
using UnityEngine;

public class WardenSpearRushCommand : IBossCommand
{
    private const float MaxEngageDuration = 0.60f;
    private const float EngageStopDistance = 5.00f;
    private const float InitialTellDuration = 0.40f;
    private const float CloseBranchMaxDistance = 8.40f;
    private const float MidComboThrowDistance = 8.80f;
    private const float StabActiveDuration = 0.24f;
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
        if (context.WardenCombat != null)
        {
            context.WardenCombat.ClearCommandRigOffset();
            context.WardenCombat.ResetCombatStateModifiers();
        }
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
        float stab1Windup = Mathf.Max(0.48f, 0.58f * context.ActiveWindupMultiplier);
        IEnumerator stab1 = ExecuteSpearStab(context, combat, vfx, stab1Windup, 1.85f, 2.65f, 2.10f, 5.10f, _damage * 0.75f, _poiseDamage * 0.70f, _knockbackForce * 0.65f, _knockbackUpwardForce * 0.45f);
        while (stab1.MoveNext() == true) { yield return stab1.Current; }

        float beatElapsed = 0f;
        while (beatElapsed < 0.24f)
        {
            beatElapsed = beatElapsed + Time.deltaTime;
            FacePlayerIfAvailable(context, combat, 420f, Time.deltaTime);
            yield return null;
        }

        if (GetHorizontalDistanceToPlayer(context) > MidComboThrowDistance)
        {
            if (combat != null) { combat.ClearCommandRigOffset(); }
            IEnumerator midThrow = ExecuteSpearThrowBranch(context, combat, visuals, mirrors, vfx);
            while (midThrow.MoveNext() == true) { yield return midThrow.Current; }
            yield break;
        }

        float stab2Windup = Mathf.Max(0.36f, 0.44f * context.ActiveWindupMultiplier);
        IEnumerator stab2 = ExecuteSpearStab(context, combat, vfx, stab2Windup, 2.05f, 3.05f, 2.35f, 5.50f, _damage * 0.80f, _poiseDamage * 0.75f, _knockbackForce * 0.75f, _knockbackUpwardForce * 0.50f);
        while (stab2.MoveNext() == true) { yield return stab2.Current; }

        float quakeBeat = 0f;
        while (quakeBeat < 0.14f)
        {
            quakeBeat = quakeBeat + Time.deltaTime;
            FacePlayerIfAvailable(context, combat, 320f, Time.deltaTime);
            yield return null;
        }

        IEnumerator orbQuake = WardenOrbQuakeHelper.ExecuteOrbEarthquakeSlam(
            context, combat, visuals, vfx, _damage, _poiseDamage, _knockbackForce, _knockbackUpwardForce
        );
        while (orbQuake.MoveNext() == true) { yield return orbQuake.Current; }

        SpawnFlankMirrorIfEnabled(context, mirrors);
        IEnumerator punish = WardenOrbQuakeHelper.ExecuteCrushingPunishRecovery(context, combat, _recoveryDuration);
        while (punish.MoveNext() == true) { yield return punish.Current; }
    }

    private IEnumerator ExecuteSpearStab(BossContext context, WardenCombatController combat, WardenAttackVfxPool vfx, float windupTime, float pullbackDepth, float jabExtension, float lungeDistance, float thrustLength, float hitDamage, float hitPoise, float hitKnockback, float hitUpwardKnockback)
    {
        float windupElapsed = 0f;
        while (windupElapsed < windupTime)
        {
            float dt = Time.deltaTime;
            windupElapsed = windupElapsed + dt;
            FacePlayerIfAvailable(context, combat, 460f, dt);

            float t = Mathf.Clamp01(windupElapsed / Mathf.Max(0.05f, windupTime));
            float smooth = t * t * (3.0f - (2.0f * t));
            float jitterZ = 0f;
            if (t > 0.70f) { jitterZ = Mathf.Sin(Time.time * 68f) * 0.10f * ((t - 0.70f) / 0.30f); }
            if (combat != null)
            {
                combat.SetCommandRigOffset(new Vector3(0f, 0.18f * smooth, (-pullbackDepth * smooth) + jitterZ), Quaternion.Euler(-6.5f * smooth, 0f, 0f));
            }
            yield return null;
        }

        Vector3 lungeDir = ResolveFlatForwardToPlayer(context);
        context.BossTransform.rotation = Quaternion.LookRotation(lungeDir, Vector3.up);
        context.PlayAudioAt(CombatAudioCueId.BossVineWhip, context.BossTransform.position);
        BossCombatHitHelper.ClearHitTargets(context);

        float lungeSpeed = lungeDistance / (StabActiveDuration * 0.60f);
        float floorY = ResolveFloorY(context, combat);
        float activeElapsed = 0f;

        while (activeElapsed < StabActiveDuration)
        {
            float dt = Time.deltaTime;
            activeElapsed = activeElapsed + dt;
            float t = Mathf.Clamp01(activeElapsed / StabActiveDuration);

            // First 55%: violent physical lance jab (-pullback -> +jabExtension); final 45%: crisp snap retraction
            float rigZ;
            float pitchDeg;
            if (t < 0.55f)
            {
                float jabU = t / 0.55f;
                float jabEase = 1.0f - ((1.0f - jabU) * (1.0f - jabU) * (1.0f - jabU));
                rigZ = Mathf.Lerp(-pullbackDepth, jabExtension, jabEase);
                pitchDeg = Mathf.Lerp(-6.5f, 5.0f, jabEase);

                Vector3 nextPos = context.BossTransform.position + (lungeDir * (lungeSpeed * dt));
                if (combat != null) { context.BossTransform.position = combat.ClampToPlaza(nextPos, 1.25f); }
                else { context.BossTransform.position = new Vector3(nextPos.x, floorY, nextPos.z); }
            }
            else
            {
                float retU = (t - 0.55f) / 0.45f;
                rigZ = Mathf.Lerp(jabExtension, 0.15f, retU * retU);
                pitchDeg = Mathf.Lerp(5.0f, 0f, retU);
            }

            if (combat != null) { combat.SetCommandRigOffset(new Vector3(0f, -0.15f * Mathf.Clamp01(rigZ / jabExtension), rigZ), Quaternion.Euler(pitchDeg, 0f, 0f)); }

            Vector3 bossPos = context.BossTransform.position;
            Vector3 hitOrigin = new Vector3(bossPos.x, floorY + 1.35f, bossPos.z) + (lungeDir * Mathf.Max(0.4f, rigZ * 0.5f));
            Vector3 hitTip = new Vector3(bossPos.x, floorY + 1.35f, bossPos.z) + (lungeDir * (Mathf.Max(0f, rigZ) + thrustLength));

            if (vfx != null && t < 0.78f)
            {
                Vector3 tipOrigin = context.BossTransform.TransformPoint(new Vector3(0f, 2.75f, rigZ + 1.45f));
                vfx.SetSpearThrust(tipOrigin, lungeDir, 3.60f, 1.0f - (t * 0.85f), true);
            }
            else if (vfx != null) { vfx.SetSpearThrust(Vector3.zero, Vector3.forward, 1f, 0f, false); }

            if (t <= 0.72f)
            {
                BossCombatHitHelper.ApplyOverlapCapsuleHit(context, hitOrigin, hitTip, 0.85f, bossPos, hitDamage, hitPoise, hitKnockback, hitUpwardKnockback, true);
            }
            yield return null;
        }

        if (vfx != null) { vfx.SetSpearThrust(Vector3.zero, Vector3.forward, 1.0f, 0f, false); }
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
