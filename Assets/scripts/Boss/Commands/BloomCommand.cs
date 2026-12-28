using System.Collections;
using UnityEngine;

public class BloomCommand : IBossCommand
{
    private const float MinWindupDuration = 0.55f;
    private const float PostSpawnHoldDuration = 0.25f;
    private const float StowDuration = 0.40f;
    private const float StaggerDelayBetweenFlowers = 0.36f;
    private const float StaggerSingleBloomDuration = 0.46f;
    private const int MaxSelectedSockets = 6;
    private const int MaxCandidateSockets = 12;

    private readonly float _windupDuration;
    private readonly float _recoveryDuration;
    private readonly float _damage;
    private readonly float _radius;
    private readonly float _poiseDamage;
    private readonly float _knockbackForce;
    private readonly float _knockbackUpwardForce;
    private readonly BossAttackModifier _modifier;

    private readonly Vector3[] _selectedSockets = new Vector3[MaxSelectedSockets];
    private readonly bool[] _staggeredEmergedFlags = new bool[MaxSelectedSockets];
    private readonly bool[] _staggeredSpawnedFlags = new bool[MaxSelectedSockets];
    private readonly int[] _candidateSocketIndices = new int[MaxCandidateSockets];
    private readonly float[] _candidateSocketDistSq = new float[MaxCandidateSockets];

    public BloomCommand(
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

        // Bloom keeps the Core shielded per Boss01 spec
        if (context.TreeVisuals != null)
        {
            context.TreeVisuals.SetCoreExposed(false);
        }

        BossBloomFlowerPool flowerPool = context.BloomFlowers;
        BossVolatilePool volatilePool = context.VolatilePool;
        if (flowerPool == null || volatilePool == null)
        {
            yield break;
        }

        if (_modifier == BossAttackModifier.Bloom_PursuitOrb)
        {
            IEnumerator pursuit = ExecutePursuitOrb(context, flowerPool);
            while (pursuit.MoveNext() == true)
            {
                yield return pursuit.Current;
            }
            yield break;
        }

        if (_modifier == BossAttackModifier.Bloom_Minefield)
        {
            IEnumerator mines = ExecuteMinefield(context, flowerPool);
            while (mines.MoveNext() == true)
            {
                yield return mines.Current;
            }
            yield break;
        }

        int desiredCount = ResolveFlowerCountForSize(_radius);
        int availableCapacity = volatilePool.RemainingCapacity;
        int activeFlowerCount = Mathf.Min(desiredCount, availableCapacity);
        if (activeFlowerCount > MaxSelectedSockets)
        {
            activeFlowerCount = MaxSelectedSockets;
        }

        if (activeFlowerCount <= 0)
        {
            yield return WaitShortSkipRecovery();
            yield break;
        }

        int resolvedCount = SelectOuterFlowerSockets(flowerPool, activeFlowerCount, context.PlayerTransform);
        if (resolvedCount <= 0)
        {
            yield break;
        }

        if (_modifier == BossAttackModifier.Bloom_Staggered)
        {
            IEnumerator staggered = ExecuteStaggeredBloom(context, flowerPool, volatilePool, resolvedCount);
            while (staggered.MoveNext() == true)
            {
                yield return staggered.Current;
            }
            yield break;
        }

        // Base Bloom: simultaneous emergence -> volatile spawn -> stow -> recovery
        context.PlayAudioAt(CombatAudioCueId.BossBloomCastAlert, context.CoreWorldPosition);
        context.TriggerArenaBloomFlare(0.95f);
        context.PlayAudioAt(CombatAudioCueId.BossBloomEmerge, _selectedSockets[0]);

        float effectiveWindup = Mathf.Max(MinWindupDuration, _windupDuration * context.ActiveWindupMultiplier);
        float windupElapsed = 0f;
        while (windupElapsed < effectiveWindup)
        {
            windupElapsed = windupElapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(windupElapsed / effectiveWindup);
            float emerge = Mathf.Clamp01(progress * 1.6f);
            float open = Mathf.Clamp01((progress - 0.35f) / 0.65f);
            float glow = Mathf.Lerp(1.0f, 2.5f, progress);

            for (int i = 0; i < resolvedCount; i++)
            {
                flowerPool.UpdateFlowerPose(i, _selectedSockets[i], emerge, open, false, glow);
            }

            yield return null;
        }

        for (int i = 0; i < resolvedCount; i++)
        {
            SpawnVolatileFromBud(context, flowerPool, volatilePool, i);
        }

        IEnumerator holdAndStow = HoldAndStowFlowers(flowerPool, resolvedCount, false);
        while (holdAndStow.MoveNext() == true)
        {
            yield return holdAndStow.Current;
        }

        IEnumerator tailRec = WaitRemainingRecovery(context, PostSpawnHoldDuration + StowDuration);
        while (tailRec.MoveNext() == true)
        {
            yield return tailRec.Current;
        }
    }

    public void Cleanup(BossContext context)
    {
        if (context != null && context.BloomFlowers != null)
        {
            context.BloomFlowers.StowAllFlowers();
        }
    }

    private IEnumerator ExecuteStaggeredBloom(
        BossContext context,
        BossBloomFlowerPool flowerPool,
        BossVolatilePool volatilePool,
        int resolvedCount)
    {
        for (int i = 0; i < resolvedCount; i++)
        {
            _staggeredEmergedFlags[i] = false;
            _staggeredSpawnedFlags[i] = false;
        }

        context.PlayAudioAt(CombatAudioCueId.BossBloomCastAlert, context.CoreWorldPosition);
        context.TriggerArenaBloomFlare(0.95f);

        float staggerStep = StaggerDelayBetweenFlowers * context.ActiveWindupMultiplier;
        if (staggerStep < 0.26f)
        {
            staggerStep = 0.26f;
        }

        float singleOpenDur = Mathf.Max(0.32f, StaggerSingleBloomDuration * context.ActiveWindupMultiplier);
        float singleLifecycle = singleOpenDur + PostSpawnHoldDuration + StowDuration;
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
                    if (_staggeredEmergedFlags[i] == false)
                    {
                        _staggeredEmergedFlags[i] = true;
                        context.PlayAudioAt(CombatAudioCueId.BossBloomEmerge, _selectedSockets[i]);
                    }

                    float p = Mathf.Clamp01(localTime / singleOpenDur);
                    float emerge = Mathf.Clamp01(p * 1.6f);
                    float open = Mathf.Clamp01((p - 0.30f) / 0.70f);
                    flowerPool.UpdateFlowerPose(i, _selectedSockets[i], emerge, open, false, Mathf.Lerp(1.0f, 2.6f, p));
                }
                else
                {
                    if (_staggeredSpawnedFlags[i] == false)
                    {
                        _staggeredSpawnedFlags[i] = true;
                        SpawnVolatileFromBud(context, flowerPool, volatilePool, i);
                    }

                    float postOpen = localTime - singleOpenDur;
                    if (postOpen < PostSpawnHoldDuration)
                    {
                        flowerPool.UpdateFlowerPose(i, _selectedSockets[i], 1f, 1f, false, 1.5f);
                    }
                    else if (postOpen < PostSpawnHoldDuration + StowDuration)
                    {
                        float stowU = Mathf.Clamp01((postOpen - PostSpawnHoldDuration) / StowDuration);
                        float open = 1f - Mathf.Clamp01(stowU * 1.5f);
                        float emerge = 1f - Mathf.Clamp01((stowU - 0.25f) / 0.75f);
                        flowerPool.UpdateFlowerPose(i, _selectedSockets[i], emerge, open, false, Mathf.Lerp(1.2f, 0.3f, stowU));
                    }
                }
            }

            yield return null;
        }

        flowerPool.StowAllFlowers();
        IEnumerator tailRec = WaitRemainingRecovery(context, StowDuration);
        while (tailRec.MoveNext() == true)
        {
            yield return tailRec.Current;
        }
    }

    private IEnumerator ExecutePursuitOrb(BossContext context, BossBloomFlowerPool flowerPool)
    {
        BossBloomVariantHazards hazards = context.BloomVariantHazards;
        if (hazards == null || hazards.HasActivePursuitOrb == true)
        {
            yield return WaitShortSkipRecovery();
            yield break;
        }

        int count = SelectOuterFlowerSockets(flowerPool, 1, context.PlayerTransform);
        if (count <= 0)
        {
            yield break;
        }

        context.PlayAudioAt(CombatAudioCueId.BossBloomCastAlert, context.CoreWorldPosition);
        context.TriggerArenaBloomFlare(0.95f);
        context.PlayAudioAt(CombatAudioCueId.BossBloomEmerge, _selectedSockets[0]);

        float effectiveWindup = Mathf.Max(MinWindupDuration, _windupDuration * context.ActiveWindupMultiplier);
        float windupElapsed = 0f;
        while (windupElapsed < effectiveWindup)
        {
            windupElapsed = windupElapsed + Time.deltaTime;
            float progress = Mathf.Clamp01(windupElapsed / effectiveWindup);
            float emerge = Mathf.Clamp01(progress * 1.5f);
            float open = Mathf.Clamp01((progress - 0.30f) / 0.70f);
            flowerPool.UpdateFlowerPose(0, _selectedSockets[0], emerge, open, false, Mathf.Lerp(1.4f, 3.4f, progress));
            yield return null;
        }

        Vector3 budPos = flowerPool.GetFlowerBudWorldPosition(0);
        Vector3 inwardDir = context.TrunkCenterXZ - budPos;
        inwardDir.y = 0f;
        if (inwardDir.sqrMagnitude > 0.001f)
        {
            inwardDir.Normalize();
        }
        else
        {
            inwardDir = Vector3.forward;
        }

        Vector3 launchVel = (inwardDir * 3.0f) + (Vector3.up * 2.2f);
        hazards.TrySpawnPursuitOrb(
            budPos,
            launchVel,
            _damage * 0.80f,
            _poiseDamage * 0.50f,
            _knockbackForce * 0.55f,
            _knockbackUpwardForce * 0.40f
        );

        IEnumerator holdAndStow = HoldAndStowFlowers(flowerPool, 1, false);
        while (holdAndStow.MoveNext() == true)
        {
            yield return holdAndStow.Current;
        }

        IEnumerator tailRec = WaitRemainingRecovery(context, PostSpawnHoldDuration + StowDuration);
        while (tailRec.MoveNext() == true)
        {
            yield return tailRec.Current;
        }
    }

    private IEnumerator ExecuteMinefield(BossContext context, BossBloomFlowerPool flowerPool)
    {
        BossBloomVariantHazards hazards = context.BloomVariantHazards;
        if (hazards == null)
        {
            yield break;
        }

        int desiredCount = ResolveFlowerCountForSize(_radius);
        int activeCount = Mathf.Min(desiredCount, hazards.RemainingMineCapacity);
        if (activeCount <= 0)
        {
            yield return WaitShortSkipRecovery();
            yield break;
        }

        int resolvedCount = SelectMinefieldSockets(flowerPool, activeCount, context.PlayerTransform);
        if (resolvedCount <= 0)
        {
            yield break;
        }

        // Emerge amber-glowing flowers across inner + outer sockets, then root them as armed proximity mines
        context.PlayAudioAt(CombatAudioCueId.BossBloomCastAlert, context.CoreWorldPosition);
        context.TriggerArenaBloomFlare(0.95f);
        context.PlayAudioAt(CombatAudioCueId.BossBloomEmerge, _selectedSockets[0]);

        float effectiveWindup = Mathf.Max(MinWindupDuration, _windupDuration * context.ActiveWindupMultiplier);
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
                flowerPool.UpdateFlowerPose(i, _selectedSockets[i], emerge, open, true, glow);
            }

            yield return null;
        }

        flowerPool.StowAllFlowers();

        for (int i = 0; i < resolvedCount; i++)
        {
            hazards.TrySpawnMine(
                _selectedSockets[i],
                _damage * 0.85f,
                _poiseDamage * 0.60f,
                _knockbackForce * 0.60f,
                _knockbackUpwardForce * 0.45f
            );
        }

        IEnumerator tailRec = WaitRemainingRecovery(context, 0.25f);
        while (tailRec.MoveNext() == true)
        {
            yield return tailRec.Current;
        }
    }

    private void SpawnVolatileFromBud(
        BossContext context,
        BossBloomFlowerPool flowerPool,
        BossVolatilePool volatilePool,
        int flowerIndex)
    {
        float orbDamage = _damage * 0.75f;
        float orbPoise = _poiseDamage * 0.45f;
        float orbKnockback = _knockbackForce * 0.45f;
        float orbKnockbackUp = _knockbackUpwardForce * 0.35f;

        Vector3 budPos = flowerPool.GetFlowerBudWorldPosition(flowerIndex);
        Vector3 inwardDir = context.TrunkCenterXZ - budPos;
        inwardDir.y = 0f;
        if (inwardDir.sqrMagnitude > 0.001f)
        {
            inwardDir.Normalize();
        }
        else
        {
            inwardDir = Vector3.forward;
        }

        Vector3 launchVel = (inwardDir * 2.4f) + (Vector3.up * 2.6f);
        volatilePool.TrySpawnVolatile(budPos, launchVel, orbDamage, orbPoise, orbKnockback, orbKnockbackUp);
    }

    private IEnumerator HoldAndStowFlowers(BossBloomFlowerPool flowerPool, int count, bool useAmberGlow)
    {
        float holdElapsed = 0f;
        while (holdElapsed < PostSpawnHoldDuration)
        {
            holdElapsed = holdElapsed + Time.deltaTime;
            for (int i = 0; i < count; i++)
            {
                flowerPool.UpdateFlowerPose(i, _selectedSockets[i], 1f, 1f, useAmberGlow, 1.5f);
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
                flowerPool.UpdateFlowerPose(i, _selectedSockets[i], emerge, open, useAmberGlow, Mathf.Lerp(1.2f, 0.3f, progress));
            }

            yield return null;
        }

        flowerPool.StowAllFlowers();
    }

    private IEnumerator WaitRemainingRecovery(BossContext context, float alreadySpent)
    {
        float remainingRecovery = _recoveryDuration - alreadySpent;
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

    private IEnumerator WaitShortSkipRecovery()
    {
        float skipElapsed = 0f;
        while (skipElapsed < 0.35f)
        {
            skipElapsed = skipElapsed + Time.deltaTime;
            yield return null;
        }
    }

    private int ResolveFlowerCountForSize(float radius)
    {
        if (radius < 8f)
        {
            return 3;
        }

        if (radius <= 12f)
        {
            return 4;
        }

        return 6;
    }

    private int SelectOuterFlowerSockets(BossBloomFlowerPool flowerPool, int count, Transform playerTransform)
    {
        int outerTotal = flowerPool.OuterSocketCount;
        if (outerTotal <= 0)
        {
            return 0;
        }

        int candidateCount = outerTotal;
        if (candidateCount > MaxCandidateSockets)
        {
            candidateCount = MaxCandidateSockets;
        }

        int finalCount = Mathf.Min(count, candidateCount);
        if (finalCount > MaxSelectedSockets)
        {
            finalCount = MaxSelectedSockets;
        }

        if (playerTransform == null)
        {
            for (int i = 0; i < finalCount; i++)
            {
                _selectedSockets[i] = flowerPool.GetOuterSocketPosition(i);
            }
            return finalCount;
        }

        Vector3 playerPos = playerTransform.position;
        for (int i = 0; i < candidateCount; i++)
        {
            Vector3 sock = flowerPool.GetOuterSocketPosition(i);
            float dx = sock.x - playerPos.x;
            float dz = sock.z - playerPos.z;
            _candidateSocketIndices[i] = i;
            _candidateSocketDistSq[i] = (dx * dx) + (dz * dz);
        }

        // Insertion sort nearest-to-farthest so Bloom packs emerge from the closest flowerbeds
        for (int i = 1; i < candidateCount; i++)
        {
            int keyIdx = _candidateSocketIndices[i];
            float keyDist = _candidateSocketDistSq[i];
            int j = i - 1;

            while (j >= 0 && _candidateSocketDistSq[j] > keyDist)
            {
                _candidateSocketIndices[j + 1] = _candidateSocketIndices[j];
                _candidateSocketDistSq[j + 1] = _candidateSocketDistSq[j];
                j = j - 1;
            }

            _candidateSocketIndices[j + 1] = keyIdx;
            _candidateSocketDistSq[j + 1] = keyDist;
        }

        for (int i = 0; i < finalCount; i++)
        {
            _selectedSockets[i] = flowerPool.GetOuterSocketPosition(_candidateSocketIndices[i]);
        }

        return finalCount;
    }

    private int SelectMinefieldSockets(BossBloomFlowerPool flowerPool, int count, Transform playerTransform)
    {
        int innerTotal = flowerPool.InnerSocketCount;
        int outerTotal = flowerPool.OuterSocketCount;
        int placed = 0;

        // Alternate inner sockets (8-12m) and outer sockets (23-26m) so minefield threatens both melee and mid/far space
        int innerStart = FindClosestInnerSocketIndex(flowerPool, innerTotal, playerTransform);
        int outerStart = FindClosestOuterSocketIndex(flowerPool, outerTotal, playerTransform);

        int innerCursor = 0;
        int outerCursor = 0;
        while (placed < count && placed < MaxSelectedSockets)
        {
            bool addedAny = false;
            if (innerTotal > 0 && innerCursor < innerTotal && placed < count)
            {
                int idx = (innerStart + (innerCursor * 2)) % innerTotal;
                _selectedSockets[placed] = flowerPool.GetInnerSocketPosition(idx);
                placed = placed + 1;
                innerCursor = innerCursor + 1;
                addedAny = true;
            }

            if (outerTotal > 0 && outerCursor < outerTotal && placed < count)
            {
                int idx = (outerStart + (outerCursor * 2)) % outerTotal;
                _selectedSockets[placed] = flowerPool.GetOuterSocketPosition(idx);
                placed = placed + 1;
                outerCursor = outerCursor + 1;
                addedAny = true;
            }

            if (addedAny == false)
            {
                break;
            }
        }

        return placed;
    }

    private int FindClosestOuterSocketIndex(BossBloomFlowerPool flowerPool, int outerTotal, Transform playerTransform)
    {
        if (playerTransform == null || outerTotal <= 0)
        {
            return 0;
        }

        int bestIdx = 0;
        float bestDistSq = float.MaxValue;
        Vector3 playerPos = playerTransform.position;
        for (int i = 0; i < outerTotal; i++)
        {
            Vector3 sock = flowerPool.GetOuterSocketPosition(i);
            float dx = sock.x - playerPos.x;
            float dz = sock.z - playerPos.z;
            float dSq = (dx * dx) + (dz * dz);
            if (dSq < bestDistSq)
            {
                bestDistSq = dSq;
                bestIdx = i;
            }
        }
        return bestIdx;
    }

    private int FindClosestInnerSocketIndex(BossBloomFlowerPool flowerPool, int innerTotal, Transform playerTransform)
    {
        if (playerTransform == null || innerTotal <= 0)
        {
            return 0;
        }

        int bestIdx = 0;
        float bestDistSq = float.MaxValue;
        Vector3 playerPos = playerTransform.position;
        for (int i = 0; i < innerTotal; i++)
        {
            Vector3 sock = flowerPool.GetInnerSocketPosition(i);
            float dx = sock.x - playerPos.x;
            float dz = sock.z - playerPos.z;
            float dSq = (dx * dx) + (dz * dz);
            if (dSq < bestDistSq)
            {
                bestDistSq = dSq;
                bestIdx = i;
            }
        }
        return bestIdx;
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
