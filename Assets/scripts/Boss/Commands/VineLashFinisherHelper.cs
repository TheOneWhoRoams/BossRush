using System.Collections;
using UnityEngine;

public static class VineLashFinisherHelper
{
    public const float PostRetractHoldGrace = 0.35f;
    private const float SlamRelevitateDuration = 0.48f;

    public static IEnumerator ExecuteUpperTrunkSlam(
        BossContext context,
        BossTreeVisualController treeVisuals,
        Vector3 trunkCenterXZ,
        float floorY,
        float maxSlamDistance,
        float speedScale,
        float recoveryDuration,
        float damage,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce)
    {
        return VineLashSlamHelper.Execute(
            context,
            treeVisuals,
            trunkCenterXZ,
            floorY,
            maxSlamDistance,
            speedScale,
            recoveryDuration,
            damage,
            poiseDamage,
            knockbackForce,
            knockbackUpwardForce
        );
    }

    public static IEnumerator ExecuteTrunkSpin90(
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
        return VineLashSpinHelper.Execute(
            context,
            treeVisuals,
            trunkCenterXZ,
            floorY,
            speedScale,
            recoveryDuration,
            damage,
            poiseDamage,
            knockbackForce,
            knockbackUpwardForce
        );
    }

    public static IEnumerator RelevitateUpperTrunk(
        Transform upperPivot,
        BossTreeVisualController treeVisuals,
        Vector3 startPos,
        Quaternion startRot,
        Vector3 restPos,
        Quaternion restRot)
    {
        float liftElapsed = 0f;
        while (liftElapsed < SlamRelevitateDuration)
        {
            liftElapsed = liftElapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(liftElapsed / SlamRelevitateDuration);
            float smooth = progress * progress * (3f - (2f * progress));

            if (upperPivot != null)
            {
                Vector3 liftedPos = Vector3.Lerp(startPos, restPos, smooth);
                liftedPos.y = liftedPos.y + (Mathf.Sin(smooth * Mathf.PI) * 0.60f);
                upperPivot.position = liftedPos;
                upperPivot.rotation = Quaternion.Slerp(startRot, restRot, smooth);
            }

            yield return null;
        }

        if (treeVisuals != null)
        {
            treeVisuals.ResetUpperTrunkToRest();
            treeVisuals.SetCoreExposed(false);
        }
    }

    public static Vector3 ComputeHorizontalDirectionToPlayer(Vector3 trunkCenterXZ, Transform playerTransform)
    {
        if (playerTransform == null)
        {
            return Vector3.forward;
        }

        Vector3 delta = playerTransform.position - trunkCenterXZ;
        delta.y = 0f;
        if (delta.sqrMagnitude < 0.001f)
        {
            return Vector3.forward;
        }

        return delta.normalized;
    }

    public static float ComputeYawTowardPlayer(Vector3 trunkCenterXZ, Transform playerTransform)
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
}
