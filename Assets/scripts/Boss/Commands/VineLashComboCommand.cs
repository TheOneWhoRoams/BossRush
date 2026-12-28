using System.Collections;
using UnityEngine;

public class VineLashComboCommand : IBossCommand
{
    private const float BaselineWindup = 1.2f;
    private const float Lash1WindupBase = 0.78f;
    private const float MinLash1Windup = 0.58f;
    private const float Lash2WindupBase = 0.62f;
    private const float MinLash2Windup = 0.52f;
    private const float LashSwingDuration = 0.20f;
    private const float LashSweepHalfArc = 62f;
    private const float VineRetractDuration = 0.12f;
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

            float lash1CenterYaw = ComputeYawTowardPlayer(trunkCenterXZ, context.PlayerTransform);
            IEnumerator lash1 = ExecuteSingleLash(
                context,
                rigs,
                trunkCenterXZ,
                floorY,
                lash1CenterYaw - LashSweepHalfArc,
                lash1CenterYaw + LashSweepHalfArc,
                lash1Windup,
                vineReach,
                true
            );
            while (lash1.MoveNext() == true)
            {
                yield return lash1.Current;
            }

            float lash2CenterYaw = ComputeYawTowardPlayer(trunkCenterXZ, context.PlayerTransform);
            IEnumerator lash2 = ExecuteSingleLash(
                context,
                rigs,
                trunkCenterXZ,
                floorY,
                lash2CenterYaw + LashSweepHalfArc,
                lash2CenterYaw - LashSweepHalfArc,
                lash2Windup,
                vineReach,
                false
            );
            while (lash2.MoveNext() == true)
            {
                yield return lash2.Current;
            }

            IEnumerator retract = RetractVine(rigs, trunkCenterXZ, floorY, lash2CenterYaw - LashSweepHalfArc, vineReach);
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

    private IEnumerator ExecuteSingleLash(
        BossContext context,
        BossCombatAttackRigs rigs,
        Vector3 trunkCenterXZ,
        float floorY,
        float startYaw,
        float endYaw,
        float windupDuration,
        float vineReach,
        bool flashTrunkRunes)
    {
        if (rigs != null)
        {
            rigs.SetVineLashVisible(true);
        }

        if (flashTrunkRunes == true)
        {
            context.SetTelegraphVisualEnabled(true);
        }

        context.PlayAudioAt(CombatAudioCueId.BossVineCoilTelegraph, context.CoreWorldPosition);

        float swingDirectionSign = 1f;
        if (endYaw < startYaw)
        {
            swingDirectionSign = -1f;
        }

        float windupElapsed = 0f;
        Color telegraphColor = new Color(0.82f, 0.04f, 0.04f, 1f);
        while (windupElapsed < windupDuration)
        {
            windupElapsed = windupElapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(windupElapsed / Mathf.Max(0.05f, windupDuration));
            float extension = Mathf.Lerp(0.35f, 1.0f, progress);
            float coilBend = -swingDirectionSign * Mathf.Lerp(0.40f, 1.05f, progress);

            if (rigs != null)
            {
                rigs.UpdateVineLashVisual(
                    trunkCenterXZ,
                    floorY,
                    startYaw,
                    vineReach,
                    extension,
                    coilBend,
                    telegraphColor,
                    Mathf.Lerp(1.1f, 2.2f, progress)
                );
            }

            yield return null;
        }

        if (flashTrunkRunes == true)
        {
            context.SetTelegraphVisualEnabled(false);
        }

        BossCombatHitHelper.ClearHitTargets(context);
        context.PlayAudioAt(CombatAudioCueId.BossVineWhip, context.CoreWorldPosition);
        float swingElapsed = 0f;
        Color activeColor = new Color(0.88f, 0.03f, 0.04f, 1f);
        while (swingElapsed < LashSwingDuration)
        {
            swingElapsed = swingElapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(swingElapsed / LashSwingDuration);
            float currentYaw = Mathf.Lerp(startYaw, endYaw, progress);
            float whipBend = Mathf.Lerp(-swingDirectionSign * 0.95f, swingDirectionSign * 0.55f, progress);

            if (rigs != null)
            {
                rigs.UpdateVineLashVisual(
                    trunkCenterXZ,
                    floorY,
                    currentYaw,
                    vineReach,
                    1.0f,
                    whipBend,
                    activeColor,
                    1.8f
                );
            }

            ApplyVineHitCheck(context, trunkCenterXZ, floorY, currentYaw, vineReach);
            yield return null;
        }
    }

    private IEnumerator RetractVine(
        BossCombatAttackRigs rigs,
        Vector3 trunkCenterXZ,
        float floorY,
        float endYaw,
        float vineReach)
    {
        float elapsed = 0f;
        Color fadeColor = new Color(0.50f, 0.03f, 0.04f, 1f);

        while (elapsed < VineRetractDuration)
        {
            elapsed = elapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / VineRetractDuration);

            if (rigs != null)
            {
                rigs.UpdateVineLashVisual(
                    trunkCenterXZ,
                    floorY,
                    endYaw,
                    vineReach,
                    1.0f - progress,
                    Mathf.Lerp(-0.45f, 0.0f, progress),
                    fadeColor,
                    Mathf.Lerp(1.2f, 0.15f, progress)
                );
            }

            yield return null;
        }

        if (rigs != null)
        {
            rigs.SetVineLashVisible(false);
        }
    }

    private void ApplyVineHitCheck(
        BossContext context,
        Vector3 trunkCenterXZ,
        float floorY,
        float yawDegrees,
        float vineReach)
    {
        Quaternion rot = Quaternion.Euler(0f, yawDegrees, 0f);
        Vector3 forward = rot * Vector3.forward;
        float midZ = VineInnerOffset + (vineReach * 0.5f);

        Vector3 boxCenter = new Vector3(
            trunkCenterXZ.x + (forward.x * midZ),
            floorY + 1.0f,
            trunkCenterXZ.z + (forward.z * midZ)
        );
        Vector3 halfExtents = new Vector3(0.45f, 0.75f, vineReach * 0.5f);

        BossCombatHitHelper.ApplyOverlapBoxHit(
            context,
            boxCenter,
            halfExtents,
            rot,
            trunkCenterXZ,
            _damage * 0.65f,
            _poiseDamage * 0.35f,
            _knockbackForce * 0.35f,
            _knockbackUpwardForce * 0.25f,
            true
        );
    }

    private float ComputeYawTowardPlayer(Vector3 trunkCenterXZ, Transform playerTransform)
    {
        if (playerTransform == null)
        {
            return 0f;
        }

        Vector3 delta = playerTransform.position - trunkCenterXZ;
        delta.y = 0f;
        if (delta.sqrMagnitude < 0.001f)
        {
            return 0f;
        }

        return Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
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
