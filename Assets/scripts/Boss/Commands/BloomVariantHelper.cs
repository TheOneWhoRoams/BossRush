using System.Collections;
using UnityEngine;

public static class BloomVariantHelper
{
    private const float StaggerDelayBetweenFlowers = 0.36f;
    private const float StaggerSingleBloomDuration = 0.46f;

    public static IEnumerator ExecuteStaggeredBloom(
        BossContext context,
        BossBloomFlowerPool flowerPool,
        BossVolatilePool volatilePool,
        Vector3[] selectedSockets,
        bool[] emergedFlags,
        bool[] spawnedFlags,
        int resolvedCount,
        float recoveryDuration,
        float damage,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce)
    {
        for (int i = 0; i < resolvedCount; i++)
        {
            emergedFlags[i] = false;
            spawnedFlags[i] = false;
        }

        context.PlayAudioAt(CombatAudioCueId.BossBloomCastAlert, context.CoreWorldPosition);
        context.TriggerArenaBloomFlare(0.95f);

        float staggerStep = StaggerDelayBetweenFlowers * context.ActiveWindupMultiplier;
        if (staggerStep < 0.26f)
        {
            staggerStep = 0.26f;
        }

        float singleOpenDur = Mathf.Max(0.32f, StaggerSingleBloomDuration * context.ActiveWindupMultiplier);
        float singleLifecycle = singleOpenDur + BloomFlowerCycleHelper.PostSpawnHoldDuration + BloomFlowerCycleHelper.StowDuration;
        float totalTimeline = ((resolvedCount - 1) * staggerStep) + singleLifecycle;

        float elapsed = 0f;
        while (elapsed < totalTimeline)
        {
            elapsed = elapsed + Time.deltaTime;

            for (int i = 0; i < resolvedCount; i++)
            {
                float localTime = elapsed - (i * staggerStep);
                if (localTime <= 0f)
                {
                    continue;
                }

                if (localTime < singleOpenDur)
                {
                    if (emergedFlags[i] == false)
                    {
                        emergedFlags[i] = true;
                        context.PlayAudioAt(CombatAudioCueId.BossBloomEmerge, selectedSockets[i]);
                    }

                    float p = Mathf.Clamp01(localTime / singleOpenDur);
                    float emerge = Mathf.Clamp01(p * 1.6f);
                    float open = Mathf.Clamp01((p - 0.30f) / 0.70f);
                    flowerPool.UpdateFlowerPose(i, selectedSockets[i], emerge, open, false, Mathf.Lerp(1.0f, 2.6f, p));
                }
                else
                {
                    if (spawnedFlags[i] == false)
                    {
                        spawnedFlags[i] = true;
                        BloomFlowerCycleHelper.SpawnVolatileFromBud(
                            context,
                            flowerPool,
                            volatilePool,
                            i,
                            damage,
                            poiseDamage,
                            knockbackForce,
                            knockbackUpwardForce
                        );
                    }

                    float postOpen = localTime - singleOpenDur;
                    if (postOpen < BloomFlowerCycleHelper.PostSpawnHoldDuration)
                    {
                        flowerPool.UpdateFlowerPose(i, selectedSockets[i], 1f, 1f, false, 1.5f);
                    }
                    else if (postOpen < BloomFlowerCycleHelper.PostSpawnHoldDuration + BloomFlowerCycleHelper.StowDuration)
                    {
                        float stowU = Mathf.Clamp01(
                            (postOpen - BloomFlowerCycleHelper.PostSpawnHoldDuration) / BloomFlowerCycleHelper.StowDuration
                        );
                        float open = 1f - Mathf.Clamp01(stowU * 1.5f);
                        float emerge = 1f - Mathf.Clamp01((stowU - 0.25f) / 0.75f);
                        flowerPool.UpdateFlowerPose(i, selectedSockets[i], emerge, open, false, Mathf.Lerp(1.2f, 0.3f, stowU));
                    }
                }
            }

            yield return null;
        }

        flowerPool.StowAllFlowers();
        IEnumerator tailRec = BloomFlowerCycleHelper.WaitRemainingRecovery(
            context,
            recoveryDuration,
            BloomFlowerCycleHelper.StowDuration
        );
        while (tailRec.MoveNext() == true)
        {
            yield return tailRec.Current;
        }
    }

    public static IEnumerator ExecutePursuitOrb(
        BossContext context,
        BossBloomFlowerPool flowerPool,
        Vector3[] selectedSockets,
        int[] candidateIndices,
        float[] candidateDistSq,
        float windupDuration,
        float recoveryDuration,
        float damage,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce)
    {
        BossBloomVariantHazards hazards = context.BloomVariantHazards;
        if (hazards == null || hazards.HasActivePursuitOrb == true)
        {
            IEnumerator skip = BloomFlowerCycleHelper.WaitShortSkipRecovery();
            while (skip.MoveNext() == true)
            {
                yield return skip.Current;
            }
            yield break;
        }

        int count = BloomSocketSelector.SelectOuterFlowerSockets(
            flowerPool,
            1,
            context.PlayerTransform,
            selectedSockets,
            candidateIndices,
            candidateDistSq
        );
        if (count <= 0)
        {
            yield break;
        }

        context.PlayAudioAt(CombatAudioCueId.BossBloomCastAlert, context.CoreWorldPosition);
        context.TriggerArenaBloomFlare(0.95f);
        context.PlayAudioAt(CombatAudioCueId.BossBloomEmerge, selectedSockets[0]);

        float effectiveWindup = Mathf.Max(
            BloomFlowerCycleHelper.MinWindupDuration,
            windupDuration * context.ActiveWindupMultiplier
        );
        float windupElapsed = 0f;
        while (windupElapsed < effectiveWindup)
        {
            windupElapsed = windupElapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(windupElapsed / effectiveWindup);
            float emerge = Mathf.Clamp01(progress * 1.5f);
            float open = Mathf.Clamp01((progress - 0.30f) / 0.70f);
            flowerPool.UpdateFlowerPose(0, selectedSockets[0], emerge, open, false, Mathf.Lerp(1.4f, 3.4f, progress));
            yield return null;
        }

        Vector3 budPos = flowerPool.GetFlowerBudWorldPosition(0);
        Vector3 inwardDir = BloomFlowerCycleHelper.ComputeInwardDirection(context.TrunkCenterXZ, budPos);
        Vector3 launchVel = (inwardDir * 3.0f) + (Vector3.up * 2.2f);
        hazards.TrySpawnPursuitOrb(
            budPos,
            launchVel,
            damage * 0.80f,
            poiseDamage * 0.50f,
            knockbackForce * 0.55f,
            knockbackUpwardForce * 0.40f
        );

        IEnumerator holdAndStow = BloomFlowerCycleHelper.HoldAndStowFlowers(flowerPool, selectedSockets, 1, false);
        while (holdAndStow.MoveNext() == true)
        {
            yield return holdAndStow.Current;
        }

        IEnumerator tailRec = BloomFlowerCycleHelper.WaitRemainingRecovery(
            context,
            recoveryDuration,
            BloomFlowerCycleHelper.PostSpawnHoldDuration + BloomFlowerCycleHelper.StowDuration
        );
        while (tailRec.MoveNext() == true)
        {
            yield return tailRec.Current;
        }
    }

    public static IEnumerator ExecuteMinefield(
        BossContext context,
        BossBloomFlowerPool flowerPool,
        Vector3[] selectedSockets,
        float windupDuration,
        float recoveryDuration,
        float radius,
        float damage,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce)
    {
        BossBloomVariantHazards hazards = context.BloomVariantHazards;
        if (hazards == null)
        {
            yield break;
        }

        int desiredCount = BloomSocketSelector.ResolveFlowerCountForSize(radius);
        int activeCount = Mathf.Min(desiredCount, hazards.RemainingMineCapacity);
        if (activeCount <= 0)
        {
            IEnumerator skip = BloomFlowerCycleHelper.WaitShortSkipRecovery();
            while (skip.MoveNext() == true)
            {
                yield return skip.Current;
            }
            yield break;
        }

        int resolvedCount = BloomSocketSelector.SelectMinefieldSockets(
            flowerPool,
            activeCount,
            context.PlayerTransform,
            selectedSockets
        );
        if (resolvedCount <= 0)
        {
            yield break;
        }

        // Emerge amber-glowing flowers across inner + outer sockets, then root them as armed proximity mines
        context.PlayAudioAt(CombatAudioCueId.BossBloomCastAlert, context.CoreWorldPosition);
        context.TriggerArenaBloomFlare(0.95f);
        context.PlayAudioAt(CombatAudioCueId.BossBloomEmerge, selectedSockets[0]);

        float effectiveWindup = Mathf.Max(
            BloomFlowerCycleHelper.MinWindupDuration,
            windupDuration * context.ActiveWindupMultiplier
        );
        float windupElapsed = 0f;
        while (windupElapsed < effectiveWindup)
        {
            windupElapsed = windupElapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(windupElapsed / effectiveWindup);
            float emerge = Mathf.Clamp01(progress * 1.6f);
            float open = Mathf.Clamp01((progress - 0.30f) / 0.70f);
            float glow = Mathf.Lerp(1.2f, 2.8f, progress);

            for (int i = 0; i < resolvedCount; i++)
            {
                flowerPool.UpdateFlowerPose(i, selectedSockets[i], emerge, open, true, glow);
            }

            yield return null;
        }

        flowerPool.StowAllFlowers();

        for (int i = 0; i < resolvedCount; i++)
        {
            hazards.TrySpawnMine(
                selectedSockets[i],
                damage * 0.85f,
                poiseDamage * 0.60f,
                knockbackForce * 0.60f,
                knockbackUpwardForce * 0.45f
            );
        }

        IEnumerator tailRec = BloomFlowerCycleHelper.WaitRemainingRecovery(context, recoveryDuration, 0.25f);
        while (tailRec.MoveNext() == true)
        {
            yield return tailRec.Current;
        }
    }
}
