using System.Collections;
using UnityEngine;

public class VineLashComboCommand : IBossCommand
{
    private const float BaselineWindup = 1.2f;
    private const float Lash1WindupBase = 0.78f;
    private const float MinLash1Windup = 0.58f;
    private const float Lash2WindupBase = 0.62f;
    private const float MinLash2Windup = 0.52f;
    private const float LashSweepHalfArc = 62f;
    private const float SlamOvershootBeyondVine = 2.2f;
    private const float TruncatedRecoveryDuration = 0.42f;
    private const float VineInnerOffset = 1.15f;

    private readonly float _windupDuration;
    private readonly float _recoveryDuration;
    private readonly float _damage;
    private readonly float _radius;
    private readonly float _poiseDamage;
    private readonly float _knockbackForce;
    private readonly float _knockbackUpwardForce;
    private readonly BossAttackModifier _modifier;

    public VineLashComboCommand(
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
            treeVisuals.SetCoreExposed(false);
        }

        float speedScale = Mathf.Clamp((_windupDuration / BaselineWindup) * context.ActiveWindupMultiplier, 0.45f, 1.75f);
        float vineReach = Mathf.Clamp(_radius * 0.85f, 4.5f, 12.5f);
        float maxSlamDistance = VineInnerOffset + vineReach + SlamOvershootBeyondVine;

        Vector3 trunkCenterXZ = context.TrunkCenterXZ;
        float floorY = context.ArenaFloorY;

        // Modifier: Standalone Slam skips Lashes 1-2 completely
        if (_modifier != BossAttackModifier.VineLash_StandaloneSlam)
        {
            float lash1Windup = Mathf.Max(MinLash1Windup, Lash1WindupBase * speedScale);
            float lash2Windup = Mathf.Max(MinLash2Windup, Lash2WindupBase * speedScale);

            float lash1CenterYaw = VineLashFinisherHelper.ComputeYawTowardPlayer(trunkCenterXZ, context.PlayerTransform);
            IEnumerator lash1 = VineLashSwipeHelper.ExecuteSingleLash(
                context,
                rigs,
                trunkCenterXZ,
                floorY,
                lash1CenterYaw - LashSweepHalfArc,
                lash1CenterYaw + LashSweepHalfArc,
                lash1Windup,
                vineReach,
                VineInnerOffset,
                true,
                _damage,
                _poiseDamage,
                _knockbackForce,
                _knockbackUpwardForce
            );
            while (lash1.MoveNext() == true)
            {
                yield return lash1.Current;
            }

            float lash2CenterYaw = VineLashFinisherHelper.ComputeYawTowardPlayer(trunkCenterXZ, context.PlayerTransform);
            IEnumerator lash2 = VineLashSwipeHelper.ExecuteSingleLash(
                context,
                rigs,
                trunkCenterXZ,
                floorY,
                lash2CenterYaw + LashSweepHalfArc,
                lash2CenterYaw - LashSweepHalfArc,
                lash2Windup,
                vineReach,
                VineInnerOffset,
                false,
                _damage,
                _poiseDamage,
                _knockbackForce,
                _knockbackUpwardForce
            );
            while (lash2.MoveNext() == true)
            {
                yield return lash2.Current;
            }

            IEnumerator retract = VineLashSwipeHelper.RetractVine(
                rigs,
                trunkCenterXZ,
                floorY,
                lash2CenterYaw - LashSweepHalfArc,
                vineReach
            );
            while (retract.MoveNext() == true)
            {
                yield return retract.Current;
            }
        }

        // Modifier: Truncated Mix-Up stops right after Lash 2 with snappy short recovery
        if (_modifier == BossAttackModifier.VineLash_TruncatedMixUp)
        {
            float recElapsed = 0f;
            while (recElapsed < TruncatedRecoveryDuration)
            {
                recElapsed = recElapsed + Time.deltaTime;
                if (recElapsed >= (TruncatedRecoveryDuration * 0.45f))
                {
                    context.SetInterruptibleRecovery(true);
                }
                yield return null;
            }
            context.SetInterruptibleRecovery(false);
            yield break;
        }

        // Modifier: 90 deg Trunk Spin replaces Hit 3's vertical slam with a 360-degree sideways torso spin
        if (_modifier == BossAttackModifier.VineLash_TrunkSpin90)
        {
            IEnumerator spin = VineLashFinisherHelper.ExecuteTrunkSpin90(
                context,
                treeVisuals,
                trunkCenterXZ,
                floorY,
                speedScale,
                _recoveryDuration,
                _damage,
                _poiseDamage,
                _knockbackForce,
                _knockbackUpwardForce
            );
            while (spin.MoveNext() == true)
            {
                yield return spin.Current;
            }
            yield break;
        }

        // Base & Standalone Slam: dynamically tracked Upper Trunk Slam + Core Exposure
        IEnumerator slam = VineLashFinisherHelper.ExecuteUpperTrunkSlam(
            context,
            treeVisuals,
            trunkCenterXZ,
            floorY,
            maxSlamDistance,
            speedScale,
            _recoveryDuration,
            _damage,
            _poiseDamage,
            _knockbackForce,
            _knockbackUpwardForce
        );
        while (slam.MoveNext() == true)
        {
            yield return slam.Current;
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
        context.SetTelegraphVisualEnabled(false);

        if (context.AttackRigs != null)
        {
            context.AttackRigs.SetVineLashVisible(false);
        }

        BossTreeVisualController treeVisuals = context.TreeVisuals;
        if (treeVisuals != null)
        {
            treeVisuals.SetCorePunishWindow(false);
            bool isPoiseBroken = context.BossResources != null && context.BossResources.IsPoiseBroken() == true;
            if (isPoiseBroken == true)
            {
                treeVisuals.SetUpperTrunkExternallyControlled(false);
            }
            else
            {
                treeVisuals.ResetUpperTrunkToRest();
                treeVisuals.SetCoreExposed(false);
            }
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
