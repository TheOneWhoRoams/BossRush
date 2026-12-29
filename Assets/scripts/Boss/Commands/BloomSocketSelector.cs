using UnityEngine;

public static class BloomSocketSelector
{
    public const int MaxSelectedSockets = 6;
    public const int MaxCandidateSockets = 12;

    public static int ResolveFlowerCountForSize(float radius)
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

    public static int SelectOuterFlowerSockets(
        BossBloomFlowerPool flowerPool,
        int count,
        Transform playerTransform,
        Vector3[] selectedSockets,
        int[] candidateIndices,
        float[] candidateDistSq)
    {
        if (flowerPool == null || selectedSockets == null || candidateIndices == null || candidateDistSq == null)
        {
            return 0;
        }

        int outerTotal = flowerPool.OuterSocketCount;
        if (outerTotal <= 0)
        {
            return 0;
        }

        int candidateCount = outerTotal;
        if (candidateCount > candidateIndices.Length)
        {
            candidateCount = candidateIndices.Length;
        }
        if (candidateCount > candidateDistSq.Length)
        {
            candidateCount = candidateDistSq.Length;
        }

        int finalCount = Mathf.Min(count, candidateCount);
        if (finalCount > selectedSockets.Length)
        {
            finalCount = selectedSockets.Length;
        }

        if (playerTransform == null)
        {
            for (int i = 0; i < finalCount; i++)
            {
                selectedSockets[i] = flowerPool.GetOuterSocketPosition(i);
            }
            return finalCount;
        }

        Vector3 playerPos = playerTransform.position;
        for (int i = 0; i < candidateCount; i++)
        {
            Vector3 sock = flowerPool.GetOuterSocketPosition(i);
            float dx = sock.x - playerPos.x;
            float dz = sock.z - playerPos.z;
            candidateIndices[i] = i;
            candidateDistSq[i] = (dx * dx) + (dz * dz);
        }

        // Insertion sort nearest-to-farthest so Bloom packs emerge from the closest flowerbeds
        for (int i = 1; i < candidateCount; i++)
        {
            int keyIdx = candidateIndices[i];
            float keyDist = candidateDistSq[i];
            int j = i - 1;

            while (j >= 0 && candidateDistSq[j] > keyDist)
            {
                candidateIndices[j + 1] = candidateIndices[j];
                candidateDistSq[j + 1] = candidateDistSq[j];
                j = j - 1;
            }

            candidateIndices[j + 1] = keyIdx;
            candidateDistSq[j + 1] = keyDist;
        }

        for (int i = 0; i < finalCount; i++)
        {
            selectedSockets[i] = flowerPool.GetOuterSocketPosition(candidateIndices[i]);
        }

        return finalCount;
    }

    public static int SelectMinefieldSockets(
        BossBloomFlowerPool flowerPool,
        int count,
        Transform playerTransform,
        Vector3[] selectedSockets)
    {
        if (flowerPool == null || selectedSockets == null)
        {
            return 0;
        }

        int innerTotal = flowerPool.InnerSocketCount;
        int outerTotal = flowerPool.OuterSocketCount;
        int maxCount = selectedSockets.Length;
        int placed = 0;

        // Alternate inner sockets (8-12m) and outer sockets (23-26m) so minefield threatens both melee and mid/far space
        int innerStart = FindClosestInnerSocketIndex(flowerPool, innerTotal, playerTransform);
        int outerStart = FindClosestOuterSocketIndex(flowerPool, outerTotal, playerTransform);

        int innerCursor = 0;
        int outerCursor = 0;
        while (placed < count && placed < maxCount)
        {
            bool addedAny = false;
            if (innerTotal > 0 && innerCursor < innerTotal && placed < count && placed < maxCount)
            {
                int idx = (innerStart + (innerCursor * 2)) % innerTotal;
                selectedSockets[placed] = flowerPool.GetInnerSocketPosition(idx);
                placed = placed + 1;
                innerCursor = innerCursor + 1;
                addedAny = true;
            }

            if (outerTotal > 0 && outerCursor < outerTotal && placed < count && placed < maxCount)
            {
                int idx = (outerStart + (outerCursor * 2)) % outerTotal;
                selectedSockets[placed] = flowerPool.GetOuterSocketPosition(idx);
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

    private static int FindClosestOuterSocketIndex(
        BossBloomFlowerPool flowerPool,
        int outerTotal,
        Transform playerTransform)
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

    private static int FindClosestInnerSocketIndex(
        BossBloomFlowerPool flowerPool,
        int innerTotal,
        Transform playerTransform)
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
}
