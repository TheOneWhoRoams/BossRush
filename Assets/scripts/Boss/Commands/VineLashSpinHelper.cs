using System.Collections;
using UnityEngine;

public static class VineLashSpinHelper
{
    private const float SpinWindupBase = 0.78f;
    private const float SpinHoldBeat = 0.14f;
    private const float SpinActiveDuration = 0.62f;
    private const float SpinOvershootDuration = 0.22f;
    private const float SpinPivotOutwardOffset = 2.20f;
    private const float SpinSweepOuterReach = 7.40f;
    private const float SpinSweepHeightOffset = 1.38f;
    private const float MinSpinExposeRecovery = 1.50f;

    public static IEnumerator Execute(
        BossContext context,
        BossTreeVisualController treeVisuals,
        Vector3 trunkCenterXZ,
        float floorY,
        float speedScale,
        float recoveryDuration,
        float damage,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce)
    {
        Transform upperPivot = null;
        Vector3 restPos = Vector3.zero;
        Quaternion restRot = Quaternion.identity;

        if (treeVisuals != null && treeVisuals.UpperTrunkPivot != null)
        {
            upperPivot = treeVisuals.UpperTrunkPivot;
            restPos = treeVisuals.UpperRestWorldPos;
            restRot = treeVisuals.UpperRestWorldRot;
            treeVisuals.SetUpperTrunkExternallyControlled(true);
        }

        // Start 65 degrees off player's current angle so the 90-degree sideways pitch reads clearly before whipping around
        float playerYaw = VineLashFinisherHelper.ComputeYawTowardPlayer(trunkCenterXZ, context.PlayerTransform);
        float startYaw = playerYaw - 65f;

        Vector3 startDirXZ = YawToDirectionXZ(startYaw);
        Vector3 pitchReadyPos = new Vector3(
            restPos.x + (startDirXZ.x * SpinPivotOutwardOffset),
            floorY + SpinSweepHeightOffset,
            restPos.z + (startDirXZ.z * SpinPivotOutwardOffset)
        );
        Quaternion pitchReadyRot = ComputeSidewaysTrunkRotation(startDirXZ, restRot);

        // 1. Pitch upper trunk 90 degrees sideways down to torso height
        context.PlayAudioAt(CombatAudioCueId.BossVineCoilTelegraph, context.CoreWorldPosition);
        float windupDuration = Mathf.Max(0.35f, SpinWindupBase * speedScale);
        float windupElapsed = 0f;
        while (windupElapsed < windupDuration)
        {
            windupElapsed = windupElapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(windupElapsed / windupDuration);
            float smooth = progress * progress * (3f - (2f * progress));

            if (upperPivot != null)
            {
                Vector3 pos = Vector3.Lerp(restPos, pitchReadyPos, smooth);
                pos.y = pos.y + (Mathf.Sin(smooth * Mathf.PI) * 0.45f);
                upperPivot.position = pos;
                upperPivot.rotation = Quaternion.Slerp(restRot, pitchReadyRot, smooth);
            }

            yield return null;
        }

        // Brief coil hold beat before whipping 360 degrees
        float holdElapsed = 0f;
        while (holdElapsed < SpinHoldBeat)
        {
            holdElapsed = holdElapsed + Time.deltaTime;
            float coilBackYaw = startYaw - (12f * Mathf.Clamp01(holdElapsed / SpinHoldBeat));
            Vector3 coilDir = YawToDirectionXZ(coilBackYaw);
            if (upperPivot != null)
            {
                upperPivot.position = new Vector3(
                    restPos.x + (coilDir.x * SpinPivotOutwardOffset),
                    floorY + SpinSweepHeightOffset,
                    restPos.z + (coilDir.z * SpinPivotOutwardOffset)
                );
                upperPivot.rotation = ComputeSidewaysTrunkRotation(coilDir, restRot);
            }
            yield return null;
        }

        // 2. Fast 360-degree torso-height horizontal trunk sweep (forces timed i-frame roll)
        BossCombatHitHelper.ClearHitTargets(context);
        context.PlayAudioAt(CombatAudioCueId.BossRootSweepWhoosh, context.CoreWorldPosition);
        float spinElapsed = 0f;
        float currentYaw = startYaw - 12f;
        float endYaw = currentYaw + 360f;

        while (spinElapsed < SpinActiveDuration)
        {
            spinElapsed = spinElapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(spinElapsed / SpinActiveDuration);
            float eased = progress * progress * (3f - (2f * progress));
            currentYaw = Mathf.Lerp(startYaw - 12f, endYaw, eased);

            Vector3 dirXZ = YawToDirectionXZ(currentYaw);
            if (upperPivot != null)
            {
                upperPivot.position = new Vector3(
                    restPos.x + (dirXZ.x * SpinPivotOutwardOffset),
                    floorY + SpinSweepHeightOffset,
                    restPos.z + (dirXZ.z * SpinPivotOutwardOffset)
                );
                upperPivot.rotation = ComputeSidewaysTrunkRotation(dirXZ, restRot);
            }

            ApplySpinHitCheck(context, trunkCenterXZ, floorY, dirXZ, damage, poiseDamage, knockbackForce, knockbackUpwardForce);
            yield return null;
        }

        // 3. Expose Core during heavy spin deceleration & punish recovery
        if (treeVisuals != null)
        {
            treeVisuals.SetCoreExposed(true);
            treeVisuals.SetCorePunishWindow(true);
        }

        float exposeRecovery = Mathf.Max(MinSpinExposeRecovery, recoveryDuration);
        float recoveryElapsed = 0f;
        bool retractedEarly = false;
        Vector3 finalSettledPos = pitchReadyPos;
        Quaternion finalSettledRot = pitchReadyRot;

        while (recoveryElapsed < exposeRecovery)
        {
            recoveryElapsed = recoveryElapsed + Time.deltaTime;

            if (retractedEarly == false && treeVisuals != null && treeVisuals.IsCoreExposed == false)
            {
                retractedEarly = true;
                float remaining = exposeRecovery - recoveryElapsed;
                if (remaining > VineLashFinisherHelper.PostRetractHoldGrace)
                {
                    exposeRecovery = recoveryElapsed + VineLashFinisherHelper.PostRetractHoldGrace;
                }
            }

            if (recoveryElapsed >= (exposeRecovery * 0.50f))
            {
                context.SetInterruptibleRecovery(true);
            }

            float overshootU = Mathf.Clamp01(recoveryElapsed / SpinOvershootDuration);
            float overshootAngle = Mathf.Sin(overshootU * Mathf.PI * 0.5f) * 22f;
            Vector3 settleDir = YawToDirectionXZ(endYaw + overshootAngle);

            finalSettledPos = new Vector3(
                restPos.x + (settleDir.x * SpinPivotOutwardOffset),
                floorY + SpinSweepHeightOffset,
                restPos.z + (settleDir.z * SpinPivotOutwardOffset)
            );
            finalSettledRot = ComputeSidewaysTrunkRotation(settleDir, restRot);

            if (upperPivot != null)
            {
                upperPivot.position = finalSettledPos;
                upperPivot.rotation = finalSettledRot;
            }

            yield return null;
        }

        if (treeVisuals != null)
        {
            treeVisuals.SetCorePunishWindow(false);
        }

        IEnumerator lift = VineLashFinisherHelper.RelevitateUpperTrunk(upperPivot, treeVisuals, finalSettledPos, finalSettledRot, restPos, restRot);
        while (lift.MoveNext() == true)
        {
            yield return lift.Current;
        }

        context.SetInterruptibleRecovery(false);
    }

    private static void ApplySpinHitCheck(
        BossContext context,
        Vector3 trunkCenterXZ,
        float floorY,
        Vector3 dirXZ,
        float damage,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce)
    {
        float innerEdge = 1.55f;
        float activeLength = SpinSweepOuterReach - innerEdge;
        float midDistance = innerEdge + (activeLength * 0.5f);

        Vector3 boxCenter = new Vector3(
            trunkCenterXZ.x + (dirXZ.x * midDistance),
            floorY + SpinSweepHeightOffset,
            trunkCenterXZ.z + (dirXZ.z * midDistance)
        );
        Vector3 halfExtents = new Vector3(1.15f, 0.95f, activeLength * 0.5f);
        Quaternion orientation = Quaternion.LookRotation(dirXZ, Vector3.up);

        BossCombatHitHelper.ApplyOverlapBoxHit(
            context,
            boxCenter,
            halfExtents,
            orientation,
            trunkCenterXZ,
            damage * 0.95f,
            poiseDamage * 0.90f,
            knockbackForce * 0.95f,
            knockbackUpwardForce * 0.60f,
            true
        );
    }

    private static Quaternion ComputeSidewaysTrunkRotation(Vector3 outwardDirXZ, Quaternion restRot)
    {
        Vector3 tiltAxis = Vector3.Cross(Vector3.up, outwardDirXZ).normalized;
        return Quaternion.AngleAxis(90f, tiltAxis) * restRot;
    }

    private static Vector3 YawToDirectionXZ(float yawDegrees)
    {
        float rad = yawDegrees * Mathf.Deg2Rad;
        return new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad));
    }
}
