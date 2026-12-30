using System.Collections;
using UnityEngine;

public class BuzzsawCoreCommand : IBossCommand
{
    private const float MinTotalWindup = 0.90f;
    private const float MinLowPunishDuration = 0.82f;
    private const float PostRetractGraceDuration = 0.30f;
    private const float ReliftDuration = 0.58f;

    private readonly float _windupDuration;
    private readonly float _recoveryDuration;
    private readonly float _damage;
    private readonly float _radius;
    private readonly float _poiseDamage;
    private readonly float _knockbackForce;
    private readonly float _knockbackUpwardForce;
    private readonly BossAttackModifier _modifier;
    private readonly BuzzsawMotionState _motionState = new BuzzsawMotionState();

    public BuzzsawCoreCommand(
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
        Vector3 trunkCenterXZ = context.TrunkCenterXZ;
        float floorY = context.ArenaFloorY;
        float sawY = floorY + BuzzsawCoreVisualHelper.SawBladeHeightAboveFloor;
        float bladeRadius = BuzzsawCoreVisualHelper.ResolveSawBladeRadius(_radius);

        Vector3 coreRestPos = context.CoreWorldPosition;
        Vector3 upperFallStartPos = trunkCenterXZ + new Vector3(0f, 5f, 0f);
        Quaternion upperFallStartRot = Quaternion.identity;

        if (treeVisuals != null)
        {
            coreRestPos = treeVisuals.CoreRestWorldPos;
            if (treeVisuals.UpperTrunkPivot != null)
            {
                upperFallStartPos = treeVisuals.UpperTrunkPivot.position;
                upperFallStartRot = treeVisuals.UpperTrunkPivot.rotation;
            }

            treeVisuals.SetCoreExposed(false);
            treeVisuals.SetCorePunishWindow(false);
            treeVisuals.SetUpperTrunkExternallyControlled(true);
            treeVisuals.SetCoreAndBarkExternallyControlled(true);
        }

        _motionState.SpinYaw = 0f;
        _motionState.TotalElapsed = 0f;
        _motionState.CurrentSawPos = coreRestPos;

        float totalWindup = Mathf.Max(MinTotalWindup, _windupDuration * context.ActiveWindupMultiplier);
        float revDuration = Mathf.Max(0.42f, totalWindup * 0.50f);
        float emergeDuration = Mathf.Max(0.44f, totalWindup * 0.50f);
        float phase2SpeedBoost = 1f;
        if (context.IsPhase2 == true)
        {
            phase2SpeedBoost = 1.22f;
        }

        // BEAT 1: Bark shields pitch 90 degrees into flat sawblades and rev up fast inside the tree
        IEnumerator revUp = BuzzsawCoreVisualHelper.ExecuteBladeMorphAndRev(
            context, treeVisuals, _motionState, coreRestPos, upperFallStartPos, bladeRadius, revDuration, phase2SpeedBoost
        );
        while (revUp.MoveNext() == true)
        {
            yield return revUp.Current;
        }

        // BEAT 2: Spinning Core+Bark float out and down while unsupported upper trunk falls with a thud
        Vector3 launchDirXZ = BuzzsawCoreVisualHelper.ComputeHorizontalDirectionToPlayer(trunkCenterXZ, context.PlayerTransform, Vector3.forward);
        Vector3 trunkFallDirXZ = -launchDirXZ;
        float launchDistance = BuzzsawCoreVisualHelper.ComputeLaunchDistance(trunkCenterXZ, context.PlayerTransform);

        bool playedTrunkThud = false;
        bool playedLockSnap = false;
        float emergeElapsed = 0f;

        while (emergeElapsed < emergeDuration)
        {
            float dt = Time.deltaTime;
            emergeElapsed = emergeElapsed + dt;
            _motionState.TotalElapsed = _motionState.TotalElapsed + dt;
            float progress = Mathf.Clamp01(emergeElapsed / emergeDuration);
            float smooth = progress * progress * (3f - (2f * progress));

            if (progress < 0.75f)
            {
                Vector3 desiredDir = BuzzsawCoreVisualHelper.ComputeHorizontalDirectionToPlayer(trunkCenterXZ, context.PlayerTransform, launchDirXZ);
                launchDirXZ = Vector3.Slerp(launchDirXZ, desiredDir, Mathf.Clamp01(dt * 9.5f)).normalized;
                launchDistance = BuzzsawCoreVisualHelper.ComputeLaunchDistance(trunkCenterXZ, context.PlayerTransform);
            }
            else if (playedLockSnap == false)
            {
                playedLockSnap = true;
                context.PlayAudioAt(CombatAudioCueId.BossFocusLockSnap, _motionState.CurrentSawPos);
            }

            Vector3 emergeTargetPos = new Vector3(
                trunkCenterXZ.x + (launchDirXZ.x * BuzzsawCoreVisualHelper.SawEmergeOffset),
                sawY,
                trunkCenterXZ.z + (launchDirXZ.z * BuzzsawCoreVisualHelper.SawEmergeOffset)
            );
            _motionState.CurrentSawPos = Vector3.Lerp(coreRestPos, emergeTargetPos, smooth);

            float spinSpeed = Mathf.Lerp(840f, 1280f, progress) * phase2SpeedBoost;
            _motionState.SpinYaw = BuzzsawCorePassHelper.AdvanceAngle(_motionState.SpinYaw, spinSpeed * dt);

            BuzzsawCoreVisualHelper.UpdateSawAssembly(
                treeVisuals, _motionState.CurrentSawPos, _motionState.SpinYaw, 1f, bladeRadius, 0f, 0.08f, _motionState.TotalElapsed
            );

            Vector3 impactPos;
            bool inRebound = BuzzsawCoreVisualHelper.UpdateUpperTrunkCollapse(
                treeVisuals, emergeElapsed, trunkFallDirXZ, upperFallStartPos, upperFallStartRot, out impactPos
            );
            if (inRebound == true && playedTrunkThud == false)
            {
                playedTrunkThud = true;
                context.PlayAudioAt(CombatAudioCueId.BossStaggerCollapse, impactPos);
            }

            Vector3 farTargetXZ = trunkCenterXZ + (launchDirXZ * launchDistance);
            BuzzsawCoreVisualHelper.UpdateFloorLaneTelegraph(
                rigs, _motionState.CurrentSawPos, farTargetXZ, floorY, bladeRadius, progress, progress >= 0.75f, _motionState.TotalElapsed
            );

            context.UpdateBossAudioLoopPosition(_motionState.CurrentSawPos);
            context.UpdateBossAudioLoopPitch(Mathf.Lerp(1.55f, 1.92f, progress));
            yield return null;
        }

        BuzzsawCoreVisualHelper.EnsureUpperTrunkSettled(
            context, treeVisuals, emergeElapsed, trunkFallDirXZ, upperFallStartPos, upperFallStartRot, ref playedTrunkThud
        );

        Vector3 groundedUpperPos = upperFallStartPos;
        Quaternion groundedUpperRot = upperFallStartRot;
        if (treeVisuals != null && treeVisuals.UpperTrunkPivot != null)
        {
            groundedUpperPos = treeVisuals.UpperTrunkPivot.position;
            groundedUpperRot = treeVisuals.UpperTrunkPivot.rotation;
        }

        // BEAT 3: Launch saw across floor
        if (rigs != null)
        {
            rigs.SetFocusTelegraphVisible(false);
        }

        context.StopBossAudioLoop();
        context.StartBossAudioLoop(CombatAudioCueId.BossFocusChasingLoop, _motionState.CurrentSawPos);
        context.UpdateBossAudioLoopPitch(1.42f);

        _motionState.EmergePos = new Vector3(
            trunkCenterXZ.x + (launchDirXZ.x * BuzzsawCoreVisualHelper.SawEmergeOffset),
            sawY,
            trunkCenterXZ.z + (launchDirXZ.z * BuzzsawCoreVisualHelper.SawEmergeOffset)
        );
        float activeSpinSpeed = 1360f * phase2SpeedBoost;

        if (_modifier == BossAttackModifier.BuzzsawCore_OrbitSweep)
        {
            IEnumerator orbitSeq = BuzzsawCorePassHelper.ExecuteOrbitSweepSequence(
                context, treeVisuals, _motionState, trunkCenterXZ, launchDirXZ, launchDistance,
                sawY, floorY, bladeRadius, activeSpinSpeed, _damage, _poiseDamage, _knockbackForce, _knockbackUpwardForce
            );
            while (orbitSeq.MoveNext() == true)
            {
                yield return orbitSeq.Current;
            }
        }
        else
        {
            bool isDoublePass = _modifier == BossAttackModifier.BuzzsawCore_DoublePass;
            IEnumerator boomerangSeq = BuzzsawCorePassHelper.ExecuteBoomerangSequence(
                context, treeVisuals, rigs, _motionState, trunkCenterXZ, launchDirXZ, launchDistance,
                sawY, floorY, bladeRadius, activeSpinSpeed, isDoublePass, _damage, _poiseDamage, _knockbackForce, _knockbackUpwardForce
            );
            while (boomerangSeq.MoveNext() == true)
            {
                yield return boomerangSeq.Current;
            }
        }

        // BEAT 4 & 5: Low Core punish window, then float Core back up and re-lift upper canopy
        IEnumerator finish = ExecutePunishAndRelift(
            context, treeVisuals, coreRestPos, groundedUpperPos, groundedUpperRot, floorY, bladeRadius
        );
        while (finish.MoveNext() == true)
        {
            yield return finish.Current;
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

        if (context.AttackRigs != null)
        {
            context.AttackRigs.SetFocusTelegraphVisible(false);
        }

        if (context.TreeVisuals != null)
        {
            context.TreeVisuals.SetCoreChargeShake(0f);
            context.TreeVisuals.SetCorePunishWindow(false);

            bool isPoiseBroken = context.BossResources != null && context.BossResources.IsPoiseBroken() == true;
            if (isPoiseBroken == true)
            {
                context.TreeVisuals.SetUpperTrunkExternallyControlled(false);
                context.TreeVisuals.SetCoreAndBarkExternallyControlled(false);
            }
            else
            {
                context.TreeVisuals.SetCoreExposed(false);
                context.TreeVisuals.ResetUpperTrunkToRest();
                context.TreeVisuals.ResetCoreAndBarkToRest();
            }
        }
    }

    private IEnumerator ExecutePunishAndRelift(
        BossContext context,
        BossTreeVisualController treeVisuals,
        Vector3 coreRestPos,
        Vector3 groundedUpperPos,
        Quaternion groundedUpperRot,
        float floorY,
        float bladeRadius)
    {
        context.StopBossAudioLoop();
        if (treeVisuals != null)
        {
            treeVisuals.SetCoreExposed(true);
            treeVisuals.SetCorePunishWindow(true);
        }

        float punishDuration = Mathf.Max(MinLowPunishDuration, _recoveryDuration * 0.65f);
        float punishElapsed = 0f;
        bool retractedEarly = false;
        Vector3 punishPos = new Vector3(_motionState.EmergePos.x, floorY + 0.78f, _motionState.EmergePos.z);

        while (punishElapsed < punishDuration)
        {
            float dt = Time.deltaTime;
            punishElapsed = punishElapsed + dt;
            _motionState.TotalElapsed = _motionState.TotalElapsed + dt;
            float u = Mathf.Clamp01(punishElapsed / Mathf.Max(0.10f, punishDuration));

            if (retractedEarly == false && treeVisuals != null && treeVisuals.IsCoreExposed == false)
            {
                retractedEarly = true;
                float remaining = punishDuration - punishElapsed;
                if (remaining > PostRetractGraceDuration)
                {
                    punishDuration = punishElapsed + PostRetractGraceDuration;
                }
            }

            float slowSpin = Mathf.Lerp(320f, 90f, u);
            _motionState.SpinYaw = BuzzsawCorePassHelper.AdvanceAngle(_motionState.SpinYaw, slowSpin * dt);
            Vector3 hoverPos = Vector3.Lerp(_motionState.EmergePos, punishPos, Mathf.Clamp01(punishElapsed / 0.22f));
            BuzzsawCoreVisualHelper.UpdateSawAssembly(
                treeVisuals, hoverPos, _motionState.SpinYaw, 1f - (u * 0.35f), bladeRadius,
                Mathf.Clamp01(punishElapsed / 0.18f), 0f, _motionState.TotalElapsed
            );
            yield return null;
        }

        if (treeVisuals != null)
        {
            treeVisuals.SetCorePunishWindow(false);
            treeVisuals.SetCoreExposed(false);
        }

        float reliftElapsed = 0f;
        while (reliftElapsed < ReliftDuration)
        {
            float dt = Time.deltaTime;
            reliftElapsed = reliftElapsed + dt;
            _motionState.TotalElapsed = _motionState.TotalElapsed + dt;
            float u = Mathf.Clamp01(reliftElapsed / ReliftDuration);
            float smooth = u * u * (3f - (2f * u));

            _motionState.SpinYaw = BuzzsawCorePassHelper.AdvanceAngle(_motionState.SpinYaw, 95f * dt);
            Vector3 liftedCorePos = Vector3.Lerp(punishPos, coreRestPos, smooth);
            BuzzsawCoreVisualHelper.UpdateSawAssembly(
                treeVisuals, liftedCorePos, _motionState.SpinYaw, 1f - smooth, bladeRadius, 0f, 0f, _motionState.TotalElapsed
            );
            BuzzsawCoreVisualHelper.UpdateUpperTrunkRelift(treeVisuals, groundedUpperPos, groundedUpperRot, u);
            yield return null;
        }

        if (treeVisuals != null)
        {
            treeVisuals.SetUpperTrunkExternallyControlled(false);
            treeVisuals.SetCoreAndBarkExternallyControlled(false);
        }

        float remainingRecovery = _recoveryDuration * 0.35f;
        if (remainingRecovery > 0.05f)
        {
            context.SetInterruptibleRecovery(true);
            float recElapsed = 0f;
            while (recElapsed < remainingRecovery)
            {
                recElapsed = recElapsed + Time.deltaTime;
                yield return null;
            }
            context.SetInterruptibleRecovery(false);
        }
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
