using System.Collections;
using UnityEngine;

public class RoundRobinBeamsCommand : IBossCommand
{
    private const float MinInitialWindup = 0.65f;
    private const float PreFireLockLeadSeconds = RoundRobinBeamsHelper.PreFireLockLeadSeconds;
    private const float MinPostWaveRecovery = 1.45f;
    private const float PostRetractGraceDuration = 0.35f;

    private readonly float _windupDuration;
    private readonly float _recoveryDuration;
    private readonly float _damage;
    private readonly float _radius;
    private readonly float _poiseDamage;
    private readonly float _knockbackForce;
    private readonly float _knockbackUpwardForce;
    private readonly BossAttackModifier _modifier;
    private readonly RoundRobinSpokeEntry[] _scheduleBuffer = new RoundRobinSpokeEntry[RoundRobinBeamsHelper.MaxScheduledSpokes];

    public RoundRobinBeamsCommand(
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

        if (treeVisuals != null)
        {
            treeVisuals.SetCoreExposed(true);
            treeVisuals.SetCoreChargeShake(0.65f);
        }

        Vector3 trunkCenterXZ = context.TrunkCenterXZ;
        float beamWorldY = context.ArenaFloorY + RoundRobinBeamsHelper.BeamHeightAboveFloor;
        int beamCount = ResolveBeamCount(_radius);
        bool isTwinSpokes = _modifier == BossAttackModifier.RoundRobin_TwinSpokes;
        bool isReverseSweep = _modifier == BossAttackModifier.RoundRobin_ReverseSweep;

        float effectiveWindup = Mathf.Max(MinInitialWindup, _windupDuration * context.ActiveWindupMultiplier);
        float lockTime = effectiveWindup - PreFireLockLeadSeconds;
        if (lockTime < 0f)
        {
            lockTime = 0f;
        }

        float trackedYaw = ComputeStartYaw(trunkCenterXZ, context.PlayerTransform);

        float totalWaveDuration;
        int spokeCount = RoundRobinBeamsHelper.BuildSchedule(
            _scheduleBuffer,
            beamCount,
            trackedYaw,
            effectiveWindup,
            isTwinSpokes,
            isReverseSweep,
            out totalWaveDuration
        );

        context.StartBossAudioLoop(CombatAudioCueId.BossFocusChargeLoop, context.CoreWorldPosition);
        context.UpdateBossAudioLoopPitch(0.92f);

        float elapsed = 0f;
        bool switchedToWaveLoop = false;
        bool wheelOrientationLocked = false;

        while (elapsed < totalWaveDuration)
        {
            elapsed = elapsed + Time.deltaTime;
            Vector3 corePos = context.CoreWorldPosition;
            context.UpdateBossAudioLoopPosition(corePos);

            if (wheelOrientationLocked == false)
            {
                if (context.PlayerTransform != null)
                {
                    float currentPlayerYaw = ComputeStartYaw(trunkCenterXZ, context.PlayerTransform);
                    float yawDelta = Mathf.DeltaAngle(trackedYaw, currentPlayerYaw);
                    if (Mathf.Abs(yawDelta) > 0.001f)
                    {
                        ShiftScheduleYaw(_scheduleBuffer, spokeCount, yawDelta);
                        trackedYaw = currentPlayerYaw;
                    }
                }

                if (elapsed >= lockTime)
                {
                    wheelOrientationLocked = true;
                }
            }

            if (switchedToWaveLoop == false)
            {
                float windupProgress = Mathf.Clamp01(elapsed / Mathf.Max(0.05f, effectiveWindup));
                context.UpdateBossAudioLoopPitch(Mathf.Lerp(0.90f, 1.45f, windupProgress));

                if (elapsed >= effectiveWindup)
                {
                    switchedToWaveLoop = true;
                    if (treeVisuals != null)
                    {
                        treeVisuals.SetCoreChargeShake(0.28f);
                    }
                    context.StopBossAudioLoop();
                    context.StartBossAudioLoop(CombatAudioCueId.BossFocusChasingLoop, corePos);
                    context.UpdateBossAudioLoopPitch(1.08f);
                }
            }

            RoundRobinBeamsHelper.UpdateActiveWaveFrame(
                context,
                rigs,
                _scheduleBuffer,
                spokeCount,
                elapsed,
                trunkCenterXZ,
                beamWorldY,
                _damage,
                _poiseDamage,
                _knockbackForce,
                _knockbackUpwardForce
            );

            yield return null;
        }

        context.StopBossAudioLoop();
        if (treeVisuals != null)
        {
            treeVisuals.SetCoreChargeShake(0f);
        }

        if (rigs != null)
        {
            rigs.HideAllRoundRobinBeams();
        }

        IEnumerator recovery = ExecutePostWaveRecovery(context, treeVisuals);
        while (recovery.MoveNext() == true)
        {
            yield return recovery.Current;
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
            context.AttackRigs.HideAllRoundRobinBeams();
        }

        if (context.TreeVisuals != null)
        {
            context.TreeVisuals.SetCoreChargeShake(0f);
            context.TreeVisuals.SetCorePunishWindow(false);
            bool isPoiseBroken = context.BossResources != null && context.BossResources.IsPoiseBroken() == true;
            if (isPoiseBroken == false)
            {
                context.TreeVisuals.SetCoreExposed(false);
            }
        }
    }

    private IEnumerator ExecutePostWaveRecovery(BossContext context, BossTreeVisualController treeVisuals)
    {
        if (treeVisuals != null)
        {
            treeVisuals.SetCorePunishWindow(true);
        }

        float recoveryDuration = Mathf.Max(MinPostWaveRecovery, _recoveryDuration);
        float recoveryElapsed = 0f;
        bool retractedEarly = false;

        while (recoveryElapsed < recoveryDuration)
        {
            recoveryElapsed = recoveryElapsed + Time.deltaTime;
            if (retractedEarly == false && treeVisuals != null && treeVisuals.IsCoreExposed == false)
            {
                retractedEarly = true;
                float remaining = recoveryDuration - recoveryElapsed;
                if (remaining > PostRetractGraceDuration)
                {
                    recoveryDuration = recoveryElapsed + PostRetractGraceDuration;
                }
            }

            if (recoveryElapsed >= (recoveryDuration * 0.50f))
            {
                context.SetInterruptibleRecovery(true);
            }

            yield return null;
        }

        context.SetInterruptibleRecovery(false);
        if (treeVisuals != null)
        {
            treeVisuals.SetCorePunishWindow(false);
            treeVisuals.SetCoreExposed(false);
        }
    }

    private int ResolveBeamCount(float radiusPreset)
    {
        if (radiusPreset <= 8f)
        {
            return 6;
        }

        if (radiusPreset >= 12f)
        {
            return 10;
        }

        return 8;
    }

    private float ComputeStartYaw(Vector3 trunkCenterXZ, Transform playerTransform)
    {
        if (playerTransform == null)
        {
            return 0f;
        }

        Vector3 toPlayer = playerTransform.position - trunkCenterXZ;
        toPlayer.y = 0f;
        if (toPlayer.sqrMagnitude < 0.001f)
        {
            return 0f;
        }

        return Mathf.Atan2(toPlayer.x, toPlayer.z) * Mathf.Rad2Deg;
    }

    private void ShiftScheduleYaw(RoundRobinSpokeEntry[] buffer, int spokeCount, float yawDelta)
    {
        if (buffer == null)
        {
            return;
        }

        for (int i = 0; i < spokeCount; i++)
        {
            RoundRobinSpokeEntry entry = buffer[i];
            entry.YawDegrees = entry.YawDegrees + yawDelta;
            buffer[i] = entry;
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
