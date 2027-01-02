using UnityEngine;

public class WardenLaserWebSolver
{
    private const int MaxTotalNodes = 10;
    private const int MaxFragileNodes = 6;
    private const float SafePocketExtraMargin = 1.15f;
    private const float MinDistFromBoss = 3.40f;
    private const float MaxSafeCenterRadius = 11.2f;
    private const float MinMirrorGap = 5.50f;

    private readonly Vector3[] _fragileCand = new Vector3[MaxFragileNodes];
    private readonly Vector3[] _bestFragile = new Vector3[MaxFragileNodes];
    private readonly Vector3[] _combinedNodes = new Vector3[MaxTotalNodes];
    private readonly float[] _combinedAngles = new float[MaxTotalNodes];
    private readonly bool[] _visited = new bool[MaxTotalNodes];
    private readonly Vector3[] _chainScratch = new Vector3[MaxTotalNodes + 2];
    private readonly Vector3[] _bestChain = new Vector3[MaxTotalNodes + 2];

    public int SolveCombinedWeb(
        Vector3 bossPos,
        Vector3 playerPos,
        Vector3 plazaCenter,
        float rimRadius,
        float beamHeightY,
        float beamHitRadius,
        Vector3[] persistentMirrors,
        int persistentCount,
        Vector3[] outFragilePositions,
        out int outFragileCount,
        Vector3[] outPoints,
        out Vector3 guaranteedSafePos)
    {
        outFragileCount = 0;
        guaranteedSafePos = plazaCenter;
        if (outPoints == null || outPoints.Length < 4 || outFragilePositions == null)
        {
            return 0;
        }

        int safePersistent = Mathf.Clamp(persistentCount, 0, WardenMirrorManager.MaxCombatMirrors);
        int desiredFragile = ResolveFragileCount(safePersistent);
        int maxAllowedTotal = Mathf.Min(MaxTotalNodes, outPoints.Length - 2);
        if (safePersistent + desiredFragile > maxAllowedTotal)
        {
            desiredFragile = Mathf.Max(0, maxAllowedTotal - safePersistent);
        }

        float requiredClearance = Mathf.Max(2.05f, beamHitRadius + SafePocketExtraMargin);
        float bestScore = float.MinValue;
        bool foundGuaranteed = false;
        int bestPointCount = 0;
        int bestFragileCount = 0;
        Vector3 bestSafe = plazaCenter;

        for (int sIdx = 0; sIdx < 8; sIdx++)
        {
            float safeAngleRad = (sIdx * 45f) * Mathf.Deg2Rad;
            float safeDist = 4.2f;
            if ((sIdx % 2) == 1) { safeDist = 3.2f; }

            Vector3 candSafe = new Vector3(
                playerPos.x + (Mathf.Sin(safeAngleRad) * safeDist),
                plazaCenter.y,
                playerPos.z + (Mathf.Cos(safeAngleRad) * safeDist)
            );
            candSafe = ClampSafePocket(candSafe, plazaCenter, bossPos);

            for (int rotIdx = 0; rotIdx < 12; rotIdx++)
            {
                float baseDeg = rotIdx * 15f;
                int placedFragile = PlaceFragileMirrorsInGaps(
                    plazaCenter, rimRadius, baseDeg, desiredFragile, persistentMirrors, safePersistent
                );

                int pointCount = BuildStarChainFromNodes(
                    plazaCenter, bossPos, candSafe, beamHeightY,
                    persistentMirrors, safePersistent, placedFragile
                );

                if (pointCount < 2) { continue; }

                float minDistToSafe = ComputeMinDistanceToWeb(candSafe, pointCount);
                if (minDistToSafe < requiredClearance) { continue; }

                float minDistToPlayer = ComputeMinDistanceToWeb(playerPos, pointCount);
                float directHitBonus = 0f;
                if (minDistToPlayer <= (beamHitRadius + 0.25f))
                {
                    directHitBonus = 10.0f;
                }

                float threatBonus = Mathf.Clamp(2.8f - minDistToPlayer, -2.0f, 2.8f) * 4.5f;
                float clearanceBonus = Mathf.Min(minDistToSafe - requiredClearance, 1.0f) * 0.8f;
                float score = directHitBonus + threatBonus + clearanceBonus;

                if (foundGuaranteed == false || score > bestScore)
                {
                    foundGuaranteed = true;
                    bestScore = score;
                    bestSafe = candSafe;
                    bestPointCount = pointCount;
                    bestFragileCount = placedFragile;
                    CopyScratchToBest(placedFragile, pointCount);
                }
            }
        }

        if (foundGuaranteed == false)
        {
            float widest = -1f;
            Vector3 fallbackSafe = ClampSafePocket(plazaCenter + new Vector3(0f, 0f, -5.5f), plazaCenter, bossPos);
            for (int rotIdx = 0; rotIdx < 12; rotIdx++)
            {
                int placedFragile = PlaceFragileMirrorsInGaps(
                    plazaCenter, rimRadius, rotIdx * 15f, desiredFragile, persistentMirrors, safePersistent
                );
                int pointCount = BuildStarChainFromNodes(
                    plazaCenter, bossPos, fallbackSafe, beamHeightY,
                    persistentMirrors, safePersistent, placedFragile
                );
                if (pointCount < 2) { continue; }

                float d = ComputeMinDistanceToWeb(fallbackSafe, pointCount);
                if (d > widest)
                {
                    widest = d;
                    bestSafe = fallbackSafe;
                    bestPointCount = pointCount;
                    bestFragileCount = placedFragile;
                    CopyScratchToBest(placedFragile, pointCount);
                }
            }
        }

        guaranteedSafePos = bestSafe;
        outFragileCount = bestFragileCount;
        for (int i = 0; i < bestFragileCount && i < outFragilePositions.Length; i++)
        {
            outFragilePositions[i] = _bestFragile[i];
        }

        for (int i = 0; i < bestPointCount && i < outPoints.Length; i++)
        {
            outPoints[i] = _bestChain[i];
        }

        return bestPointCount;
    }

    private int ResolveFragileCount(int persistentCount)
    {
        if (persistentCount <= 0) { return 6; }
        if (persistentCount <= 3) { return 5; }
        return 4;
    }

    private int PlaceFragileMirrorsInGaps(
        Vector3 plazaCenter,
        float rimRadius,
        float baseDeg,
        int desiredCount,
        Vector3[] persistentMirrors,
        int persistentCount)
    {
        if (desiredCount <= 0) { return 0; }

        int placed = 0;
        float stepDeg = 360f / desiredCount;
        for (int i = 0; i < desiredCount && placed < MaxFragileNodes; i++)
        {
            float startDeg = baseDeg + (i * stepDeg);
            bool foundSpot = false;
            Vector3 chosen = plazaCenter;

            for (int shift = 0; shift < 9; shift++)
            {
                float offsetDeg = 0f;
                if (shift > 0)
                {
                    int mag = (shift + 1) / 2;
                    float sign = 1f;
                    if ((shift % 2) == 0) { sign = -1f; }
                    offsetDeg = sign * mag * 14f;
                }

                float angRad = (startDeg + offsetDeg) * Mathf.Deg2Rad;
                Vector3 cand = new Vector3(
                    plazaCenter.x + (Mathf.Sin(angRad) * rimRadius),
                    plazaCenter.y,
                    plazaCenter.z + (Mathf.Cos(angRad) * rimRadius)
                );

                if (IsClearOfList(cand, persistentMirrors, persistentCount, MinMirrorGap) == true
                    && IsClearOfList(cand, _fragileCand, placed, MinMirrorGap) == true)
                {
                    chosen = cand;
                    foundSpot = true;
                    break;
                }
            }

            if (foundSpot == true)
            {
                _fragileCand[placed] = chosen;
                placed = placed + 1;
            }
        }

        return placed;
    }

    private int BuildStarChainFromNodes(
        Vector3 plazaCenter,
        Vector3 bossPos,
        Vector3 safePos,
        float beamHeightY,
        Vector3[] persistentMirrors,
        int persistentCount,
        int fragileCount)
    {
        int total = 0;
        for (int i = 0; i < persistentCount && total < MaxTotalNodes; i++)
        {
            _combinedNodes[total] = persistentMirrors[i];
            total = total + 1;
        }

        for (int i = 0; i < fragileCount && total < MaxTotalNodes; i++)
        {
            _combinedNodes[total] = _fragileCand[i];
            total = total + 1;
        }

        if (total == 0) { return 0; }

        // Sort all persistent + fragile mirrors around the plaza rim by azimuth angle
        for (int i = 0; i < total; i++)
        {
            Vector3 d = _combinedNodes[i] - plazaCenter;
            _combinedAngles[i] = Mathf.Atan2(d.x, d.z);
            _visited[i] = false;
        }

        for (int i = 0; i < total - 1; i++)
        {
            for (int j = i + 1; j < total; j++)
            {
                if (_combinedAngles[j] < _combinedAngles[i])
                {
                    float tmpA = _combinedAngles[i];
                    _combinedAngles[i] = _combinedAngles[j];
                    _combinedAngles[j] = tmpA;

                    Vector3 tmpV = _combinedNodes[i];
                    _combinedNodes[i] = _combinedNodes[j];
                    _combinedNodes[j] = tmpV;
                }
            }
        }

        // Choose star-chord jump step so every bounce slices across the plaza interior
        int starStep = 2;
        if (total >= 7) { starStep = 3; }
        else if (total <= 4) { starStep = 1; }

        _chainScratch[0] = new Vector3(bossPos.x, beamHeightY, bossPos.z);
        int writeIdx = 1;
        int cur = 0;

        for (int step = 0; step < total; step++)
        {
            int guard = 0;
            while (_visited[cur] == true && guard < total)
            {
                cur = (cur + 1) % total;
                guard = guard + 1;
            }

            _visited[cur] = true;
            Vector3 m = _combinedNodes[cur];
            _chainScratch[writeIdx] = new Vector3(m.x, beamHeightY, m.z);
            writeIdx = writeIdx + 1;
            cur = (cur + starStep) % total;
        }

        // Final exit beam shoots cleanly across the plaza away from safePos
        Vector3 lastMirror = _chainScratch[writeIdx - 1];
        Vector3 inward = plazaCenter - lastMirror;
        inward.y = 0f;
        if (inward.sqrMagnitude < 0.01f) { inward = Vector3.forward; }
        inward = inward.normalized;

        Vector3 dirA = Quaternion.Euler(0f, -18f, 0f) * inward;
        Vector3 dirB = Quaternion.Euler(0f, 18f, 0f) * inward;
        Vector3 endA = lastMirror + (dirA * 46.0f);
        Vector3 endB = lastMirror + (dirB * 46.0f);
        float dA = DistancePointToSegmentXZ(safePos, lastMirror, endA);
        float dB = DistancePointToSegmentXZ(safePos, lastMirror, endB);
        if (dB > dA) { _chainScratch[writeIdx] = new Vector3(endB.x, beamHeightY, endB.z); }
        else { _chainScratch[writeIdx] = new Vector3(endA.x, beamHeightY, endA.z); }

        return writeIdx + 1;
    }

    private void CopyScratchToBest(int fragileCount, int pointCount)
    {
        for (int i = 0; i < fragileCount; i++) { _bestFragile[i] = _fragileCand[i]; }
        for (int i = 0; i < pointCount; i++) { _bestChain[i] = _chainScratch[i]; }
    }

    private bool IsClearOfList(Vector3 cand, Vector3[] list, int count, float minGap)
    {
        if (list == null || count <= 0) { return true; }
        float minSq = minGap * minGap;
        for (int i = 0; i < count; i++)
        {
            float dx = cand.x - list[i].x;
            float dz = cand.z - list[i].z;
            if (((dx * dx) + (dz * dz)) < minSq) { return false; }
        }
        return true;
    }

    private Vector3 ClampSafePocket(Vector3 candidate, Vector3 plazaCenter, Vector3 bossPos)
    {
        Vector3 fromCenter = candidate - plazaCenter;
        fromCenter.y = 0f;
        float distC = fromCenter.magnitude;
        if (distC > MaxSafeCenterRadius && distC > 0.001f)
        {
            candidate = plazaCenter + ((fromCenter / distC) * MaxSafeCenterRadius);
        }

        Vector3 fromBoss = candidate - bossPos;
        fromBoss.y = 0f;
        float distB = fromBoss.magnitude;
        if (distB < MinDistFromBoss)
        {
            Vector3 pushDir = Vector3.back;
            if (distB > 0.01f) { pushDir = fromBoss / distB; }
            candidate = bossPos + (pushDir * MinDistFromBoss);
        }

        candidate.y = plazaCenter.y;
        return candidate;
    }

    private float ComputeMinDistanceToWeb(Vector3 point, int pointCount)
    {
        float minDist = float.MaxValue;
        for (int i = 0; i < pointCount - 1; i++)
        {
            float d = DistancePointToSegmentXZ(point, _chainScratch[i], _chainScratch[i + 1]);
            if (d < minDist) { minDist = d; }
        }
        return minDist;
    }

    private static float DistancePointToSegmentXZ(Vector3 p, Vector3 a, Vector3 b)
    {
        float abx = b.x - a.x;
        float abz = b.z - a.z;
        float lenSq = (abx * abx) + (abz * abz);
        if (lenSq < 0.0001f)
        {
            float dx0 = p.x - a.x;
            float dz0 = p.z - a.z;
            return Mathf.Sqrt((dx0 * dx0) + (dz0 * dz0));
        }

        float t = Mathf.Clamp01((((p.x - a.x) * abx) + ((p.z - a.z) * abz)) / lenSq);
        float dx = p.x - (a.x + (abx * t));
        float dz = p.z - (a.z + (abz * t));
        return Mathf.Sqrt((dx * dx) + (dz * dz));
    }
}
