using System.Collections;
using UnityEngine;

public static class BloomFlowerCycleHelper
{
    public const float MinWindupDuration = 0.55f;
    public const float PostSpawnHoldDuration = 0.25f;
    public const float StowDuration = 0.40f;

    public static void SpawnVolatileFromBud(
        BossContext context,
        BossBloomFlowerPool flowerPool,
        BossVolatilePool volatilePool,
        int flowerIndex,
        float damage,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce)
    {
        Vector3 budPos = flowerPool.GetFlowerBudWorldPosition(flowerIndex);
        Vector3 inwardDir = ComputeInwardDirection(context.TrunkCenterXZ, budPos);
        Vector3 launchVel = (inwardDir * 2.4f) + (Vector3.up * 2.6f);
        volatilePool.TrySpawnVolatile(
            budPos,
            launchVel,
            damage * 0.75f,
            poiseDamage * 0.45f,
            knockbackForce * 0.45f,
            knockbackUpwardForce * 0.35f
        );
    }

    public static IEnumerator HoldAndStowFlowers(
        BossBloomFlowerPool flowerPool,
        Vector3[] selectedSockets,
        int count,
        bool useAmberGlow)
    {
        float holdElapsed = 0f;
        while (holdElapsed < PostSpawnHoldDuration)
        {
            holdElapsed = holdElapsed + Time.deltaTime;
            for (int i = 0; i < count; i++)
            {
                flowerPool.UpdateFlowerPose(i, selectedSockets[i], 1f, 1f, useAmberGlow, 1.5f);
            }
            yield return null;
        }

        float stowElapsed = 0f;
        while (stowElapsed < StowDuration)
        {
            stowElapsed = stowElapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(stowElapsed / StowDuration);
            float open = 1f - Mathf.Clamp01(progress * 1.5f);
            float emerge = 1f - Mathf.Clamp01((progress - 0.25f) / 0.75f);

            for (int i = 0; i < count; i++)
            {
                flowerPool.UpdateFlowerPose(i, selectedSockets[i], emerge, open, useAmberGlow, Mathf.Lerp(1.2f, 0.3f, progress));
            }

            yield return null;
        }

        flowerPool.StowAllFlowers();
    }

    public static IEnumerator WaitRemainingRecovery(BossContext context, float recoveryDuration, float alreadySpent)
    {
        float remainingRecovery = recoveryDuration - alreadySpent;
        if (remainingRecovery > 0f)
        {
            context.SetInterruptibleRecovery(true);
            float recoveryElapsed = 0f;
            while (recoveryElapsed < remainingRecovery)
            {
                recoveryElapsed = recoveryElapsed + Time.deltaTime;
                yield return null;
            }
            context.SetInterruptibleRecovery(false);
        }
    }

    public static IEnumerator WaitShortSkipRecovery()
    {
        float skipElapsed = 0f;
        while (skipElapsed < 0.35f)
        {
            skipElapsed = skipElapsed + Time.deltaTime;
            yield return null;
        }
    }

    public static Vector3 ComputeInwardDirection(Vector3 trunkCenterXZ, Vector3 budPos)
    {
        Vector3 inwardDir = trunkCenterXZ - budPos;
        inwardDir.y = 0f;
        if (inwardDir.sqrMagnitude > 0.001f)
        {
            inwardDir.Normalize();
            return inwardDir;
        }

        return Vector3.forward;
    }
}
